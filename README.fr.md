<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · **Français**

> **v0.2.10 · 2026-12-18**  
> Le raccourci du bureau vérifie et répare l’inscription puis ouvre les paramètres du mode Xbox. Sélectionnez Steam FSE comme application d’accueil.
>
> Steam et Big Picture restent fermés après la fermeture ou un plantage. Quand aucun jeu ne tourne, SteamFSE vérifie régulièrement le focus de la fenêtre Big Picture ouverte en plein écran. Vous pouvez la rouvrir manuellement. Steam démarrera à la prochaine connexion FSE.
>
> L’application prend en charge 8 langues et suit Windows par défaut. Modifiez la langue dans `Language.cmd`, quittez complètement l’application et relancez-la.

# SteamFSE

Lance Steam en mode Big Picture au démarrage du mode Xbox de Windows 11.

Windows 11 x64 24H2 (build 26100) ou ultérieur avec le mode Xbox disponible. Connectez-vous une fois à Steam. Le programme modifie le lanceur d’accueil.

> [!WARNING]
> **Vous assumez la responsabilité de l’installation et de l’utilisation du logiciel.** Cet outil est indépendant. Sauvegardez vos données et vos réglages avant de commencer.

**[Télécharger · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [Guide complet · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## Premiers pas

1. Fermez l’application et les jeux, puis lancez le programme d’installation. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. Dans Paramètres → Jeux → Mode Xbox, choisissez **Steam FSE** comme application d’accueil et activez le démarrage en mode Xbox.
3. Désactivez le lancement automatique de Steam à l’ouverture de session pour éviter un double lancement. Redémarrez Windows.

## Dépannage

Aucune vidéo n’est fournie. Pour ajouter votre propre MP4, installez FFmpeg et lancez `Set-SplashVideo.cmd`. Si l’écran reste noir après un jeu, attendez 15 secondes, puis lancez `Recover-Steam-Big-Picture.cmd` si nécessaire.

Avant de lancer `Uninstall-SteamFSE.cmd`, rétablissez Xbox ou un autre lanceur comme application d’accueil.

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
