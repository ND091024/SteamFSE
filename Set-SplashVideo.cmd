@echo off
chcp 65001 >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Set-SplashVideo.ps1" "%~1"
echo.
pause
