# Changelog

## 1.0.6 - 2026-12-18

- **Frame Generation volta ao XeSS FG pedido no `settings.ini`**: a 1.0.5 forçava `LARP_FRAME_GENERATOR=fsr`
  quando `frame_generator = xess`; agora o launcher preserva o XeSS FG quando `core\xess` tem
  `libxess_fg.dll` + `libxell.dll` (o gerador recomendado em AMD, que evita o rastro/borrão do FSR FG em
  movimento) e exporta `LARP_FRAME_GENERATOR=xess`. Fallbacks: `xess` sem os arquivos → FSR FG; `fsr` sem as
  DLLs de FG → XeSS FG; `dlss` sem NGX → XeSS FG (ou FSR FG se o XeSS FG faltar); gerador padrão deixa o
  layer escolher (Auto = XeSS FG em AMD). `settings.ini` nunca é alterado pelo `BuildEnv`; avisos só
  aparecem no log quando há fallback.
- **Fluidez em movimento**: `LARP_FG_PAUSE_SPEED=0` continua exportado para o FSR FG não pausar quando a
  câmera passa de 10 m/s (~36 km/h — no boot de 19:46 o log mostrou `paused 31% → 100%` e pictures/s
  caindo de 58,6 para 34,7/39,5/2,5), mantendo `LARP_FRAME_RATE=60` e `LARP_EVEN_PACING=0`.
- Mesma regra em `scripts\run-rdna-pre3.ps1` (detecta `libxess_fg.dll`/`libxell.dll` e só avisa/fallback
  quando falta). Harness atualizado: **135 PASS, 0 FAIL** cobrindo XeSS FG preservado no boot/estado final e
  fallbacks `dlss → xess → fsr`; `settings.ini` e `vybora-launcher.ini` reais permanecem intactos
  (SHA-256 conferido). Preview do launcher regenerado em `assets\preview-launcher.png`.

## 1.0.5 - 2026-12-18

- **Upscale ON/OFF com efeito gráfico real e fallback seguro**: o `settings.ini` real pedia
  `upscaler = xess`, mas `core\xess` só trazia `libxess_fg.dll`/`libxell.dll` (sem `libxess.dll`) e não há
  NGX; o layer caía silenciosamente no upscaler próprio do título, deixando ON e OFF visualmente iguais.
  O launcher agora confere os arquivos reais do `core` (`core\fsr`, `core\xess\libxess.dll`/`LARP_XESS_PATH`,
  NGX `_nvngx.dll`/`nvngx.dll`), avisa no hint e no log, faz fallback para FSR (`upscaler = fsr` em
  `settings.ini`) ao selecionar/ativar um upscaler indisponível e exporta `LARP_UPSCALER` efetivo no boot
  (`off` desligado; FSR no fallback mesmo antes de regravar `settings.ini`). Sem FSR, a seleção é revertida
  sem gravar valor quebrado.
- **EXIBIÇÃO sempre disponível no launcher**: com upscale desligado só a seção **RENDER** é ocultada;
  **EXIBIÇÃO** (resolução e modo de exibição) permanece visível e editável. `Resolution` continua indo para
  `vybora-launcher.ini` e é aplicada de fato via `LARP_RESOLUTION`/`STIVENLVDK_RESOLUTION` no próximo
  início/reinício do jogo; `display_mode` segue para `settings.ini`.
- **Fluidez preservada (FG por FSR em vez de XeSS)**: o boot com `frame_generation = 2x` +
  `frame_generator = xess` (XeSS FG/Intel XeLL) apresentava quedas de ~58 para 15–19 presents/s com
  `hitch` de 65–262 ms no log de frametimes. Quando a geração de quadros está ligada e o FSR FG 3.1.6 está
  disponível em `core\fsr`, o launcher exporta `LARP_FRAME_GENERATOR=fsr` e mantém
  `LARP_FRAME_GENERATION` do `settings.ini` (`2x`/`3x`/`4x`), com aviso no log e sem alterar
  `settings.ini`; `LARP_FRAME_RATE=60` e `LARP_EVEN_PACING=0` seguem iguais. O mesmo ajuste foi levado ao
  `scripts\run-rdna-pre3.ps1`.
- Harness ampliado (127 PASS, 0 FAIL) cobrindo disponibilidade real, fallback FSR, reversão sem fallback,
  EXIBIÇÃO visível com OFF, resolução aplicada via `BuildEnv` e troca `LARP_FRAME_GENERATOR=fsr`;
  `settings.ini` e `vybora-launcher.ini` reais permanecem intactos (SHA-256 conferido).

## 1.0.4 - 2026-12-18

- **Launcher Vybora: presets ampliados (20 opções), ajuste manual, upscale e aplicação imediata**:
  quatro presets (`BAIXO`, `MÉDIO`, `ALTO`, `FULL`) gravam na hora em `settings.ini` 20 opções:
  `texture_detail`, `texture_streaming_quality`, SSS, cabelo, pelagem, sombras (sol/locais),
  iluminação, GI, reflexos, espelhos, volumétricos, água, partículas, árvores, POM, `draw_scale`,
  `grass_lod`, `crowd_density` e `traffic_density` (qualidade `low`/`medium`/`high`/`ultra`; desenho
  50/70/100/125%; grama 0.5/1/1.5/2; densidades 50/75/100/125%). O botão `MANUAL` abre as 20 opções
  para combinar níveis diferentes por item (ex.: SSS `high`, sombras `low`, textura `full`), salva cada
  seleção na hora e marca `Personalizado` quando a mistura não coincide com nenhum preset.
- **Toggle de upscale `ATIVAR`/`DESATIVAR` no launcher**: ativado abre as seções **RENDER** (upscaler,
  qualidade e nitidez) e **EXIBIÇÃO** (resolução e modo de exibição); desativado grava `upscaler = off` e
  oculta as seções. Combos escuros próprios; resolução gravada em `vybora-launcher.ini` e demais opções em
  `settings.ini`.
- **Botão dinâmico e bloqueio durante o jogo**: `JOGAR` vira `APLICAR E JOGAR` quando há alterações na sessão;
  durante a execução mostra `JOGO EM EXECUÇÃO` e desabilita presets/upscale.
- **Banner de pipelines no padrão Vybora**: o launcher exporta `LARP_OVERLAY_THEME` com a paleta Vybora
  (fundo escuro, borda roxa, destaque rosa) para os overlays nativos do layer, incluindo o banner
  "Compiling pipelines X / Y". O parser do `vybora-launcher.ini` não trunca mais valores com `;`/`#`.
- **Ray tracing e VRAM**: `LARP_RT` volta a `hardware` como padrão do launcher/F10 (o perfil estava com RT
  desligado); o perfil usa `StreamBudget=2000` e `Resolution=1920x1080` para caber
  no orçamento de VRAM com RT, `LARP_ALIAS_OVERLAP_LIMIT=1` e `LARP_KEPT_MIPS_MB=0`.
- **Marca renomeada de Pre3 para Vybora**: executáveis agora são `Vybora.exe` (launcher portátil com ícone),
  `VyboraOverlay.exe` (overlay F9/F10) e `VyboraHook.dll` (hook em `core\mods`). Eventos internos passaram a
  `Local\VyboraOverlayAlive`, `Local\VyboraMenuOpen` e `Local\VyboraOverlayInstance`; configuração local em
  `%LOCALAPPDATA%\Vybora\vybora-setup.ini`.
- **Interface**: janela/launcher "Vybora", painel F9 "VYBORA", menu F10 com selo de versão e textos "padrão do
  Vybora"; removidos os rótulos "Pre3"/"PRE3" visíveis. Fallback `Vybora.cmd` renomeado.
- **Atalho na área de trabalho**: `Bench Clone Pre3` substituído por `Vybora` apontando direto para o
  `Vybora.exe` portátil, com os caminhos já configurados (sem instalador/PowerShell visível).
- Configuração local pronta em `%LOCALAPPDATA%\Vybora\vybora-setup.ini` e hook novo `VyboraHook.dll` instalado
  no clone (o hook legado `VyboraPre3Hook.dll` é removido automaticamente).

## 1.0.3 — 2026-12-18

- **`Vybora.exe` portátil (sem instalação)**: GUI WinForms com a identidade Vybora (paleta escura,
  logo, campos de pasta com `PROCURAR`, validação em tempo real, botão JOGAR, painel de registro e link para
  logs). Duplo clique, escolha a pasta do GTA VI (e do clone Pre3, se não for detectado ao lado do projeto) e
  clique em JOGAR; os caminhos ficam salvos em `%LOCALAPPDATA%\Vybora\vybora-setup.ini`.
- O `.exe` portátil executa o mesmo fluxo do launcher de script sem depender de PowerShell/cmd: instala ou
  atualiza o hook em `core\mods`, monta todo o ambiente `LARP_*`/`VYBORA_*`, lê `settings.ini` e
  `vybora-launcher.ini` (`Resolution`, `StreamBudget`, `LARP_*`) a cada iteração, inicia overlay + jogo e
  reinicia automaticamente via `vybora-restart.flag`. Fecha o jogo/overlay com confirmação se fechar a janela
  durante a execução.
- `scripts\build.ps1` compila o launcher GUI junto com overlay/hook e copia o `.exe` para a raiz do projeto;
  workflow publica `Vybora.exe` também. README e preview atualizados; `Vybora.cmd` / script
  PowerShell continuam como alternativa de linha de comando.

## 1.0.2 — 2026-12-18

- **Launcher portátil**: `scripts\run-rdna-pre3.ps1` agora aceita `-Pre3Root`, `-GameDir`, `-TitleExe`,
  `-CacheDir`, `-ResultsDir`, `-Profile`, `-SetupOnly` e `-NoPrompt`; detecta o clone `Vybora` ao lado
  do projeto; pergunta as pastas que faltarem na primeira execução e salva tudo em `vybora-setup.ini`
  (ignorado no Git). Sem caminhos fixos de máquina.
- **`Vybora.cmd`** na raiz: duplo clique para baixar, executar e informar a pasta do GTA VI (e do clone Pre3,
  se não estiver ao lado).
- **Instalação automática do hook**: o launcher copia/atualiza `dist\VyboraHook.dll` para
  `<Pre3Root>\core\mods\` a cada execução (hash SHA-256).
- `scripts\install.ps1` aceita `-Pre3Root`/detecção automática; `automacao\run-rdna-pre3.ps1` virou atalho local
  que encaminha para o launcher genérico com os caminhos deste PC.
- Workflow do GitHub passa a publicar também `Vybora.cmd` e `scripts/install.ps1`.

## 1.0.1 — 2026-12-18

- **Overlay pertencente à janela do jogo**: as janelas F9/F10 agora são owned pelo HWND do jogo, usam a área
  cliente do jogo como alvo (acompanham mover/redimensionar/troca de monitor), escondem ao minimizar e voltam ao
  restaurar. Removido `TopMost` permanente. O rastreamento não considera mais o jogo fechado quando a janela é
  minimizada.
- **F10 isolado de verdade**: foco garantido no menu com guarda de foco, `WH_MOUSE_LL` somado ao teclado,
  engolindo/roteando teclas e cliques; hook nativo agora patcheia **todos os módulos** do processo
  (thread de vigilância) e cobre `GetAsyncKeyState`, `GetKeyState`, `GetKeyboardState`, `GetRawInputData`,
  `GetCursorPos` e `XInputGetState`, zerando teclado, mouse e gamepad do jogo enquanto o F10 está aberto.
- **F9 compacto e dados corrigidos**: painel médio reduzido (base 420 px / ~288 px de altura a 75%), barra
  pequena mais enxuta; VRAM/pools/pipelines/level lidos com a regex correta do `card memory summary` do Pre3;
  RAM do layer pelo `ram_mb` do log (com fallback para o processo), não mais os ~2,7 GB do processo.
- **Catálogo F10 validado contra o Pre3**: removidas chaves/valores que o Pre3 ignorava, corrigidos
  `upscaler`/`frame_generator`/`frame_generation`/`rt_dynamic_shadows`; `Resolution` passou para
  `vybora-launcher.ini` (lida pelo launcher via `LARP_RESOLUTION`).
- **Aplicação garantida no reinício**: launcher relê `settings.ini`, `vybora-launcher.ini` (`Resolution`,
  `StreamBudget`, `LARP_*`) e remonta o ambiente a cada iteração do loop; fechar o F10 com pendências abre a
  confirmação **Aplicar alterações?** (`Enter` reinicia agora, `Esc` fecha sem reiniciar).
- **Menu F10**: seleção inicial cai na primeira opção (não em um cabeçalho); fechar o menu não o reexibe mais;
  F10 dentro do menu segue o mesmo fluxo de confirmação do Esc.
- Previews e documentação atualizados; `settings.ini` local limpo das 27 linhas inválidas geradas pelo catálogo
  antigo (backup em `settings.ini.bak-antes-20261218-limpeza-f10`).

## 1.0.0 — 2026-12-18

- Nova interface F10 no estilo LarpCity (menu novo) com a paleta Vybora para o `vodka-rdna 1.4.2-pre.3`:
  abas roláveis, seções, descrição, lista de opções, confirmação de reset e reinício.
- Novo painel F9 em dois modos (médio/completo e barra pequena no topo) com dados reais:
  FPS/tempo de quadro/1% low via `LARP_FRAMETIMES`, VRAM e pools via log do layer, CPU/RAM do processo,
  e temperatura/uso da GPU via AMD ADL (`atiadlxx.dll`).
- `VyboraHook.dll` (mod nativo em `mods\`) esconde F9/F10 do polling do layer apenas enquanto o
  overlay está vivo; fallback para os menus nativos se o overlay não estiver rodando.
- Launcher `run-rdna-pre3.ps1` integrado: inicia overlay + jogo, ativa `LARP_FRAMETIMES`, aplica
  overrides do F10 (`vybora-launcher.ini`) e suporta reinício automático pelo menu (SISTEMA — Aplicar e reiniciar).
- Projeto reorganizado como port GitHub: `src/`, `scripts/`, `docs/`, `assets/`, `dist/`, `.github/workflows/`.
