# SteamFSE v0.2.5

SteamFSE는 Windows 11 Xbox 모드(전체 화면 환경, FSE)에서 홈 앱으로 등록해 Steam 빅픽처를 바로 시작하는 경량 런처입니다.

[공개판 ZIP 다운로드](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.5_PUBLIC.zip) · [SHA-256](https://github.com/ND091024/SteamFSE/blob/main/downloads/SteamFSE_v0.2.5_PUBLIC_SHA256.txt) · [릴리스 노트](RELEASE_NOTES_v0.2.5.md) · [English](README.md)

## v0.2.5 변경 사항

- 영상이나 이미지 없이 기본적으로 `Starting Steam...`만 표시합니다. ZIP에는 부팅 MP4, 이미지, 추출 프레임, 오디오가 없습니다.
- 사용자 영상은 시작 전에 프레임을 준비하고, 빅픽처가 안정적으로 표시될 때까지 반복 재생합니다. 영상 사용 중에는 Steam 시작 후 10초가 지나면 `Starting Steam...`이 표시됩니다.
- Steam 시작 창 처리와 빅픽처 전환을 다듬었습니다. 빅픽처 진입 후에는 가벼운 백그라운드 홈 앱으로만 동작합니다. 전역 키보드·컨트롤러 입력 후킹은 사용하지 않습니다.

## 설치 및 업데이트

Windows 11 24H2(빌드 26100) 이상 x64 환경에 Steam이 설치되어 있고 Xbox 모드/FSE를 사용할 수 있어야 합니다. 이전 버전은 ONEXPLAYER X2 Mini Pro에서 테스트했으며 기기와 Windows 버전에 따라 동작이 달라질 수 있습니다.

1. ZIP을 새 폴더에 모두 압축 해제합니다.
2. Windows 개발자 모드를 켜고, 압축을 푼 폴더에서 `Install-SteamFSE.cmd`를 실행합니다. 관리자 권한 창이 뜨면 허용합니다.
3. **설정 → 게임 → Xbox 모드/전체 화면 환경**에서 홈 앱을 **Steam FSE**로 바꾸고, 시작 시 Xbox 모드로 진입을 켭니다.
4. Steam 설정에서 **컴퓨터 시작 시 Steam 실행**을 끈 뒤 재부팅합니다.

설치기는 실행 파일 두 개를 먼저 컴파일하고 검증한 뒤 기존 패키지를 교체합니다. 업데이트 시 기존 사용자 영상 캐시는 초기화됩니다. 필요하면 업데이트 후 다시 추가해 주세요.

## 내 부팅 영상 추가하기

1. FFmpeg를 별도로 설치하고 명령 프롬프트에서 `ffmpeg -version`이 실행되는지 확인합니다.
2. SteamFSE 설치 후 `Set-SplashVideo.cmd`를 실행하고 사용 허가가 있는 MP4를 고릅니다.
3. 재부팅합니다. 영상 앞부분 최대 약 3.13초가 프레임과 오디오로 한 번 변환됩니다. FFmpeg는 부팅 중에는 사용하지 않습니다.

`Remove-SplashVideo.cmd`를 실행하면 텍스트 전용 시작 화면으로 돌아갑니다. 텍스트 전용 모드에서 약 45초 동안 빅픽처가 뜨지 않으면 시작 화면이 닫힙니다.

## 복구 / 제거

- Steam 업데이트 창을 확인하려면 시작 화면에서 **Esc**를 누르거나 `Show-Steam-Startup.cmd`를 실행합니다.
- 설치 로그는 설치 파일 옆에, 실행 로그는 `%LOCALAPPDATA%\SteamFSE`에 생성됩니다. `Diagnose-SteamFSE.ps1`로 진단 정보를 모을 수 있습니다.
- 제거하기 전에 FSE 홈 앱을 Xbox 또는 다른 런처로 바꾼 후 `Uninstall-SteamFSE.cmd`를 실행합니다.

SteamFSE는 Valve, Microsoft 및 ONEXPLAYER와 관계없는 비공식 커뮤니티 프로젝트입니다. 소프트웨어는 있는 그대로 제공됩니다. 라이선스 및 전체 면책 내용은 [영문 README](README.md)와 [LICENSE](LICENSE)를 참조하세요.
