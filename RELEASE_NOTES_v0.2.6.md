# SteamFSE v0.2.6

## Startup and Big Picture recovery

- Steam starts alongside the optional boot animation. The launcher can switch to Big Picture during the first loop or skip the startup screen if Big Picture is already open full screen.
- SteamFSE now checks the active game state and restores the Big Picture window after a game exits. Window matching covers English, Korean and mixed-language titles.
- If Big Picture stays black, SteamFSE can request a single mode restart. You can also use `Recover-Steam-Big-Picture.cmd` after the game closes.
- `Collect-SteamFSE-Log.cmd` collects selected startup and recovery events for troubleshooting.

## Upgrade

Extract the [public ZIP](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.6_PUBLIC.zip) into a new folder, run `Install-SteamFSE.cmd`, confirm the FSE home app selection and restart Windows. A previous installation is backed up locally. The public package starts in text-only mode and contains no boot media. To use your own clip, run `Set-SplashVideo.cmd` after upgrading.

See the [setup and recovery guide](https://github.com/ND091024/SteamFSE#returning-to-big-picture) for limitations and manual recovery.
