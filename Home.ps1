$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
try {
    . "$PSScriptRoot\Strings.ps1"
    $root = Split-Path -Parent $PSScriptRoot
    $manifest = Join-Path $root 'AppxManifest.xml'
    [xml]$doc = Get-Content -LiteralPath $manifest -Raw
    if ($doc.Package.Identity.Name -ne 'SteamFSE.Home' -or
        $doc.Package.Applications.Application.Extensions.Extension.AppExtension.Name -ne 'windows.gamingApp' -or
        !(Test-Path -LiteralPath (Join-Path $root 'Launcher.exe'))) { throw (Get-AppText 717) }
    function Registered {
        $p = Get-AppxPackage -Name 'SteamFSE.Home' -ErrorAction Stop
        return ($p -and $p.InstallLocation -eq $root -and
            [version]$p.Version -eq [version]$doc.Package.Identity.Version -and $p.Status -eq 'Ok')
    }
    if (!(Registered)) {
        Add-AppxPackage -Register $manifest -ErrorAction Stop
        if (!(Registered)) { throw 'SteamFSE.Home' }
    }
    Start-Process 'ms-settings:gaming-fullscreen'
} catch {
    [void][Windows.Forms.MessageBox]::Show($_.Exception.Message, 'SteamFSE')
    exit 1
}
