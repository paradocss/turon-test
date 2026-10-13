# Проект: GTA 5 RP-сервер «бонусник» (RedAge 3.0 / NeptuneEvo, RAGE:MP), ориентирован на Узбекистан

Личный проект Марка. Общение — на русском. Сервер в духе Majestic RP: большой старт, донат-валюта UZC
(UzCoin, 1 UZC = 1000 сум), кейсы, VIP, Battle Pass. RAGE:MP официально закрыт (31.08.2026), работает через
direct connect — риск остаётся, владелец в курсе.

## Где что
- Репозиторий: этот (`github.com/paradocss/turon-test`, приватный). Рабочая копия для разработки на ПК — см. ниже.
- Живой сервер: **`E:\redage\server`** (SSD; перенесён с HDD 13.10.2026, старая копия `D:\redage\server.old-20261013-210318`).
  Порты 22010/udp игра, 22011/tcp раздача клиенту, 22012/tcp сервер иконок одежды из `D:\redage\cdn`. Скрипты
  `D:\redage\start-redage.ps1` / `deploy-redage.ps1` и `scripts/deploy-full.ps1` уже указывают на E:. Ниже, где написано
  `D:\redage\server`, читать `E:\redage\server`.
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

## Состояние на 14.10.2026 (ночь)
Всё ниже выложено на живой сервер (`E:\redage\server`, `scripts/deploy-full.ps1`; миграции UZC и телефонов применены).
- Ранее: аудит безопасности, мгновенное сохранение (PersistenceService, 3 с), админ-панель F6, новые кейсы
  (`Cases/CaseService.cs`), VIP-магазин (`Chars/VipShop.cs`), «Сапёр», RB → UZC (`docs/UZC-CONVERSION.md`), номера авто
  РУз (`Core/Plates.cs`, `Core/PlateShop.cs`), номера телефонов +998 (`Players/Phone/Sim/Repository.cs` + `api/phone.js`).
- Главное меню (`src_cef/src/views/mainmenu`, клавиша **M**, F9 — сразу «Магазин»): Персонаж (основное, статистика,
  транспорт `server.mainmenu.cars`, имущество `server.mainmenu.prop` + оплата налога, навыки, работы), Фракция (API
  планшета), Магазин целиком, Кейсы, Награды (BP, ежедневные, донат), Мини-игры, Поддержка, Настройки. Стили экранов
  генерируются из макета: `views/mainmenu/gen_menu.mjs` (canvas Claude Design → menu.gen.css / screens.gen.css).
- Репорты — диалоги (`Core/ReportDialogs.cs`, таблица `report_messages` создаётся при старте): закрывает игрок или админ.
- Клавиши: M — главное меню (бинд №63), телефон — стрелка вверх (№30), I — старое меню (инвентарь, квесты, мероприятие).
- HUD по макету (`views/player/hudevo`: `hud-ds.scss` + `hud-icons.css` из `gen_hud_icons.mjs`, `keyLabel.js`): правый
  верх, левый низ, спидометр, уведомления, баннер выигрыша. Чат и мелкие блоки (капты, войны) — ещё старые.
- Ответы/задания для Claude Design — `docs/CLAUDE-DESIGN-TASKS.md` (Claude Code не может писать в его чат сам).

Открытые вопросы:
- Инвентарь в новом дизайне (макет на холсте, ждёт правок по `docs/CLAUDE-DESIGN-TASKS.md`); экраны «Анимации»,
  «Задания», «Достижения» в меню; чат HUD.
- Сервер не проверяет тип предмета при переносе в инвентаре (быстрые слоты, сейфы, склады) — только клиент; нужна
  серверная проверка (`Chars/Repository.cs` ItemsMove).
- Иконки одежды с `http://127.0.0.1:22012` блокируются браузером игры (Private Network Access).
- Старый баг RedAge: `src_client/player/chat.js:92` эмитит `client.compass(...)` (ReferenceError в CEF).
- `jobjoin` на сервере не проверяет, что игрок у центра занятости (можно устроиться удалённо).
- Узбекские машины — DLC-паки только с согласия владельца на каждый.
- Массовые замены в PowerShell: в `@(@('a','b' + "`n" + 'c'))` запятая сильнее `+` — теряются строки (так ломалось меню).