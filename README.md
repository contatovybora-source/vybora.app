# Vybora Port

> **Port novo / em desenvolvimento ativo** — overlay F9/F10 + launcher Vybora para o `vodka-rdna 1.4.2-pre.3`.  
> Este repositório é um port independente (não é o upstream do vodka-rdna).

![Status](https://img.shields.io/badge/status-new_port-7c3aed) ![Platform](https://img.shields.io/badge/platform-Windows_x64-111827) ![Base](https://img.shields.io/badge/base-vodka--rdna_1.4.2--pre.3-ff2d78)

Interface **F9 / F10** no estilo do menu novo do LarpCity para o **vodka-rdna 1.4.2-pre.3** (`Vybora`),
com a paleta **Vybora** e telemetria real. Projeto pensado como um port GitHub: fontes, build reproduzível,
scripts de instalação, documentação e artefatos em `dist/`.

![Launcher portátil Vybora](assets/preview-launcher.png)
![F10 — menu Vybora](assets/preview-f10.png)
![F9 — painel médio](assets/preview-f9-medium.png)

## O que muda no Pre3

- **F9** alterna **painel médio (completo) → barra pequena no topo → desligado**, compacto e ancorado no
  canto configurado, com dados reais:
  - FPS, tempo de quadro, 1% low, 0,1% low, quadro mais longo e gráfico de 120 quadros lidos de
    `LARP_FRAMETIMES` (arquivo gerado pelo próprio Pre3, uma linha por quadro apresentado);
  - **temperatura real da GPU** (edge e hotspot) e uso/clock via **AMD ADL** (`atiadlxx.dll`), mais VRAM e
    memória detalhada por pool (`AliasPool`, `Streamed`, `Geometry`, `Textures`, `Copies`, `RayTracing`,
    `FedHeap`...) lidas do log do layer (`card memory summary`);
  - RAM do layer (`ram_mb` do log do Pre3, com fallback para o processo do jogo) e CPU do processo/PC;
  - multiplicador de Frame Generation lido do log e de `frame_generation`.
- **O overlay é uma janela pertencente (owned) à janela do jogo**:
  - fica exatamente sobre a área cliente do jogo e acompanha mover/redimensionar e troca de monitor;
  - minimizar o jogo (ou Win+D) esconde o overlay; restaurar traz de volta F9/F10;
  - não é `TopMost` permanente: Alt+Tab para outro app deixa o jogo e o overlay para trás juntos;
  - F9 é clique-atravessa (não rouba foco); F10 é ativado para receber teclado/mouse/gamepad.
- **F10** abre o menu novo (em vez do painel de texto clássico do layer): abas roláveis, seções, descrição,
  lista de opções, confirmação de reset e a paleta Vybora (`#07060d`, `#a855f7`, `#ff2d78`, `#22d3ee`,
  `#c9f24e`, `#f6f1ff`).
- **Enquanto o F10 está aberto o jogo não recebe comandos**:
  - o menu fica em foreground e um guarda de foco o traz de volta se o jogo tentar roubar foco;
  - o hook LL do overlay engole teclas e cliques que iriam para o jogo e roteia a navegação para o menu;
  - o `VyboraHook.dll` (mod nativo em `core\mods\`) zera teclado/mouse/XInput do jogo via
    `GetAsyncKeyState`, `GetKeyState`, `GetKeyboardState`, `GetRawInputData`, `GetCursorPos` e
    `XInputGetState` em **todos os módulos carregados** no processo do jogo;
  - F9/F10 são escondidos do polling do layer enquanto o overlay está vivo; se o overlay não estiver rodando,
    F9/F10 voltam a abrir os menus nativos do Pre3 (fallback seguro).
- **Todas as opções efetivas do Pre3** (validadas contra o parser/key set do `vodka-rdna 1.4.2-pre.3`) ficam
  editáveis e são gravadas em `settings.ini` (`[picture]` + `[untested]`) e em `vybora-launcher.ini`
  (`Resolution`, `StreamBudget` e flags `LARP_*`). Chaves/valores que o Pre3 ignorava foram removidos do
  catálogo e limpos do `settings.ini` (backup preservado).
- **Aplicação das mudanças**: ao fechar o F10 (Esc/F10) com opções pendentes, o menu pergunta se quer
  **aplicar agora reiniciando o jogo**; `SISTEMA → Aplicar alterações e reiniciar jogo` faz o mesmo. O launcher
  relê `settings.ini`, `vybora-launcher.ini` e `Resolution` a cada reinício, então todas as opções realmente
  chegam ao Pre3.

## Disposição das pastas (padrão de port GitHub)

```
vybora-pre3-port/
├─ .github/workflows/build.yml   CI Windows: compila overlay + hook e publica artefato
├─ assets/                       logo Vybora e previews da interface
├─ dist/                         artefatos prontos: VyboraOverlay.exe + VyboraHook.dll
├─ docs/
│  ├─ CONFIGURATION.md           arquivos, variáveis de ambiente e abas do F10
│  └─ REVERSE-ENGINEERING.md     engenharia reversa do F9/F10 e do hook nativo
├─ scripts/
│  ├─ build.ps1                  compila tudo (overlay + launcher + hook)
│  ├─ install.ps1                instala o hook no Pre3 (aceita -Pre3Root)
│  └─ run-rdna-pre3.ps1          launcher alternativo via PowerShell (CLI/automação)
├─ src/
│  ├─ VyboraLauncher/            launcher GUI portátil (C# WinForms, sem instalador)
│  ├─ VyboraOverlay/             C# (.NET Framework 4.x, sem dependências externas)
│  └─ VyboraHook/                C freestanding (x64, sem CRT) — hook de input do jogo
├─ Vybora.exe        launcher portátil: duplo clique, aponte as pastas e JOGAR
├─ Vybora.cmd                alternativa via PowerShell (mesmo launcher em modo texto)
├─ CHANGELOG.md
├─ LICENSE                       GPL-3.0-or-later (mesma base do vodka-rdna/larp)
├─ VERSION
└─ README.md
```

## Requisitos

- Windows x64 com .NET Framework 4.x (o overlay usa o runtime já presente no Windows).
- **GTA VI** instalado (pasta com `game_scarlett_master.exe`, ex.: `D:\Games\GTA VI - KWROMS`).
- Clone do layer **vodka-rdna 1.4.2-pre.3** (`Vybora`, com `core\vodka.exe` e `data\`). Este repositório
  contém só o port do F9/F10 (overlay + hook + launcher), não o jogo nem os arquivos do layer.

## Instalação / uso local

### Para quem baixar o projeto do GitHub (portátil, sem instalação)

1. Baixe/extraia a pasta do projeto (ex.: `vybora-pre3-port`). Se o clone `Vybora` estiver ao lado dela,
   o launcher o detecta sozinho; senão é só apontar a pasta.
2. Dê duplo clique em **`Vybora.exe`** na raiz do projeto (é um `.exe` portátil, não precisa instalar
   nada; usa só o .NET Framework que já vem no Windows).
3. Na janela do launcher:
   - **Pasta do GTA VI**: botão `PROCURAR` e escolha a pasta que contém `game_scarlett_master.exe`;
   - **Pasta do Pre3**: já vem preenchida se o clone estiver ao lado do projeto; senão `PROCURAR` e escolha a pasta
     do clone `Vybora` (que contém `core\vodka.exe`);
   - opcionalmente `AVANÇADO` → pasta de cache (vazio usa `<pasta do Pre3>\cache`);
   - clique em **JOGAR**. O launcher salva os caminhos em `%LOCALAPPDATA%\Vybora\vybora-setup.ini`, instala
     ou atualiza automaticamente `dist\VyboraHook.dll` em `<Pre3Root>\core\mods\`, abre o overlay + o jogo e
     cuida do reinício automático do F10. O registro na parte de baixo mostra cada passo.
4. Da próxima vez basta abrir o `Vybora.exe` e clicar em `JOGAR` (as pastas ficam salvas).

### Presets, ajuste manual e upscale no launcher

- **Presets de qualidade ampliados**: os botões `BAIXO`, `MÉDIO`, `ALTO` e `FULL` gravam imediatamente em
  `settings.ini` e destacam o preset ativo. Cada preset ajusta 20 opções:

  | Grupo | Chaves |
  | --- | --- |
  | Qualidade (15 opções, `[untested]`) | `texture_streaming_quality`, `subsurface_scatter_quality` (SSS), `hair_simulation_quality` (cabelo), `fur_display_quality` (pelagem), `directional_shadow_quality` (sombras do sol), `local_shadow_quality` (sombras locais), `lighting_quality`, `global_illumination_quality`, `reflection_quality`, `mirror_quality`, `volumetrics_quality`, `water_quality`, `particle_quality`, `tree_quality`, `pom_quality` |
  | Textura (`[picture]`) | `texture_detail` |
  | Distância de desenho (`[picture]`) | `draw_scale` |
  | Grama (`[untested]`) | `grass_lod` |
  | Densidades (`[picture]`) | `crowd_density`, `traffic_density` |

  | Preset | 15 opções de qualidade | `texture_detail` | `draw_scale` | `grass_lod` | `crowd_density` / `traffic_density` |
  | --- | --- | --- | --- | --- | --- |
  | BAIXO | `low` | `2 levels down` | `50%` | `0.5` | `50%` / `50%` |
  | MÉDIO | `medium` | `1 level down` | `70%` | `1` | `75%` / `75%` |
  | ALTO | `high` | `full` | `100%` | `1.5` | `100%` / `100%` |
  | FULL | `ultra` | `full` | `125%` | `2` | `125%` / `125%` |

  As chaves `hair_gpu_memory_budget`, `texture_quality` e `alpha_transmission` não são alteradas pelos
  presets nem pelo ajuste manual.
- **Ajuste manual (`MANUAL ▼`/`MANUAL ▲`)**: abre um painel com as 20 opções individualmente; cada combo
  permite combinar livremente `default`, `low`, `medium`, `high` e `ultra` (ou os valores próprios de
  textura, distância, grama e densidades). Exemplo: SSS em `high`, sombras em `low`, textura em `full` e
  `draw_scale` em `100%`. Cada seleção grava na hora em `settings.ini`; quando a mistura não coincide com
  nenhum preset o status mostra `Personalizado` e o botão `MANUAL` fica destacado. Se os 20 valores
  coincidirem com um preset, ele volta a ser o ativo.
- **Upscale `ATIVAR` / `DESATIVAR`**: ativado mostra **RENDER** (upscaler, qualidade e nitidez) e
  **EXIBIÇÃO** (resolução e modo de exibição); desativado grava `upscaler = off` em `settings.ini` e
  oculta apenas **RENDER** — **EXIBIÇÃO** continua visível e editável. Ao reativar, se estava `off`,
  grava o primeiro upscaler disponível (FSR) e usa `upscaler_mode = balanced` /
  `upscaler_sharpening = off` quando ausentes.
- **Disponibilidade real do upscaler**: o launcher confere os arquivos do `core` (`core\fsr`, XeSS em
  `core\xess\libxess.dll`/`LARP_XESS_PATH`, NGX `_nvngx.dll`/`nvngx.dll`). Se o `settings.ini` ou o combo
  pedir um upscaler ausente (ex.: `xess` sem `libxess.dll`), o hint e o log avisam, o launcher troca para
  FSR (`upscaler = fsr` em `settings.ini`) e exporta `LARP_UPSCALER` efetivo no boot; sem FSR, a seleção
  é revertida sem gravar valor quebrado.
- **Fluidez (geração de quadros)**: com `frame_generation` ligado (`2x`/`3x`/`4x`), o launcher preserva o
  gerador pedido no `settings.ini`. Se `frame_generator = xess` e `core\xess` tiver `libxess_fg.dll` +
  `libxell.dll`, exporta `LARP_FRAME_GENERATOR=xess` (XeSS FG, o recomendado em AMD — evita o rastro do FSR FG
  em movimento) e não força FSR. Só cai para FSR FG (`LARP_FRAME_GENERATOR=fsr`) quando o XeSS FG está
  ausente, com aviso no log e sem alterar o `settings.ini`; `dlss` sem NGX também cai para XeSS FG (ou FSR FG
  se o XeSS FG faltar). Exporta `LARP_FG_PAUSE_SPEED=0` para o FSR FG não pausar acima de 10 m/s (~36 km/h),
  mantém `LARP_FRAME_RATE=60` e `LARP_EVEN_PACING=0`.
- **Tudo salvo ao selecionar**: presets, ajuste manual, toggle e combos gravam na hora, preservando
  comentários e o tipo de quebra de linha dos arquivos. `Resolution` vai para `vybora-launcher.ini`;
  `upscaler`, `upscaler_mode`, `upscaler_sharpening` e `display_mode` vão para `settings.ini` (aplicados ao
  reiniciar o jogo).
- **Botão dinâmico**: `JOGAR` vira `APLICAR E JOGAR` quando alguma alteração é feita nesta sessão do
  launcher; durante o jogo o botão mostra `JOGO EM EXECUÇÃO` e os controles de preset/ajuste
  manual/upscale ficam bloqueados.

Também continuam disponíveis o `Vybora.cmd` e o `scripts\run-rdna-pre3.ps1` (mesma lógica em texto/CLI,
úteis para automação; esse caminho salva `vybora-setup.ini` na raiz do projeto):

Parâmetros úteis do `scripts\run-rdna-pre3.ps1` (também aceitos por `Vybora.cmd`):

```powershell
.\scripts\run-rdna-pre3.ps1 -SetupOnly                         # só resolve/ salva caminhos e instala o hook, não abre o jogo
.\scripts\run-rdna-pre3.ps1 -Pre3Root 'D:\...\Vybora' `
    -GameDir 'D:\Games\GTA VI - KWROMS' -CacheDir 'F:\...\cache'
.\scripts\run-rdna-pre3.ps1 -NoPrompt                          # usa só vybora-setup.ini/parâmetros, sem perguntar
```

### Ambiente já integrado neste PC

O ambiente já está integrado em `D:\Apps\GTA VI - Otimizado`:

1. `vybora-pre3-port\dist\VyboraOverlay.exe` — overlay.
2. `vybora-pre3-port\dist\VyboraHook.dll` — copiado para
   `Vybora\core\mods\VyboraHook.dll` (o launcher também instala sozinho).
3. `automacao\run-rdna-pre3.ps1` — atalho local que chama o launcher genérico com os caminhos desta máquina
   (backup antigo em `run-rdna-pre3.ps1.bak-antes-20261218-vybora-ui`). O atalho **Bench Clone Pre3** continua
   sendo usado.

Para reinstalar manualmente em outro clone:

```powershell
.\scripts\install.ps1 -Pre3Root 'D:\Apps\GTA VI - Otimizado\Vybora'
```

`vybora-setup.ini` está no `.gitignore` (é local de cada instalação).

## Controles

| Ação | Teclado | Controle (XInput) |
|---|---|---|
| Abrir/fechar F10 | `F10` | — |
| Alternar painel F9 (médio → pequeno → off) | `F9` | — |
| Navegar linhas | `↑` / `↓` | D-pad / analógico esquerdo |
| Trocar valor | `←` / `→` | D-pad ←/→ |
| Selecionar / abrir lista de opções | `Enter` | `A` |
| Voltar / fechar / confirmar pendência | `Esc` (ou `F10`) | `B` |
| Trocar aba | `Q` / `E` ou `Tab` / `Shift+Tab` | `LB` / `RB` |
| Restaurar padrão da aba | `F` | `X` |
| Redefinir tudo | `R` | `Y` |
| Mouse | clique nas abas/linhas, clique no lado direito para avançar valor, roda para rolar | — |

As setas `←/→` alteram o valor direto e salvam na hora. `Enter` abre a lista de opções da linha (confirmada com
`Enter`, cancelada com `Esc`), como no menu do LarpCity.

## Aplicação das mudanças

As mudanças de configuração são gravadas imediatamente nos arquivos do Pre3, mas o jogo só as lê ao iniciar.
Quando houver algo pendente, o rodapé mostra o aviso e ao sair (`Esc`/`F10`) o menu pergunta
**Aplicar alterações?** (`Enter` reinicia agora; `Esc` fecha sem reiniciar e mantém tudo salvo para a próxima
abertura). A aba **SISTEMA** também oferece **Aplicar alterações e reiniciar jogo**. O launcher relê os arquivos
e relança o jogo + overlay automaticamente via `vybora-restart.flag`. As opções do próprio overlay (painel F9,
canto, escala, opacidade, temperatura, transparência do menu) aplicam-se na hora e não precisam de reinício.

## Arquivos de configuração (em `Vybora\data\7952987A\`)

| Arquivo | Conteúdo |
|---|---|
| `settings.ini` | opções do Pre3/título (lidas e gravadas preservando comentários) |
| `vybora-overlay.ini` | opções do overlay: painel F9, canto, escala, opacidade, transparência do menu, temperatura |
| `vybora-launcher.ini` | overrides do launcher: `Resolution`, `StreamBudget`, `LARP_*` (inclui `LARP_ALIAS_OVERLAP_LIMIT`, `LARP_ALIAS_DIRECT`, `LARP_RT`, `LARP_OVERLAY_THEME`) |
| `vybora-setup.ini` | (local, ignorado no Git) caminhos escolhidos no launcher: `Pre3Root`, `GameDir`, `TitleExe`, `CacheDir`, `ResultsDir`, `Profile`. O `.exe` portátil salva em `%LOCALAPPDATA%\Vybora\`; o script PowerShell salva na raiz do projeto |
| `vybora-overlay.log` | log de diagnóstico do overlay |
| `vybora-restart.flag` | marcador usado pelo reinício automático |

Detalhes em [docs/CONFIGURATION.md](docs/CONFIGURATION.md).

## Build

Requisitos no Windows: .NET Framework 4.x (`csc.exe`) e, para o hook nativo, `zig` 0.13 (ou compile só o C#).
O `build.ps1` gera o overlay, o launcher GUI portátil (`dist\Vybora.exe` + cópia na raiz) e o hook
(`dist\VyboraHook.dll`).

```powershell
.\scripts\build.ps1 -ZigPath 'C:\caminho\zig.exe'
```

O CI em `.github/workflows/build.yml` faz o mesmo em `windows-latest` (baixa Zig 0.13, compila e publica
`VyboraOverlay.exe` + `VyboraHook.dll` como artefato). Não há arquivos do jogo, binários do layer nem
cache neste repositório.

## Limitações conhecidas

- O F10 externo grava as opções nos arquivos do Pre3 e pede reinício para aplicá-las; não há IPC público para
  chamar o menu interno do layer em tempo real.
- A temperatura/uso da GPU depende do driver Radeon expor `atiadlxx.dll` (ADL 2 / OverdriveN). Sem ADL o painel
  mostra `—` no lugar e continua funcionando.
- O multiplicador de FG é lido do log do layer (`XeSS frame generation ... multiplier=N`) e de
  `frame_generation` no `settings.ini`.
- O Windows pode pedir permissão de administrador se o jogo for iniciado elevado; nesse caso o hook do overlay
  não recebe F9/F10. Rode o launcher no mesmo nível do jogo.

## Créditos e licença

- Interface F10/F9 inspirada no menu novo e nos painéis pintados do **larpcity/larp** e do **Larp-Donpollo**;
  engenharia reversa documentada em `docs/REVERSE-ENGINEERING.md`.
- Pre3: **vodka-rdna** (VGLALALA), **VODKA** (skuza-oss) e **larp** (larpcity) — GPL-3.0-or-later.
- Paleta e marca **Vybora** (ver `paleta Vybora (tokens locais)`).
- Código deste port: GPL-3.0-or-later (veja `LICENSE`).
