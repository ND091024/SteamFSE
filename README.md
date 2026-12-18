<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · **English** · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> The new SteamFSE desktop shortcut checks and repairs registration, then opens Xbox mode settings. Select Steam FSE as your home app there. Stable focus checks now run about every five seconds.
>
> Steam and Big Picture stay closed after you exit, including after a crash. While no game is running, SteamFSE periodically checks focus on the existing full-screen Big Picture window. Reopen Big Picture manually or use `Tools\Recover-Steam-Big-Picture.cmd`. The next FSE sign-in starts Steam as usual.
>
> The app now supports 8 languages. It follows Windows by default. Change the language in `Language.cmd`, then exit fully and reopen.

# SteamFSE

A lightweight Windows 11 Full Screen Experience (FSE / Xbox Mode) home launcher that starts Steam in Big Picture and then stays out of the way.

**v0.2.10** · [Download the public Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt) · [Release notes](RELEASE_NOTES_v0.2.10.md)

> [!WARNING]
> **You are responsible for installing and using this software.** This is an unofficial utility. Back up your data and settings first.

## What's new

- Steam can start as soon as the startup screen appears. A custom animation can hand off to Big Picture mid-loop. If Big Picture is already open full screen, SteamFSE skips the startup screen.
- After a game exits, SteamFSE looks for the current Big Picture window and restores focus. It recognizes mixed-language titles such as `Steam Big Picture 모드`.
- If the active Big Picture window stays black, SteamFSE can request one exit and re-entry into Big Picture. It does not force-quit Steam or the game.
- The default startup screen shows text only. You can add your own MP4 after installation. SteamFSE uses no global keyboard or controller input hooks.

## Requirements

- x64 Windows 11, build 26100 (24H2) or later, with Xbox Mode / Full Screen Experience available on the device.
- Steam installed and signed in at least once.
- Windows Developer Mode enabled for installation.

Earlier builds were tested on the ONEXPLAYER X2 Mini Pro. Results can vary across devices and Windows builds.

## Install or upgrade

1. Windows Developer Mode → ON
2. Exit the app and games and run the installer. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
3. In **Settings → Gaming → Xbox Mode / Full Screen Experience**, select **Steam FSE** as the home app and enable startup into Xbox Mode.
4. To avoid a parallel Steam launch, turn off **Run Steam when my computer starts** in Steam settings. Restart Windows.

The installer compiles and checks `Launcher.exe` and `BootSplash.exe` locally before replacing the existing package. On upgrade, the installer moves the previous installation, including any cached media, to a separate `%LOCALAPPDATA%\SteamFSE.Backup.*` folder and attempts to restore it if registration fails. The new installation starts in text-only mode. If you use a custom clip, apply it again after installing.

## Optional custom boot animation

1. Install FFmpeg separately and confirm `ffmpeg -version` works from Command Prompt.
2. After installing SteamFSE, run `Set-SplashVideo.cmd` and choose an MP4 you have permission to use.
3. Restart Windows. The first ~3.13 seconds are converted once to up to 75 frames at 23.976 fps, with loop audio if available. A shorter clip is not padded with still frames. FFmpeg is not needed during startup.

The custom clip loops while Steam starts. If startup takes at least 10 seconds, an animated **Starting Steam…** label is shown over the animation. Without a custom clip, the label is shown from the start and the status cover releases after about 45 seconds if Big Picture does not appear.

Use `Remove-SplashVideo.cmd` to return to text-only startup.

## Returning to Big Picture

If Big Picture stays black after a game exits, allow about 15 seconds for automatic recovery. During recovery, SteamFSE checks 36 screen points only when it identifies a foreground, full-screen Big Picture window. It discards the colors immediately and saves no screenshots. Six consecutive near-black checks can trigger a single mode restart after another game-state check. A very dark screen may be misidentified, and Steam may ignore the request.

- **Manual recovery** — After the game closes, run `Recover-Steam-Big-Picture.cmd`. You can also assign `%LOCALAPPDATA%\SteamFSE\Recover-Steam-Big-Picture.exe` to a handheld shortcut. This tool can reopen Big Picture even if the screen is visible.
- **Troubleshooting** — Run `Collect-SteamFSE-Log.cmd` and review `SteamFSE_Log.txt` before sharing it. It may contain timestamps, Steam app IDs and window handles.

## Startup recovery and uninstall

- To reveal a Steam startup/update window, press **Esc** while the cover has focus or run `Show-Steam-Startup.cmd`.
- Use `Diagnose-SteamFSE.ps1` to collect diagnostics. Installation logs are written to %LOCALAPPDATA%. Runtime logs are under `%LOCALAPPDATA%\SteamFSE`.
- Before uninstalling, change the Xbox Mode/FSE home app back to Xbox or another launcher, then run `Uninstall-SteamFSE.cmd`. Backup folders remain until you remove them manually.

## License

SteamFSE is released under the **MIT License**.

See `LICENSE` for details.

## Acknowledgements

SteamFSE was developed and tested by **ND091024**, with development assistance from ChatGPT by OpenAI.

ChatGPT was used to assist with implementation, debugging, documentation, and packaging. Hardware testing of earlier builds and configuration decisions were performed by the project author.

## Disclaimer

SteamFSE is an independent, unofficial community project provided **"as is"**, without warranties of any kind, express or implied.

Use SteamFSE entirely at your own risk.

SteamFSE interacts with Windows configuration related to Developer Mode, AppX package registration, and Windows Gaming Full Screen Experience (FSE / Xbox Mode). Installation, configuration changes, Windows updates, Steam updates, device firmware, drivers, or third-party software may cause unexpected behavior.

Possible issues may include, but are not limited to:

- Steam or Full Screen Experience failing to start as expected
- Login, startup, or home-app configuration issues
- Application crashes or loss of application settings
- Compatibility problems after Windows, Steam, firmware, or driver updates
- Other unintended system or software behavior

Users should understand the installation and recovery procedures before installing SteamFSE and are encouraged to maintain appropriate backups or system recovery options.

Compatibility is **not guaranteed on every Windows device**. The project has been personally tested on the **ONEXPLAYER X2 Mini Pro**, but successful operation on other devices, Windows builds, or future software versions cannot be guaranteed.

To the maximum extent permitted by applicable law, the project author and contributors shall not be liable for any direct, indirect, incidental, special, consequential, or other damages arising from the use of, inability to use, installation of, or modification of SteamFSE, including but not limited to loss of data, loss of settings, system downtime, or software/device malfunction.

### Trademarks and Affiliation

SteamFSE is **not affiliated with, sponsored by, endorsed by, authorized by, or supported by Valve Corporation, Microsoft Corporation, or ONEXPLAYER**.

References to Steam, Windows, Xbox, ONEXPLAYER, and specific hardware models are used solely to describe software compatibility, functionality, or tested hardware.

Steam and the Steam logo are trademarks and/or registered trademarks of Valve Corporation in the U.S. and/or other countries.

Steam Deck is a trademark of Valve Corporation.

Windows and Xbox are trademarks of Microsoft Corporation.

ONEXPLAYER and ONEXPLAYER product names are trademarks or product names of their respective owners.

All other trademarks are the property of their respective owners.

Please do not contact Valve, Microsoft, or ONEXPLAYER for support regarding SteamFSE. Issues related to SteamFSE should be reported through this GitHub repository.

### Custom Media

SteamFSE does **not** distribute or include Steam Deck startup animations or other copyrighted Valve video content.

No boot video, still splash image, extracted animation frames, or boot audio is included. The optional custom media feature is for media supplied by the user.

Users are solely responsible for ensuring that they have the necessary rights or permissions to use and distribute any custom images, videos, audio, logos, or other media they add to SteamFSE.
