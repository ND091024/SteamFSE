<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · **Español** · [Português (BR)](README.pt-BR.md) · [Deutsch](README.de.md) · [Français](README.fr.md)

> **Actualización de la documentación · 2026-12-13**  
> La presentación y la guía de inicio ya están disponibles en ocho idiomas. La interfaz y los archivos de descarga siguen igual.

# SteamFSE

Inicia Steam en Big Picture al entrar en el modo Xbox de Windows 11.

Requiere Windows 11 x64 24H2 (compilación 26100) o posterior con modo Xbox disponible. Inicia sesión en Steam al menos una vez. Se cambiará la aplicación de inicio.

> [!WARNING]
> **La instalación y el uso son responsabilidad de quien instala el programa.** Herramienta no oficial. Guarda una copia de tus datos y ajustes antes de empezar.

**[Descargar · v0.2.6 ZIP](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.6_PUBLIC.zip)** · [Guía completa · English](README.md)

## Primeros pasos

1. Activa el modo de desarrollador de Windows, extrae el ZIP en una carpeta nueva y ejecuta `Install-SteamFSE.cmd` con permisos de administrador.
2. En Configuración → Juegos → Modo Xbox, selecciona **Steam FSE** como aplicación de inicio y activa el arranque en modo Xbox.
3. Desactiva el inicio automático de Steam para evitar que se abra dos veces y reinicia Windows.

## Solución de problemas

No se incluyen vídeos. Para añadir un MP4 que tengas derecho a usar, instala FFmpeg y ejecuta `Set-SplashVideo.cmd`. Si la pantalla sigue negra unos 15 segundos después de cerrar un juego, ejecuta `Recover-Steam-Big-Picture.cmd`.

Antes de ejecutar `Uninstall-SteamFSE.cmd`, vuelve a elegir Xbox u otro lanzador como aplicación de inicio.

[RELEASE NOTES](RELEASE_NOTES_v0.2.6.md) · [MIT](LICENSE)
