# Ранбук: миграция RB → UZC и автономеров (одноразово)

Скрипт `scripts/migrate-uzc.ps1` (Windows PowerShell 5.1, на ПК сервера) + `database/migrations/2026-10-uzc.sql`.
Части: `Uzc` (балансы, цены в БД и `settings/*.json`, `donatePrices.json`) и `Plates` (новые номера `RRLDDDLL`
для `vehicles`, штрафов `vehicleticket` и предметов-номеров ItemId 272). По умолчанию `-Part All`.
Правила пересчёта и таблицы «было → стало» — `docs/UZC-CONVERSION.md`.

Защита от повтора: маркеры `D:\redage\backups\uzc-done.marker`, `D:\redage\backups\plates-done.marker` и строки
`uzc-2026-10` / `plates-2026-10` в `ra3_main.uzc_migration`. Пароль БД берётся из `settings\mainDB.json` и
передаётся только через `MYSQL_PWD`, в вывод не попадает.

## 0. Подготовка (с Mac)

```sh
ssh mark@10.8.0.2 "if not exist D:\redage\uzc-migration mkdir D:\redage\uzc-migration"
scp scripts/migrate-uzc.ps1 database/migrations/2026-10-uzc.sql settings/donatePrices.json \
    "mark@10.8.0.2:D:/redage/uzc-migration/"
```

Все три файла должны лежать рядом: скрипт ищет SQL и `donatePrices.json` в своей папке
(`-SqlFile`, `-DonatePricesSource` — если нужно иначе).

## 1. Dry-run (только SELECT, сервер может работать)

```sh
ssh mark@10.8.0.2 "powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\uzc-migration\migrate-uzc.ps1"
```

Проверить в выводе: `rounding cross-check SQL == PowerShell: OK`; таблицу settings (VIP 39/69/99/139, подписка 349,
`Convert` 5 → 35, `HappyHoursRB` 50 → 7); `accounts.redbucks` 4 497 240 → 630 423; число машин и предметов-номеров.
Пишется только превью-CSV номеров в `%TEMP%\uzc-dryrun-<ts>\` (номера случайные, при -Apply будут другими).

## 2. Apply

Порядок: остановить сервер → миграция → залить код (коммит «UZC…/Номера…») → собрать → запустить.
Миграция без нового кода и новый код без миграции — нельзя.

Остановка без перезапуска (в PowerShell на ПК; `start-redage.ps1` после остановки сразу запускает сервер, поэтому здесь
только его первая половина):

```powershell
$p = Get-CimInstance Win32_Process -Filter "Name='ragemp-server.exe'" | Where-Object { $_.ExecutablePath -like 'D:\redage\*' }
if ($p) {
  New-Item -ItemType File -Force D:\redage\server\stop.flag | Out-Null      # сервер сохраняет всё и выходит (~60 с)
  $deadline = (Get-Date).AddSeconds(150)
  while ((Get-Date) -lt $deadline -and (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue)) { Start-Sleep 3 }
  if (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue) { 'НЕ остановился - не продолжать' } else { 'остановлен' }
  Remove-Item D:\redage\server\stop.flag -Force -ErrorAction SilentlyContinue
}
```

Миграция:

```sh
ssh mark@10.8.0.2 "powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\uzc-migration\migrate-uzc.ps1 -Apply"
```

Что делает: бэкап в `D:\redage\backups\uzc-<ts>\` (`settings\*.json`, `db\ra3_main.sql` — accounts, compensation,
case_wins, vehicles, vehicleticket, items_data; `db\ra3_mainconfig.sql` — roulette, clothes_*, bus_products,
bpawards*, everydayaward) → SQL одной транзакцией → запись JSON (BOM и прочие ключи сохраняются) → создание
`settings\donatePrices.json`, если его нет → маркер `uzc-done.marker` → номера одной транзакцией
(`plates.sql`, карта `plates-map.csv` в папке бэкапа) → маркер `plates-done.marker` → сводка «было / ожидалось /
стало» (все строки должны быть `ok`).

Если упала часть `Plates` после успешной `Uzc` — исправить причину и запустить только её:
`... migrate-uzc.ps1 -Apply -Part Plates`. Повторный запуск уже выполненной части скрипт отклоняет.

Затем — обычная выкладка кода (`CLAUDE.md` → «Выкладка»): синхронизация `dotnet/resources` и `client_packages`
(без `settings\*.json`!), `deploy-redage.ps1`, `start-redage.ps1`. Проверить в игре баланс (630 423 UZC), цены,
обмен 1 UZC = 350 $, номера машин вида `01 D 899 RB`, ключи и гараж.

## 2a. Всё одной командой (на ПК сервера)

`scripts/deploy-full.ps1 -Migrate` делает шаги 2 подряд и останавливается на первой ошибке: остановка через `stop.flag`
(не остановился за 150 с — выход без изменений) → `migrate-uzc.ps1 -Apply` → вайп номеров телефонов
(`database/migrations/2026-10-phones.sql`, дамп `characters, items_data, case_wins, phonemessage, phoneinfo, advertised`
в `D:\redage\backups\phones-<ts>\`, повтор пропускается по строке `phones-2026-10` в `uzc_migration`) → синхронизация
`dotnet\resources` и `client_packages` (без `settings\*.json`) → сборка → `start-redage.ps1`. Файлы миграции UZC должны
лежать в `D:\redage\uzc-migration\` (скрипт, SQL, `donatePrices.json`). Обычная выкладка без миграций — без `-Migrate`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\dev\scripts\deploy-full.ps1 -Migrate
```

Вайп номеров: у персонажей `sim = -1`, удаляются SIM-предметы (item 271), невыданные выигрыши «Сим-карта», все SMS,
очищаются контакты/недавние/чёрный список. Новые номера: `+998 КК ХХХ-ХХ-ХХ` (int из 9 цифр), обычные коды 90/93/95/97
(24/7 за $), донатные 99/88/77/66/55 (донат, паки, кейсы). Откат вайпа — импорт дампа из папки `phones-<ts>`.

## 3. Откат (только до запуска сервера с новыми данными — дампы перезапишут таблицы целиком)

1. Остановить сервер (п. 2), вернуть старый код (коммит до fd310de) и пересобрать.
2. В PowerShell на ПК (`<ts>` — папка из вывода `-Apply`):

```powershell
$bk  = 'D:\redage\backups\uzc-<ts>'
Copy-Item "$bk\settings\*.json" D:\redage\server\settings\ -Force
Remove-Item D:\redage\server\settings\donatePrices.json -ErrorAction SilentlyContinue   # только если его создал скрипт
$cfg = Get-Content D:\redage\server\settings\mainDB.json -Raw | ConvertFrom-Json
$mysql = (Get-ChildItem "C:\Program Files\MariaDB*\bin\mysql.exe" | Select-Object -First 1).FullName
$env:MYSQL_PWD = $cfg.Password
cmd /c "`"$mysql`" --default-character-set=utf8mb4 -h $($cfg.Server) -u $($cfg.User) $($cfg.DataBase) < $bk\db\ra3_main.sql"
cmd /c "`"$mysql`" --default-character-set=utf8mb4 -h $($cfg.Server) -u $($cfg.User) $($cfg.DataBase)config < $bk\db\ra3_mainconfig.sql"
& $mysql -h $cfg.Server -u $cfg.User $cfg.DataBase -e "DELETE FROM uzc_migration WHERE step IN ('uzc-2026-10','plates-2026-10')"
Remove-Item Env:MYSQL_PWD
Remove-Item D:\redage\backups\uzc-done.marker, D:\redage\backups\plates-done.marker -ErrorAction SilentlyContinue
```

(Путь бэкапа без пробелов — иначе кавычки в `cmd /c` ломаются.) Откатить только номера: восстановить из дампа
`vehicles`, `vehicleticket`, `items_data` нельзя выборочно этим дампом — используйте `plates-map.csv`
(`auto_id, Old, New`) для обратного `UPDATE`, затем удалите строку `plates-2026-10` и `plates-done.marker`.
