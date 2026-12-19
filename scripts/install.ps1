param(
    [string]$Pre3Root = '',
    [string]$LauncherScript = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$hook = Join-Path $dist 'VyboraHook.dll'
$exe = Join-Path $dist 'VyboraOverlay.exe'
if (-not (Test-Path -LiteralPath $hook)) { throw "Hook nao encontrado: $hook (rode scripts\build.ps1)" }
if (-not (Test-Path -LiteralPath $exe)) { throw "Overlay nao encontrado: $exe (rode scripts\build.ps1)" }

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
    if ((Split-Path -Leaf $full) -ieq 'core' -and (Test-Path -LiteralPath (Join-Path $full 'vodka.exe') -PathType Leaf)) { return (Split-Path -Parent $full) }
    return ''
}

$resolved = ''
$cands = @()
if ($Pre3Root) { $cands += $Pre3Root }
if ($env:VYBORA_PRE3_ROOT) { $cands += $env:VYBORA_PRE3_ROOT }
$parent = Split-Path -Parent $root
if ($parent) { $cands += (Join-Path $parent 'Vybora') }
if (Test-Path -LiteralPath (Join-Path $root 'vybora-setup.ini')) {
    foreach ($line in @(Get-Content -LiteralPath (Join-Path $root 'vybora-setup.ini') -ErrorAction SilentlyContinue)) {
        if ($line -match '^\s*Pre3Root\s*=\s*(.+?)\s*$') { $cands += $Matches[1] }
    }
}
foreach ($c in $cands) { $r = Resolve-Pre3RootPath $c; if ($r) { $resolved = $r; break } }
if (-not $resolved) { throw 'Clone Pre3 nao encontrado. Informe -Pre3Root "D:\...\Vybora" (pasta com core\vodka.exe).' }
$Pre3Root = $resolved
$core = Join-Path $Pre3Root 'core'
$mods = Join-Path $core 'mods'
New-Item -ItemType Directory -Force -Path $mods | Out-Null
Copy-Item -LiteralPath $hook -Destination (Join-Path $mods 'VyboraHook.dll') -Force
$legacyHook = Join-Path $mods 'VyboraPre3Hook.dll'
if (Test-Path -LiteralPath $legacyHook) { Remove-Item -LiteralPath $legacyHook -Force -ErrorAction SilentlyContinue }
Write-Host "Hook instalado em $(Join-Path $mods 'VyboraHook.dll')"
Write-Host "Overlay: $exe"
if (-not $LauncherScript -and $parent) { $LauncherScript = Join-Path $parent 'automacao\run-rdna-pre3.ps1' }
if ($LauncherScript -and (Test-Path -LiteralPath $LauncherScript)) {
    Write-Host "Launcher local detectado: $LauncherScript"
}
Write-Host 'Para usar em qualquer pasta, rode Vybora.cmd na raiz do projeto (ele instala o hook sozinho).'
