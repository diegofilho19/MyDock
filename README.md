<p align="center">
  <img src="logo.png" alt="MyDock Logo" width="128" />
</p>

# MyDock

Dock estilo macOS feita sob medida em **C# / WPF (.NET nativo do Windows)** — 100% código aberto local, leve e sem dependências externas.

## Recursos
- **Visual translúcido com cantos arredondados** e 3 temas (`Dark`, `Midnight`, `Light`) + ajuste de opacidade.
- **Zoom suave (60 FPS)** ao passar o mouse sobre os ícones, com tooltip flutuante.
- **Apps fixados + aplicativos abertos** separados por divisória e com bolinha indicadora nos apps em execução.
- **Arrastar e soltar (Drag & Drop):** arraste qualquer `.exe` ou atalho `.lnk` para cima da Dock para fixar.
- **Menu de contexto (botão direito):** abrir nova janela, fechar aplicativo, fixar/desafixar, reordenar ícones e abrir Configurações.
- **Auto-Hide opcional** (revela a Dock ao encostar o mouse na borda inferior da tela).
- **Ocultar Barra de Tarefas do Windows (opcional)** — sempre restaurada automaticamente ao sair do MyDock ou pelo ícone da bandeja do sistema.
- **Iniciar com o Windows (opcional)** — desativado por padrão; você ativa se quiser nas Configurações.

## Como executar
Basta abrir o arquivo `MyDock.exe` nesta pasta.

## Como recompilar após editar o código
Execute `build.bat` (usa o compilador nativo `csc.exe` do Windows, sem precisar instalar nada).

## Onde ficam salvas as configurações
`%AppData%\MyDock\config.xml`
