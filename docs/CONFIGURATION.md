# Configuração

## Arquivos

Todos ficam em `Vybora\data\7952987A\` (ou o `VYBORA_DATA_DIR` passado ao overlay):

### `settings.ini`
Arquivo original do Pre3 (`[picture]` e `[untested]`). O overlay preserva comentários e ordem das linhas,
substitui apenas a linha `chave = valor` e insere a chave no fim da seção quando ela ainda não existe.
Somente chaves e valores aceitos pelo parser do `vodka-rdna 1.4.2-pre.3` são oferecidos no F10.

### `vybora-overlay.ini`
```ini
[menu]
menu_see = 15

[panel]
panel_start = off
panel_corner = top-left
panel_scale = 100
panel_opacity = 65
panel_small_detail = on
gpu_temp = on
```
- `menu_see`: 0–40 (% de transparência do fundo do F10).
- `panel_start`: `off`, `medium` ou `small`.
- `panel_corner`: `top-left`, `top-right`, `bottom-left`, `bottom-right`.
- `panel_scale`: 75, 100, 125 ou 150 (%). O painel médio tem 420 px de largura-base e a barra pequena ~29 px de
  altura-base (a 75% fica com ~315 px de largura e ~288 px de altura).
- `panel_opacity`: 20–100 (% de solidez do fundo do painel F9).
- `panel_small_detail`: `on/off` (tempo de quadro e 1% low na barra pequena).
- `gpu_temp`: `on/off` (temperatura da GPU via ADL).

### `vybora-setup.ini` (local, ignorado no Git)
Gerado automaticamente na primeira execução, guardando os caminhos escolhidos para não perguntar de novo:
`Vybora.exe` salva em `%LOCALAPPDATA%\Vybora\vybora-setup.ini`; o `scripts\run-rdna-pre3.ps1`
salva na raiz do projeto (e o `.exe` também lê o arquivo legado da raiz se existir):

```ini
Pre3Root=D:\...\Vybora
GameDir=D:\Games\GTA VI - KWROMS
TitleExe=D:\Games\GTA VI - KWROMS\game_scarlett_master.exe
CacheDir=D:\...\Vybora\cache
ResultsDir=D:\...\vybora-pre3-port\results
Profile=7952987A
```

Também é possível passar tudo por parâmetro (`-Pre3Root`, `-GameDir`, `-TitleExe`, `-CacheDir`, `-ResultsDir`,
`-Profile`, `-SetupOnly`, `-NoPrompt`) sem usar o arquivo.

### `vybora-launcher.ini`
```ini
; lido por automacao\run-rdna-pre3.ps1 a cada reinicio
Resolution=1920x1080
StreamBudget=2000
LARP_ALIAS_OVERLAP_LIMIT=1
LARP_ALIAS_DIRECT=1
LARP_RT=hardware
LARP_OVERLAY_THEME=preset=ember;bg=#07060d;bg-elevated=#0b0716;surface=#100b1e;surface-hover=#1c1338;border=#2a1d44;border-strong=#a855f7;fg=#f6f1ff;fg-muted=#a99cc9;fg-subtle=#7c6d9e;accent=#ff2d78;ok=#86efac;warn=#fbbf24;danger=#ff6e82
```
- `Resolution`: resolução de saída (`LARP_RESOLUTION`/`STIVENLVDK_RESOLUTION`), aplicada ao reiniciar.
  Se ausente, o launcher usa `resolution` de `settings.ini` (compatibilidade) e depois `1920x1080`.
- `StreamBudget`: `--stream-budget` do `vodka.exe`.
- `LARP_ALIAS_OVERLAP_LIMIT`: `1` corrige os contornos coloridos perto da água (+~870 MB de AliasPool);
  `0` libera VRAM e melhora desempenho, mas os contornos podem voltar.
- `LARP_ALIAS_DIRECT`: `1` usa `CopyResource` direto nas cópias de alias.
- `LARP_RT`: `off` desliga o ray tracing do host (TLAS vazio); `hardware` mantém o RT real. Aplicado ao reiniciar.
- `LARP_OVERLAY_THEME`: paleta dos overlays nativos do layer (F9, F10 e banner "Compiling pipelines"). O launcher passa a paleta Vybora (fundo escuro, borda roxa, destaque rosa) e preserva o valor com `;`/`#` no ini.

O launcher limpa e remonta todo o ambiente `LARP_*`/`VYBORA_*` a cada iteração do loop de reinício, relendo
`settings.ini` e `vybora-launcher.ini`; por isso qualquer opção alterada pelo F10 vale no próximo boot.

## Launcher portátil (presets e upscale)

O `Vybora.exe` edita os mesmos arquivos com o jogo fechado, gravando na hora em que cada controle é
selecionado (preservando comentários e o tipo de quebra de linha):

- **Presets ampliados (20 opções)** gravam em `settings.ini` (`[picture]` para `texture_detail`,
  `draw_scale`, `crowd_density` e `traffic_density`; `[untested]` para as demais):

  | Preset | 15 opções de qualidade (`texture_streaming_quality`, SSS, cabelo, pelagem, sombras do sol/locais, iluminação, GI, reflexos, espelhos, volumétricos, água, partículas, árvores, POM) | `texture_detail` | `draw_scale` | `grass_lod` | `crowd_density` / `traffic_density` |
  | --- | --- | --- | --- | --- | --- |
  | `BAIXO` | `low` | `2 levels down` | `50%` | `0.5` | `50%` / `50%` |
  | `MÉDIO` | `medium` | `1 level down` | `70%` | `1` | `75%` / `75%` |
  | `ALTO` | `high` | `full` | `100%` | `1.5` | `100%` / `100%` |
  | `FULL` | `ultra` | `full` | `125%` | `2` | `125%` / `125%` |

  `hair_gpu_memory_budget`, `texture_quality` e `alpha_transmission` não são alteradas pelos presets.
- **Ajuste manual (`MANUAL ▼`/`MANUAL ▲`)**: abre 20 combos, um por opção, para combinar níveis
  diferentes no mesmo perfil (ex.: SSS em `high`, sombras em `low`, textura em `full`, `draw_scale` em
  `100%`). Cada combo oferece `default`, `low`, `medium`, `high`, `ultra` (ou os valores específicos de
  textura, distância, grama e densidades) e grava na hora em `settings.ini`. Se a combinação não bater com
  um preset, o status mostra `Personalizado` e `MANUAL` fica destacado; se bater, o preset é reconhecido.
- **Upscale `ATIVAR`/`DESATIVAR`**: ligado mostra **RENDER** e **EXIBIÇÃO** e mantém o upscaler atual
  (ou grava o primeiro disponível — FSR — se estava `off`); desligado grava `upscaler = off` em
  `settings.ini` e oculta apenas **RENDER**; **EXIBIÇÃO** permanece visível e editável.
- **Disponibilidade real e fallback**: o launcher confere `core\fsr` (FSR), `libxess.dll` em
  `core\xess`/`LARP_XESS_PATH` (XeSS) e NGX `_nvngx.dll`/`nvngx.dll` (DLSS). Pedir um upscaler ausente
  (ex.: `xess` sem `libxess.dll`) avisa no hint/log e faz fallback para FSR gravando `upscaler = fsr`
  em `settings.ini`; se FSR também faltar, a seleção é revertida sem gravar. No boot o `LARP_UPSCALER`
  exportado reflete o upscaler efetivo (`off` ou FSR no fallback), sem alterar `settings.ini` antes.
- **RENDER**: `upscaler` (`fsr`, `xess`, `dlss`), `upscaler_mode` (`native`, `ultra quality`, `quality`,
  `balanced`, `performance`, `ultra performance`) e `upscaler_sharpening` (`off` a `1`) em `settings.ini`.
- **EXIBIÇÃO**: `Resolution` em `vybora-launcher.ini` (`LARP_RESOLUTION`/`STIVENLVDK_RESOLUTION` no boot)
  e `display_mode` (`default`, `borderless`, `windowed`) em `settings.ini`.
- **Fluidez (geração de quadros)**: quando `frame_generation` está ligado (`2x`/`3x`/`4x`), o launcher
  preserva o gerador pedido no `settings.ini`: `xess` com `libxess_fg.dll` + `libxell.dll` em `core\xess`
  exporta `LARP_FRAME_GENERATOR=xess` (XeSS FG, recomendado em AMD — evita o rastro do FSR FG em movimento);
  `fsr` com as DLLs de FG em `core\fsr` exporta `LARP_FRAME_GENERATOR=fsr`; `dlss` com NGX exporta `dlss`.
  Quando o gerador pedido falta, cai para XeSS FG (ou FSR FG se o XeSS FG também faltar), com aviso no log e
  sem alterar o `settings.ini`; gerador padrão/vazio deixa o layer escolher (Auto = XeSS FG em AMD com os
  arquivos presentes). `LARP_FG_PAUSE_SPEED=0` evita a pausa do FSR FG acima de 10 m/s (~36 km/h);
  `LARP_FRAME_RATE=60` e `LARP_EVEN_PACING=0` são mantidos. O `scripts\run-rdna-pre3.ps1` aplica a mesma
  regra.
- O botão principal mostra `JOGAR`; após qualquer alteração na sessão (preset, ajuste manual, toggle ou
  combo) vira `APLICAR E JOGAR`. Durante o jogo fica `JOGO EM EXECUÇÃO` e os controles de qualidade/upscale
  ficam bloqueados.

## Abas do F10

| Aba | Conteúdo |
|---|---|
| **TELA** | Resolução (launcher), modo de exibição, HDR10, limite de quadros, sincronização vertical, gamma, escala de distância, densidade de pedestres/tráfego |
| **CONTROLES** | Primeira pessoa, profundidade de campo, vinheta, vinheta ao mirar/correr, bordas escuras da tela, distorção de calor |
| **HUD E ESTATÍSTICAS** | Todo o painel F9/F10: painel ao iniciar, canto, escala, opacidade, detalhes da barra pequena, temperatura da GPU, transparência do menu F10 |
| **MEMÓRIA** | Orçamento de streaming, correção de bordas na água, cópias diretas do alias, detalhe de texturas, qualidade do streaming, upgrades de textura por quadro |
| **UPSCALING** | Upscaler (FSR/DLSS/XeSS/off), qualidade, nitidez, escala de render do título, TAA |
| **QUADROS** | Geração de quadros (off/2x/3x/4x), gerador (XeSS/FSR/DLSS), Anti-Lag 2, motion blur (on/off, limite, intensidade) |
| **QUALIDADE** | Iluminação global, iluminação, reflexos, espelhos, partículas, volumétricos, luz volumétrica, SSS, transmissão alpha, tesselação, POM, decalques, superfícies profundas, árvores, imposters, ciclo de tempo, MSAA do mapa, VRS, compute assíncrono, modelos de dano, filas de transferência, amostras SSRO |
| **SOMBRAS** | Sombras do sol/locais/tela/height-map, suaves, longas, partículas, grama, translúcidas/tintadas, ray tracing (sol, locais, dinâmicas, luzes distantes, BVH) |
| **TEXTURAS** | Shift de decoração, LOD de objetos/grama/corte de pequenos, distâncias de textura (globais e por material, far 1-4), limites por categoria (pessoas, props, veículos, armas), pelagem, cabelo, bias/HD de veículos, lens flares |
| **ÁGUA** | Qualidade/iluminação/simulação/ondas/tesselação da água, SSR, resolução do reflexo (largura/altura), volumétricos em resolução total |
| **SISTEMA** | Aplicar alterações e reiniciar, salvar e fechar, abrir pasta de configurações, recarregar do disco, sobre |

## Variáveis de ambiente lidas pelo overlay

| Variável | Uso |
|---|---|
| `VYBORA_DATA_DIR` | pasta com `settings.ini` e arquivos Vybora (padrão: `data\7952987A`) |
| `VYBORA_SETTINGS` | caminho alternativo do `settings.ini` |
| `VYBORA_CONFIG` | caminho alternativo do `vybora-overlay.ini` |
| `VYBORA_LAUNCHER_CONFIG` | caminho alternativo do `vybora-launcher.ini` |
| `VYBORA_FRAMETIMES` | arquivo de `LARP_FRAMETIMES` (uma linha por quadro, microssegundos) |
| `VYBORA_PRE3_LOG` | log do layer (`rdna-pre3-*.log.err`) para VRAM/pools/pipelines/FG/RAM |
| `VYBORA_RESTART_FLAG` | marcador de reinício (padrão `vybora-restart.flag`) |
| `VYBORA_PRE3_DIR` | raiz do clone Pre3 |
| `VYBORA_LAUNCHER_SCRIPT` | caminho do launcher para documentação/reinício |

## Fontes dos dados reais do F9

| Grandeza | Origem |
|---|---|
| FPS, ms, 1% low, 0,1% low, quadro mais longo, gráfico | `LARP_FRAMETIMES` (escrito pelo `larp-gpu` do Pre3; flush a cada 1 s) |
| Temperatura edge/hotspot, uso, clock | AMD ADL 2 (`atiadlxx.dll`): `ADL2_Overdrive_Caps` + `ADL2_New_QueryPMLogData_Get` (sensores 8, 27, 19, 1) |
| VRAM, target, budget, level, pipelines e pools | última linha `card memory summary ... ram_mb=... pools=... free_in_layer_heaps_mb=... card_mb=... budget_mb=... target_mb=... level=... pipelines=...` do log do layer |
| RAM do layer | `ram_mb` da mesma linha (fallback: `PrivateMemorySize64` do processo do jogo) |
| Multiplicador de FG | log do layer (`XeSS frame generation ... multiplier=N`) e `frame_generation` do `settings.ini` |
| CPU do processo / CPU do PC | Win32 `GetProcessTimes`/`GetSystemTimes` |

## Comportamento das janelas e do input

- As duas janelas (`F9` clique-atravessa e `F10` interativa) recebem `GWLP_HWNDPARENT = HWND do jogo`; são
  reposicionadas a cada 50 ms para a área cliente do jogo (acompanham mover/redimensionar/trocar de monitor) e
  escondidas quando o jogo é minimizado/ocultado.
- Enquanto o F10 está aberto, o evento `Local\VyboraMenuOpen` fica sinalizado e o hook nativo zera input do
  jogo; o overlay também instala `WH_KEYBOARD_LL` e `WH_MOUSE_LL` para engolir/rotear teclas e cliques.
- Ao fechar o F10 com alterações pendentes, `Esc`/`F10` pergunta se quer aplicar agora reiniciando o jogo.

## Solução de problemas

- **F9/F10 abrem o menu antigo do Pre3**: o hook não foi carregado (veja o log do Pre3 por `VyboraHook`)
  ou o overlay não está rodando (`vybora-overlay.log`). Rode `scripts\install.ps1` e verifique
  `core\mods\VyboraHook.dll`.
- **Painel F9 sem temperatura**: `atiadlxx.dll` indisponível ou driver antigo; o resto do painel continua real.
- **VRAM/pools em “aguardando log”**: o caminho `VYBORA_PRE3_LOG` não existe ou o jogo acabou de iniciar; a
  primeira linha `card memory summary` aparece em alguns segundos.
- **Reinício pelo menu**: usa `vybora-restart.flag`; se o jogo foi iniciado sem o `run-rdna-pre3.ps1`, o jogo
  fecha mas não reabre sozinho.
