<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · **Português (BR)** · [Deutsch](README.de.md) · [Français](README.fr.md)

> **Atualização da documentação · 2026-12-13**  
> A apresentação e o guia de início estão disponíveis em oito idiomas. A interface e os arquivos para download continuam iguais.

# SteamFSE

Abre o Steam no Big Picture ao iniciar o modo Xbox do Windows 11.

Requer Windows 11 x64 24H2 (compilação 26100) ou posterior com modo Xbox disponível. Entre no Steam pelo menos uma vez. O aplicativo inicial será alterado.

> [!WARNING]
> **A instalação e o uso são de responsabilidade de quem instala o programa.** Ferramenta não oficial. Faça backup dos dados e das configurações antes de começar.

**[Baixar · v0.2.6 ZIP](https://github.com/ND091024/SteamFSE/raw/refs/heads/main/downloads/SteamFSE_v0.2.6_PUBLIC.zip)** · [Guia completo · English](README.md)

## Primeiros passos

1. Ative o modo de desenvolvedor do Windows, extraia o ZIP em uma pasta nova e execute `Install-SteamFSE.cmd` como administrador.
2. Em Configurações → Jogos → Modo Xbox, escolha **Steam FSE** como aplicativo inicial e ative a inicialização no modo Xbox.
3. Desative a inicialização automática do Steam para evitar que ele abra duas vezes e reinicie o Windows.

## Solução de problemas

O pacote não inclui vídeos. Para adicionar um MP4 que você tenha permissão para usar, instale o FFmpeg e execute `Set-SplashVideo.cmd`. Se a tela continuar preta cerca de 15 segundos após sair do jogo, execute `Recover-Steam-Big-Picture.cmd`.

Antes de executar `Uninstall-SteamFSE.cmd`, selecione o Xbox ou outro aplicativo inicial.

[RELEASE NOTES](RELEASE_NOTES_v0.2.6.md) · [MIT](LICENSE)
