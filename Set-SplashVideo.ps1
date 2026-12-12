param([string]$VideoPath)
$ErrorActionPreference = "Stop"

$InstallRoot = Join-Path $env:LOCALAPPDATA "SteamFSE"
$FramesTarget = Join-Path $InstallRoot "Frames"
if (-not (Test-Path -LiteralPath (Join-Path $InstallRoot "BootSplash.exe") -PathType Leaf)) {
    Write-Host "Install-SteamFSE.cmd로 SteamFSE v0.2.6 공개판을 먼저 설치하세요." -ForegroundColor Yellow
    exit 1
}

if (-not $VideoPath) {
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.OpenFileDialog
    try {
        $dialog.Filter = "MP4 Video (*.mp4)|*.mp4"
        $dialog.Title = "SteamFSE 사용자 부팅 영상 선택"
        if ($dialog.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { exit 0 }
        $VideoPath = $dialog.FileName
    } finally {
        $dialog.Dispose()
    }
}

if (-not (Test-Path -LiteralPath $VideoPath -PathType Leaf) -or
    [IO.Path]::GetExtension($VideoPath) -ine ".mp4") {
    Write-Host "사용할 MP4 파일을 선택하세요." -ForegroundColor Red
    exit 1
}

$ffmpeg = Get-Command ffmpeg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $ffmpeg) {
    Write-Host "FFmpeg를 설치하고 ffmpeg.exe를 PATH에서 실행할 수 있도록 설정하세요." -ForegroundColor Yellow
    exit 2
}
$ffmpegPath = $ffmpeg.Source
$VideoPath = (Get-Item -LiteralPath $VideoPath).FullName

# Keep all derived media together. Compile the new cache before replacing the old one.
$temp = Join-Path $InstallRoot ("Frames.new." + [Guid]::NewGuid().ToString("N"))
$backup = Join-Path $InstallRoot ("Frames.old." + [Guid]::NewGuid().ToString("N"))
try {
    New-Item -ItemType Directory -Path $temp | Out-Null
    $fps = "24000/1001"
    $filter = "fps=$fps,scale=960:540:force_original_aspect_ratio=decrease,pad=960:540:(ow-iw)/2:(oh-ih)/2:black,setsar=1"
    Write-Host "부팅 영상 프레임을 준비하는 중..." -ForegroundColor Cyan
    & $ffmpegPath -nostdin -hide_banner -loglevel error -i $VideoPath -map "0:v:0" -an -vf $filter -frames:v 75 -q:v 3 (Join-Path $temp "frame_%04d.jpg")
    if ($LASTEXITCODE -ne 0) { throw "FFmpeg 프레임 변환이 실패했습니다." }

    $frames = @(Get-ChildItem -LiteralPath $temp -Filter "frame_*.jpg" -File)
    if ($frames.Count -lt 2 -or $frames.Count -gt 75) { throw "재생할 프레임이 부족하거나 범위를 벗어났습니다." }
    for ($i = 1; $i -le $frames.Count; $i++) {
        if (-not (Test-Path -LiteralPath (Join-Path $temp ("frame_{0:D4}.jpg" -f $i)) -PathType Leaf)) {
            throw "연속 프레임을 생성하지 못했습니다."
        }
    }

    $wav = Join-Path $temp "SplashAudio.wav"
    # Each 24000/1001 fps frame lasts exactly 2002 samples at 48000 Hz.
    $samples = 2002 * $frames.Count
    $audioFilter = "aresample=48000,apad,atrim=end_sample=$samples,asetpts=PTS-STARTPTS"
    & $ffmpegPath -nostdin -hide_banner -loglevel error -i $VideoPath -map "0:a:0?" -vn -af $audioFilter -ac 2 -c:a pcm_s16le $wav
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $wav -PathType Leaf)) {
        Remove-Item -LiteralPath $wav -Force -ErrorAction SilentlyContinue
        Write-Host "사용할 오디오가 없어 무음으로 적용합니다." -ForegroundColor Yellow
    }
    Set-Content -LiteralPath (Join-Path $temp "count.txt") -Encoding Ascii -Value $frames.Count

    if (Test-Path -LiteralPath $FramesTarget) {
        Move-Item -LiteralPath $FramesTarget -Destination $backup
    }
    try {
        Move-Item -LiteralPath $temp -Destination $FramesTarget
    } catch {
        if (Test-Path -LiteralPath $backup) {
            Move-Item -LiteralPath $backup -Destination $FramesTarget
        }
        throw
    }
    if (Test-Path -LiteralPath $backup) {
        Remove-Item -LiteralPath $backup -Recurse -Force -ErrorAction SilentlyContinue
    }
    Write-Host "사용자 부팅 영상 적용 완료. 다음 SteamFSE 시작부터 적용됩니다." -ForegroundColor Green
} catch {
    Write-Host ("적용 실패: {0}" -f $_.Exception.Message) -ForegroundColor Red
    exit 1
} finally {
    if (Test-Path -LiteralPath $temp) {
        Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
    }
}
