$Target = Join-Path (Join-Path $env:LOCALAPPDATA "SteamFSE") "Splash.mp4"
if (Test-Path $Target) {
    Remove-Item $Target -Force
    Write-Host "사용자 Splash.mp4를 제거했습니다. 다음 실행부터 기본 Splash.png를 사용합니다." -ForegroundColor Green
} else {
    Write-Host "설치된 사용자 Splash.mp4가 없습니다."
}
