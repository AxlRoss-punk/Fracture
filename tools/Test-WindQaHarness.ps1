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

# Estados de arranque/retiro, null y reemplazo compartido no equivalen a un catálogo listo.
Assert-PureWQ ($null -eq (Body-WQ $null 4)) 'Estado null tolerado'
Assert-PureWQ ($null -eq (Body-WQ ([pscustomobject]@{ready=$false}) 4)) 'Estado sin bodies tolerado'
foreach($bodyField in '',',"bodies":null',',"bodies":[]'){
    ('{"id":3,"done":true,"errors":0,"failure":"","ready":true'+$bodyField+'}') |
        Set-Content -LiteralPath (Join-Path $folder 'Host.state.json') -Encoding UTF8
    $state=Read-WQ $folder Host
    Assert-PureWQ ($state.ready -and @($state.bodies).Count -eq 0 -and $null -eq (Body-WQ $state 4)) 'Catálogo ausente nunca listo ni excepción'
}
'{"tick":940,"inputTick":944,"ready":true,"bodies":[{"catalog":4}]}' |
    Set-Content -LiteralPath (Join-Path $folder 'Host.state.json') -Encoding UTF8
Assert-PureWQ ((Body-WQ (Read-WQ $folder Host) 4).catalog -eq 4) 'Recuperar catálogo tras estado parcial'
'{' | Set-Content -LiteralPath (Join-Path $folder 'Host.state.json') -Encoding UTF8
$null=Send-WQ $folder Host @{action='move'} -NoWait
$command=Get-Content -LiteralPath (Join-Path $folder 'Host.command.json') -Raw | ConvertFrom-Json
Assert-PureWQ ($command.tick -eq 0) 'Lectura concurrente fallida deja programación local explícita, sin cita obsoleta'
# Comprobar serialización sin esperar un Player, sustituyendo solo el transporte.
$originalSend=${function:Send-WQ}
function Send-WQ([string]$Folder,[string]$Role,[hashtable]$Command){$script:lastRoute=$Command}
try {
    Route-WQ $folder Host Suma-Cliente
    Assert-PureWQ ($script:lastRoute.waypoints.Count -eq 1 -and $script:lastRoute.waypoints[0].x -eq 5.25 -and $script:lastRoute.waypoints[0].z -eq -8) 'Ruta de un punto conserva array Vector3'
    Route-WQ $folder Host N2R1-4
    Assert-PureWQ ($script:lastRoute.waypoints.Count -eq 8 -and $script:lastRoute.route -eq 'N2R1-4') 'Ruta completa en una orden, identidad diagnóstica'
}finally{Set-Item Function:Send-WQ $originalSend}
$null=Send-WQ $folder Host $script:lastRoute -NoWait
$serializedRoute=Get-Content -LiteralPath (Join-Path $folder 'Host.command.json') -Raw | ConvertFrom-Json
Assert-PureWQ ($serializedRoute.waypoints.Count -eq 8 -and $serializedRoute.waypoints[2].z -eq 20 -and $serializedRoute.waypoints[7].x -eq 0) 'JSON mantiene coordenadas de toda la ruta sin truncar profundidad'

# Geometría XZ leída de YAML; aproximación conservadora de cápsula (.5), skin (.08) y llegada (.2).
# No reemplaza PhysX. Estos checks detectan cruces de los obstáculos concretos que bloquearon r4.
$sandbox=@(@(0,-13,4,1.5),@(10,-9,3.5,3.5),@(-10,-9,3.5,3.5),@(0,-10.3,.7,.2),@(0,-3,3,.3),
    @(-4.6,-5,.5,.5),@(4.5,-1.7,.5,.5),@(6.5,-2,.75,.75),@(10,6,1,1),@(0,6,3,3))
$n2=@(@(2,10,.5,.5),@(-2,10,.5,.5),@(-1,25,.5,.5),@(0,33,.75,.75),@(3,34.5,1,1),
    @(-11.5,18,.5,.3),@(7,18,5,.3),@(2,22,3,.3),@(-7,26.75,.3,6.25),@(-4,30.7,2,.3),@(8,30,2,3))
function Assert-RouteWQ([string]$Name,[double[]]$Start,$Obstacles,[double[]]$Peer){
    $from=$Start;$clear=$true
    foreach($point in $script:WindRoutes[$Name]){
        $steps=[int][math]::Ceiling([math]::Sqrt([math]::Pow($point[0]-$from[0],2)+[math]::Pow($point[1]-$from[1],2))/.05)+1
        for($k=0;$k -le $steps;$k++){
            $x=$from[0]+($point[0]-$from[0])*$k/$steps;$z=$from[1]+($point[1]-$from[1])*$k/$steps
            foreach($box in $Obstacles){if([math]::Abs($x-$box[0]) -lt $box[2]+.78 -and [math]::Abs($z-$box[1]) -lt $box[3]+.78){$clear=$false}}
            if($Peer -and [math]::Sqrt([math]::Pow($x-$Peer[0],2)+[math]::Pow($z-$Peer[1],2)) -lt 1.4){$clear=$false}
        }
        $from=$point
    }
    Assert-PureWQ $clear "Ruta $Name cruza obstáculo o compañero (geometría estática aproximada)"
}
Assert-RouteWQ Suma-Cliente-stage @(5,-14) $sandbox @(7,-14)
Assert-RouteWQ Suma-Host-spawn @(7,-14) $sandbox @(5.25,-6)
Assert-RouteWQ Suma-Host-spawn @(9,-14) $sandbox @(5.25,-6)
Assert-RouteWQ Suma-Cliente @(5.25,-6) $sandbox @(3,-8)
Assert-RouteWQ Oposicion-Cliente @(5.25,-8) $sandbox @(3,-8)
Assert-RouteWQ Oposicion-Host @(3,-8) $sandbox @(6.5,1)
Assert-RouteWQ Suma-Host-return @(6.5,-4.25) $sandbox @(5,-14)
Assert-RouteWQ Suma-Cliente @(5,-14) $sandbox @(3,-8)
Assert-RouteWQ W7-reentrada @(5,-14) $sandbox @(6.5,-4.25)
Assert-RouteWQ W7-reentrada @(7,-14) $sandbox @(6.5,-4.25)
Assert-RouteWQ W7-reentrada @(9,-14) $sandbox @(6.5,-4.25)
Assert-RouteWQ Suma-Cliente-spawn @(7,-14) $sandbox @(3,-8)
Assert-RouteWQ W9-park-Cliente @(5,-14) $sandbox @(7,-14)
foreach($peer in @(@(3,-6),@(7,-14))){
    Assert-RouteWQ W9-2 @(5.25,-14) $sandbox $peer
    Assert-RouteWQ W9-4-desde2 @(-4.6,-10) $sandbox $peer
    Assert-RouteWQ W9-5 @(6.5,-4.25) $sandbox $peer
    Assert-RouteWQ W9-4-desde5 @(10,1) $sandbox $peer
}
Assert-RouteWQ N2R1-4 @(-2,3) $n2 @(2,3)
Assert-RouteWQ N2R1-4 @(2,3) $n2 @(-2,3)

$originalReady=${function:Ready-WQ};$originalRoute=${function:Route-WQ}
function Ready-WQ([string]$Folder,[string]$Role){$script:poses[$Role]}
function Route-WQ([string]$Folder,[string]$Role,[string]$Name){
    $peer=if($Role -eq 'Host'){'Cliente'}else{'Host'}
    $p=$script:poses[$Role].feet;$q=$script:poses[$peer].feet
    Assert-RouteWQ $Name @($p.x,$p.z) $sandbox @($q.x,$q.z)
    $last=$script:WindRoutes[$Name][-1];$p.x=$last[0];$p.z=$last[1]
}
try {
    foreach($scenario in @(@(7,-14,5,-14),@(5,-14,9,-14),@(6.5,-4.25,7,-14),@(3,-8,5.25,-8))){
        $script:poses=@{Host=[pscustomobject]@{feet=[pscustomobject]@{x=$scenario[0];y=0;z=$scenario[1]}};
            Cliente=[pscustomobject]@{feet=[pscustomobject]@{x=$scenario[2];y=0;z=$scenario[3]}}}
        Suma-WQ $folder
        Assert-PureWQ ($script:poses.Host.feet.x -eq 3 -and $script:poses.Host.feet.z -eq -8 -and $script:poses.Cliente.feet.x -eq 5.25 -and $script:poses.Cliente.feet.z -eq -8) 'Suma prepara ambos roles tras spawn, R con B/C intercambiados o reentrada'
    }
}finally{Set-Item Function:Ready-WQ $originalReady;Set-Item Function:Route-WQ $originalRoute}

function Synthetic-MotionWQ([double]$Rate=0,[double]$Offset=0,[double]$Jitter=0){
    $hostData=@();$clientData=@()
    for($i=0;$i -le 80;$i++){
        $time=$i*.02
        $body=@{catalog=4;networkId=33;position=@{x=0;y=0;z=2*$time};poseVelocityValid=$true;poseVelocity=@{x=0;y=0;z=2}}
        $r=@{eventName='tick';epoch=1;tick=$i;snapshotTick=$i;dt=.02;remoteRenderTime=$time;
            currents=@(@{catalog=4;start=0;end=100});cooldowns=@();bodies=@($body)}
        $hostData+=($r | ConvertTo-Json -Depth 8 -Compress | ConvertFrom-Json)
        if($i -le 64 -and $i%2 -eq 0){
            $r.eventName='snapshot';$body.position.z+=($Offset+$Rate*$time+$(if($i%4 -eq 0){$Jitter}else{-$Jitter}))
            $clientData+=($r | ConvertTo-Json -Depth 8 -Compress | ConvertFrom-Json)
        }
    }
    @{Host=$hostData;Client=$clientData}
}
$data=Synthetic-MotionWQ -Jitter .04
$metrics=@(AlignedMotion-WQ $data.Host $data.Client)
Assert-PureWQ (@($metrics | Where-Object {$null -ne $_.velocity}).Count -ge 4 -and !@($metrics | Where-Object {$_.pose -gt .25 -or $_.velocity -gt 1}).Count) 'Ruido de pose de 4cm no se convierte en fallo de velocidad media'
$data=Synthetic-MotionWQ -Rate 1.5
$metrics=@(AlignedMotion-WQ $data.Host $data.Client)
Assert-PureWQ (@($metrics | Where-Object velocity -gt 1).Count -ge 4) 'Deriva real de velocidad no queda oculta por la ventana'
$data.Host | ForEach-Object {$_ | ConvertTo-Json -Depth 9 -Compress} | Set-Content -LiteralPath (Join-Path $folder 'Host.jsonl') -Encoding UTF8
$data.Client | ForEach-Object {$_ | ConvertTo-Json -Depth 9 -Compress} | Set-Content -LiteralPath (Join-Path $folder 'Cliente.jsonl') -Encoding UTF8
$script:WindVerdicts.Clear();Compare-SnapshotsWQ Drift $folder
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'FALLA') 'Clasificador falla ante deriva sostenida'
$data=Synthetic-MotionWQ -Offset .3
$data.Host | ForEach-Object {$_ | ConvertTo-Json -Depth 9 -Compress} | Set-Content -LiteralPath (Join-Path $folder 'Host.jsonl') -Encoding UTF8
$data.Client | ForEach-Object {$_ | ConvertTo-Json -Depth 9 -Compress} | Set-Content -LiteralPath (Join-Path $folder 'Cliente.jsonl') -Encoding UTF8
$script:WindVerdicts.Clear();Compare-SnapshotsWQ Offset $folder
Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq 'FALLA') 'Velocidades iguales no encubren separación persistente de pose'
$data=Synthetic-MotionWQ
foreach($r in $data.Client){$r.bodies[0].networkId=999}
Assert-PureWQ (@(AlignedMotion-WQ $data.Host $data.Client).Count -eq 0) 'CatalogId reciclado no mezcla otra identidad'
$data=Synthetic-MotionWQ
foreach($r in $data.Client){$r.epoch=2}
Assert-PureWQ (@(AlignedMotion-WQ $data.Host $data.Client).Count -eq 0) 'Épocas distintas no se alinean por tick'
$data=Synthetic-MotionWQ
Assert-PureWQ (@(AlignedMotion-WQ $data.Host @($data.Client[0])).Where({$null -ne $_.velocity}).Count -eq 0) 'Una sola pose no aporta velocidad'
$sparse=@($data.Client[0],$data.Client[10],$data.Client[20])
Assert-PureWQ (@(AlignedMotion-WQ $data.Host $sparse).Where({$null -ne $_.velocity}).Count -eq 0) 'Huecos mayores de 250ms no aportan velocidad'

# Captura N2R1: la gravedad puede retirarse entre T-1 y T sin invalidar el acople.
function Synthetic-GravitySampleWQ([int]$Tick,[bool]$Gravity,[bool]$Attached=$false,[uint32]$NetworkId=33,[int]$ResultTick=101) {
    [pscustomobject]@{eventName='tick';ready=$true;tick=$Tick;dt=.02;latched=$(if($Attached){$NetworkId}else{0});
        bodies=@([pscustomobject]@{catalog=4;networkId=$NetworkId;gravity=$Gravity;polarity=-1;attached=$Attached});
        actors=@([pscustomobject]@{player=1;resultTick=$ResultTick})}
}
$before=Synthetic-GravitySampleWQ 109 $true
$at=Synthetic-GravitySampleWQ 110 $false $true
$cases=@(
    @{Name='Gravedad en T-1 y captura en T';Rows=@($before,$at);Expected='PASA'},
    @{Name='Sin gravedad antes de T';Rows=@((Synthetic-GravitySampleWQ 109 $false),$at);Expected='FALLA'},
    @{Name='Gravedad anterior a 250ms';Rows=@((Synthetic-GravitySampleWQ 101 $true),(Synthetic-GravitySampleWQ 120 $false $true));Expected='FALLA'},
    @{Name='Captura de otra identidad';Rows=@($before,(Synthetic-GravitySampleWQ 110 $false $true 999));Expected='FALLA'},
    @{Name='Gravedad y captura en la misma fila';Rows=@((Synthetic-GravitySampleWQ 110 $true $true));Expected='PASA'},
    @{Name='La última muestra previa manda';Rows=@((Synthetic-GravitySampleWQ 108 $true),(Synthetic-GravitySampleWQ 109 $false),$at);Expected='FALLA'},
    @{Name='Sin consumo de gravedad';Rows=@((Synthetic-GravitySampleWQ 109 $true -ResultTick 0),(Synthetic-GravitySampleWQ 110 $false $true -ResultTick 0));Expected='FALLA'},
    @{Name='Consumo posterior a T';Rows=@((Synthetic-GravitySampleWQ 109 $true -ResultTick 111),(Synthetic-GravitySampleWQ 110 $false $true -ResultTick 111));Expected='FALLA'},
    @{Name='Consumo anterior al tiro actual';Rows=@((Synthetic-GravitySampleWQ 109 $true -ResultTick 99),(Synthetic-GravitySampleWQ 110 $false $true -ResultTick 99));Expected='FALLA'},
    @{Name='Captura anterior al tiro actual';Rows=@((Synthetic-GravitySampleWQ 99 $true $true));Expected='SIN EVIDENCIA'},
    @{Name='Sin muestras';Rows=@();Expected='SIN EVIDENCIA'}
)
foreach($case in $cases){
    $capture=Find-GravityCaptureWQ $case.Rows 100 1 33
    Check-WQ Synthetic $case.Name $capture.Observed $capture.Passed 'sintético N2R1'
    Assert-PureWQ ($script:WindVerdicts[-1].resultado -eq $case.Expected) $case.Name
}
$capture=Find-GravityCaptureWQ @($at,$before) 100 1 33
Assert-PureWQ ($capture.Passed -and $capture.Capture.tick -eq 110 -and $capture.GravitySample.tick -eq 109 -and $capture.ConsumedTick -eq 101 -and $capture.GapSeconds -eq .02) 'Seleccionar T y última gravedad por tick, no por orden del archivo'
$boundary=Synthetic-GravitySampleWQ 110 $false $true;$boundary.dt=.025
Assert-PureWQ ((Find-GravityCaptureWQ @((Synthetic-GravitySampleWQ 100 $true),$boundary) 99 1 33).Passed) 'Aceptar límite exacto de 250ms'
$early=Synthetic-GravitySampleWQ 109 $false $true
Assert-PureWQ (!(Find-GravityCaptureWQ @($early,(Synthetic-GravitySampleWQ 110 $true $true)) 100 1 33).Passed) 'Una captura posterior no oculta la primera captura sin gravedad'
$event=[pscustomobject]@{eventName='consumed';ready=$true;tick=109;detail='player=1;tick=109;selection=Gravity'}
$unrecorded=@((Synthetic-GravitySampleWQ 109 $true -ResultTick 0),(Synthetic-GravitySampleWQ 110 $false $true -ResultTick 0))
Assert-PureWQ ((Find-GravityCaptureWQ ($unrecorded+@($event)) 100 1 33).Passed) 'Consumo Gravity sustituye resultTick ausente'
foreach($detail in 'player=2;selection=Gravity','player=1;selection=Wind','player=1;selection=GravityExtra'){
    $event.detail=$detail
    Assert-PureWQ (!(Find-GravityCaptureWQ ($unrecorded+@($event)) 100 1 33).Passed) 'No aceptar consumo de otro actor o habilidad'
}
Assert-PureWQ (!(Find-GravityCaptureWQ @($before,$at) 100 2 33).Passed) 'resultTick pertenece al actor del tiro'
$notReady=Synthetic-GravitySampleWQ 109 $true;$notReady.ready=$false
Assert-PureWQ (!(Find-GravityCaptureWQ @($notReady,$at) 100 1 33).Passed) 'Muestra sin ready no acredita gravedad'
$notSample=Synthetic-GravitySampleWQ 109 $true;$notSample.eventName='input'
Assert-PureWQ (!(Find-GravityCaptureWQ @($notSample,$at) 100 1 33).Passed) 'Input no sustituye tick/snapshot de gravedad'
$snapshot=Synthetic-GravitySampleWQ 109 $true;$snapshot.eventName='snapshot'
Assert-PureWQ ((Find-GravityCaptureWQ @($snapshot,$at) 100 1 33).Passed) 'Snapshot listo también acredita gravedad'
$wrongPolarity=Synthetic-GravitySampleWQ 109 $true;$wrongPolarity.bodies[0].polarity=1
Assert-PureWQ (!(Find-GravityCaptureWQ @($wrongPolarity,$at) 100 1 33).Passed) 'La última gravedad exige polaridad negativa'
$wrongLatch=Synthetic-GravitySampleWQ 110 $false $true;$wrongLatch.latched=999
Assert-PureWQ (!(Find-GravityCaptureWQ @($before,$wrongLatch) 100 1 33).Passed) 'Attached sin latched de la misma pieza no acredita captura'

$parseErrors=$null;$tokens=$null
$null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $qaTools 'Run-WindQa.ps1'),[ref]$tokens,[ref]$parseErrors)
Assert-PureWQ ($parseErrors.Count -eq 0) 'Sintaxis del lanzador'
"PASA $script:passed comprobaciones puras PowerShell; entradas SINTETICAS, sin Player."
