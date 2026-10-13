using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using Newtonsoft.Json.Linq;
using Redage.SDK;
using Redage.SDK.Models;

namespace NeptuneEvo.AdminPanel
{
    /// <summary>
    /// Раздел «Цены» админ-панели (только директор): все цены и суммы в UZC одним списком
    /// «раздел → поле → значение». Запрос `prices` отдаёт разделы с подписями, действие `prices.set`
    /// меняет одно поле: проверка диапазона, запись в соответствующий settings/*.json через Settings.Save
    /// и применение в памяти без перезапуска (donatePrices рассылается игрокам событием client.donatePrices).
    /// </summary>
    static class AdminPanelPrices
    {
        private static readonly nLog Log = new nLog("AdminPanel.Prices");

        public const string AccessKey = "prices";
        private const int MaxValue = 10_000_000;

        private static readonly string[] PremiumNames = { "Подписка (30 дней)", "VIP Silver", "VIP Gold", "VIP Platinum", "VIP Diamond" };
        private static readonly string[] PackNames =
        {
            "На ход ноги", "Стартовый", "Продвинутый", "Заряженный", "Хорошее начало", "Большие планы",
            "Жирный чек", "Отличное начало", "ЛЕГЕНДА", "Прекрасное начало", "Батя",
        };

        /// <summary>Подписи полей DonatePrices (ключ → подпись); остальные показываются по имени поля</summary>
        private static readonly Dictionary<string, string> DonatePricesLabels = new Dictionary<string, string>
        {
            ["ChangeAppearance"] = "Смена внешности",
            ["ChangeName"] = "Смена имени",
            ["Unwarn"] = "Снятие варна",
            ["CharSlot"] = "Доп. слот персонажа",
            ["RefCodeCreate"] = "Создание реф-кода",
            ["VehicleNumbers"] = "Номер авто (уровень редкости)",
            ["SimNumbers"] = "SIM-номер (по красоте: 0 — 777-77-77 … 8 — обычный)",
            ["BattlePassPremium"] = "Battle Pass: премиум",
            ["BattlePassPremiumPayment"] = "Battle Pass: прямой платёж за премиум",
            ["BattlePassLevels"] = "Battle Pass: пакет уровней",
            ["BattlePassSkipTask"] = "Battle Pass: выполнить задание",
            ["BattlePassRefreshTasks"] = "Battle Pass: обновить задания",
            ["SapperBetMin"] = "Сапёр: минимальная ставка",
            ["SapperBetMax"] = "Сапёр: максимальная ставка",
            ["SapperMaxPayout"] = "Сапёр: максимальный выигрыш",
            ["DonateClothes"] = "Премиум-одежда (по id)",
            ["PlatinumPaydayAmount"] = "VIP Platinum: UZC за PayDay",
            ["PlatinumPaydayEvery"] = "VIP Platinum: каждый N-й PayDay",
            ["DiamondPaydayAmount"] = "VIP Diamond/Media: UZC за PayDay",
            ["DiamondPaydayEvery"] = "VIP Diamond/Media: каждый N-й PayDay",
            ["GiftMin"] = "Подарок UZC: минимум",
            ["GiftMax"] = "Подарок UZC: максимум",
            ["AdminGiveMax"] = "Админ-панель: максимум выдачи",
            ["AdminGiveAllMax"] = "/giveredsall: максимум каждому",
            ["OnlineRewards"] = "За дневной онлайн 2 / 4 / 8 ч.",
            ["MonthlyOnlineReward"] = "За 300 часов в месяц",
            ["RefCodeActivationReward"] = "Новичку за реф-код (3 уровень)",
            ["LuckyWheelMin"] = "Колесо удачи: от",
            ["LuckyWheelMax"] = "Колесо удачи: до",
            ["FestiveCoinsPerUnit"] = "Праздничных коинов за 1 UZC",
            ["TopupBonusFrom"] = "Бонус к пополнению: от суммы",
            ["TopupBonusPercent"] = "Бонус к пополнению: процент",
            ["WeeklyTopupThresholds"] = "Еженедельная награда: порог пополнений",
        };

        public static bool HasAccess(ExtPlayer player)
        {
            var accountData = player.GetAccountData();
            if (accountData == null) return false;
            return CommandsAccess.LoginsDirector.Contains(accountData.Login);
        }

        #region Build

        private static object Field(string key, string label, int value, string unit = "UZC", int min = 0, int max = MaxValue)
        {
            return new { key, label, value, unit, min, max };
        }

        private static object Section(string id, string title, string file, string note, List<object> fields)
        {
            return new { id, title, file, note, fields };
        }

        private static List<object> DonatePricesFields()
        {
            var fields = new List<object>();
            var prices = Main.DonatePrices;
            foreach (var f in typeof(DonatePrices).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var label = DonatePricesLabels.TryGetValue(f.Name, out var l) ? l : f.Name;
                var value = f.GetValue(prices);
                switch (value)
                {
                    case int i:
                        fields.Add(Field(f.Name, label, i, f.Name.EndsWith("Every") || f.Name == "FestiveCoinsPerUnit" ? "" : "UZC"));
                        break;
                    case int[] arr:
                        for (int k = 0; k < arr.Length; k++)
                            fields.Add(Field($"{f.Name}[{k}]", $"{label} · {k + 1}", arr[k], f.Name == "TopupBonusPercent" ? "%" : "UZC"));
                        break;
                    case DonatePriceTier[] tiers:
                        for (int k = 0; k < tiers.Length; k++)
                            fields.Add(Field($"{f.Name}[{k}].Price", $"{label} · {k + 1} ({tiers[k].Rarity})", tiers[k].Price, tiers[k].Currency));
                        break;
                    case DonateLevelPack[] packs:
                        for (int k = 0; k < packs.Length; k++)
                            fields.Add(Field($"{f.Name}[{k}].Price", $"{label} · +{packs[k].Levels} ур.", packs[k].Price));
                        break;
                }
            }
            return fields;
        }

        public static object Build()
        {
            var sections = new List<object>();

            sections.Add(Section("donatePrices", "Цены и суммы (UZC)", "donatePrices.json",
                "Услуги, номера, Battle Pass, Сапёр, одежда, бонусы и лимиты. Применяется сразу: игроки получают новые цены без перезахода.",
                DonatePricesFields()));

            var premium = new List<object>();
            for (int i = 0; i < Donate.DonatesPremiumData.Length; i++)
            {
                var name = i < PremiumNames.Length ? PremiumNames[i] : $"VIP {i}";
                premium.Add(Field($"premium[{i}].Price", $"{name}: цена", Donate.DonatesPremiumData[i].Price));
                premium.Add(Field($"premium[{i}].GiveRb", $"{name}: UZC в день", Donate.DonatesPremiumData[i].GiveRb));
                premium.Add(Field($"premium[{i}].GiveMoney", i == 0 ? $"{name}: $ в день" : $"{name}: $ к зарплате", Donate.DonatesPremiumData[i].GiveMoney, "$"));
            }
            sections.Add(Section("premium", "VIP и подписка", "donatesPremiumData.json", "Цена за 30 дней и ежедневные бонусы.", premium));

            var packs = new List<object>();
            for (int i = 0; i < Main.DonatePack.PriceRB.Length; i++)
            {
                var name = i < PackNames.Length ? PackNames[i] : $"Набор {i}";
                packs.Add(Field($"packs[{i}].Price", $"«{name}»: цена", Main.DonatePack.PriceRB[i]));
                if (i < Main.DonatePack.GiveMoney.Length)
                    packs.Add(Field($"packs[{i}].Money", $"«{name}»: $ в наборе", Main.DonatePack.GiveMoney[i], "$"));
            }
            sections.Add(Section("packs", "Наборы", "donatePack.json", "Цена набора и игровые деньги внутри.", packs));

            var cases = new List<object>();
            for (int i = 0; i < Chars.Repository.RouletteCasesData.Count; i++)
            {
                var c = Chars.Repository.RouletteCasesData[i];
                cases.Add(Field($"cases[{i}].Price", c.Name, c.Price));
            }
            sections.Add(Section("cases", "Кейсы", "rouletteCasesData.json", "0 — бесплатный кейс (по времени игры). Призы внутри кейсов — в базе ra3_mainconfig.roulette.", cases));

            sections.Add(Section("donations", "Курс и бонусы", "donationsSettings.json", "1 UZC = 10 × Convert $. Остальные поля файла панель не трогает.", new List<object>
            {
                Field("donations.Convert", "Convert: курс обмена (×10 $ за 1 UZC)", Main.DonateSettings.Convert, "", 1, short.MaxValue),
                Field("donations.HappyHoursRB", "Счастливые часы: UZC победителю", Main.DonateSettings.HappyHoursRB),
                Field("donations.Multiplier", "Множитель пополнения", Main.DonateSettings.Multiplier, "×", 1, 100),
            }));

            sections.Add(Section("pricesSettings", "Семья и гаражи", "pricesSettings.json", "Только поля в UZC; цены в $ — в самом файле.", new List<object>
            {
                Field("pricesSettings.SecondOrgPrice", "Вторая семья", Main.PricesSettings.SecondOrgPrice),
                Field("pricesSettings.UpdateTypeOrganization", "Смена типа семьи", Main.PricesSettings.UpdateTypeOrganization),
                Field("pricesSettings.UpdateOrganizationLeader", "Смена лидера семьи", Main.PricesSettings.UpdateOrganizationLeader),
                Field("pricesSettings.GaragesPrice[6]", "Гараж 10 → 15 мест", GarageAt(6)),
                Field("pricesSettings.GaragesPrice[7]", "Гараж 15 → 23 мест", GarageAt(7)),
                Field("pricesSettings.GaragesPrice[8]", "Гараж 23 → 38 мест", GarageAt(8)),
            }));

            sections.Add(Section("casesConfig", "Система кейсов", "casesConfig.json", "", new List<object>
            {
                Field("casesConfig.FreeCaseExpensiveRB", "Порог «дорогого» приза бесплатных кейсов", Cases.CaseService.Config.FreeCaseExpensiveRB),
            }));

            var pets = new List<object>();
            foreach (var kv in PedSystem.Pet.Repository.PetsShop.OrderBy(k => k.Key))
            {
                if (!kv.Value.isDonate) continue;
                pets.Add(Field($"pets[{kv.Key}].Price", $"Питомец #{kv.Key} ({PetName(kv.Value.Ped)})", kv.Value.Price));
            }
            sections.Add(Section("pets", "Питомцы за UZC", "petsShop.json", "", pets));

            return new { currency = Main.DonatePrices.Currency, sections };
        }

        private static int GarageAt(int index)
        {
            var arr = Main.PricesSettings.GaragesPrice;
            return arr != null && index < arr.Length ? arr[index] : 0;
        }

        private static string PetName(uint ped)
        {
            try
            {
                return Enum.IsDefined(typeof(PedHash), ped) ? ((PedHash) ped).ToString() : ped.ToString();
            }
            catch
            {
                return ped.ToString();
            }
        }

        #endregion

        #region Set

        /// <summary>Изменить одно поле. Возвращает текст ошибки или null при успехе.</summary>
        public static string Set(string key, int value, out string oldText)
        {
            oldText = "";
            if (string.IsNullOrEmpty(key) || key.Length > 64) return "Неверный ключ";
            if (value < 0 || value > MaxValue) return $"Значение: от 0 до {MaxValue:N0}";

            // donations.X / pricesSettings.X / casesConfig.X / premium[i].X / packs[i].X / cases[i].X / pets[i].X / DonatePrices-поле
            var dot = key.IndexOf('.');
            var bracket = key.IndexOf('[');
            string section = dot > 0 && (bracket < 0 || dot < bracket) ? key.Substring(0, dot) : bracket > 0 ? key.Substring(0, bracket) : key;

            switch (section)
            {
                case "donations":
                    return SetDonations(key.Substring(dot + 1), value, ref oldText);
                case "pricesSettings":
                    return SetPricesSettings(key.Substring(dot + 1), value, ref oldText);
                case "casesConfig":
                    if (key != "casesConfig.FreeCaseExpensiveRB") return "Неизвестное поле";
                    oldText = Cases.CaseService.Config.FreeCaseExpensiveRB.ToString();
                    Cases.CaseService.Config.FreeCaseExpensiveRB = value;
                    Settings.Save("casesConfig", Cases.CaseService.Config);
                    return null;
                case "premium":
                    return SetPremium(key, value, ref oldText);
                case "packs":
                    return SetPacks(key, value, ref oldText);
                case "cases":
                    return SetCases(key, value, ref oldText);
                case "pets":
                    return SetPets(key, value, ref oldText);
                default:
                    return SetDonatePrices(key, value, ref oldText);
            }
        }

        private static bool ParseIndexed(string key, string prefix, out int index, out string tail)
        {
            index = -1;
            tail = "";
            if (!key.StartsWith(prefix + "[")) return false;
            var close = key.IndexOf(']', prefix.Length + 1);
            if (close < 0) return false;
            if (!int.TryParse(key.Substring(prefix.Length + 1, close - prefix.Length - 1), out index) || index < 0) return false;
            tail = key.Length > close + 1 && key[close + 1] == '.' ? key.Substring(close + 2) : "";
            return true;
        }

        private static string SetDonations(string field, int value, ref string oldText)
        {
            var s = Main.DonateSettings;
            switch (field)
            {
                case "Convert":
                    if (value < 1 || value > short.MaxValue) return "Convert: от 1 до 32767";
                    oldText = s.Convert.ToString();
                    s.Convert = (short) value;
                    break;
                case "HappyHoursRB":
                    oldText = s.HappyHoursRB.ToString();
                    s.HappyHoursRB = value;
                    break;
                case "Multiplier":
                    if (value < 1 || value > 100) return "Множитель: от 1 до 100";
                    oldText = s.Multiplier.ToString();
                    s.Multiplier = (short) value;
                    break;
                default:
                    return "Неизвестное поле";
            }
            Settings.Save("donationsSettings", s);
            if (field == "Convert" || field == "Multiplier")
            {
                // Курс и множитель уходят клиенту в client.init — обновляем у всех онлайн
                foreach (var p in RAGE.Entities.Players.All.Cast<ExtPlayer>())
                {
                    if (p == null || !p.IsCharacterData()) continue;
                    Trigger.ClientEvent(p, "client.init", Main.ServerSettings.ServerId, Main.ServerSettings.ServerName,
                        Main.DonateSettings.Multiplier, Main.DonateSettings.Convert, Main.ServerSettings.IsMerger);
                    Main.SendDonatePrices(p);
                }
            }
            return null;
        }

        private static string SetPricesSettings(string field, int value, ref string oldText)
        {
            var s = Main.PricesSettings;
            if (ParseIndexed(field, "GaragesPrice", out var gi, out _))
            {
                if (gi < 6 || gi >= s.GaragesPrice.Length) return "Гараж: индексы 6..8";
                oldText = s.GaragesPrice[gi].ToString();
                s.GaragesPrice[gi] = value;
            }
            else
            {
                switch (field)
                {
                    case "SecondOrgPrice": oldText = s.SecondOrgPrice.ToString(); s.SecondOrgPrice = value; break;
                    case "UpdateTypeOrganization": oldText = s.UpdateTypeOrganization.ToString(); s.UpdateTypeOrganization = value; break;
                    case "UpdateOrganizationLeader": oldText = s.UpdateOrganizationLeader.ToString(); s.UpdateOrganizationLeader = value; break;
                    default: return "Неизвестное поле";
                }
            }
            Settings.Save("pricesSettings", s);
            return null;
        }

        private static string SetPremium(string key, int value, ref string oldText)
        {
            if (!ParseIndexed(key, "premium", out var i, out var tail) || i >= Donate.DonatesPremiumData.Length) return "Неизвестное поле";
            var d = Donate.DonatesPremiumData[i];
            switch (tail)
            {
                case "Price": if (value < 1) return "Цена: минимум 1"; oldText = d.Price.ToString(); d.Price = value; break;
                case "GiveRb": oldText = d.GiveRb.ToString(); d.GiveRb = value; break;
                case "GiveMoney": oldText = d.GiveMoney.ToString(); d.GiveMoney = value; break;
                default: return "Неизвестное поле";
            }
            Settings.Save("donatesPremiumData", Donate.DonatesPremiumData);
            return null;
        }

        private static string SetPacks(string key, int value, ref string oldText)
        {
            if (!ParseIndexed(key, "packs", out var i, out var tail)) return "Неизвестное поле";
            var pack = Main.DonatePack;
            switch (tail)
            {
                case "Price":
                    if (i >= pack.PriceRB.Length) return "Неизвестный набор";
                    if (value < 1) return "Цена: минимум 1";
                    oldText = pack.PriceRB[i].ToString();
                    pack.PriceRB[i] = value;
                    break;
                case "Money":
                    if (i >= pack.GiveMoney.Length) return "Неизвестный набор";
                    oldText = pack.GiveMoney[i].ToString();
                    pack.GiveMoney[i] = value;
                    break;
                default:
                    return "Неизвестное поле";
            }
            Settings.Save("donatePack", pack);
            return null;
        }

        private static string SetCases(string key, int value, ref string oldText)
        {
            if (!ParseIndexed(key, "cases", out var i, out var tail) || tail != "Price") return "Неизвестное поле";
            if (i >= Chars.Repository.RouletteCasesData.Count) return "Неизвестный кейс";
            var c = Chars.Repository.RouletteCasesData[i];
            oldText = c.Price.ToString();
            c.Price = value;
            // Кэш для client.donate.init: [index, price, image, name, desc, items]
            if (i < Chars.Repository.RouletteCasesDataJson.Count && Chars.Repository.RouletteCasesDataJson[i].Count > 1)
                Chars.Repository.RouletteCasesDataJson[i][1] = value;
            Settings.Save("rouletteCasesData", Chars.Repository.RouletteCasesData);
            return null;
        }

        private static string SetPets(string key, int value, ref string oldText)
        {
            if (!ParseIndexed(key, "pets", out var i, out var tail) || tail != "Price") return "Неизвестное поле";
            if (!PedSystem.Pet.Repository.PetsShop.TryGetValue(i, out var pet) || !pet.isDonate) return "Неизвестный питомец";
            if (value < 1) return "Цена: минимум 1";
            oldText = pet.Price.ToString();
            pet.Price = value;
            Settings.Save("petsShop", PedSystem.Pet.Repository.PetsShop);
            return null;
        }

        private static string SetDonatePrices(string key, int value, ref string oldText)
        {
            var prices = Main.DonatePrices;
            var bracket = key.IndexOf('[');
            var name = bracket > 0 ? key.Substring(0, bracket) : key;
            var f = typeof(DonatePrices).GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f == null) return "Неизвестное поле";

            var current = f.GetValue(prices);
            switch (current)
            {
                case int old:
                    if (bracket > 0) return "Неизвестное поле";
                    if ((name == "PlatinumPaydayEvery" || name == "DiamondPaydayEvery" || name == "FestiveCoinsPerUnit") && value < 1)
                        return "Минимум 1";
                    oldText = old.ToString();
                    f.SetValue(prices, value);
                    break;
                case int[] arr:
                {
                    if (!ParseIndexed(key, name, out var i, out var tail) || tail != "" || i >= arr.Length) return "Неизвестное поле";
                    oldText = arr[i].ToString();
                    arr[i] = value;
                    break;
                }
                case DonatePriceTier[] tiers:
                {
                    if (!ParseIndexed(key, name, out var i, out var tail) || tail != "Price" || i >= tiers.Length) return "Неизвестное поле";
                    oldText = tiers[i].Price.ToString();
                    tiers[i].Price = value;
                    break;
                }
                case DonateLevelPack[] packs:
                {
                    if (!ParseIndexed(key, name, out var i, out var tail) || tail != "Price" || i >= packs.Length) return "Неизвестное поле";
                    if (value < 1) return "Цена: минимум 1";
                    oldText = packs[i].Price.ToString();
                    packs[i].Price = value;
                    break;
                }
                default:
                    return "Поле нельзя изменить из панели";
            }

            if (prices.GiftMin > prices.GiftMax) return RevertAndFail(f, prices, current, key, "Минимум подарка больше максимума");
            if (prices.SapperBetMin > prices.SapperBetMax) return RevertAndFail(f, prices, current, key, "Минимальная ставка больше максимальной");
            if (prices.LuckyWheelMin > prices.LuckyWheelMax) return RevertAndFail(f, prices, current, key, "Минимум колеса больше максимума");

            Settings.Save("donatePrices", prices);
            Main.RefreshDonatePricesJson();
            foreach (var p in RAGE.Entities.Players.All.Cast<ExtPlayer>())
            {
                if (p == null) continue;
                Main.SendDonatePrices(p);
            }
            return null;
        }

        private static string RevertAndFail(FieldInfo f, DonatePrices prices, object current, string key, string message)
        {
            try
            {
                // Откат: для скаляра вернуть старое значение, для массивов — перечитать файл
                if (current is int old) f.SetValue(prices, old);
                else Main.DonatePrices = Settings.ReadAsync("donatePrices", new DonatePrices());
            }
            catch (Exception e)
            {
                Log.Write($"Revert({key}) Exception: {e}");
            }
            return message;
        }

        #endregion
    }
}
