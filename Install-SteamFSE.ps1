. "$PSScriptRoot\Strings.ps1"
$ErrorActionPreference = "Stop"

$PackageName = "SteamFSE.Home"
$SourceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"
$Log = Join-Path $env:LOCALAPPDATA "SteamFSE_Install.log"
$CompileLog = Join-Path $env:LOCALAPPDATA "SteamFSE_Compile.log"

function Log($Text) {
    $line = ("[{0}] {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Text)
    $line | Tee-Object -FilePath $Log -Append
}

function Find-FrameworkReferenceRoot {
    $roots = @()

    if (${env:ProgramFiles(x86)}) {
        $base = Join-Path ${env:ProgramFiles(x86)} "Reference Assemblies\Microsoft\Framework\.NETFramework"
        if (Test-Path $base) {
            $roots += Get-ChildItem $base -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match '^v4\.' } |
                Sort-Object { [version]($_.Name.TrimStart('v')) } -Descending |
                Select-Object -ExpandProperty FullName
        }
    }

    if ($env:ProgramFiles) {
        $base = Join-Path $env:ProgramFiles "Reference Assemblies\Microsoft\Framework\.NETFramework"
        if (Test-Path $base) {
            $roots += Get-ChildItem $base -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match '^v4\.' } |
                Sort-Object { [version]($_.Name.TrimStart('v')) } -Descending |
                Select-Object -ExpandProperty FullName
        }
    }

    foreach ($r in $roots) {
        if ((Test-Path (Join-Path $r "PresentationCore.dll")) -and
            (Test-Path (Join-Path $r "PresentationFramework.dll")) -and
            (Test-Path (Join-Path $r "WindowsBase.dll")) -and
            (Test-Path (Join-Path $r "System.Xaml.dll"))) {
            return $r
        }
    }

    # Fallback: installed framework/WPF folders.
    $fallbacks = @(
        "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319",
        "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"
    )

    foreach ($f in $fallbacks) {
        $wpf = Join-Path $f "WPF"
        if ((Test-Path (Join-Path $wpf "PresentationCore.dll")) -and
            (Test-Path (Join-Path $wpf "PresentationFramework.dll")) -and
            (Test-Path (Join-Path $wpf "WindowsBase.dll"))) {
            return $wpf
        }
    }

    return $null
}

function Resolve-Reference($refRoot, $name) {
    $p = Join-Path $refRoot $name
    if (Test-Path $p) { return $p }

    # System/System.Core may live in the framework root if refRoot is WPF.
    $frameworkCandidates = @(
        "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\$name",
        "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\$name"
    )
    foreach ($c in $frameworkCandidates) {
        if (Test-Path $c) { return $c }
    }

    return $null
}

try {
    Remove-Item $CompileLog -Force -ErrorAction SilentlyContinue
    Log "SteamFSE v0.2.10 PUBLIC installation started."

    $os = Get-CimInstance Win32_OperatingSystem
    $build = [int]$os.BuildNumber
    Log ("Windows: {0} / Build {1}" -f $os.Caption, $build)
    if ($build -lt 26100) {
        throw (Get-AppText 702)
    }

    $devMode = (Get-ItemProperty `
        -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock" `
        -Name AllowDevelopmentWithoutDevLicense `
        -ErrorAction SilentlyContinue).AllowDevelopmentWithoutDevLicense

    if ($devMode -ne 1) {
        Write-Host ""
        Write-Host (Get-AppText 703) -ForegroundColor Yellow
        Write-Host (Get-AppText 704) -ForegroundColor Yellow
        throw "Developer Mode is required."
    }

    $cscCandidates = @(
        "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
        "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    )
    $csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $csc) {
        throw (Get-AppText 705)
    }
    Log ("Compiler: {0}" -f $csc)

    $refRoot = Find-FrameworkReferenceRoot
    if (-not $refRoot) {
        throw (Get-AppText 706)
    }
    Log ("Reference root: {0}" -f $refRoot)

    $needed = @(
        "System.dll",
        "System.Core.dll",
        "System.Drawing.dll",
        "System.Windows.Forms.dll",
        "System.Xaml.dll",
        "WindowsBase.dll",
        "PresentationCore.dll",
        "PresentationFramework.dll"
    )

    $refs = @()
    foreach ($name in $needed) {
        $resolved = Resolve-Reference $refRoot $name
        if (-not $resolved) {
            throw (((Get-AppText 707) + " {0}") -f $name)
        }
        $refs += $resolved
        Log ("Reference: {0}" -f $resolved)
    }

    $FinalInstallRoot = $InstallRoot
    $BuildRoot = Join-Path $env:LOCALAPPDATA ("SteamFSE.Build." + [Guid]::NewGuid().ToString("N"))
    $InstallRoot = $BuildRoot
    New-Item -ItemType Directory -Path $InstallRoot | Out-Null
    Log "Precompiling both executables before changing the installed package."

    # Required files
    foreach ($name in @(
        "Launcher.cs",
        "BootSplash.cs",
        "BootstrapVisibility.cs",
        "AppxManifest.xml",
        "CustomCapability.SCCD"
    )) {
        Copy-Item (Join-Path $SourceRoot $name) $InstallRoot
    }

    Copy-Item (Join-Path $SourceRoot "Assets") $InstallRoot -Recurse
    Copy-Item (Join-Path $SourceRoot "Public") $InstallRoot -Recurse

    if (Test-Path -LiteralPath (Join-Path $SourceRoot "Tools")) {
        Copy-Item -LiteralPath (Join-Path $SourceRoot "Tools") -Destination $InstallRoot -Recurse -ErrorAction Stop
    }
    $launcher = Join-Path $InstallRoot "Launcher.exe"
    $launcherSource = Join-Path $InstallRoot "Launcher.cs"
    $bootSplash = Join-Path $InstallRoot "BootSplash.exe"
    $bootSplashSource = Join-Path $InstallRoot "BootSplash.cs"

    function Compile-SteamFSEExecutable($source, $output, $label) {
        $compilerArgs = @(
            "/nologo",
            "/target:winexe",
            "/platform:x64",
            "/optimize+",
            ("/win32icon:" + (Join-Path $InstallRoot "Assets\SteamFSE.ico")),
            "/utf8output",
            ("/out:{0}" -f $output)
        )

        foreach ($r in $refs) {
            $compilerArgs += ("/reference:{0}" -f $r)
        }

        $compilerArgs += $source
        $compilerArgs += (Join-Path $InstallRoot "BootstrapVisibility.cs")

        Log ("Compiling {0}..." -f $label)
        Log ("Command: {0} {1}" -f $csc, ($compilerArgs -join " "))

        $outputLines = & $csc @compilerArgs 2>&1
        $outputLines | Out-File -FilePath $CompileLog -Encoding utf8 -Append
        $outputLines | ForEach-Object { Log ("CSC[{0}]: {1}" -f $label, $_) }

        if ($LASTEXITCODE -ne 0 -or -not (Test-Path $output)) {
            throw (((Get-AppText 708) + " {0} / {1}") -f $label, $CompileLog)
        }

        Log ("{0} compiled: {1} bytes" -f $label, (Get-Item $output).Length)

        try {
            $asm = [System.Reflection.AssemblyName]::GetAssemblyName($output)
            Log ("{0} assembly: {1}, version {2}" -f $label, $asm.Name, $asm.Version)
        } catch {
            throw (((Get-AppText 709) + " {0} / {1}") -f $label, $_.Exception.Message)
        }
    }

    Remove-Item $CompileLog -Force -ErrorAction SilentlyContinue

    Compile-SteamFSEExecutable $launcherSource $launcher "Launcher.exe"
    Compile-SteamFSEExecutable $bootSplashSource $bootSplash "BootSplash.exe"

    $probe = Start-Process -FilePath $launcher -ArgumentList '--check-launcher' -PassThru -Wait
    if ($probe.ExitCode -ne 0) { throw "Launcher self-check failed ($($probe.ExitCode))" }
    Log "Public launcher self-check passed."

    foreach ($check in @("Tools\Home.ps1","Tools\Uninstall-SteamFSE.ps1")) {
        [void][scriptblock]::Create((Get-Content -LiteralPath (Join-Path $InstallRoot $check) -Raw))
    }
    # Same checked WinEXE with a separate no-argument recovery entry point.
    Copy-Item -LiteralPath $launcher -Destination (Join-Path $InstallRoot "Recover-Steam-Big-Picture.exe") -ErrorAction Stop

    # Both compilations and assembly checks have passed. Only now touch the installed package.
    $InstallRoot = $FinalInstallRoot
    $journal = Join-Path $InstallRoot "SteamFSE_BootstrapVisibility.tsv"
    if (Test-Path -LiteralPath $journal) {
        Copy-Item -LiteralPath $journal -Destination $BuildRoot -Force
    }
    $existing = Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue
    if ($existing) {
        Log ("Removing existing package: {0}" -f $existing.PackageFullName)
        Remove-AppxPackage -Package $existing.PackageFullName -ErrorAction Stop
        Start-Sleep -Milliseconds 700
    }
    # Keep the previous media and binaries available if registration fails.
    $PreviousRoot = $null
    $movedNew = $false
    try {
        if (Test-Path -LiteralPath $InstallRoot) {
            $backup = Join-Path $env:LOCALAPPDATA ("SteamFSE.Backup." + [Guid]::NewGuid().ToString("N"))
            Move-Item -LiteralPath $InstallRoot -Destination $backup -ErrorAction Stop
            $PreviousRoot = $backup
            Log ("Previous installation retained at " + $PreviousRoot)
        }
        Move-Item -LiteralPath $BuildRoot -Destination $InstallRoot -ErrorAction Stop
        $movedNew = $true
        $BuildRoot = $null
        Log "Registering SteamFSE package..."
        Add-AppxPackage -Register (Join-Path $InstallRoot "AppxManifest.xml") -ForceApplicationShutdown
        Start-Sleep -Milliseconds 700
        $pkg = Get-AppxPackage -Name $PackageName -ErrorAction SilentlyContinue
        if (!$pkg -or $pkg.Status -ne "Ok" -or $pkg.InstallLocation -ne $InstallRoot -or [version]$pkg.Version -ne [version]"0.2.10.0") { throw "SteamFSE.Home registration could not be confirmed." }
    } catch {
        $failure = $_
        try {
            if ($movedNew -and $PreviousRoot) {
                Move-Item -LiteralPath $InstallRoot -Destination ($PreviousRoot + ".failed") -ErrorAction Stop
            }
            if ($PreviousRoot -and -not (Test-Path -LiteralPath $InstallRoot)) {
                Move-Item -LiteralPath $PreviousRoot -Destination $InstallRoot -ErrorAction Stop
            }
            if ($existing -and (Test-Path -LiteralPath (Join-Path $InstallRoot "AppxManifest.xml"))) {
                Add-AppxPackage -Register (Join-Path $InstallRoot "AppxManifest.xml") -ForceApplicationShutdown
                Log "Previous package registered again."
            }
        } catch { Log ("Rollback could not finish: " + $_.Exception.Message) }
        throw $failure
    }

    Log ("Registered: {0}" -f $pkg.PackageFullName)
    try {
        $desktop = [Environment]::GetFolderPath('DesktopDirectory')
        $ws = New-Object -ComObject WScript.Shell
        $target = Join-Path $InstallRoot 'Tools\Home.ps1'
        $argsHome = '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "' + $target + '"'
        $created = $false
        foreach ($file in @('SteamFSE.lnk','SteamFSE (Xbox).lnk')) {
            $path = Join-Path $desktop $file
            $lnk = $ws.CreateShortcut($path)
            if ((Test-Path -LiteralPath $path) -and $lnk.Arguments -ne $argsHome) { continue }
            $lnk.TargetPath = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
            $lnk.Arguments = $argsHome
            $lnk.WorkingDirectory = $InstallRoot
            $lnk.IconLocation = (Join-Path $InstallRoot 'Assets\SteamFSE.ico') + ',0'
            $lnk.Description = 'SteamFSE | ' + (Get-AppText 711)
            $lnk.WindowStyle = 7
            $lnk.Save()
            if ($ws.CreateShortcut($path).Arguments -ne $argsHome) { throw $path }
            $created = $true
            Log "Desktop shortcut verified: $path"
            break
        }
        if (!$created) { throw 'SteamFSE.lnk' }
    } catch {
        Log ("Shortcut: " + $_.Exception.Message)
        Add-Type -AssemblyName System.Windows.Forms
        [void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'SteamFSE.lnk')
    }

    Write-Host ""
    Write-Host "=============================================" -ForegroundColor Green
    Write-Host ("SteamFSE v0.2.10 · " + (Get-AppText 710)) -ForegroundColor Green
    Write-Host "=============================================" -ForegroundColor Green
    Write-Host ""
    Write-Host (Get-AppText 711)
    Write-Host ((Get-AppText 712) + " → Steam FSE")
    Write-Host (Get-AppText 713)
    Write-Host ""
    Write-Host (Get-AppText 714) -ForegroundColor Cyan
    Write-Host ((Get-AppText 715) + " Set-SplashVideo.cmd") -ForegroundColor Cyan
    Write-Host ((Get-AppText 716) + " $CompileLog") -ForegroundColor DarkGray

} catch {
    if ($BuildRoot -and (Test-Path -LiteralPath $BuildRoot)) {
        Remove-Item -LiteralPath $BuildRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
    Log ("ERROR: {0}" -f $_.Exception.Message)
    Write-Host ""
    Write-Host ((Get-AppText 717) + " $($_.Exception.Message)") -ForegroundColor Red
    Write-Host ""
    Write-Host (Get-AppText 718) -ForegroundColor Yellow
    Write-Host " - SteamFSE_Install.log"
    Write-Host " - SteamFSE_Compile.log"
    exit 1
}
