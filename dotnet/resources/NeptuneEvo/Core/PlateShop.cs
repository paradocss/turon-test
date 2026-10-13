using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Functions;
using NeptuneEvo.GUI;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.PedSystem.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core
{
    /// <summary>
    /// Точка «Регистрация автономеров» у Mission Row PD: номер физлица (01 D 899 RB) за игровые $.
    /// Черновик — SessionData.PlateDraft; номер резервируется только при «Сохранить в инвентарь» (предмет ItemId.VehicleNumber).
    /// События: server.plates.open / region(code) / spin(what) / save / install(sqlId, number) / close → client.plates.open / update / close.
    /// </summary>
    class PlateShop : Script
    {
        private static readonly nLog Log = new nLog("Core.PlateShop");

        private static readonly Vector3 PedPos = new Vector3(427.9, -970.4, 29.71);
        private const float PedRot = 180f;

        public static void Init()
        {
            try
            {
                PedSystem.Repository.CreateQuest("s_m_y_cop_01", PedPos, PedRot, title: "~y~NPC~w~ Шерзод Каримов\nРегистрация автономеров",
                    colShapeEnums: ColShapeEnums.PlateShop, pedBlipData: new PedBlipData
                    {
                        BlipId = 225,
                        BlipName = "Регистрация автономеров",
                        BlipColor = 3
                    });
            }
            catch (Exception e)
            {
                Log.Write($"Init Exception: {e.ToString()}");
            }
        }

        private static Redage.SDK.Models.PlatesPrices Prices => Plates.Config;

        // ───────── Данные для CEF ─────────

        private static object DraftJson(PlateDraft draft)
        {
            if (draft == null) return null;
            return new
            {
                kind = draft.Kind == PlateKind.Private ? "private" : "legal",
                region = draft.Region,
                letters = draft.Letters,
                digits = draft.Digits,
                number = draft.Number,
                spins = draft.Spins,
                paid = draft.Paid,
            };
        }

        private static List<object> MyCars(ExtPlayer player)
        {
            var list = new List<object>();
            foreach (var number in VehicleManager.GetVehiclesCarNumberToPlayer(player.Name))
            {
                var vehicleData = VehicleManager.GetVehicleToNumber(number);
                if (vehicleData == null) continue;
                var spawned = NeptuneEvo.VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
                var inGarage = spawned != null && spawned.GetVehicleLocalData()?.Access == VehicleAccess.Garage;
                list.Add(new { sqlId = vehicleData.SqlId, model = vehicleData.Model, number, spawned = spawned != null, inGarage });
            }
            return list;
        }

        /// <summary>Номера-предметы в инвентаре и быстрых слотах игрока</summary>
        public static List<string> MyPlates(ExtPlayer player)
        {
            var result = new List<string>();
            var characterData = player.GetCharacterData();
            if (characterData == null) return result;
            var locationName = $"char_{characterData.UUID}";
            if (!Chars.Repository.ItemsData.TryGetValue(locationName, out var locations)) return result;
            foreach (var location in new[] { "inventory", "fastSlots" })
            {
                if (!locations.TryGetValue(location, out var items)) continue;
                foreach (var item in items.Values)
                    if (item != null && item.ItemId == ItemId.VehicleNumber && !string.IsNullOrEmpty(item.Data))
                        result.Add(item.Data);
            }
            return result;
        }

        private static object State(ExtPlayer player)
        {
            var sessionData = player.GetSessionData();
            var characterData = player.GetCharacterData();
            var prices = Prices;
            return new
            {
                draft = DraftJson(sessionData?.PlateDraft),
                regions = (prices.Regions ?? new string[0][]).Where(r => r != null && r.Length > 1).Select(r => new { code = r[0], name = r[1] }).ToList(),
                prices = new
                {
                    spinDigits = prices.SpinDigitsMoney,
                    spinLetters = prices.SpinLettersMoney,
                    regionChange = prices.RegionChangeMoney,
                    registration = prices.RegistrationMoney,
                },
                money = characterData?.Money ?? 0,
                myCars = MyCars(player),
                myPlates = MyPlates(player),
            };
        }

        private static void SendUpdate(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "client.plates.update", JsonConvert.SerializeObject(State(player)));
        }

        // ───────── Открытие ─────────

        [Interaction(ColShapeEnums.PlateShop)]
        public static void OnInteraction(ExtPlayer player)
        {
            Open(player);
        }

        [RemoteEvent("server.plates.open")]
        public void OnOpen(ExtPlayer player)
        {
            Open(player);
        }

        private static void Open(ExtPlayer player)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                var sessionData = player.GetSessionData();
                if (sessionData == null) return;
                if (!FunctionsAccess.IsWorking("plateShop"))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
                    return;
                }

                // Первый вариант при открытии — бесплатно (черновик живёт в сессии до сохранения)
                if (sessionData.PlateDraft == null)
                {
                    var number = Plates.Generate(PlateKind.Private, Plates.DefaultRegion);
                    if (number == null)
                    {
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Свободных номеров нет, попробуйте позже", 3000);
                        return;
                    }
                    var parts = Plates.Parse(number);
                    sessionData.PlateDraft = new PlateDraft { Kind = PlateKind.Private, Region = parts.Region, Letters = parts.Letters, Digits = parts.Digits };
                }

                Trigger.ClientEvent(player, "client.plates.open", JsonConvert.SerializeObject(State(player)));
            }
            catch (Exception e)
            {
                Log.Write($"Open Exception: {e.ToString()}");
            }
        }

        [RemoteEvent("server.plates.close")]
        public void OnClose(ExtPlayer player)
        {
            try
            {
                Trigger.ClientEvent(player, "client.plates.close");
            }
            catch (Exception e)
            {
                Log.Write($"OnClose Exception: {e.ToString()}");
            }
        }

        // ───────── Черновик ─────────

        private static PlateDraft GetDraft(ExtPlayer player)
        {
            if (!player.IsCharacterData()) return null;
            var sessionData = player.GetSessionData();
            var draft = sessionData?.PlateDraft;
            if (draft == null || draft.Kind != PlateKind.Private)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сначала откройте регистрацию номеров", 3000);
                return null;
            }
            return draft;
        }

        private static bool Pay(ExtPlayer player, int price, string log)
        {
            if (price <= 0) return true;
            if (UpdateData.CanIChange(player, price, true) != 255) return false;
            var characterData = player.GetCharacterData();
            if (characterData == null) return false;
            Wallet.Change(player, -price);
            GameLog.Money($"player({characterData.UUID})", "server", price, log);
            return true;
        }

        [RemoteEvent("server.plates.region")]
        public void OnRegion(ExtPlayer player, string code)
        {
            try
            {
                var draft = GetDraft(player);
                if (draft == null) return;
                code = Plates.Normalize(code);
                if (!Plates.IsRegion(code) || code == draft.Region) return;

                // Новый регион с теми же буквами/цифрами может быть занят — тогда цифры перекручиваем в той же цене
                var number = Plates.Build(PlateKind.Private, code, draft.Letters, draft.Digits);
                var digits = draft.Digits;
                if (Plates.IsTaken(number))
                {
                    number = Plates.Generate(PlateKind.Private, code, draft.Letters);
                    if (number == null) return;
                    digits = Plates.Parse(number).Digits;
                }

                if (!Pay(player, Prices.RegionChangeMoney, $"plateRegion({draft.Region}->{code})")) return;
                draft.Region = code;
                draft.Digits = digits;
                SendUpdate(player);
            }
            catch (Exception e)
            {
                Log.Write($"OnRegion Exception: {e.ToString()}");
            }
        }

        [RemoteEvent("server.plates.spin")]
        public void OnSpin(ExtPlayer player, string what)
        {
            try
            {
                var draft = GetDraft(player);
                if (draft == null) return;
                bool letters = what == "letters";
                int price = letters ? Prices.SpinLettersMoney : Prices.SpinDigitsMoney;

                var number = letters
                    ? Plates.Generate(PlateKind.Private, draft.Region, null, draft.Digits)
                    : Plates.Generate(PlateKind.Private, draft.Region, draft.Letters);
                if (number == null)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Свободных вариантов нет, попробуйте другой регион", 3000);
                    return;
                }
                if (!Pay(player, price, $"plateSpin({(letters ? "letters" : "digits")})")) return;

                var parts = Plates.Parse(number);
                draft.Letters = parts.Letters;
                draft.Digits = parts.Digits;
                draft.Spins++;
                SendUpdate(player);
            }
            catch (Exception e)
            {
                Log.Write($"OnSpin Exception: {e.ToString()}");
            }
        }

        [RemoteEvent("server.plates.save")]
        public void OnSave(ExtPlayer player)
        {
            try
            {
                var draft = GetDraft(player);
                if (draft == null) return;
                var characterData = player.GetCharacterData();
                if (characterData == null) return;
                var sessionData = player.GetSessionData();

                var number = draft.Number;
                if (!Plates.IsValid(number, PlateKind.Private) || Plates.IsTaken(number))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот номер уже занят — перекрутите его", 3000);
                    return;
                }
                if (UpdateData.CanIChange(player, Prices.RegistrationMoney, true) != 255) return;
                if (Chars.Repository.isFreeSlots(player, ItemId.VehicleNumber, 1) != 0) return;

                if (!Pay(player, Prices.RegistrationMoney, $"plateRegistration({number})")) return;
                Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", ItemId.VehicleNumber, 1, number);
                GameLog.Money($"player({characterData.UUID})", "plates", Prices.RegistrationMoney, $"plateSave({number}, spins {draft.Spins})");
                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Номер {Plates.Format(number)} зарегистрирован и добавлен в инвентарь", 4000);

                // Следующий черновик — бесплатно, как при открытии
                sessionData.PlateDraft = null;
                var next = Plates.Generate(PlateKind.Private, draft.Region);
                if (next != null)
                {
                    var parts = Plates.Parse(next);
                    sessionData.PlateDraft = new PlateDraft { Kind = PlateKind.Private, Region = parts.Region, Letters = parts.Letters, Digits = parts.Digits };
                }
                SendUpdate(player);
            }
            catch (Exception e)
            {
                Log.Write($"OnSave Exception: {e.ToString()}");
            }
        }

        // ───────── Установка на машину ─────────

        /// <summary>
        /// Установить номер-предмет (location/index) на машину: старый номер машины остаётся в этом же предмете.
        /// Общий путь для радиального меню (Selecting case 12), использования предмета (ItemsUse) и окна регистрации.
        /// </summary>
        public static bool InstallFromItem(ExtPlayer player, string location, int index, ExtVehicle vehicle, bool animate = true)
        {
            try
            {
                if (!player.IsCharacterData() || vehicle == null) return false;
                var vehicleLocalData = vehicle.GetVehicleLocalData();
                if (vehicleLocalData == null) return false;
                var oldNum = vehicleLocalData.NumberPlate;
                var vehicleData = VehicleManager.GetVehicleToNumber(oldNum);
                return Install(player, location, index, vehicleData, animate);
            }
            catch (Exception e)
            {
                Log.Write($"InstallFromItem Exception: {e.ToString()}");
                return false;
            }
        }

        private static bool Install(ExtPlayer player, string location, int index, VehicleData.Models.VehicleData vehicleData, bool animate)
        {
            if (vehicleData == null || !vehicleData.Holder.Equals(player.Name))
            {
                Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Сменить можно только на своем авто", 3000);
                return false;
            }
            var item = Chars.Repository.GetItemData(player, location, index);
            if (item == null || item.ItemId != ItemId.VehicleNumber || string.IsNullOrEmpty(item.Data))
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Номерной знак не найден", 2000);
                return false;
            }

            var oldNum = vehicleData.Number;
            var newNum = Plates.Normalize(item.Data);
            // Номер предмета зарезервирован самим предметом (OnAddItem → VehicleNumbers); старый остаётся занятым — уходит в предмет
            var error = VehicleManager.RenameNumber(vehicleData, newNum, freeOld: false, allowReserved: true);
            if (error != null)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error, 3000);
                return false;
            }

            item.Data = oldNum;
            Chars.Repository.SetItemData(player, location, index, item, true);
            GameLog.Items($"player({player.GetCharacterData()?.UUID})", "plateInstall", (int)ItemId.VehicleNumber, 1, $"{oldNum} -> {newNum} (#{vehicleData.SqlId})");
            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Номер {Plates.Format(newNum)} установлен, старый номер {Plates.Format(oldNum)} — в инвентаре", 4000);

            if (animate)
            {
                Trigger.PlayAnimation(player, "mini@safe_cracking", "idle_base", 39);
                Commands.RPChat("sme", player, "меняет номера");
                Trigger.ClientEvent(player, "fullblockMove", true);
                Trigger.ClientEvent(player, "freeze", true);
                NAPI.Task.Run(() =>
                {
                    if (!player.IsCharacterData()) return;
                    Trigger.StopAnimation(player);
                    Trigger.ClientEvent(player, "fullblockMove", false);
                    Trigger.ClientEvent(player, "freeze", false);
                }, 3500);
            }
            return true;
        }

        [RemoteEvent("server.plates.install")]
        public void OnInstall(ExtPlayer player, int sqlId, string number)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                number = Plates.Normalize(number);
                var vehicleData = VehicleManager.GetVehicleToAutoId(sqlId);
                if (vehicleData == null || !vehicleData.Holder.Equals(player.Name))
                {
                    Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Сменить можно только на своем авто", 3000);
                    return;
                }
                // Предмет-номер с таким Data в инвентаре или быстрых слотах
                var itemStruct = Chars.Repository.isItem(player, "inventory", ItemId.VehicleNumber, number)
                                 ?? Chars.Repository.isItem(player, "fastSlots", ItemId.VehicleNumber, number);
                if (itemStruct == null)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этого номера нет в инвентаре", 3000);
                    return;
                }
                if (Install(player, itemStruct.Location, itemStruct.Index, vehicleData, animate: false))
                    SendUpdate(player);
            }
            catch (Exception e)
            {
                Log.Write($"OnInstall Exception: {e.ToString()}");
            }
        }
    }
}
