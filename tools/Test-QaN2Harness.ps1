<# Pruebas puras con trazas sintéticas. No arranca Players ni Unity, no acredita E/F. #>
[CmdletBinding()]
param([string]$OutputDirectory='')
$ErrorActionPreference='Stop'
if(!$OutputDirectory){throw 'Se requiere -OutputDirectory nueva bajo QA_Salida (sin Temp)'}
$out=[IO.Path]::GetFullPath($OutputDirectory)
if(($out -split '[\\/]') -icontains 'Temp'){throw 'No usar Temp'}
if(Test-Path -LiteralPath $out){throw 'No sobrescribir evidencia'}
$null=New-Item -ItemType Directory -Path $out
$n2ToolRoot=$PSScriptRoot
if(!$n2ToolRoot){$n2ToolRoot=Join-Path (Get-Location).Path 'tools'}
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Common.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Cases.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Signals.ps1'))))
$script:N2Pure=0
function Assert-N2Pure([bool]$Passed,[string]$Message){
    if(!$Passed){throw "FALLA arnes puro: $Message"};$script:N2Pure++;Write-Output "PASA: $Message"
}
foreach($file in 'Run-QaN2.ps1','Resumen-QaN2.ps1','N2Qa.Common.ps1','N2Qa.Cases.ps1','N2Qa.Signals.ps1'){
    $tokens=$null;$errors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $n2ToolRoot $file),[ref]$tokens,[ref]$errors)
    Assert-N2Pure ($errors.Count -eq 0) "Sintaxis $file"
}
$ctx=[pscustomobject]@{case='F1';variant='sintetica';folder=$out;ids=@{Host=0;Cliente=0};processes=@{}}
foreach($role in 'Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $out $role)}
Assert-N2Pure ($null -eq (Read-N2 $ctx Host)) 'Ausencia de estado no es evidencia'
$timeout=$false
try {$null=Wait-N2 $ctx Host {param($s) $true} 0}catch{$timeout=$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')}
Assert-N2Pure $timeout 'Timeout nunca equivale a PASA y no requiere entrada'
$path=Join-Path $out 'Host/state.json'
[IO.File]::WriteAllText($path,'{')
Assert-N2Pure ($null -eq (Read-N2 $ctx Host)) 'Estado parcialmente escrito no se interpreta'
[IO.File]::WriteAllText($path,'{"tick":42,"ready":false,"bodies":[],"sentinels":[],"errors":0,"failure":""}')
$writer=[IO.File]::Open($path,'Open','ReadWrite',([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
try {Assert-N2Pure ((Read-N2 $ctx Host).tick -eq 42) 'Estado legible con escritor concurrente'}finally{$writer.Dispose()}
$originalRead=${function:Read-N2};$script:cpReads=0
function Read-N2 {
    $script:cpReads++
    if($script:cpReads -eq 1){return $null}
    [pscustomobject]@{ready=$true;bodies=@(1,2,3,4,5);sentinels=@(1,2);errors=0;guardian=[pscustomobject]@{ai='Patrol'}}
}
try {
    $stable=Ready-N2 $ctx Offline
    Assert-N2Pure ($script:cpReads -eq 2 -and $stable.guardian.ai -eq 'Patrol') 'CP Ready reintenta lectura transitoria y entrega la muestra comprobada'
}finally{Set-Item Function:Read-N2 $originalRead}
$events=Join-Path $out 'Host/events.jsonl'
[IO.File]::WriteAllText($events,"{`"eventName`":`"completa`"}`n{`"eventName`":")
$read=@(Rows-N2 $ctx Host)
Assert-N2Pure ($read.Count -eq 1 -and $read[0].eventName -eq 'completa') 'JSONL ignora solo la ultima linea incompleta'
[IO.File]::WriteAllText($events,"{corrupto}`n")
$bad=$false;try {$null=Rows-N2 $ctx Host}catch{$bad=$_.Exception.Message.StartsWith('FALLA: JSONL')}
Assert-N2Pure $bad 'Linea JSONL completa corrupta se denuncia'
$null=Send-N2 $ctx Host @{action='shot';target='M1';sign=-1;tick=700} -NoWait
$command=Get-Content -LiteralPath (Join-Path $out 'Host/command.json') -Raw | ConvertFrom-Json
Assert-N2Pure ($command.id -eq 1 -and $command.tick -eq 700 -and $command.sign -eq -1) 'Cita absoluta y signo se conservan en transporte'
$originalSend=${function:Send-N2}
function Send-N2($Context,[string]$Role,[hashtable]$Command){$script:N2Route=$Command}
try {Move-N2 $ctx Host (,@(0,6));Assert-N2Pure ($script:N2Route.waypoints.Count -eq 1 -and $script:N2Route.waypoints[0].z -eq 6) 'Ruta de un punto mantiene array'
    To-C1N2 $ctx Host;Assert-N2Pure ($script:N2Route.waypoints.Count -eq 9 -and $script:N2Route.waypoints[8].z -eq 32.5) 'C1 conserva sus nueve waypoints (puesto seguro, bfaf483)'}
finally {Set-Item Function:Send-N2 $originalSend}
$null=Send-N2 $ctx Host $script:N2Route -NoWait
$command=Get-Content -LiteralPath (Join-Path $out 'Host/command.json') -Raw | ConvertFrom-Json
Assert-N2Pure ($command.id -eq 2 -and $command.waypoints.Count -eq 9) 'JSON serializa rutas completas y secuencia creciente'
$originalSend=${function:Send-N2}
function Send-N2($Context,[string]$Role,[hashtable]$Command){$script:N2PrepareRole=$Role;$script:N2Preparation=$Command}
try {
    Prepare-N2 $ctx sentinel S1 @(0,0,15)
    Assert-N2Pure (!$script:N2Preparation.ContainsKey('yaw') -and $script:N2PrepareRole -eq 'Offline') 'Preparacion sin yaw conserva el comando anterior Offline'
    Prepare-N2 $ctx sentinel S1 @(0,0,15) -Yaw 0
    Assert-N2Pure ($script:N2Preparation.ContainsKey('yaw') -and $script:N2Preparation.yaw -eq 0 -and
        $script:N2Preparation.fixture -eq 'sentinel' -and $script:N2Preparation.position.z -eq 15) 'Yaw cero explicito se conserva junto a la pose'
    $zeroYaw=$script:N2Preparation
    $ctx.processes.Host=$true
    Prepare-N2 $ctx sentinel S2 @(0,0,14) -Yaw 180
    Assert-N2Pure ($script:N2PrepareRole -eq 'Host' -and $script:N2Preparation.yaw -eq 180 -and
        $script:N2Preparation.target -eq 'S2') 'Preparacion de rumbo para Chase se dirige al host, tambien para S2'
    Prepare-N2 $ctx sentinel S1 @(0,0,15) -Yaw -23.5
    $fractionalYaw=$script:N2Preparation
    Assert-N2Pure ($script:N2Preparation.yaw -eq -23.5) 'Yaw admite grados negativos y fraccionarios'
    Prepare-N2 $ctx body M3 @(0,.5,12)
    Assert-N2Pure (!$script:N2Preparation.ContainsKey('yaw')) 'Preparacion de caja sigue sin campo yaw'
} finally {$ctx.processes.Remove('Host');Set-Item Function:Send-N2 $originalSend}
$null=Send-N2 $ctx Host $zeroYaw -NoWait
$command=Get-Content -LiteralPath (Join-Path $out 'Host/command.json') -Raw | ConvertFrom-Json
Assert-N2Pure ($command.id -eq 3 -and $null -ne $command.PSObject.Properties['yaw'] -and $command.yaw -eq 0) 'Transporte JSON distingue yaw cero de campo omitido'
$null=Send-N2 $ctx Host $fractionalYaw -NoWait
$command=Get-Content -LiteralPath (Join-Path $out 'Host/command.json') -Raw | ConvertFrom-Json
Assert-N2Pure ($command.id -eq 4 -and $command.yaw -eq -23.5) 'Transporte JSON conserva yaw decimal sin depender de cultura'
$world=[pscustomobject]@{positive=1;negative=1;capacity=2;latched=4;gate=$true;gatePending=$false;recoveryPending=$false;dt=.02;renderTime=2.01;
    bodies=@();sentinels=@()}
foreach($i in 1..7){
    $body=[pscustomobject]@{catalog=$(if($i -le 5){$i}else{$i-5});id=$i;sign=$(if($i -eq 4){-1}elseif($i -eq 6){1}else{0});
        expires=$(if($i -eq 6){300}else{0});latched=($i -eq 4);adhered=($i -eq 6);ai='Search';
        position=[pscustomobject]@{x=0.0;y=0.0;z=0.0};rotation=[pscustomobject]@{x=0;y=0;z=0;w=1}}
    if($i -le 5){$world.bodies+=@($body)}else{$world.sentinels+=@($body)}
}
function Clone-N2Pure($Value){$Value | ConvertTo-Json -Depth 10 | ConvertFrom-Json}
$next=Clone-N2Pure $world;foreach($b in @($next.bodies)+@($next.sentinels)){$b.position.x=.02}
$client=Clone-N2Pure $world;foreach($b in @($client.bodies)+@($client.sentinels)){$b.position.x=.01}
$history=@{'100'=$world;'101'=$next}
Assert-N2Pure (Compare-PairN2 $world $client $history) 'Convergencia al mismo RemoteRenderTime con movimiento'
$client.bodies[0].sign=-1
Assert-N2Pure (!(Compare-PairN2 $world $client $history)) 'Diferencia de signo rechaza convergencia'
$client=Clone-N2Pure $world;$client.sentinels[0].expires++
Assert-N2Pure (!(Compare-PairN2 $world $client $history)) 'Diferencia de vencimiento rechaza convergencia'
$client=Clone-N2Pure $world;$client.bodies[0].position.x=1
Assert-N2Pure (!(Compare-PairN2 $world $client $history)) 'Deriva mayor de .25 m rechaza convergencia'
$client=Clone-N2Pure $world
Assert-N2Pure (!(Compare-PairN2 $world $client @{'100'=$world})) 'Sin extremos de interpolacion no hay convergencia'
$gworld=Clone-N2Pure $world;$gworld | Add-Member qaCase G
$gworld | Add-Member guardian (Clone-N2Pure $world.sentinels[0]);$gworld.guardian | Add-Member entity 1002
$gworld | Add-Member guardianBox (Clone-N2Pure $world.bodies[0]);$gworld.guardianBox | Add-Member entity 106
$gclient=Clone-N2Pure $gworld;$ghistory=@{'100'=$gworld;'101'=$gworld}
Assert-N2Pure (Compare-PairN2 $gworld $gclient $ghistory) 'G convergencia incluye catalogos separados'
$gclient.guardian.adhered=$false
Assert-N2Pure (!(Compare-PairN2 $gworld $gclient $ghistory)) 'G rechaza proxy sin adhesion aunque S1/S2 coincidan'
$gclient=Clone-N2Pure $gworld;$gclient.guardian.position.x=1
Assert-N2Pure (!(Compare-PairN2 $gworld $gclient $ghistory)) 'G rechaza deriva del Guardian a RemoteRenderTime'
$gclient=Clone-N2Pure $gworld;$gclient.guardianBox.position.x=1
Assert-N2Pure (!(Compare-PairN2 $gworld $gclient $ghistory)) 'G rechaza deriva de Caja_06 a RemoteRenderTime'
# CP: forma real de G-Host-G1: entity de Caja_06 solo se asigna en autoridad.
$ghost=Clone-N2Pure $gworld;$gproxy=Clone-N2Pure $gworld
$ghost.guardianBox.entity=6;$gproxy.guardianBox.entity=0
$ghost.guardian | Add-Member encounterKnown $true;$gproxy.guardian | Add-Member encounterKnown $false
$ghost.guardian | Add-Member encounterActive $true;$gproxy.guardian | Add-Member encounterActive $false
$ghost.guardian | Add-Member canCatchLocal $true;$gproxy.guardian | Add-Member canCatchLocal $false
$ghost | Add-Member actors @([pscustomobject]@{player=1;hasInput=$true})
$gproxy | Add-Member actors @([pscustomobject]@{player=2;hasInput=$false})
$ghost | Add-Member guardianParked $false;$gproxy | Add-Member guardianParked $true
$ghistory=@{'100'=$ghost;'101'=$ghost}
Assert-N2Pure (Compare-PairN2 $ghost $gproxy $ghistory) 'CP Host/Cliente convergen con entity Caja06 6/0 y diagnosticos locales distintos'
foreach($target in 'G','Caja_06'){
    $bad=Clone-N2Pure $gproxy;(Body-N2 $bad $target).id++
    Assert-N2Pure (!(Compare-PairN2 $ghost $bad $ghistory)) "CP $target exige Object.Id replicado aunque entity sea local"
    $bad=Clone-N2Pure $gproxy;(Body-N2 $bad $target).sign=-1
    Assert-N2Pure (!(Compare-PairN2 $ghost $bad $ghistory)) "CP $target conserva verificacion de polaridad replicada"
}
foreach($missing in 'guardian','guardianBox'){
    $bad=Clone-N2Pure $gproxy;$bad.PSObject.Properties.Remove($missing)
    Assert-N2Pure (!(Compare-PairN2 $ghost $bad $ghistory)) "CP ausencia de $missing no demuestra convergencia"
}
Assert-N2Pure ($null -eq (Body-N2 $null G) -and $null -eq (Body-N2 ([pscustomobject]@{}) G) -and
    $null -eq (Body-N2 ([pscustomobject]@{}) Caja_06)) 'CP catalogos ausentes o estado transitorio no lanzan excepciones de propiedades'
$rows=@(
    @{eventName='resolved';id=27;tick=700;player=2;detail='player=2;target=1;action=Charge;reason=Accepted'},
    @{eventName='resolved';tick=700;player=3;detail='player=3;target=2;action=Charge;reason=ChargeLimit'},
    @{eventName='resolved';tick=702;player=2;detail='player=2;target=3;action=Charge;reason=Accepted'})
[IO.File]::WriteAllText($events,(@($rows | ForEach-Object {$_ | ConvertTo-Json -Compress}) -join "`n")+"`n")
$clientEvents=@(@{eventName='armed';id=3;start=700;end=701},@{eventName='input';id=3;player=2})
[IO.File]::WriteAllText((Join-Path $out 'Cliente/events.jsonl'),(@($clientEvents | ForEach-Object {$_ | ConvertTo-Json -Compress}) -join "`n")+"`n")
$ctx.processes.Host=$true
$resolved=@(Resolutions-N2 $ctx Cliente 3)
Assert-N2Pure ($resolved.Count -eq 1 -and $resolved[0].id -eq 27 -and $resolved[0].player -eq 2 -and $resolved[0].tick -eq 700) 'Resoluciones se filtran por jugador y cita aunque preparaciones desplacen id Host=27/Cliente=3'
$failure=$false;try {Check-N2 $ctx prueba-sin-muestra $false $true 'sintetica'}catch{$failure=$_.Exception.Message.StartsWith('SIN EVIDENCIA:')}
Assert-N2Pure $failure 'Predicado cierto sin muestra sigue SIN EVIDENCIA'
$failure=$false;try {Check-N2 $ctx prueba-fallo $true $false 'sintetica'}catch{$failure=$_.Exception.Message.StartsWith('FALLA:')}
Assert-N2Pure $failure 'Defecto observado se distingue de ausencia de evidencia'
$first=$script:N2Checks.Count
Check-N2 $ctx silueta-sintetica $true $false 'silueta ausente con apuntado acreditado' -ContinueOnFailure
Check-N2 $ctx momento-posterior $true $true 'el recorrido sigue'
$aggregate=Verdict-N2 $first PASA 'recorrido terminado'
Assert-N2Pure ($aggregate.result -eq 'FALLA' -and $aggregate.reason.Contains('silueta-sintetica') -and
    $script:N2Checks[-1].prueba -eq 'momento-posterior') 'S conserva FALLA no bloqueante y ejecuta comprobacion posterior'
$aggregate=Verdict-N2 $first 'SIN EVIDENCIA' 'timeout posterior'
Assert-N2Pure ($aggregate.result -eq 'FALLA' -and $aggregate.reason.Contains('timeout posterior')) 'S timeout posterior no oculta hallazgo observado'
$first=$script:N2Checks.Count
Check-N2 $ctx falta-sintetica $false $true 'sin captura' -ContinueOnFailure
Assert-N2Pure ((Verdict-N2 $first PASA 'terminado').result -eq 'SIN EVIDENCIA') 'Agregacion no acredita muestras ausentes'
Assert-N2Pure ((Verdict-N2 $script:N2Checks.Count PASA 'terminado').result -eq 'PASA') 'Agregacion solo considera comprobaciones de esta variante'
# CB: vistas sintéticas. Las pruebas negativas evitan acreditar reglas replicadas como si fueran presentación local.
$view=[pscustomobject]@{detail='positiva';hud='MAGNETISMO +    + 2/2    − 0/2';hudLimit=$true;
    signals=[pscustomobject]@{camera='Camara';png='senales/positiva.png';blackFraction=.05;width=800;height=450;focused=$true;
        rayCollider='Caja';rayTarget='M1';labels=@([pscustomobject]@{target='M1';text='+ · ∞';sign=1;attached=$false;active=$true;onScreen=$true;occluded=$false;
            color=[pscustomobject]@{r=1.0;g=.45;b=.25}});
        highlights=@([pscustomobject]@{target='M1';slots=1;painted=$true})}}
Assert-N2Pure (Test-LabelSignalsN2 $view M1 '+ · ∞' '+') 'S signo positivo, color y duración infinita locales'
$bad=Clone-N2Pure $view;$bad.signals.labels[0].sign=-1
Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '+ · ∞' '+')) 'S etiqueta desfasada de su fuente local no pasa'
$bad=Clone-N2Pure $view;$bad.signals.labels[0].color.b=1
Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '+ · ∞' '+')) 'S rechaza color incorrecto aun con signo correcto'
$bad=Clone-N2Pure $view;$bad.signals.labels[0].text='+'
Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '+ · ∞' '+')) 'S rechaza ausencia de duración persistente'
$negative=Clone-N2Pure $view;$negative.signals.labels[0].text='− · ∞';$negative.signals.labels[0].color=[pscustomobject]@{r=.25;g=.8;b=1}
$negative.signals.labels[0].sign=-1
Assert-N2Pure (Test-LabelSignalsN2 $negative M1 '− · ∞' '-') 'S signo negativo con azul'
foreach($field in 'active','onScreen','occluded'){
    $bad=Clone-N2Pure $view;$bad.signals.labels[0].$field=($field -eq 'occluded')
    Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '+ · ∞' '+')) "S rechaza etiqueta invisible: $field"
}
$bad=Clone-N2Pure $view;$bad.signals.labels+=@($bad.signals.labels[0])
Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '+ · ∞' '+')) 'S rechaza dos presentadores ambiguos para una pieza'
Assert-N2Pure (!(Test-LabelSignalsN2 $view M2 '+ · ∞' '+')) 'S rechaza etiqueta de otra pieza'
$metal=Clone-N2Pure $view;$metal.signals.labels[0].text='METAL ○';$metal.signals.labels[0].color=[pscustomobject]@{r=1;g=1;b=1}
$metal.signals.labels[0].sign=0
Assert-N2Pure (Test-LabelSignalsN2 $metal M1 'METAL ○' metal) 'S distingue caja sin carga'
# Red: templates offline y clones Fusion conviven en el mismo proceso; leer por identidad lógica.
foreach($role in 'Host','Cliente'){
    $network=Clone-N2Pure $metal
    $template=Clone-N2Pure $metal.signals.labels[0];$template.target='';$template.text='';$template.active=$false
    $other=Clone-N2Pure $metal.signals.labels[0];$other.target='M2';$other.text='− · ∞';$other.sign=-1
    $network.signals.labels=@($template,$other,$network.signals.labels[0])
    Assert-N2Pure (Test-LabelSignalsN2 $network M1 'METAL ○' metal) "S lector $role elige M1 activa aunque template vacio aparezca primero"
    $template.target='M1'
    Assert-N2Pure (Test-LabelSignalsN2 $network M1 'METAL ○' metal) "S lector $role descarta duplicado inactivo de M1"
    $network.signals.labels=@($template,$other)
    Assert-N2Pure (!(Test-LabelSignalsN2 $network M1 'METAL ○' metal)) "S lector $role template solo no sustituye clon ausente"
    $network.signals.labels=@($metal.signals.labels[0],$metal.signals.labels[0])
    Assert-N2Pure (!(Test-LabelSignalsN2 $network M1 'METAL ○' metal)) "S lector $role dos clones activos siguen siendo ambiguos"
}
$anchor=Clone-N2Pure $view;$anchor.signals.labels[0].target='A';$anchor.signals.labels[0].text='IMÁN FIJO + · ∞'
Assert-N2Pure (Test-LabelSignalsN2 $anchor A 'IMÁN FIJO + · ∞' '+') 'S distingue imán fijo de caja'
Assert-N2Pure (!(Test-LabelSignalsN2 $metal M1 'IMÁN FIJO + · ∞' '+')) 'S no confunde metal manipulable e imán fijo'
$joined=Clone-N2Pure $negative;$joined.signals.labels[0].text='− · UNIDO'
$joined.signals.labels[0].attached=$true
Assert-N2Pure (Test-LabelSignalsN2 $joined M1 '− · UNIDO' '-') 'S relación unida visible'
$bad=Clone-N2Pure $joined;$bad.signals.labels[0].attached=$false
Assert-N2Pure (!(Test-LabelSignalsN2 $bad M1 '− · UNIDO' '-')) 'S UNIDO sin relación activa local no pasa'
Assert-N2Pure (!(Test-LabelSignalsN2 $joined M1 'METAL ○' metal)) 'S exige restaurar etiqueta al retirar relación'
Assert-N2Pure (Test-HighlightSignalsN2 $view M1) 'S silueta pintada y raycast sobre caja local'
foreach($field in 'target','painted','slots'){
    $bad=Clone-N2Pure $view;$bad.signals.highlights[0].$field=switch($field){target{'M2'};painted{$false};slots{0}}
    Assert-N2Pure (!(Test-HighlightSignalsN2 $bad M1)) "S rechaza silueta incorrecta: $field"
}
$floor=Clone-N2Pure $view;$floor.signals.rayCollider='Suelo';$floor.signals.rayTarget='';$floor.signals.highlights[0].target='';$floor.signals.highlights[0].slots=0
Assert-N2Pure (Test-HighlightSignalsN2 $floor '') 'S suelo no afectable carece de silueta'
$floor.signals.highlights[0].slots=1
Assert-N2Pure (!(Test-HighlightSignalsN2 $floor '')) 'S rechaza silueta residual sobre no afectable'
# CH/D-047: sin apuntado propio o sin selección no se juzga la silueta del juego.
$ctx.case='S'
foreach($role in 'Offline','Host','Cliente'){
    foreach($scenario in 'correcta','sin-silueta','suelo','otro-objetivo','sin-impacto','sin-magnetismo'){
        $sample=Clone-N2Pure $view
        switch($scenario){
            sin-silueta{$sample.signals.highlights[0].target='';$sample.signals.highlights[0].slots=0}
            suelo{$sample.signals.rayTarget='';$sample.signals.rayCollider='Suelo_Z1'}
            otro-objetivo{$sample.signals.rayTarget='M2'}
            sin-impacto{$sample.signals.rayCollider=''}
            sin-magnetismo{$sample.hud='EMPUJE'}
        }
        $first=$script:N2Checks.Count
        Assert-HighlightSignalsN2 $ctx $role $sample
        $check=$script:N2Checks[-1]
        $expected=switch($scenario){correcta{'PASA'};sin-silueta{'FALLA'};default{'SIN EVIDENCIA'}}
        Assert-N2Pure ($script:N2Checks.Count -eq $first+3 -and $check.prueba -eq "$role-silueta-caja" -and
            $check.resultado -eq $expected -and !$check.evidencia.Contains('causa-juego=') -and
            $script:N2Checks[$first].prueba -eq "$role-base-metal-apuntado-M1" -and
            (Verdict-N2 $first PASA 'terminado').result -eq $expected) "S $role/$scenario clasifica $expected con comprobacion previa"
        if($scenario -in 'suelo','otro-objetivo','sin-impacto'){
            Assert-N2Pure ($check.evidencia.StartsWith('SIN EVIDENCIA: el rol no apunta a M1;causa-arnes=')) "S $role/$scenario identifica apuntado del arnes aunque haya silueta residual M1"
        }
    }
}
Assert-N2Pure (Test-HudSignalsN2 $view $true) 'S operador ve habilidad, signo, cupo y aviso de rechazo'
$observer=Clone-N2Pure $view;$observer.hudLimit=$false
Assert-N2Pure (Test-HudSignalsN2 $observer $false) 'S observador ve cupo compartido sin exigir rechazo de otro jugador'
Assert-N2Pure (!(Test-HudSignalsN2 $observer $true)) 'S operador sin aviso no pasa'
$observer.hud='MAGNETISMO +    + 1/2    − 0/2'
Assert-N2Pure (!(Test-HudSignalsN2 $observer $false)) 'S observador con cupo atrasado no pasa'
$frames=@(foreach($tick in 100..180 | Where-Object {$_ % 4 -eq 0}){
    $f=Clone-N2Pure $view;$f | Add-Member dt .05;$f | Add-Member wall ($tick*.05);$f | Add-Member bodies @()
    $f | Add-Member sentinels @([pscustomobject]@{catalog=1;tick=$tick;expires=180;duration=4.0;sign=1;adhered=($tick -lt 180);ai='Search'})
    $f.signals.labels[0].target='S1';$f.signals.labels[0].text=if($tick -lt 180){'+ · INMÓVIL'}else{''}
    $f.signals.labels[0].attached=$tick -lt 180
    if($tick -eq 180){$f.sentinels[0].sign=0;$f.signals.labels[0].sign=0};$f
})
Assert-N2Pure (Test-DurationSignalsN2 $frames S1) 'S etiqueta inmóvil dura 4s y desaparece al vencer, con reloj de fuente local'
$negativeFrames=Clone-N2Pure $frames
foreach($f in $negativeFrames | Where-Object {$_.sentinels[0].adhered}){
    $f.sentinels[0].sign=-1;$f.signals.labels[0].sign=-1;$f.signals.labels[0].text='− · INMÓVIL'
    $f.signals.labels[0].color=[pscustomobject]@{r=.25;g=.8;b=1}
}
Assert-N2Pure (Test-DurationSignalsN2 $negativeFrames S1) 'S duración visible también distingue adhesión negativa'
$bad=Clone-N2Pure $frames;$bad[3].signals.labels[0].text=''
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S etiqueta retirada antes de vencer no pasa'
$bad=Clone-N2Pure $frames;$bad[-1].signals.labels[0].text='+ · INMÓVIL'
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S etiqueta que persiste tras vencer no pasa'
$bad=Clone-N2Pure $frames;$bad[-1].sentinels[0].ai='Neutralized'
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S neutralización no sustituye vencimiento natural'
$bad=Clone-N2Pure $frames;$bad[2].sentinels[0].expires=181
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S detecta prolongación de adhesión'
$gapped=@($frames | Where-Object {$_.sentinels[0].tick -notin 112,116,140,144})
$measured=Measure-DurationSignalsN2 $gapped S1
Assert-N2Pure ($measured.passed -and [math]::Abs($measured.visible_s-3.8) -lt .001 -and
    [math]::Abs($measured.hueco_max_s-.6) -lt .001) 'S huecos interiores con visibilidad a ambos lados son dato, con primer/ultimo frame visible'
Assert-N2Pure (Test-DurationSignalsN2 @($frames[0],$frames[10],$frames[19],$frames[20]) S1) 'S muestreo disperso conserva duración si los extremos visibles y el vencimiento estan observados'
$bad=@($frames | Where-Object {$_.sentinels[0].tick -notin 172,176})
$measured=Measure-DurationSignalsN2 $bad S1
Assert-N2Pure (!$measured.passed -and $measured.causa -like 'hueco en cambio*') 'S hueco que coincide con desaparicion es FALLA'
$before=Clone-N2Pure $frames[-1];$before.wall=4.4;$before.sentinels[0].tick=88
$bad=@($before)+$frames
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S hueco que coincide con aparicion es FALLA'
$bad=Clone-N2Pure $gapped;$bad[4].signals.labels[0].occluded=$true
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S visibilidad perdida en muestra observada no se disfraza de hueco'
$bad=Clone-N2Pure $frames;foreach($f in $bad | Where-Object {$_.sentinels[0].adhered}){$f.wall=5+($f.wall-5)*.8}
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S primer/ultimo frame fuera de 4s mas/menos .3s es FALLA'
$proxy=Clone-N2Pure $frames
foreach($f in $proxy | Where-Object {$_.sentinels[0].adhered -and $_.sentinels[0].tick -gt 144}){$f.sentinels[0].tick=144}
Assert-N2Pure (Test-DurationSignalsN2 $proxy S1) 'S ticks de proxy detenidos y recuperados no sustituyen reloj de frames visibles'
$bad=Clone-N2Pure $frames;$bad[4].signals.labels[0].color.b=1
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S huecos tolerados no omiten color de la etiqueta'
$bad=Clone-N2Pure $frames;$bad[4].sentinels[0].adhered=$false
Assert-N2Pure (!(Test-DurationSignalsN2 $bad S1)) 'S adhesion local interrumpida entre extremos visibles es FALLA'
Assert-N2Pure (!(Test-DurationSignalsN2 @() S1)) 'S sin frames no acredita duración'
# La captura se verifica por rol, con archivo real y marcador de momento; no basta copiar la fila del host.
$ctx.case='S';$ctx.ids.Host=0
$originalSend=${function:Send-N2}
function Send-N2($Context,[string]$Role,[hashtable]$Command){}
try {
    $capture=Clone-N2Pure $view;$capture | Add-Member eventName 'signals-capture'
    $capture | Add-Member role 'Host';$capture | Add-Member qaCase 'S';$capture | Add-Member ready $true
    $path=Join-Path $out 'Host/senales';$null=New-Item -ItemType Directory -Path $path
    $capturePath=Join-Path $path 'positiva.json'
    Assert-N2Pure ($null -eq (Read-CaptureSignalsN2 $capturePath)) 'S JSON de captura ausente no es muestra'
    [IO.File]::WriteAllText($capturePath,'{')
    Assert-N2Pure ($null -eq (Read-CaptureSignalsN2 $capturePath)) 'S archivo de captura parcial espera JSON completo'
    [IO.File]::WriteAllBytes((Join-Path $path 'positiva.png'),[byte[]]@(137,80,78,71,13,10,26,10,0))
    [IO.File]::WriteAllText($events,($capture | ConvertTo-Json -Compress -Depth 8)+"`n")
    [IO.File]::WriteAllText((Join-Path $path 'positiva.json'),($capture | ConvertTo-Json -Compress -Depth 8))
    [IO.File]::WriteAllText((Join-Path $out 'Host/state.json'),'{"errors":0,"ready":true,"tick":42,"dt":0.02,"id":1,"action":"wait","start":40,"end":42,"failure":""}')
    $got=Capture-SignalsN2 $ctx Host positiva
    Assert-N2Pure ($got.detail -eq 'positiva') 'S vincula fila local, momento y archivo PNG (fixture sintético)'
    foreach($part in 'negra','sin-camara','sin-archivo','rol-ajeno','momento-ajeno','evento-ajeno'){
        $bad=Clone-N2Pure $capture
        switch($part){negra{$bad.signals.blackFraction=1};sin-camara{$bad.signals.camera=''};sin-archivo{$bad.signals.png='otro.png'};
            rol-ajeno{$bad.role='Cliente'};momento-ajeno{$bad.detail='base-metal'};evento-ajeno{$bad.eventName='tick'}}
        [IO.File]::WriteAllText($events,($bad | ConvertTo-Json -Compress -Depth 8)+"`n")
        [IO.File]::WriteAllText((Join-Path $path 'positiva.json'),($bad | ConvertTo-Json -Compress -Depth 8))
        $first=$script:N2Checks.Count
        $got=Capture-SignalsN2 $ctx Host positiva
        $checks=@($script:N2Checks | Select-Object -Skip $first | Where-Object resultado -ne PASA)
        Assert-N2Pure ($checks.Count -eq 1) "S registra captura $part y continua sin perder hallazgo"
    }
}finally{Set-Item Function:Send-N2 $originalSend}
$first=$script:N2Checks.Count
Check-N2 $ctx criterio-fallido $true $false 'hallazgo de S'
Check-N2 $ctx criterio-ausente $false $false 'sin muestra de criterio'
Assert-N2Pure ((Verdict-N2 $first PASA 'terminado').result -eq 'FALLA') 'S cualquier criterio se acumula sin interrumpir'
$originalResolutions=${function:Resolutions-N2}
function Resolutions-N2($Context,[string]$Role,[int]$Id){[pscustomobject]@{detail='player=2;target=1;action=Charge;reason=InvalidTarget'}}
try {
    $rejected=$false;try{Expect-ReasonN2 $ctx Host 1 Accepted}catch{$rejected=$_.Exception.Message.StartsWith('FALLA: resultado-Accepted')}
    Assert-N2Pure $rejected 'S orden rechazada sigue interrumpiendo ejecucion'
}finally{Set-Item Function:Resolutions-N2 $originalResolutions}
$originalWait=${function:Wait-N2}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){[pscustomobject]@{failure='FALLA: ejecucion de orden'}}
try {
    $failed=$false;try{$null=Done-N2 $ctx Host 1}catch{$failed=$_.Exception.Message -eq 'FALLA: ejecucion de orden'}
    Assert-N2Pure $failed 'S fallo comunicado por Player sigue interrumpiendo ejecucion'
}finally{Set-Item Function:Wait-N2 $originalWait}
$ctx.processes.Remove('Host')
$timeout=$false;try{$null=Wait-N2 $ctx Host {param($s) $false} 0}catch{$timeout=$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')}
Assert-N2Pure $timeout 'S timeout real sigue interrumpiendo ejecucion'
$ctx.processes.Host=[pscustomobject]@{HasExited=$true}
$exited=$false;try{$null=Wait-N2 $ctx Host {param($s) $false} 0}catch{$exited=$_.Exception.Message -like 'SIN EVIDENCIA: Host terminó*'}
Assert-N2Pure $exited 'S proceso caido sigue interrumpiendo ejecucion'
$savedHud=@{}
foreach($name in 'Read-N2','Wait-N2','Resolutions-N2'){$savedHud[$name]=(Get-Item "Function:$name").ScriptBlock}
function Read-N2($Context,[string]$Role){[pscustomobject]@{tick=42;ready=$true;hudLimit=$false;hud='sin aviso'}}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){throw 'SIN EVIDENCIA: timeout Host; aviso ausente'}
function Resolutions-N2($Context,[string]$Role,[int]$Id){[pscustomobject]@{detail='player=2;target=3;action=Charge;reason=ChargeLimit'}}
try {
    $first=$script:N2Checks.Count
    Expect-ReasonN2 $ctx Host 1 ChargeLimit
    Assert-N2Pure ($script:N2Checks.Count -eq $first+2 -and $script:N2Checks[-1].prueba -eq 'aviso-cupo-HUD' -and
        $script:N2Checks[-1].resultado -eq 'FALLA') 'S rechazo esperado sin aviso HUD es criterio no bloqueante'
    function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){throw 'SIN EVIDENCIA: Host terminó antes de la evidencia requerida'}
    $exited=$false;try{Expect-ReasonN2 $ctx Host 1 ChargeLimit}catch{$exited=$_.Exception.Message -like 'SIN EVIDENCIA: Host terminó*'}
    Assert-N2Pure $exited 'S proceso caido al esperar aviso HUD sigue interrumpiendo'
}finally{foreach($name in $savedHud.Keys){Set-Item "Function:$name" $savedHud[$name]}}
# Recorrido completo con transporte/capturas sintéticos: ningún criterio salta momentos.
# Se ejercitan Test-SignalsN2, Moment, los validadores y la agregación reales; no arranca ningún Player.
$saved=@{}
foreach($name in 'Send-N2','Pause-N2','Capture-SignalsN2','Rows-N2','Shot-N2','Charge-N2','Remove-N2','Reset-N2','Wait-N2','Solve-C1N2','Expect-ReasonN2','Check-PositionSignalsN2','Read-N2'){
    $saved[$name]=(Get-Item "Function:$name").ScriptBlock
}
$script:SignalFixtures=@{
    'base-metal'=@('M1','METAL ○','metal');'no-afectable'=@('M1','METAL ○','metal')
    'positiva'=@('M1','+ · ∞','+');'negativa'=@('M2','− · ∞','-')
    'persiste-positiva'=@('M1','+ · ∞','+');'persiste-negativa'=@('M2','− · ∞','-')
    'retirada'=@('M1','METAL ○','metal');'cupo'=@('M3','METAL ○','metal')
    'duracion-adherido'=@('S1','+ · INMÓVIL','+');'duracion-vencido'=@('S1','','metal')
    'antes-impacto'=@('S2','+ · INMÓVIL','+');'neutralizado'=@('S2','','metal')
    'iman-fijo'=@('A','IMÁN FIJO + · ∞','+');'unido'=@('M4','− · UNIDO','-');'separado'=@('M4','METAL ○','metal')
}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    $script:SignalActions.Add([pscustomobject]@{role=$Role;command=$Command})
    if($Command.ContainsKey('fixture') -and $Command.fixture -eq 'sentinel-park'){
        [pscustomobject]@{sentinels=@([pscustomobject]@{catalog=1;qaIsolated=$true},[pscustomobject]@{catalog=2;qaIsolated=$true})}
    }
}
function Pause-N2($Context,[string]$Role,[double]$Seconds){}
function Shot-N2($Context,[string]$Role,[string]$Target,[string]$Ability){
    $action=if($Ability -eq 'Magnetism'){'charge'}else{'shot'}
    $script:SignalActions.Add([pscustomobject]@{role=$Role;command=@{action=$action;target=$Target;ability=$Ability}})
    [pscustomobject]@{id=42}
}
function Charge-N2($Context,[string]$Role,[string]$Target,[int]$Sign,[string]$Reason){
    $script:SignalActions.Add([pscustomobject]@{role=$Role;command=@{action='charge';target=$Target}})
}
function Remove-N2($Context,[string]$Role,[string]$Target){}
function Reset-N2($Context,[string]$Role){}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){
    if($script:SignalScenario -eq 'sin-impacto' -and $Seconds -ne 1){throw "SIN EVIDENCIA: timeout $Role;neutralizacion no observada"}
    [pscustomobject]@{sentinels=@([pscustomobject]@{catalog=2;position=[pscustomobject]@{x=0;y=0;z=14}})}
}
function Read-N2($Context,[string]$Role){[pscustomobject]@{ready=$true;eye=[pscustomobject]@{x=0;y=1.6;z=6}}}
function Solve-C1N2($Context,[string]$Role,[string]$Target){}
function Expect-ReasonN2($Context,[string]$Role,[int]$Id,[string]$Expected){}
function Check-PositionSignalsN2($Context,[string]$Role,[bool]$Operator){}
function Rows-N2($Context,[string]$Role,[string]$Event){
    if($Event -eq 'signals-frame'){$script:SignalFrames | ForEach-Object {$f=Clone-N2Pure $_;$f.detail='duracion';$f}}
    else{$script:SignalRows | Where-Object role -eq $Role}
}
function Capture-SignalsN2($Context,[string]$Role,[string]$Moment,[switch]$Automatic){
    if($script:SignalScenario -eq 'sin-antes-impacto' -and $Moment -eq 'antes-impacto'){
        throw "SIN EVIDENCIA: timeout $Role;primer frame de adhesion ausente"
    }
    $fixture=$script:SignalFixtures[$Moment]
    $row=Clone-N2Pure $view;$row.detail=$Moment;$row | Add-Member role $Role
    $row.hud='MAGNETISMO '+$(if($Moment -in 'negativa','persiste-negativa','unido'){'−'}else{'+'})+'    + 2/2    − 0/2'
    $label=$row.signals.labels[0];$label.target=$fixture[0];$label.text=$fixture[1]
    $label.sign=if($fixture[2] -eq '+'){1}elseif($fixture[2] -eq '-'){-1}else{0}
    $label.attached=$Moment -in 'duracion-adherido','antes-impacto','unido'
    $label.color=switch($fixture[2]){'+'{[pscustomobject]@{r=1;g=.45;b=.25}};'-'{[pscustomobject]@{r=.25;g=.8;b=1}};default{[pscustomobject]@{r=1;g=1;b=1}}}
    # Ausencia de silueta observada, con rayo correcto. El suelo también carece de silueta.
    $row.signals.highlights[0].target='';$row.signals.highlights[0].slots=0;$row.signals.highlights[0].painted=$false
    if($Moment -eq 'base-metal' -and $script:SignalScenario -in 'silueta-pasa','cliente-suelo','cliente-habilidad','sin-impacto','sin-antes-impacto'){
        $row.signals.highlights[0].target='M1';$row.signals.highlights[0].slots=1;$row.signals.highlights[0].painted=$true
        if($Role -eq 'Cliente'){
            if($script:SignalScenario -eq 'cliente-suelo'){$row.signals.rayTarget='';$row.signals.rayCollider='Suelo_Z1'}
            if($script:SignalScenario -eq 'cliente-habilidad'){$row.hud='EMPUJE'}
        }
    }
    if($Moment -eq 'no-afectable'){$row.signals.rayTarget='';$row.signals.rayCollider='Suelo'}
    if($script:SignalScenario -eq 'oclusion' -and $Moment -eq 'negativa'){$label.occluded=$true}
    if($script:SignalScenario -eq 'criterios'){
        if($Moment -eq 'positiva'){$label.text='+';$label.color.b=1}
        if($Moment -eq 'retirada'){$row.hud='signo incorrecto'}
        if($Moment -eq 'no-afectable'){$row.signals.highlights[0].slots=1}
    }
    $row | Add-Member bodies @()
    $row | Add-Member sentinels @([pscustomobject]@{catalog=2;ai='Neutralized';adhered=$false;sign=0})
    if($script:SignalScenario -eq 'criterios' -and $Moment -eq 'neutralizado'){$row.sentinels[0].ai='Search'}
    $script:SignalRows.Add($row);$row
}
try {
    foreach($scenario in 'silueta','oclusion','duracion','criterios','silueta-pasa','cliente-suelo','cliente-habilidad','sin-impacto','sin-antes-impacto'){
    $script:SignalScenario=$scenario
    $script:SignalFrames=Clone-N2Pure $gapped
    if($scenario -eq 'duracion'){$script:SignalFrames[3].signals.labels[0].text=''}
    foreach($operator in 'Offline','Host','Cliente'){
        $ctx.processes=@{};if($operator -ne 'Offline'){$ctx.processes.Host=$true}
        $script:SignalRows=New-Object 'Collections.Generic.List[object]'
        $script:SignalActions=New-Object 'Collections.Generic.List[object]'
        $first=$script:N2Checks.Count
        Test-SignalsN2 $ctx $operator
        $roles=@(if($operator -eq 'Offline'){'Offline'}else{'Host';'Cliente'})
        foreach($role in $roles){
            $moments=@($script:SignalRows | Where-Object role -eq $role | ForEach-Object detail)
            $missing=if($scenario -in 'sin-impacto','sin-antes-impacto'){1}else{0}
            Assert-N2Pure ($moments.Count -eq 15-$missing -and @($script:SignalFixtures.Keys | Where-Object {$_ -notin $moments}).Count -eq $missing -and
                'separado' -in $moments -and 'iman-fijo' -in $moments -and 'unido' -in $moments) "S $scenario $operator/$role conserva los momentos observables y llega a IMAN FIJO, UNIDO y separado"
            $looks=@($script:SignalActions | Where-Object {$_.role -eq $role -and $_.command.action -eq 'signals-look'})
            Assert-N2Pure ($looks.Count -gt 0 -and $looks[0].command.target -eq 'M1' -and $looks[0].command.sign -eq 1) "S $scenario $operator/$role ordena apuntado propio M1 con magnetismo positivo antes de base-metal"
        }
        $checks=@($script:N2Checks | Select-Object -Skip $first)
        $failed=@($checks | Where-Object resultado -eq 'FALLA')
        $expectedFailures=switch($scenario){silueta{1};oclusion{2};duracion{2};criterios{5};default{0}}
        $silhouette=@($failed | Where-Object {$_.prueba -like '*-silueta-caja' -and $_.evidencia.Contains('criterio=D-047;')})
        $expectedSilhouettes=if($expectedFailures){$roles.Count}else{0}
        $expectedVerdict=if($expectedFailures){'FALLA'}elseif(($operator -ne 'Offline' -and $scenario -in 'cliente-suelo','cliente-habilidad') -or
            $scenario -in 'sin-impacto','sin-antes-impacto'){'SIN EVIDENCIA'}else{'PASA'}
        Assert-N2Pure ($failed.Count -eq $expectedFailures*$roles.Count -and $silhouette.Count -eq $expectedSilhouettes -and
            (Verdict-N2 $first PASA 'recorrido terminado').result -eq $expectedVerdict -and
            @($checks | Where-Object {$_.evidencia -like '*causa-juego=*'}).Count -eq 0) "S $scenario $operator conserva hallazgos y agrega $expectedVerdict sin interrupcion"
        if($scenario -in 'cliente-suelo','cliente-habilidad' -and $operator -ne 'Offline'){
            $clientCheck=@($checks | Where-Object prueba -eq 'Cliente-silueta-caja')
            $hostCheck=@($checks | Where-Object prueba -eq 'Host-silueta-caja')
            Assert-N2Pure ($clientCheck.Count -eq 1 -and $clientCheck[0].resultado -eq 'SIN EVIDENCIA' -and
                $clientCheck[0].evidencia.Contains('causa-arnes=') -and $hostCheck.Count -eq 1 -and
                $hostCheck[0].resultado -eq 'PASA') "S $scenario $operator no sustituye evidencia local del Cliente por el PASA del Host"
        }
        if($scenario -eq 'oclusion'){
            Assert-N2Pure (@($checks | Where-Object {$_.prueba -match '^(Offline|Host|Cliente)-negativa-etiqueta-M2$' -and $_.resultado -eq 'PASA'}).Count -eq $roles.Count -and
                @($failed | Where-Object {$_.prueba -like '*-legibilidad-M2' -and $_.evidencia -match 'senales[\\/]negativa\.png'}).Count -eq $roles.Count) "S $operator oclusion conserva texto/color PASA y hallazgo de legibilidad con PNG"
        }
        $moves=@($script:SignalActions | Where-Object {$_.command.action -eq 'move'})
        $impactCharge=@($script:SignalActions | Where-Object {$_.command.action -eq 'charge' -and $_.command.target -eq 'S2'})[0]
        $chargeIndex=$script:SignalActions.IndexOf($impactCharge)
        Assert-N2Pure ($script:SignalActions[$chargeIndex+1].command.action -eq 'prepare' -and
            $script:SignalActions[$chargeIndex+1].command.target -eq 'M3' -and
            $script:SignalActions[$chargeIndex+2].command.action -eq 'shot' -and
            $script:SignalActions[$chargeIndex+2].command.ability -eq 'Push' -and
            @($script:SignalActions | Where-Object {$_.command.action -eq 'signals-watch' -and $_.command.reason -eq 'impacto'}).Count -eq $roles.Count) "S $operator captura impacto por rol y solo alinea la caja entre adhesion y empuje"
        $s1Preparations=@($script:SignalActions | Where-Object {$_.command.action -eq 'prepare' -and $_.command.target -eq 'S1'})
        Assert-N2Pure ($s1Preparations.Count -eq 5 -and @($s1Preparations | Where-Object {$_.command.fixture -eq 'sentinel-park'}).Count -eq 3 -and
            @($script:SignalActions | Where-Object {$_.command.action -eq 'prepare' -and $_.command.target -eq 'S2' -and $_.command.fixture -eq 'sentinel-park'}).Count -eq 1) "S $operator aisla S1 despues de medir duracion y S2 despues de medir impacto;mantiene aislamiento durante C1"
        foreach($route in @($moves | Select-Object -Last $roles.Count)){
            $fromX=if($route.role -eq $operator){0}else{2};$fromZ=6;$clearance=100.0
            foreach($point in @($route.command.waypoints | Where-Object z -le 20)){
                foreach($sample in 0..100){
                    $p=[pscustomobject]@{x=$fromX+($point.x-$fromX)*$sample/100;y=0;z=$fromZ+($point.z-$fromZ)*$sample/100}
                    foreach($obstacle in @(@(2,10),@(-2,10),@(0,14))){
                        $clearance=[math]::Min($clearance,(Distance-N2 $p ([pscustomobject]@{x=$obstacle[0];y=0;z=$obstacle[1]})))
                    }
                }
                $fromX=$point.x;$fromZ=$point.z
            }
            Assert-N2Pure ($clearance -gt 1.3) "S $operator/$($route.role) carril final evita M1, M2 y caja de impacto con margen mayor a 1.3m"
        }
        if($operator -ne 'Offline'){
            $observer=if($operator -eq 'Host'){'Cliente'}else{'Host'}
            $observerRoute=@($moves | Where-Object role -eq $observer)[-1].command.waypoints
            Assert-N2Pure ($observerRoute[-1].x -eq -2.3 -and $observerRoute[-1].z -eq 34 -and
                $observerRoute[-2].x -eq -2.3 -and $observerRoute[-2].z -eq 31.6) "S $operator observador sale al oeste de Bandeja antes de avanzar mas alla de M4"
            $clearance=[double]::PositiveInfinity
            for($i=7;$i -lt $observerRoute.Count-1;$i++){
                foreach($fraction in 0..100){
                    $x=$observerRoute[$i].x+($observerRoute[$i+1].x-$observerRoute[$i].x)*$fraction/100
                    $z=$observerRoute[$i].z+($observerRoute[$i+1].z-$observerRoute[$i].z)*$fraction/100
                    foreach($bounds in @(@(-6,-2,30.4,31),@(-1.5,1.5,32.25,35.25))){
                        $dx=[math]::Max([math]::Max($bounds[0]-$x,0),$x-$bounds[1])
                        $dz=[math]::Max([math]::Max($bounds[2]-$z,0),$z-$bounds[3])
                        $clearance=[math]::Min($clearance,[math]::Sqrt($dx*$dx+$dz*$dz))
                    }
                }
            }
            Assert-N2Pure ($clearance -gt .4) "S $operator ruta nueva del observador evita Pantalla y Bandeja con margen de capsula"
            Assert-N2Pure ($moves[0].role -eq $observer -and $moves[1].role -eq $operator) "S $operator ordena al observador y luego al operador real"
            # Distancia mínima a la cápsula inmóvil del operador; poses de spawn de S-2.
            $fromX=if($observer -eq 'Host'){-2.0}else{2.0};$fromZ=3.0
            $peer=[pscustomobject]@{x=(-$fromX);y=0;z=3.0};$clearance=[double]::PositiveInfinity
            foreach($point in $moves[0].command.waypoints){
                foreach($sample in 0..100){
                    $p=[pscustomobject]@{x=$fromX+($point.x-$fromX)*$sample/100;y=0;z=$fromZ+($point.z-$fromZ)*$sample/100}
                    $clearance=[math]::Min($clearance,(Distance-N2 $p $peer))
                }
                $fromX=$point.x;$fromZ=$point.z
            }
            Assert-N2Pure ($clearance -gt 1.3) "S $operator ruta inicial evita cápsula del compañero (margen mayor a 1.3m)"
        }
    }
    }
}finally{foreach($name in $saved.Keys){Set-Item "Function:$name" $saved[$name]}}
# Esperas reales del arnés con reloj simulado más lento que el tiempo de pared.
$timingContext=[pscustomobject]@{case='S';folder=$out;processes=@{}}
$originalRead=${function:Read-N2};$script:slowTick=0
function Read-N2($Context,[string]$Role){
    $script:slowTick++;[pscustomobject]@{tick=$script:slowTick;dt=.1;ready=$true;errors=0;id=12;action='move';start=1;end=50;failure=''}
}
function Start-Sleep {param($Milliseconds) [Threading.Thread]::Sleep(250)}
try {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $slow=Wait-N2 $timingContext Offline {param($s) $s.tick -ge 7} 1
    Assert-N2Pure ($slow.tick -eq 7 -and $watch.Elapsed.TotalSeconds -gt 1) 'S un segundo de pared no vence un segundo de presupuesto simulado con progreso'
    $expired=$false
    try {$null=Wait-N2 $timingContext Offline {param($s) $false} 1}catch{
        $expired=$_.Exception.Message -like 'SIN EVIDENCIA: timeout*id=12;accion=move;cita=1..50*'
    }
    Assert-N2Pure $expired 'S agotar ticks sin condicion conserva SIN EVIDENCIA y diagnostico de orden'
}finally{Set-Item Function:Read-N2 $originalRead;Remove-Item Function:Start-Sleep}
# La prueba del reintento usa el lector JSONL real, incluido el tick previo de consumed.
$retryFolder=Join-Path $out 'retry'
foreach($role in 'Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $retryFolder $role)}
$retryContext=[pscustomobject]@{case='S';variant='reintento-sintetico';folder=$retryFolder;processes=@{Host=$true}}
$retryActors=@(@{player=2;magneticVersion=0;lifeGeneration=0;downed=$false;resultTick=0})
$retryArmed=@{eventName='armed';id=6;start=1655;end=1694;actors=$retryActors}
$retryInput=@{eventName='input';id=6;player=2}
$retryHost=Join-Path $retryFolder 'Host/events.jsonl';$retryClient=Join-Path $retryFolder 'Cliente/events.jsonl'
$retryState=Join-Path $retryFolder 'Host/state.json'
foreach($scenario in 'perdido','consumido','otro-jugador','resuelto','rechazado','ventana-abierta','sin-entrada'){
    $hostRows=@();$clientRows=@($retryArmed,$retryInput)
    if($scenario -in 'consumido','otro-jugador'){$hostRows+=@{eventName='consumed';tick=1654;detail=$(if($scenario -eq 'consumido'){'player=2;tick=1655'}else{'player=1;tick=1655'})}}
    if($scenario -in 'resuelto','rechazado'){$hostRows+=@{eventName='resolved';tick=1655;player=2;detail=$(if($scenario -eq 'resuelto'){'reason=Accepted'}else{'reason=InvalidTarget'})}}
    if($scenario -eq 'sin-entrada'){$clientRows=@($retryArmed)}
    $tick=if($scenario -eq 'ventana-abierta'){1695}else{1800}
    [IO.File]::WriteAllText($retryState,(@{tick=$tick;ready=$true;actors=$retryActors} | ConvertTo-Json -Compress -Depth 6))
    [IO.File]::WriteAllText($retryClient,(@($clientRows | ForEach-Object {$_ | ConvertTo-Json -Compress -Depth 6}) -join "`n")+"`n")
    [IO.File]::WriteAllText($retryHost,(@($hostRows | ForEach-Object {$_ | ConvertTo-Json -Compress}) -join "`n")+"`n")
    Assert-N2Pure ((Test-UnconsumedN2 $retryContext Cliente 6) -eq ($scenario -in 'perdido','otro-jugador')) "S reintento seguro $scenario"
}
$savedRetry=@{}
foreach($name in 'Shot-N2','Resolutions-N2','Test-UnconsumedN2','Authority-StateN2','Wait-N2'){$savedRetry[$name]=(Get-Item "Function:$name").ScriptBlock}
function Shot-N2($Context,[string]$Role,[string]$Target,[string]$Ability,[int]$Sign,[uint64]$Tick){
    $script:retryShots++;[pscustomobject]@{id=$script:retryShots;start=100;end=140}
}
function Resolutions-N2($Context,[string]$Role,[int]$Id){
    if(($script:retryScenario -eq 'recuperado' -and $Id -eq 2) -or $script:retryScenario -eq 'aceptado'){
        [pscustomobject]@{detail='player=2;target=1;action=Charge;reason=Accepted'}
    }elseif($script:retryScenario -eq 'rechazo'){[pscustomobject]@{detail='player=2;target=1;action=Charge;reason=InvalidTarget'}}
}
function Test-UnconsumedN2($Context,[string]$Role,[int]$Id){$script:retryScenario -ne 'consumido'}
function Authority-StateN2($Context,$CommandState){$CommandState}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){
    $s=[pscustomobject]@{tick=500};$null=&$Until $s;$s
}
try {
    foreach($scenario in 'recuperado','dos-perdidos','consumido','rechazo','aceptado'){
        $script:retryScenario=$scenario;$script:retryShots=0;$rejected=$false
        try {$null=Charge-N2 $retryContext Cliente M1}catch{$rejected=$true}
        $wanted=if($scenario -in 'recuperado','dos-perdidos'){2}else{1}
        Assert-N2Pure ($script:retryShots -eq $wanted -and $rejected -eq ($scenario -notin 'recuperado','aceptado')) "S carga $scenario limita reintentos y no acredita una resolucion ausente o rechazada"
    }
    $script:resolutionRoles=New-Object 'Collections.Generic.List[string]'
    function Resolutions-N2($Context,[string]$Role,[int]$Id){
        $script:resolutionRoles.Add($Role)
        if($script:resolutionRoles.Count -ge 2 -and $Role -eq 'Cliente'){
            [pscustomobject]@{detail='player=2;target=1;action=Charge;reason=Accepted'}
        }
    }
    Expect-ReasonN2 $retryContext Cliente 7 Accepted
    Assert-N2Pure ($script:resolutionRoles.Count -eq 2 -and @($script:resolutionRoles | Where-Object {$_ -ne 'Cliente'}).Count -eq 0) 'S espera en Host conserva identidad Cliente al buscar resolucion tardia'
}finally{foreach($name in $savedRetry.Keys){Set-Item "Function:$name" $savedRetry[$name]}}
# G: evaluadores reales con datos deliberadamente buenos, malos y ausentes; nunca acredita Unity.
$gctx=[pscustomobject]@{case='G';variant='sintetica';folder=$out;processes=@{}}
$grow=[pscustomobject]@{ready=$true;eventName='tick';tick=100;time=2;dt=.02;positive=1;guardian=[pscustomobject]@{
    mass=80;kinematic=$false;gravity=$true;velocity=[pscustomobject]@{x=0;y=.15625;z=1};
    adhered=$true;expires=300;sign=1;position=[pscustomobject]@{x=0;y=0;z=0}};
    sentinels=@([pscustomobject]@{catalog=2;mass=60;kinematic=$false;gravity=$true;velocity=[pscustomobject]@{x=0;y=.20833;z=1.33333}})}
Assert-N2Pure ((Body-N2 $grow G).mass -eq 80 -and (Body-N2 $grow S2).mass -eq 60) 'G conserva identidad separada sin desplazar S2'
$savedStage=@{}
foreach($name in 'Wait-N2','Read-N2','Prepare-N2'){$savedStage[$name]=(Get-Item "Function:$name").ScriptBlock}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){
    $null=Assert-N2Pure (!(&$Until ([pscustomobject]@{}))) 'CP preparacion espera a un catalogo presente'
    $s=[pscustomobject]@{guardian=[pscustomobject]@{ai='Patrol';nav=$true;adhered=$false}}
    $null=Assert-N2Pure (&$Until $s) 'CP preparacion acepta la muestra valida del Wait'
    $s
}
function Read-N2 {throw 'CP segunda lectura transitoria no debe ocurrir'}
function Prepare-N2($Context,[string]$Fixture,[string]$Target,$Position,$Yaw){$script:cpStageTarget=$Target}
try {
    Guardian-StageN2 $gctx
    Assert-N2Pure ($script:cpStageTarget -eq 'G') 'CP Stage conserva la muestra de Wait sin otra lectura que pueda ser nula'
}finally{foreach($name in $savedStage.Keys){Set-Item "Function:$name" $savedStage[$name]}}
# Mismos sondeos de alcance/vida para S2 y G; una reaparicion invalida el recorrido.
$savedPreflight=@{}
foreach($name in 'Read-N2','Ready-N2','Send-N2'){$savedPreflight[$name]=(Get-Item "Function:$name").ScriptBlock}
$script:cpProbeLife=1;$script:cpProbeOK=$true
$script:cpLocal=[pscustomobject]@{ready=$true;localPlayer=1;eye=[pscustomobject]@{x=0;y=1.5;z=32}}
function Read-N2 {$script:cpLocal}
function Ready-N2 {$script:cpLocal}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    [pscustomobject]@{id=1;tick=100;ready=$true;recoveryPending=$false;positive=0;negative=0;capacity=2;
        guardian=[pscustomobject]@{sign=0};sentinels=@([pscustomobject]@{catalog=2;sign=0});
        preflight=[pscustomobject]@{player=1;target=$Command.target;action=$Command.fixture;ability=$Command.ability;
            ok=$script:cpProbeOK;origin=$script:cpLocal.eye;lifeGeneration=$script:cpProbeLife;reason='Accepted';collider='actor';distance=5;range=10}}
}
try {
    $probeContext=[pscustomobject]@{case='G';folder=$out;processes=@{}}
    foreach($target in 'S2','G'){foreach($ability in 'Push','Gravity','Magnetism'){
        Preflight-N2 $probeContext Offline $target $ability
        Assert-N2Pure ($probeContext.signalLives.Offline -eq 1) "CP G comprueba alcance y vida antes de $target/$ability"
    }}
    $script:cpProbeLife=3;$blocked=$false
    try{Preflight-N2 $probeContext Offline G Push}catch{$blocked=$_.Exception.Message -like 'SIN EVIDENCIA:*reaparecio*'}
    Assert-N2Pure $blocked 'CP reaparicion no continua con disparos desde spawn ni acredita Accepted'
    $script:cpProbeLife=1;$script:cpProbeOK=$false;$blocked=$false
    try{Preflight-N2 $probeContext Offline S2 Push}catch{$blocked=$_.Exception.Message -like 'SIN EVIDENCIA: precondicion*'}
    Assert-N2Pure $blocked 'CP sondeo fuera de alcance corta antes del disparo'
}finally{foreach($name in $savedPreflight.Keys){Set-Item "Function:$name" $savedPreflight[$name]}}
foreach($ability in 'Push','Gravity'){
    foreach($scenario in 'valido','misma-respuesta','ausente','masa-incorrecta'){
        $standard=Clone-N2Pure $grow;$guardian=Clone-N2Pure $grow
        if($scenario -eq 'misma-respuesta'){$guardian.guardian.velocity=$standard.sentinels[0].velocity}
        if($scenario -eq 'masa-incorrecta'){$guardian.guardian.mass=60}
        $gr=if($scenario -eq 'ausente'){@()}else{@($guardian)}
        $first=$script:N2Checks.Count;$thrown=$false
        try{Guardian-MassN2 $gctx @($standard) $gr $ability}catch{$thrown=$true}
        $expected=if($scenario -eq 'valido'){'PASA'}elseif($scenario -eq 'ausente'){'SIN EVIDENCIA'}else{'FALLA'}
        Assert-N2Pure ($script:N2Checks[$first].resultado -eq $expected -and $thrown -eq ($expected -ne 'PASA')) "G2 $ability/$scenario no acredita fuerzas iguales ni muestras ausentes"
    }
}
foreach($scenario in 'valido','vence-tarde','cupo-no-liberado','deriva','sin-adhesion','sin-liberacion'){
    $on=Clone-N2Pure $grow;$off=Clone-N2Pure $grow
    $off.tick=300;$off.guardian.adhered=$false;$off.guardian.sign=0;$off.positive=0
    if($scenario -eq 'vence-tarde'){$off.tick=304}
    if($scenario -eq 'cupo-no-liberado'){$off.positive=1}
    $rows=@($on,$off)
    if($scenario -eq 'deriva'){$moving=Clone-N2Pure $on;$moving.tick=200;$moving.guardian.position.x=.1;$rows=@($on,$moving,$off)}
    if($scenario -eq 'sin-adhesion'){$rows=@($off)}
    if($scenario -eq 'sin-liberacion'){$rows=@($on)}
    $first=$script:N2Checks.Count
    try{Guardian-DurationN2 $gctx $rows}catch{}
    $expected=if($scenario -eq 'valido'){'PASA'}elseif($scenario -in 'sin-adhesion','sin-liberacion'){'SIN EVIDENCIA'}else{'FALLA'}
    Assert-N2Pure ($script:N2Checks[$first].resultado -eq $expected) "G4 temporizador $scenario exige duracion/quietud/liberacion observadas"
}
$originalSend=${function:Send-N2};$script:cpIsolationCalls=New-Object 'Collections.Generic.List[object]'
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    $script:cpIsolationCalls.Add([pscustomobject]@{role=$Role;command=$Command})
    if($Command.action -eq 'prepare'){
        [pscustomobject]@{sentinels=@([pscustomobject]@{catalog=1;qaIsolated=$true},[pscustomobject]@{catalog=2;qaIsolated=$true})}
    }
}
try {
    foreach($role in 'Offline','Host','Cliente'){
        $isolationContext=[pscustomobject]@{case='G';variant='aislamiento-sintetico';processes=@{}}
        if($role -ne 'Offline'){$isolationContext.processes.Host=$true}
        foreach($target in 'S1','S2'){
            Isolate-SentinelN2 $isolationContext $target
            $call=$script:cpIsolationCalls[-1]
            Assert-N2Pure ($call.role -eq $(if($role -eq 'Offline'){'Offline'}else{'Host'}) -and
                $call.command.fixture -eq 'sentinel-park' -and $call.command.target -eq $target -and
                $script:N2Checks[-1].prueba -like 'ARTIFICIAL-*') "CP $role aisla $target en autoridad y lo identifica como artificial"
        }
        $beforeCalls=$script:cpIsolationCalls.Count
        To-C1N2 $isolationContext $role
        Assert-N2Pure ($script:cpIsolationCalls.Count -eq $beforeCalls+1 -and
            $script:cpIsolationCalls[-1].command.action -eq 'move' -and
            $script:cpIsolationCalls[-1].command.waypoints.Count -eq 9) "CP G/$role conserva ruta C1 sin esperar pose transitoria del actor aislado"
    }
}finally{Set-Item Function:Send-N2 $originalSend}
$savedG=@{}
foreach($name in 'Send-N2','Wait-N2','Rows-N2','Converge-GuardianN2'){$savedG[$name]=(Get-Item "Function:$name").ScriptBlock}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    $script:guardianCommand=$Command;$script:guardianRole=$Role
    [pscustomobject]@{guardianParked=$true;guardian=[pscustomobject]@{encounterActive=$false;canCatchLocal=$false}}
}
try{
    foreach($role in 'Offline','Host','Cliente'){
        $parkctx=[pscustomobject]@{case='S';variant='sintetica';processes=@{}}
        if($role -ne 'Offline'){$parkctx.processes.Host=$true}
        Park-GuardianN2 $parkctx
        Assert-N2Pure ($script:guardianRole -eq $(if($role -eq 'Offline'){'Offline'}else{'Host'}) -and
            $script:guardianCommand.fixture -eq 'guardian-park' -and $script:N2Checks[-1].prueba -like 'ARTIFICIAL-*') "E/F/S $role aparca solo en autoridad y registra preparacion artificial"
    }
    $blocked=$false;try{Park-GuardianN2 $gctx}catch{$blocked=$_.Exception.Message -like 'FALLA:*prohibido en G*'}
    Assert-N2Pure $blocked 'G prohibe heredar aparcamiento E/F/S'
    function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){$script:gDead}
    function Converge-GuardianN2($Context,[uint64]$After){}
    function Rows-N2($Context,[string]$Role,[string]$Event,[uint64]$FromTick){
        if($Event -eq 'neutralized'){$script:gCause}else{$script:gHistory}
    }
    foreach($scenario in 'valido','otra-entidad','otro-impactor','caida','sin-evento','adhesion-vencida'){
        $pre=Clone-N2Pure $grow;$pre.tick=110;$pre.guardian | Add-Member ai Manipulated
        $script:gDead=Clone-N2Pure $pre;$script:gDead.tick=111;$script:gDead.guardian.ai='Neutralized'
        $script:gDead.guardian.adhered=$false;$script:gDead.guardian.sign=0;$script:gDead.positive=0
        $script:gDead.guardian | Add-Member entity 1002
        $script:gDead | Add-Member guardianBox ([pscustomobject]@{entity=106})
        if($scenario -eq 'adhesion-vencida'){$pre.guardian.expires=111}
        $script:gHistory=@($pre,$script:gDead)
        $script:gCause=@([pscustomobject]@{tick=111;impactor=106;detail='cause=Impact;tick=111;sentinel=1002'})
        if($scenario -eq 'otra-entidad'){$script:gCause[0].detail='cause=Impact;tick=111;sentinel=1001'}
        if($scenario -eq 'caida'){$script:gCause[0].detail='cause=Fall;tick=111;sentinel=1002'}
        if($scenario -eq 'otro-impactor'){$script:gCause[0].impactor=1001}
        if($scenario -eq 'sin-evento'){$script:gCause=@()}
        $first=$script:N2Checks.Count
        try{$null=Guardian-ImpactN2 $gctx ([pscustomobject]@{start=110}) ([pscustomobject]@{start=100})}catch{}
        $checks=@($script:N2Checks | Select-Object -Skip $first)
        $expected=if($scenario -eq 'valido'){'PASA'}elseif($scenario -eq 'adhesion-vencida'){'FALLA'}else{'SIN EVIDENCIA'}
        Assert-N2Pure ((Verdict-N2 $first PASA 'fin sintetico').result -eq $expected -and $checks.Count -gt 0) "G3/G4 $scenario exige Impact de G antes del vencimiento"
    }
}finally{foreach($name in $savedG.Keys){Set-Item "Function:$name" $savedG[$name]}}
# CQ: reproducir la frontera Warp/tick y rechazar capturas/desplazamientos reales.
$originalRows=${function:Rows-N2}
function Rows-N2($Context,[string]$Role,[string]$Event,[uint64]$FromTick){$script:cqInactiveRows | Where-Object tick -ge $FromTick}
try {
    foreach($scenario in 'valido','se-mueve','persigue','captura','reactivado','reaparece','actor-ausente','ventana-corta','sin-ticks'){
        $before=[pscustomobject]@{tick=15;guardian=[pscustomobject]@{position=[pscustomobject]@{x=-2;y=.0833;z=4.2}}}
        $post=[pscustomobject]@{eventName='tick';ready=$true;tick=16;time=.32;guardian=[pscustomobject]@{
            position=$before.guardian.position;encounterActive=$false;canCatchLocal=$false;ai='Patrol'};
            actors=@([pscustomobject]@{player=1;downed=$false;lifeGeneration=1})}
        $old=Clone-N2Pure $post;$old.tick=15;$old.time=.3;$old.guardian.position.x=9;$old.guardian.position.z=44
        $last=Clone-N2Pure $post;$last.tick=76;$last.time=1.52
        switch($scenario){
            'se-mueve'{$last.guardian.position.x+=.1}
            'persigue'{$last.guardian.ai='Chase'}
            'captura'{$last.guardian.canCatchLocal=$true}
            'reactivado'{$last.guardian.encounterActive=$true}
            'reaparece'{$last.actors[0].lifeGeneration=2}
            'actor-ausente'{$last.actors=@()}
            'ventana-corta'{$last.time=.5}
        }
        $script:cqInactiveRows=@($old,$post,$last)
        if($scenario -eq 'sin-ticks'){$script:cqInactiveRows=@($old)}
        $first=$script:N2Checks.Count
        try{Guardian-InactiveN2 $gctx $before 1 1}catch{}
        $expected=if($scenario -eq 'valido'){'PASA'}elseif($scenario -in 'ventana-corta','sin-ticks'){'SIN EVIDENCIA'}else{'FALLA'}
        Assert-N2Pure ($script:N2Checks[$first].resultado -eq $expected) "CQ G1 $scenario excluye tick anterior al Warp sin ocultar fallos reales"
    }
}finally{Set-Item Function:Rows-N2 $originalRows}
$originalSend=${function:Send-N2}
function Send-N2($Context,[string]$Role,[hashtable]$Command){$script:cqRoute=$Command}
try {
    $x=[decimal]8.234567642211914;$z=[decimal]43.82709884643555
    Move-N2 $gctx Cliente (,@($x,($z+1)))
    Assert-N2Pure ($script:cqRoute.waypoints.Count -eq 1 -and $script:cqRoute.waypoints[0].x -eq $x -and $script:cqRoute.waypoints[0].z -eq $z+1) 'CQ G5 ruta decimal de un punto conserva x/z en PS5.1'
    $rejected=$false;try{Move-N2 $gctx Cliente @($x,$z)}catch{$rejected=$_.Exception.Message -like 'SIN EVIDENCIA: ruta requiere*'}
    Assert-N2Pure $rejected 'CQ ruta aplanada se diagnostica antes de enviar entrada'
}finally{Set-Item Function:Send-N2 $originalSend}
foreach($eyeY in 1.58,1.65){
    $eye=[pscustomobject]@{x=8.81;y=$eyeY;z=40}
    $center=[pscustomobject]@{x=8.2346;y=1.0833;z=43.8271}
    $target=Guardian-RayTargetN2 $eye $center
    $ratio=($center.y-$eye.y)/($target.y-$eye.y)
    $through=[pscustomobject]@{x=$eye.x+($target.x-$eye.x)*$ratio;y=$center.y;z=$eye.z+($target.z-$eye.z)*$ratio}
    Assert-N2Pure ((Distance-N2 $center $through) -lt .0001 -and $ratio -gt 0 -and $ratio -lt 1 -and (Distance-N2 $eye $target) -lt 10) "CQ G5 ojo $eyeY prolonga el rayo por el centro y deja el blanco dentro del alcance"
}
$rejected=$false
try{$null=Guardian-RayTargetN2 ([pscustomobject]@{x=0;y=1;z=0}) ([pscustomobject]@{x=0;y=1;z=3})}catch{$rejected=$_.Exception.Message.StartsWith('SIN EVIDENCIA:')}
Assert-N2Pure $rejected 'CQ G5 geometria imposible no provoca division por cero ni acredita paso por restos'
# CQ F3: ejecutar la secuencia real con transporte simulado, incluida la ventana de entrada tardía.
$savedF3=@{}
foreach($name in 'Start-N2','Wait-N2','Ready-N2','Read-N2','Send-N2','Solve-C1N2','Charge-N2','Rows-N2','Converge-N2'){
    $savedF3[$name]=(Get-Item "Function:$name").ScriptBlock
}
$script:cqF3Calls=New-Object 'Collections.Generic.List[string]'
function Start-N2($Context,[string]$Role,[switch]$Deferred){$Context.processes[$Role]=$true}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){[pscustomobject]@{joinReady=$true}}
function Ready-N2($Context,[string]$Role){$script:cqFirstClient}
function Read-N2($Context,[string]$Role){$null}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    $fixture=if($Command.ContainsKey('fixture')){$Command.fixture}else{''}
    $target=if($Command.ContainsKey('target')){$Command.target}else{''}
    $script:cqF3Calls.Add("$Role/$($Command.action)/$fixture/$target")
    if($fixture -eq 'sentinel-park'){
        [pscustomobject]@{sentinels=@([pscustomobject]@{catalog=1;qaIsolated=$true},[pscustomobject]@{catalog=2;qaIsolated=$true})}
    }
}
function Solve-C1N2($Context,[string]$Role){$script:cqF3Calls.Add('C1')}
function Charge-N2($Context,[string]$Role,[string]$Target,[int]$Sign){
    $script:cqF3Calls.Add("carga/$Target")
    [pscustomobject]@{start=100;end=108;sentinels=@([pscustomobject]@{catalog=1;expires=356})}
}
function Rows-N2($Context,[string]$Role,[string]$Event){
    if($Role -eq 'Cliente'){$script:cqFirstClient}else{[pscustomobject]@{ready=$true;players=2;tick=210}}
}
function Converge-N2($Context,[uint64]$After,[scriptblock]$Predicate){$script:cqF3Calls.Add('convergencia')}
try {
    foreach($scenario in 'vigente','vencido'){
        $script:cqF3Calls.Clear()
        $script:cqFirstClient=[pscustomobject]@{ready=$true;gate=$true;latched=4;positive=1;negative=1;
            sentinels=@([pscustomobject]@{catalog=1;tick=$(if($scenario -eq 'vigente'){220}else{357});adhered=$true;expires=356});
            bodies=@([pscustomobject]@{catalog=4;latched=$true})}
        $f3ctx=[pscustomobject]@{case='F3';variant='CQ-sintetica';processes=@{Host=$true};room='sintetica'}
        $first=$script:N2Checks.Count
        try{Test-F3N2 $f3ctx}catch{}
        Assert-N2Pure (($script:cqF3Calls -join '|').Contains('Host/prepare/sentinel-park/S1|Host/prepare/sentinel-park/S2|Host/move//|C1|Host/prepare/sentinel-unpark/S1|Host/prepare/sentinel/S1|Cliente/join//|carga/S1')) "CQ F3 $scenario aisla durante C1 y libera S1 antes de la entrada y carga real"
        $expected=if($scenario -eq 'vigente'){'PASA'}else{'SIN EVIDENCIA'}
        Assert-N2Pure ($script:N2Checks[-1].prueba -eq 'entrada-tardia-estado-inicial' -and
            $script:N2Checks[-1].resultado -eq $expected -and ('convergencia' -in $script:cqF3Calls) -eq ($scenario -eq 'vigente')) "CQ F3 $scenario conserva la exigencia del primer snapshot anterior al vencimiento"
    }
}finally{foreach($name in $savedF3.Keys){Set-Item "Function:$name" $savedF3[$name]}}
$unsupported=Clone-N2Pure $view;$unsupported.signals | Add-Member proxyGeometrySupported $false
Assert-N2Pure (!(Test-HighlightSignalsN2 $unsupported M1)) 'S geometria proxy no soportada no acredita silueta'
@{tipo='arnes-puro-sintetico';pruebas=$script:N2Pure;resultado='PASA';nota='No acredita E1..F5, S, G ni ejecucion Unity'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'pruebas-puras.json') -Encoding UTF8
Write-Output "PASA arnes puro: $script:N2Pure comprobaciones. No verificado en Unity."
