## SteamFSE v0.2.9

### 한국어

- Steam을 종료하면 SteamFSE가 다시 실행하지 않습니다. 빅픽처만 닫아 데스크톱 모드로 돌아간 경우에도 닫힌 창을 다시 열지 않습니다.
- 게임이 실행 중이지 않을 때 약 3초마다 기존 전체 화면 빅픽처 창의 포커스를 확인합니다. 포커스 이탈이 연속 확인되면 복구를 시도합니다. 절전 복귀 후에도 같은 기준을 적용합니다.
- 게임 종료 후 열려 있는 빅픽처가 6회 연속 검은 화면으로 확인되면 기존처럼 한 번만 모드 복구를 시도합니다.
- 수동 종료와 비정상 종료를 구분하지 않습니다. 다시 사용하려면 Steam에서 빅픽처를 열거나 `%LOCALAPPDATA%\SteamFSE\Tools\Recover-Steam-Big-Picture.cmd`를 실행하세요. 다음 FSE 로그인 시 자동 시작은 유지됩니다.

Windows 개발자 모드를 켜고 Steam과 게임을 종료한 뒤 **SteamFSE_Setup_v0.2.9.exe**를 실행하세요. 공개판은 시작 문구만 표시하며 부팅 영상, 스플래시 이미지, 음원을 포함하지 않습니다. 기존 사용자 지정 영상은 업데이트 후 다시 적용하세요.

### English

- SteamFSE waits after Steam exits, including after a crash. Leaving Big Picture for desktop mode keeps it closed. Secondary Home activations no longer reopen it.
- While no game is running, the launcher checks focus on the existing full-screen Big Picture window about every three seconds. A persistent focus loss can trigger a foreground request, including after resume.
- The existing one-time mode reset remains available after a game exits if the active Big Picture window stays black for six checks.
- Start Big Picture yourself or run `%LOCALAPPDATA%\SteamFSE\Tools\Recover-Steam-Big-Picture.cmd`. The next FSE sign-in still starts Steam as usual.

Enable Windows Developer Mode, exit Steam and games, then run **SteamFSE_Setup_v0.2.9.exe**. The public installer uses text-only startup and contains no boot video, splash artwork or audio. Reapply any custom clip after upgrading.
