using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Character;
using NeptuneEvo.Core;
using NeptuneEvo.Handles;
using NeptuneEvo.Persistence;
using Newtonsoft.Json;
using Redage.SDK;
using Localization;

namespace NeptuneEvo.Chars
{
    /// <summary>Настройки покупки VIP (settings/vipShop.json)</summary>
    public class VipShopConfig
    {
        /// <summary>Скидка на пакет 90 дней (0.15 = −15% от трёх пакетов по 30)</summary>
        public double Discount90 = 0.15;
        /// <summary>Какая доля стоимости неиспользованных дней засчитывается при апгрейде</summary>
        public double UpgradeCredit = 0.8;
        /// <summary>Минимальная доплата при апгрейде — доля от цены нового пакета</summary>
        public double UpgradeMinPay = 0.1;
        /// <summary>Максимальный суммарный срок VIP при продлении, дней</summary>
        public int MaxTotalDays = 365;
    }

    /// <summary>
    /// Покупка, продление и апгрейд VIP.
    /// - Нет VIP: покупка на 30 или 90 дней.
    /// - Тот же уровень: продление, к текущему сроку добавляется 30 или 90 дней (полная цена пакета).
    /// - Уровень выше: апгрейд, срок ставится заново (30 или 90 дней), из цены вычитается зачёт за неиспользованные дни.
    /// - Уровень ниже: недоступно. Media VIP (5) — максимальный статус, покупки недоступны.
    /// Зачёт = UpgradeCredit × стоимость дня старого уровня × оставшиеся дни (стоимость дня — по пакету 30 дней,
    /// если осталось не больше 30, иначе по пакету 90). Так цепочка Silver → … → Diamond всегда дороже прямой покупки.
    /// </summary>
    public static class VipShop
    {
        private static readonly nLog Log = new nLog("VipShop");

        public const int MediaVip = 5;
        public static VipShopConfig Config = new VipShopConfig();

        public static void Init()
        {
            Config = Settings.ReadAsync("vipShop", Config);
        }

        private static int Price30(int level) => Donate.DonatesPremiumData[level].Price;

        public static int PriceFor(int level, int days)
        {
            var p30 = Price30(level);
            return days >= 90 ? (int) Math.Ceiling(p30 * 3 * (1 - Config.Discount90)) : p30;
        }

        public static double DaysLeft(AccountData accountData)
        {
            if (accountData.VipLvl <= 0) return 0;
            var left = (accountData.VipDate - DateTime.Now).TotalDays;
            return left > 0 ? left : 0;
        }

        /// <summary>Зачёт за неиспользованные дни текущего VIP</summary>
        public static int Credit(AccountData accountData)
        {
            var level = accountData.VipLvl;
            if (level <= 0 || level >= Donate.DonatesPremiumData.Length) return 0;
            var left = Math.Min(DaysLeft(accountData), 90);
            if (left <= 0) return 0;
            var perDay = left > 30 ? PriceFor(level, 90) / 90.0 : Price30(level) / 30.0;
            return (int) Math.Floor(Config.UpgradeCredit * perDay * left);
        }

        public enum OfferType { Buy, Extend, Upgrade, Lower, Max }

        public static (OfferType type, int price, int credit) Quote(AccountData accountData, int level, int days)
        {
            var current = DaysLeft(accountData) > 0 ? accountData.VipLvl : 0;
            if (current == MediaVip) return (OfferType.Max, 0, 0);
            var full = PriceFor(level, days);
            if (current == 0) return (OfferType.Buy, full, 0);
            if (level < current) return (OfferType.Lower, 0, 0);
            if (level == current) return (OfferType.Extend, full, 0);
            var credit = Credit(accountData);
            var minPay = (int) Math.Ceiling(full * Config.UpgradeMinPay);
            return (OfferType.Upgrade, Math.Max(full - credit, minPay), credit);
        }

        /// <summary>Предложения для интерфейса: по каждому уровню и сроку — тип и цена</summary>
        public static string OffersJson(AccountData accountData)
        {
            var list = new List<object>();
            for (var level = 1; level <= 4 && level < Donate.DonatesPremiumData.Length; level++)
            {
                var q30 = Quote(accountData, level, 30);
                var q90 = Quote(accountData, level, 90);
                list.Add(new
                {
                    level,
                    type = q30.type.ToString().ToLower(),
                    full30 = PriceFor(level, 30),
                    full90 = PriceFor(level, 90),
                    price30 = q30.price,
                    price90 = q90.price,
                    credit = q30.credit
                });
            }
            var media = accountData.VipLvl == MediaVip;
            return JsonConvert.SerializeObject(new
            {
                current = media ? 4 : (DaysLeft(accountData) > 0 ? accountData.VipLvl : 0),
                media,
                daysLeft = media ? 999 : (int) Math.Ceiling(DaysLeft(accountData)),
                discount90 = Config.Discount90,
                offers = list
            });
        }

        public static void Buy(ExtPlayer player, int level, int days)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                var accountData = player.GetAccountData();
                if (accountData == null) return;
                if (level < 1 || level > 4 || level >= Donate.DonatesPremiumData.Length) return;
                if (days != 30 && days != 90) return;

                var (type, price, credit) = Quote(accountData, level, days);
                switch (type)
                {
                    case OfferType.Max:
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас Media VIP — это максимальный статус", 3000);
                        return;
                    case OfferType.Lower:
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Нельзя купить VIP ниже текущего", 3000);
                        return;
                }
                if (type == OfferType.Extend && DaysLeft(accountData) + days > Config.MaxTotalDays)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Срок VIP не может быть больше {Config.MaxTotalDays} дней", 3000);
                    return;
                }
                if (accountData.RedBucks < price)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NetRB), 3000);
                    return;
                }

                var name = Group.GroupNames[level];
                using (PersistenceService.Atomic())
                {
                    UpdateData.RedBucks(player, -price, $"VIP {type}: {name} на {days} дн. (зачёт {credit})");
                    if (type == OfferType.Extend)
                        accountData.VipDate = accountData.VipDate.AddDays(days);
                    else
                    {
                        accountData.VipLvl = level;
                        accountData.VipDate = DateTime.Now.AddDays(days);
                    }
                }
                // VIP хранится в общем сохранении аккаунта — сохраняем сразу, не дожидаясь 5-минутного цикла
                Accounts.Save.Repository.SaveVip(player);

                var text = type switch
                {
                    OfferType.Extend => $"{name} продлён на {days} дн., до {accountData.VipDate:dd.MM.yyyy}",
                    OfferType.Upgrade => $"Статус повышен до {name} на {days} дн. Зачтено за прошлый VIP: {credit}",
                    _ => $"{name} активирован на {days} дн., до {accountData.VipDate:dd.MM.yyyy}"
                };
                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, text, 5000);
                GameLog.Money($"player({player.GetUUID()})", "system", price, $"vip{type}({level},{days}d,credit {credit})");
                Donate.SendStatusTo(player);
            }
            catch (Exception e)
            {
                Log.Write($"Buy Exception: {e}");
            }
        }
    }
}
