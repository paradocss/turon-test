# Проект: GTA 5 RP-сервер «бонусник» (RedAge 3.0 / NeptuneEvo, RAGE:MP), ориентирован на Узбекистан

Личный проект Марка. Общение — на русском. Сервер в духе Majestic RP: большой старт, донат-валюта UZC
(UzCoin, 1 UZC = 1000 сум), кейсы, VIP, Battle Pass. RAGE:MP официально закрыт (31.08.2026), работает через
direct connect — риск остаётся, владелец в курсе.

## Где что
- Репозиторий: этот (`github.com/paradocss/turon-test`, приватный). Рабочая копия для разработки на ПК — см. ниже.
- Живой сервер: `D:\redage\server` (порты 22010/udp игра, 22011/tcp раздача клиенту, 22012/tcp сервер иконок одежды
  из `D:\redage\cdn`). `D:` — HDD: холодный старт (чтение 5 ГБ client_packages) ~17 мин. Перенос на SSD —
  `scripts/move-server-to-e.ps1` → `E:\redage\server` (старая папка остаётся `D:\redage\server.old-<ts>`); после него все
  пути `D:\redage\server` в этом файле читать как `E:\redage\server`, `deploy-full.ps1` находит сервер сам.
- C#: `dotnet/resources/NeptuneEvo` (+ `NeptuneEvoSDK`, `Localization`), сборка `dotnet build NeptuneEvo.sln -c Debug`
  (.NET SDK 8, target netcoreapp3.1). Нужен кастомный `Bootstrapper.dll` RedAge (уже лежит в репо).
- Клиентский JS: `src_client` → webpack → `client_packages/main.js`.
- Интерфейс (CEF, Svelte 3): `src_cef` → `client_packages/interface/build/bundle.{js,css}`.
- Сборка JS: `set NODE_OPTIONS=--openssl-legacy-provider` (для src_cef ещё `--max-old-space-size=6144`), затем `npm run build`.
- Дизайн-система: `src_cef/src/ui/ds/` (стили под `.srv-ui`, масштаб `--srv-rem`, хелпер `r()`); примеры — `src_cef/src/views/cases`,
  `views/mainmenu`, `views/admin/panel`, `views/plates`. Старый Chromium в игре (~80–90): без `:has`, `:is`, container
  queries, `@layer`, вложенного CSS, `aspect-ratio`, `inset`, `gap` у flex; нативный `<select>` не раскрывается.
- Превью интерфейса без игры: `client_packages/interface/_preview.html` + `_preview.js` (моки, не в git), запуск
  `python -m http.server 8765` в `client_packages/interface`, режимы `#players`, `#donate-cases`, `#mainmenu`, `#plates`…
- Документы: `docs/` (ТЗ, ревью макетов, `UZC-CONVERSION.md`, `DONATE-SUBSCRIPTIONS.md`, `BATTLEPASS-SPEC.md`),
  `DEPLOY.md`, `ADMIN-COMMANDS.md`.
- Макеты (Claude Design): меню https://claude.ai/artifact/SpNsnjiogVZJHzcideXbuF, дизайн-система
  https://claude.ai/artifact/VobG8EtTd4atESvwxeYe9n.

## Выкладка на живой сервер (на этом же ПК)
1. Остановить сервер корректно: `D:\redage\start-redage.ps1` сам создаёт `stop.flag`, ждёт сохранения и перезапускает;
   для сборки C# сервер должен быть остановлен (DLL заблокирована) — `D:\redage\deploy-redage.ps1` = остановка + сборка.
2. Синхронизировать `dotnet/resources` из рабочей копии в `D:\redage\server\dotnet\resources` (без bin/obj),
   **никогда не перезаписывать `D:\redage\server\settings\*.json`** — там реальные пароли БД (в репо пароли пустые).
3. Скопировать `client_packages/main.js`, `client_packages/interface/build/*`, `client_packages/interface/index.html`,
   `client_packages/interface/src/ui/ds/fonts/*` в `D:\redage\server\client_packages\...`.
4. `powershell -ExecutionPolicy Bypass -File D:\redage\deploy-redage.ps1` затем `...\start-redage.ps1`;
   порт 22010 открывается после чтения клиентских файлов (~1 мин с исключением Defender).
5. Проверка: `netstat -an | findstr :2201`, хвост `D:\redage\server\server.log` (ошибка `SET GLOBAL max_connections` — старая, безвредная).

## Правила
- Пароли: `settings/mainDB.json`, `donationsSettings.json` на сервере содержат пароли — читать только нужные поля
  (PowerShell `(Get-Content ... | ConvertFrom-Json).Field`), никогда не выводить и не коммитить. Root MariaDB:
  `D:\redage\mariadb-root-password.txt`. Импорт SQL с кириллицей — через `cmd /c mysql ... < file`.
- Перед изменением данных на живом сервере — бэкап (`D:\redage\backups`), миграции идемпотентные, сначала dry-run.
- Коммиты небольшие, с понятным русским описанием.

## Состояние на 13.10.2026 (вечер)
Сделано и работает на сервере: аудит безопасности, мгновенное сохранение (PersistenceService, 3 с; деньги, банк,
UZC/RB, предметы, имущество, склады фракций/организаций/клубов), админ-панель F6 на новом дизайне (права по уровням:
вкладки/блоки скрываются, кнопки с замком), новые кейсы (Cases/CaseService.cs, «Мои кейсы», «Мои выигрыши», гарант,
шансы, категории в `settings/casesConfig.json`, бесплатный кейс за 4 ч без АФК), удалена старая рулетка, оружейные
магазины, «Сапёр» на сервере, VIP: продление 30/90 дней и апгрейд с зачётом (`Chars/VipShop.cs`, `settings/vipShop.json`),
главное меню (этап 1, пока не на клавише M — `views/mainmenu`).

В git, но ЕЩЁ НЕ ВЫЛОЖЕНО (коммит fd310de и позже):
- Перевод донат-валюты RB → UZC: цены `settings/donatePrices.json` (+ остальные settings), тексты, вкладка «Цены» в
  админке (только директор). **Нельзя выкладывать без миграции**: `scripts/migrate-uzc.ps1` +
  `database/migrations/2026-10-uzc.sql` (пересчёт балансов ×0,14018, цен в settings и БД, перегенерация номеров).
  Порядок: dry-run → бэкап → остановить сервер → apply → залить код → собрать → запустить. См. `docs/UZC-CONVERSION.md`.
- Узбекские номера: формат физлиц `01D899RB`, юрлиц/служебных `01899UZB` (`Core/Plates.cs`), пункт «Регистрация
  автономеров» у Mission Row PD за $ (`Core/PlateShop.cs`, `views/plates`), номера юрлиц в донат-магазине за UZC,
  номер — предмет `ItemId.VehicleNumber`, безопасная смена `VehicleManager.RenameNumber`. Проверить позицию NPC в игре.

Сделано 13.10 вечером (в git, выкладка — `scripts/deploy-full.ps1 -Migrate`, его запускает владелец: авто-режим не даёт
Claude останавливать живой сервер):
- Логотип TURON UZ RP (артефакт https://claude.ai/artifact/ERB4GrdPdkw15v4dCwbQrJ) → `src_cef/src/ui/ds/brand/` (загрузка,
  авторизация, HUD, главное меню, админка).
- JS-ошибки CEF пишутся в `ra3_mainlogs.client_tc` с path `cef` (перехват в `interface/local.html` → `utils/cef.js`).
  Жалоба «окна не открываются по клавишам» — причина не найдена, смотреть `client_tc` после захода.
- Номера телефонов РУз: `Players/Phone/Sim/Repository.cs` + `src_cef/src/api/phone.js` (формат, «красота» номера для цены
  доната — правила в двух местах синхронно), 24/7 — выбор оператора, вайп `database/migrations/2026-10-phones.sql`.

Открытые вопросы:
- Иконки одежды с `http://127.0.0.1:22012` блокируются браузером игры (Private Network Access) — нужно перенести их в
  `client_packages` или отдавать с публичного адреса.
- Старый баг RedAge: `src_client/player/chat.js:92` эмитит `client.compass(...)` (ReferenceError в CEF).
- Главное меню этап 2 (фракция, награды/Battle Pass, настройки, инвентарь) по макетам; отдельное донат-окно убрать после переезда магазина.
- Узбекские машины — подобрать DLC-паки (только с согласия владельца на каждый).
