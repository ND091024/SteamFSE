## 한국어

- 설치 파일과 앱, 바탕화면 바로가기에 새 아이콘을 적용했습니다.
- 바탕화면의 **SteamFSE**를 누르면 홈 앱 등록을 확인하고 누락 시 복구한 뒤 Xbox 모드 설정을 엽니다. 기본 홈 앱은 설정에서 **Steam FSE**를 선택하세요. 바로가기는 Steam을 실행하지 않습니다.
- Steam 프로세스 핸들을 재사용합니다. 게임 감지 중에는 약 2초마다 상태를 조회하고 포커스가 안정되면 약 5초마다 확인합니다. Steam이나 빅픽처를 닫으면 다시 열지 않습니다.
- 런처의 CPU 구간 평균과 메모리 사용량을 약 1분마다 로컬 로그에 기록합니다. 설치 시 기존 패키지를 교체하기 전에 런처 자체 검사를 실행합니다.

Windows 개발자 모드를 켜고 Steam과 게임을 종료한 뒤 **SteamFSE_Setup_v0.2.10.exe**를 실행하세요. 공개판에는 부팅 영상, 스플래시 이미지와 음원이 없습니다. 사용자 지정 영상은 업데이트 후 다시 적용하세요.

## English

- Added a matching icon to the installer, app and desktop shortcut.
- The **SteamFSE** shortcut checks registration, repairs it if missing and opens Xbox mode settings without starting Steam. Select **Steam FSE** as the home app in Windows.
- Reuses a Steam process handle. Game status is checked about every two seconds during play. Stable focus checks run about every five seconds. Closing Steam or Big Picture keeps it closed.
- Local diagnostics record interval CPU averages and memory about once per minute. Setup runs a launcher self-check before replacing the existing package.

Enable Developer Mode, exit Steam and games, then run **SteamFSE_Setup_v0.2.10.exe**. Public startup is text-only. Reapply any custom clip after upgrading.
