$ErrorActionPreference = "Stop"
$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"
$Frames = Join-Path $InstallRoot "Frames"
if (Test-Path -LiteralPath $Frames) {
    Remove-Item -LiteralPath $Frames -Recurse -Force
    Write-Host "사용자 부팅 미디어를 제거했습니다. 다음 시작부터 텍스트만 표시합니다." -ForegroundColor Green
} else {
    Write-Host "등록된 사용자 부팅 미디어가 없습니다."
}
