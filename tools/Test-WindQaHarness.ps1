<# Pruebas puras del clasificador; datos sintéticos identificados, jamás evidencia de gameplay. #>
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$qaTools=$PSScriptRoot
if(!$qaTools){$qaTools=Join-Path (Get-Location).Path 'tools'}
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $qaTools 'WindQa.Common.ps1'))))
if(Test-Path -LiteralPath $OutputDirectory){throw 'Usa una carpeta nueva para pruebas sintéticas'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$folder=(Resolve-Path -LiteralPath $OutputDirectory).Path
$script:passed=0
function Assert-PureWQ([bool]$Ok,[string]$Message){if(!$Ok){throw $Message};++$script:passed}
Check-WQ Synthetic missing $false $true 'sintético'
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'SIN EVIDENCIA') 'Ausencia nunca debe pasar'
Check-WQ Synthetic observed-bad $true $false 'sintético'
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'FALLA') 'Contradicción observada debe fallar'
Check-WQ Synthetic observed-good $true $true 'sintético'
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'PASA') 'Evidencia válida debe pasar'
$summary=@(Export-WQ $folder @('Synthetic','MissingCase'))
Assert-PureWQ ($summary[0].resultado -eq 'FALLA') 'FALLA tiene precedencia'
Assert-PureWQ ($summary[1].resultado -eq 'SIN EVIDENCIA') 'Caso sin resultados no pasa'
$script:WindVerdicts.Clear()
Compare-SnapshotsWQ Missing $folder
Motion-WQ Missing $folder
Assert-PureWQ (@($script:WindVerdicts | Where-Object resultado -ne 'SIN EVIDENCIA').Count -eq 0) 'Logs ausentes no pasan'
$row=[ordered]@{eventName='tick';epoch=1;snapshotTick=1;tick=1;dt=.02;remoteRenderTime=.02;
    currents=@(@{catalog=4;effect=1;start=1;end=151});cooldowns=@(@{player=1;ready=201});bodies=@();detail=''}
$hostRows=@();$clientRows=@()
for($i=1;$i -le 4;$i++){
    $row.tick=$i;$row.snapshotTick=$i
    $hostRows+=($row | ConvertTo-Json -Depth 7 -Compress)
    $row.eventName='snapshot';$clientRows+=($row | ConvertTo-Json -Depth 7 -Compress);$row.eventName='tick'
}
$hostRows | Set-Content -LiteralPath (Join-Path $folder 'Host.jsonl') -Encoding UTF8
$clientRows | Set-Content -LiteralPath (Join-Path $folder 'Cliente.jsonl') -Encoding UTF8
$script:WindVerdicts.Clear();Compare-SnapshotsWQ Match $folder
Assert-PureWQ ($script:WindVerdicts[0].resultado -eq 'PASA') 'Snapshots iguales deben concordar'
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'SIN EVIDENCIA') 'Sin poses alineadas no inferir velocidades'
$clientRows=foreach($line in $clientRows){$value=$line | ConvertFrom-Json;$value.currents[0].end=999;$value | ConvertTo-Json -Depth 7 -Compress}
$clientRows | Set-Content -LiteralPath (Join-Path $folder 'Cliente.jsonl') -Encoding UTF8
$script:WindVerdicts.Clear();Compare-SnapshotsWQ Mismatch $folder
Assert-PureWQ ($script:WindVerdicts[0].resultado -eq 'FALLA') 'Fin original distinto debe fallar'
foreach($errorValue in '0','0.02','NaN'){
    $rows=1..4 | ForEach-Object {@{eventName='motion';detail="catalog=4;error=$errorValue;yError=0"} | ConvertTo-Json -Compress}
    $rows | Set-Content -LiteralPath (Join-Path $folder 'Host.jsonl') -Encoding UTF8
    $script:WindVerdicts.Clear();Motion-WQ Motion $folder
    $expected=if($errorValue -eq '0'){'PASA'}else{'FALLA'}
    Assert-PureWQ ($script:WindVerdicts[0].resultado -eq $expected) "Comparación numérica incorrecta: $errorValue"
}
Assert-PureWQ ((Quote-WQ 'C:\a b\') -eq '"C:\a b\\"') 'Escapado Windows de barra final'
Assert-PureWQ ((Distance-WQ ([pscustomobject]@{x=[double]::NaN;y=0;z=0}) ([pscustomobject]@{x=0;y=0;z=0})) -eq [double]::PositiveInfinity) 'NaN no pasa como velocidad igual'
$a=[pscustomobject]@{actors=@([pscustomobject]@{player=1;life=1;pushReady=0;gravityReady=0;resultTick=0;windVersion=1;magneticVersion=0;position=1})}
$signature=AbilitySignature-WQ $a
$a.actors[0].position=999
Assert-PureWQ ((AbilitySignature-WQ $a) -ceq $signature) 'No confundir movimiento del avatar con otra habilidad'
$a.actors[0].pushReady=100
Assert-PureWQ ((AbilitySignature-WQ $a) -cne $signature) 'Detectar una aplicación inesperada de empuje'
$first=Send-WQ $folder Host @{action='shot';tick=100;seconds=.35;yaw=-23.5;pitch=8} -NoWait
$second=Send-WQ $folder Host @{action='reset';tick=120;ability='Magnetism'} -NoWait
$command=Get-Content -LiteralPath (Join-Path $folder 'Host.command.json') -Raw | ConvertFrom-Json
Assert-PureWQ ($first -eq 1 -and $second -eq 2 -and $command.id -eq 2 -and $command.action -eq 'reset') 'Ids monotónicos y orden atómica'
@{id=2;done=$true;errors=0;failure='';ready=$true} | ConvertTo-Json |
    Set-Content -LiteralPath (Join-Path $folder 'Host.state.json') -Encoding UTF8
$ack=Wait-CommandWQ $folder Host 2
Assert-PureWQ ($ack.id -eq 2) 'Esperar ack de la orden exacta'
$writer=New-Object IO.StreamWriter((Join-Path $folder 'Host.jsonl'),$false)
try{
    $writer.WriteLine('{"eventName":"synthetic_complete"}');$writer.Write('{"eventName":"partial"');$writer.Flush()
    $read=@(Rows-WQ $folder Host)
    Assert-PureWQ ($read.Count -eq 1 -and $read[0].eventName -eq 'synthetic_complete') 'Lectura compartida de escritor vivo y última línea parcial'
}finally{$writer.Dispose()}
"PASA $script:passed comprobaciones puras PowerShell; entradas SINTETICAS, sin Player."
