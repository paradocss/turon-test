namespace Redage.SDK.Models
{
    /// <summary>Строка тарифа: цена, валюта ("UZC" или "$"), подпись редкости</summary>
    public class DonatePriceTier
    {
        public int Price;
        public string Currency = "UZC";
        public string Rarity = "";

        public DonatePriceTier() { }
        public DonatePriceTier(int price, string currency, string rarity)
        {
            Price = price;
            Currency = currency;
            Rarity = rarity;
        }
    }

    /// <summary>Пакет уровней Battle Pass: цена в UZC за N уровней</summary>
    public class DonateLevelPack
    {
        public int Price;
        public int Levels;

        public DonateLevelPack() { }
        public DonateLevelPack(int price, int levels)
        {
            Price = price;
            Levels = levels;
        }
    }

    /// <summary>Буквосочетание номера юрлица в донат-магазине: код (3 буквы) и цена в UZC</summary>
    public class PlateLetterSet
    {
        public string Code;
        public int Price;

        public PlateLetterSet() { }
        public PlateLetterSet(string code, int price)
        {
            Code = code;
            Price = price;
        }
    }

    /// <summary>
    /// Автономера РУз (Core/Plates.cs): форматы, регионы, буквы и цены точки «Регистрация автономеров» ($)
    /// и донат-раздела «Номера» (UZC). Хранение без пробелов: физлицо RRLDDDLL (01D899RB), юрлицо RRDDDLLL (01899UZB).
    /// </summary>
    public class PlatesPrices
    {
        /// <summary>Регионы: код → название (для UI)</summary>
        public string[][] Regions =
        {
            new[] { "01", "Ташкент" },
            new[] { "10", "Ташкентская область" },
            new[] { "20", "Сырдарьинская область" },
            new[] { "25", "Джизакская область" },
            new[] { "30", "Самаркандская область" },
            new[] { "40", "Ферганская область" },
            new[] { "50", "Наманганская область" },
            new[] { "60", "Андижанская область" },
            new[] { "70", "Кашкадарьинская область" },
            new[] { "75", "Сурхандарьинская область" },
            new[] { "80", "Бухарская область" },
            new[] { "85", "Навоийская область" },
            new[] { "90", "Хорезмская область" },
            new[] { "95", "Каракалпакстан" },
        };
        /// <summary>Допустимые буквы (латиница без I/O/Q — чтобы не путать с 1/0)</summary>
        public string Letters = "ABCDEFGHJKLMNPRSTUVWXYZ";

        // ── Точка у полиции (игровые $) ──
        public int SpinDigitsMoney = 25000;
        public int SpinLettersMoney = 25000;
        public int RegionChangeMoney = 10000;
        public int RegistrationMoney = 50000;

        // ── Донат-магазин «Номера» (UZC): буквы из списка за фиксированную цену, прокрутка цифр ──
        public int SpinDigitsUzc = 15;
        public PlateLetterSet[] LetterSets =
        {
            new PlateLetterSet("AAA", 699),
            new PlateLetterSet("UZB", 699),
            new PlateLetterSet("OOO", 699),
            new PlateLetterSet("VSB", 699),
            new PlateLetterSet("777", 699),
            new PlateLetterSet("TSH", 139),
            new PlateLetterSet("AVT", 139),
            new PlateLetterSet("SAM", 139),
            new PlateLetterSet("BUX", 139),
            new PlateLetterSet("NAV", 139),
            new PlateLetterSet("FAR", 139),
            new PlateLetterSet("XOR", 139),
            new PlateLetterSet("KRK", 139),
            new PlateLetterSet("MAX", 139),
            new PlateLetterSet("TOP", 139),
            new PlateLetterSet("VIP", 139),
            new PlateLetterSet("RPG", 139),
        };
    }

    /// <summary>
    /// Единый конфиг цен и сумм в донат-валюте UZC (UzCoin, 1 UZC = 1 000 сум) — settings/donatePrices.json.
    /// Здесь всё, что раньше было зашито в C#. То, что уже живёт в своих файлах, остаётся там:
    /// VIP и подписка — donatesPremiumData.json, наборы — donatePack.json, кейсы — rouletteCasesData.json + ra3_mainconfig.roulette,
    /// casesConfig.json (FreeCaseExpensiveRB), pricesSettings.json (семья/гаражи), petsShop.json, donationsSettings.json
    /// (Convert — курс обмена, HappyHoursRB). Значения по умолчанию = старые цены в RB × 0.14018 с «красивым» округлением.
    /// </summary>
    public class DonatePrices
    {
        /// <summary>Название валюты для текстов</summary>
        public string Currency = "UZC";

        // ── Услуги (донат-магазин → «Услуги», меню персонажа) ──
        /// <summary>Смена внешности (было 1000 RB)</summary>
        public int ChangeAppearance = 139;
        /// <summary>Смена имени (было 800 RB)</summary>
        public int ChangeName = 109;
        /// <summary>Снятие варна (было 1000 RB)</summary>
        public int Unwarn = 139;
        /// <summary>Доп. слот персонажа (было 1000 RB)</summary>
        public int CharSlot = 139;
        /// <summary>Создание реферального кода (было 228 RB)</summary>
        public int RefCodeCreate = 29;

        // ── Номера ──
        /// <summary>Автономера РУз: форматы, регионы и цены (точка у полиции за $, донат-раздел за UZC)</summary>
        public PlatesPrices Plates = new PlatesPrices();
        /// <summary>Устарело (старый конструктор номеров, заменён на Plates): оставлено для совместимости donatePrices.json</summary>
        public DonatePriceTier[] VehicleNumbers =
        {
            new DonatePriceTier(500000, "$", "Обычный"),
            new DonatePriceTier(699, "UZC", "Редкий"),       // 5 000 RB
            new DonatePriceTier(979, "UZC", "Уникальный"),   // 7 000 RB
            new DonatePriceTier(1399, "UZC", "Уникальный"),  // 10 000 RB
            new DonatePriceTier(2099, "UZC", "Люкс"),        // 15 000 RB
            new DonatePriceTier(4899, "UZC", "Люкс"),        // 35 000 RB
        };
        /// <summary>SIM-номер: индекс = Sim.Repository.BeautyTier (0 — все цифры одинаковые … 8 — обычный)</summary>
        public DonatePriceTier[] SimNumbers =
        {
            new DonatePriceTier(7699, "UZC", "Люкс"),        // 55 000 RB
            new DonatePriceTier(6299, "UZC", "Люкс"),        // 45 000 RB
            new DonatePriceTier(4899, "UZC", "Люкс"),        // 35 000 RB
            new DonatePriceTier(3499, "UZC", "Редкий"),      // 25 000 RB
            new DonatePriceTier(2799, "UZC", "Редкий"),      // 20 000 RB
            new DonatePriceTier(2099, "UZC", "Уникальный"),  // 15 000 RB
            new DonatePriceTier(1399, "UZC", "Уникальный"),  // 10 000 RB
            new DonatePriceTier(1099, "UZC", "Уникальный"),  // 7 500 RB
            new DonatePriceTier(699, "UZC", "Обычный"),      // 5 000 RB
        };

        // ── Battle Pass ──
        /// <summary>Премиум Battle Pass (было 19 999 RB)</summary>
        public int BattlePassPremium = 2799;
        /// <summary>Сумма прямого платежа за премиум BP (DonatePack «Покупка BattlePass», было 1 999)</summary>
        public int BattlePassPremiumPayment = 279;
        /// <summary>Пакеты уровней (было 1 600 / 6 666 / 29 999 RB)</summary>
        public DonateLevelPack[] BattlePassLevels =
        {
            new DonateLevelPack(229, 1),
            new DonateLevelPack(939, 5),
            new DonateLevelPack(4199, 25),
        };
        /// <summary>Выполнить выбранное задание (было 150 RB)</summary>
        public int BattlePassSkipTask = 19;
        /// <summary>Обновить список заданий (было 500 RB)</summary>
        public int BattlePassRefreshTasks = 69;

        // ── Сапёр ──
        public int SapperBetMin = 1;        // 10 RB
        public int SapperBetMax = 699;      // 5 000 RB
        public int SapperMaxPayout = 2099;  // 15 000 RB

        // ── Премиум-одежда из донат-магазина (Donate.cs DonateClothesList, по id) ──
        public int[] DonateClothes =
        {
            4199, 139, 279, 4899, 1399, 4199, 209, 589, 3499, 2799, 2799, 699, 4199, 3499, 419, 2099, 1399, 1399, 4199, 699,
            139, 279, 4899, 1399, 4199, 209, 3499, 2799, 2799, 1399, 419, 2099, 1399, 1399, 279, 559,
        };

        // ── VIP: бонус на донат-счёт в PayDay (без состояния: по часу сервера) ──
        /// <summary>Platinum: +N UZC каждый PlatinumPaydayEvery-й PayDay (час % Every == 0). Было +2 RB каждый PayDay.</summary>
        public int PlatinumPaydayAmount = 1;
        public int PlatinumPaydayEvery = 4;
        /// <summary>Diamond и Media VIP: +N UZC каждый DiamondPaydayEvery-й PayDay. Было +5 RB каждый PayDay.</summary>
        public int DiamondPaydayAmount = 1;
        public int DiamondPaydayEvery = 2;

        // ── Переводы и лимиты ──
        /// <summary>Подарок UZC другому игроку: от / до (было 25 / 9 999 RB)</summary>
        public int GiftMin = 4;
        public int GiftMax = 1402;
        /// <summary>Админ-панель: максимум за одну выдачу (было 100 000 RB)</summary>
        public int AdminGiveMax = 15000;
        /// <summary>/giveredsall: максимум каждому (было 500 RB)</summary>
        public int AdminGiveAllMax = 70;

        // ── Награды (суммы, не цены: round(RB × 0.14018), минимум 1) ──
        /// <summary>За дневной онлайн 2 / 4 / 8 часов (было 1 / 2 / 4 RB)</summary>
        public int[] OnlineRewards = { 1, 1, 1 };
        /// <summary>За 300 часов онлайна в месяц (было 500 RB)</summary>
        public int MonthlyOnlineReward = 70;
        /// <summary>Новичку за ввод реф-кода при достижении 3 уровня (было 100 RB)</summary>
        public int RefCodeActivationReward = 14;
        /// <summary>Колесо удачи в казино: случайно от Min до Max включительно (было 50..99 RB)</summary>
        public int LuckyWheelMin = 7;
        public int LuckyWheelMax = 14;
        /// <summary>Обмен праздничных коинов: сколько коинов за 1 UZC (было 3 коина = 1 RB)</summary>
        public int FestiveCoinsPerUnit = 21;

        // ── Пополнение ──
        /// <summary>Бонус к пополнению при IsSaleEnable: от суммы (UZC) → процент. Было 1 000 / 3 000 / 10 000 / 20 000 RB.</summary>
        public int[] TopupBonusFrom = { 140, 421, 1402, 2804 };
        public int[] TopupBonusPercent = { 10, 20, 30, 50 };
        /// <summary>Еженедельные награды за сумму пополнений (слоты 9..13). Было 15 000 / 30 000 / 60 000 / 100 000 / 140 000 RB.</summary>
        public int[] WeeklyTopupThresholds = { 2103, 4205, 8411, 14018, 19625 };
    }
}
