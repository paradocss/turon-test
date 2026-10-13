using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.Accounts;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Character;
using NeptuneEvo.Persistence;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Newtonsoft.Json;
using Redage.SDK;
using NeptuneEvo.Core;
using CharsRepository = NeptuneEvo.Chars.Repository;

namespace NeptuneEvo.Cases
{
    /// <summary>Настройки системы кейсов (settings/casesConfig.json)</summary>
    public class CasesConfig
    {
        /// <summary>Скидка при покупке ×10</summary>
        public double X10Discount = 0.10;
        /// <summary>Максимум кейсов за одно открытие</summary>
        public int MaxOpenAtOnce = 10;
        /// <summary>Сколько минут игры без АФК нужно для бесплатного кейса (0 - выключено)</summary>
        public int PlaytimeMinutes = 240;
        /// <summary>Какой кейс выдаётся за игровое время</summary>
        public int PlaytimeCaseId = 0;
        /// <summary>Гарант: каждые N открытий без редкости >= MinRank следующий предмет гарантированно такой редкости</summary>
        public Dictionary<int, PityConfig> Pity = new Dictionary<int, PityConfig>();
        public int DefaultPityEvery = 25;
        public int DefaultPityMinRank = (int) RouletteColor.Red;
        /// <summary>Порог «дорогого» предмета для бесплатных кейсов (цена продажи, RB)</summary>
        public int FreeCaseExpensiveRB = 250;
        /// <summary>Сколько последних выпадений хранить в ленте</summary>
        public int FeedSize = 30;
        /// <summary>С какой редкости выпадение рассылается всем онлайн</summary>
        public int FeedBroadcastMinRank = (int) RouletteColor.Pink;
        /// <summary>Категории витрины кейсов (вкладки). Кейс может быть в нескольких категориях.</summary>
        public List<CaseCategory> Categories = new List<CaseCategory>
        {
            new CaseCategory { Id = "free", Name = "Бесплатные", Cases = new[] { 0, 1, 2 } },
            new CaseCategory { Id = "standard", Name = "Стандартные", Cases = new[] { 3, 4, 5, 6, 7 } },
            new CaseCategory { Id = "cars", Name = "Автомобили", Cases = new[] { 10, 12, 13, 14 } },
            new CaseCategory { Id = "clothes", Name = "Одежда", Cases = new[] { 8, 9, 11 } },
            new CaseCategory { Id = "battlepass", Name = "Battle Pass", Cases = new[] { 16, 17, 18, 19, 20, 21 } },
            new CaseCategory { Id = "exclusive", Name = "Эксклюзив", Cases = new[] { 15 } },
        };
    }

    public class CaseCategory
    {
        public string Id;
        public string Name;
        public int[] Cases = new int[0];
    }

    public class PityConfig
    {
        public int Every;
        public int MinRank;
    }

    /// <summary>Невыданный выигрыш</summary>
    public class CaseWin
    {
        public string Id;
        public int CaseId;
        public int ItemIndex;
        public string Name;
        public int Amount;
        public int Price;
        public DateTime Created;
    }

    /// <summary>Состояние кейсов аккаунта (в памяти; в БД пишется через PersistenceService)</summary>
    public class CaseAccountState
    {
        public string Login;
        public Dictionary<int, int> Owned = new Dictionary<int, int>();
        public Dictionary<string, CaseWin> Wins = new Dictionary<string, CaseWin>();
        public Dictionary<int, int> Pity = new Dictionary<int, int>();
        public int Playtime;
    }

    public class CaseFeedEntry
    {
        public string Player;
        public string Case;
        public string Item;
        public string Image;
        public int Rarity;
        public int Amount;
        public DateTime Time;
    }

    /// <summary>
    /// Кейсы «как на Majestic»: кейс покупается в «Мои кейсы» (не в инвентарь), открывается мгновенно,
    /// выигрыш лежит в «Мои выигрыши», пока игрок его не заберёт или не продаст.
    /// Все изменения пишутся в БД той же транзакцией, что и RedBucks (PersistenceService).
    /// Содержимое кейсов, шансы и цены - из старой рулетки (Chars.Repository.RouletteCasesData).
    /// </summary>
    public static class CaseService
    {
        private static readonly nLog Log = new nLog("Cases");

        public static CasesConfig Config = new CasesConfig();

        // Все методы, меняющие состояние, вызываются из main-потока. Словарь concurrent - для загрузки из фона.
        private static readonly ConcurrentDictionary<string, CaseAccountState> States = new ConcurrentDictionary<string, CaseAccountState>();
        private static readonly ConcurrentDictionary<string, byte> Loading = new ConcurrentDictionary<string, byte>();
        private static readonly List<CaseFeedEntry> Feed = new List<CaseFeedEntry>();
        private static readonly Random Rand = new Random();

        public static void Init()
        {
            Config = Settings.ReadAsync("casesConfig", Config);
            Log.Write("Cases initialized", nLog.Type.Success);
        }

        #region Справочник

        private static List<RouletteCaseData> Cases => CharsRepository.RouletteCasesData;

        public static bool IsValidCase(int caseId) => caseId >= 0 && caseId < Cases.Count && Cases[caseId] != null && Cases[caseId].RouletteItemsData.Count > 0;

        public static int GetCaseIdByItem(ItemId itemId) => Cases.FindIndex(c => c != null && c.ItemId == itemId);

        public static int Rank(RouletteItemData item) => (int) item.Color;

        public static PityConfig GetPity(int caseId)
        {
            if (Config.Pity.TryGetValue(caseId, out var pity))
                return pity;
            return new PityConfig { Every = Config.DefaultPityEvery, MinRank = Config.DefaultPityMinRank };
        }

        /// <summary>Шанс предмета в процентах (то же, что использует ролл)</summary>
        public static double Chance(RouletteCaseData caseData, int index)
        {
            var total = caseData.RouletteItemsData.Sum(i => Math.Max(i.Count, 0));
            if (total <= 0) return 0;
            return Math.Max(caseData.RouletteItemsData[index].Count, 0) * 100.0 / total;
        }

        public static int GetBuyPrice(int caseId, int count)
        {
            var price = Cases[caseId].Price * count;
            if (count >= 10) price = (int) Math.Round(price * (1 - Config.X10Discount));
            return price;
        }

        /// <summary>«Дорогой» предмет - его стоимость (цена продажи / 0.6) больше цены кейса. Продажа - только с двойным подтверждением.</summary>
        public static bool IsExpensive(int caseId, int sellPrice)
        {
            var casePrice = Cases[caseId].Price;
            if (casePrice <= 0) return sellPrice >= Config.FreeCaseExpensiveRB;
            return sellPrice * 10 > casePrice * 6;
        }

        #endregion

        #region Состояние аккаунта

        /// <summary>Состояние аккаунта, если уже загружено. Иначе запускает загрузку и возвращает null.</summary>
        public static CaseAccountState Get(ExtPlayer player)
        {
            var login = player.GetLogin();
            if (string.IsNullOrEmpty(login)) return null;
            if (States.TryGetValue(login, out var state)) return state;
            BeginLoad(login);
            return null;
        }

        private static CaseAccountState GetOrNotify(ExtPlayer player)
        {
            var state = Get(player);
            if (state == null)
                Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Кейсы загружаются, попробуйте через секунду", 2000);
            return state;
        }

        private static void BeginLoad(string login)
        {
            if (!Loading.TryAdd(login, 0)) return;
            Task.Run(async () =>
            {
                try
                {
                    var state = new CaseAccountState { Login = login };
                    await using (var db = new ServerBD("MainDB"))
                    {
                        foreach (var row in await db.CaseOwned.Where(v => v.Login == login).ToListAsync())
                            if (row.Count > 0) state.Owned[row.CaseId] = row.Count;

                        foreach (var row in await db.CaseWins.Where(v => v.Login == login).ToListAsync())
                            state.Wins[row.Id] = new CaseWin
                            {
                                Id = row.Id, CaseId = row.CaseId, ItemIndex = row.ItemIndex, Name = row.Name,
                                Amount = row.Amount, Price = row.Price, Created = row.Created
                            };

                        var stateRow = await db.CaseState.Where(v => v.Login == login).FirstOrDefaultAsync();
                        if (stateRow != null)
                        {
                            state.Playtime = stateRow.Playtime;
                            state.Pity = JsonConvert.DeserializeObject<Dictionary<int, int>>(stateRow.Pity ?? "{}") ?? new Dictionary<int, int>();
                        }
                    }
                    // Состояние держим в памяти до перезапуска: так свежие несохранённые изменения не перезатрутся старыми из БД.
                    States.TryAdd(login, state);
                }
                catch (Exception e)
                {
                    Log.Write($"Load {login} Exception: {e}");
                }
                finally
                {
                    Loading.TryRemove(login, out _);
                }
            });
        }

        private static void MarkOwned(CaseAccountState state, int caseId)
        {
            state.Owned.TryGetValue(caseId, out var count);
            if (count <= 0) state.Owned.Remove(caseId);
            PersistenceService.MarkCaseOwned(state.Login, caseId, Math.Max(count, 0));
        }

        private static void MarkState(CaseAccountState state)
        {
            PersistenceService.MarkCaseState(state.Login, state.Playtime, JsonConvert.SerializeObject(state.Pity));
        }

        #endregion

        #region Выдача кейса

        /// <summary>Перехват выдачи кейса предметом (награды, квесты, админ-команды): кладём в «Мои кейсы».</summary>
        public static bool TryGiveCaseItem(ExtPlayer player, ItemId itemId, int count)
        {
            if (itemId < ItemId.Case0 || count <= 0) return false;
            var caseId = GetCaseIdByItem(itemId);
            if (caseId < 0) return false;
            Give(player, caseId, count);
            return true;
        }

        /// <summary>Положить кейсы в «Мои кейсы». Если состояние ещё грузится - повторим, когда загрузится.</summary>
        public static void Give(ExtPlayer player, int caseId, int count, int attempt = 0)
        {
            if (count <= 0 || caseId < 0 || caseId >= Cases.Count) return;
            var state = Get(player);
            if (state == null)
            {
                if (attempt >= 30)
                {
                    Log.Write($"Give: state of {player.GetLogin()} not loaded, case {caseId} x{count} lost", nLog.Type.Error);
                    return;
                }
                Timers.StartOnce(1000, () => { if (player.IsCharacterData()) Give(player, caseId, count, attempt + 1); }, true);
                return;
            }

            state.Owned.TryGetValue(caseId, out var owned);
            state.Owned[caseId] = owned + count;
            MarkOwned(state, caseId);
            PersistenceService.RequestFlush();

            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"«{Cases[caseId].Name}» ×{count} в разделе «Мои кейсы»", 3000);
            SendState(player);
        }

        #endregion

        #region Кейсы-предметы старой системы → «Мои кейсы»

        private static void AddOwned(CaseAccountState state, int caseId, int count)
        {
            state.Owned.TryGetValue(caseId, out var owned);
            state.Owned[caseId] = owned + count;
            MarkOwned(state, caseId);
        }

        /// <summary>
        /// Использование кейса-предмета из инвентаря: предмет удаляется, кейс(ы) кладутся в «Мои кейсы».
        /// true - предмет обработан (в т.ч. с ошибкой), false - это не наш случай, обрабатывать как раньше.
        /// </summary>
        public static bool UseCaseItem(ExtPlayer player, string arrayName, int index, InventoryItemData item)
        {
            if (item == null || item.ItemId < ItemId.Case0 || item.Count <= 0) return false;
            var caseId = GetCaseIdByItem(item.ItemId);
            if (caseId < 0) return false;

            var characterData = player.GetCharacterData();
            var sessionData = player.GetSessionData();
            if (characterData == null || sessionData == null) return true;

            // Из чужих хранилищ (багажник, дом и т.п.) - как раньше, сначала забрать в инвентарь
            if (arrayName == "accessories") return false;
            if (arrayName == "other" && sessionData.InventoryOtherLocationName != $"warehouse_{characterData.UUID}") return false;

            var state = GetOrNotify(player);
            if (state == null) return true;

            var locationName = CharsRepository.GetLocationName(player, arrayName);
            var location = arrayName == "other" ? "warehouse" : arrayName;
            if (string.IsNullOrEmpty(locationName) || !CharsRepository.ItemsData.TryGetValue(locationName, out var locations)
                || !locations.TryGetValue(location, out var slots) || !slots.TryGetValue(index, out var stored)
                || stored.SqlId != item.SqlId || stored.ItemId != item.ItemId)
                return true;

            var count = stored.Count;
            CharsRepository.RemoveFix(player, locationName, new List<ItemStruct> { new ItemStruct(location, index, stored) });
            AddOwned(state, caseId, count);
            PersistenceService.RequestFlush();
            Log.Write($"UseCaseItem: {state.Login} item {item.ItemId} x{count} ({locationName}/{location}) -> case {caseId}");

            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Кейс перенесён в «Мои кейсы»", 3000);
            SendState(player);
            return true;
        }

        /// <summary>
        /// Миграция при входе: все кейсы-предметы из инвентаря, быстрых слотов, надетого рюкзака и склада персонажа
        /// переносятся в «Мои кейсы». Идемпотентно - перенесённые предметы удаляются.
        /// Ждёт загрузки состояния кейсов аккаунта, чтобы ничего не потерять.
        /// </summary>
        public static void MigrateInventoryCases(ExtPlayer player, int attempt = 0)
        {
            try
            {
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                var locationNames = new List<string> { $"char_{characterData.UUID}", $"warehouse_{characterData.UUID}" };
                var bagSqlId = CharsRepository.isBackpackItemsData(player);
                if (bagSqlId > 0) locationNames.Add($"backpack_{bagSqlId}");

                var found = new List<(string LocationName, ItemStruct Item, int CaseId)>();
                foreach (var locationName in locationNames)
                {
                    if (!CharsRepository.ItemsData.TryGetValue(locationName, out var locations)) continue;
                    foreach (var location in locations)
                    {
                        if (location.Key == "accessories") continue;
                        foreach (var slot in location.Value)
                        {
                            var item = slot.Value;
                            if (item == null || item.ItemId < ItemId.Case0 || item.Count <= 0) continue;
                            var caseId = GetCaseIdByItem(item.ItemId);
                            if (caseId < 0) continue;
                            found.Add((locationName, new ItemStruct(location.Key, slot.Key, item), caseId));
                        }
                    }
                }
                if (found.Count == 0) return;

                var state = Get(player);
                if (state == null)
                {
                    if (attempt >= 60)
                    {
                        Log.Write($"MigrateInventoryCases: state of {player.GetLogin()} not loaded, will retry on next login", nLog.Type.Error);
                        return;
                    }
                    Timers.StartOnce(1000, () => { if (player.IsCharacterData()) MigrateInventoryCases(player, attempt + 1); }, true);
                    return;
                }

                var total = 0;
                foreach (var group in found.GroupBy(f => f.LocationName))
                {
                    foreach (var f in group)
                    {
                        var count = f.Item.Item.Count;
                        CharsRepository.RemoveFix(player, group.Key, new List<ItemStruct> { f.Item });
                        AddOwned(state, f.CaseId, count);
                        total += count;
                        Log.Write($"MigrateInventoryCases: {state.Login} {f.Item.Item.ItemId} x{count} ({group.Key}/{f.Item.Location}) -> case {f.CaseId}");
                    }
                }
                PersistenceService.RequestFlush();

                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Кейсы из инвентаря и склада (×{total}) перенесены в «Мои кейсы»", 5000);
                SendState(player);
            }
            catch (Exception e)
            {
                Log.Write($"MigrateInventoryCases Exception: {e}");
            }
        }

        #endregion

        #region Покупка / открытие

        public static void Buy(ExtPlayer player, int caseId, int count)
        {
            if (!player.IsCharacterData()) return;
            if (count != 1 && count != 10) return;
            if (!IsValidCase(caseId) || Cases[caseId].Price <= 0)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот кейс нельзя купить", 3000);
                return;
            }

            var accountData = player.GetAccountData();
            if (accountData == null) return;
            var state = GetOrNotify(player);
            if (state == null) return;

            var price = GetBuyPrice(caseId, count);
            // GetPrice/UpdatePrice учитывают персональную скидку из донат-магазина (Unique)
            var finalPrice = Donate.GetPrice(accountData.Unique, "cases", caseId, price);
            if (accountData.RedBucks < finalPrice)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно RedBucks", 3000);
                return;
            }

            using (PersistenceService.Atomic())
            {
                Donate.UpdatePrice(player, "cases", caseId, -price);
                state.Owned.TryGetValue(caseId, out var owned);
                state.Owned[caseId] = owned + count;
                MarkOwned(state, caseId);
            }

            GameLog.Money($"player({player.GetUUID()})", "system", finalPrice, $"caseBuy({caseId}x{count})");
            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Куплено: «{Cases[caseId].Name}» ×{count}", 3000);
            SendState(player);
        }

        public static void Open(ExtPlayer player, int caseId, int count)
        {
            if (!player.IsCharacterData()) return;
            if (!FunctionsAccess.IsWorking("opencase"))
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Открытие кейсов временно отключено", 3000);
                return;
            }
            if (count < 1 || count > Config.MaxOpenAtOnce || !IsValidCase(caseId)) return;

            var sessionData = player.GetSessionData();
            if (sessionData == null) return;
            var state = GetOrNotify(player);
            if (state == null) return;

            state.Owned.TryGetValue(caseId, out var owned);
            if (owned < count)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, owned > 0 ? $"У вас только {owned} шт." : "Сначала купите кейс", 3000);
                return;
            }

            var caseData = Cases[caseId];
            var pity = GetPity(caseId);
            var results = new List<CaseWin>();

            using (PersistenceService.Atomic())
            {
                state.Owned[caseId] = owned - count;
                MarkOwned(state, caseId);

                for (var i = 0; i < count; i++)
                {
                    state.Pity.TryGetValue(caseId, out var sinceRare);

                    int index;
                    if (sessionData.CaseWin != 255 && sessionData.CaseWin == caseId && sessionData.CaseItemWin < caseData.RouletteItemsData.Count)
                    {
                        index = sessionData.CaseItemWin; // принудительный выигрыш, выставленный администратором
                        sessionData.CaseWin = 255;
                        sessionData.CaseItemWin = 255;
                        Log.Write($"{player.Name} forced win case {caseId} item {index}");
                    }
                    else
                    {
                        var forceRare = pity.Every > 0 && sinceRare + 1 >= pity.Every;
                        index = Roll(caseData, forceRare ? pity.MinRank : -1);
                    }

                    var item = caseData.RouletteItemsData[index];
                    state.Pity[caseId] = Rank(item) >= pity.MinRank ? 0 : sinceRare + 1;

                    var amount = item.ValueMax <= item.ValueMin ? item.ValueMin : Rand.Next(item.ValueMin, item.ValueMax);
                    if (item.Name == "Сим-карта")
                    {
                        amount = Players.Phone.Sim.Repository.GenerateSimCard(item.ValueMin, item.ValueMax);
                        Players.Phone.Sim.Repository.Add(amount);
                    }

                    var win = new CaseWin
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        CaseId = caseId,
                        ItemIndex = index,
                        Name = item.Name,
                        Amount = amount,
                        Price = Math.Max(item.ReturnRB, 0),
                        Created = DateTime.Now
                    };
                    state.Wins[win.Id] = win;
                    PersistenceService.MarkCaseWinInsert(state.Login, win);
                    results.Add(win);
                }
                MarkState(state);
            }

            BattlePass.Repository.UpdateReward(player, 50 * count);

            foreach (var win in results)
            {
                var item = caseData.RouletteItemsData[win.ItemIndex];
                Admin.WinLog($"[{caseData.Name}] {player.Name} ({player.Value}) выиграл {item.Name} x{win.Amount}");
                AddFeed(player, caseData, item, win.Amount);
            }

            Trigger.ClientEvent(player, "client.cases.result", caseId, JsonConvert.SerializeObject(results.Select(w => WinToJson(w))));

            SendState(player);
        }

        /// <summary>Взвешенный случайный выбор. minRank >= 0 - только среди предметов не ниже этой редкости (гарант).</summary>
        private static int Roll(RouletteCaseData caseData, int minRank)
        {
            var items = caseData.RouletteItemsData;
            var candidates = Enumerable.Range(0, items.Count)
                .Where(i => items[i].Count > 0 && (minRank < 0 || Rank(items[i]) >= minRank))
                .ToList();
            if (candidates.Count == 0)
                candidates = Enumerable.Range(0, items.Count).Where(i => items[i].Count > 0).ToList();
            if (candidates.Count == 0)
                return 0;

            var total = candidates.Sum(i => items[i].Count);
            var roll = Rand.Next(total); // 0 .. total-1
            foreach (var i in candidates)
            {
                roll -= items[i].Count;
                if (roll < 0) return i;
            }
            return candidates[candidates.Count - 1];
        }

        #endregion

        #region Выигрыши: забрать / продать

        public static void Take(ExtPlayer player, string winId)
        {
            if (!player.IsCharacterData()) return;
            var state = GetOrNotify(player);
            if (state == null) return;

            var ids = winId == "all" ? state.Wins.Keys.ToList() : new List<string> { winId };
            foreach (var id in ids)
            {
                if (!state.Wins.TryGetValue(id, out var win)) continue;
                var data = ToRouletteData(win);
                if (data == null) continue;

                using (PersistenceService.Atomic())
                {
                    state.Wins.Remove(id);
                    PersistenceService.MarkCaseWinDelete(id);
                    CharsRepository.RouletteGrant(player, data, false);
                }
                AnnounceGrant(player, win, data, false);
            }
            SendWins(player);
        }

        /// <summary>Продать выигрыш. Дорогие предметы - только с confirmed = true (второе подтверждение в интерфейсе).</summary>
        public static void Sell(ExtPlayer player, string winId, bool confirmed)
        {
            if (!player.IsCharacterData()) return;
            var state = GetOrNotify(player);
            if (state == null) return;

            var sellAll = winId == "all";
            var ids = sellAll ? state.Wins.Keys.ToList() : new List<string> { winId };
            var skipped = 0;
            var total = 0;
            foreach (var id in ids)
            {
                if (!state.Wins.TryGetValue(id, out var win)) continue;
                if (win.Price <= 0)
                {
                    if (!sellAll)
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот приз нельзя продать, его можно только забрать", 3000);
                    continue;
                }
                // «Продать всё» никогда не продаёт дорогие предметы, одиночная продажа - только после второго подтверждения
                if (IsExpensive(win.CaseId, win.Price) && (sellAll || !confirmed))
                {
                    skipped++;
                    continue;
                }
                var data = ToRouletteData(win);
                if (data == null) continue;

                using (PersistenceService.Atomic())
                {
                    state.Wins.Remove(id);
                    PersistenceService.MarkCaseWinDelete(id);
                    CharsRepository.RouletteGrant(player, data, true);
                }
                total += win.Price;
                Admin.WinLog($"[{Cases[win.CaseId].Name}] {player.Name} ({player.Value}) продал {win.Name} за {win.Price} RB");
            }

            if (skipped > 0)
                Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter,
                    sellAll ? $"Дорогие призы ({skipped} шт.) не проданы - продайте их по одному" : "Подтвердите продажу дорогого приза", 3000);
            if (total > 0 && sellAll)
                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Продано на {total} RB", 3000);
            SendWins(player);
        }

        private static RouletteData ToRouletteData(CaseWin win)
        {
            if (win.CaseId < 0 || win.CaseId >= Cases.Count) return null;
            var items = Cases[win.CaseId].RouletteItemsData;
            var index = win.ItemIndex;
            // Состав кейса могли поменять - ищем предмет по названию
            if (index < 0 || index >= items.Count || items[index].Name != win.Name)
                index = items.FindIndex(i => i.Name == win.Name);
            if (index < 0)
            {
                Log.Write($"Win {win.Id}: item '{win.Name}' not found in case {win.CaseId}", nLog.Type.Error);
                return null;
            }
            return new RouletteData(items[index], index, 0, win.Amount, win.Price, "", true, false, DateTime.Now, win.CaseId, 255);
        }

        private static void AnnounceGrant(ExtPlayer player, CaseWin win, RouletteData data, bool sold)
        {
            try
            {
                // Сообщения в чат / HUD о редком призе (как в старой рулетке), без бонусного бесплатного кейса
                CharsRepository.RouletteWinAnnounce(player, win.CaseId, data.Item, win.Amount, sold, 255);
            }
            catch (Exception e)
            {
                Log.Write($"AnnounceGrant Exception: {e}");
            }
        }

        #endregion

        #region Игровое время

        /// <summary>Вызывается раз в минуту для каждого игрока: минута без АФК идёт в счётчик бесплатного кейса.</summary>
        public static void OnMinute(ExtPlayer player)
        {
            if (Config.PlaytimeMinutes <= 0) return;
            var sessionData = player.GetSessionData();
            if (sessionData == null || sessionData.AfkData.IsAfk) return;
            var state = Get(player);
            if (state == null) return;

            state.Playtime++;
            if (state.Playtime >= Config.PlaytimeMinutes)
            {
                state.Playtime = 0;
                MarkState(state);
                Give(player, Config.PlaytimeCaseId, 1);
                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"За {Config.PlaytimeMinutes / 60} ч. игры вы получили бесплатный кейс!", 5000);
            }
            else if (state.Playtime % 5 == 0)
                MarkState(state);
        }

        #endregion

        #region Лента

        private static void AddFeed(ExtPlayer player, RouletteCaseData caseData, RouletteItemData item, int amount)
        {
            var entry = new CaseFeedEntry
            {
                Player = player.Name,
                Case = caseData.Name,
                Item = item.Name,
                Image = item.Image,
                Rarity = Rank(item),
                Amount = amount,
                Time = DateTime.Now
            };
            Feed.Insert(0, entry);
            if (Feed.Count > Config.FeedSize)
                Feed.RemoveRange(Config.FeedSize, Feed.Count - Config.FeedSize);

            if (entry.Rarity < Config.FeedBroadcastMinRank) return;
            var json = JsonConvert.SerializeObject(entry);
            foreach (var foreachPlayer in Character.Repository.GetPlayers())
            {
                if (!foreachPlayer.IsCharacterData()) continue;
                Trigger.ClientEvent(foreachPlayer, "client.cases.feedPush", json);
            }
        }

        #endregion

        #region Отправка данных в интерфейс

        public static void SendState(ExtPlayer player)
        {
            var accountData = player.GetAccountData();
            var state = Get(player);
            if (accountData == null || state == null) return;

            var cases = new List<object>();
            for (var id = 0; id < Cases.Count; id++)
            {
                var c = Cases[id];
                if (c == null || c.RouletteItemsData.Count == 0) continue;
                state.Owned.TryGetValue(id, out var owned);
                state.Pity.TryGetValue(id, out var sinceRare);
                var pity = GetPity(id);
                cases.Add(new
                {
                    id,
                    name = c.Name,
                    desc = c.Desc,
                    image = c.Image,
                    price = c.Price,
                    price10 = c.Price > 0 ? GetBuyPrice(id, 10) : 0,
                    owned,
                    pityEvery = pity.Every,
                    pityLeft = pity.Every > 0 ? Math.Max(pity.Every - sinceRare, 1) : 0,
                    pityRarity = pity.MinRank
                });
            }

            Trigger.ClientEvent(player, "client.cases.state", JsonConvert.SerializeObject(new
            {
                balance = accountData.RedBucks,
                cases,
                winsCount = state.Wins.Count,
                playtime = state.Playtime,
                playtimeEvery = Config.PlaytimeMinutes,
                playtimeCase = Config.PlaytimeCaseId,
                categories = Config.Categories.Select(c => new { id = c.Id, name = c.Name, cases = c.Cases }),
                x10Discount = Config.X10Discount
            }));
        }

        public static void SendItems(ExtPlayer player, int caseId)
        {
            if (!IsValidCase(caseId)) return;
            var caseData = Cases[caseId];
            var items = caseData.RouletteItemsData.Select((item, index) => new
            {
                index,
                name = item.Name,
                desc = item.Desc,
                image = item.Image,
                rarity = Rank(item),
                chance = Math.Round(Chance(caseData, index), 2),
                min = item.ValueMin,
                max = Math.Max(item.ValueMax - 1, item.ValueMin),
                sell = Math.Max(item.ReturnRB, 0)
            });
            Trigger.ClientEvent(player, "client.cases.items", caseId, JsonConvert.SerializeObject(items));
        }

        public static void SendWins(ExtPlayer player)
        {
            var state = Get(player);
            if (state == null) return;
            var wins = state.Wins.Values.OrderByDescending(w => w.Created).Select(w => WinToJson(w));
            Trigger.ClientEvent(player, "client.cases.wins", JsonConvert.SerializeObject(wins));
            SendState(player);
        }

        public static void SendFeed(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "client.cases.feed", JsonConvert.SerializeObject(Feed));
        }

        private static object WinToJson(CaseWin w)
        {
            var items = Cases[w.CaseId].RouletteItemsData;
            var item = w.ItemIndex >= 0 && w.ItemIndex < items.Count ? items[w.ItemIndex] : null;
            return new
            {
                id = w.Id,
                caseId = w.CaseId,
                index = w.ItemIndex,
                name = w.Name,
                image = item?.Image ?? "",
                rarity = item != null ? Rank(item) : 0,
                amount = w.Amount,
                sell = w.Price,
                expensive = w.Price > 0 && IsExpensive(w.CaseId, w.Price)
            };
        }

        #endregion
    }
}
