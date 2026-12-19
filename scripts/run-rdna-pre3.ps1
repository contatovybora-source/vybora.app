param(
    [string]$Tag = 'pre3',
    [string]$InputScript = '',
    [string]$Extra = '',
    [string]$StreamBudget = '3000',
    [string]$Pre3Root = '',
    [string]$GameDir = '',
    [string]$TitleExe = '',
    [string]$CacheDir = '',
    [string]$ResultsDir = '',
    [string]$Profile = '',
    [string]$PidDir = '',
    [switch]$NoPrompt,
    [switch]$SetupOnly
)
$ErrorActionPreference = 'Continue'

# Vybora (portatil)
# 1) Resolve as pastas do jogo e do clone Pre3 (parametros > ambiente > vybora-setup.ini > deteccao > pergunta).
# 2) Instala/atualiza dist\VyboraHook.dll em <Pre3Root>\core\mods automaticamente.
# 3) Inicia VyboraOverlay.exe + vodka.exe, le F9/F10 e reinicia jogo+overlay via vybora-restart.flag.
# Uso:
#   .\scripts\run-rdna-pre3.ps1 -GameDir "D:\Games\GTA VI - KWROMS" -Pre3Root "D:\Apps\...\Vybora"
#   .\scripts\run-rdna-pre3.ps1 -SetupOnly
# Ou simplesmente de duplo clique em Vybora.cmd na raiz do projeto.

$scriptPath = $MyInvocation.MyCommand.Path
$scriptsDir = Split-Path -Parent $scriptPath
$repoRoot = Split-Path -Parent $scriptsDir
$overlayExe = Join-Path $repoRoot 'dist\VyboraOverlay.exe'
$hookDll = Join-Path $repoRoot 'dist\VyboraHook.dll'
$setupPath = Join-Path $repoRoot 'vybora-setup.ini'

function Read-SetupTable {
    $tbl = @{}
    if (Test-Path -LiteralPath $setupPath) {
        foreach ($line in @(Get-Content -LiteralPath $setupPath -ErrorAction SilentlyContinue)) {
            $t = ($line -replace '^\s*[;#].*$', '').Trim()
            if (-not $t) { continue }
            $kv = $t -split '=', 2
            if ($kv.Count -eq 2) { $tbl[$kv[0].Trim()] = $kv[1].Trim() }
        }
    }
    return $tbl
}

function Resolve-Pre3RootPath([string]$p) {
    if (-not $p) { return '' }
    $p = $p.Trim().Trim('"')
    if (-not (Test-Path -LiteralPath $p)) { return '' }
    $item = Get-Item -LiteralPath $p
    if (-not $item.PSIsContainer) {
        if ($item.Name -ieq 'vodka.exe') {
            $core = Split-Path -Parent $item.FullName
            if ((Split-Path -Leaf $core) -ieq 'core') { return (Split-Path -Parent $core) }
        }
        return ''
    }
    $full = [IO.Path]::GetFullPath($item.FullName)
    if (Test-Path -LiteralPath (Join-Path $full 'core\vodka.exe') -PathType Leaf) { return $full }
    if ((Split-Path -Leaf $full) -ieq 'core' -and (Test-Path -LiteralPath (Join-Path $full 'vodka.exe') -PathType Leaf)) {
        return (Split-Path -Parent $full)
    }
    return ''
}

function Find-TitleExe([string]$dir) {
    if (-not $dir) { return '' }
    if (-not (Test-Path -LiteralPath $dir -PathType Container)) { return '' }
    $p = Join-Path $dir 'game_scarlett_master.exe'
    if (Test-Path -LiteralPath $p -PathType Leaf) { return [IO.Path]::GetFullPath($p) }
    $c = @(Get-ChildItem -LiteralPath $dir -Filter '*.exe' -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '(?i)scarlett|gta' } | Select-Object -First 1)
    if ($c.Count -gt 0) { return $c[0].FullName }
    return ''
}

function Resolve-TitlePath([string]$p) {
    if (-not $p) { return '' }
    $p = $p.Trim().Trim('"')
    if (-not (Test-Path -LiteralPath $p)) { return '' }
    $item = Get-Item -LiteralPath $p
    if ($item.PSIsContainer) { return (Find-TitleExe $item.FullName) }
    $full = [IO.Path]::GetFullPath($item.FullName)
    if ($full -match '(?i)\.exe$') { return $full }
    return ''
}

$setup = Read-SetupTable

# ---------- 1) Clone Pre3 ----------
$resolvedPre3 = ''
$pre3Candidates = @()
if ($Pre3Root) { $pre3Candidates += $Pre3Root }
if ($env:VYBORA_PRE3_ROOT) { $pre3Candidates += $env:VYBORA_PRE3_ROOT }
if ($setup.ContainsKey('Pre3Root')) { $pre3Candidates += $setup['Pre3Root'] }
foreach ($c in $pre3Candidates) {
    $r = Resolve-Pre3RootPath $c
    if ($r) { $resolvedPre3 = $r; break }
}
if (-not $resolvedPre3) {
    $parent = Split-Path -Parent $repoRoot
    if ($parent) {
        $exact = Join-Path $parent 'Vybora'
        $r = Resolve-Pre3RootPath $exact
        if ($r) { $resolvedPre3 = $r }
        if (-not $resolvedPre3) {
            $sib = @(Get-ChildItem -LiteralPath $parent -Directory -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -match '(?i)pre3' -and (Test-Path -LiteralPath (Join-Path $_.FullName 'core\vodka.exe') -PathType Leaf) } |
                Select-Object -First 1)
            if ($sib.Count -gt 0) { $resolvedPre3 = $sib[0].FullName }
        }
    }
    if (-not $resolvedPre3) {
        $r = Resolve-Pre3RootPath (Get-Location).Path
        if ($r) { $resolvedPre3 = $r }
    }
}
if (-not $resolvedPre3) {
    if ($NoPrompt) {
        Write-Host 'ERRO: clone do Pre3 (core\vodka.exe) nao encontrado. Informe -Pre3Root "D:\...\Vybora".' -ForegroundColor Red
        exit 1
    }
    Write-Host ''
    Write-Host 'Vybora: nao encontrei o clone do Pre3 (vodka-rdna 1.4.2-pre.3) ao lado deste projeto.'
    for ($try = 0; $try -lt 5 -and -not $resolvedPre3; $try++) {
        $entered = Read-Host 'Informe a pasta do Pre3 (a que contem core\vodka.exe, ou o proprio vodka.exe)'
        if ($entered) {
            $r = Resolve-Pre3RootPath $entered
            if ($r) { $resolvedPre3 = $r }
            else { Write-Host "Pasta invalida: nao achei core\vodka.exe em '$entered'." -ForegroundColor Yellow }
        }
    }
    if (-not $resolvedPre3) {
        Write-Host 'ERRO: clone Pre3 nao configurado.' -ForegroundColor Red
        exit 1
    }
}
$Pre3Root = [IO.Path]::GetFullPath($resolvedPre3)

# ---------- 2) Pasta/executavel do GTA VI ----------
$resolvedTitle = ''
$titleCandidates = @()
if ($TitleExe) { $titleCandidates += $TitleExe }
if ($setup.ContainsKey('TitleExe')) { $titleCandidates += $setup['TitleExe'] }
foreach ($c in $titleCandidates) {
    $t = Resolve-TitlePath $c
    if ($t) { $resolvedTitle = $t; break }
}
if (-not $resolvedTitle) {
    $dirCandidates = @()
    if ($GameDir) { $dirCandidates += $GameDir }
    if ($env:VYBORA_GAME_DIR) { $dirCandidates += $env:VYBORA_GAME_DIR }
    if ($setup.ContainsKey('GameDir')) { $dirCandidates += $setup['GameDir'] }
    foreach ($d in $dirCandidates) {
        $t = Resolve-TitlePath $d
        if ($t) { $resolvedTitle = $t; break }
    }
}
if (-not $resolvedTitle) {
    # tenta achar uma pasta do GTA VI ao lado do clone Pre3
    $parent = Split-Path -Parent $Pre3Root
    if ($parent) {
        $near = @(Get-ChildItem -LiteralPath $parent -Directory -ErrorAction SilentlyContinue |
            Where-Object { (Test-Path -LiteralPath (Join-Path $_.FullName 'game_scarlett_master.exe') -PathType Leaf) } |
            Select-Object -First 1)
        if ($near.Count -gt 0) { $resolvedTitle = Find-TitleExe $near[0].FullName }
    }
}
if (-not $resolvedTitle) {
    if ($NoPrompt) {
        Write-Host 'ERRO: pasta do GTA VI nao configurada. Informe -GameDir "D:\...\GTA VI - KWROMS" (ou -TitleExe).' -ForegroundColor Red
        exit 1
    }
    Write-Host ''
    Write-Host 'Vybora: informe onde esta o GTA VI (pasta com game_scarlett_master.exe).'
    for ($try = 0; $try -lt 5 -and -not $resolvedTitle; $try++) {
        $entered = Read-Host 'Pasta do GTA VI (ou caminho completo do game_scarlett_master.exe)'
        if ($entered) {
            $t = Resolve-TitlePath $entered
            if ($t) { $resolvedTitle = $t }
            else { Write-Host "Nao achei game_scarlett_master.exe em '$entered'. Informe a pasta correta ou o caminho do .exe." -ForegroundColor Yellow }
        }
    }
    if (-not $resolvedTitle) {
        Write-Host 'ERRO: executavel do GTA VI nao configurado.' -ForegroundColor Red
        exit 1
    }
}
$TitleExe = [IO.Path]::GetFullPath($resolvedTitle)
$GameDir = Split-Path -Parent $TitleExe

# ---------- 3) Cache, resultados, perfil e hook ----------
if (-not $CacheDir) {
    if ($env:LARP_CACHE_DIR) { $CacheDir = $env:LARP_CACHE_DIR }
    elseif ($setup.ContainsKey('CacheDir')) { $CacheDir = $setup['CacheDir'] }
}
if (-not $CacheDir) { $CacheDir = Join-Path $Pre3Root 'cache' }
$CacheDir = [IO.Path]::GetFullPath($CacheDir)
try { New-Item -ItemType Directory -Force -Path $CacheDir | Out-Null } catch { }

if (-not $ResultsDir) {
    if ($setup.ContainsKey('ResultsDir')) { $ResultsDir = $setup['ResultsDir'] }
}
if (-not $ResultsDir) { $ResultsDir = Join-Path $repoRoot 'results' }
$ResultsDir = [IO.Path]::GetFullPath($ResultsDir)
try { New-Item -ItemType Directory -Force -Path $ResultsDir | Out-Null } catch { }

$dataDir = Join-Path $Pre3Root 'data'
if (-not $Profile) {
    if ($setup.ContainsKey('Profile')) { $Profile = $setup['Profile'] }
}
if (-not $Profile) {
    if (Test-Path -LiteralPath (Join-Path $dataDir '7952987A') -PathType Container) {
        $Profile = '7952987A'
    } else {
        $dirs = @(Get-ChildItem -LiteralPath $dataDir -Directory -ErrorAction SilentlyContinue)
        $withSettings = @($dirs | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'settings.ini') } | Select-Object -First 1)
        if ($withSettings.Count -gt 0) { $Profile = $withSettings[0].Name }
        elseif ($dirs.Count -gt 0) { $Profile = $dirs[0].Name }
        else { $Profile = '7952987A' }
    }
}
$profileDir = Join-Path $dataDir $Profile
try { New-Item -ItemType Directory -Force -Path $profileDir | Out-Null } catch { }

if (-not $PidDir) {
    if ($setup.ContainsKey('PidDir') -and $setup['PidDir']) { $PidDir = $setup['PidDir'] }
    else { $PidDir = Join-Path $env:TEMP 'VyboraPre3' }
}
try { New-Item -ItemType Directory -Force -Path $PidDir | Out-Null } catch { }

# Salva os caminhos resolvidos para nao perguntar de novo
$setupOut = @(
    '; Vybora - caminhos desta instalacao (gerado pelo launcher; pode editar)',
    ('Pre3Root=' + $Pre3Root),
    ('GameDir=' + $GameDir),
    ('TitleExe=' + $TitleExe),
    ('CacheDir=' + $CacheDir),
    ('ResultsDir=' + $ResultsDir),
    ('Profile=' + $Profile)
)
try {
    [IO.File]::WriteAllLines($setupPath, $setupOut, (New-Object System.Text.UTF8Encoding($false)))
} catch {
    Write-Warning ("Nao foi possivel salvar " + $setupPath + ": " + $_.Exception.Message)
}

# Instala/atualiza o hook nativo automaticamente em core\mods
if (Test-Path -LiteralPath $hookDll -PathType Leaf) {
    $modsDir = Join-Path $Pre3Root 'core\mods'
    $hookDest = Join-Path $modsDir 'VyboraHook.dll'
    $needCopy = $true
    if (Test-Path -LiteralPath $hookDest -PathType Leaf) {
        try {
            $h1 = (Get-FileHash -LiteralPath $hookDll -Algorithm SHA256).Hash
            $h2 = (Get-FileHash -LiteralPath $hookDest -Algorithm SHA256).Hash
            if ($h1 -eq $h2) { $needCopy = $false }
        } catch { $needCopy = $true }
    }
    if ($needCopy) {
        try {
            New-Item -ItemType Directory -Force -Path $modsDir | Out-Null
            Copy-Item -LiteralPath $hookDll -Destination $hookDest -Force
            Write-Host ("Hook Vybora instalado em " + $hookDest)
        } catch {
            Write-Warning ("Nao foi possivel instalar o hook em " + $hookDest + ": " + $_.Exception.Message)
        }
    }
} else {
    Write-Warning ("Hook nao encontrado em " + $hookDll + " (F9/F10 podem abrir o menu nativo do Pre3).")
}

$coreDir = Join-Path $Pre3Root 'core'
$core = Join-Path $coreDir 'vodka.exe'
$log = Join-Path $ResultsDir ("rdna-pre3-" + $Tag + ".log")
$ftFile = Join-Path $ResultsDir 'pre3-frametimes.log'
$setIni = Join-Path $profileDir 'settings.ini'
$launcherIni = Join-Path $profileDir 'vybora-launcher.ini'
$restartFlag = Join-Path $profileDir 'vybora-restart.flag'

Write-Host ''
Write-Host 'Vybora' -ForegroundColor Cyan
Write-Host ("  Clone Pre3 : " + $Pre3Root)
Write-Host ("  Jogo       : " + $TitleExe)
Write-Host ("  Perfil     : " + $profileDir)
Write-Host ("  Cache      : " + $CacheDir)
Write-Host ("  Resultados : " + $ResultsDir)
Write-Host ("  Overlay    : " + $overlayExe)
if (-not (Test-Path -LiteralPath $overlayExe -PathType Leaf)) {
    Write-Warning ("Overlay nao encontrado em " + $overlayExe + "; o jogo vai rodar sem o menu Vybora.")
}
if (-not (Test-Path -LiteralPath $core -PathType Leaf)) {
    Write-Host ("ERRO: vodka.exe nao encontrado em " + $core) -ForegroundColor Red
    exit 1
}
if ($SetupOnly) {
    Write-Host 'Configuracao OK (-SetupOnly). Nada foi iniciado.' -ForegroundColor Green
    exit 0
}
Write-Host ''

$baseStreamBudget = $StreamBudget
if (-not $baseStreamBudget) { $baseStreamBudget = '3000' }

while ($true) {
    # --- ambiente reiniciado a cada iteracao (F10 -> Aplicar e reiniciar) ---
    $StreamBudget = $baseStreamBudget
    Get-ChildItem env: | Where-Object { $_.Name -like 'LARP_*' -or $_.Name -like 'VYBORA_*' } | ForEach-Object { Remove-Item "env:$($_.Name)" -ErrorAction SilentlyContinue }
    # --- mesmo ambiente base do clone Pre3 ---
    $env:LARP_CACHE_DIR = $CacheDir
    $env:LARP_DATA_DIR = $dataDir
    $env:LARP_SHADER_REPLACE = Join-Path $coreDir 'shader-replace'
    $env:LARP_FSR_PATH = Join-Path $coreDir 'fsr'
    $env:LARP_FSR_VERSION = '4'
    $env:LARP_NO_MODS = '0'
    $env:LARP_RT = 'hardware'
    $env:LARP_HDR = 'off'
    $env:LARP_OVERLAY_THEME = 'preset=ember;bg=#07060d;bg-elevated=#0b0716;surface=#100b1e;surface-hover=#1c1338;border=#2a1d44;border-strong=#a855f7;fg=#f6f1ff;fg-muted=#a99cc9;fg-subtle=#7c6d9e;accent=#ff2d78;ok=#86efac;warn=#fbbf24;danger=#ff6e82'
    $env:LARP_LAZY_PIPELINES = '1'
    $env:LARP_ALIAS_OVERLAP_LIMIT = '1'
    $env:LARP_ALIAS_WRITTEN_APART = '1'
    $env:LARP_SUBRENDER_WORKERS = '6'
    $env:LARP_SEND_AS_PREPARED = '1'
    $env:LARP_SEND_AS_PREPARED_MIN_WEIGHT = '512'
    $env:LARP_SEND_AS_PREPARED_PARTS = '3'
    $prof = Join-Path (Split-Path -Parent $Pre3Root) 'bench-clone\profiles-aggressive.txt'
    if (Test-Path -LiteralPath $prof -PathType Leaf) { $env:LARP_SHADER_PROFILES = '@' + $prof }
    $env:LARP_RT_FAST_TRACE = '0'
    $env:LARP_ALIAS_DIRECT = '1'
    $env:LARP_PLACE_MOVE = '0'
    $env:LARP_ASYNC_COMPUTE = '0'
    $env:LARP_DEFER_LISTS = '1'
    $env:LARP_THIN_EARLY_PRIORITY = '1'
    $env:LARP_THIN_THREADS = '6'
    $env:LARP_RT_HOLD_FRAMES = '10'
    $env:LARP_RT_HOLD_REARM_FRAMES = '5'
    $env:LARP_RESIDENCY_ALIAS_POOL = '0'
    $env:LARP_ANTILAG = '1'
    $env:LARP_VRAM_RECOVER = '0'
    $env:LARP_SMOOTHER = '1'
    $env:LARP_PAUSE_EASE_MS = '1500'
    $env:LARP_BORDERLESS_STRETCH = '1'
    $env:LARP_POOL_LIMIT = '1'
    $env:LARP_PRESSURE_PAST_BUDGET = '0'
    $env:LARP_STREAM_SHRINK = '0'
    $env:LARP_AUTO_TEXTURES = '0'
    $env:LARP_DETAIL_GOVERNOR = '0'
    $env:LARP_KEPT_MIPS_MB = '0'
    $env:LARP_MEM_LOG = '1'
    $env:LARP_PRELOAD_NO_DEPTH = 'all'
    $env:LARP_DSTORAGE_WORKERS = '4'
    $env:LARP_VRAM_RESERVE_PCT = '85'
    $env:LARP_INFLATE_CACHE_MB = '2048'
    $env:LARP_ARENA_KEEP = '0'
    $env:LARP_IN_WORLD_PIPELINE_WORKERS = '4'
    $env:LARP_EVEN_PACING = '0'
    $env:LARP_FRAME_RATE = '60'
    # O layer pausa o FSR Frame Generation acima de 10 m/s (~36 km/h, veiculos) via fgspeed.rs;
    # 0 nunca pausa, mantendo a fluidez com a tela em movimento.
    $env:LARP_FG_PAUSE_SPEED = '0'
    $env:LARP_DLSS_PATH = Join-Path $Pre3Root 'bin\dlss'
    $env:LARP_DLSS_PRESET = 'K'
    $env:LARP_DS_TRIGGERS = '1'
    $env:LARP_PROMPTS = 'auto'
    $env:LARP_SDL_PATH = $coreDir
    # Resolucao: vybora-launcher.ini(Resolution) > settings.ini(resolution) > padrao
    $res = '1920x1080'
    if (Test-Path -LiteralPath $setIni) {
        $mRes = Select-String -Path $setIni -Pattern '^\s*resolution\s*=\s*(\d+x\d+)' | Select-Object -First 1
        if ($mRes) { $res = $mRes.Matches[0].Groups[1].Value }
    }
    # Upscaler efetivo desta execucao: settings.ini x disponibilidade real no core
    $upsReq = ''
    $fgReq = ''
    $genReq = ''
    if (Test-Path -LiteralPath $setIni) {
        $mUp = Select-String -Path $setIni -Pattern '^\s*upscaler\s*=\s*([^\s;#]+)' | Select-Object -First 1
        if ($mUp) { $upsReq = $mUp.Matches[0].Groups[1].Value.Trim().ToLowerInvariant() }
        $mFg = Select-String -Path $setIni -Pattern '^\s*frame_generation\s*=\s*([^\s;#]+)' | Select-Object -First 1
        if ($mFg) { $fgReq = $mFg.Matches[0].Groups[1].Value.Trim().ToLowerInvariant() }
        $mGen = Select-String -Path $setIni -Pattern '^\s*frame_generator\s*=\s*([^\s;#]+)' | Select-Object -First 1
        if ($mGen) { $genReq = $mGen.Matches[0].Groups[1].Value.Trim().ToLowerInvariant() }
    }
    $fsrUpOk = (Test-Path -LiteralPath (Join-Path $coreDir 'fsr\amd_fidelityfx_loader_dx12.dll') -PathType Leaf) -and (Test-Path -LiteralPath (Join-Path $coreDir 'fsr\amd_fidelityfx_upscaler_dx12.dll') -PathType Leaf)
    $fsrFgOk = (Test-Path -LiteralPath (Join-Path $coreDir 'fsr\amd_fidelityfx_loader_dx12.dll') -PathType Leaf) -and (Test-Path -LiteralPath (Join-Path $coreDir 'fsr\amd_fidelityfx_framegeneration_dx12.dll') -PathType Leaf)
    $xessUpOk = (Test-Path -LiteralPath (Join-Path $coreDir 'xess\libxess.dll') -PathType Leaf) -or (Test-Path -LiteralPath (Join-Path $coreDir 'libxess.dll') -PathType Leaf)
    $xessFgOk = (Test-Path -LiteralPath (Join-Path $coreDir 'xess\libxess_fg.dll') -PathType Leaf) -and (Test-Path -LiteralPath (Join-Path $coreDir 'xess\libxell.dll') -PathType Leaf)
    $ngxOk = (Test-Path -LiteralPath (Join-Path $coreDir '_nvngx.dll') -PathType Leaf) -or (Test-Path -LiteralPath (Join-Path $coreDir 'nvngx.dll') -PathType Leaf)
    if (-not $upsReq -or $upsReq -eq 'off') { $env:LARP_UPSCALER = 'off' }
    elseif (($upsReq -eq 'fsr' -and $fsrUpOk) -or ($upsReq -eq 'xess' -and $xessUpOk) -or ($upsReq -eq 'dlss' -and $ngxOk)) { $env:LARP_UPSCALER = $upsReq }
    elseif ($fsrUpOk) {
        $env:LARP_UPSCALER = 'fsr'
        Write-Host ("Aviso: settings.ini pede upscaler = " + $upsReq + " (indisponivel); usando fsr nesta execucao (settings.ini nao alterado).") -ForegroundColor Yellow
    } else {
        Write-Host ("Aviso: settings.ini pede upscaler = " + $upsReq + " (indisponivel) e sem FSR em core\fsr; usando o upscaler do titulo.") -ForegroundColor Yellow
    }
    # Frame generation: preserva a escolha do settings.ini. XeSS FG com os arquivos em core\xess e o
    # recomendado em AMD (evita o rastro do FSR FG em movimento); so cai para FSR FG se o gerador faltar.
    if ($fgReq -eq 'off') { $env:LARP_FRAME_GENERATION = 'off' }
    elseif (@('2x','3x','4x') -contains $fgReq) {
        $env:LARP_FRAME_GENERATION = $fgReq
        if ($genReq -eq 'xess') {
            if ($xessFgOk) { $env:LARP_FRAME_GENERATOR = 'xess' }
            elseif ($fsrFgOk) {
                $env:LARP_FRAME_GENERATOR = 'fsr'
                Write-Host 'Fluidez: settings.ini pede frame_generator = xess, mas faltam libxess_fg.dll/libxell.dll em core\xess; usando FSR FG (LARP_FRAME_GENERATOR=fsr; settings.ini nao alterado).' -ForegroundColor Yellow
            } else {
                Write-Host 'Fluidez: settings.ini pede frame_generator = xess, mas faltam libxess_fg.dll/libxell.dll em core\xess e FSR FG em core\fsr; o layer usara o gerador que conseguir.' -ForegroundColor Yellow
            }
        } elseif ($genReq -eq 'fsr') {
            if ($fsrFgOk) { $env:LARP_FRAME_GENERATOR = 'fsr' }
            elseif ($xessFgOk) {
                $env:LARP_FRAME_GENERATOR = 'xess'
                Write-Host 'Fluidez: settings.ini pede frame_generator = fsr, mas faltam DLLs em core\fsr; usando XeSS FG (LARP_FRAME_GENERATOR=xess; settings.ini nao alterado).' -ForegroundColor Yellow
            }
        } elseif ($genReq -eq 'dlss') {
            if ($ngxOk) { $env:LARP_FRAME_GENERATOR = 'dlss' }
            elseif ($xessFgOk) {
                $env:LARP_FRAME_GENERATOR = 'xess'
                Write-Host 'Fluidez: settings.ini pede frame_generator = dlss (sem NGX _nvngx.dll); usando XeSS FG (LARP_FRAME_GENERATOR=xess; settings.ini nao alterado).' -ForegroundColor Yellow
            } elseif ($fsrFgOk) {
                $env:LARP_FRAME_GENERATOR = 'fsr'
                Write-Host 'Fluidez: settings.ini pede frame_generator = dlss (sem NGX _nvngx.dll); usando FSR FG (LARP_FRAME_GENERATOR=fsr; settings.ini nao alterado).' -ForegroundColor Yellow
            }
        }
        # genReq vazio/default: nao fixa gerador; o layer escolhe o padrao (Auto = XeSS FG em AMD com os arquivos).
    }
    # Overrides salvos pelo F10 do Vybora (StreamBudget, Resolution e variaveis LARP_*)
    if (Test-Path -LiteralPath $launcherIni) {
        foreach ($line in @(Get-Content -LiteralPath $launcherIni -ErrorAction SilentlyContinue)) {
            $t = ($line -replace '^\s*[;#].*$', '').Trim()
            if (-not $t) { continue }
            $kv = $t -split '=', 2
            if ($kv.Count -ne 2) { continue }
            $k = $kv[0].Trim(); $v = $kv[1].Trim()
            if ($k -eq 'StreamBudget') { $StreamBudget = $v }
            elseif ($k -eq 'Resolution') { if ($v -match '^\d+x\d+$') { $res = $v } }
            elseif ($k -match '^LARP_[A-Z0-9_]+$') { Set-Item -Path "env:$k" -Value $v }
        }
    }
    $env:LARP_RESOLUTION = $res
    $env:STIVENLVDK_RESOLUTION = $res
    if ($Extra) {
        foreach ($par in ($Extra -split ';')) {
            if ($par -match '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$') { Set-Item -Path "env:$($Matches[1])" -Value $Matches[2] }
        }
    }
    # O overlay Vybora assume o F9/F10 (o hook em mods\ esconde as teclas do layer enquanto o overlay esta vivo)
    $env:LARP_PERF_OVERLAY = '0'
    $env:LARP_PERF_POSITION = 'right'
    if ($InputScript) { $env:LARP_INPUT_SCRIPT = $InputScript }
    # Ambiente do overlay Vybora (F9/F10)
    $env:LARP_FRAMETIMES = $ftFile
    $env:VYBORA_DATA_DIR = $profileDir
    $env:VYBORA_SETTINGS = $setIni
    $env:VYBORA_CONFIG = (Join-Path $profileDir 'vybora-overlay.ini')
    $env:VYBORA_LAUNCHER_CONFIG = $launcherIni
    $env:VYBORA_FRAMETIMES = $ftFile
    $env:VYBORA_PRE3_LOG = "$log.err"
    $env:VYBORA_PRE3_DIR = $Pre3Root
    $env:VYBORA_LAUNCHER_SCRIPT = $scriptPath
    $env:VYBORA_RESTART_FLAG = $restartFlag
    if (Test-Path -LiteralPath $restartFlag) { Remove-Item -LiteralPath $restartFlag -Force -ErrorAction SilentlyContinue }
    foreach ($f in @($log, "$log.err", $ftFile)) {
        if (Test-Path -LiteralPath $f) { Remove-Item -LiteralPath $f -Force -ErrorAction SilentlyContinue }
    }
    $ov = $null
    if (Test-Path -LiteralPath $overlayExe -PathType Leaf) {
        Get-Process -Name 'VyboraOverlay' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        $ov = Start-Process -FilePath $overlayExe -WorkingDirectory (Split-Path -Parent $overlayExe) -PassThru
        Start-Sleep -Milliseconds 350
    }
    Set-Location $coreDir
    $args_ = @('run', "`"$TitleExe`"", '--execute', '--console', 'series-s', '--stream-budget', $StreamBudget, '--', '-skipToIIS')
    $p = Start-Process -FilePath $core -ArgumentList $args_ -WorkingDirectory $coreDir -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $null = $p.Handle
    Set-Content (Join-Path $PidDir 'rdna-pre3-pid.txt') -Value $p.Id -Encoding ASCII
    $p.WaitForExit()
    Start-Sleep -Milliseconds 500
    if ($ov -and -not $ov.HasExited) { try { Stop-Process -Id $ov.Id -Force -ErrorAction SilentlyContinue } catch { } }
    if (Test-Path -LiteralPath $restartFlag) {
        Remove-Item -LiteralPath $restartFlag -Force -ErrorAction SilentlyContinue
        Get-Process -Name 'VyboraOverlay','vodka' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 900
        continue
    }
    break
}
Write-Host 'Pre3 encerrado.'

