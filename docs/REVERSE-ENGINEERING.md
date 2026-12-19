# Engenharia reversa — F9/F10 do Donpollo/LarpCity → Pre3

## 1. O que existe no Donpollo (`Larp-Donpollo 1.2.0`, base larp-amd 4.7.4)

- A UI nova do F10 não é uma DLL separada: está compilada no `larp.exe` (Rust) e desenha em
  `crates/larp-hle/src/settings/look.rs` (layout 1920x1080 de referência, GDI em bitmap 32bpp com alpha).
- O painel F9 é pintado por `crates/larp-gpu/src/overlay/painted/` (`small.rs`, `paint.rs`, `canvas.rs`),
  com snapshots a cada 500 ms, e o painel médio por `overlay/perf.rs`.
- A própria fonte pública do projeto permite verificar o layout e o comportamento (não só strings do binário):
  - `look.rs`: geometria (título em y=45, abas y=77–112, lista y=171–850, linhas de 68 px com +30 antes de
    cabeçalhos, coluna esquerda x=33–970, setas em x=925, painel de ajuda x=1182–1869, rodapé y=1036).
  - Cores do LarpCity: fundo em gradiente de ameixa (4 cantos), linha rosa `#FD74AF`, seleção `IVORY → LILAC`,
    texto branco/ink `#240038`, fonte Bahnschrift SemiBold Condensed (títulos/abas) + Verdana (corpo).
  - O estilo `novo` é o padrão; `clássico` é o painel de texto antigo (mesma struct de opções).
- No Pre3 (`vodka-rdna 1.4.2-pre.3`) só existe o painel clássico em texto:
  `crates/larp-gpu/src/overlay.rs`, `overlay/perf.rs` e `crates/larp-hle/src/settings/menu.rs`; o F9 cicla
  Off → Simples → Completo e o F10 é uma lista de texto por página.

## 2. Por que um overlay externo + hook nativo

- Trocar a UI dentro do `vodka.exe` exigiria recompilar o Rust inteiro (toolchain/MSVC/dxc não instalados e
  mudança grande em crates acoplados) e invalidaria o cache de shaders/pipelines do Pre3.
- O Pre3 carrega todos os `.dll`/`.asi` de `core\mods\` antes do título (`apps/larp/src/mods.rs`,
  `mods::load_mods`), o que permite um mod nativo pequeno.
- A entrada de teclado do layer (`larp-hle/src/modules/gameinput.rs`) lê teclado quando o processo do jogo está
  em foreground (`focused()` → `GetForegroundWindow`), via `GetAsyncKeyState` para F9/F10 (`perf_key`,
  `menu_input` e `perf::poll_key`). O mouse usa Raw Input com `RIDEV_INPUTSINK` e XInput para gamepad.
- O `VyboraHook.dll` (C freestanding, sem CRT) percorre a tabela de imports PE32+ de **todos os módulos do
  processo** (o módulo principal já em `DllMain`, os módulos carregados depois por uma thread de vigilância a
  cada 200 ms via `CreateToolhelp32Snapshot`/`Module32FirstW`):
  - troca `GetAsyncKeyState`, `GetKeyState`, `GetKeyboardState`, `GetRawInputData`, `GetCursorPos` e
    `XInputGetState` por wrappers;
  - enquanto existe `Local\VyboraOverlayAlive`, esconde F9/F10 do polling do jogo;
  - enquanto `Local\VyboraMenuOpen` está sinalizado (F10 aberto), **zera todo o input do jogo**:
    teclas retornam 0, teclado de estado é zerado, Raw Input retorna erro, `GetCursorPos` retorna FALSE e o
    estado XInput vira neutro (mantendo `dwPacketNumber` e o device conectado).
  - se o overlay não estiver rodando, o wrapper chama a API original e os menus nativos continuam funcionando.
- O `VyboraOverlay.exe` (C# .NET Framework 4.x, sem dependências externas) cria os eventos nomeados,
  instala `WH_KEYBOARD_LL` + `WH_MOUSE_LL`, desenha as janelas em camadas (`UpdateLayeredWindow`, alpha por
  pixel) e é iniciado pelo launcher junto com o jogo.

## 3. Dados reais do F9

| Dado | Fonte real no Pre3 |
|---|---|
| FPS / tempo de quadro / 1% low / 0,1% low / quadro mais longo / gráfico | `LARP_FRAMETIMES=<arquivo>` (`crates/larp-gpu/src/frametimes.rs`): o Pre3 escreve uma linha por present, em microssegundos, com flush a cada segundo |
| Temperatura da GPU (edge/hotspot), uso, clock | AMD ADL 2 em `atiadlxx.dll`: `ADL2_Main_Control_Create`, `ADL2_Overdrive_Caps`, `ADL2_New_QueryPMLogData_Get` — sensores `ADL_PMLOG_TEMPERATURE_EDGE=8`, `HOTSPOT=27`, `INFO_ACTIVITY_GFX=19`, `CLK_GFXCLK=1` |
| VRAM usada/orçamento/target, level, pipelines, pools | linhas `card memory summary ... ram_mb=... pools=... free_in_layer_heaps_mb=... card_mb=... budget_mb=... target_mb=... ... level=... pipelines=...` do log do layer (`VYBORA_PRE3_LOG`). O formato real do log Pre3 traz `ram_mb` e `pools` antes de `free_in_layer_heaps_mb`; a regex antiga esperava `pools` logo no início e por isso mostrava `--` |
| RAM do layer | campo `ram_mb` da linha `card memory summary` (fallback: `Process.PrivateMemorySize64` do processo do jogo) |
| FG multiplicador | linha `XeSS frame generation: its swap chain presents version="..." asked=N most=N multiplier=N` do log + `frame_generation` do `settings.ini` |
| CPU do processo e CPU do PC | Win32 `GetProcessTimes`, `GetSystemTimes` |

Nada é inventado ou simulado: quando o jogo ainda não produziu dados, o painel mostra `--`.

## 4. F10 funcional

- O overlay lê `settings.ini` (formato chave = valor com comentários preservados), `vybora-overlay.ini` e
  `vybora-launcher.ini`; cada alteração é gravada na hora com `SetInSection` equivalente ao `file.rs` do Pre3
  (troca a última linha da chave ou insere no fim da seção).
- O catálogo do F10 foi validado contra `crates/larp-game/src/settings.rs` do Pre3: apenas chaves e valores
  aceitos pelo parser são oferecidos. Chaves antigas do catálogo anterior que o Pre3 ignorava
  (`language`, `hud_placement`, `hud_scale`, `exposure`, `nvapi_cvv`, `texture_distance_*`,
  `people_texture_limit`, `decoration_texture_shift`, `pipeline_cache_dir`, `keep_graphics_pipelines`) foram
  removidas; `draw_scale=85%` (valor inválido) voltou para `default`; `resolution` passou a ser opção do
  launcher (`vybora-launcher.ini`, chave `Resolution`), pois o Pre3 a lê apenas via `LARP_RESOLUTION`.
- `frame_generation` oferece off/2x/3x/4x (o Pre3 não tem 5x/6x), `frame_generator` dlss/fsr/xess, `upscaler`
  off/dlss/fsr/xess, e `rt_dynamic_shadows` é tratado como switch (off/on), como no Pre3.
- O F10 nativo do Pre3 aplica parte das opções em tempo real via estado interno; como não há API pública/IPC
  para chamar esse código de fora, o menu externo grava tudo e oferece **SISTEMA → Aplicar e reiniciar jogo**.
  Ao fechar o menu com alterações pendentes, `Esc`/`F10` abre a confirmação **Aplicar alterações?**:
  `Enter` grava `vybora-restart.flag` e encerra o jogo; `Esc` cancela e fecha mantendo tudo salvo para o próximo
  boot. O launcher relê `Resolution`, `StreamBudget` e as flags `LARP_*` a cada iteração do loop, relança jogo +
  overlay e todas as opções são aplicadas.
- Opções do próprio overlay (painel F9, canto, escala, opacidade, temperatura, transparência do F10) são
  aplicadas na hora, sem reinício.
- O layout novo foi redesenhado com a paleta Vybora: fundo `#07060d/#0a0716/#34165c/#421038` com brilhos
  roxo/rosa/ciano e grade sutil de 76 px (como o grid do site), seleção `#f6f1ff → #dea6ff` com tinta
  `#140a24`, linha de destaque `#a855f7 → #ff2d78`, ações em lima `#c9f24e` e avisos em rosa/ciano.

## 5. Janela sobreposta e isolamento de input do F10

- As janelas do overlay são owned pela janela do jogo (`SetWindowLongPtr(GWLP_HWNDPARENT, gameHwnd)`), não são
  mais `TopMost` permanente e têm como alvo a área cliente do jogo (`GetClientRect` + `ClientToScreen`),
  recalculada a cada 50 ms. Assim acompanham mover/redimensionar/troca de monitor, minimizam/escondem junto
  com o jogo e não flutuam sobre outros apps depois de Alt+Tab.
- Minimizar o jogo mantém o processo/estado rastreado (o `FindGame` não considera o jogo fechado enquanto o
  processo e o HWND existirem; janelas minimizadas não somem do rastreamento).
- F10 aberto: o formulário do menu vira foreground, um guarda de foco o recupera se o jogo voltar a ficar em
  primeiro plano, o hook LL engole teclas/cliques destinados ao jogo e roteia a navegação para o menu, e o hook
  nativo zera todas as fontes de input do jogo. Testado com janela-simulada do jogo: W/S/Espaço/Esc não chegaram
  ao jogo; Esc fechou o menu e devolveu o foco ao jogo; opções pendentes → confirmação → reinício.

## 6. Referências locais usadas na análise

- `bench-clone-donpollo\Larp-Donpollo\bin\larp.exe` (strings de UI, 268 flags `LARP_*`, versão 1.2.0 / base 4.7.4)
- `bench-clone-donpollo\Larp-Donpollo\logs\play.log` (comportamento F9/F10, `LARP_PIPELINE_HOLD`, painéis)
- `Vybora\core\vodka.exe`, `CHANGELOG.md`, `README.md` e código-fonte `VGLALALA/vodka-rdna`
- Fontes públicas `donpolloasd/larp-donpollo` e `larpcity/larp` (overlay.rs, overlay/painted/*, settings/look.rs)
- `paleta Vybora (tokens locais)` (tokens de cor e tipografia Vybora)
