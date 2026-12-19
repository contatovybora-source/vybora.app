param(
    [string]$ZigPath = '',
    [switch]$SkipHook
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

# 1) C# overlay (.NET Framework 4.x, csc 4.8 — C# 5)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) nao encontrado' }
$iconArg = ''
$icon = Join-Path $root 'assets\vybora.ico'
if (Test-Path -LiteralPath $icon) { $iconArg = "/win32icon:$icon" }
$outExe = Join-Path $dist 'VyboraOverlay.exe'
Write-Host "Compilando $outExe"
& $csc /nologo /target:winexe /unsafe+ /optimize+ /codepage:65001 $iconArg /out:$outExe `
    /recurse:"$root\src\VyboraOverlay\*.cs" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll
if ($LASTEXITCODE -ne 0) { throw 'falha ao compilar o overlay' }

# 1b) Portable GUI launcher (.NET Framework WinForms, sem instalador)
$outLauncher = Join-Path $dist 'Vybora.exe'
Write-Host "Compilando $outLauncher"
& $csc /nologo /target:winexe /optimize+ /codepage:65001 $iconArg /out:$outLauncher `
    /recurse:"$root\src\VyboraLauncher\*.cs" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll
if ($LASTEXITCODE -ne 0) { throw 'falha ao compilar o launcher portatil' }
Copy-Item -LiteralPath $outLauncher -Destination (Join-Path $root 'Vybora.exe') -Force
foreach ($legacy in 'VyboraPre3Overlay.exe','VyboraPre3Hook.dll','VyboraPre3Launcher.exe') {
    $lp = Join-Path $dist $legacy
    if (Test-Path -LiteralPath $lp) { Remove-Item -LiteralPath $lp -Force -ErrorAction SilentlyContinue }
}
$legacyRoot = Join-Path $root 'VyboraPre3Launcher.exe'
if (Test-Path -LiteralPath $legacyRoot) { Remove-Item -LiteralPath $legacyRoot -Force -ErrorAction SilentlyContinue }

# 2) Native hook DLL (freestanding x64, sem CRT)
if (-not $SkipHook) {
    $zig = $ZigPath
    if (-not $zig -and (Test-Path (Join-Path $root 'tools\zig.exe'))) { $zig = Join-Path $root 'tools\zig.exe' }
    if (-not $zig) { $cmd = Get-Command zig -ErrorAction SilentlyContinue; if ($cmd) { $zig = $cmd.Source } }
    if (-not $zig) {
        Write-Warning 'zig nao encontrado; mantendo dist\VyboraHook.dll existente (use -ZigPath para recompilar o hook)'
    } else {
        $outDll = Join-Path $dist 'VyboraHook.dll'
        Write-Host "Compilando $outDll"
        & $zig cc -target x86_64-windows-gnu -shared -O2 -s -nostdlib -fno-stack-protector `
            '-Wl,-e,DllMainCRTStartup' -o $outDll (Join-Path $root 'src\VyboraHook\VyboraHook.c') -lkernel32
        if ($LASTEXITCODE -ne 0) { throw 'falha ao compilar o hook nativo' }
        Remove-Item (Join-Path $dist 'VyboraHook.lib') -Force -ErrorAction SilentlyContinue
    }
}
Write-Host 'Build concluido:'
Get-ChildItem $dist | Select-Object Length, Name | Format-Table -AutoSize
