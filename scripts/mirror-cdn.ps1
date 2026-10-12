<#
  Mirror of the third-party CDN (https://cdn-ra3.ragemp.pro/) into client_packages\interface.
  Crawls nginx autoindex listings, downloads every file (curl.exe --parallel), verifies sizes, retries.

  NOTE: the regex must not use \s+ between columns, otherwise the "../" line swallows the first entry.

  Usage (Windows PowerShell 5.1+, curl.exe 7.66+):
    powershell -ExecutionPolicy Bypass -File mirror-cdn.ps1 -Dest D:\redage\server\client_packages\interface
  Re-running is safe: only missing / size-mismatched files are downloaded again.
  Executables/scripts (.exe .dll .bat .cmd .ps1 .vbs .msi .scr .com .jar) are never downloaded.
#>
param(
  [string]$Base  = "https://cdn-ra3.ragemp.pro/",
  [string]$Dest  = "D:\redage\server\client_packages\interface",
  [string[]]$Roots = @("cloud/"),   # soundapi/ has no autoindex; its 2 files are kept in git (patched)
  [int]$Passes   = 6,
  [int]$Parallel = 16,
  [string]$Work = "D:\redage\_mirror-cdn"   # logs/manifest; keep OUTSIDE client_packages (it is sent to players)
)
$ErrorActionPreference = "Continue"
$work = $Work
New-Item -ItemType Directory -Force -Path $work | Out-Null
$log = Join-Path $work "mirror.log"
function Log($m) { $line = "{0:HH:mm:ss} {1}" -f (Get-Date), $m; Add-Content -Path $log -Value $line -Encoding UTF8; Write-Host $line }

$blocked = '\.(exe|dll|bat|cmd|ps1|psm1|vbs|vbe|msi|scr|com|jar|hta|lnk|reg|sys)$'

# ---------- 1. crawl ----------
$tmp = Join-Path $work "listing.html"
$files = [ordered]@{}
$queue = New-Object System.Collections.Queue
foreach ($r in $Roots) { $queue.Enqueue($r) }
$rx = [regex]'<a href="([^"]+)">[^<]*</a>[ \t]+\S+[ \t]+\S+[ \t]+(\S+)'
while ($queue.Count -gt 0) {
  $dir = $queue.Dequeue()
  $ok = $false
  for ($i = 1; $i -le 8 -and -not $ok; $i++) {
    & curl.exe -s -f --compressed --max-time 300 --connect-timeout 20 -o $tmp ($Base + $dir)
    if ($LASTEXITCODE -eq 0) { $ok = $true } else { Log "listing retry $i $dir (curl $LASTEXITCODE)"; Start-Sleep -Seconds (3 * $i) }
  }
  if (-not $ok) { Log "LISTING FAILED $dir"; continue }
  $html = [IO.File]::ReadAllText($tmp, [Text.Encoding]::UTF8)
  foreach ($m in $rx.Matches($html)) {
    $href = $m.Groups[1].Value
    if ($href -eq "../" -or $href.StartsWith("/") -or $href -match '^[a-z]+:') { continue }
    if ($href.EndsWith("/")) { $queue.Enqueue($dir + $href) }
    else { $files[$dir + $href] = [int64]$m.Groups[2].Value }
  }
  Log ("crawled {0}  (files so far: {1}, queue: {2})" -f $dir, $files.Count, $queue.Count)
}
$manifest = Join-Path $work "manifest.tsv"
$files.GetEnumerator() | ForEach-Object { "{0}`t{1}" -f $_.Key, $_.Value } | Set-Content -Path $manifest -Encoding UTF8
$total = ($files.Values | Measure-Object -Sum).Sum
Log ("manifest: {0} files, {1:N1} MB" -f $files.Count, ($total / 1MB))

function LocalPath($rel) { Join-Path $Dest ([Uri]::UnescapeDataString($rel) -replace '/', '\') }

# ---------- 2. download (passes) ----------
for ($pass = 1; $pass -le $Passes; $pass++) {
  $todo = @()
  foreach ($kv in $files.GetEnumerator()) {
    $rel = $kv.Key
    if ([Uri]::UnescapeDataString($rel) -match $blocked) { continue }
    $lp = LocalPath $rel
    $fi = Get-Item -LiteralPath $lp -ErrorAction SilentlyContinue
    if (-not $fi -or $fi.Length -ne $kv.Value) { $todo += $rel }
  }
  Log "pass ${pass}: $($todo.Count) files to fetch"
  if ($todo.Count -eq 0) { break }
  $cfg = New-Object System.Text.StringBuilder
  foreach ($rel in $todo) {
    $lp = (LocalPath $rel) -replace '\\', '/'
    [void]$cfg.AppendLine("url = `"$Base$rel`"")
    [void]$cfg.AppendLine("output = `"$lp`"")
  }
  $cfgPath = Join-Path $work "curl-pass$pass.txt"
  [IO.File]::WriteAllText($cfgPath, $cfg.ToString(), (New-Object System.Text.UTF8Encoding($false)))
  & curl.exe -s -S -f --parallel --parallel-max $Parallel --create-dirs --retry 5 --retry-delay 2 `
      --connect-timeout 20 --max-time 900 -K $cfgPath 2>> (Join-Path $work "curl-errors.log")
  Log "pass $pass curl exit $LASTEXITCODE"
}

# ---------- 3. verify ----------
$missing = 0; $bad = 0; $got = 0; $bytes = 0
foreach ($kv in $files.GetEnumerator()) {
  if ([Uri]::UnescapeDataString($kv.Key) -match $blocked) { Log "SKIPPED (blocked type) $($kv.Key)"; continue }
  $fi = Get-Item -LiteralPath (LocalPath $kv.Key) -ErrorAction SilentlyContinue
  if (-not $fi) { $missing++; Log "MISSING $($kv.Key)" }
  elseif ($fi.Length -ne $kv.Value) { $bad++; Log "SIZE MISMATCH $($kv.Key) local=$($fi.Length) remote=$($kv.Value)" }
  else { $got++; $bytes += $fi.Length }
}
Log ("DONE ok={0} ({1:N1} MB) missing={2} mismatch={3}" -f $got, ($bytes / 1MB), $missing, $bad)
