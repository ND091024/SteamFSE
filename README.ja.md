<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · **日本語** · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> デスクトップのショートカットで登録を確認し、必要に応じて修復します。続いて開く Xbox モードの設定で Steam FSE をホームアプリに選択してください。
>
> Steam や Big Picture を終了すると、異常終了時も自動で開き直しません。ゲームを実行していない間は、開いている全画面の Big Picture のフォーカスを定期的に確認します。手動で開くか、次回の FSE サインインで起動できます。
>
> アプリが8言語に対応しました。既定は Windows の表示言語です。`Language.cmd`で変更後、アプリを完全に終了して再起動してください。

# SteamFSE

Windows 11 の Xbox モードから Steam を Big Picture モードで起動します。

Xbox モードが使える Windows 11 x64 24H2（ビルド 26100）以降が必要です。まず Steam に一度ログインしてください。ホームアプリの設定を変更します。

> [!WARNING]
> **インストールと使用はご自身の責任で行ってください。** 非公式ツールです。事前にデータと設定をバックアップしてください。

**[ダウンロード · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [詳細ガイド · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## 導入手順

1. アプリとゲームを終了し、インストーラーを実行してください。 `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. 「設定 → ゲーム → Xbox モード」でホームアプリに **Steam FSE** を選び、Xbox モードでの起動を有効にします。
3. 二重起動を防ぐため、Steam 側の自動起動をオフにして Windows を再起動します。

## トラブル対処

動画は付属しません。使用権のある MP4 を追加するには FFmpeg を導入し、`Set-SplashVideo.cmd` を実行します。ゲーム終了後に黒い画面が続く場合は約15秒待ってから `Recover-Steam-Big-Picture.cmd` を実行します。

削除する前にホームアプリを Xbox などに戻し、`Uninstall-SteamFSE.cmd` を実行します。

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
