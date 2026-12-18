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

if (!(Test-Path -LiteralPath $InstallRoot)) {
    $ws = New-Object -ComObject WScript.Shell
    foreach ($file in @('SteamFSE.lnk','SteamFSE (Xbox).lnk')) {
        $path = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) $file
        if ((Test-Path -LiteralPath $path) -and $ws.CreateShortcut($path).Arguments -eq ('-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "' + (Join-Path $InstallRoot 'Tools\Home.ps1') + '"')) {
            Remove-Item -LiteralPath $path
        }
    }
}
