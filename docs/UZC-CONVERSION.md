# Перевод донат-валюты RB → UZC (UzCoin)

Донат-валюта сервера — **UZC (UzCoin)**, 1 UZC = 1 000 сум. Раньше — RB (RedBucks, 1 RB = 1 ₽).
Курс перевода: 140,18 сум/₽ (ЦБ РУз) → **F = 0,14018 UZC за 1 RB**. Перевод делается один раз;
дальше все цены ведутся в UZC (в коде, в `settings/*.json`, в БД и в админ-панели → «Цены»).

Имена колонок БД (`accounts.redbucks`, `returnRB`, …), свойств C# (`RedBucks`, `PriceRB`, `GiveRb`) и событий
(`client.donatepack.rb`, `accountRedbucks`) **не менялись** — это только хранилище. Меняется отображение и значения.

## Правила округления

| Что | Правило | Примеры |
|---|---|---|
| Цены (то, что списывается) | v = x·F, «красиво»: v < 10 → целое, минимум 1; 10–99 → …5 или …9 (при равенстве — меньшее); 100–999 → …9 с шагом 10; ≥ 1 000 → …99 с шагом 100 | 1 000 RB → 139; 19 999 → 2 799; 99 → 15; 50 → 7 |
| Суммы (то, что выдаётся) | round(x·F), минимум 1 | 500 RB → 70; 100 → 14; 1 RB → 1 |
| Обмен на $ | 1 UZC = 350 $ (`donationsSettings.Convert` 5 → 35; курс = 10 × Convert) | 10 RB = 500 $ ↔ 1,4 UZC ≈ 490 $ |
| Балансы игроков | round(x·F) | 4 497 240 RB → 630 423 UZC |

Эталонная реализация правил — в `scripts/migrate-uzc.ps1` (другой шаг работ) и в том же виде в SQL-миграции
`database/migrations/2026-10-uzc.sql`.

## Было → стало: цены

### Услуги, лимиты, мини-игры (`settings/donatePrices.json` — новый файл)

| Поле | Было, RB | Стало, UZC |
|---|---|---|
| Смена внешности `ChangeAppearance` | 1 000 | 139 |
| Смена имени `ChangeName` | 800 | 109 |
| Снятие варна `Unwarn` | 1 000 | 139 |
| Доп. слот персонажа `CharSlot` | 1 000 | 139 |
| Создание реф-кода `RefCodeCreate` | 228 | 29 |
| SIM-номер `SimNumbers` (1…9 цифр) | 55 000 / 45 000 / 35 000 / 25 000 / 20 000 / 15 000 / 10 000 / 7 500 / 5 000 | 7 699 / 6 299 / 4 899 / 3 499 / 2 799 / 2 099 / 1 399 / 1 099 / 699 |
| Номер авто `VehicleNumbers` (уровни 1…5) | 5 000 / 7 000 / 10 000 / 15 000 / 35 000 | 699 / 979 / 1 399 / 2 099 / 4 899 (уровень 0 — 500 000 $) |
| Battle Pass премиум `BattlePassPremium` | 19 999 | 2 799 |
| Battle Pass прямой платёж `BattlePassPremiumPayment` | 1 999 | 279 |
| Battle Pass уровни `BattlePassLevels` (+1 / +5 / +25) | 1 600 / 6 666 / 29 999 | 229 / 939 / 4 199 |
| Battle Pass выполнить задание `BattlePassSkipTask` | 150 | 19 |
| Battle Pass обновить задания `BattlePassRefreshTasks` | 500 | 69 |
| Сапёр: ставка `SapperBetMin` / `SapperBetMax` | 10 / 5 000 | 1 / 699 |
| Сапёр: макс. выигрыш `SapperMaxPayout` | 15 000 | 2 099 |
| Премиум-одежда `DonateClothes` (36 позиций, по id) | 1 000 … 35 000 | 139 … 4 899 (по правилу цен) |
| Подарок UZC `GiftMin` / `GiftMax` | 25 / 9 999 | 4 / 1 402 |
| Админ-панель выдача `AdminGiveMax` | 100 000 | 15 000 |
| `/giveredsall` `AdminGiveAllMax` | 500 | 70 |

### VIP и подписка (`settings/donatesPremiumData.json`)

| | Было, RB | Стало, UZC |
|---|---|---|
| Подписка (30 дней) | 2 499, 35 RB/день | 349, **5 UZC/день** |
| VIP Silver / Gold / Platinum / Diamond | 299 / 499 / 699 / 999 | 39 / 69 / 99 / 139 |
| VIP на 90 дней (скидка 15 %, считается кодом) | — | 100 / 176 / 253 / 355 |
| Platinum: бонус на PayDay | +2 RB каждый PayDay | +1 UZC каждый 4-й PayDay (час сервера кратен 4) |
| Diamond и Media: бонус на PayDay | +5 RB каждый PayDay | +1 UZC каждый 2-й PayDay (час кратен 2) |

Бонусы VIP без состояния: сервер смотрит на `DateTime.Now.Hour % PlatinumPaydayEvery` (`DiamondPaydayEvery`).

### Наборы (`settings/donatePack.json → PriceRB`)

| Набор | Было, RB | Стало, UZC |
|---|---|---|
| На ход ноги / Стартовый / Продвинутый / Заряженный | 499 / 999 / 2 499 / 4 999 | 69 / 139 / 349 / 699 |
| Хорошее начало / Большие планы / Жирный чек | 7 999 / 8 999 / 9 999 | 1 099 / 1 299 / 1 399 |
| Отличное начало / ЛЕГЕНДА / Прекрасное начало / Батя | 17 999 / 19 999 / 29 999 / 49 999 | 2 499 / 2 799 / 4 199 / 6 999 |

`GiveMoney` (игровые $ в наборе) не менялись.

### Кейсы (`settings/rouletteCasesData.json → Price`)

| Кейс | Было, RB | Стало, UZC |
|---|---|---|
| Стандартный / Странный / Особенный / Редкий | 99 / 249 / 499 / 999 | 15 / 35 / 69 / 139 |
| Лютый / Мужской / Женский | 2 499 / 2 999 / 2 999 | 349 / 419 / 419 |
| Экзотический / Легендарный / Интересный / Вертолётный | 7 777 / 5 555 / 3 999 / 8 888 | 1 099 / 779 / 559 / 1 199 |
| Бронированный и 6 кейсов Battle Pass | 5 000 | 699 |
| Эксклюзивный (код) | 100 | 14 |

`casesConfig.json → FreeCaseExpensiveRB` (порог «дорогого» приза в бесплатных кейсах): 250 → 35.
Призы «RedBucks» в `ra3_mainconfig.roulette`: `valueMin/valueMax/returnRB` по правилу сумм, `name` → `UzCoin`
(код принимает оба имени).

### Семья, гаражи, питомцы

| Поле | Файл | Было, RB | Стало, UZC |
|---|---|---|---|
| Вторая семья `SecondOrgPrice` | pricesSettings.json | 50 000 | 6 999 |
| Смена типа семьи `UpdateTypeOrganization` | pricesSettings.json | 1 999 | 279 |
| Смена лидера `UpdateOrganizationLeader` | pricesSettings.json | 250 | 35 |
| Гараж 10→15 / 15→23 / 23→38 мест `GaragesPrice[6..8]` | pricesSettings.json | 10 000 / 25 000 / 50 000 | 1 399 / 3 499 / 6 999 |
| Питомцы за донат (id 1 / 2 / 7 / 11) | petsShop.json | 7 000 / 8 000 / 2 500 / 15 000 | 979 / 1 099 / 349 / 2 099 |
| Премиум-одежда в магазинах (`clothes_*.donate`, БД) | ra3_mainconfig | 100 … 20 000 | по правилу цен |
| Донат-автосалон (`bus_products.otherPrice`, type = −2) | ra3_mainconfig | 12 500 … 160 000 | по правилу цен |

## Было → стало: выдаваемые суммы

| Что | Было, RB | Стало, UZC | Где |
|---|---|---|---|
| Дневной онлайн 2 / 4 / 8 ч | 1 / 2 / 4 | 1 / 1 / 1 | `donatePrices.OnlineRewards` |
| 300 часов в месяц | 500 | 70 | `MonthlyOnlineReward` |
| Новичку за ввод реф-кода (3 уровень) | 100 | 14 | `RefCodeActivationReward` |
| Пригласившему за рефералов (16 ступеней) | 5 … 50 | 1 … 7 | `Chars/Repository.cs RefferalsData` |
| Колесо удачи в казино | 50–99 | 7–14 | `LuckyWheelMin/Max` |
| Обмен праздничных коинов | 3 коина = 1 RB | 21 коин = 1 UZC | `FestiveCoinsPerUnit` |
| Счастливые часы | 50 | 7 | `donationsSettings.HappyHoursRB` |
| Бонус к пополнению (`IsSaleEnable`) | от 1 000 / 3 000 / 10 000 / 20 000 RB → +10/20/30/50 % | от 140 / 421 / 1 402 / 2 804 UZC | `TopupBonusFrom/Percent` |
| Еженедельная награда за пополнения (слоты 9–13) | 15 000 / 30 000 / 60 000 / 100 000 / 140 000 | 2 103 / 4 205 / 8 411 / 14 018 / 19 625 | `WeeklyTopupThresholds` |
| Ежедневная награда «донат» (`everydayaward` type 3) | 1 000 | 140 | БД |
| Battle Pass награды типа Donate (сезоны 1–4) | 100 … 1 000 | 14 … 140 | код сезонов + `bpawards*` в БД |
| Объединение аккаунтов (Merger) | 500 (+3 000) | 70 (+421) | `Accounts/Merger` |
| Пополнение через шлюз | 1 RB за 1 ₽ | сумма зачисляется как UZC 1:1 (шлюз выключен, `IsCheck=false`) | `MoneySystem/Donations.cs` |

## Что лежит в `settings/donatePrices.json`

Новый файл (модель `NeptuneEvoSDK/Models/DonatePrices.cs`), загружается в `Main.LoadServerSettings` и сохраняется
в `SaveServerSettings`. После `client.init` сервер шлёт его JSON событием `client.donatePrices`; клиент кладёт
в CEF-стор `serverDonatePrices` (`src_cef/src/store/server.js`), откуда берут цены экраны: услуги, SIM-номера,
Сапёр, Battle Pass (премиум, уровни, задания). Подпись валюты в интерфейсе — `src_cef/src/ui/ds/currency.js`
(`DONATE = "UZC"`, `DONATE_NAME = "UzCoin"`).

Разделы файла: услуги (`ChangeAppearance`, `ChangeName`, `Unwarn`, `CharSlot`, `RefCodeCreate`), номера
(`VehicleNumbers`, `SimNumbers` — массивы `{Price, Currency, Rarity}`), Battle Pass (`BattlePassPremium`,
`BattlePassPremiumPayment`, `BattlePassLevels` `{Price, Levels}`, `BattlePassSkipTask`, `BattlePassRefreshTasks`),
Сапёр (`SapperBetMin/Max`, `SapperMaxPayout`), одежда (`DonateClothes[36]`), VIP-бонусы (`PlatinumPaydayAmount/Every`,
`DiamondPaydayAmount/Every`), переводы и лимиты (`GiftMin/Max`, `AdminGiveMax`, `AdminGiveAllMax`), награды
(`OnlineRewards[3]`, `MonthlyOnlineReward`, `RefCodeActivationReward`, `LuckyWheelMin/Max`, `FestiveCoinsPerUnit`),
пополнение (`TopupBonusFrom/Percent`, `WeeklyTopupThresholds`).

Остальные цены остаются в своих файлах: `donatesPremiumData.json` (VIP, подписка), `donatePack.json` (наборы),
`rouletteCasesData.json` (кейсы), `casesConfig.json`, `pricesSettings.json` (семья, гаражи), `petsShop.json`,
`donationsSettings.json` (`Convert`, `HappyHoursRB`, `Multiplier`).

## Админ-панель → «Цены» (только директор)

Вкладка видна логинам из `serverSettings.DirectorLogins` (`access.prices`, `min = -1`). Запрос `prices` отдаёт все
разделы выше одним списком «раздел → поле → значение»; действие `prices.set(key, value)` проверяет диапазон, пишет
нужный `settings/*.json` через `Settings.Save` и применяет в памяти: `donatePrices` сразу рассылается игрокам
(`client.donatePrices`), `Convert`/`Multiplier` — повторным `client.init`, цена кейса обновляется и в кэше
`client.donate.init`. Каждое сохранение — в `PanelLog` и `GameLog.Admin`.

## Миграция живого сервера

Выполняется один раз скриптом `scripts/migrate-uzc.ps1` (пишется отдельным шагом; не запускать до одобрения):

1. Сервер остановлен (`stop.flag`), скрипт отказывается работать на запущенном сервере.
2. Защита от повторного запуска: маркер `D:\redage\backups\uzc-done.marker` и таблица `uzc_migration` в БД.
3. Бэкап в `D:\redage\backups\uzc-<ts>\`: `settings\*.json` и `mysqldump` таблиц `accounts`, `roulette`, `clothes_*`,
   `bus_products`, `bpawards*`, `everydayaward`, `compensation`, `case_wins`.
4. Конвертация JSON (UTF-8 с BOM сохраняется, прочие ключи не трогаются): `donatesPremiumData`, `donatePack`,
   `rouletteCasesData`, `casesConfig`, `pricesSettings`, `petsShop`; в `donationsSettings` — только `Convert` → 35 и
   `HappyHoursRB`; пароль БД платежей не печатается. Новый `donatePrices.json` создаётся сервером при первом старте.
5. SQL одной транзакцией (`database/migrations/2026-10-uzc.sql`): `accounts.redbucks`, `ReceivedAwardDonate`,
   `compensation.Donate`, `case_wins.price/amount`, `roulette.returnRB` и RB-призы (`valueMin/Max`, `name → 'UzCoin'`,
   `desc` «от X до Y»), `clothes_*.donate`, `bus_products.otherPrice` (type = −2), `bpawards*` type 3,
   `everydayaward` type 3.
6. Сводка «было/стало» (баланс 4 497 240 → 630 423; VIP 39/69/99/139; подписка 349), без секретов.

Порядок: остановить сервер → миграция → залить код → собрать → запустить → проверить баланс и цены в игре
(донат, кейсы, админка, HUD, телефон), обмен 1 UZC = 350 $, PayDay-бонус VIP, подписка +5 UZC.

**Откат:** остановить сервер, вернуть `settings\*.json` и дампы из `D:\redage\backups\uzc-<ts>\`, удалить маркер и
строку в `uzc_migration`, откатить код на коммит до «UZC: …».
