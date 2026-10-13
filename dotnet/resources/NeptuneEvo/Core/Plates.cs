using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeptuneEvo.VehicleData.LocalData.Models;
using Redage.SDK.Models;

namespace NeptuneEvo.Core
{
    public enum PlateKind
    {
        /// <summary>Физлицо: RRLDDDLL → 01D899RB</summary>
        Private,
        /// <summary>Юрлицо / служебные: RRDDDLLL → 01899UZB</summary>
        Legal
    }

    /// <summary>
    /// Автономера РУз. В БД и на машине — без пробелов (ровно 8 символов, лимит GTA и varchar(8)),
    /// в интерфейсе — с пробелами («01 D 899 RB»). Регионы, буквы и цены — DonatePrices.Plates (settings/donatePrices.json).
    /// </summary>
    public static class Plates
    {
        private static readonly Random Rnd = new Random();
        private static readonly Regex PrivateRx = new Regex(@"^(\d{2})([A-Z])(\d{3})([A-Z]{2})$");
        private static readonly Regex LegalRx = new Regex(@"^(\d{2})(\d{3})([A-Z0-9]{3})$");
        private static readonly Regex SafeRx = new Regex(@"^[A-Z0-9]{1,8}$");

        /// <summary>Буквы служебного транспорта: GenerateNumber(access, prefix) → юрлицо 01DDDXXX</summary>
        public static readonly IReadOnlyDictionary<string, string> ServiceLetters = new Dictionary<string, string>
        {
            { "AUTOROOM", "SAL" }, { "SAL", "SAL" },
            { "RCAR", "RNT" }, { "RNT", "RNT" },
            { "TAXI-", "TAX" }, { "TAX", "TAX" },
            { "BUS-", "BUS" }, { "BUS", "BUS" },
            { "LAWN-", "LWN" }, { "LWN", "LWN" },
            { "TRUCK-", "TRK" }, { "TRK", "TRK" },
            { "CLR-", "CLR" }, { "CLR", "CLR" },
            { "MECH-", "MEC" }, { "MEC", "MEC" },
            { "POST-", "PST" }, { "PST", "PST" },
        };

        private static readonly PlatesPrices Fallback = new PlatesPrices();
        public static PlatesPrices Config => Main.DonatePrices?.Plates ?? Fallback;

        public static string Letters => string.IsNullOrEmpty(Config.Letters) ? Fallback.Letters : Config.Letters;
        public static string DefaultRegion => Regions.FirstOrDefault() ?? "01";
        public static IReadOnlyList<string> Regions =>
            (Config.Regions ?? Fallback.Regions).Where(r => r != null && r.Length > 0).Select(r => r[0]).ToList();
        public static string RegionName(string code) =>
            (Config.Regions ?? Fallback.Regions).FirstOrDefault(r => r != null && r.Length > 1 && r[0] == code)?[1] ?? code;
        public static bool IsRegion(string code) => code != null && Regions.Contains(code);

        /// <summary>Разобранный номер: Region | Letters | Digits (у юрлица Letters — последние 3 символа)</summary>
        public class PlateParts
        {
            public PlateKind Kind;
            public string Region;
            public string Letters;
            public string Digits;
            public string Text => Build(Kind, Region, Letters, Digits);
            public string Formatted => Kind == PlateKind.Private
                ? $"{Region} {Letters.Substring(0, 1)} {Digits} {Letters.Substring(1)}"
                : $"{Region} {Digits} {Letters}";
        }

        public static string Normalize(string text) => (text ?? "").Trim().ToUpperInvariant().Replace(" ", "");

        /// <summary>Только [A-Z0-9], 1..8 символов — минимальное требование к любому номеру на машине</summary>
        public static bool IsSafe(string text) => text != null && SafeRx.IsMatch(text);

        public static PlateParts Parse(string text)
        {
            text = Normalize(text);
            var m = PrivateRx.Match(text);
            if (m.Success)
                return new PlateParts { Kind = PlateKind.Private, Region = m.Groups[1].Value, Letters = m.Groups[2].Value + m.Groups[4].Value, Digits = m.Groups[3].Value };
            m = LegalRx.Match(text);
            if (m.Success)
                return new PlateParts { Kind = PlateKind.Legal, Region = m.Groups[1].Value, Digits = m.Groups[2].Value, Letters = m.Groups[3].Value };
            return null;
        }

        public static bool IsValid(string text, PlateKind kind)
        {
            var p = Parse(text);
            if (p == null || p.Kind != kind || !IsRegion(p.Region)) return false;
            if (kind == PlateKind.Private)
                return p.Letters.All(c => Letters.IndexOf(c) >= 0);
            return true;
        }

        public static bool IsValid(string text) => IsValid(text, PlateKind.Private) || IsValid(text, PlateKind.Legal);

        /// <summary>«01D899RB» → «01 D 899 RB», «01899UZB» → «01 899 UZB»; не по формату — как есть</summary>
        public static string Format(string text)
        {
            var p = Parse(text);
            return p == null ? (text ?? "") : p.Formatted;
        }

        public static string Build(PlateKind kind, string region, string letters, string digits)
        {
            return kind == PlateKind.Private
                ? $"{region}{letters.Substring(0, 1)}{digits}{letters.Substring(1)}"
                : $"{region}{digits}{letters}";
        }

        public static string RandomRegion() => Regions[Rnd.Next(Regions.Count)];
        public static string RandomDigits() => Rnd.Next(0, 1000).ToString("D3");
        public static string RandomLetters(int count)
        {
            var letters = Letters;
            var s = "";
            for (int i = 0; i < count; i++) s += letters[Rnd.Next(letters.Length)];
            return s;
        }

        /// <summary>Номер занят: у машины игрока, зарезервирован предметом или у заспавненного служебного транспорта</summary>
        public static bool IsTaken(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            if (VehicleManager.Vehicles.ContainsKey(text) || VehicleManager.VehicleNumbers.Contains(text)) return true;
            foreach (var dict in NeptuneEvo.VehicleData.LocalData.Repository.VehicleNumberToHandle.Values)
                if (dict.ContainsKey(text)) return true;
            return false;
        }

        /// <summary>
        /// Случайный свободный номер. Незаданные части (region/letters/digits) — случайные;
        /// заданные — фиксированы (например, купленные буквы юрлица). Null — если свободный не нашёлся.
        /// </summary>
        public static string Generate(PlateKind kind, string region = null, string letters = null, string digits = null)
        {
            if (!IsRegion(region)) region = null;
            for (int attempt = 0; attempt < 500; attempt++)
            {
                var r = region ?? RandomRegion();
                var l = letters ?? RandomLetters(3);
                var d = digits ?? RandomDigits();
                var number = Build(kind, r, l, d);
                if (!IsTaken(number)) return number;
            }
            return null;
        }
    }
}
