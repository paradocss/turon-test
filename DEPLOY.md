# Deploy notes

## CDN assets

The client UI (CEF) and the hidden sound browser used to load images, sounds, video and the
sound-API JavaScript from a third-party CDN, `https://cdn-ra3.ragemp.pro/`. Anything that CDN served
ran (or was rendered) inside every player's game client, so it is now hosted locally and shipped
with `client_packages`:

| Local path (server)                                   | In git | What |
|-------------------------------------------------------|--------|------|
| `client_packages/interface/cloud/`                    | no (.gitignore) | mirror of `https://cdn-ra3.ragemp.pro/cloud/` (~33k files, ~3.8 GB: clothes icons 3.1 GB, roulette, vehicles, npc voice, sounds, emoji, webm animations) |
| `client_packages/interface/soundapi/index.html`, `index.js` | yes | sound-API page (Howler.js bundle). Base URL patched from the CDN to `package://interface/` |

Code that points at them:

- `client_packages/interface/local.html` — `document.cloud = "package://interface/cloud/"`
  (every `document.cloud + "img/…"` in `src_cef` resolves to the local mirror).
- `src_client/synchronization/sounds.js` — `mp.browsers.new("package://interface/soundapi/index.html")`.
- `src_client/phone/index.js`, `src_client/battlepass/battlepass.js` — hard-coded image URLs → `package://interface/cloud/…`.

### Re-mirroring

The `cloud/` folder is not in git. To (re)create it on the server PC (Windows PowerShell 5.1 + curl.exe):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\mirror-cdn.ps1 -Dest D:\redage\server\client_packages\interface
```

- Crawls the nginx autoindex listings, downloads with `curl.exe --parallel`, then verifies every file size
  against the listing; re-running only fetches missing / mismatched files.
- Executable/script file types are never downloaded.
- Work files and the log are written to `D:\redage\_mirror-cdn\` (`-Work`, outside client_packages) (`manifest.tsv`, `mirror.log`, `curl-errors.log`);
  that folder can be deleted afterwards.
- Run it detached over SSH so it survives the session:
  `Invoke-CimMethod Win32_Process Create @{CommandLine='powershell -ExecutionPolicy Bypass -File D:\redage\mirror-cdn.ps1'}`.

Note: RAGE:MP sends `client_packages` to every player on first join (cached afterwards), so the mirror
makes the first download several GB larger. If that is too much, the biggest folder is
`cloud/inventoryItems/clothes/` (clothing icons in inventory / clothing shops).

If a new build of the CDN content is ever needed, never point the code back at the third-party host —
mirror again and ship locally.

## Clothing icons (HTTP, port 22012)
`cloud/inventoryItems/clothes` (~3.1 GB, 25k files) is NOT shipped in client_packages. It lives in `D:\redage\cdn\cloud\...`
and is served by `scripts/cdn-server.js` (`node D:\redage\cdn-server.js D:\redage\cdn 22012`, firewall rule "RedAge CDN 22012/tcp").
`client_packages/interface/local.html` sets `document.cloudClothes`; for remote players replace 127.0.0.1 with the public IP/domain.
The server does not autostart after a PC reboot — start it again (or add it to Task Scheduler).

## Иконки одежды для игроков не с этого ПК
По умолчанию `interface/local.html` указывает `document.cloudClothes = http://127.0.0.1:22012/cloud/` — работает только для игры на самом сервере.
Для остальных игроков впишите внешний адрес в `settings/serverSettings.json` на сервере:

    "ClothesCdnUrl": "http://<внешний IP или домен>:22012/cloud/"

Сервер отправит его клиенту при входе (событие `client.cdn.clothes`). Порт 22012/tcp должен быть открыт (проброшен на роутере), как и 22010/22011.

## Автозапуск сервера иконок
`scripts/install-cdn-autostart.ps1` (копия лежит в `D:\redage\`) — запустить один раз в PowerShell от администратора:

    powershell -ExecutionPolicy Bypass -File D:\redage\install-cdn-autostart.ps1

Создаёт задачу планировщика «RedAge CDN (clothing icons)» на запуск при загрузке Windows.

## Свои версии файлов CDN
`scripts/cdn-overrides/` повторяет структуру `client_packages/interface/cloud/`. После повторного `mirror-cdn.ps1` скопируйте эти файлы поверх
(например, `img/roulette/keys_6.png` — картинка «Редкого кейса» без логотипа RedAge).
