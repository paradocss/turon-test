using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.AdminPanel
{
    /// <summary>
    /// Графическая админ-панель (F6).
    /// Все действия вызывают те же обработчики, что и чат-команды (Core/Commands.cs, Core/Admin.cs),
    /// поэтому права (CommandsAccess.CanUseCmd) и логирование (GameLog.Admin / AdminLog) идентичны командам.
    /// Клиенту не доверяем: уровень, ID, суммы и строки валидируются здесь.
    /// </summary>
    class AdminPanelEvents : Script
    {
        private static readonly nLog Log = new nLog("AdminPanel");

        // ---- Лимиты ----
        private const int MaxGiveMoney = 50_000_000;
        private static int MaxGiveReds => Main.DonatePrices.AdminGiveMax;
        private const int MaxGiveExp = 10_000;
        private const int MaxGiveLvl = 100;
        private const int MaxItemCount = 1000;
        private const int MaxReasonLength = 100;
        private const int MaxGlobalLength = 150;
        private const int MaxAnswerLength = 290;
        private const int ActionCooldownMs = 300;

        private static readonly Dictionary<int, DateTime> LastAction = new Dictionary<int, DateTime>();
        private static readonly Regex ModelRegex = new Regex(@"^[A-Za-z0-9_]{1,32}$");
        private static readonly Regex ItemDataRegex = new Regex(@"^[A-Za-z0-9_\-\. ]{0,64}$");
        private static readonly Regex SerialRegex = new Regex(@"^[A-Za-z0-9]{9}$");

        /// <summary>
        /// Команды, для которых панель показывает доступность и требуемый уровень.
        /// </summary>
        private static readonly string[] UiCommands =
        {
            AdminCommands.Tp, AdminCommands.Metp, AdminCommands.Sp, AdminCommands.Sethp, AdminCommands.Revive,
            AdminCommands.Givemoney, AdminCommands.Additem, AdminCommands.Givegun, AdminCommands.Jail, AdminCommands.Unjail,
            AdminCommands.Mute, AdminCommands.Unmute, AdminCommands.Warn, AdminCommands.Kick, AdminCommands.Ban,
            AdminCommands.Hardban, AdminCommands.Setadmin, AdminCommands.Arank, AdminCommands.Givevip, AdminCommands.Agm,
            AdminCommands.Hideme, AdminCommands.Hidenick, AdminCommands.Veh, AdminCommands.Fixcar, AdminCommands.Flip,
            AdminCommands.Delveh, AdminCommands.Delmyveh, AdminCommands.Afuel, AdminCommands.Tpc, AdminCommands.Mypos,
            AdminCommands.Setleader, AdminCommands.Delleader, AdminCommands.Delfrac, AdminCommands.Givereds,
            AdminCommands.Giveexp, AdminCommands.Givelvl, AdminCommands.Givecase, AdminCommands.SaveServer,
            AdminCommands.Restart, AdminCommands.Global, AdminCommands.Payday, AdminCommands.MoneyMultiplier,
            AdminCommands.Expmultiplier, AdminCommands.Sw, AdminCommands.St, AdminCommands.Alog,
        };

        /// <summary>
        /// Предустановленные точки телепорта.
        /// </summary>
        private static readonly (string Name, float X, float Y, float Z)[] Presets =
        {
            ("Больница Pillbox", 298.20f, -584.40f, 43.26f),
            ("LSPD Mission Row", 427.10f, -979.80f, 30.71f),
            ("Мэрия", -544.90f, -204.40f, 38.22f),
            ("Аэропорт LSIA", -1037.50f, -2737.60f, 20.17f),
            ("Автосалон (Premium Deluxe)", -56.80f, -1098.70f, 26.42f),
            ("Sandy Shores", 1853.20f, 3686.30f, 34.27f),
            ("Paleto Bay", -448.40f, 6012.00f, 31.72f),
            ("FIB", 105.40f, -744.20f, 45.75f),
        };

        #region Helpers

        private static CharacterData GetAdmin(ExtPlayer player)
        {
            var characterData = player.GetCharacterData();
            if (characterData == null || characterData.AdminLVL < 1) return null;
            return characterData;
        }

        private static void Send(ExtPlayer player, string type, object data)
        {
            Trigger.ClientEvent(player, "client.adminpanel.data", type, JsonConvert.SerializeObject(data));
        }

        private static void Error(ExtPlayer player, string message)
        {
            Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 3000);
        }

        private static JObject ParseArgs(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json) || json.Length > 2048) return new JObject();
                return JObject.Parse(json);
            }
            catch
            {
                return new JObject();
            }
        }

        private static bool TryInt(JObject args, string key, int min, int max, out int value)
        {
            value = 0;
            var token = args[key];
            if (token == null) return false;
            if (token.Type == JTokenType.Integer)
            {
                long l = token.Value<long>();
                if (l < min || l > max) return false;
                value = (int) l;
                return true;
            }
            if (token.Type == JTokenType.Float)
            {
                double d = token.Value<double>();
                if (double.IsNaN(d) || d < min || d > max || Math.Floor(d) != d) return false;
                value = (int) d;
                return true;
            }
            if (token.Type == JTokenType.String && int.TryParse(token.Value<string>(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                if (parsed < min || parsed > max) return false;
                value = parsed;
                return true;
            }
            return false;
        }

        private static bool TryFloat(JObject args, string key, float min, float max, out float value)
        {
            value = 0;
            var token = args[key];
            if (token == null) return false;
            double d;
            if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float) d = token.Value<double>();
            else if (token.Type == JTokenType.String)
            {
                if (!double.TryParse(token.Value<string>().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return false;
            }
            else return false;
            if (double.IsNaN(d) || double.IsInfinity(d) || d < min || d > max) return false;
            value = (float) d;
            return true;
        }

        private static string GetString(JObject args, string key, int maxLength)
        {
            var token = args[key];
            if (token == null || token.Type != JTokenType.String) return "";
            var str = token.Value<string>() ?? "";
            str = str.Replace("\r", " ").Replace("\n", " ").Trim();
            if (str.Length > maxLength) str = str.Substring(0, maxLength);
            return str;
        }

        /// <summary>
        /// Причина наказания: обязательна, без спецсимволов цветов/SQL.
        /// </summary>
        private static string GetReason(ExtPlayer player, JObject args, int maxLength = MaxReasonLength)
        {
            var reason = GetString(args, "reason", maxLength);
            reason = Main.BlockSymbols(Commands.RainbowExploit(reason)).Trim();
            if (reason.Length < 2)
            {
                Error(player, "Укажите причину");
                return null;
            }
            return reason;
        }

        private static ExtPlayer GetTarget(ExtPlayer player, JObject args)
        {
            if (!TryInt(args, "id", 0, ushort.MaxValue, out var id))
            {
                Error(player, "Неверный ID игрока");
                return null;
            }
            var target = Main.GetPlayerByID(id);
            if (target == null || !target.IsCharacterData())
            {
                Error(player, "Игрок с таким ID не найден");
                return null;
            }
            return target;
        }

        private static bool IsHiddenFrom(ExtPlayer viewer, CharacterData viewerData, ExtPlayer target, CharacterData targetData)
        {
            if (viewer == target) return false;
            return targetData.AdminLVL >= 6 && targetData.ConfigData.AdminOption.HideMe && viewerData.AdminLVL < targetData.AdminLVL;
        }

        private static string Inv(float f) => f.ToString("0.00", CultureInfo.InvariantCulture);

        private static void PanelLog(ExtPlayer player, string action, string target = null)
        {
            AdminPanelStore.AddLog(player.Name, action, target);
        }

        #endregion

        #region Data builders

        private static Dictionary<string, object> BuildAccess(ExtPlayer player, CharacterData characterData)
        {
            var access = new Dictionary<string, object>();
            foreach (var cmd in UiCommands)
            {
                access[cmd] = new
                {
                    min = CommandsAccess.GetCmdMinRank(cmd),
                    ok = CommandsAccess.HasCmdAccess(player, cmd)
                };
            }

            // Назначение администратора из панели — только для 9 уровня.
            access[AdminCommands.Setadmin] = new
            {
                min = 9,
                ok = characterData.AdminLVL >= 9 && CommandsAccess.HasCmdAccess(player, AdminCommands.Setadmin)
            };
            // Ранг во фракции — по правам /setleader.
            access["setfracrank"] = new
            {
                min = CommandsAccess.GetCmdMinRank(AdminCommands.Setleader),
                ok = CommandsAccess.HasCmdAccess(player, AdminCommands.Setleader)
            };
            // Полёт (серверное событие invisible) и ESP доступны любому администратору.
            access["noclip"] = new { min = 1, ok = true };
            access["esp"] = new { min = 1, ok = true };
            // Раздел «Цены» — только директор (по логину из serverSettings.DirectorLogins)
            access[AdminPanelPrices.AccessKey] = new { min = -1, ok = AdminPanelPrices.HasAccess(player) };
            return access;
        }

        private static object BuildState(ExtPlayer player, CharacterData characterData)
        {
            var opt = characterData.ConfigData.AdminOption;
            return new
            {
                agm = opt.AGM,
                hideme = opt.HideMe,
                hidenick = opt.HideNick,
                noclip = opt.Invisible,
                esp = opt.ESP,
                moneyMultiplier = Main.ServerSettings.MoneyMultiplier,
                expMultiplier = Main.ServerSettings.ExpMultiplier,
                restartLeft = restartTimer != null ? restartLeft : 0,
            };
        }

        private static object BuildInit(ExtPlayer player, CharacterData characterData)
        {
            return new
            {
                name = player.Name,
                id = player.Value,
                level = characterData.AdminLVL,
                access = BuildAccess(player, characterData),
                state = BuildState(player, characterData),
                presets = Presets.Select((p, i) => new { index = i, name = p.Name, x = p.X, y = p.Y, z = p.Z }).ToList(),
                points = AdminPanelStore.GetPoints(characterData.UUID),
                limits = new
                {
                    money = MaxGiveMoney,
                    reds = MaxGiveReds,
                    exp = MaxGiveExp,
                    lvl = MaxGiveLvl,
                    items = MaxItemCount,
                },
            };
        }

        private static List<object> BuildPlayers(ExtPlayer player, CharacterData characterData)
        {
            var list = new List<object>();
            foreach (var target in Character.Repository.GetPlayers())
            {
                try
                {
                    var targetData = target.GetCharacterData();
                    if (targetData == null) continue;
                    if (IsHiddenFrom(player, characterData, target, targetData)) continue;
                    int fracId = target.GetFractionId();
                    list.Add(new
                    {
                        id = target.Value,
                        name = target.Name,
                        lvl = targetData.LVL,
                        ping = target.Ping,
                        frac = fracId,
                        fracName = fracId > 0 ? (Manager.GetName(fracId) ?? "-") : "-",
                        money = targetData.Money,
                        admin = targetData.AdminLVL,
                    });
                }
                catch (Exception e)
                {
                    Log.Write($"BuildPlayers Exception: {e}");
                }
            }
            return list;
        }

        private static object BuildPlayerCard(ExtPlayer player, CharacterData characterData, ExtPlayer target)
        {
            var targetData = target.GetCharacterData();
            if (targetData == null || IsHiddenFrom(player, characterData, target, targetData)) return null;
            var targetAccount = target.GetAccountData();
            var targetSession = target.GetSessionData();
            var member = target.GetFractionMemberData();
            bool showReds = CommandsAccess.HasCmdAccess(player, AdminCommands.GetRb);

            return new
            {
                id = target.Value,
                name = target.Name,
                uuid = targetData.UUID,
                lvl = targetData.LVL,
                exp = targetData.EXP,
                money = targetData.Money,
                bank = targetData.Bank,
                hp = target.Health,
                armor = target.Armor,
                ping = target.Ping,
                dimension = target.Dimension,
                admin = targetData.AdminLVL,
                vip = targetAccount?.VipLvl ?? 0,
                vipDate = targetAccount != null && targetAccount.VipDate > DateTime.Now ? targetAccount.VipDate.ToString("dd.MM.yyyy") : "",
                reds = showReds ? (targetAccount?.RedBucks ?? 0) : -1,
                warns = targetData.Warns,
                demorgan = targetData.DemorganTime > 0 ? (targetData.DemorganTime + 59) / 60 : 0,
                mute = targetData.Unmute > 0 ? (targetData.Unmute + 59) / 60 : 0,
                dead = targetSession?.DeathData?.InDeath ?? false,
                fraction = member != null ? (Manager.GetName(member.Id) ?? "-") : "-",
                fracId = member?.Id ?? 0,
                fracRank = member?.Rank ?? 0,
                fracRankName = member != null ? (Manager.GetFractionRankName(member.Id, member.Rank) ?? "") : "",
                inVehicle = target.IsInVehicle,
                kills = targetData.Kills,
                deaths = targetData.Deaths,
                created = targetData.CreateDate.ToString("dd.MM.yyyy"),
            };
        }

        private static List<string> vanillaVehicles = null;

        private static List<string> BuildVehicles()
        {
            if (vanillaVehicles == null)
            {
                vanillaVehicles = Enum.GetNames(typeof(VehicleHash))
                    .Select(n => n.ToLower())
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();
            }
            return vanillaVehicles;
        }

        private static object BuildItems()
        {
            var items = new List<object>();
            var weapons = new List<object>();
            foreach (var kv in Chars.Repository.ItemsInfo)
            {
                if ((int) kv.Key <= 0 || kv.Key == ItemId.Debug) continue;
                var info = kv.Value;
                if (info.functionType == newItemType.Weapons || info.functionType == newItemType.MeleeWeapons)
                {
                    weapons.Add(new
                    {
                        id = kv.Key.ToString(),
                        name = info.Name,
                        strong = Chars.Repository.StrongWeapons.Contains(kv.Key) || Chars.Repository.HeavyWeapons.Contains(kv.Key),
                    });
                }
                else if (info.functionType != newItemType.Clothes && kv.Key != ItemId.CarCoupon)
                {
                    items.Add(new { id = kv.Key.ToString(), name = info.Name, stack = info.Stack });
                }
            }
            return new { items, weapons };
        }

        private static List<object> BuildFractions()
        {
            var online = new Dictionary<int, int>();
            foreach (var p in Character.Repository.GetPlayers())
            {
                int f = p.GetFractionId();
                if (f <= 0) continue;
                online[f] = online.TryGetValue(f, out var c) ? c + 1 : 1;
            }

            var list = new List<object>();
            foreach (var kv in Manager.Fractions.OrderBy(k => k.Key))
            {
                if (kv.Key <= 0) continue;
                var data = kv.Value;
                int total = Manager.AllMembers.TryGetValue(kv.Key, out var members) ? members.Count : 0;
                int leaderRank = data.LeaderRank();
                string leader = members?.FirstOrDefault(m => m.Rank == leaderRank)?.Name ?? "";
                list.Add(new
                {
                    id = kv.Key,
                    name = Manager.GetName(kv.Key) ?? data.Name,
                    online = online.TryGetValue(kv.Key, out var o) ? o : 0,
                    total,
                    leader,
                    leaderRank,
                    ranks = data.Ranks.OrderBy(r => r.Key).Select(r => new { rank = r.Key, name = r.Value.Name }).ToList(),
                });
            }
            return list;
        }

        #endregion

        #region Remote events

        [RemoteEvent("admin.panel.open")]
        public void OnOpen(ExtPlayer player)
        {
            try
            {
                var characterData = GetAdmin(player);
                if (characterData == null)
                {
                    Trigger.ClientEvent(player, "client.adminpanel.forceClose");
                    return;
                }
                Send(player, "init", BuildInit(player, characterData));
                Send(player, "players", BuildPlayers(player, characterData));
            }
            catch (Exception e)
            {
                Log.Write($"OnOpen Exception: {e}");
            }
        }

        [RemoteEvent("admin.panel.request")]
        public void OnRequest(ExtPlayer player, string type, string json)
        {
            try
            {
                var characterData = GetAdmin(player);
                if (characterData == null) return;
                var args = ParseArgs(json);

                switch (type)
                {
                    case "players":
                        Send(player, "players", BuildPlayers(player, characterData));
                        break;
                    case "player":
                    {
                        if (!TryInt(args, "id", 0, ushort.MaxValue, out var id)) return;
                        var target = Main.GetPlayerByID(id);
                        object card = target != null && target.IsCharacterData() ? BuildPlayerCard(player, characterData, target) : null;
                        Send(player, "player", card);
                        break;
                    }
                    case "state":
                        Send(player, "state", BuildState(player, characterData));
                        break;
                    case "vehicles":
                        Send(player, "vehicles", BuildVehicles());
                        break;
                    case "curveh":
                        Send(player, "curveh", BuildCurrentVehicle(player));
                        break;
                    case "items":
                        Send(player, "items", BuildItems());
                        break;
                    case "fractions":
                        Send(player, "fractions", BuildFractions());
                        break;
                    case "points":
                        Send(player, "points", AdminPanelStore.GetPoints(characterData.UUID));
                        break;
                    case "logs":
                        SendLogs(player, args);
                        break;
                    case "reportThread": // лента диалога репорта
                    {
                        if (!TryInt(args, "rid", 0, int.MaxValue, out var rid)) return;
                        ReportDialogs.LoadThread(rid, (msgs, head) =>
                        {
                            if (!player.IsCharacterData()) return;
                            Send(player, "reportThread", new { rid, author = head?.Author ?? "", msgs = msgs.Select(ReportDialogs.Dto) });
                        });
                        break;
                    }
                    case "prices":
                        if (!AdminPanelPrices.HasAccess(player)) return;
                        Send(player, "prices", AdminPanelPrices.Build());
                        break;
                }
            }
            catch (Exception e)
            {
                Log.Write($"OnRequest({type}) Exception: {e}");
            }
        }

        [RemoteEvent("admin.panel.action")]
        public void OnAction(ExtPlayer player, string action, string json)
        {
            try
            {
                var characterData = GetAdmin(player);
                if (characterData == null) return;
                if (string.IsNullOrEmpty(action) || action.Length > 32) return;

                var now = DateTime.Now;
                if (LastAction.TryGetValue(player.Value, out var last) && (now - last).TotalMilliseconds < ActionCooldownMs)
                {
                    Error(player, "Слишком быстро");
                    return;
                }
                LastAction[player.Value] = now;

                var args = ParseArgs(json);
                HandleAction(player, characterData, action, args);
            }
            catch (Exception e)
            {
                Log.Write($"OnAction({action}) Exception: {e}");
            }
        }

        [ServerEvent(Event.PlayerDisconnected)]
        public void OnPlayerDisconnected(ExtPlayer player, DisconnectionType type, string reason)
        {
            try
            {
                LastAction.Remove(player.Value);
            }
            catch
            {
                // ignore
            }
        }

        #endregion

        #region Actions

        private static void HandleAction(ExtPlayer player, CharacterData characterData, string action, JObject args)
        {
            ExtPlayer target;
            switch (action)
            {
                // ===== Игроки =====
                case "tp":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "tp", target.Name);
                    Commands.CMD_teleport(player, target.Value);
                    return;
                case "metp":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "metp", target.Name);
                    Commands.CMD_teleportToMe(player, target.Value);
                    return;
                case "sp":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "sp", target.Name);
                    Commands.CMD_spectateMode(player, target.Value);
                    return;
                case "unsp":
                    Commands.CMD_unspectateMode(player);
                    return;
                case "heal":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "sethp 100", target.Name);
                    Admin.healTarget(player, target, 100);
                    RefreshCard(player, characterData, target);
                    return;
                case "revive":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "revive", target.Name);
                    Admin.reviveTarget(player, target);
                    RefreshCard(player, characterData, target);
                    return;
                case "givemoney":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "amount", 1, MaxGiveMoney, out var amount))
                    {
                        Error(player, $"Сумма от 1 до {MaxGiveMoney:N0}$");
                        return;
                    }
                    PanelLog(player, $"givemoney {amount}", target.Name);
                    Admin.giveMoney(player, target, amount);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "additem":
                    GiveItem(player, characterData, args);
                    return;
                case "givegun":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    var weapon = GetString(args, "weapon", 48);
                    if (!Enum.TryParse<ItemId>(weapon, false, out var wType) || !Enum.IsDefined(typeof(ItemId), wType)
                        || !Chars.Repository.ItemsInfo.ContainsKey(wType)
                        || (Chars.Repository.ItemsInfo[wType].functionType != newItemType.Weapons && Chars.Repository.ItemsInfo[wType].functionType != newItemType.MeleeWeapons))
                    {
                        Error(player, "Выберите оружие из списка");
                        return;
                    }
                    var serial = GetString(args, "serial", 9);
                    if (string.IsNullOrEmpty(serial)) serial = GenerateSerial();
                    if (!SerialRegex.IsMatch(serial))
                    {
                        Error(player, "Серийный номер: 9 латинских букв/цифр");
                        return;
                    }
                    PanelLog(player, $"givegun {wType} {serial}", target.Name);
                    Admin.giveTargetGun(player, target, wType.ToString(), serial);
                    return;
                }
                case "jail":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "minutes", 5, 10080, out var minutes))
                    {
                        Error(player, "Время тюрьмы: от 5 до 10080 минут");
                        return;
                    }
                    var reason = GetReason(player, args);
                    if (reason == null) return;
                    PanelLog(player, $"jail {minutes} {reason}", target.Name);
                    Admin.sendPlayerToDemorgan(player, target, minutes, reason);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "unjail":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "unjail", target.Name);
                    Admin.releasePlayerFromDemorgan(player, target);
                    RefreshCard(player, characterData, target);
                    return;
                case "mute":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "minutes", 5, 10080, out var minutes))
                    {
                        Error(player, "Время мута: от 5 до 10080 минут");
                        return;
                    }
                    var reason = GetReason(player, args);
                    if (reason == null) return;
                    PanelLog(player, $"mute {minutes} {reason}", target.Name);
                    Admin.mutePlayer(player, target, minutes, reason);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "unmute":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "unmute", target.Name);
                    Commands.CMD_muteTarget(player, target.Value);
                    RefreshCard(player, characterData, target);
                    return;
                case "warn":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    var reason = GetReason(player, args);
                    if (reason == null) return;
                    PanelLog(player, $"warn {reason}", target.Name);
                    Admin.warnPlayer(player, target, reason);
                    return;
                }
                case "kick":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    var reason = GetReason(player, args);
                    if (reason == null) return;
                    PanelLog(player, $"kick {reason}", target.Name);
                    Commands.CMD_kick(player, target.Value, reason);
                    return;
                }
                case "ban":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "days", 1, 3650, out var days))
                    {
                        Error(player, "Срок бана: от 1 до 3650 дней (3650 = навсегда)");
                        return;
                    }
                    var reason = GetReason(player, args);
                    if (reason == null) return;
                    bool hard = args["hard"]?.Type == JTokenType.Boolean && args["hard"].Value<bool>();
                    PanelLog(player, $"{(hard ? "hardban" : "ban")} {days} {reason}", target.Name);
                    if (hard) Admin.hardbanPlayer(player, target, days, reason);
                    else Admin.banPlayer(player, target, days, reason);
                    return;
                }
                case "setadmin":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (characterData.AdminLVL < 9)
                    {
                        Error(player, "Назначать администраторов из панели может только 9 уровень");
                        return;
                    }
                    if (!TryInt(args, "level", 1, 8, out var level))
                    {
                        Error(player, "Уровень администратора: от 1 до 8");
                        return;
                    }
                    var targetData = target.GetCharacterData();
                    if (targetData == null) return;
                    PanelLog(player, $"setadmin {level}", target.Name);
                    if (targetData.AdminLVL < 1)
                    {
                        Admin.setPlayerAdminGroup(player, target);
                        if (level > 1 && targetData.AdminLVL >= 1)
                            Admin.setPlayerAdminRank(player, target, level);
                    }
                    else Admin.setPlayerAdminRank(player, target, level);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "givevip":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "rank", 0, 5, out var rank) || !TryInt(args, "days", 1, 1095, out var days))
                    {
                        Error(player, "VIP: уровень 0-5, срок 1-1095 дней");
                        return;
                    }
                    PanelLog(player, $"givevip {rank} {days}", target.Name);
                    Admin.setPlayerVipLvl(player, target, rank, (ushort) days);
                    RefreshCard(player, characterData, target);
                    return;
                }

                // ===== Быстрые переключатели =====
                case "agm":
                    PanelLog(player, "agm");
                    Commands.CMD_enableGodmode(player);
                    Send(player, "state", BuildState(player, characterData));
                    return;
                case "hideme":
                    PanelLog(player, "hideme");
                    Commands.CMD_hideme(player);
                    Send(player, "state", BuildState(player, characterData));
                    return;
                case "hidenick":
                    PanelLog(player, "hidenick");
                    Commands.CMD_hidenick(player);
                    Send(player, "state", BuildState(player, characterData));
                    return;

                // ===== Транспорт =====
                case "veh":
                {
                    var model = GetString(args, "model", 32);
                    if (!ModelRegex.IsMatch(model))
                    {
                        Error(player, "Неверное название модели");
                        return;
                    }
                    TryInt(args, "color1", 0, 160, out var c1);
                    TryInt(args, "color2", 0, 160, out var c2);
                    PanelLog(player, $"veh {model}");
                    Commands.CMD_createVehicle(player, model, c1, c2);
                    return;
                }
                case "fixcar":
                    if (!player.IsInVehicle)
                    {
                        Error(player, "Сядьте в транспорт");
                        return;
                    }
                    PanelLog(player, "fixcar");
                    Commands.CMD_fixcar(player);
                    return;
                case "flip":
                {
                    var vehicle = player.IsInVehicle ? (ExtVehicle) player.Vehicle : GetNearestVehicle(player, 15f);
                    if (vehicle == null)
                    {
                        Error(player, "Рядом нет транспорта");
                        return;
                    }
                    PanelLog(player, $"flip {vehicle.Value}");
                    Commands.CMD_flipveh(player, vehicle.Value);
                    return;
                }
                case "delveh":
                    if (!player.IsInVehicle)
                    {
                        Error(player, "Сядьте в админ-транспорт, который нужно удалить");
                        return;
                    }
                    PanelLog(player, "delveh");
                    Commands.CMD_deleteThisAdminCar(player);
                    return;
                case "delmyveh":
                    PanelLog(player, "delmyveh");
                    Commands.CMD_Delmyveh(player);
                    return;
                case "afuel":
                {
                    if (!TryInt(args, "fuel", 1, 199, out var fuel))
                    {
                        Error(player, "Топливо: от 1 до 199 л");
                        return;
                    }
                    if (!player.IsInVehicle)
                    {
                        Error(player, "Сядьте в транспорт");
                        return;
                    }
                    PanelLog(player, $"afuel {fuel}");
                    Commands.CMD_setVehiclePetrol(player, fuel);
                    return;
                }

                // ===== Телепорты =====
                case "tpc":
                {
                    if (!TryFloat(args, "x", -20000f, 20000f, out var x) || !TryFloat(args, "y", -20000f, 20000f, out var y) || !TryFloat(args, "z", -500f, 5000f, out var z))
                    {
                        Error(player, "Неверные координаты");
                        return;
                    }
                    TeleportCoords(player, x, y, z, "coords");
                    return;
                }
                case "tppreset":
                {
                    if (!TryInt(args, "index", 0, Presets.Length - 1, out var index)) return;
                    var p = Presets[index];
                    TeleportCoords(player, p.X, p.Y, p.Z, p.Name);
                    return;
                }
                case "tppoint":
                {
                    var points = AdminPanelStore.GetPoints(characterData.UUID);
                    if (!TryInt(args, "index", 0, points.Count - 1, out var index)) return;
                    var p = points[index];
                    TeleportCoords(player, p.X, p.Y, p.Z, p.Name);
                    return;
                }
                case "mypos":
                {
                    if (!CommandsAccess.CanUseCmd(player, AdminCommands.Mypos)) return;
                    Commands.CMD_GetMyPosition(player);
                    Vector3 pos = player.IsInVehicle ? player.Vehicle.Position : player.Position;
                    float heading = player.IsInVehicle ? player.Vehicle.Rotation.Z : player.Rotation.Z;
                    Send(player, "mypos", new { x = Inv(pos.X), y = Inv(pos.Y), z = Inv(pos.Z), h = Inv(heading), dim = player.Dimension });
                    return;
                }
                case "savepoint":
                {
                    if (!CommandsAccess.CanUseCmd(player, AdminCommands.Tpc)) return;
                    var name = Main.BlockSymbols(Commands.RainbowExploit(GetString(args, "name", 32))).Trim();
                    if (name.Length < 1)
                    {
                        Error(player, "Введите название точки");
                        return;
                    }
                    var pos = player.Position;
                    if (!AdminPanelStore.AddPoint(characterData.UUID, new AdminPanelPoint { Name = name, X = pos.X, Y = pos.Y, Z = pos.Z, Dimension = player.Dimension }))
                    {
                        Error(player, $"Максимум {AdminPanelStore.MaxPointsPerAdmin} точек");
                        return;
                    }
                    Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Точка «{name}» сохранена", 3000);
                    Send(player, "points", AdminPanelStore.GetPoints(characterData.UUID));
                    return;
                }
                case "delpoint":
                {
                    if (!TryInt(args, "index", 0, AdminPanelStore.MaxPointsPerAdmin, out var index)) return;
                    AdminPanelStore.RemovePoint(characterData.UUID, index);
                    Send(player, "points", AdminPanelStore.GetPoints(characterData.UUID));
                    return;
                }

                // ===== Репорты =====
                case "report.take":
                {
                    if (!TryInt(args, "rid", 0, int.MaxValue, out var rid)) return;
                    ReportSys.ReportTake(player, rid);
                    return;
                }
                case "report.close":
                {
                    if (!TryInt(args, "rid", 0, int.MaxValue, out var rid)) return;
                    PanelLog(player, $"{action} #{rid}");
                    ReportSys.AdminClose(player, rid); // диалог закрыт администратором
                    return;
                }
                case "report.answer":
                {
                    if (!TryInt(args, "rid", 0, int.MaxValue, out var rid)) return;
                    string answer = Main.BlockSymbols(Commands.RainbowExploit(GetString(args, "text", MaxAnswerLength))).Trim();
                    if (answer.Length < 1)
                    {
                        Error(player, "Введите ответ");
                        return;
                    }
                    PanelLog(player, $"{action} #{rid}");
                    ReportSys.ReportSend(player, rid, answer);
                    return;
                }
                case "report.tp":
                case "report.metp":
                case "report.sp":
                {
                    if (!TryInt(args, "rid", 0, int.MaxValue, out var rid)) return;
                    PanelLog(player, $"{action} #{rid}");
                    ReportSys.ReportFunc(player, rid, action.Substring("report.".Length));
                    return;
                }

                // ===== Фракции =====
                case "setleader":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "frac", 1, 100, out var fracId) || Manager.GetFractionData(fracId) == null)
                    {
                        Error(player, "Фракция не найдена");
                        return;
                    }
                    PanelLog(player, $"setleader {fracId}", target.Name);
                    Admin.setFracLeader(player, target, fracId);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "delleader":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "delleader", target.Name);
                    Admin.delFracLeader(player, target);
                    RefreshCard(player, characterData, target);
                    return;
                case "delfrac":
                    if ((target = GetTarget(player, args)) == null) return;
                    PanelLog(player, "delfrac", target.Name);
                    Admin.delFrac(player, target);
                    RefreshCard(player, characterData, target);
                    return;
                case "setfracrank":
                    SetFractionRank(player, characterData, args);
                    return;

                // ===== Выдача =====
                case "givereds":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "amount", 1, MaxGiveReds, out var amount))
                    {
                        Error(player, $"UZC: от 1 до {MaxGiveReds:N0}");
                        return;
                    }
                    PanelLog(player, $"givereds {amount}", target.Name);
                    Admin.sendRedbucks(player, target, amount);
                    return;
                }
                case "giveexp":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "amount", 1, MaxGiveExp, out var amount))
                    {
                        Error(player, $"Опыт: от 1 до {MaxGiveExp}");
                        return;
                    }
                    PanelLog(player, $"giveexp {amount}", target.Name);
                    Commands.CMD_giveExp(player, target.Value, amount);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "givelvl":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "amount", 1, MaxGiveLvl, out var amount))
                    {
                        Error(player, $"Уровни: от 1 до {MaxGiveLvl}");
                        return;
                    }
                    PanelLog(player, $"givelvl {amount}", target.Name);
                    Commands.CMD_giveLvl(player, target.Value, amount);
                    RefreshCard(player, characterData, target);
                    return;
                }
                case "givecase":
                {
                    if ((target = GetTarget(player, args)) == null) return;
                    if (!TryInt(args, "caseid", 0, 2, out var caseId))
                    {
                        Error(player, "Кейс: 0, 1 или 2");
                        return;
                    }
                    PanelLog(player, $"givecase {caseId}", target.Name);
                    Admin.giveFreeCase(player, target, (byte) caseId);
                    return;
                }

                // ===== Сервер =====
                case "saveserver":
                    PanelLog(player, "saveserver");
                    Commands.CMD_SaveServer(player);
                    return;
                case "restart":
                    StartRestart(player, args);
                    return;
                case "restart.cancel":
                    CancelRestart(player);
                    return;
                case "global":
                {
                    var text = Main.BlockSymbols(Commands.RainbowExploit(GetString(args, "text", MaxGlobalLength))).Trim();
                    if (text.Length < 2)
                    {
                        Error(player, "Введите текст объявления");
                        return;
                    }
                    PanelLog(player, $"global {text}");
                    Admin.adminGlobal(player, text);
                    return;
                }
                case "payday":
                    PanelLog(player, "payday");
                    Commands.payDay(player);
                    return;
                case "prices.set":
                {
                    if (!AdminPanelPrices.HasAccess(player))
                    {
                        Error(player, "Только для директора");
                        return;
                    }
                    var key = GetString(args, "key", 64);
                    if (!TryInt(args, "value", 0, 10_000_000, out var value))
                    {
                        Error(player, "Значение: целое число от 0 до 10 000 000");
                        return;
                    }
                    var error = AdminPanelPrices.Set(key, value, out var oldText);
                    if (error != null)
                    {
                        Error(player, error);
                        return;
                    }
                    PanelLog(player, $"prices.set {key}: {oldText} -> {value}");
                    GameLog.Admin(player.Name, $"prices.set({key}, {oldText} -> {value})", "settings");
                    Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Сохранено: {key} = {value}", 3000);
                    Send(player, "prices", AdminPanelPrices.Build());
                    return;
                }
                case "moneymult":
                {
                    if (!TryInt(args, "value", 1, 5, out var value)) return;
                    PanelLog(player, $"moneymultiplier {value}");
                    Commands.CMD_MoneyMultiplier(player, value);
                    Send(player, "state", BuildState(player, characterData));
                    return;
                }
                case "expmult":
                {
                    if (!TryInt(args, "value", 1, 5, out var value)) return;
                    PanelLog(player, $"expmultiplier {value}");
                    Commands.CMD_expmultiplier(player, value);
                    Send(player, "state", BuildState(player, characterData));
                    return;
                }
                case "weather":
                {
                    if (!TryInt(args, "value", -1, 14, out var value)) return;
                    PanelLog(player, $"sw {value}");
                    Commands.CMD_setWeather(player, value);
                    return;
                }
                case "time":
                {
                    if (!TryInt(args, "h", -1, 23, out var h) || !TryInt(args, "m", -1, 59, out var m)) return;
                    PanelLog(player, $"st {h} {m}");
                    Commands.CMD_setTime(player, (short) h, (short) m, (short) (h == -1 ? -1 : 0));
                    return;
                }
            }
        }

        private static void RefreshCard(ExtPlayer player, CharacterData characterData, ExtPlayer target)
        {
            try
            {
                if (target == null || !target.IsCharacterData())
                {
                    Send(player, "player", null);
                    return;
                }
                Send(player, "player", BuildPlayerCard(player, characterData, target));
            }
            catch (Exception e)
            {
                Log.Write($"RefreshCard Exception: {e}");
            }
        }

        private static void TeleportCoords(ExtPlayer player, float x, float y, float z, string label)
        {
            PanelLog(player, $"tpc {label} ({Inv(x)}, {Inv(y)}, {Inv(z)})");
            // Через тот же обработчик, что и /tpc: проверка прав + AdminLog.
            Commands.CMD_tpCoord(player, $"{Inv(x)} {Inv(y)} {Inv(z)}");
        }

        /// <summary>Текущий / ближайший (15 м) транспорт: номер (вкладка «Транспорт» показывает табличкой), модель, владелец</summary>
        private static object BuildCurrentVehicle(ExtPlayer player)
        {
            var vehicle = player.IsInVehicle ? (ExtVehicle) player.Vehicle : GetNearestVehicle(player, 15f);
            if (vehicle == null) return null;
            var vehicleLocalData = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleLocalData(vehicle);
            var number = vehicleLocalData?.NumberPlate ?? vehicle.NumberPlate ?? "";
            var vehicleData = VehicleManager.GetVehicleToNumber(number);
            return new
            {
                number,
                formatted = Plates.Format(number),
                model = vehicleData?.Model ?? vehicle.Model.ToString(),
                holder = vehicleData?.Holder ?? "",
                sqlId = vehicleData?.SqlId ?? 0,
                access = vehicleLocalData?.Access.ToString() ?? "",
                inVehicle = player.IsInVehicle,
            };
        }

        private static ExtVehicle GetNearestVehicle(ExtPlayer player, float radius)
        {
            ExtVehicle nearest = null;
            float best = radius;
            uint dim = player.Dimension;
            foreach (var veh in RAGE.Entities.Vehicles.All.Cast<ExtVehicle>())
            {
                if (veh == null || veh.Dimension != dim) continue;
                float dist = veh.Position.DistanceTo(player.Position);
                if (dist <= best)
                {
                    best = dist;
                    nearest = veh;
                }
            }
            return nearest;
        }

        private static string GenerateSerial()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789";
            var arr = new char[9];
            for (int i = 0; i < arr.Length; i++) arr[i] = chars[Main.rnd.Next(chars.Length)];
            return new string(arr);
        }

        /// <summary>
        /// Выдача предмета другому игроку. Чат-команда /additem выдаёт только себе, поэтому здесь
        /// повторяем её логику для цели с той же проверкой прав (AdminCommands.Additem) и логом в adminlog.
        /// </summary>
        private static void GiveItem(ExtPlayer player, CharacterData characterData, JObject args)
        {
            if (!CommandsAccess.CanUseCmd(player, AdminCommands.Additem)) return;
            var target = GetTarget(player, args);
            if (target == null) return;
            var targetData = target.GetCharacterData();
            if (targetData == null) return;

            var itemName = GetString(args, "item", 48);
            if (!Enum.TryParse<ItemId>(itemName, false, out var itemId) || !Enum.IsDefined(typeof(ItemId), itemId)
                || (int) itemId <= 0 || itemId == ItemId.Debug || itemId == ItemId.CarCoupon
                || !Chars.Repository.ItemsInfo.ContainsKey(itemId))
            {
                Error(player, "Выберите предмет из списка");
                return;
            }
            var info = Chars.Repository.ItemsInfo[itemId];
            if (info.functionType == newItemType.Weapons || info.functionType == newItemType.MeleeWeapons || info.functionType == newItemType.Clothes)
            {
                Error(player, "Оружие выдаётся через «Выдать оружие»");
                return;
            }
            if (!TryInt(args, "count", 1, MaxItemCount, out var count))
            {
                Error(player, $"Количество: от 1 до {MaxItemCount}");
                return;
            }
            var data = GetString(args, "data", 64);
            if (!ItemDataRegex.IsMatch(data))
            {
                Error(player, "Недопустимые символы в данных предмета");
                return;
            }

            if (Chars.Repository.isFreeSlots(target, itemId, count, false) != 0)
            {
                Error(player, "У игрока нет места в инвентаре");
                return;
            }

            int result = Chars.Repository.AddNewItem(target, $"char_{targetData.UUID}", "inventory", itemId, count, data);
            if (result == -1)
            {
                Error(player, "Не удалось выдать предмет");
                return;
            }
            PanelLog(player, $"additem {itemId} x{count}", target.Name);
            Admin.AdminLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) выдал {info.Name} x{count} игроку {target.Name} ({target.Value})");
            GameLog.Admin(player.Name, $"additem({itemId},{count},{data})", target.Name);
            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы выдали {target.Name} {info.Name} x{count}", 3000);
        }

        /// <summary>
        /// Установка ранга во фракции администратором (аналога чат-команды нет; права — как у /setleader).
        /// Лидерский ранг выдаётся только через /setleader.
        /// </summary>
        private static void SetFractionRank(ExtPlayer player, CharacterData characterData, JObject args)
        {
            if (!CommandsAccess.CanUseCmd(player, AdminCommands.Setleader)) return;
            var target = GetTarget(player, args);
            if (target == null) return;
            var member = target.GetFractionMemberData();
            if (member == null)
            {
                Error(player, "Игрок не состоит во фракции");
                return;
            }
            var fractionData = Manager.GetFractionData(member.Id);
            if (fractionData == null) return;
            int leaderRank = fractionData.LeaderRank();
            if (!TryInt(args, "rank", 1, leaderRank - 1, out var rank) || !fractionData.Ranks.ContainsKey(rank))
            {
                Error(player, $"Ранг: от 1 до {leaderRank - 1} (лидер — через «Назначить лидером»)");
                return;
            }
            if (member.Rank >= leaderRank)
            {
                Error(player, "Игрок — лидер фракции. Сначала снимите лидерство");
                return;
            }
            int oldRank = member.Rank;
            if (!Fractions.Player.Repository.SetRank(member.Id, target.GetUUID(), rank))
            {
                Error(player, "Не удалось изменить ранг");
                return;
            }
            var rankName = Manager.GetFractionRankName(member.Id, rank);
            PanelLog(player, $"setfracrank {member.Id} {oldRank}->{rank}", target.Name);
            Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) изменил ранг {target.Name} ({target.Value}) во фракции {Manager.GetName(member.Id)}: {oldRank} -> {rank}");
            GameLog.Admin(player.Name, $"setFracRank({member.Id},{oldRank}->{rank})", target.Name);
            Notify.Send(target, NotifyType.Info, NotifyPosition.BottomCenter, $"Администратор {player.Name} установил Вам ранг {rankName}", 5000);
            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Ранг {target.Name} изменён на {rankName}", 3000);
            RefreshCard(player, characterData, target);
        }

        #endregion

        #region Restart countdown

        private static string restartTimer = null;
        private static int restartLeft = 0;
        private static string restartBy = "";
        private static string restartReason = "";

        private static void StartRestart(ExtPlayer player, JObject args)
        {
            if (!CommandsAccess.CanUseCmd(player, AdminCommands.Restart)) return;
            if (restartTimer != null)
            {
                Error(player, "Перезагрузка уже запланирована");
                return;
            }
            if (!TryInt(args, "minutes", 1, 30, out var minutes))
            {
                Error(player, "Отсчёт: от 1 до 30 минут");
                return;
            }
            var reason = Main.BlockSymbols(Commands.RainbowExploit(GetString(args, "reason", 100))).Trim();
            if (reason.Length < 2) reason = "Происходит плановая перезагрузка сервера!";

            restartLeft = minutes * 60;
            restartBy = player.Name;
            restartReason = reason;
            PanelLog(player, $"restart {minutes}m {reason}");
            GameLog.Admin(player.Name, $"restartCountdown({minutes}m, {reason})", "");
            Admin.AdminsLog(1, $"{player.Name} ({player.Value}) запустил перезагрузку сервера через {minutes} мин.", 1, "#FF0000", false);
            AnnounceRestart();
            restartTimer = Timers.Start(1000, RestartTick, true);
        }

        private static void CancelRestart(ExtPlayer player)
        {
            if (!CommandsAccess.CanUseCmd(player, AdminCommands.Restart)) return;
            if (restartTimer == null)
            {
                Error(player, "Перезагрузка не запланирована");
                return;
            }
            Timers.Stop(restartTimer);
            restartTimer = null;
            restartLeft = 0;
            PanelLog(player, "restart.cancel");
            GameLog.Admin(player.Name, "restartCancel", "");
            NAPI.Chat.SendChatMessageToAll($"{CommandsAccess.AdminPrefixChat}{player.Name.Replace('_', ' ')}: перезагрузка сервера отменена.");
        }

        private static void RestartTick()
        {
            try
            {
                if (restartTimer == null) return;
                restartLeft--;
                if (restartLeft <= 0)
                {
                    Timers.Stop(restartTimer);
                    restartTimer = null;
                    Admin.stopServer(restartBy, restartReason);
                    return;
                }
                if (restartLeft % 60 == 0 || restartLeft == 30 || restartLeft == 15 || restartLeft <= 5)
                    AnnounceRestart();
            }
            catch (Exception e)
            {
                Log.Write($"RestartTick Exception: {e}");
            }
        }

        private static void AnnounceRestart()
        {
            string left = restartLeft >= 60 ? $"{restartLeft / 60} мин." : $"{restartLeft} сек.";
            NAPI.Chat.SendChatMessageToAll($"{CommandsAccess.AdminPrefixChat}{restartBy.Replace('_', ' ')}: перезагрузка сервера через {left} {restartReason}");
        }

        #endregion

        #region Logs

        private static void SendLogs(ExtPlayer player, JObject args)
        {
            if (!CommandsAccess.CanUseCmd(player, AdminCommands.Alog)) return;
            TryInt(args, "limit", 10, 300, out var limit);
            if (limit == 0) limit = 100;
            var filter = GetString(args, "filter", 48);
            var panelEntries = AdminPanelStore.GetLog(limit)
                .Where(e => filter.Length == 0
                            || e.Admin.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                            || e.Action.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                            || e.Target.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(e => new { time = e.Time.ToString("dd.MM HH:mm:ss"), admin = e.Admin, action = e.Action, player = e.Target })
                .ToList();

            Trigger.SetTask(async () =>
            {
                var dbEntries = new List<object>();
                try
                {
                    var logDb = MySQL.LogDB.Replace("`", "");
                    using var cmd = new MySqlCommand();
                    var where = "";
                    if (filter.Length > 0)
                    {
                        where = "WHERE `admin` LIKE @f OR `player` LIKE @f OR `action` LIKE @f ";
                        cmd.Parameters.AddWithValue("@f", $"%{filter}%");
                    }
                    cmd.CommandText = $"SELECT `time`,`admin`,`action`,`player` FROM `{logDb}`.`adminlog` {where}ORDER BY `time` DESC LIMIT @limit";
                    cmd.Parameters.AddWithValue("@limit", limit);
                    using DataTable result = await MySQL.QueryReadAsync(cmd);
                    if (result != null)
                    {
                        foreach (DataRow row in result.Rows)
                        {
                            dbEntries.Add(new
                            {
                                time = Convert.ToDateTime(row["time"]).ToString("dd.MM HH:mm:ss"),
                                admin = row["admin"].ToString(),
                                action = row["action"].ToString(),
                                player = row["player"].ToString(),
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Write($"SendLogs DB Exception: {e}");
                }

                Trigger.SetMainTask(() =>
                {
                    if (!player.IsCharacterData()) return;
                    Send(player, "logs", new { panel = panelEntries, db = dbEntries });
                });
            });
        }

        #endregion
    }
}
