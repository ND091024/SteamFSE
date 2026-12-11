@echo off
chcp 65001 >nul
if not exist "%LOCALAPPDATA%\SteamFSE\Launcher.exe" (
  echo SteamFSE Launcher.exe was not found.
  pause
  exit /b 1
)
start "" /wait "%LOCALAPPDATA%\SteamFSE\Launcher.exe" --show-steam-startup
