. "$PSScriptRoot\Strings.ps1"
$ErrorActionPreference = "Stop"
$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"
$Frames = Join-Path $InstallRoot "Frames"
if (Test-Path -LiteralPath $Frames) {
    Remove-Item -LiteralPath $Frames -Recurse -Force
    Write-Host (Get-AppText 719) -ForegroundColor Green
} else {
    Write-Host (Get-AppText 720)
}
