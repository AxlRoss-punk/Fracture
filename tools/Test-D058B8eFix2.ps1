# Regresión del sondeo y watchdog B8e-fix2. No abre Unity ni Players.
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'CampaignQa.Common.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'D058Qa.Common.ps1'))))
if (!$OutputDirectory) {$OutputDirectory=Join-Path $repo ('QA_Salida/Codex/D-058/B8e-fix2-'+[guid]::NewGuid().ToString('N'))}
$out=Resolve-QaOutput $repo $OutputDirectory
Require (!(Test-Path -LiteralPath $out)) 'Usar una carpeta nueva de pruebas'
$null=New-Item -ItemType Directory -Path $out
$checks=[Collections.Generic.List[string]]::new()
function Check([bool]$Ok,[string]$Name) {Require $Ok $Name;$checks.Add($Name)}
function Reject([scriptblock]$Action,[string]$Pattern,[string]$Name) {
    $message=''
    try {& $Action} catch {$message=$_.Exception.Message}
    Check ($message -match $Pattern) $Name
}
$cursor=New-D058LogCursor (Join-Path $out 'append.log')
$writer=$null
try {
    Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))
    Check ($cursor.rows.Count -eq 0) 'Log aún ausente no inventa muestras'
    $writer=[IO.FileStream]::new($cursor.path,[IO.FileMode]::Create,[IO.FileAccess]::Write,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
    function Append([string]$Text) {$b=[Text.Encoding]::UTF8.GetBytes($Text);$writer.Write($b,0,$b.Length);$writer.Flush()}
    Append "[QA-D058-Closure-Auto-Capabilities] b8e-v1`r`n"
    Append '[QA-D058-Closure] {"label":"start","frame":1'
    Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))
    Check ($cursor.autoReady -and $cursor.rows.Count -eq 0) 'Capacidad y línea parcial conservadas con escritor abierto'
    Append "}`r`n"
    Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))
    Check ($cursor.rows.Count -eq 1 -and $cursor.labels.start -eq 1) 'Completar línea produce una sola muestra'
    $read=$cursor.bytes
    1..20 | ForEach-Object {Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))}
    Check ($cursor.bytes -eq $read -and $cursor.rows.Count -eq 1) 'Sondear EOF no relee ni duplica órdenes'
    foreach ($cycle in 1..10) {Append ('[QA-D058-Closure] {"label":"auto-menu","frame":'+$cycle+"}`n")}
    Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))
    Check ($cursor.labels.'auto-menu' -eq 10 -and $cursor.labels.start -eq 1 -and $cursor.rows.Count -eq 2 -and $cursor.rows[1].frame -eq 10) 'Diez órdenes conservan su recuento y solo dos muestras en memoria'
    Append "[QA-Campaign-Error] Error: fallo observado`n"
    Reject {Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))} 'Error en Player' 'Errores de Player abortan durante el sondeo'
} finally {if ($writer) {$writer.Dispose()};if ($cursor.reader) {$cursor.reader.Dispose()}}
$cursor=New-D058LogCursor (Join-Path $out 'flood.log')
$stream=[IO.File]::Create($cursor.path);$stream.SetLength(134217729);$stream.Dispose()
try {Reject {Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(10))} '128 MiB' 'Inundación de build antigua falla antes de cargar el log'}
finally {if ($cursor.reader) {$cursor.reader.Dispose()}}
$cursor=New-D058LogCursor (Join-Path $out 'many-snapshots.log')
$sample='[QA-D058-Closure] {"label":"phase","world":"'+('x'*512)+'"}'
$lines=New-Object string[] 10000
for ($i=0;$i -lt $lines.Length;$i++) {$lines[$i]=$sample}
[IO.File]::WriteAllLines($cursor.path,$lines)
try {
    $deadline=[DateTime]::UtcNow.AddSeconds(20)
    Update-D058LogCursor $cursor $deadline
    Check ($cursor.labels.phase -gt 0 -and $cursor.labels.phase -lt 10000) 'Un sondeo limita el volumen procesado aunque el log siga creciendo'
    Update-D058LogCursor $cursor $deadline
    Check ($cursor.labels.phase -eq 10000 -and $cursor.rows.Count -eq 2) 'Diez mil snapshots no acumulan diez mil objetos de PowerShell'
} finally {if ($cursor.reader) {$cursor.reader.Dispose()}}
Reject {Wait-D058Condition {Start-Sleep -Milliseconds 150;$true} @() ([DateTime]::UtcNow.AddSeconds(10)) ([DateTime]::UtcNow.AddMilliseconds(50)) 'lenta'} 'Timeout global' 'Condición tardía falla aunque devuelva true'
Reject {Wait-D058Condition {$false} @() ([DateTime]::UtcNow.AddMilliseconds(50)) ([DateTime]::UtcNow.AddSeconds(10)) 'paso'} 'Timeout: paso' 'Timeout local de paso conservado'

$children=@();$job=$null
try {
    $shell=(Get-Process -Id $PID).Path
    foreach ($i in 1..3) {$children+=Start-Process -FilePath $shell -WindowStyle Hidden -ArgumentList '-NoProfile -Command "Start-Sleep -Seconds 30"' -PassThru}
    $registry=Join-Path $out 'owned-processes.txt';$signal=Join-Path $out 'case-timeout.txt'
    # El tercero simula un PID reutilizado: StartTime diferente, nunca debe cerrarse.
    [IO.File]::WriteAllLines($registry,[string[]]@(
        (''+$children[0].Id+'|'+$children[0].StartTime.ToUniversalTime().Ticks),
        (''+$children[1].Id+'|'+$children[1].StartTime.ToUniversalTime().Ticks),
        (''+$children[2].Id+'|'+($children[2].StartTime.ToUniversalTime().Ticks-1))))
    $job=Start-D058CaseWatchdog $registry $signal ([DateTime]::UtcNow.AddSeconds(5))
    # El hilo principal no llama a Wait-D058Condition ni lee logs durante la espera.
    $null=Wait-Job $job -Timeout 20
    Receive-Job $job -ErrorAction Stop
    Check ($job.State -eq 'Completed' -and (Test-Path $signal)) 'Watchdog independiente señala timeout sin sondeo principal'
    Check ($children[0].HasExited -and $children[1].HasExited) 'Watchdog mata los dos procesos propios'
    Check (!$children[2].HasExited) 'Watchdog respeta StartTime de PID reutilizado'
} finally {
    foreach ($child in $children) {if (!$child.HasExited) {$child.Kill();$null=$child.WaitForExit(5000)}}
    if ($job) {Stop-Job $job;Remove-Job $job}
}
# Ejercitar también el motor real y su finally, sustituyendo exclusivamente Launch
# por un proceso inerte. Se acorta el rango CLI solo en esta copia en memoria.
$source=[IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1'))
$fakeLaunch=@'
Import-D058ClosureContract $repo
function Launch([string[]]$Arguments) {
    Start-Process -FilePath (Get-Process -Id $PID).Path -WindowStyle Hidden -ArgumentList '-NoProfile -Command "Start-Sleep -Seconds 30"' -PassThru
}
'@
$source=$source.Replace('Import-D058ClosureContract $repo',$fakeLaunch).Replace('[ValidateRange(60,3600)]','[ValidateRange(1,3600)]')
$engine=[scriptblock]::Create($source)
$engineOut=Join-Path $out 'timeout-case'
Reject {& $engine -Scenario Q6b -Auto -Mode 1P -Build (Get-Process -Id $PID).Path -OutputDirectory $engineOut -TimeoutSeconds 2 | Out-Null} 'B8b incompleto' 'Motor termina y rechaza el caso agotado'
$run=Get-Content (Join-Path $engineOut 'd058-closure-run.json') -Raw | ConvertFrom-Json
$result=Get-Content (Join-Path $engineOut 'd058-closure-result.json') -Raw | ConvertFrom-Json
Check ($run.cases[0].failure -match 'Timeout global' -and $run.cases[0].endUtcTicks -gt 0 -and $result.result -eq 'SIN EVIDENCIA / FALLA') 'Timeout persistido como FALLA en manifiesto y resultado'
Check ($run.cases[0].launches[0].arguments -cnotcontains '-fracture-report') 'Lanzamiento D058 no activa el informe QA-N1 legado'
$alive=$false
try {$p=[Diagnostics.Process]::GetProcessById($run.cases[0].launches[0].pid);$alive=!$p.HasExited} catch [ArgumentException] {}
Check (!$alive) 'Finally del motor cierra el proceso del caso agotado'
[ordered]@{evidenceKind='harness-regression-no-player';passed=$checks.Count;checks=$checks} |
    ConvertTo-Json -Depth 4 | Set-Content (Join-Path $out 'tests.json') -Encoding UTF8
Write-Output "$($checks.Count) comprobaciones PASA: $out/tests.json"
