<#
.SYNOPSIS
  One-time live migration: RB -> UZC (part "Uzc", plan step A5) and Uzbek plates (part "Plates", step B6).

.DESCRIPTION
  Windows PowerShell 5.1. Run on the server PC from a folder that also holds 2026-10-uzc.sql and
  donatePrices.json (see docs/MIGRATION-RUNBOOK.md). Default mode is -DryRun: read-only (SELECT only,
  nothing written except a preview CSV in %TEMP%). -Apply requires the game server to be stopped.

  Uzc:    backup settings\*.json + mysqldump -> D:\redage\backups\uzc-<ts>\ ; run 2026-10-uzc.sql (one
          transaction, marker row 'uzc-2026-10' in uzc_migration); convert settings JSON (BOM preserved, other
          keys untouched); create settings\donatePrices.json from the repo copy if missing;
          marker D:\redage\backups\uzc-done.marker.
  Plates: every vehicles.number -> new private plate RRLDDDLL (random region), vehicleticket.vehNumber by
          vehAutoId, items_data ItemId 272 (plate items) regenerated; one transaction, marker row
          'plates-2026-10'; full old->new map in the backup folder; marker plates-done.marker.

  Never prints passwords: the DB password is passed to mysql via $env:MYSQL_PWD and removed at the end.
  This file is ASCII-only on purpose (PowerShell 5.1 reads BOM-less files as ANSI).

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\uzc-migration\migrate-uzc.ps1
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\uzc-migration\migrate-uzc.ps1 -Apply
  powershell -NoProfile -ExecutionPolicy Bypass -File D:\redage\uzc-migration\migrate-uzc.ps1 -Apply -Part Plates
#>
[CmdletBinding()]
param(
    [switch]$DryRun,
    [switch]$Apply,
    [ValidateSet('All', 'Uzc', 'Plates')][string]$Part = 'All',
    [string]$ServerDir = 'D:\redage\server',
    [string]$BackupRoot = 'D:\redage\backups',
    [string]$SqlFile = '',
    [string]$DonatePricesSource = '',
    [string[]]$Regions = @('01', '10', '20', '25', '30', '40', '50', '60', '70', '75', '80', '85', '90', '95'),
    [string]$PlateLetters = 'ABCDEFGHJKLMNPRSTUVWXYZ'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$Inv = [Globalization.CultureInfo]::InvariantCulture
if ($Apply -and $DryRun) { throw 'Use either -DryRun or -Apply, not both.' }
$IsApply = [bool]$Apply
if (-not $SqlFile) { $SqlFile = Join-Path $PSScriptRoot '2026-10-uzc.sql' }
if (-not $DonatePricesSource) { $DonatePricesSource = Join-Path $PSScriptRoot 'donatePrices.json' }
$DoUzc = ($Part -eq 'All' -or $Part -eq 'Uzc')
$DoPlates = ($Part -eq 'All' -or $Part -eq 'Plates')
$UzcStep = 'uzc-2026-10'
$PlatesStep = 'plates-2026-10'
$UzcMarker = Join-Path $BackupRoot 'uzc-done.marker'
$PlatesMarker = Join-Path $BackupRoot 'plates-done.marker'
$SettingsDir = Join-Path $ServerDir 'settings'
$Ts = Get-Date -Format 'yyyyMMdd-HHmmss'

function Say([string]$s) { Write-Host $s }
function Head([string]$s) { Write-Host ''; Write-Host ('==== ' + $s) -ForegroundColor Cyan }
function Fmt($n) { if ($null -eq $n) { return '-' }; return ([decimal]$n).ToString('#,0', $Inv).Replace(',', ' ') }

# ------------------------------------------------------------------------------------------------
# Conversion rules (must match database/migrations/2026-10-uzc.sql and docs/UZC-CONVERSION.md)
# ------------------------------------------------------------------------------------------------
$F = [decimal]::Parse('0.14018', $Inv)

function Get-UzcAmount([long]$x) {
    if ($x -le 0) { return $x }
    $v = [decimal]$x * $F
    return [long][Math]::Max([decimal]1, [Math]::Round($v, 0, [MidpointRounding]::AwayFromZero))
}

function Get-UzcPrice([long]$x) {
    if ($x -le 0) { return $x }
    $v = [decimal]$x * $F
    if ($v -lt 10) { return [long][Math]::Max([decimal]1, [Math]::Round($v, 0, [MidpointRounding]::AwayFromZero)) }
    if ($v -lt 100) {
        $t = [Math]::Floor($v / 10) * 10
        $r = $v - $t
        if ($r -le 2) { return [long]($t - 1) }
        if ($r -le 7) { return [long]($t + 5) }
        return [long]($t + 9)
    }
    if ($v -lt 1000) { return [long]([Math]::Ceiling(($v + 1) / 10 - [decimal]0.5) * 10 - 1) }
    return [long]([Math]::Ceiling(($v + 1) / 100 - [decimal]0.5) * 100 - 1)
}

# @(input, expected) pairs; same examples as in 2026-10-uzc.sql
$PriceTests = @(@(1, 1), @(50, 7), @(71, 10), @(99, 15), @(250, 35), @(499, 69), @(999, 139), @(2499, 349), @(5000, 699), @(7777, 1099), @(12500, 1799), @(19999, 2799), @(160000, 22399))
$AmountTests = @(@(1, 1), @(30, 4), @(35, 5), @(50, 7), @(99, 14), @(250, 35), @(1000, 140), @(4497240, 630423))
foreach ($t in $PriceTests) { if ((Get-UzcPrice $t[0]) -ne $t[1]) { throw "self-test: price($($t[0])) = $(Get-UzcPrice $t[0]), expected $($t[1])" } }
foreach ($t in $AmountTests) { if ((Get-UzcAmount $t[0]) -ne $t[1]) { throw "self-test: amount($($t[0])) = $(Get-UzcAmount $t[0]), expected $($t[1])" } }

# ------------------------------------------------------------------------------------------------
# MariaDB access (password only through $env:MYSQL_PWD)
# ------------------------------------------------------------------------------------------------
$cfg = Get-Content (Join-Path $SettingsDir 'mainDB.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$DbHost = $cfg.Server; $DbUser = $cfg.User; $MainDb = $cfg.DataBase; $ConfDb = "$($cfg.DataBase)config"
if (-not $MainDb -or $MainDb -notmatch '^[A-Za-z0-9_]+$') { throw 'mainDB.json: unexpected DataBase name' }
$bin = Get-ChildItem 'C:\Program Files\MariaDB*\bin' -Directory -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $bin) { throw 'MariaDB bin folder not found under C:\Program Files\MariaDB*' }
$MySql = Join-Path $bin.FullName 'mysql.exe'
$MyDump = Join-Path $bin.FullName 'mysqldump.exe'
if (-not (Test-Path $MyDump)) { $MyDump = Join-Path $bin.FullName 'mariadb-dump.exe' }
$env:MYSQL_PWD = $cfg.Password
$cfg = $null

function Invoke-Sql([string]$Query, [string]$Db = $MainDb) {
    $out = & $MySql --default-character-set=utf8mb4 -h $DbHost -u $DbUser -N -B -e $Query $Db
    if ($LASTEXITCODE -ne 0) { throw "mysql query failed (exit $LASTEXITCODE)" }
    return , @($out | Where-Object { $_ -ne $null -and $_ -ne '' })
}
function Invoke-Scalar([string]$Query, [string]$Db = $MainDb) {
    $r = Invoke-Sql $Query $Db
    if ($r.Count -eq 0 -or $r[0] -eq 'NULL') { return 0 }
    return [decimal]::Parse(($r[0] -split "`t")[0], $Inv)
}
function Invoke-SqlFile([string]$Path, [string]$LogBase) {
    $argLine = "--default-character-set=utf8mb4 --batch -h $DbHost -u $DbUser $MainDb"
    $p = Start-Process -FilePath $MySql -ArgumentList $argLine -RedirectStandardInput $Path `
        -RedirectStandardOutput "$LogBase.out.txt" -RedirectStandardError "$LogBase.err.txt" -NoNewWindow -PassThru
    $null = $p.Handle
    $p.WaitForExit()
    $err = Get-Content "$LogBase.err.txt" -Raw -ErrorAction SilentlyContinue
    if ($err) { Write-Host $err.Trim() -ForegroundColor Yellow }
    return $p.ExitCode
}
function Test-TableExists([string]$Db, [string]$Table) {
    return (Invoke-Scalar "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$Db' AND table_name='$Table'") -gt 0
}
function Test-StepDone([string]$Step) {
    if (-not (Test-TableExists $MainDb 'uzc_migration')) { return $false }
    return (Invoke-Scalar "SELECT COUNT(*) FROM ``$MainDb``.uzc_migration WHERE step='$Step'") -gt 0
}
function Get-Dist([string]$Query) {
    # rows "value<TAB>count" -> list of @(value, count)
    $res = @()
    foreach ($line in (Invoke-Sql $Query)) {
        $c = $line -split "`t"
        $res += , @([long]$c[0], [long]$c[1])
    }
    return , $res
}
function Sum-Dist($dist, [scriptblock]$fn) {
    $s = [decimal]0
    foreach ($d in $dist) { if ($fn) { $s += [decimal](& $fn $d[0]) * $d[1] } else { $s += [decimal]$d[0] * $d[1] } }
    return $s
}

try {
    Head ("migrate-uzc.ps1  mode=" + $(if ($IsApply) { 'APPLY' } else { 'DRY-RUN (read-only)' }) + "  part=$Part")
    Say "main DB: $MainDb   config DB: $ConfDb   mysql: $MySql"

    # --------------------------------------------------------------------------------------------
    # Preconditions
    # --------------------------------------------------------------------------------------------
    $running = @(Get-CimInstance Win32_Process -Filter "Name='ragemp-server.exe'" | Where-Object { $_.ExecutablePath -like 'D:\redage\*' })
    if ($running.Count -gt 0) {
        if ($IsApply) { throw "ragemp-server.exe is running (pid $($running[0].ProcessId)). Stop the server first (see docs/MIGRATION-RUNBOOK.md)." }
        Write-Host "WARNING: server is running (pid $($running[0].ProcessId)); dry-run numbers may change before -Apply." -ForegroundColor Yellow
    }
    if ($DoUzc) {
        if (Test-Path $UzcMarker) { throw "Uzc part already applied: $UzcMarker exists. Refusing." }
        if (Test-StepDone $UzcStep) { throw "Uzc part already applied: row '$UzcStep' in $MainDb.uzc_migration. Refusing." }
        if (-not (Test-Path $SqlFile)) { throw "SQL file not found: $SqlFile" }
    }
    if ($DoPlates) {
        if (Test-Path $PlatesMarker) { throw "Plates part already applied: $PlatesMarker exists. Refusing." }
        if (Test-StepDone $PlatesStep) { throw "Plates part already applied: row '$PlatesStep' in $MainDb.uzc_migration. Refusing." }
    }
    Say 'preconditions OK (markers absent)'

    # --------------------------------------------------------------------------------------------
    # Uzc: SQL file, formula cross-check, predictions
    # --------------------------------------------------------------------------------------------
    $metrics = @()
    $jsonResults = @()
    if ($DoUzc) {
        $sqlText = [IO.File]::ReadAllText($SqlFile, [Text.Encoding]::UTF8)
        if ($MainDb -ne 'ra3_main') {
            $sqlText = $sqlText.Replace('ra3_mainconfig.', "$ConfDb.")
            $sqlText = [regex]::Replace($sqlText, '\bra3_main\.', "$MainDb.")
        }

        # clothes tables with a donate column must all be covered by the SQL file
        $clothes = Invoke-Sql "SELECT table_name FROM information_schema.columns WHERE table_schema='$ConfDb' AND table_name LIKE 'clothes%' AND column_name='donate' ORDER BY 1"
        $missing = @($clothes | Where-Object { $sqlText -notmatch ('UPDATE\s+' + [regex]::Escape("$ConfDb.$_") + '\s') })
        if ($missing.Count -gt 0) { throw ("SQL file does not convert these tables: " + ($missing -join ', ')) }
        Say "clothes tables with donate column: $($clothes.Count) (all covered by the SQL file)"

        $clothesUnion = ($clothes | ForEach-Object { "SELECT donate v FROM ``$ConfDb``.``$_`` WHERE donate > 0" }) -join ' UNION ALL '
        $C = "``$ConfDb``"; $M = "``$MainDb``"
        $defs = @(
            @{ N = 'accounts.redbucks (sum)'; Q = "SELECT redbucks, COUNT(*) FROM $M.accounts WHERE redbucks > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'accounts.ReceivedAwardDonate (sum)'; Q = "SELECT ReceivedAwardDonate, COUNT(*) FROM $M.accounts WHERE ReceivedAwardDonate > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'compensation.Donate (sum)'; Q = "SELECT Donate, COUNT(*) FROM $M.compensation WHERE Donate > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'case_wins.price (sum)'; Q = "SELECT price, COUNT(*) FROM $M.case_wins WHERE price > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'case_wins.amount RB/UZC prizes (sum)'; Q = "SELECT amount, COUNT(*) FROM $M.case_wins WHERE amount > 0 AND name IN ('RedBucks','UzCoin') GROUP BY 1"; R = 'a' },
            @{ N = 'roulette.returnRB (sum)'; Q = "SELECT returnRB, COUNT(*) FROM $C.roulette WHERE returnRB > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'roulette RB prize valueMin (sum)'; Q = "SELECT valueMin, COUNT(*) FROM $C.roulette WHERE name = 'RedBucks' AND valueMin > 0 GROUP BY 1"; A = "SELECT valueMin, COUNT(*) FROM $C.roulette WHERE name = 'UzCoin' AND valueMin > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'roulette RB prize valueMax (sum)'; Q = "SELECT valueMax, COUNT(*) FROM $C.roulette WHERE name = 'RedBucks' AND valueMax > 0 GROUP BY 1"; A = "SELECT valueMax, COUNT(*) FROM $C.roulette WHERE name = 'UzCoin' AND valueMax > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'roulette RB prize rows (count)'; Q = "SELECT 1, COUNT(*) FROM $C.roulette WHERE name = 'RedBucks'"; A = "SELECT 1, COUNT(*) FROM $C.roulette WHERE name = 'UzCoin'"; R = 'n' },
            @{ N = 'clothes_*.donate (sum)'; Q = "SELECT v, COUNT(*) FROM ($clothesUnion) z GROUP BY v"; R = 'p' },
            @{ N = 'clothes_*.donate > 0 (rows)'; Q = "SELECT 1, COUNT(*) FROM ($clothesUnion) z"; R = 'n' },
            @{ N = 'bus_products type -2 otherPrice (sum)'; Q = "SELECT otherPrice, COUNT(*) FROM $C.bus_products WHERE type = -2 AND otherPrice > 0 GROUP BY 1"; R = 'p' },
            @{ N = 'bpawards type 3 count (sum)'; Q = "SELECT count, COUNT(*) FROM $C.bpawards WHERE type = 3 AND count > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'bpawardspremium type 3 count (sum)'; Q = "SELECT count, COUNT(*) FROM $C.bpawardspremium WHERE type = 3 AND count > 0 GROUP BY 1"; R = 'a' },
            @{ N = 'everydayaward type 3 count (sum)'; Q = "SELECT count, COUNT(*) FROM $C.everydayaward WHERE type = 3 AND count > 0 GROUP BY 1"; R = 'a' }
        )
        $allPriceVals = New-Object 'System.Collections.Generic.HashSet[long]'
        $allAmountVals = New-Object 'System.Collections.Generic.HashSet[long]'
        foreach ($t in $PriceTests) { [void]$allPriceVals.Add([long]$t[0]) }
        foreach ($t in $AmountTests) { [void]$allAmountVals.Add([long]$t[0]) }
        foreach ($d in $defs) {
            $dist = Get-Dist $d.Q
            switch ($d.R) {
                'a' { $before = Sum-Dist $dist $null; $exp = Sum-Dist $dist { param($x) Get-UzcAmount $x }; foreach ($r in $dist) { [void]$allAmountVals.Add($r[0]) } }
                'p' { $before = Sum-Dist $dist $null; $exp = Sum-Dist $dist { param($x) Get-UzcPrice $x }; foreach ($r in $dist) { [void]$allPriceVals.Add($r[0]) } }
                'n' { $before = Sum-Dist $dist { param($x) 1 }; $exp = $before }
            }
            $metrics += [pscustomobject]@{ Metric = $d.N; Before = $before; Expected = $exp; After = $null; AfterQ = $(if ($d.A) { $d.A } else { $d.Q }); R = $d.R }
        }

        # Cross-check: the SQL file's formulas == PowerShell formulas on every value that will be converted
        $pm = [regex]::Match($sqlText, '(?s)-- @price-formula-begin\s*(.*?)\s*-- @price-formula-end')
        $am = [regex]::Match($sqlText, '(?s)-- @amount-formula-begin\s*--\s*(.*?)\s*-- @amount-formula-end')
        if (-not $pm.Success -or -not $am.Success) { throw 'formula markers not found in the SQL file' }
        $pf = ($pm.Groups[1].Value -replace '\s+', ' '); $af = ($am.Groups[1].Value -replace '\s+', ' ')
        $bad = 0
        foreach ($pair in @(@{ Set = $allPriceVals; F = $pf; Fn = 'Get-UzcPrice' }, @{ Set = $allAmountVals; F = $af; Fn = 'Get-UzcAmount' })) {
            $vals = @($pair.Set)
            for ($i = 0; $i -lt $vals.Count; $i += 200) {
                $chunk = $vals[$i..([Math]::Min($i + 199, $vals.Count - 1))]
                $union = ($chunk | ForEach-Object { "SELECT $_ AS x" }) -join ' UNION ALL '
                foreach ($line in (Invoke-Sql "SELECT x, $($pair.F) FROM ($union) t")) {
                    $c = $line -split "`t"
                    $ps = & $pair.Fn ([long]$c[0])
                    if ([long][decimal]::Parse($c[1], $Inv) -ne $ps) { $bad++; Write-Host "MISMATCH $($pair.Fn) x=$($c[0]) sql=$($c[1]) ps=$ps" -ForegroundColor Red }
                }
            }
        }
        if ($bad -gt 0) { throw "SQL and PowerShell rounding differ on $bad values" }
        Say "rounding cross-check SQL == PowerShell: OK ($($allPriceVals.Count) price values, $($allAmountVals.Count) amount values)"

        # ----------------------------------------------------------------------------------------
        # Settings JSON: compute new text in memory (written only with -Apply, after SQL commit)
        # ----------------------------------------------------------------------------------------
        function Read-Settings([string]$name) {
            $path = Join-Path $SettingsDir "$name.json"
            if (-not (Test-Path $path)) { throw "settings file not found: $path" }
            $bytes = [IO.File]::ReadAllBytes($path)
            $bom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
            $text = (New-Object Text.UTF8Encoding($false)).GetString($bytes)
            if ($bom) { $text = $text.Substring(1) }
            return @{ Name = $name; Path = $path; Bom = $bom; Text = $text; Changes = @() }
        }
        # Replace the number in group "num" of each match of $Pattern (scalar keys)
        function Set-Numbers($doc, [string]$Pattern, [scriptblock]$Calc, [string]$Label, [int]$ExpectCount = -1) {
            $ms = [regex]::Matches($doc.Text, $Pattern)
            if ($ExpectCount -ge 0 -and $ms.Count -ne $ExpectCount) { throw "$($doc.Name): '$Label' matched $($ms.Count) times, expected $ExpectCount" }
            $t = $doc.Text
            for ($i = $ms.Count - 1; $i -ge 0; $i--) {
                $g = $ms[$i].Groups['num']
                $old = [long]$g.Value; $new = [long](& $Calc $old)
                $t = $t.Substring(0, $g.Index) + $new.ToString($Inv) + $t.Substring($g.Index + $g.Length)
                $doc.Changes = @([pscustomobject]@{ File = $doc.Name; Field = "$Label[$i]"; Before = $old; After = $new }) + $doc.Changes
            }
            $doc.Text = $t
        }
        # Replace numbers inside the JSON array "Key": [ ... ] (optionally only some indexes)
        function Set-ArrayNumbers($doc, [string]$Key, [scriptblock]$Calc, [int[]]$Indexes = $null, [int]$ExpectLen = -1) {
            $m = [regex]::Match($doc.Text, '"' + [regex]::Escape($Key) + '"\s*:\s*\[(?<body>[^\[\]]*)\]')
            if (-not $m.Success) { throw "$($doc.Name): array $Key not found" }
            $body = $m.Groups['body']
            $nums = [regex]::Matches($body.Value, '-?\d+')
            if ($ExpectLen -ge 0 -and $nums.Count -ne $ExpectLen) { throw "$($doc.Name): $Key has $($nums.Count) items, expected $ExpectLen" }
            $b = $body.Value
            for ($i = $nums.Count - 1; $i -ge 0; $i--) {
                if ($Indexes -and ($Indexes -notcontains $i)) { continue }
                $old = [long]$nums[$i].Value; $new = [long](& $Calc $old)
                $b = $b.Substring(0, $nums[$i].Index) + $new.ToString($Inv) + $b.Substring($nums[$i].Index + $nums[$i].Length)
                $doc.Changes = @([pscustomobject]@{ File = $doc.Name; Field = "$Key[$i]"; Before = $old; After = $new }) + $doc.Changes
            }
            $doc.Text = $doc.Text.Substring(0, $body.Index) + $b + $doc.Text.Substring($body.Index + $body.Length)
        }
        $P = { param($x) Get-UzcPrice $x }
        $A = { param($x) Get-UzcAmount $x }
        $docs = @()

        # donationsSettings: only Convert and HappyHoursRB; also the "already converted?" guard
        $d = Read-Settings 'donationsSettings'
        $ds = $d.Text | ConvertFrom-Json
        if ([int]$ds.Convert -eq 35) { throw 'donationsSettings.Convert is already 35 - settings look converted. Refusing.' }
        if ([int]$ds.Convert -ne 5) { Write-Host "WARNING: donationsSettings.Convert = $($ds.Convert) (expected 5); it will be set to 35" -ForegroundColor Yellow }
        $ds = $null
        Set-Numbers $d '"Convert"\s*:\s*(?<num>-?\d+)' { param($x) 35 } 'Convert' 1
        Set-Numbers $d '"HappyHoursRB"\s*:\s*(?<num>-?\d+)' $A 'HappyHoursRB' 1
        $docs += $d

        $d = Read-Settings 'donatesPremiumData'
        $arr = $d.Text | ConvertFrom-Json   # PS 5.1: assignment keeps the array (piping would not enumerate it)
        $n = $arr.Count
        if ($arr[1].Price -lt 100) { throw 'donatesPremiumData VIP price < 100 - settings look converted. Refusing.' }
        Set-Numbers $d '"Price"\s*:\s*(?<num>-?\d+)' $P 'Price' $n
        Set-Numbers $d '"GiveRb"\s*:\s*(?<num>-?\d+)' $A 'GiveRb' $n
        $docs += $d

        $d = Read-Settings 'donatePack'
        Set-ArrayNumbers $d 'PriceRB' $P
        $docs += $d

        $d = Read-Settings 'rouletteCasesData'
        $arr = $d.Text | ConvertFrom-Json
        $n = $arr.Count
        Set-Numbers $d '"Price"\s*:\s*(?<num>-?\d+)' $P 'Price' $n
        $docs += $d

        $d = Read-Settings 'casesConfig'
        Set-Numbers $d '"FreeCaseExpensiveRB"\s*:\s*(?<num>-?\d+)' { param($x) 35 } 'FreeCaseExpensiveRB' 1
        $docs += $d

        $d = Read-Settings 'pricesSettings'
        Set-Numbers $d '"SecondOrgPrice"\s*:\s*(?<num>-?\d+)' $P 'SecondOrgPrice' 1
        Set-Numbers $d '"UpdateTypeOrganization"\s*:\s*(?<num>-?\d+)' $P 'UpdateTypeOrganization' 1
        Set-Numbers $d '"UpdateOrganizationLeader"\s*:\s*(?<num>-?\d+)' $P 'UpdateOrganizationLeader' 1
        Set-ArrayNumbers $d 'GaragesPrice' $P @(6, 7, 8) 9
        $docs += $d

        $d = Read-Settings 'petsShop'
        $pets = $d.Text | ConvertFrom-Json
        $n = @($pets.PSObject.Properties | Where-Object { $_.Value.isDonate -eq $true }).Count
        Set-Numbers $d '"Price"\s*:\s*(?<num>-?\d+)(?=\s*,\s*"isDonate"\s*:\s*true)' $P 'Price(isDonate)' $n
        $docs += $d

        foreach ($doc in $docs) {
            try { $null = $doc.Text | ConvertFrom-Json } catch { throw "$($doc.Name): converted text is not valid JSON" }
            $jsonResults += $doc.Changes
        }

        $dpTarget = Join-Path $SettingsDir 'donatePrices.json'
        $dpCopy = -not (Test-Path $dpTarget)
        if ($dpCopy) {
            if (-not (Test-Path $DonatePricesSource)) { throw "donatePrices.json missing on server and repo copy not found: $DonatePricesSource" }
            $dpj = [IO.File]::ReadAllText($DonatePricesSource, [Text.Encoding]::UTF8) | ConvertFrom-Json
            if ($dpj.Currency -ne 'UZC') { throw "$DonatePricesSource does not look like the UZC donatePrices.json" }
        }

        Head 'Settings JSON: before -> after'
        $jsonResults | Format-Table File, Field, @{ n = 'Before'; e = { Fmt $_.Before } }, @{ n = 'After'; e = { Fmt $_.After } } -AutoSize | Out-String -Width 200 | Write-Host
        Say ('donatePrices.json: ' + $(if ($dpCopy) { "missing on server -> will be copied from $DonatePricesSource" } else { 'already present on server -> left as is' }))
    }

    # --------------------------------------------------------------------------------------------
    # Plates: export and generate (in memory)
    # --------------------------------------------------------------------------------------------
    $plateMap = @()
    if ($DoPlates) {
        $vehRows = Invoke-Sql "SELECT auto_id, IFNULL(number,'') FROM ``$MainDb``.vehicles ORDER BY auto_id"
        $itemRows = Invoke-Sql "SELECT auto_id, IFNULL(item_data,'') FROM ``$MainDb``.items_data WHERE item_id = 272 ORDER BY auto_id"
        $ticketCount = Invoke-Scalar "SELECT COUNT(*) FROM ``$MainDb``.vehicleticket t JOIN ``$MainDb``.vehicles v ON v.auto_id = t.vehAutoId"
        $ticketOrphans = Invoke-Scalar "SELECT COUNT(*) FROM ``$MainDb``.vehicleticket t LEFT JOIN ``$MainDb``.vehicles v ON v.auto_id = t.vehAutoId WHERE v.auto_id IS NULL"
        $used = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        $reserved = 0
        foreach ($t in @('orgvehicles', 'fractionvehicles', 'fractionvehiclesbackup', 'othervehicles')) {
            if (Test-TableExists $MainDb $t) {
                foreach ($nmb in (Invoke-Sql "SELECT DISTINCT UPPER(REPLACE(number,' ','')) FROM ``$MainDb``.``$t`` WHERE number IS NOT NULL")) { if ($used.Add($nmb)) { $reserved++ } }
            }
        }
        foreach ($r in $vehRows + $itemRows) { $c = $r -split "`t", 2; if ($c.Count -gt 1 -and $c[1]) { [void]$used.Add(($c[1] -replace ' ', '')) } }

        $rng = New-Object System.Random
        $digits = '0123456789'
        function New-PrivatePlate {
            for ($try = 0; $try -lt 100000; $try++) {
                $s = $Regions[$rng.Next($Regions.Count)] + $PlateLetters[$rng.Next($PlateLetters.Length)] +
                $digits[$rng.Next(10)] + $digits[$rng.Next(10)] + $digits[$rng.Next(10)] +
                $PlateLetters[$rng.Next($PlateLetters.Length)] + $PlateLetters[$rng.Next($PlateLetters.Length)]
                if ($used.Add($s)) { return $s }
            }
            throw 'could not generate a unique plate'
        }
        foreach ($r in $vehRows) { $c = $r -split "`t", 2; $plateMap += [pscustomobject]@{ Kind = 'vehicle'; AutoId = [long]$c[0]; Old = $(if ($c.Count -gt 1) { $c[1] } else { '' }); New = (New-PrivatePlate) } }
        foreach ($r in $itemRows) { $c = $r -split "`t", 2; $plateMap += [pscustomobject]@{ Kind = 'item272'; AutoId = [long]$c[0]; Old = $(if ($c.Count -gt 1) { $c[1] } else { '' }); New = (New-PrivatePlate) } }
        foreach ($pm2 in $plateMap) { if ($pm2.New -notmatch '^\d{2}[A-Z]\d{3}[A-Z]{2}$') { throw "generated plate has a wrong format: $($pm2.New)" } }

        Head 'Plates (B6)'
        Say "vehicles to renumber:            $(@($plateMap | Where-Object Kind -eq 'vehicle').Count)"
        Say "plate items (ItemId 272):        $(@($plateMap | Where-Object Kind -eq 'item272').Count)"
        Say "tickets to update (by vehAutoId): $ticketCount   (tickets without a vehicle, left as is: $ticketOrphans)"
        Say "reserved org/fraction/other plates checked for collisions: $reserved"
        Say 'examples (old -> new):'
        $plateMap | Select-Object -First 3 | ForEach-Object { Say ("  {0} #{1}: {2} -> {3}" -f $_.Kind, $_.AutoId, $_.Old, $_.New) }
        if (-not $IsApply) {
            $tmp = Join-Path $env:TEMP "uzc-dryrun-$Ts"
            New-Item -ItemType Directory -Force $tmp | Out-Null
            $plateMap | Export-Csv (Join-Path $tmp 'plates-map-preview.csv') -NoTypeInformation -Encoding UTF8
            Say "preview map (random, NOT the one -Apply will use): $tmp\plates-map-preview.csv"
        }
    }

    if (-not $IsApply) {
        if ($DoUzc) {
            Head 'DB: before -> expected after'
            $metrics | Format-Table Metric, @{ n = 'Before'; e = { Fmt $_.Before } }, @{ n = 'Expected'; e = { Fmt $_.Expected } } -AutoSize | Out-String -Width 200 | Write-Host
            $s = Invoke-Sql "SELECT name, otherPrice FROM ``$ConfDb``.bus_products WHERE type = -2 AND otherPrice > 0 ORDER BY otherPrice DESC LIMIT 3"
            Say 'sample donate cars (otherPrice -> expected):'
            foreach ($l in $s) { $c = $l -split "`t"; Say ("  {0}: {1} -> {2}" -f $c[0], (Fmt $c[1]), (Fmt (Get-UzcPrice ([long]$c[1])))) }
            $s = Invoke-Sql "SELECT caseId, id, valueMin, valueMax FROM ``$ConfDb``.roulette WHERE name = 'RedBucks' ORDER BY caseId, id LIMIT 3"
            Say 'sample RB prizes (valueMin..valueMax -> expected):'
            foreach ($l in $s) { $c = $l -split "`t"; Say ("  case {0} item {1}: {2}..{3} -> {4}..{5} UZC" -f $c[0], $c[1], $c[2], $c[3], (Get-UzcAmount ([long]$c[2])), (Get-UzcAmount ([long]$c[3]))) }
        }
        Head 'DRY-RUN finished: nothing was changed. Re-run with -Apply (server stopped) to migrate.'
        return
    }

    # ============================================================================================
    # APPLY
    # ============================================================================================
    $bk = Join-Path $BackupRoot "uzc-$Ts"
    New-Item -ItemType Directory -Force (Join-Path $bk 'settings') | Out-Null
    New-Item -ItemType Directory -Force (Join-Path $bk 'db') | Out-Null
    Head "Backup -> $bk"
    Copy-Item (Join-Path $SettingsDir '*.json') (Join-Path $bk 'settings') -Force
    Say "settings: $(@(Get-ChildItem (Join-Path $bk 'settings') -Filter *.json).Count) json files copied"

    $mainTables = @('accounts', 'compensation', 'case_wins', 'vehicles', 'vehicleticket', 'items_data') | Where-Object { Test-TableExists $MainDb $_ }
    $confTables = @(Invoke-Sql "SELECT table_name FROM information_schema.tables WHERE table_schema='$ConfDb' AND (table_name IN ('roulette','bus_products','everydayaward') OR table_name LIKE 'clothes%' OR table_name LIKE 'bpawards%') ORDER BY 1")
    foreach ($set in @(@{ Db = $MainDb; T = $mainTables }, @{ Db = $ConfDb; T = $confTables })) {
        $file = Join-Path $bk "db\$($set.Db).sql"
        $dumpArgs = @('--single-transaction', '--quick', '--no-tablespaces', '--default-character-set=utf8mb4', '-h', $DbHost, '-u', $DbUser, "--result-file=$file", $set.Db) + $set.T
        & $MyDump @dumpArgs
        if ($LASTEXITCODE -ne 0) { throw "mysqldump $($set.Db) failed (exit $LASTEXITCODE)" }
        $tail = Get-Content $file -Tail 3 -Encoding UTF8
        if (-not ($tail -match 'Dump completed')) { throw "dump $file looks incomplete" }
        Say ("dump {0}: {1} tables, {2:N1} MB" -f $set.Db, @($set.T).Count, ((Get-Item $file).Length / 1MB))
    }
    $manifest = @("migrate-uzc.ps1 apply $Ts part=$Part", "main=$MainDb config=$ConfDb", "settings\: copies of $SettingsDir\*.json", "db\: mysqldump of: $($mainTables -join ',') | $($confTables -join ',')")

    if ($DoUzc) {
        Head 'Uzc: SQL'
        $effSql = Join-Path $bk '2026-10-uzc.effective.sql'
        [IO.File]::WriteAllText($effSql, $sqlText, (New-Object Text.UTF8Encoding($false)))
        $rc = Invoke-SqlFile $effSql (Join-Path $bk 'uzc-sql')
        if ($rc -ne 0) { throw "2026-10-uzc.sql failed (exit $rc). Transaction rolled back; settings JSON NOT touched." }
        if (-not (Test-StepDone $UzcStep)) { throw 'SQL finished but marker row missing - check uzc-sql.out.txt' }
        Say 'SQL committed'

        Head 'Uzc: settings JSON'
        foreach ($doc in $docs) {
            $tmpFile = "$($doc.Path).uzc-tmp"
            [IO.File]::WriteAllText($tmpFile, $doc.Text, (New-Object Text.UTF8Encoding($doc.Bom)))
            Move-Item $tmpFile $doc.Path -Force
            Say "written $($doc.Name).json ($($doc.Changes.Count) values, BOM=$($doc.Bom))"
        }
        if ($dpCopy) { Copy-Item $DonatePricesSource $dpTarget; Say "created settings\donatePrices.json from $DonatePricesSource" }

        foreach ($m2 in $metrics) {
            $dist = Get-Dist $m2.AfterQ
            if ($m2.R -eq 'n') { $m2.After = Sum-Dist $dist { param($x) 1 } } else { $m2.After = Sum-Dist $dist $null }
        }
        Set-Content $UzcMarker -Value @("uzc-2026-10 applied $(Get-Date -Format s)", "backup: $bk") -Encoding ASCII
        $manifest += "uzc: applied, marker $UzcMarker"
    }

    if ($DoPlates) {
        Head 'Plates: SQL'
        $plateMap | Export-Csv (Join-Path $bk 'plates-map.csv') -NoTypeInformation -Encoding UTF8
        function Q([string]$s) { return "'" + $s.Replace('\', '\\').Replace("'", "''") + "'" }
        $sb = New-Object Text.StringBuilder
        [void]$sb.AppendLine("CREATE TABLE IF NOT EXISTS ``$MainDb``.uzc_migration (``step`` varchar(64) NOT NULL, ``applied_at`` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (``step``)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;")
        [void]$sb.AppendLine('SET autocommit = 0;')
        [void]$sb.AppendLine('START TRANSACTION;')
        [void]$sb.AppendLine("INSERT INTO ``$MainDb``.uzc_migration (``step``) VALUES ('$PlatesStep');")
        [void]$sb.AppendLine('CREATE TEMPORARY TABLE plate_map (kind VARCHAR(8) NOT NULL, auto_id INT NOT NULL, old_number VARCHAR(64) NOT NULL, new_number VARCHAR(8) NOT NULL, PRIMARY KEY (kind, auto_id), UNIQUE KEY (new_number)) ENGINE=MEMORY;')
        for ($i = 0; $i -lt $plateMap.Count; $i += 500) {
            $chunk = $plateMap[$i..([Math]::Min($i + 499, $plateMap.Count - 1))]
            $vals = ($chunk | ForEach-Object { "($(Q $(if ($_.Kind -eq 'vehicle') { 'veh' } else { 'item' })),$($_.AutoId),$(Q $_.Old),$(Q $_.New))" }) -join ','
            [void]$sb.AppendLine("INSERT INTO plate_map VALUES $vals;")
        }
        [void]$sb.AppendLine("UPDATE ``$MainDb``.vehicles v JOIN plate_map m ON m.kind = 'veh' AND m.auto_id = v.auto_id SET v.number = m.new_number;")
        [void]$sb.AppendLine("UPDATE ``$MainDb``.vehicleticket t JOIN plate_map m ON m.kind = 'veh' AND m.auto_id = t.vehAutoId SET t.vehNumber = m.new_number;")
        [void]$sb.AppendLine("UPDATE ``$MainDb``.items_data i JOIN plate_map m ON m.kind = 'item' AND m.auto_id = i.auto_id SET i.item_data = m.new_number WHERE i.item_id = 272;")
        [void]$sb.AppendLine('DELIMITER $$')
        [void]$sb.AppendLine('BEGIN NOT ATOMIC')
        # one temporary-table reference per statement (MariaDB cannot reopen a TEMPORARY table)
        [void]$sb.AppendLine("  IF (SELECT COUNT(*) FROM ``$MainDb``.vehicles v LEFT JOIN plate_map m ON m.kind = 'veh' AND m.auto_id = v.auto_id WHERE m.auto_id IS NULL OR v.number <> m.new_number) > 0")
        [void]$sb.AppendLine("  THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'plates: vehicles not fully renumbered, rolled back'; END IF;")
        [void]$sb.AppendLine("  IF (SELECT COUNT(*) - COUNT(DISTINCT number) FROM ``$MainDb``.vehicles) <> 0")
        [void]$sb.AppendLine("  THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'plates: duplicate vehicle numbers, rolled back'; END IF;")
        [void]$sb.AppendLine("  IF (SELECT COUNT(*) FROM ``$MainDb``.items_data i LEFT JOIN plate_map m ON m.kind = 'item' AND m.auto_id = i.auto_id WHERE i.item_id = 272 AND (m.auto_id IS NULL OR i.item_data <> m.new_number)) > 0")
        [void]$sb.AppendLine("  THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'plates: plate items not fully renumbered, rolled back'; END IF;")
        [void]$sb.AppendLine('END$$')
        [void]$sb.AppendLine('DELIMITER ;')
        [void]$sb.AppendLine('DROP TEMPORARY TABLE plate_map;')
        [void]$sb.AppendLine('COMMIT;')
        $plSql = Join-Path $bk 'plates.sql'
        [IO.File]::WriteAllText($plSql, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))
        $rc = Invoke-SqlFile $plSql (Join-Path $bk 'plates-sql')
        if ($rc -ne 0) { throw "plates SQL failed (exit $rc). Transaction rolled back." }
        if (-not (Test-StepDone $PlatesStep)) { throw 'plates SQL finished but marker row missing' }
        $badFmt = Invoke-Scalar "SELECT COUNT(*) FROM ``$MainDb``.vehicles WHERE number NOT REGEXP '^[0-9]{2}[A-Z][0-9]{3}[A-Z]{2}$'"
        Say "plates committed: $($plateMap.Count) renumbered (map: $bk\plates-map.csv); vehicles with non-UZ format now: $badFmt"
        Set-Content $PlatesMarker -Value @("plates-2026-10 applied $(Get-Date -Format s)", "backup: $bk") -Encoding ASCII
        $manifest += "plates: applied, $($plateMap.Count) rows, marker $PlatesMarker"
    }

    Set-Content (Join-Path $bk 'MANIFEST.txt') -Value $manifest -Encoding ASCII

    if ($DoUzc) {
        Head 'Summary: DB before -> after'
        $metrics | Format-Table Metric, @{ n = 'Before'; e = { Fmt $_.Before } }, @{ n = 'Expected'; e = { Fmt $_.Expected } }, @{ n = 'After'; e = { Fmt $_.After } }, @{ n = 'OK'; e = { if ($_.After -eq $_.Expected) { 'ok' } else { 'DIFF' } } } -AutoSize | Out-String -Width 200 | Write-Host
        $diff = @($metrics | Where-Object { $_.After -ne $_.Expected }).Count
        if ($diff -gt 0) { Write-Host "WARNING: $diff metrics differ from the expectation - inspect before starting the server (backup: $bk)" -ForegroundColor Red }
    }
    Head "DONE. Backup: $bk"
}
finally {
    Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
}
