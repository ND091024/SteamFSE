@echo off
setlocal
set "helper=%LOCALAPPDATA%\SteamFSE\Recover-Steam-Big-Picture.exe"
if not exist "%helper%" (
  echo Install SteamFSE v0.2.9 first.
  pause
  exit /b 1
)
start "" "%helper%"
