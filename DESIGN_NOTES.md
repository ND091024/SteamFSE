# SteamFSE v0.2.5 startup design

The launcher registers as a Windows FSE home app. It and its WPF startup cover use named events for startup, visibility, and shutdown. The cover hands off to a stable Steam Big Picture window and exits. The launcher remains only as an activation bridge.

The public installer needs no boot media. With no valid custom frame cache, the cover shows a text status and readiness polling has a 45-second budget. Successful prebuffering signals a live animation, which removes the deadline until Big Picture is stable or the user exits the cover. Home reactivation does not recreate the cover.

Optional media is prepared once by FFmpeg into at most 75 JPEGs at 24000/1001 fps and a matching optional 48 kHz PCM loop. WPF decodes the frames before rendering and advances from a monotonic playback clock. No video file is opened during boot. Playback does not pause or reinitialize at a loop boundary.

The updater guard targets the known Steam updater class. It does not disable Steam updates. WinEvent notification and composition timing are asynchronous, so a brief updater flash remains possible. Manual recovery restores the updater if required.
