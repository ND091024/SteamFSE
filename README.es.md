<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · **Español** · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> El acceso directo del escritorio comprueba y repara el registro y abre la configuración del modo Xbox. Elige Steam FSE como aplicación de inicio.
>
> Steam y Big Picture permanecen cerrados tras salir o si se produce un fallo. Sin juegos en ejecución, se comprueba periódicamente el foco de la ventana de Big Picture abierta a pantalla completa. Puedes volver a abrirla manualmente. Steam se iniciará en el próximo inicio de sesión de FSE.
>
> La aplicación admite 8 idiomas y usa el de Windows por defecto. Cámbielo en `Language.cmd`, cierre la aplicación por completo y vuelva a abrirla.

# SteamFSE

Inicia Steam en Big Picture al entrar en el modo Xbox de Windows 11.

Requiere Windows 11 x64 24H2 (compilación 26100) o posterior con modo Xbox disponible. Inicia sesión en Steam al menos una vez. Se cambiará la aplicación de inicio.

> [!WARNING]
> **La instalación y el uso son responsabilidad de quien instala el programa.** Herramienta no oficial. Guarda una copia de tus datos y ajustes antes de empezar.

**[Descargar · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [Guía completa · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## Primeros pasos

1. Cierra la aplicación y los juegos y ejecuta el instalador. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. En Configuración → Juegos → Modo Xbox, selecciona **Steam FSE** como aplicación de inicio y activa el arranque en modo Xbox.
3. Desactiva el inicio automático de Steam para evitar que se abra dos veces y reinicia Windows.

## Solución de problemas

No se incluyen vídeos. Para añadir un MP4 que tengas derecho a usar, instala FFmpeg y ejecuta `Set-SplashVideo.cmd`. Si la pantalla sigue negra unos 15 segundos después de cerrar un juego, ejecuta `Recover-Steam-Big-Picture.cmd`.

Antes de ejecutar `Uninstall-SteamFSE.cmd`, vuelve a elegir Xbox u otro lanzador como aplicación de inicio.

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
