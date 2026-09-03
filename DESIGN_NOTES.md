# SteamFSE v0.2.3

Stable runtime architecture validated on ONEXPLAYER X2 Mini Pro.

Runtime handoff:
- cold-boot splash exists only during Steam startup
- detect Steam window
- fade splash
- stop and close MediaElement
- detach media handlers
- close WPF window
- shut down WPF Application/dispatcher
- foreground Steam after UI cleanup
- continue only in a headless EventWaitHandle/polling loop
- secondary FSE/Home activation => request Steam Gamepad UI + foreground only
- no WPF/media recreation during the session
- runtime log available under `%LOCALAPPDATA%\SteamFSE`
