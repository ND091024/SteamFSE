# SteamFSE v0.2.3

This release improves the SteamFSE runtime handoff and Full Screen Experience input behavior.

## Changes

- Improved the transition from the startup splash to Steam Big Picture
- Splash UI and media resources are now fully released after Steam becomes ready
- SteamFSE now switches to a lightweight headless home-shell process after startup
- Improved Steam foreground and focus handling
- Improved Full Screen Experience / Home activation behavior
- Home activation now returns directly to Steam Gamepad UI without recreating the startup splash
- Simplified background runtime monitoring
- Added runtime logging for easier troubleshooting

## Tested Hardware

Successfully tested on:

- **ONEXPLAYER X2 Mini Pro**
- Windows 11 Full Screen Experience / Xbox Mode

Boot flow, Steam Big Picture operation, controller input, and hardware Home / FSE button behavior have been verified on the tested device.

## Custom Boot Animation

No Steam Deck startup animation is bundled with this release.

Users can provide their own H.264/AAC MP4 as `Splash.mp4` or use `Set-SplashVideo.cmd` after installation.

If no custom video is installed, SteamFSE automatically uses the included `Splash.png`.

## Upgrade

Existing users can:

1. Download `SteamFSE_v0.2.3_PUBLIC.zip`
2. Extract the package
3. Run `Install-SteamFSE.cmd`

The installer will replace the previous SteamFSE package.

## Acknowledgements

Developed and tested by **ND091024**, with development assistance from ChatGPT by OpenAI.

---

This is an unofficial community project. Use at your own risk. See the repository README for compatibility, liability, trademark, and affiliation disclaimers.
