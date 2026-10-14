using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Character;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Chars
{
    /// <summary>
    /// Серверная проверка переноса предметов в инвентаре. Повторяет правила клиента
    /// (src_cef/.../inventory/inventory.svelte: isMove и getMaxStakcItems), чтобы их нельзя было обойти
    /// подделанным событием. Вызывается только для переносов, которые присылает клиент
    /// (ItemsMove, ItemsMoveStack, ItemStack) — серверные SetItemData/AddItem не проверяются.
    /// Метод возвращает текст ошибки или null, если перенос разрешён.
    /// </summary>
    static class InventoryMoveRules
    {
        private static readonly nLog Log = new nLog("Chars.InventoryMoveRules");

        // Тип открытого хранилища: OtherId из LoadOtherItemsData = otherType в CEF (functions.js)
        public const int OtherVehicle = 1;
        public const int OtherSafe = 2;
        public const int OtherWardrobe = 3;
        public const int OtherChiffonier = 4;
        public const int OtherFraction = 5;
        public const int OtherOrganization = 6;
        public const int OtherKey = 7;
        public const int OtherNearby = 8;
        public const int OtherWeaponComponents = 9;
        public const int OtherStorage = 10;
        public const int OtherTent = 11;
        public const int OtherCase = 12;

        // Массивы, которые клиент может прислать в событии переноса
        private static readonly HashSet<string> ClientLocations = new HashSet<string>
        {
            "inventory", "backpack", "fastSlots", "accessories", "trade", "other"
        };

        // Что кроме оружия можно класть в быстрые слоты 0-3
        private static readonly HashSet<ItemId> FastSlotItems = new HashSet<ItemId>
        {
            ItemId.HealthKit, ItemId.Crisps, ItemId.Pizza, ItemId.Burger, ItemId.HotDog, ItemId.Sandwich,
            ItemId.eCola, ItemId.Sprunk, (ItemId)280,
            (ItemId)225, (ItemId)226, (ItemId)227, (ItemId)228, (ItemId)229, (ItemId)230, (ItemId)231, (ItemId)232, (ItemId)233,
            (ItemId)388, (ItemId)389, ItemId.VehicleNumber
        };

        // Нельзя класть в шкаф для вещей (кроме одежды и оружия)
        private static readonly HashSet<ItemId> WardrobeDenied = new HashSet<ItemId>
        {
            ItemId.StunGun, ItemId.BagWithMoney, ItemId.BagWithDrill, ItemId.CarKey, ItemId.Present, ItemId.KeyRing
        };

        // Руда: нельзя перекладывать в армейской машине
        private static readonly HashSet<ItemId> ArmyCarDenied = new HashSet<ItemId>
        {
            ItemId.Coal, ItemId.Iron, ItemId.Gold, ItemId.Sulfur, ItemId.Emerald, ItemId.Ruby
        };

        // Руда и древесина — клиент не проверяет для них лимит «при себе»
        private static readonly HashSet<ItemId> CarryLimitExcluded = new HashSet<ItemId>
        {
            ItemId.Coal, ItemId.Iron, ItemId.Gold, ItemId.Sulfur, ItemId.Emerald, ItemId.Ruby,
            ItemId.WoodOak, ItemId.WoodMaple, ItemId.WoodPine
        };

        // Слот аксессуаров -> какая одежда в нём может лежать (clothes в functions.js)
        private static readonly Dictionary<ItemId, int> AccessorySlots = new Dictionary<ItemId, int>
        {
            { ItemId.Hat, 0 }, { ItemId.Mask, 1 }, { ItemId.Ears, 2 }, { ItemId.Glasses, 3 }, { ItemId.Jewelry, 4 },
            { ItemId.Top, 5 }, { ItemId.Undershit, 6 }, { ItemId.BodyArmor, 7 },
            { ItemId.Bag, 8 }, { ItemId.BagWithMoney, 8 }, { ItemId.BagWithDrill, 8 },
            { ItemId.Leg, 9 }, { ItemId.Bracelets, 10 }, { ItemId.Watches, 11 }, { ItemId.Gloves, 12 }, { ItemId.Feet, 13 },
            { ItemId.Decals, 14 }
        };

        private const string NotAvailable = "Данное действие недоступно!";
        private const string FirstToInventory = "Сначала переложите предмет в собственный инвентарь!";

        private static bool IsEmpty(InventoryItemData item) => item == null || item.ItemId == ItemId.Debug;

        // Стакающийся предмет с Count = 0 считается за 1 (как в isFreeSlots)
        private static int StackCount(int count) => count < 1 ? 1 : count;

        private static ItemsInfo Info(ItemId itemId) =>
            Repository.ItemsInfo.ContainsKey(itemId) ? Repository.ItemsInfo[itemId] : null;

        /// <summary>«Свои» массивы персонажа (char_UUID), на которые действует лимит «при себе».</summary>
        private static bool IsOwnLocation(string location) => location != "other" && location != "backpack";

        /// <summary>
        /// Проверка обычного переноса (перетаскивание, обмен местами). sItem уходит в hover, hItem — в select.
        /// </summary>
        public static string CheckMove(ExtPlayer player, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId)
        {
            try
            {
                var sessionData = player.GetSessionData();
                if (sessionData == null) return NotAvailable;

                string error = CheckLocations(player, sessionData, selectLocation, selectSlotId, hoverLocation, hoverSlotId);
                if (error != null) return error;

                var sItem = Repository.GetItemData(player, selectLocation, selectSlotId);
                var hItem = Repository.GetItemData(player, hoverLocation, hoverSlotId);
                bool sameLocation = selectLocation == hoverLocation;

                error = CheckItemToSlot(player, sessionData, hoverLocation, hoverSlotId, sItem, selectLocation, sameLocation);
                if (error != null) return error;
                error = CheckItemToSlot(player, sessionData, selectLocation, selectSlotId, hItem, hoverLocation, sameLocation);
                if (error != null) return error;

                // Лимит «при себе»: предмет приходит из чужого хранилища/рюкзака в свои массивы
                if (IsOwnLocation(hoverLocation) && !IsOwnLocation(selectLocation) && !IsEmpty(sItem))
                {
                    error = CheckCarryLimit(player, sItem, sItem.Count);
                    if (error != null) return error;
                }
                if (IsOwnLocation(selectLocation) && !IsOwnLocation(hoverLocation) && !IsEmpty(hItem) && hItem.ItemId != sItem.ItemId)
                {
                    error = CheckCarryLimit(player, hItem, hItem.Count);
                    if (error != null) return error;
                }
                return null;
            }
            catch (Exception e)
            {
                Log.Write($"CheckMove Exception: {e.ToString()}");
                return NotAvailable;
            }
        }

        /// <summary>
        /// Проверка переноса части стака (событие server.gamemenu.inventory.move.stack): count штук из select в hover.
        /// </summary>
        public static string CheckMoveStack(ExtPlayer player, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId, int count)
        {
            try
            {
                var sessionData = player.GetSessionData();
                if (sessionData == null) return NotAvailable;

                string error = CheckLocations(player, sessionData, selectLocation, selectSlotId, hoverLocation, hoverSlotId);
                if (error != null) return error;

                var sItem = Repository.GetItemData(player, selectLocation, selectSlotId);
                var hItem = Repository.GetItemData(player, hoverLocation, hoverSlotId);
                var sInfo = Info(sItem.ItemId);

                if (IsEmpty(sItem) || sInfo == null || sInfo.Stack <= 1) return NotAvailable;
                if (count < 1 || count >= sItem.Count) return NotAvailable;
                if (!IsEmpty(hItem) && hItem.ItemId != sItem.ItemId) return NotAvailable;
                if (!IsEmpty(hItem) && hItem.Count + count > sInfo.Stack)
                    return $"Нет места для {sInfo.Name}, максимум в одном слоте - {sInfo.Stack} шт.";

                var movedItem = new InventoryItemData(sItem.SqlId, sItem.ItemId, count, sItem.Data, sItem.Index);
                error = CheckItemToSlot(player, sessionData, hoverLocation, hoverSlotId, movedItem, selectLocation, selectLocation == hoverLocation);
                if (error != null) return error;

                if (IsOwnLocation(hoverLocation) && !IsOwnLocation(selectLocation))
                {
                    error = CheckCarryLimit(player, sItem, count);
                    if (error != null) return error;
                }
                return null;
            }
            catch (Exception e)
            {
                Log.Write($"CheckMoveStack Exception: {e.ToString()}");
                return NotAvailable;
            }
        }

        /// <summary>
        /// Проверка передачи предмета кнопкой/двойным кликом (ItemStack, Id = 2) в хранилище, рюкзак или обмен.
        /// Лимит «при себе» при передаче в инвентарь ItemStack уже проверяет сам (isFreeSlots).
        /// </summary>
        public static string CheckTransfer(ExtPlayer player, string fromLocation, InventoryItemData item, string toLocation)
        {
            try
            {
                var sessionData = player.GetSessionData();
                if (sessionData == null) return NotAvailable;
                if (toLocation != "other" && toLocation != "backpack") return null;
                if (toLocation == "other" && sessionData.InventoryOtherLocationName == null) return NotAvailable;
                return CheckItemToSlot(player, sessionData, toLocation, -1, item, fromLocation, false);
            }
            catch (Exception e)
            {
                Log.Write($"CheckTransfer Exception: {e.ToString()}");
                return NotAvailable;
            }
        }

        /// <summary>Отправить клиенту актуальное содержимое слота (после отказа клиент уже переложил предмет у себя).</summary>
        public static void ResyncSlot(ExtPlayer player, string location, int slotId)
        {
            try
            {
                if (!ClientLocations.Contains(location)) return;
                string locationName = Repository.GetLocationName(player, location);
                if (locationName == null || (location == "other" && locationName == "other")) return;
                var item = Repository.GetItemData(player, location, slotId);
                item.Index = slotId;
                string clientLocation = location == "other" ? locationName.Split('_')[0] : location;
                Repository.UpdatePlayerItemData(player, locationName, clientLocation, slotId, item);
            }
            catch (Exception e)
            {
                Log.Write($"ResyncSlot Exception: {e.ToString()}");
            }
        }

        /// <summary>Общие проверки мест: допустимые массивы, границы слотов, наличие рюкзака/хранилища.</summary>
        private static string CheckLocations(ExtPlayer player, SessionData sessionData, string selectLocation, int selectSlotId, string hoverLocation, int hoverSlotId)
        {
            if (selectLocation == null || hoverLocation == null) return NotAvailable;
            if (!ClientLocations.Contains(selectLocation) || !ClientLocations.Contains(hoverLocation)) return "Данный слот не доступен!";
            if (selectLocation == hoverLocation && selectSlotId == hoverSlotId) return NotAvailable;
            if (!IsSlotInRange(player, selectLocation, selectSlotId) || !IsSlotInRange(player, hoverLocation, hoverSlotId)) return "Данный слот не доступен!";

            // В быстрые слоты и аксессуары — только из инвентаря и обратно
            if ((hoverLocation == "accessories" || hoverLocation == "fastSlots") && selectLocation != hoverLocation && selectLocation != "inventory")
                return FirstToInventory;
            if ((selectLocation == "accessories" || selectLocation == "fastSlots") && selectLocation != hoverLocation && hoverLocation != "inventory")
                return FirstToInventory;

            if ((selectLocation == "other" || hoverLocation == "other") && sessionData.InventoryOtherLocationName == null)
                return NotAvailable;
            if ((selectLocation == "other" || hoverLocation == "other") && sessionData.InventoryOtherId == OtherNearby)
                return NotAvailable;

            if ((selectLocation == "backpack" || hoverLocation == "backpack") && Repository.GetItemData(player, "accessories", 8).ItemId != ItemId.Bag)
                return "У Вас нет рюкзака";

            // Сумку с деньгами/дрелью снимать нельзя
            if ((selectLocation == "accessories" && selectSlotId == 8) || (hoverLocation == "accessories" && hoverSlotId == 8))
            {
                var bag = Repository.GetItemData(player, "accessories", 8);
                if (bag.ItemId == ItemId.BagWithMoney || bag.ItemId == ItemId.BagWithDrill) return "Это действие недоступно";
            }
            return null;
        }

        private static bool IsSlotInRange(ExtPlayer player, string location, int slotId)
        {
            if (slotId < 0) return false;
            if (location == "other") return slotId < 1000; // размер чужих хранилищ разный (мебель до 50, багажник по модели)
            return slotId < Repository.GetMaxSlots(player, location);
        }

        /// <summary>
        /// Можно ли положить item в location (аналог isMove на клиенте). fromLocation — откуда предмет пришёл.
        /// slotId = -1 — слот выбирает сервер (передача кнопкой), проверки конкретного слота пропускаются.
        /// </summary>
        private static string CheckItemToSlot(ExtPlayer player, SessionData sessionData, string location, int slotId, InventoryItemData item, string fromLocation, bool sameLocation)
        {
            int otherId = sessionData.InventoryOtherId;
            bool isEmpty = IsEmpty(item);
            var info = isEmpty ? null : Info(item.ItemId);
            if (!isEmpty && info == null) return NotAvailable;

            // Слоты экипировки и быстрые слоты проверяются и при перестановке внутри массива
            if (location == "accessories" && !isEmpty && slotId >= 0)
            {
                if (!AccessorySlots.TryGetValue(item.ItemId, out int needSlot) || needSlot != slotId)
                    return "Данный слот не доступен!";
                if (info.functionType == newItemType.Clothes && item.ItemId != ItemId.BodyArmor && item.ItemId != ItemId.Bag && item.ItemId != ItemId.Mask)
                {
                    var characterData = player.GetCharacterData();
                    var dataParse = item.Data?.Split('_');
                    if (characterData != null && dataParse != null && dataParse.Length > 2 && bool.TryParse(dataParse[2], out bool male) && male != characterData.Gender)
                        return $"Это {(male ? "мужская" : "женская")} одежда";
                }
            }
            if (location == "fastSlots" && !isEmpty && slotId >= 0)
            {
                if (slotId == 4 && item.ItemId != ItemId.Mask)
                    return "Этот слот предназначен только для масок";
                if (slotId != 4 && info.functionType != newItemType.Weapons && info.functionType != newItemType.MeleeWeapons && !FastSlotItems.Contains(item.ItemId))
                    return $"Вы не можете положить сюда {info.Name}";
            }
            if (sameLocation) return null;

            if ((location == "inventory" || location == "accessories") && item.ItemId == ItemId.BodyArmor && player.IsInVehicle)
                return "Невозможно снять бронежилет находясь в транспорте.";

            // Армейская машина: руду не перекладывать ни туда, ни обратно
            if (otherId == OtherVehicle && sessionData.InventoryOtherIsArmyCar && !isEmpty && ArmyCarDenied.Contains(item.ItemId)
                && (location == "other" || fromLocation == "other"))
                return "Нельзя перекладывать этот предмет.";

            // Из склада фракции — только в пустой слот
            if ((location == "inventory" || location == "backpack") && fromLocation == "other" && otherId == OtherFraction && !isEmpty && slotId >= 0
                && !IsEmpty(Repository.GetItemData(player, location, slotId)))
                return "Переложить можно только в пустой слот";

            if (location == "other")
            {
                switch (otherId)
                {
                    case OtherSafe:
                        if (!isEmpty && info.functionType != newItemType.Weapons && info.functionType != newItemType.MeleeWeapons)
                            return "В данный сейф можно положить только оружие";
                        break;
                    case OtherChiffonier:
                        if (!isEmpty && info.functionType != newItemType.Clothes)
                            return "В данный шкаф можно положить только одежду";
                        break;
                    case OtherWardrobe:
                        if (!isEmpty && (WardrobeDenied.Contains(item.ItemId) || info.functionType == newItemType.Clothes || info.functionType == newItemType.Weapons))
                            return "Эта вещь не предназначена для этого шкафа";
                        break;
                    case OtherFraction:
                    case OtherOrganization:
                        if (!isEmpty && info.functionType != newItemType.Weapons && info.functionType != newItemType.Ammo && item.ItemId != ItemId.BodyArmor)
                            return "На склад можно положить только оружие или патроны";
                        break;
                    case OtherKey:
                        if (!isEmpty && item.ItemId != ItemId.CarKey)
                            return "Только ключи от т/c";
                        break;
                    case OtherTent:
                        if (!sessionData.InventoryOtherIsMyTent) return NotAvailable;
                        if (!isEmpty && item.ItemId == ItemId.CarKey) return "Нельзя продавать этот предмет.";
                        // В свою палатку предмет кладётся только через продажу с ценой (ItemStack), не перетаскиванием
                        if (!isEmpty && slotId >= 0) return "Выставьте предмет на продажу";
                        break;
                    case OtherWeaponComponents:
                        if (!isEmpty)
                        {
                            string error = CheckWeaponComponent(player, sessionData, slotId, item);
                            if (error != null) return error;
                        }
                        break;
                    case OtherStorage:
                    case OtherCase:
                        if (!isEmpty) return "Данный склад предназначен лишь для изъятия предметов из него.";
                        break;
                }

                if (!isEmpty && (item.ItemId == ItemId.BagWithMoney || (item.ItemId == ItemId.Bag && item.Data != null && item.Data.Split('_')[0] == "40")))
                    return $"Вы не можете положить сюда {info.Name}";
            }
            else if (location == "backpack")
            {
                if (!isEmpty && (item.ItemId == ItemId.Bag || item.ItemId == ItemId.BagWithMoney))
                    return $"Вы не можете положить сюда {info.Name}";
            }
            else if (!isEmpty && (item.ItemId == ItemId.Material || item.ItemId == ItemId.HealthKit) && location != "trade")
            {
                // Материалы и аптечки: в одном массиве не больше одного полного стака
                string locationName = Repository.GetLocationName(player, location);
                int count = 0;
                if (Repository.ItemsData.ContainsKey(locationName) && Repository.ItemsData[locationName].ContainsKey(location))
                    count = Repository.ItemsData[locationName][location].Values
                        .Where(i => i.ItemId == item.ItemId)
                        .Sum(i => StackCount(i.Count));
                if (count >= info.Stack) return $"Вы не можете положить {info.Name}";
            }
            return null;
        }

        /// <summary>Модификация оружия: только подходящий компонент и не больше одного каждого типа.</summary>
        private static string CheckWeaponComponent(ExtPlayer player, SessionData sessionData, int slotId, InventoryItemData item)
        {
            if (item.ItemId < ItemId.cVarmod || item.ItemId > ItemId.cCamo)
                return "Этот слот предназначен только для модификаций";

            const string notFit = "Данная модификация не подходит к этому оружию!";
            var selectItem = sessionData.InventoryOtherSelectItemId.Split('_');
            if (selectItem.Length < 1 || !int.TryParse(selectItem[0], out int weaponItemId)) return notFit;
            uint weaponHash = (uint)WeaponRepository.GetHash(((ItemId)weaponItemId).ToString());
            if (!WeaponComponents.WeaponsComponents.ContainsKey(weaponHash)) return notFit;

            var dataParse = item.Data?.Split('_');
            if (dataParse == null || dataParse.Length < 2
                || !uint.TryParse(dataParse[0], out uint itemWeaponHash) || itemWeaponHash != weaponHash
                || !uint.TryParse(dataParse[1], out uint componentHash)) return notFit;

            var components = WeaponComponents.WeaponsComponents[weaponHash].Components;
            if (!components.ContainsKey(componentHash)) return notFit;
            var type = components[componentHash].Type;

            string locationName = sessionData.InventoryOtherLocationName;
            string location = locationName.Split('_')[0];
            if (Repository.ItemsData.ContainsKey(locationName) && Repository.ItemsData[locationName].ContainsKey(location))
            {
                foreach (var installed in Repository.ItemsData[locationName][location])
                {
                    if (installed.Key == slotId || IsEmpty(installed.Value)) continue;
                    var parse = installed.Value.Data?.Split('_');
                    if (parse != null && parse.Length > 1 && uint.TryParse(parse[1], out uint hash)
                        && components.ContainsKey(hash) && components[hash].Type == type)
                        return "Модификация такого типа уже установлена на данном оружии!";
                }
            }
            return null;
        }

        /// <summary>
        /// Лимит «при себе» (аналог getMaxStakcItems): не больше 3 стволов на тип патронов, одно холодное оружие,
        /// одна сумка, до 3 бронежилетов, стакающиеся — не больше стака (патроны — 3 стака).
        /// </summary>
        private static string CheckCarryLimit(ExtPlayer player, InventoryItemData item, int count)
        {
            if (IsEmpty(item) || CarryLimitExcluded.Contains(item.ItemId)) return null;
            var characterData = player.GetCharacterData();
            if (characterData == null) return NotAvailable;
            var info = Info(item.ItemId);
            if (info == null) return NotAvailable;

            string locationName = $"char_{characterData.UUID}";
            if (!Repository.ItemsData.ContainsKey(locationName)) return null;
            // Как на клиенте: инвентарь, быстрые слоты и надетое (без рюкзака, обмена и чужих хранилищ)
            var own = Repository.ItemsData[locationName]
                .Where(l => l.Key == "inventory" || l.Key == "fastSlots" || l.Key == "accessories")
                .SelectMany(l => l.Value.Values)
                .Where(i => !IsEmpty(i))
                .ToList();

            const int maxItemCount = 3;
            if (info.Stack <= 1)
            {
                if (info.functionType == newItemType.Weapons && item.ItemId != ItemId.StunGun && item.ItemId != ItemId.RayPistol)
                {
                    bool hasAmmoType = WeaponRepository.WeaponsAmmoTypes.TryGetValue(item.ItemId, out ItemId ammoType);
                    int countItems = own.Count(i => i.ItemId == item.ItemId
                        || (hasAmmoType && WeaponRepository.WeaponsAmmoTypes.TryGetValue(i.ItemId, out ItemId iAmmo) && iAmmo == ammoType));
                    if (countItems >= maxItemCount)
                        return $"Невозможно взять {info.Name}, потому что в инвентаре уже есть оружие такого типа.";
                }
                else if (info.functionType == newItemType.MeleeWeapons || item.ItemId == ItemId.Bag || item.ItemId == ItemId.KeyRing
                         || item.ItemId == ItemId.StunGun || item.ItemId == ItemId.RayPistol)
                {
                    if (own.Any(i => i.ItemId == item.ItemId)) return $"У Вас уже есть {info.Name}";
                }
                else if (item.ItemId == ItemId.BagWithMoney || item.ItemId == ItemId.BagWithDrill)
                {
                    if (own.Any(i => i.ItemId == ItemId.BagWithMoney || i.ItemId == ItemId.BagWithDrill)) return $"У Вас уже есть {info.Name}";
                }
                else if (item.ItemId == ItemId.BodyArmor)
                {
                    if (own.Count(i => i.ItemId == ItemId.BodyArmor) >= maxItemCount) return $"У Вас уже есть {info.Name}";
                }
                return null;
            }

            int maxStack = info.Stack;
            if (info.functionType == newItemType.Ammo) maxStack *= maxItemCount;
            int allCount = own.Where(i => i.ItemId == item.ItemId).Sum(i => StackCount(i.Count));
            if (allCount + StackCount(count) > maxStack)
                return $"Нет места для {info.Name}, максимум можно иметь при себе - {maxStack} шт. | У вас {allCount} шт.";
            return null;
        }
    }
}
