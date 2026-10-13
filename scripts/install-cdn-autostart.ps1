# Автозапуск HTTP-сервера иконок одежды RedAge (порт 22012) при загрузке Windows.
# Запуск: PowerShell от имени администратора ->  powershell -ExecutionPolicy Bypass -File D:\redage\install-cdn-autostart.ps1
$a = New-ScheduledTaskAction -Execute 'C:\Program Files\nodejs\node.exe' -Argument 'D:\redage\cdn-server.js D:\redage\cdn 22012' -WorkingDirectory 'D:\redage'
$t = New-ScheduledTaskTrigger -AtStartup
$p = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType S4U -RunLevel Limited
$s = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 5 -RestartInterval (New-TimeSpan -Minutes 1) -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskName 'RedAge CDN (clothing icons)' -Action $a -Trigger $t -Principal $p -Settings $s -Description 'HTTP server for RedAge clothing icons (port 22012)' -Force | Select-Object TaskName, State
"Готово. Удалить автозапуск: Unregister-ScheduledTask -TaskName 'RedAge CDN (clothing icons)'"
