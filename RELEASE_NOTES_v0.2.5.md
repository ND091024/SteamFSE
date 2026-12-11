## SteamFSE v0.2.5 – Startup Handoff & Optional Splash

- Improved Steam startup-window handling and handoff to a stable Big Picture window.
- The public package starts with a text-only status screen. It does not include any boot video, still splash image, extracted frames, or audio.
- An optional MP4 supplied by the user can be converted with FFmpeg after installation. The prepared animation and audio loop until Big Picture is ready. The animated status label appears after 10 seconds when a custom clip is playing.
- The installer compiles and checks both executables before replacing the existing installation. After startup, SteamFSE keeps only the lightweight FSE home bridge active.

**Upgrade:** Extract the ZIP to a new folder, run `Install-SteamFSE.cmd`, and reapply any custom MP4 you want to keep. See the [README](https://github.com/ND091024/SteamFSE#install-or-upgrade) for setup and recovery.
