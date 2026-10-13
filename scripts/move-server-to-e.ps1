<#
.SYNOPSIS
  Moves the live server D:\redage\server (HDD) to E:\redage\server (SSD Lexar). Windows PowerShell 5.1, ASCII-only.

.DESCRIPTION
  1. Graceful stop (stop.flag); aborts if the server does not stop in 150 s.
  2. robocopy D:\redage\server -> E:\redage\server, then compares file count and total size.
  3. Renames the old folder to D:\redage\server.old-<ts> (kept as a backup, delete it by hand later).
  4. Rewrites D:\redage\start-redage.ps1 and D:\redage\deploy-redage.ps1 to E:\redage\server
     (originals saved as *.bak-<ts>).
  5. Starts the server from E: via start-redage.ps1.
  The clothing icon server (D:\redage\cdn, port 22012) stays where it is.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\dev\scripts\move-server-to-e.ps1
#>
param(
    [string]$From = 'D:\redage\server',
    [string]$To = 'E:\redage\server'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$Ts = Get-Date -Format 'yyyyMMdd-HHmmss'
function Head([string]$s) { Write-Host ''; Write-Host ('==== ' + $s) -ForegroundColor Cyan }
function Fail([string]$s) { Write-Host ('STOP: ' + $s) -ForegroundColor Red; exit 1 }

if (-not (Test-Path (Join-Path $From 'ragemp-server.exe'))) { Fail "no server in $From" }
if (Test-Path (Join-Path $To 'ragemp-server.exe')) { Fail "$To already has a server - nothing done" }

# ---- 1. stop
Head 'Stop server'
$p = Get-CimInstance Win32_Process -Filter "Name='ragemp-server.exe'"
if ($p) {
    New-Item -ItemType File -Force (Join-Path $From 'stop.flag') | Out-Null
    $deadline = (Get-Date).AddSeconds(150)
    while ((Get-Date) -lt $deadline -and (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue)) { Start-Sleep 3 }
    Remove-Item (Join-Path $From 'stop.flag') -Force -ErrorAction SilentlyContinue
    if (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue) { Fail 'server did not stop in 150 s - nothing changed' }
    'stopped gracefully'
} else { 'server is not running' }
Start-Sleep 2

# ---- 2. copy + verify
Head "Copy $From -> $To"
New-Item -ItemType Directory -Force $To | Out-Null
& robocopy $From $To /E /COPY:DAT /DCOPY:T /MT:16 /R:1 /W:1 /NFL /NDL /NP | Out-Host
if ($LASTEXITCODE -ge 8) { Fail "robocopy failed (code $LASTEXITCODE). Old server untouched in $From" }
$a = Get-ChildItem $From -Recurse -File -Force | Measure-Object Length -Sum
$b = Get-ChildItem $To -Recurse -File -Force | Measure-Object Length -Sum
"source: $($a.Count) files, $($a.Sum) bytes"
"target: $($b.Count) files, $($b.Sum) bytes"
if ($a.Count -ne $b.Count -or $a.Sum -ne $b.Sum) { Fail "copy mismatch. Old server untouched in $From, check $To" }

# ---- 3. keep the old folder as a backup
Head 'Rename old folder'
$old = "$From.old-$Ts"
Rename-Item $From $old
"old server kept in $old"

# ---- 4. scripts
Head 'Update scripts'
$fromRe = [regex]::Escape($From)
foreach ($s in 'D:\redage\start-redage.ps1', 'D:\redage\deploy-redage.ps1') {
    if (-not (Test-Path $s)) { continue }
    $bytes = [IO.File]::ReadAllBytes($s)
    $bom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    Copy-Item $s "$s.bak-$Ts"
    $t = [IO.File]::ReadAllText($s)
    $n = [regex]::Replace($t, $fromRe, $To.Replace('$', '$$'), 'IgnoreCase')
    $n = $n.Replace('-like "D:\redage\*"', '-like "?:\redage\*"').Replace("-like 'D:\redage\*'", "-like '?:\redage\*'")
    [IO.File]::WriteAllText($s, $n, (New-Object Text.UTF8Encoding($bom)))
    "$s -> $To (backup $s.bak-$Ts)"
}

# ---- 5. start
Head 'Start from E:'
& powershell -NoProfile -ExecutionPolicy Bypass -File 'D:\redage\start-redage.ps1'
