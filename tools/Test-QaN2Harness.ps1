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
$script:N2Pure=0
function Assert-N2Pure([bool]$Passed,[string]$Message){
    if(!$Passed){throw "FALLA arnes puro: $Message"};$script:N2Pure++;Write-Output "PASA: $Message"
}
foreach($file in 'Run-QaN2.ps1','Resumen-QaN2.ps1','N2Qa.Common.ps1','N2Qa.Cases.ps1'){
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
$rows=@(
    @{eventName='resolved';tick=700;player=2;detail='player=2;target=1;action=Charge;reason=Accepted'},
    @{eventName='resolved';tick=700;player=3;detail='player=3;target=2;action=Charge;reason=ChargeLimit'},
    @{eventName='resolved';tick=702;player=2;detail='player=2;target=3;action=Charge;reason=Accepted'})
[IO.File]::WriteAllText($events,(@($rows | ForEach-Object {$_ | ConvertTo-Json -Compress}) -join "`n")+"`n")
$clientEvents=@(@{eventName='armed';id=3;start=700;end=701},@{eventName='input';id=3;player=2})
[IO.File]::WriteAllText((Join-Path $out 'Cliente/events.jsonl'),(@($clientEvents | ForEach-Object {$_ | ConvertTo-Json -Compress}) -join "`n")+"`n")
$ctx.processes.Host=$true
$resolved=@(Resolutions-N2 $ctx Cliente 3)
Assert-N2Pure ($resolved.Count -eq 1 -and $resolved[0].player -eq 2 -and $resolved[0].tick -eq 700) 'Resoluciones se filtran por jugador y ventana de cita'
$failure=$false;try {Check-N2 $ctx prueba-sin-muestra $false $true 'sintetica'}catch{$failure=$_.Exception.Message.StartsWith('SIN EVIDENCIA:')}
Assert-N2Pure $failure 'Predicado cierto sin muestra sigue SIN EVIDENCIA'
$failure=$false;try {Check-N2 $ctx prueba-fallo $true $false 'sintetica'}catch{$failure=$_.Exception.Message.StartsWith('FALLA:')}
Assert-N2Pure $failure 'Defecto observado se distingue de ausencia de evidencia'
@{tipo='arnes-puro-sintetico';pruebas=$script:N2Pure;resultado='PASA';nota='No acredita E1..F5 ni ejecucion Unity'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'pruebas-puras.json') -Encoding UTF8
Write-Output "PASA arnes puro: $script:N2Pure comprobaciones. No verificado en Unity."
