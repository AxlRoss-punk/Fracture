param([string]$Exe = '.\Builds\F5-N1\Fracture.exe', [int]$Warmup = 30, [int]$Window = 60, [switch]$SoloIndividual)
# Uso (con el Editor de Unity CERRADO, desde la carpeta del proyecto):
#   powershell -ExecutionPolicy Bypass -File .\tools\Medir-FPS-N1.ps1 [-Exe <Fracture.exe>]
# Mide FPS de N1 en tres ventanas: individual, host 2P y cliente 2P (cada una con foco propio, ~2 min).
# Nadie debe tocar el teclado, el ratón ni cambiar de ventana mientras corre. Salida en QA_Salida\FPS\<fecha>\.
# Con el Editor abierto, incluso el respaldo del MVP muestra ~1 tirón de 0,5 s por segundo: por eso se rechaza.
$ErrorActionPreference = 'Stop'
if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) { throw 'Cierra el Editor de Unity antes de medir (Unity.exe sigue abierto).' }
$exePath = (Resolve-Path -LiteralPath $Exe).Path
$root = Join-Path (Get-Location).Path ("QA_Salida\FPS\" + (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Force $root | Out-Null
$data = "$env:USERPROFILE\AppData\LocalLow\AxlRoss\FRACTURE"

# 1) Individual: N1 desde el menú con -fracture-individual, ventana 1280x720 con foco.
$label = 'n1_1p_' + (Get-Date -Format 'yyyyMMdd_HHmmss')
$summary = Join-Path $data "fps_${label}_resumen.txt"
$args1 = @('-fracture-individual', '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
    '-fracture-fps', "$Window", '-fracture-fps-warmup', "$Warmup", '-fracture-fps-label', $label, '-logFile', "$root\individual.log")
Write-Host "Individual: $($Warmup + $Window) s. No toques nada."
$p = Start-Process $exePath -ArgumentList $args1 -PassThru
try {
    $t = [DateTime]::UtcNow.AddSeconds($Warmup + $Window + 60)
    while (-not (Test-Path $summary)) {
        if ([DateTime]::UtcNow -gt $t -or $p.HasExited) { throw 'Individual: sin resumen nuevo (corrida incompleta)' }
        Start-Sleep -Milliseconds 500
    }
    Start-Sleep 2
} finally { if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit() } }
Copy-Item $summary $root
if ((Get-Content -LiteralPath $summary -Raw) -notmatch '\bvalida=si\b') { throw 'Individual: ventana FPS no valida' }
"== Individual"; Get-Content $summary
"errores: " + (Select-String "$root\individual.log" -Pattern 'Exception|\[Error' | Measure-Object).Count
if ($SoloIndividual) { return }

# 2) y 3) Cooperativo: reutiliza Measure-NetFps (foco estricto en el proceso medido; exige 2/2 durante la ventana).
$net = [IO.File]::ReadAllText((Join-Path (Get-Location).Path 'tools\Measure-NetFps.ps1'))
foreach ($rol in 'host', 'client') {
    Write-Host "Cooperativo, se mide el $rol. No toques nada."
    "== $rol 2P"
    & ([scriptblock]::Create($net)) -Exe $exePath -Measured $rol -Label "n1_2p_$rol" -Out "$root\$rol" -Warmup $Warmup -Window $Window
}
"Listo. Devuelve la carpeta $root (o este texto) a Claude."
