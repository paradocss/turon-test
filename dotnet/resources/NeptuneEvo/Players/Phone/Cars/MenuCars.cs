using System;
using System.Collections.Generic;
using System.Linq;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.VehicleData.LocalData;
using NeptuneEvo.VehicleData.LocalData.Models;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Players.Phone.Cars
{
    /// <summary>
    /// Р“Р»Р°РІРЅРѕРµ РјРµРЅСЋ в†’ РџРµСЂСЃРѕРЅР°Р¶ в†’ РўСЂР°РЅСЃРїРѕСЂС‚ (src_cef/src/views/mainmenu/screens/char/CharVehicles.svelte).
    /// РўРѕС‚ Р¶Рµ СЃРїРёСЃРѕРє РјР°С€РёРЅ, С‡С‚Рѕ Сѓ С‚РµР»РµС„РѕРЅР° (РґРѕРј РёРіСЂРѕРєР° РёР»Рё Р»РёС‡РЅС‹Рµ), РЅРѕ СЃ РјРµСЃС‚РѕРј, С€С‚СЂР°С„РѕРј, С‚СЋРЅРёРЅРіРѕРј Рё С†РµРЅРѕР№ РїСЂРѕРґР°Р¶Рё.
    /// Р”РµР№СЃС‚РІРёСЏ вЂ” СЃСѓС‰РµСЃС‚РІСѓСЋС‰РёР№ server.vehicle.action (gps/evac/repair/key/changekey/sell), С‚Р°Рј РІСЃРµ РїСЂРѕРІРµСЂРєРё.
    /// </summary>
    public class MenuCars : Script
    {
        private static readonly nLog Log = new nLog("Players.Phone.Cars.MenuCars");

        [RemoteEvent("server.mainmenu.cars")]
        public void Load(ExtPlayer player)
        {
            try
            {
                var sessionData = player.GetSessionData();
                var accountData = player.GetAccountData();
                var characterData = player.GetCharacterData();
                if (sessionData == null || accountData == null || characterData == null)
                    return;

                var house = HouseManager.GetHouse(player);
                var garage = house?.GetGarageData();
                var numbers = house != null
                    ? house.GetVehiclesCarAndAirNumber()
                    : VehicleManager.GetVehiclesCarAndAirNumberToPlayer(sessionData.Name);
                var inPark = garage != null && (garage.Type == -1 || garage.Type == 6);
                var nearGarage = garage != null && garage.InGarage(player);

                var cars = new List<object>();
                foreach (var number in numbers)
                {
                    var v = VehicleManager.GetVehicleToNumber(number);
                    if (v == null)
                        continue;

                    var own = v.Holder == sessionData.Name;
                    var inSlot = garage != null && garage.CarSlots.Values.Contains(v.SqlId);
                    // РљР°Рє РІ С‚РµР»РµС„РѕРЅРµ: С‡СѓР¶РёРµ РјР°С€РёРЅС‹ РґРѕРјР° РїРѕРєР°Р·С‹РІР°РµРј, С‚РѕР»СЊРєРѕ РµСЃР»Рё Сѓ РЅРёС… РµСЃС‚СЊ РјРµСЃС‚Рѕ РІ РіР°СЂР°Р¶Рµ
                    if (!own && !inSlot)
                        continue;

                    var isAir = VehicleModel.AirAutoRoom.isAirCar(v.Model);
                    var tickets = Ticket.VehicleTickets.Where(t => t.Type == VehicleTicketType.Player && t.VehAutoId == v.SqlId && t.IsEvac).ToList();
                    var spawned = VehicleData.LocalData.Repository.GetVehicleToNumber(VehicleAccess.Personal, number);
                    var local = spawned?.GetVehicleLocalData();
                    var inGarage = !isAir && garage != null && garage.IsGarageToNumber(v.SqlId);

                    string where;
                    if (tickets.Count > 0) where = "impound";
                    else if (inGarage) where = "garage";
                    else if (spawned != null) where = "street";
                    else where = "none";

                    var c = v.Components;
                    cars.Add(new
                    {
                        n = number,
                        m = v.Model,
                        own,
                        air = isAir,
                        where,
                        pos = spawned != null && spawned.Dimension == 0 ? new[] { spawned.Position.X, spawned.Position.Y } : null,
                        dist = spawned != null && spawned.Dimension == player.Dimension ? (int)player.Position.DistanceTo(spawned.Position) : -1,
                        fee = tickets.Sum(t => t.Price),
                        buy = BusinessManager.BusProductsData.ContainsKey(v.Model) ? BusinessManager.BusProductsData[v.Model].Price : 0,
                        sell = own ? HouseManager.GetCarGovSellPrice(accountData.VipLvl, v.Model) : 0,
                        fuel = local != null ? (int)local.Petrol : v.Fuel,
                        hp = v.Health,
                        km = local?.Mileage ?? -1,
                        // СѓСЂРѕРІРЅРё С‚СЋРЅРёРЅРіР°: -1 вЂ” СЃС‚РѕРєРѕРІС‹Р№
                        eng = c?.Engine ?? -1,
                        brk = c?.Brakes ?? -1,
                        trn = c?.Transmission ?? -1,
                        sus = c?.Suspension ?? -1,
                        trb = c?.Turbo ?? -1,
                        // РљР°Рє РІ С‚РµР»РµС„РѕРЅРµ (car.svelte в†’ isVisible): РґРµР№СЃС‚РІРёСЏ В«РІ РіР°СЂР°Р¶РµВ» вЂ” С‚РѕР»СЊРєРѕ Сѓ РіР°СЂР°Р¶Р° РґРѕРјР°
                        canEvac = !isAir && garage != null && !inPark && !inGarage && tickets.Count == 0 && spawned != null,
                    });
                }

                var slots = garage != null && GarageManager.GarageTypes.ContainsKey(garage.Type) ? GarageManager.GarageTypes[garage.Type].MaxCars : 0;
                Trigger.ClientEvent(player, "client.mainmenu.cars", JsonConvert.SerializeObject(new
                {
                    cars,
                    house = house != null,
                    slots,
                    nearGarage,
                    evac = Main.EvacCar,
                    impound = new[] { Ticket.PedPos.X, Ticket.PedPos.Y },
                    home = garage != null ? new[] { garage.Position.X, garage.Position.Y } : null,
                }));
            }
            catch (Exception e)
            {
                Log.Write($"Load Exception: {e}");
            }
        }
    }
}

