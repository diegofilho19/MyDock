<p align="center">
  <img src="logo.png" alt="MyDock Logo" width="128" />
</p>

<h1 align="center">MyDock</h1>

<p align="center">
  Dock e Barra Superior estilo macOS feitas sob medida para <b>Windows 11</b> em C# / WPF (.NET nativo) — leve, 100% open-source e sem dependências externas.
</p>

---

## Recursos

### Dock Inferior
- **Visual translúcido** com 5 temas (`Escuro`, `Meia-noite`, `Claro`, **`Liquid Glass Escuro`** e **`Liquid Glass Claro`**) e **opacidade independente (0% a 100%)**.
- **Zoom suave (60 FPS)** ao passar o mouse sobre os ícones.
- **Pré-visualização ao vivo das janelas (DWM)** ao passar o mouse sobre apps abertos, com suporte a múltiplas janelas e botão `✕` para fechar cada uma.
- **Apps fixados + aplicativos abertos** separados por divisória e com indicador de execução.
- **Arrastar e soltar (Drag & Drop):** arraste qualquer `.exe` ou atalho `.lnk` direto para a Dock para fixar.
- **Responsiva a qualquer resolução e DPI**, com opção de **Auto-Hide** e **ocultamento automático em tela cheia**.

### Barra Superior (Top Bar)
- **Reserva espaço real no topo (AppBar)** para não cobrir botões de janelas maximizadas, com **opacidade independente (0% a 100%)**.
- **Relógio centralizado** (com opção de segundos) e popup de **Calendário** ao clicar.
- **Central de Controle** no canto superior direito com animações suaves:
  - **Wi-Fi** (ligar/desligar rádio, varredura completa via `wlanapi.dll`, conexão em redes salvas ou novas com senha).
  - **Bluetooth** (ligar/desligar rádio, dispositivos Clássicos + BLE, varredura de próximos e **porcentagem de bateria dos dispositivos conectados**).
  - **Brilho da tela** (slider + ajuste pelo scroll do mouse).
  - **Som** (slider + scroll do mouse + troca de dispositivo de saída + **Mixer de volume por aplicativo**).
  - **Preview de Mídia** nativo (capa, título, artista/app e controles Anterior / Play-Pause / Próxima).
  - **Bateria** detalhada e **Opções de Energia (`⏻`)** (Bloquear, Suspender, Hibernar, Sair da conta, Reiniciar e Desligar).
  - **Notificações do Windows** em card separado logo abaixo, com clique para abrir/focar o app e botão para dispensar/limpar.
- **Monitor do Sistema (`CPU · RAM`):** clique para ver CPU, RAM, GPU (com uso, VRAM e temperatura via `nvidia-smi`) e SSD/discos ao vivo.
- **Bandeja de apps ocultos (`⌄`)** e **menu estilizado com botão direito em toda a barra**.
- **Suporte a múltiplos monitores:** escolha nas Configurações em qual monitor exibir a Dock e a Barra Superior.
- **Alt+Tab customizado estilo macOS:** pílula translúcida centralizada com ícones em destaque, nome do app, **miniatura ao vivo (DWM)** acima e atalho `Del` para fechar janelas.
- **Launchpad / Spotlight:** `Ctrl+Alt+Espaço` (ou `Ctrl+Shift+Espaço` se a primeira combinação estiver ocupada) abre de qualquer lugar uma grade com busca de aplicativos instalados, arquivos recentes e ações rápidas (Configurações do Windows, Gerenciador de Tarefas e Explorador); expressões como `12*8` mostram o resultado — Enter ou clique copia para a área de transferência. Também abre pelo menu da Dock/Barra Superior; clique direito em um app para fixá-lo na Dock. A grade é paginada, usa o tema atual (incluindo Liquid Glass) e o atalho pode ser desativado nas Configurações.

---

## Download

Baixe a versão mais recente na aba **[Releases](https://github.com/diegofilho19/MyDock/releases)**:
- **`MyDock-Setup-vX.X.X.exe`** — Instalador para Windows (não precisa de administrador, cria atalhos e desinstalador).
- **`MyDock-Portable-vX.X.X.zip`** — Versão portátil (extraia e execute `MyDock.exe`).

> Todos os binários das Releases são compilados automaticamente via **GitHub Actions** a partir deste repositório, acompanhados do arquivo `SHA256SUMS.txt`.

---

## Como compilar do código-fonte

Não é necessário instalar Visual Studio nem SDK externo — o projeto usa o compilador nativo do `.NET Framework 4.8` presente no Windows 10/11:

```bat
git clone https://github.com/diegofilho19/MyDock.git
cd MyDock
build.bat
```

O executável `MyDock.exe` será gerado na raiz da pasta.

## Configurações
As preferências do usuário são salvas em `%AppData%\MyDock\config.xml`. A janela de configurações acompanha o tema escolhido (claro, escuro ou Liquid Glass) e inclui uma seção **Apps fixados na Dock** para reordenar e remover ícones sem precisar do menu de contexto.

## Licença
Distribuído sob a licença [MIT](LICENSE).
