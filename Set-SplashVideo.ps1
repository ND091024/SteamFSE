$ErrorActionPreference = "Stop"

$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"
$Target = Join-Path $InstallRoot "Splash.mp4"

if (-not (Test-Path $InstallRoot)) {
    Write-Host "SteamFSE가 아직 설치되지 않았습니다. 먼저 Install-SteamFSE.cmd를 실행하세요." -ForegroundColor Yellow
    exit 1
}

$source = $args[0]

if (-not $source) {
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.OpenFileDialog
    $dialog.Filter = "MP4 Video (*.mp4)|*.mp4"
    $dialog.Title = "SteamFSE 부팅 영상 선택"
    $dialog.Multiselect = $false
    if ($dialog.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) {
        Write-Host "취소되었습니다."
        exit 0
    }
    $source = $dialog.FileName
}

if (-not (Test-Path $source)) {
    Write-Host "파일을 찾을 수 없습니다: $source" -ForegroundColor Red
    exit 1
}

if ([System.IO.Path]::GetExtension($source).ToLowerInvariant() -ne ".mp4") {
    Write-Host "현재 공개판은 MP4 파일만 지원합니다." -ForegroundColor Red
    exit 1
}

Copy-Item $source $Target -Force
Write-Host ""
Write-Host "Splash.mp4 적용 완료" -ForegroundColor Green
Write-Host "다음 FSE/SteamFSE 시작부터 새 영상이 사용됩니다." -ForegroundColor Green
Write-Host "가장 확실하게 확인하려면 재부팅하세요." -ForegroundColor Cyan
