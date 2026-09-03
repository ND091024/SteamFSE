$ErrorActionPreference = "Continue"
$PackageName = "SteamFSE.Home"
$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"

Write-Host "중요: 제거 전에 설정 > 게임 > Xbox 모드에서 홈 앱을 Xbox 또는 OmniConsole로 먼저 바꾸세요." -ForegroundColor Yellow
Write-Host ""

$pkg = Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue
if ($pkg) {
    Remove-AppxPackage -Package $pkg.PackageFullName
    Write-Host "Steam FSE 패키지를 제거했습니다." -ForegroundColor Green
} else {
    Write-Host "등록된 Steam FSE 패키지가 없습니다."
}

Start-Sleep -Milliseconds 500
if (Test-Path $InstallRoot) {
    try {
        Remove-Item $InstallRoot -Recurse -Force
        Write-Host "로컬 설치 폴더를 제거했습니다: $InstallRoot" -ForegroundColor Green
    } catch {
        Write-Host "설치 폴더 일부가 사용 중일 수 있습니다. 재부팅 후 직접 삭제하세요: $InstallRoot" -ForegroundColor Yellow
    }
}
