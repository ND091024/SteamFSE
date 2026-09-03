# SteamFSE v0.2.3 PUBLIC

Windows 11 Full Screen Experience(FSE / Xbox 모드)에서 별도의 중간 런처 UI 없이 Steam Big Picture를 홈 화면처럼 직접 실행하기 위한 초경량 런처입니다.

## v0.2.3 핵심 변경

- 시작 스플래시에서 Steam Big Picture로 넘어가는 런타임 전환 개선
- Steam 준비 후 스플래시/미디어 UI 리소스를 완전히 해제
- 시작 이후에는 창이 없는 초경량 FSE 홈 셸 브리지로 동작
- Steam 포그라운드 및 포커스 처리 개선
- FSE / Home 재호출 처리 개선
- Home 재호출 시 시작 영상을 다시 띄우지 않고 Steam Gamepad UI로 직접 복귀
- 백그라운드 모니터링 구조 단순화
- 런타임 로그 추가

## 실기 검증

SteamFSE v0.2.3은 다음 환경에서 실기 테스트를 완료했습니다.

- ONEXPLAYER X2 Mini Pro
- Windows 11 Full Screen Experience / Xbox Mode

확인 항목:

- 부팅 → Steam Big Picture 전환
- 정적/사용자 지정 영상 스플래시
- 컨트롤러 입력
- FSE / Home 버튼
- Steam Gamepad UI 복귀
- 부팅 후 지속 사용

## 공개판의 부팅 영상 정책

이 PUBLIC 패키지에는 Steam Deck 부팅 영상이 포함되어 있지 않습니다.

사용자가 직접 H.264/AAC MP4를 `Splash.mp4`로 넣거나 `Set-SplashVideo.cmd`를 통해 선택할 수 있습니다.

영상이 없으면 기본 `Splash.png`를 사용합니다.

## 설치

1. ZIP 완전 압축 해제
2. Windows 개발자 모드 ON
3. `Install-SteamFSE.cmd` 실행
4. 설정 → 게임 → Xbox 모드 / 전체 화면 환경
5. 홈 앱 → `Steam FSE`
6. 시작할 때 Xbox 모드로 진입 → 켬
7. Steam 자체 Windows 자동 실행 → 끔
8. 재부팅

## 업그레이드

기존 SteamFSE 사용자는 최신 ZIP을 풀고 `Install-SteamFSE.cmd`를 다시 실행하면 됩니다.

## 로그

설치:
- `SteamFSE_Install.log`
- `SteamFSE_Compile.log`

런타임:
- `%LOCALAPPDATA%\SteamFSE\SteamFSE_Runtime.log`

## 면책

SteamFSE는 비공식 커뮤니티 프로젝트이며 보증 없이 "있는 그대로" 제공됩니다.
사용 및 설치에 따른 위험은 사용자에게 있습니다.

Valve, Microsoft, ONEXPLAYER와 제휴·후원·승인·공식 지원 관계가 없습니다.
SteamFSE 관련 문제는 각 제조사 고객지원이 아니라 본 GitHub 저장소를 통해 제보해 주세요.

PUBLIC 패키지에는 Steam Deck 공식 부팅 영상이 포함되지 않습니다.
사용자가 추가하는 `Splash.mp4` 등 미디어의 사용 권한은 사용자 본인이 확인해야 합니다.
