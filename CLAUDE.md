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

## Состояние на 14.10.2026 (вечер)
Всё ниже выложено на живой сервер (`E:\redage\server`, `scripts/deploy-full.ps1`; миграции UZC и телефонов применены).
Ветка `claude/main-menu-stage2` (PR #1 уже влит в main, дальше коммиты в ту же ветку).
- Ранее: аудит безопасности, мгновенное сохранение (PersistenceService, 3 с), админ-панель F6, новые кейсы
  (`Cases/CaseService.cs`), VIP-магазин (`Chars/VipShop.cs`), «Сапёр», RB → UZC (`docs/UZC-CONVERSION.md`), номера авто
  РУз (`Core/Plates.cs`, `Core/PlateShop.cs`), номера телефонов +998 (`Players/Phone/Sim/Repository.cs` + `api/phone.js`).
- Главное меню (`src_cef/src/views/mainmenu`, клавиша **M**, F9 — «Магазин»), репорты-диалоги (`Core/ReportDialogs.cs`).
- Перенесено на макеты Claude Design (холст https://claude.ai/artifact/SpNsnjiogVZJHzcideXbuF, файлы `project/*.dc.html`):
  HUD (`views/player/hudevo`, рамка радара — `.hd-radar` по прямоугольнику от клиента `getMinimapAnchor`), инвентарь
  (`views/player/menu/elements/inventory`, логика старая, разметка новая), вход/регистрация (`newauthentication/start`),
  выбор персонажа (`newauthentication/chars/list`), создание персонажа (`chars/create`, оболочка; внутренние блоки старые),
  экран загрузки (`components/fadecontainer`), банкомат (`views/player/atm`), магазины 24/7 (`business/menu`),
  Ammu-Nation (`business/weaponshop`), одежда/барбер/тату (`business/clothes`), заправка (`views/player/gasStation`).
  Общие стили: `ui/ds/store-ds.scss` (панель магазина), иконки для любого экрана — `node ui/ds/gen_icons.mjs <root> <out.css> <иконки…>`.
- Иконки одежды — 160px WebP в `client_packages/interface/cloud/inventoryItems/clothes` (132 МБ, `scripts/clothes-icons-webp.js`).
- Машина из кейса при «Забрать» создаётся сразу (`Chars/Repository.cs` RouletteGrant); нет места — купон на склад GoPostal.
- Безопасность: компьютер полиции проверяет фракцию (`Fractions/Police.cs` CanUsePoliceComputer), штраф без денег не
  начисляет казне, ставка Арены/Мафии 1..10000 на сервере. Розыск без компьютера — команда `/su` (оставить!).
- Ответы/задания для Claude Design — `docs/CLAUDE-DESIGN-TASKS.md` (Claude Code не может писать в его чат сам).

Идёт сейчас: проверка GPS — мод радара `x64/data/cdimages/scaleform_platform_pc.rpf` убран (копия в
`D:\redage\backups\minimap-mod-20261014\`), ждём, появится ли линия маршрута. Не появится — вернуть файл.

Дальше по списку (перенос макетов): LS Customs (`views/vehicle/lscustom`), автосалон, диалоги NPC и центр занятости,
телефон (34 макета), дом/бизнес, компьютер полиции + окно штрафа, лобби мини-игр, мелкие окна, экраны-заглушки меню, чат HUD.

Открытые вопросы:
- Нужно от владельца: ссылки Telegram/Discord (экраны входа и загрузки), свой номерной знак РУз (DLC), адреса RedAge
  (форум в подсказках, радио в телефоне), поднимать ли цены магазинов, отделения банков Fleeca на карте.
- Для дизайна «нужен сервер»: розыск из компьютера полиции, хранение неоплаченных штрафов, права жильцов, график выручки
  бизнеса, история операций банкомата.
- Баги: «Script error.» при входе (нужна консоль CEF), банкомат после внесения не закрывается (`atmClose`/`closeatm`),
  ползание не синхронизируется (`Snake`), `/businessmanage` открывает неработающее окно, `client.compass` в чате,
  нет шкалы погрузки у армии (`showLoader`).
- Узбекские машины — DLC-паки только с согласия владельца на каждый.
- Массовые замены в PowerShell: в `@(@('a','b' + "`n" + 'c'))` запятая сильнее `+` — теряются строки (так ломалось меню).
  Heredoc в Bash съедает `\` — скрипты с регулярками писать инструментом Write.
