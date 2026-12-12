# SteamFSE v0.2.6 startup and recovery

The launcher registers as a Windows FSE home app. It and its WPF startup cover use named events for startup, visibility, and shutdown. The cover hands off to a stable Steam Big Picture window and exits. The resident launcher handles Home activation and checks for game exits.

The public installer needs no boot media. With no valid custom frame cache, the cover shows a text status and readiness polling has a 45-second budget. Successful prebuffering signals a live animation, which removes the deadline until Big Picture is stable or the user exits the cover. Home reactivation does not recreate the cover.

Optional media is prepared once by FFmpeg into at most 75 JPEGs at 24000/1001 fps and a matching optional 48 kHz PCM loop. WPF decodes the frames before rendering and advances from a monotonic playback clock. No video file is opened during boot. Playback does not pause or reinitialize at a loop boundary.

The updater guard targets the known Steam updater class. It does not disable Steam updates. WinEvent notification and composition timing are asynchronous, so a brief updater flash remains possible. Manual recovery restores the updater if required.

The first rendered cover releases Steam startup. The launcher checks for an eligible Steam window every 40 ms. Two consecutive matches are required for a recognized Big Picture title, four for a borderless fallback. Window visibility does not guarantee that Steam has rendered its library. A live animation may still repeat during slow starts.

## Post-game recovery

The launcher checks Steam’s current-user running-app values and can fall back to per-app status. Two idle observations start a bounded recovery attempt. The launcher re-enumerates Steam windows to handle replacements, prioritizes recognized Big Picture titles, and can restore a minimized window.

During recovery only, the foreground check samples 36 screen points on an identified full-screen Big Picture surface. A failed read or a changed target breaks the near-black streak. Six consecutive near-black observations and a final check can trigger one close/open request. The checks do not prove controller responsiveness. A dark but functioning view can trigger the heuristic. Screen values are discarded immediately.

The independent recovery executable uses the same launcher code with a dedicated entry point. It can request a mode restart without waiting for the near-black checks when no running game is detected. Both paths use Steam URI requests. Neither force-terminates Steam or a game.
