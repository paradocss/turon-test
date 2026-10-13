<#
.SYNOPSIS
  Full deploy from the dev copy to the live server on this PC (Windows PowerShell 5.1, ASCII-only file).

.DESCRIPTION
  1. Graceful stop (stop.flag). If the server does not stop in 150 s the script ABORTS (no kill).
  2. Optional one-time migration: -Migrate runs D:\redage\uzc-migration\migrate-uzc.ps1 -Apply
     (backup + RB->UZC + plates), then the phone numbers wipe database\migrations\2026-10-phones.sql
     (tables dumped to D:\redage\backups\phones-<ts>\ first; skipped if already applied). Aborts on any error.
  3. Sync dotnet\resources (without bin/obj) and client files (main.js, interface build, html, interface\src
     assets) from the dev copy. Never touches D:\redage\server\settings.
  4. dotnet build on the server copy, then start via D:\redage\start-redage.ps1.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\dev\scripts\deploy-full.ps1 -Migrate
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\dev\scripts\deploy-full.ps1
#>
[CmdletBinding()]
param(
    [switch]$Migrate,
    [string]$Dev = 'D:\redage\dev',
    [string]$Server = '',
    [string]$MigrationScript = 'D:\redage\uzc-migration\migrate-uzc.ps1'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
function Head([string]$s) { Write-Host ''; Write-Host ('==== ' + $s) -ForegroundColor Cyan }
function Fail([string]$s) { Write-Host ('STOP: ' + $s) -ForegroundColor Red; exit 1 }
function Robo([string]$src, [string]$dst, [string[]]$extra) {
    & robocopy $src $dst @extra /NFL /NDL /NJH /NP /R:2 /W:2 | Out-Host
    if ($LASTEXITCODE -ge 8) { Fail "robocopy $src -> $dst failed (code $LASTEXITCODE)" }
}

if (-not $Server) {
    # after scripts\move-server-to-e.ps1 the live server is on the SSD
    $Server = if (Test-Path 'E:\redage\server\ragemp-server.exe') { 'E:\redage\server' } else { 'D:\redage\server' }
}
if (-not (Test-Path (Join-Path $Server 'ragemp-server.exe'))) { Fail "no server in $Server" }
"server: $Server"
if ($Migrate -and -not (Test-Path $MigrationScript)) { Fail "migration script not found: $MigrationScript" }

# ---- 1. stop
Head 'Stop server'
$p = Get-CimInstance Win32_Process -Filter "Name='ragemp-server.exe'" | Where-Object { $_.ExecutablePath -like '?:\redage\*' }
if ($p) {
    New-Item -ItemType File -Force (Join-Path $Server 'stop.flag') | Out-Null
    $deadline = (Get-Date).AddSeconds(150)
    while ((Get-Date) -lt $deadline -and (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue)) { Start-Sleep 3 }
    Remove-Item (Join-Path $Server 'stop.flag') -Force -ErrorAction SilentlyContinue
    if (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue) { Fail 'server did not stop in 150 s - nothing changed' }
    'stopped gracefully'
} else { 'server is not running' }
Start-Sleep 2

# ---- 2. migration
if ($Migrate) {
    Head 'Migration (-Apply)'
    & powershell -NoProfile -ExecutionPolicy Bypass -File $MigrationScript -Apply -ServerDir $Server
    if ($LASTEXITCODE -ne 0) { Fail "migration failed (code $LASTEXITCODE). Server is stopped, code NOT deployed. See docs/MIGRATION-RUNBOOK.md" }
}

# ---- 2b. phone numbers wipe (database/migrations/2026-10-phones.sql), once
if ($Migrate) {
    Head 'Phone numbers wipe'
    $cfg = Get-Content (Join-Path $Server 'settings\mainDB.json') -Raw | ConvertFrom-Json
    $bin = (Get-ChildItem 'C:\Program Files\MariaDB*\bin' -Directory | Select-Object -First 1).FullName
    $mysql = Join-Path $bin 'mysql.exe'
    $dump = Join-Path $bin 'mysqldump.exe'
    $env:MYSQL_PWD = $cfg.Password
    try {
        $done = & $mysql -h $cfg.Server -u $cfg.User -N -e "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$($cfg.DataBase)' AND table_name='uzc_migration'"
        if ([int]$done -gt 0) { $done = & $mysql -h $cfg.Server -u $cfg.User -N $cfg.DataBase -e "SELECT COUNT(*) FROM uzc_migration WHERE step='phones-2026-10'" }
        else { $done = 0 }
        if ([int]$done -gt 0) { 'already applied - skipped' }
        else {
            $bk = Join-Path 'D:\redage\backups' ('phones-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
            New-Item -ItemType Directory -Force $bk | Out-Null
            $out = Join-Path $bk 'ra3_main-phones.sql'
            cmd /c "`"$dump`" --default-character-set=utf8mb4 --single-transaction -h $($cfg.Server) -u $($cfg.User) $($cfg.DataBase) characters items_data case_wins phonemessage phoneinfo advertised > `"$out`""
            if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out) -or (Get-Item $out).Length -lt 1000) { Fail "backup dump failed - wipe NOT applied" }
            "backup: $out"
            $sql = Join-Path $Dev 'database\migrations\2026-10-phones.sql'
            $sqlText = (Get-Content $sql -Raw -Encoding UTF8).Replace('ra3_main.', "$($cfg.DataBase).")
            $tmp = Join-Path $bk '2026-10-phones.sql'
            [IO.File]::WriteAllText($tmp, $sqlText, (New-Object Text.UTF8Encoding($false)))
            cmd /c "`"$mysql`" --default-character-set=utf8mb4 -h $($cfg.Server) -u $($cfg.User) $($cfg.DataBase) < `"$tmp`""
            if ($LASTEXITCODE -ne 0) { Fail "phones wipe failed (code $LASTEXITCODE), transaction rolled back. Backup: $bk" }
        }
    } finally { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
}

# ---- 3. sync code
Head 'Sync dotnet\resources'
Robo (Join-Path $Dev 'dotnet\resources') (Join-Path $Server 'dotnet\resources') @('/E', '/XD', 'bin', 'obj', '.vs', '/XF', '._*')

Head 'Sync client_packages'
$devCp = Join-Path $Dev 'client_packages'
$srvCp = Join-Path $Server 'client_packages'
Copy-Item (Join-Path $devCp 'main.js') (Join-Path $srvCp 'main.js') -Force
Robo (Join-Path $devCp 'interface\build') (Join-Path $srvCp 'interface\build') @('/E')
Copy-Item (Join-Path $devCp 'interface\index.html') (Join-Path $srvCp 'interface\index.html') -Force
Copy-Item (Join-Path $devCp 'interface\local.html') (Join-Path $srvCp 'interface\local.html') -Force
# images/fonts emitted by webpack (file-loader) next to the build; add/overwrite only, no purge
Robo (Join-Path $devCp 'interface\src') (Join-Path $srvCp 'interface\src') @('/E', '/XF', '._*')

# ---- 4. build + start
Head 'Build (server copy)'
Push-Location (Join-Path $Server 'dotnet\resources')
& 'C:\Program Files\dotnet\dotnet.exe' build NeptuneEvo.sln -c Debug -nologo -v q '-clp:ErrorsOnly;Summary' 2>&1 | Select-String -NotMatch 'NU1903' | Select-Object -Last 8 | Out-Host
$rc = $LASTEXITCODE
Pop-Location
if ($rc -ne 0) { Fail "build failed (code $rc). Server is stopped." }

Head 'Start'
& powershell -NoProfile -ExecutionPolicy Bypass -File 'D:\redage\start-redage.ps1'
