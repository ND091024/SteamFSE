<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · **简体中文** · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> 桌面快捷方式会检查并修复注册，然后打开 Xbox 模式设置。请选择 Steam FSE 作为主页应用。
>
> 关闭 Steam 或大屏幕模式后不会自动重启，意外退出时也一样。没有游戏运行时，定期检查已打开的全屏大屏幕窗口的焦点。可手动重新打开，下次登录 FSE 时仍会自动启动。
>
> 应用现支持 8 种语言，默认跟随 Windows 显示语言。在`Language.cmd`中更改后，请完全退出并重新打开应用。

# SteamFSE

在 Windows 11 的 Xbox 模式下直接启动 Steam 大屏幕模式。

需要支持 Xbox 模式的 Windows 11 x64 24H2（内部版本 26100）或更高版本。请先登录一次 Steam。此操作会更改主页应用。

> [!WARNING]
> **安装和使用本软件的责任由安装者本人承担。** 这是非官方工具。请先备份数据和设置。

**[下载 · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [详细指南 · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## 快速入门

1. 退出应用和游戏，然后运行安装程序。 `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. 进入“设置 → 游戏 → Xbox 模式”，将主页应用设为 **Steam FSE**，并启用开机进入 Xbox 模式。
3. 关闭 Steam 自身的开机启动选项以避免重复启动，然后重启 Windows。

## 故障处理

安装包不含视频。如需使用有权使用的 MP4，请安装 FFmpeg 并运行 `Set-SplashVideo.cmd`。退出游戏后若仍黑屏，等待约 15 秒，再运行 `Recover-Steam-Big-Picture.cmd`。

卸载前先将主页应用切回 Xbox 或其他启动器，再运行 `Uninstall-SteamFSE.cmd`。

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
