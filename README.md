# SteamFSE

A minimal Windows 11 Full Screen Experience (FSE / Xbox mode) home launcher that opens Steam directly in Big Picture / Gamepad UI.

## What it does

Visible flow:

`Windows login → FSE → splash → Steam Big Picture`

SteamFSE stays alive as a tiny background home-shell bridge after Steam appears, so Windows FSE still has a valid home app.

## Tested

The v0.2.1 launcher path was tested successfully on an ONEXPLAYER X2 Mini Pro.  
v0.2.2 keeps the same launcher behavior and changes only public distribution of the splash video.

## No copyrighted boot video bundled

This public package does **not** include a Steam Deck startup video.

Without a custom video:

`FSE → Splash.png → Steam`

With your own video:

`FSE → Splash.mp4 → Steam`

## Install

1. Extract the ZIP fully.
2. Enable Windows Developer Mode.
3. Run `Install-SteamFSE.cmd`.
4. Open Windows Settings → Gaming → Xbox mode / Full screen experience.
5. Choose `Steam FSE` as the home app.
6. Enable entering Xbox mode at startup.
7. Disable Steam's own "Run Steam when my computer starts" option.
8. Reboot.

## Custom boot video

### Before installing

Place your own MP4 next to the installer and rename it exactly:

`Splash.mp4`

Then run `Install-SteamFSE.cmd`.

### After installing

Run:

`Set-SplashVideo.cmd`

and choose your MP4.

To go back to the static image, run:

`Remove-SplashVideo.cmd`

Recommended format: H.264 video + AAC audio in an MP4 container.

The video loops while Steam loads. When a large Steam window is detected, SteamFSE brings it forward and fades the splash out in about 320 ms.

## Fallback

If no `Splash.mp4` exists, or media playback fails, SteamFSE automatically falls back to the included `Splash.png`.

## Troubleshooting

Installer logs:

- `SteamFSE_Install.log`
- `SteamFSE_Compile.log`

A `Diagnose-SteamFSE.ps1` helper is also included.

## Acknowledgements

SteamFSE was developed and tested by **playhooon**, with development assistance from ChatGPT by OpenAI.

ChatGPT was used to assist with implementation, debugging, documentation, and packaging. Final hardware testing, configuration decisions, and release validation were performed by the project author.

## Disclaimer

Steam and Steam Deck are trademarks of Valve Corporation.  
This project is not affiliated with or endorsed by Valve, Microsoft, or ONEXPLAYER.
