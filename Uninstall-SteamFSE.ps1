. "$PSScriptRoot\Strings.ps1"
$ErrorActionPreference = "Continue"
$PackageName = "SteamFSE.Home"
$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"

Write-Host (Get-AppText 732) -ForegroundColor Yellow
Write-Host ""

$pkg = Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue
if ($pkg) {
    Remove-AppxPackage -Package $pkg.PackageFullName
    Write-Host (Get-AppText 733) -ForegroundColor Green
} else {
    Write-Host (Get-AppText 734)
}

Start-Sleep -Milliseconds 500
if (Test-Path $InstallRoot) {
    try {
        Remove-Item $InstallRoot -Recurse -Force
        Write-Host ((Get-AppText 735) + " $InstallRoot") -ForegroundColor Green
    } catch {
        Write-Host ((Get-AppText 736) + " $InstallRoot") -ForegroundColor Yellow
    }
}
