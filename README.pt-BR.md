<p align="center">
  <img src="Assets/readme-banner.png" width="100%" alt="SteamFSE">
</p>

[한국어](README_KO.md) · [English](README.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · **Português (BR)** · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.2.10 · 2026-12-18**  
> O atalho da área de trabalho verifica e corrige o registro e abre as configurações do modo Xbox. Selecione Steam FSE como aplicativo inicial.
>
> Steam e Big Picture permanecem fechados após sair ou em caso de falha. Sem jogos em execução, o SteamFSE verifica periodicamente o foco da janela do Big Picture aberta em tela cheia. Você pode reabri-la manualmente. O Steam iniciará no próximo login do FSE.
>
> O app aceita 8 idiomas e usa o idioma do Windows por padrão. Altere em `Language.cmd`, feche o app por completo e abra-o novamente.

# SteamFSE

Abre o Steam no Big Picture ao iniciar o modo Xbox do Windows 11.

Requer Windows 11 x64 24H2 (compilação 26100) ou posterior com modo Xbox disponível. Entre no Steam pelo menos uma vez. O aplicativo inicial será alterado.

> [!WARNING]
> **A instalação e o uso são de responsabilidade de quem instala o programa.** Ferramenta não oficial. Faça backup dos dados e das configurações antes de começar.

**[Baixar · v0.2.10 Setup.exe](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SteamFSE_Setup_v0.2.10.exe)** · [Guia completo · English](README.md) · [SHA-256](https://github.com/ND091024/SteamFSE/releases/download/v0.2.10/SHA256SUMS.txt)

## Primeiros passos

1. Feche o aplicativo e os jogos e execute o instalador. `SteamFSE_Setup_v0.2.10.exe` · Windows Developer Mode **ON** · Tools → `%LOCALAPPDATA%\SteamFSE\Tools`
2. Em Configurações → Jogos → Modo Xbox, escolha **Steam FSE** como aplicativo inicial e ative a inicialização no modo Xbox.
3. Desative a inicialização automática do Steam para evitar que ele abra duas vezes e reinicie o Windows.

## Solução de problemas

O pacote não inclui vídeos. Para adicionar um MP4 que você tenha permissão para usar, instale o FFmpeg e execute `Set-SplashVideo.cmd`. Se a tela continuar preta cerca de 15 segundos após sair do jogo, execute `Recover-Steam-Big-Picture.cmd`.

Antes de executar `Uninstall-SteamFSE.cmd`, selecione o Xbox ou outro aplicativo inicial.

[RELEASE NOTES](RELEASE_NOTES_v0.2.10.md) · [MIT](LICENSE)
