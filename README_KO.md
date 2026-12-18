<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

**한국어** · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> 새 바탕화면 아이콘을 누르면 홈 앱 등록을 확인하고 필요 시 복구한 뒤 Xbox 모드 설정을 엽니다. 홈 앱에서 Steam FSE를 선택하세요. 포커스가 안정되면 약 5초마다 확인합니다.
>
> Steam이나 빅픽처를 닫으면 자동으로 다시 열지 않습니다. 비정상 종료 시에도 동일합니다. 게임이 없을 때만 기존 전체 화면 빅픽처 창의 포커스를 주기적으로 확인합니다. 다시 열려면 Steam에서 빅픽처를 실행하거나 `Tools\Recover-Steam-Big-Picture.cmd`를 사용하세요. 다음 FSE 로그인 시에는 정상적으로 자동 시작합니다.
>
> 앱 화면이 8개 언어를 지원합니다. 기본값은 Windows 표시 언어입니다. `Language.cmd`에서 변경한 뒤 앱을 완전히 종료하고 다시 실행하세요.

# SteamFSE v0.2.10

SteamFSE는 Windows 11 Xbox 모드(전체 화면 환경, FSE)에서 홈 앱으로 등록해 Steam 빅픽처를 바로 시작하는 경량 런처입니다.

[공개판 Setup.exe 다운로드](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt) · [릴리스 노트](RELEASE_NOTES_v0.2.10.md)

> [!WARNING]
> **설치 및 사용에 대한 책임은 설치자 본인에게 있습니다.** 비공식 도구입니다. 설치 전 중요한 데이터와 기존 설정을 백업하세요.

## v0.2.6 변경 사항

- 시작 화면이 표시되면 Steam을 실행합니다. 사용자 영상이 재생 중이어도 빅픽처 창이 준비되면 바로 전환합니다. 이미 빅픽처가 전체 화면으로 열려 있으면 시작 화면을 생략합니다.
- 게임 종료 후 현재 빅픽처 창을 다시 찾아 포커스를 복원합니다. `Steam Big Picture 모드`처럼 한글과 영문이 섞인 창 제목도 인식합니다.
- 빅픽처가 계속 검은 화면으로 남으면 빅픽처 모드를 한 번 닫고 다시 열도록 요청합니다. Steam과 게임 프로세스를 강제 종료하지 않습니다.
- 공개판의 기본 시작 화면에는 `Starting Steam...`만 표시됩니다. 부팅 영상, 스플래시 이미지, 추출 프레임과 음원은 포함하지 않습니다. 키보드와 컨트롤러 입력을 전역으로 가로채지 않습니다.

## 설치 및 업데이트

Windows 11 24H2(빌드 26100) 이상 x64 환경에 Steam이 설치되어 있고 Xbox 모드/FSE를 사용할 수 있어야 합니다. 이전 버전은 ONEXPLAYER X2 Mini Pro에서 테스트했으며 기기와 Windows 버전에 따라 동작이 달라질 수 있습니다.

1. Windows Developer Mode → ON
2. 앱과 게임을 종료한 뒤 설치 파일을 실행하세요. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
3. **설정 → 게임 → Xbox 모드/전체 화면 환경**에서 홈 앱을 **Steam FSE**로 바꾸고, 시작 시 Xbox 모드로 진입을 켭니다.
4. Steam 설정에서 **컴퓨터 시작 시 Steam 실행**을 끈 뒤 재부팅합니다.

설치기는 실행 파일 두 개를 먼저 컴파일하고 검증한 뒤 기존 패키지를 교체합니다. 업데이트 시 기존 설치 폴더와 영상 캐시를 `%LOCALAPPDATA%\SteamFSE.Backup.*`에 백업하고 등록에 실패하면 복원을 시도합니다. 새 설치본은 텍스트 화면으로 시작합니다. 사용자 영상은 업데이트 후 다시 추가해 주세요.

## 내 부팅 영상 추가하기

1. FFmpeg를 별도로 설치하고 명령 프롬프트에서 `ffmpeg -version`이 실행되는지 확인합니다.
2. SteamFSE 설치 후 `Set-SplashVideo.cmd`를 실행하고 사용 허가가 있는 MP4를 고릅니다.
3. 재부팅합니다. 영상 앞부분 최대 약 3.13초가 프레임과 오디오로 한 번 변환됩니다. 변환 후에는 FFmpeg 없이 재생됩니다. 빅픽처가 준비될 때까지 영상이 반복되며, 10초가 지나면 `Starting Steam...` 문구도 표시됩니다.

`Remove-SplashVideo.cmd`를 실행하면 텍스트 전용 시작 화면으로 돌아갑니다. 텍스트 전용 모드에서 약 45초 동안 빅픽처가 뜨지 않으면 시작 화면이 닫힙니다.

## 게임 종료 후 복귀

게임 종료 후 검은 화면이 남으면 약 15초 동안 자동 복구를 기다려 주세요. 복구 과정에서 빅픽처가 맨 앞에 전체 화면으로 표시될 때만 화면 36개 지점의 색상을 확인합니다. 색상과 화면 이미지는 저장하지 않습니다. 6회 연속으로 거의 검게 감지되면 게임 실행 상태를 다시 확인한 뒤 빅픽처 재진입을 한 번 시도합니다. 어두운 정상 화면을 잘못 판정하거나 Steam이 요청에 응답하지 않을 수 있습니다.

- **직접 복구** — 게임이 종료된 뒤 `Recover-Steam-Big-Picture.cmd`를 실행합니다. 기기 단축 버튼에 `%LOCALAPPDATA%\SteamFSE\Recover-Steam-Big-Picture.exe`를 등록해도 됩니다. 직접 복구하면 정상 화면에서도 빅픽처가 다시 열릴 수 있습니다.
- **문제 제보** — `Collect-SteamFSE-Log.cmd`를 실행하면 같은 폴더에 `SteamFSE_Log.txt`가 생성됩니다. 시각, Steam 앱 ID와 창 식별자가 포함될 수 있으니 공유 전에 내용을 확인하세요.

## 시작 화면 복구 및 제거

- Steam 업데이트 창을 확인하려면 시작 화면에서 **Esc**를 누르거나 `Show-Steam-Startup.cmd`를 실행합니다.
- 설치 로그는 설치 파일 옆에, 실행 로그는 `%LOCALAPPDATA%\SteamFSE`에 생성됩니다. `Diagnose-SteamFSE.ps1`로 진단 정보를 모을 수 있습니다.
- 제거하기 전에 FSE 홈 앱을 Xbox 또는 다른 런처로 바꾼 후 `Uninstall-SteamFSE.cmd`를 실행합니다. 기존 백업 폴더는 직접 삭제할 때까지 남습니다.

SteamFSE는 Valve, Microsoft 및 ONEXPLAYER와 관계없는 비공식 커뮤니티 프로젝트입니다. 소프트웨어는 있는 그대로 제공됩니다. 라이선스 및 전체 면책 내용은 [영문 README](README.md)와 [LICENSE](LICENSE)를 참조하세요.
