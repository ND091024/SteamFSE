<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · **日本語** · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.7 · 2026-12-13**  
> アプリが8言語に対応しました。既定は Windows の表示言語です。`Language.cmd`で変更後、アプリを完全に終了して再起動してください。

# SteamFSE

Windows 11 の Xbox モードから Steam を Big Picture モードで起動します。

Xbox モードが使える Windows 11 x64 24H2（ビルド 26100）以降が必要です。まず Steam に一度ログインしてください。ホームアプリの設定を変更します。

> [!WARNING]
> **インストールと使用はご自身の責任で行ってください。** 非公式ツールです。事前にデータと設定をバックアップしてください。

**[ダウンロード · v0.2.7 ZIP](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.7_PUBLIC.zip)** · [詳細ガイド · English](README.md)

## 導入手順

1. Windows の開発者モードを有効にし、ZIP を新しいフォルダーに展開して `Install-SteamFSE.cmd` を管理者権限で実行します。
2. 「設定 → ゲーム → Xbox モード」でホームアプリに **Steam FSE** を選び、Xbox モードでの起動を有効にします。
3. 二重起動を防ぐため、Steam 側の自動起動をオフにして Windows を再起動します。

## トラブル対処

動画は付属しません。使用権のある MP4 を追加するには FFmpeg を導入し、`Set-SplashVideo.cmd` を実行します。ゲーム終了後に黒い画面が続く場合は約15秒待ってから `Recover-Steam-Big-Picture.cmd` を実行します。

削除する前にホームアプリを Xbox などに戻し、`Uninstall-SteamFSE.cmd` を実行します。

[RELEASE NOTES](RELEASE_NOTES_v0.2.7.md) · [MIT](LICENSE)
