# SteamFSE v0.2.2 PUBLIC

Windows 11 Full Screen Experience(Xbox 모드)에서 Steam Big Picture를 홈 화면처럼 직접 실행하기 위한 초경량 FSE Home Launcher입니다.

## 현재 검증 상태

- 기준 장치: ONEXPLAYER X2 Mini Pro
- Windows 11 FSE 홈 앱 등록: 실기 성공
- Steam Big Picture 직접 호출: 실기 성공
- WPF 런처 현장 컴파일: v0.2.1 수정 이후 실기 성공
- 공개판 v0.2.2는 **실기 성공한 런처 코드는 유지하고 영상 배포 방식만 변경**했습니다.

## 공개판의 핵심

이 패키지에는 제3자/공식 Steam Deck 부팅 영상이 포함되어 있지 않습니다.

기본 상태:
`Windows FSE → Splash.png → Steam Big Picture`

사용자 영상 적용:
`Windows FSE → 사용자 Splash.mp4 → Steam Big Picture`

## 설치

1. ZIP을 완전히 압축 해제
2. Windows 개발자 모드 ON
3. `Install-SteamFSE.cmd` 실행
4. `설정 → 게임 → Xbox 모드 / 전체 화면 환경`
5. 홈 앱 → `Steam FSE`
6. 시작할 때 Xbox 모드로 진입 → 켬
7. Steam의 `컴퓨터 시작 시 Steam 실행` → 끔
8. 재부팅

처음 테스트할 때는 OmniConsole을 바로 삭제하지 않는 것을 권장합니다.

## 원하는 부팅 영상 넣기 — 방법 A

설치 전에:

1. 원하는 MP4를 패키지 루트에 넣기
2. 파일명을 정확히 `Splash.mp4`로 변경
3. `Install-SteamFSE.cmd` 실행

`Splash.mp4`가 있으면 설치기가 자동으로 복사합니다.
없으면 설치가 정상 진행되고 기본 `Splash.png`를 사용합니다.

## 원하는 부팅 영상 넣기 — 방법 B

SteamFSE를 이미 설치했다면:

`Set-SplashVideo.cmd`

를 실행하고 원하는 MP4를 선택하면 됩니다.

또는 MP4 파일을 `Set-SplashVideo.cmd` 위로 드래그앤드롭해도 됩니다.

영상 사용을 중지하려면:

`Remove-SplashVideo.cmd`

를 실행합니다.

## 영상 권장 사양

- MP4
- H.264 영상
- AAC 오디오
- 짧은 루프형 영상 권장
- 16:10 장치에서도 비율을 유지해 표시
- Steam 준비 전 영상이 끝나면 자동 반복
- Steam 창 감지 시 약 0.32초 페이드아웃

## fallback

`Splash.mp4`가 없거나 Windows에서 영상 재생에 실패하면 자동으로 `Splash.png`를 사용합니다.

## 문제 발생 시

- `SteamFSE_Install.log`
- `SteamFSE_Compile.log`

를 확인하세요.

`Diagnose-SteamFSE.ps1`도 포함되어 있습니다.

## 제거

1. Windows 설정에서 FSE 홈 앱을 Xbox 또는 다른 홈 앱으로 먼저 변경
2. `Uninstall-SteamFSE.cmd` 실행

## 비공식 프로젝트

Steam 및 Steam Deck은 Valve Corporation의 상표입니다.
SteamFSE는 Valve, Microsoft, ONEXPLAYER와 제휴하거나 공식 승인을 받은 프로젝트가 아닙니다.
