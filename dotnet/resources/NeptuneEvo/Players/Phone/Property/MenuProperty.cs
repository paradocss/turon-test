using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.Players.Phone.Messages.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Property
{
    /// <summary>
    /// Главное меню → Персонаж → Имущество (src_cef/src/views/mainmenu/screens/char/CharProperty.svelte).
    /// Налог списывается каждый час (Main.cs payDayTrigger) со счёта дома/бизнеса; баланс ниже нуля — имущество изымается.
    /// Пополнение — те же правила, что у банкомата (MoneySystem/Bank.cs, ATM case 2/3): не больше, чем на 7/14/21/28 дней
    /// по уровню VIP. Продажа — те же диалоги HOUSE_SELL_TOGOV / BIZ_SELL_TOGOV, что у телефона.
    /// </summary>
    public class MenuProperty : Script
    {
        private static readonly nLog Log = new nLog("Players.Phone.Property.MenuProperty");

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> LastPay = new System.Collections.Concurrent.ConcurrentDictionary<int, DateTime>();

        public static int TaxDays(int vipLvl) => vipLvl == 2 ? 14 : vipLvl == 3 ? 21 : (vipLvl == 4 || vipLvl == 5) ? 28 : 7;
        public static int HouseTaxHour(Houses.House house) => Convert.ToInt32(house.Price / 100 * HouseManager.HouseTax);
        public static int BizTaxHour(Business biz) => Convert.ToInt32(biz.SellPrice / 100 * biz.Tax);

        [RemoteEvent("server.mainmenu.prop")]
        public void Load(ExtPlayer player)
        {
            try
            {
                var sessionData = player.GetSessionData();
                var accountData = player.GetAccountData();
                var characterData = player.GetCharacterData();
                if (sessionData == null || accountData == null || characterData == null)
                    return;

                var days = TaxDays(accountData.VipLvl);
                var list = new List<object>();

                var house = HouseManager.GetHouse(player);
                if (house != null)
                {
                    var own = house.Owner == sessionData.Name;
                    var garage = house.GetGarageData();
                    var tax = HouseTaxHour(house);
                    var balance = MoneySystem.Bank.GetBalance(house.BankID);
                    var cars = new List<object>();
                    if (garage != null)
                    {
                        foreach (var number in house.GetVehiclesCarAndAirNumber())
                        {
                            var v = VehicleManager.GetVehicleToNumber(number);
                            if (v != null && garage.IsGarageToNumber(v.SqlId))
                                cars.Add(new { n = number, m = v.Model });
                        }
                    }
                    list.Add(new
                    {
                        kind = "house",
                        id = house.ID,
                        own,
                        type = house.Type >= 0 && house.Type < HouseManager.HouseTypeList.Count ? HouseManager.HouseTypeList[house.Type].Name : "",
                        park = house.Type == 7,
                        pos = new[] { house.Position.X, house.Position.Y, house.Position.Z },
                        price = house.Price,
                        sell = own ? MoneySystem.Wallet.GetPriceToVip(player, house.Price) : 0,
                        tax,
                        balance,
                        max = (long)tax * 24 * days,
                        mates = house.Roommates.Count,
                        slots = garage != null && GarageManager.GarageTypes.ContainsKey(garage.Type) ? GarageManager.GarageTypes[garage.Type].MaxCars : 0,
                        cars,
                    });
                }

                foreach (var bizId in characterData.BizIDs)
                {
                    if (!BusinessManager.BizList.ContainsKey(bizId))
                        continue;
                    var biz = BusinessManager.BizList[bizId];
                    var tax = BizTaxHour(biz);
                    list.Add(new
                    {
                        kind = "biz",
                        id = biz.ID,
                        own = true,
                        type = biz.Type >= 0 && biz.Type < BusinessManager.BusinessTypeNames.Length ? BusinessManager.BusinessTypeNames[biz.Type] : "",
                        addr = biz.Address ?? "",
                        pos = new[] { biz.EnterPoint.X, biz.EnterPoint.Y, biz.EnterPoint.Z },
                        price = biz.SellPrice,
                        sell = MoneySystem.Wallet.GetPriceToVip(player, biz.SellPrice),
                        tax,
                        balance = MoneySystem.Bank.GetBalance(biz.BankID),
                        max = (long)tax * 24 * days,
                        income = biz.Pribil,
                        costs = biz.Zatratq,
                    });
                }

                Trigger.ClientEvent(player, "client.mainmenu.prop", JsonConvert.SerializeObject(new
                {
                    list,
                    days,
                    cash = characterData.Money,
                    bank = MoneySystem.Bank.GetBalance(characterData.Bank),
                }));
            }
            catch (Exception e)
            {
                Log.Write($"Load Exception: {e}");
            }
        }

        /// <summary>Внести налог: kind house|biz, src cash|bank. Сумма урезается до лимита банкомата.</summary>
        [RemoteEvent("server.mainmenu.prop.pay")]
        public void Pay(ExtPlayer player, string kind, int id, int amount, string src)
        {
            try
            {
                var sessionData = player.GetSessionData();
                var accountData = player.GetAccountData();
                var characterData = player.GetCharacterData();
                if (sessionData == null || accountData == null || characterData == null)
                    return;
                if (amount <= 0)
                    return;
                // не чаще раза в секунду
                if (LastPay.TryGetValue(player.Value, out var last) && (DateTime.Now - last).TotalSeconds < 1)
                    return;
                LastPay[player.Value] = DateTime.Now;

                int bankId, tax;
                if (kind == "house")
                {
                    var house = HouseManager.GetHouse(player, true);
                    if (house == null || house.ID != id) { Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет этого дома", 3000); return; }
                    bankId = house.BankID;
                    tax = HouseTaxHour(house);
                }
                else if (kind == "biz")
                {
                    if (!characterData.BizIDs.Contains(id) || !BusinessManager.BizList.ContainsKey(id)) { Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000); return; }
                    var biz = BusinessManager.BizList[id];
                    bankId = biz.BankID;
                    tax = BizTaxHour(biz);
                }
                else return;

                if (!MoneySystem.Bank.Accounts.ContainsKey(bankId) || tax <= 0)
                    return;

                var max = (long)tax * 24 * TaxDays(accountData.VipLvl);
                var balance = MoneySystem.Bank.GetBalance(bankId);
                long pay = Math.Min(amount, max - balance);
                if (pay <= 0)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Налог уже оплачен на максимум — {TaxDays(accountData.VipLvl)} дн.", 3000);
                    return;
                }

                bool ok;
                if (src == "bank")
                {
                    ok = MoneySystem.Bank.GetBalance(characterData.Bank) >= pay && MoneySystem.Bank.Transfer(characterData.Bank, bankId, pay);
                    if (ok) GameLog.Money($"bank({characterData.Bank})", $"bank({bankId})", pay, kind == "house" ? "menuTaxHouse" : "menuTaxBiz");
                }
                else
                {
                    using (Persistence.PersistenceService.Atomic())
                    {
                        ok = MoneySystem.Wallet.Change(player, -(int)pay);
                        if (ok && !MoneySystem.Bank.Change(bankId, +pay))
                        {
                            MoneySystem.Wallet.Change(player, +(int)pay);
                            ok = false;
                        }
                    }
                    if (ok) GameLog.Money($"player({characterData.UUID})", $"bank({bankId})", pay, kind == "house" ? "menuTaxHouse" : "menuTaxBiz");
                }

                if (!ok)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
                    return;
                }
                Messages.Repository.AddSystemMessage(player, (int)DefaultNumber.Bank,
                    $"Налог за {(kind == "house" ? "дом" : "бизнес")} оплачен: ${MoneySystem.Wallet.Format(pay)}. На счету ${MoneySystem.Wallet.Format(balance + pay)} из ${MoneySystem.Wallet.Format(max)}.", DateTime.Now);
                Load(player);
            }
            catch (Exception e)
            {
                Log.Write($"Pay Exception: {e}");
            }
        }

        /// <summary>Продать государству: открывает тот же диалог подтверждения, что телефон</summary>
        [RemoteEvent("server.mainmenu.prop.sell")]
        public void Sell(ExtPlayer player, string kind, int id)
        {
            try
            {
                var sessionData = player.GetSessionData();
                var characterData = player.GetCharacterData();
                if (sessionData == null || characterData == null)
                    return;

                if (kind == "house")
                {
                    var house = HouseManager.GetHouse(player, true);
                    if (house == null || house.ID != id) { Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет этого дома", 3000); return; }
                    var price = MoneySystem.Wallet.GetPriceToVip(player, house.Price);
                    Trigger.ClientEvent(player, "openDialog", "HOUSE_SELL_TOGOV", $"Вы действительно хотите продать недвижимость за ${MoneySystem.Wallet.Format(price)}?");
                }
                else if (kind == "biz")
                {
                    if (!characterData.BizIDs.Contains(id)) { Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.YouHaveNoBusiness), 3000); return; }
                    sessionData.SelectData.SelectedBiz = id;
                    Businesses.Repository.OnSell(player);
                }
            }
            catch (Exception e)
            {
                Log.Write($"Sell Exception: {e}");
            }
        }
    }
}
