<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · **Français**

> **Mise à jour de la documentation · 2026-12-13**  
> La présentation et le guide de démarrage sont disponibles en huit langues. L’interface et les fichiers à télécharger restent inchangés.

# SteamFSE

Lance Steam en mode Big Picture au démarrage du mode Xbox de Windows 11.

Windows 11 x64 24H2 (build 26100) ou ultérieur avec le mode Xbox disponible. Connectez-vous une fois à Steam. Le programme modifie le lanceur d’accueil.

> [!WARNING]
> **Vous assumez la responsabilité de l’installation et de l’utilisation du logiciel.** Cet outil est indépendant. Sauvegardez vos données et vos réglages avant de commencer.

**[Télécharger · v0.2.6 ZIP](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.6_PUBLIC.zip)** · [Guide complet · English](README.md)

## Premiers pas

1. Activez le mode développeur de Windows. Décompressez le ZIP dans un nouveau dossier et lancez `Install-SteamFSE.cmd` avec les droits administrateur.
2. Dans Paramètres → Jeux → Mode Xbox, choisissez **Steam FSE** comme application d’accueil et activez le démarrage en mode Xbox.
3. Désactivez le lancement automatique de Steam à l’ouverture de session pour éviter un double lancement. Redémarrez Windows.

## Dépannage

Aucune vidéo n’est fournie. Pour ajouter votre propre MP4, installez FFmpeg et lancez `Set-SplashVideo.cmd`. Si l’écran reste noir après un jeu, attendez 15 secondes, puis lancez `Recover-Steam-Big-Picture.cmd` si nécessaire.

Avant de lancer `Uninstall-SteamFSE.cmd`, rétablissez Xbox ou un autre lanceur comme application d’accueil.

[RELEASE NOTES](RELEASE_NOTES_v0.2.6.md) · [MIT](LICENSE)
