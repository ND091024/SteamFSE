<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · **Deutsch** · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> Die Desktopverknüpfung prüft und repariert die Registrierung und öffnet die Xbox-Modus-Einstellungen. Dort Steam FSE als Start-App auswählen.
>
> Steam und Big Picture bleiben nach dem Beenden oder einem Absturz geschlossen. Läuft kein Spiel, prüft SteamFSE regelmäßig den Fokus des geöffneten Big-Picture-Vollbildfensters. Manuell öffnen oder bei der nächsten FSE-Anmeldung automatisch starten lassen.
>
> Die App unterstützt 8 Sprachen und übernimmt standardmäßig die Windows-Sprache. In `Language.cmd` ändern, die App vollständig beenden und neu öffnen.

# SteamFSE

Startet Steam beim Aufrufen des Xbox-Modus von Windows 11 direkt im Big-Picture-Modus.

Voraussetzung ist Windows 11 x64 ab 24H2 (Build 26100) mit verfügbarem Xbox-Modus. Melden Sie sich mindestens einmal bei Steam an. Die Start-App wird geändert.

> [!WARNING]
> **Installation und Nutzung erfolgen auf eigene Verantwortung.** Inoffizielles Hilfsprogramm. Sichern Sie zuerst Ihre Daten und Einstellungen.

**[Download · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [Ausführliche Anleitung · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## Einrichtung

1. App und Spiele schließen und das Installationsprogramm starten. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. Wählen Sie unter Einstellungen → Spielen → Xbox-Modus **Steam FSE** als Start-App und aktivieren Sie den Start im Xbox-Modus.
3. Schalten Sie den Autostart in Steam aus, um einen doppelten Start zu vermeiden. Starten Sie Windows neu.

## Fehlerbehebung

Ein Video ist nicht enthalten. Für eine eigene MP4 mit entsprechenden Nutzungsrechten installieren Sie FFmpeg und starten `Set-SplashVideo.cmd`. Bleibt der Bildschirm nach Spielende etwa 15 Sekunden schwarz, starten Sie `Recover-Steam-Big-Picture.cmd`.

Wählen Sie vor dem Ausführen von `Uninstall-SteamFSE.cmd` wieder Xbox oder eine andere Start-App aus.

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
