using System;
using System.Collections.Generic;
using System.Linq;

namespace NeptuneEvo.Players.Phone.Sim
{
    /// <summary>
    /// Номера телефонов в формате РУз: +998 КК ХХХ-ХХ-ХХ. Хранится int из 9 цифр: код оператора (2) + абонент (7),
    /// например 901234567. Служебные номера (112, 911, 101, 4386, 99999991..99999999) — короче 9 цифр, не трогаются.
    /// </summary>
    public class Repository
    {
        private static readonly HashSet<int> SimCards = new HashSet<int>();
        private static readonly object Lock = new object();
        private static readonly Random Rand = new Random();

        public const int SubscriberSize = 10_000_000;

        /// <summary>Обычные операторы — SIM за $ в магазинах 24/7.</summary>
        public static readonly (int Code, string Name)[] Operators =
        {
            (90, "Beeline"),
            (93, "Ucell"),
            (95, "Uzmobile"),
            (97, "Mobiuz"),
        };

        /// <summary>Донатные коды — номера из доната, паков и кейсов.</summary>
        public static readonly int[] DonateCodes = { 99, 88, 77, 66, 55 };

        public static bool IsOperatorCode(int code) => Operators.Any(o => o.Code == code);
        public static bool IsDonateCode(int code) => DonateCodes.Contains(code);

        /// <summary>Номер игрока: 9 цифр с допустимым кодом оператора или донатным кодом.</summary>
        public static bool IsPlayerNumber(int number)
        {
            if (number < 100_000_000 || number > 999_999_999) return false;
            var code = number / SubscriberSize;
            return IsOperatorCode(code) || IsDonateCode(code);
        }

        public static int Compose(int code, int subscriber) => code * SubscriberSize + subscriber;

        /// <summary>+998 90 123-45-67; служебные и прочие короткие номера — как есть.</summary>
        public static string Format(int number)
        {
            if (number < 100_000_000 || number > 999_999_999) return number.ToString();
            var s = number.ToString();
            return $"+998 {s.Substring(0, 2)} {s.Substring(2, 3)}-{s.Substring(5, 2)}-{s.Substring(7, 2)}";
        }

        public static string OperatorName(int number)
        {
            var code = number / SubscriberSize;
            foreach (var o in Operators)
                if (o.Code == code) return o.Name;
            return IsDonateCode(code) ? "Premium" : "";
        }

        /// <summary>Число ценовых уровней «красоты» (= длина Main.DonatePrices.SimNumbers).</summary>
        public const int BeautyTiers = 9;

        /// <summary>
        /// Уровень «красоты» абонентской части (7 цифр): 0 — самый дорогой, 8 — обычный.
        /// Та же логика — в src_cef/src/api/phone.js (simBeautyTier), менять вместе.
        /// </summary>
        public static int BeautyTier(int number)
        {
            var s = (number % SubscriberSize).ToString("D7");
            var run = 1;
            var maxRun = 1;
            for (var i = 1; i < s.Length; i++)
            {
                run = s[i] == s[i - 1] ? run + 1 : 1;
                if (run > maxRun) maxRun = run;
            }
            var straight = true;
            var step = s[1] - s[0];
            if (step != 1 && step != -1) straight = false;
            for (var i = 2; straight && i < s.Length; i++)
                if (s[i] - s[i - 1] != step) straight = false;
            var reversed = new string(s.Reverse().ToArray());
            var tail = s.Substring(3);

            if (maxRun == 7) return 0;
            if (maxRun == 6 || straight) return 1;
            if (maxRun == 5) return 2;
            if (s == reversed || s.Distinct().Count() <= 2) return 3;
            if (maxRun == 4) return 4;
            if ((tail[0] == tail[1] && tail[2] == tail[3]) || (tail[0] == tail[2] && tail[1] == tail[3])) return 5;
            if (maxRun == 3) return 6;
            if (s[5] == s[6]) return 7;
            return 8;
        }

        /// <summary>Случайный свободный номер с указанным кодом (абонентская часть 1000000..9999999).</summary>
        public static int GenerateSimCard(int code)
        {
            if (!IsOperatorCode(code) && !IsDonateCode(code))
                code = Operators[0].Code;
            lock (Lock)
            {
                for (var i = 0; i < 1000; i++)
                {
                    var result = Compose(code, Rand.Next(1_000_000, SubscriberSize));
                    if (!SimCards.Contains(result)) return result;
                }
            }
            throw new InvalidOperationException($"GenerateSimCard: no free number for code {code}");
        }

        /// <summary>Случайный номер обычного оператора.</summary>
        public static int GenerateSimCard() => GenerateSimCard(Operators[RandomIndex(Operators.Length)].Code);

        /// <summary>Случайный номер с донатным кодом (паки, кейсы).</summary>
        public static int GenerateDonateSimCard() => GenerateSimCard(DonateCodes[RandomIndex(DonateCodes.Length)]);

        private static int RandomIndex(int length)
        {
            lock (Lock) return Rand.Next(length);
        }

        public static void Add(int sim)
        {
            lock (Lock) SimCards.Add(sim);
        }

        public static void Remove(int sim)
        {
            lock (Lock) SimCards.Remove(sim);
        }

        public static bool Contains(int sim)
        {
            lock (Lock) return SimCards.Contains(sim);
        }
    }
}
