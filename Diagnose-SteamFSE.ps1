. "$PSScriptRoot\Strings.ps1"
$out = Join-Path $PSScriptRoot ("SteamFSE_Diagnose_{0}.txt" -f (Get-Date -Format "yyyyMMdd_HHmmss"))

"=== SteamFSE Diagnose ===" | Out-File $out -Encoding utf8
("Time: " + (Get-Date)) | Out-File $out -Append -Encoding utf8

try {
    $os = Get-CimInstance Win32_OperatingSystem
    ("OS: {0} / Build {1}" -f $os.Caption, $os.BuildNumber) | Out-File $out -Append -Encoding utf8
} catch {}

"`n--- Package ---" | Out-File $out -Append -Encoding utf8
Get-AppxPackage -Name "SteamFSE.Home" | Format-List * | Out-String | Out-File $out -Append -Encoding utf8

"`n--- Steam process ---" | Out-File $out -Append -Encoding utf8
Get-Process steam,steamwebhelper -ErrorAction SilentlyContinue | Select-Object Name,Id,MainWindowTitle,Path | Format-Table -Auto | Out-String | Out-File $out -Append -Encoding utf8

"`n--- Steam registry ---" | Out-File $out -Append -Encoding utf8
foreach ($p in @("HKCU:\Software\Valve\Steam","HKLM:\SOFTWARE\WOW6432Node\Valve\Steam","HKLM:\SOFTWARE\Valve\Steam")) {
    ("[" + $p + "]") | Out-File $out -Append -Encoding utf8
    Get-ItemProperty -Path $p -ErrorAction SilentlyContinue | Select-Object SteamExe,SteamPath,InstallPath | Format-List | Out-String | Out-File $out -Append -Encoding utf8
}

"`n--- Recent AppX deployment events containing SteamFSE ---" | Out-File $out -Append -Encoding utf8
try {
    Get-WinEvent -LogName "Microsoft-Windows-AppXDeploymentServer/Operational" -MaxEvents 200 -ErrorAction Stop |
        Where-Object { $_.Message -match "SteamFSE" } |
        Select-Object -First 30 TimeCreated,Id,LevelDisplayName,Message |
        Format-List | Out-String | Out-File $out -Append -Encoding utf8
} catch {
    $_.Exception.Message | Out-File $out -Append -Encoding utf8
}

Write-Host ((Get-AppText 701) + " $out") -ForegroundColor Green


"`n--- SteamFSE BootSplash log ---" | Out-File $out -Append -Encoding utf8
$bootLog = Join-Path (Join-Path $env:LOCALAPPDATA "SteamFSE") "SteamFSE_BootSplash.log"
if (Test-Path $bootLog) {
    Get-Content $bootLog -Tail 300 | Out-File $out -Append -Encoding utf8
} else {
    "BootSplash log not found." | Out-File $out -Append -Encoding utf8
}

$runtime = Join-Path (Join-Path $env:LOCALAPPDATA "SteamFSE") "SteamFSE_Runtime.log"
if (Test-Path -LiteralPath $runtime) {
    "`n--- Recent SteamFSE focus recovery ---" | Out-File $out -Append -Encoding utf8
    Get-Content -LiteralPath $runtime -Tail 400 | Select-String 'LauncherStats|FocusRecovery|GameExitFocus|Secondary FSE activation|BootTiming|v0.2.10 PUBLIC' |
        ForEach-Object { $_.Line } | Out-File $out -Append -Encoding utf8
}
