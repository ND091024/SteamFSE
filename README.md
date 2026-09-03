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

SteamFSE was developed and tested by **ND091024**, with development assistance from ChatGPT by OpenAI.

ChatGPT was used to assist with implementation, debugging, documentation, and packaging. Final hardware testing, configuration decisions, and release validation were performed by the project author.

## ⚠️ Disclaimer

SteamFSE is an independent, unofficial community project provided **"as is"**, without warranties of any kind, express or implied.

Use SteamFSE entirely at your own risk.

SteamFSE interacts with Windows configuration related to Developer Mode, AppX package registration, and Windows Gaming Full Screen Experience (FSE / Xbox Mode). Although the project is designed to be reversible, installation, configuration changes, Windows updates, Steam updates, device firmware, drivers, or third-party software may cause unexpected behavior.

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

© 2026 Valve Corporation. Steam and the Steam logo are trademarks and/or registered trademarks of Valve Corporation in the U.S. and/or other countries.

Steam Deck is a trademark of Valve Corporation.

Windows and Xbox are trademarks of Microsoft Corporation.

ONEXPLAYER and ONEXPLAYER product names are trademarks or product names of their respective owners.

All other trademarks are the property of their respective owners.

Please do not contact Valve, Microsoft, or ONEXPLAYER for support regarding SteamFSE. Issues related to SteamFSE should be reported through this GitHub repository.

### Custom Media

SteamFSE does **not** distribute or include Steam Deck startup animations or other copyrighted Valve video content.

The optional `Splash.mp4` feature is provided only so users can supply their own media.

Users are solely responsible for ensuring that they have the necessary rights or permissions to use and distribute any custom images, videos, audio, logos, or other media they add to SteamFSE.
