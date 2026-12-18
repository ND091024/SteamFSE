@echo off
setlocal
set "logs=%LOCALAPPDATA%\SteamFSE"
set "output=%~dp0SteamFSE_Log.txt"
powershell.exe -NoProfile -Command "$lines = foreach($n in 'SteamFSE_Runtime.log','SteamFSE_BootSplash.log'){ $path = Join-Path $env:logs $n; if(Test-Path -LiteralPath $path){$n;Get-Content -LiteralPath $path -Tail 600 | Where-Object {$_ -match 'BootTiming|LauncherStats|FocusRecovery|GameExitFocus|Secondary FSE activation|v0.2.10 PUBLIC|first playback|prebuffer completed' -and $_ -notmatch 'failed:|exception|[A-Za-z]:\\'}}}; if(-not $lines){exit 1}; $lines | Set-Content -LiteralPath $env:output -Encoding UTF8"
if errorlevel 1 (
  echo No readable log. Run after installing and restarting.
) else (
  echo Saved "%output%"
)
pause
