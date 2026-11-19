param([Parameter(Mandatory = $true)][string]$Exe, [ValidateSet('host', 'client')][string]$Measured = 'host',
    [Parameter(Mandatory = $true)][string]$Label, [string[]]$Extra = @(), [Parameter(Mandatory = $true)][string]$Out,
    [int]$Warmup = 30, [int]$Window = 60)
# Uso: ./tools/Measure-NetFps.ps1 -Exe <Fracture.exe> -Measured host|client -Label <etiqueta> [-Extra @('-fracture-autowalk')] -Out <carpeta>
# Mide FPS en red (F4-05/F4-06) con foco estricto: el proceso medido en ventana normal y el otro oculto (dos ventanas
# no pueden tener foco a la vez). -Extra se pasa al cliente (carga). Nadie debe cambiar de ventana durante la corrida.
# Revisión de Codex: etiqueta única por ejecución, resumen nuevo obligatorio y la ventana debe empezar con 2/2 en el host.
$ErrorActionPreference = 'Stop'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$Label = "${Label}_$stamp"
$room = 'f406-' + [guid]::NewGuid().ToString('N').Substring(0, 10)
if (Test-Path $Out) { throw "Usa una carpeta nueva: $Out" }
New-Item -ItemType Directory -Force $Out | Out-Null
$summary = "$env:USERPROFILE\AppData\LocalLow\AxlRoss\FRACTURE\fps_${Label}_resumen.txt"
if (Test-Path $summary) { throw "Ya existe un resumen con la etiqueta $Label" }
$screen = @('-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720')
$fps = @('-fracture-fps', "$Window", '-fracture-fps-warmup', "$Warmup", '-fracture-fps-label', $Label)
$hArgs = @('-fracture-host', $room, '-fracture-report', '-logFile', "$Out\host.log") + $screen
$cArgs = @('-fracture-join', $room, '-fracture-join-delay', '2', '-fracture-report', '-logFile', "$Out\client.log") + $screen + $Extra
if ($Measured -eq 'host') { $hArgs += $fps } else { $cArgs += $fps }
$hStyle = if ($Measured -eq 'host') { 'Normal' } else { 'Hidden' }
$cStyle = if ($Measured -eq 'client') { 'Normal' } else { 'Hidden' }
$h = Start-Process $Exe -ArgumentList $hArgs -WindowStyle $hStyle -PassThru
$c = $null
try {
    $t = [DateTime]::UtcNow.AddSeconds(45)
    while (-not ((Test-Path "$Out\host.log") -and (Select-String "$Out\host.log" -Pattern '\] Playing' -Quiet))) {
        if ([DateTime]::UtcNow -gt $t -or $h.HasExited) { throw 'El host no llegó a Playing' }; Start-Sleep -Milliseconds 300
    }
    $c = Start-Process $Exe -ArgumentList $cArgs -WindowStyle $cStyle -PassThru
    $t = [DateTime]::UtcNow.AddSeconds($Warmup + $Window + 60)
    while (-not (Test-Path $summary)) {
        if ([DateTime]::UtcNow -gt $t -or $h.HasExited -or $c.HasExited) { throw 'Sin resumen nuevo: corrida incompleta' }
        Start-Sleep -Milliseconds 500
    }
    Start-Sleep 2
} finally {
    foreach ($p in @($c, $h)) { if ($null -ne $p -and -not $p.HasExited) { $p.Kill(); $p.WaitForExit() } }
}
$log = if ($Measured -eq 'host') { "$Out\host.log" } else { "$Out\client.log" }
$lines = Get-Content $log
$start = ($lines | Select-String -Pattern '^\[FPS\] midiendo' | Select-Object -First 1).LineNumber
$end = ($lines | Select-String -Pattern '^\[FPS\] etiqueta=' | Select-Object -Last 1).LineNumber
if (-not $end) { $end = $lines.Count }
$sessions = $lines | Select-String -Pattern 'jugadores \d/2'
# 3.ª revisión de Codex: el estado vigente al empezar debe ser 2/2 y no puede perderse hasta exportar el resumen.
$current = $sessions | Where-Object { $_.LineNumber -lt $start } | Select-Object -Last 1
$lost = $sessions | Where-Object { $_.LineNumber -gt $start -and $_.LineNumber -le $end -and $_.Line -notmatch 'jugadores 2/2' }
$ok = $start -and $current -and ($current.Line -match 'jugadores 2/2') -and -not $lost
"etiqueta_unica=$Label sala=$room 2/2_antes_de_medir=$(if ($ok) { 'si' } else { 'NO' })"
Get-Content $summary
foreach ($f in 'host.log', 'client.log') {
    "--$f errores: " + (Select-String "$Out\$f" -Pattern 'Exception|\[Error' | Measure-Object).Count
    (Select-String "$Out\$f" -Pattern 'RTT' | Select-Object -Last 1).Line
}
if (-not $ok) { throw 'La ventana no empezó con 2/2: repetir' }
if ((Get-Content -LiteralPath $summary -Raw) -notmatch '\bvalida=si\b') { throw 'Ventana FPS no valida: repetir' }
