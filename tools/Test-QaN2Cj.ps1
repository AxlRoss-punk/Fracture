<# Regresiones CJ: ventanas reales de S-8, lectores acotados y reapariciones.
   Solo sintéticas; no abre Unity, no arranca Players ni acredita el caso S. #>
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(!$OutputDirectory -or (Test-Path -LiteralPath $OutputDirectory)){throw 'Se requiere salida nueva'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$root=if($PSScriptRoot){$PSScriptRoot}else{Join-Path (Get-Location).Path tools}
$n2ToolRoot=$root
foreach($name in 'N2Qa.Common.ps1','N2Qa.Cases.ps1','N2Qa.Signals.ps1'){
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $root $name))))
}
$script:CjCount=0
function Assert-Cj([bool]$Passed,[string]$Message){
    if(!$Passed){throw "FALLA CJ: $Message"};$script:CjCount++;Write-Output "PASA CJ: $Message"
}
function Write-CjRows([string]$Path,$Rows){
    [IO.File]::WriteAllText($Path,(@($Rows | ForEach-Object {$_ | ConvertTo-Json -Compress -Depth 12}) -join "`n")+"`n")
}
function Clone-Cj($Value){$Value | ConvertTo-Json -Depth 12 | ConvertFrom-Json}
$ctx=[pscustomobject]@{case='S';variant='CJ';folder=$out;processes=@{};ids=@{}}
foreach($role in 'Offline','Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $out $role)}
$path=Join-Path $out 'Offline/events.jsonl'
[IO.File]::WriteAllText($path,"{`"eventName`":`"tick`",`"tick`":1}`n{`"eventName`":`"tick`",`"tick`":1000,`"sentinels`": [{`"tick`":1}]}`n{`"eventName`":`"input`",`"tick`":1001}`n{`"eventName`":`"tick`",`"tick`":1002}`n{`"eventName`":`"tick`",`"tick`":1003}")
$rows=@(Rows-N2 $ctx Offline tick -FromTick 1000)
Assert-Cj ($rows.Count -eq 2 -and $rows[0].tick -eq 1000 -and $rows[1].tick -eq 1002) 'Rows incluye frontera, excluye pasado/otro evento/ultima linea incompleta y usa tick exterior'
Assert-Cj (@(Rows-N2 $ctx Offline tick -FromTick 1003).Count -eq 0) 'Rows no acredita el fragmento final aunque parezca JSON valido'
$rows=@(Tail-N2 $ctx Offline tick -FromTick 1000)
Assert-Cj ($rows.Count -eq 2 -and $rows[0].tick -eq 1000) 'Tail aplica la misma frontera que Rows'
Assert-Cj (@(Tail-N2 $ctx Offline tick -FromTick 1000).Count -eq 0) 'Tail no duplica lineas ni consume fragmentos'
[IO.File]::AppendAllText($path,"`n{`"eventName`":`"tick`",`"tick`":1004,`"detail`":`"− UNIDO`"}`n")
$rows=@(Tail-N2 $ctx Offline tick -FromTick 1000)
Assert-Cj ($rows.Count -eq 2 -and $rows[0].tick -eq 1003 -and $rows[1].detail -ceq '− UNIDO') 'Tail recupera el fragmento completado y conserva UTF8'
[IO.File]::AppendAllText($path,"{`"eventName`":`"tick`",`"tick`":1005,corrupto}`n")
foreach($reader in 'Rows-N2','Tail-N2'){
    $failed=$false
    try{$null=& $reader $ctx Offline tick -FromTick 1000}catch{$failed=$_.Exception.Message.StartsWith('FALLA: JSONL corrupto:')}
    Assert-Cj $failed "$reader no oculta corrupcion dentro de la ventana solicitada"
}
Write-CjRows $path @(@{eventName='armed';id=41;tick=1000},@{eventName='armed';id=42;tick=1001},
    @{eventName='input';id=42;tick=1002;player=2},@{eventName='armed';id=43;tick=1003})
$rows=@(Rows-N2 $ctx Offline armed -Id 42 -FromTick 1000)
Assert-Cj ($rows.Count -eq 1 -and $rows[0].id -eq 42 -and $rows[0].tick -eq 1001) 'Rows acota identidad y cita sin admitir otro evento o id'
Assert-Cj (@(Rows-N2 $ctx Offline armed -Id 53).Count -eq 0) 'Rows no inventa una orden ausente al acotar por id'
$folder=Join-Path $out 'utf8-parcial'
$null=New-Item -ItemType Directory -Path (Join-Path $folder Offline)
$unicodePath=Join-Path $folder 'Offline/events.jsonl'
$unicodeContext=[pscustomobject]@{folder=$folder}
$bytes=[Text.Encoding]::UTF8.GetPreamble()+[Text.Encoding]::UTF8.GetBytes("{`"eventName`":`"tick`",`"tick`":42,`"detail`":`"− UNIDO`"}`r`n")
$cut=[Array]::IndexOf($bytes,[byte]0xE2)
[IO.File]::WriteAllBytes($unicodePath,[byte[]]$bytes[0..$cut])
Assert-Cj (@(Tail-N2 $unicodeContext Offline tick).Count -eq 0) 'Lector nativo conserva BOM y caracter multibyte incompleto sin inventar linea'
$writer=[IO.File]::Open($unicodePath,'Append','Write',([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
try{
    $writer.Write($bytes,$cut+1,$bytes.Length-$cut-1);$writer.Flush()
    $unicode=@(Tail-N2 $unicodeContext Offline tick)
    Assert-Cj ($unicode.Count -eq 1 -and $unicode[0].detail -ceq '− UNIDO') 'Lector nativo completa UTF8/CRLF con escritor concurrente y sin duplicacion'
}finally{$writer.Dispose()}
function State-Cj([uint64]$Tick){
    $s=[pscustomobject]@{eventName='tick';tick=$Tick;ready=$true;errors=0;dt=.01;time=$Tick*.01;renderTime=$Tick*.01;
        positive=0;negative=1;capacity=2;latched=4;gate=$true;gatePending=$false;recoveryPending=$false;requiresGravity=$true;
        bodies=@();sentinels=@()}
    foreach($i in 1..7){
        $body=[pscustomobject]@{catalog=$(if($i -le 5){$i}else{$i-5});id=$i;tick=$Tick;sign=$(if($i -eq 4){-1}else{0});
            expires=0;latched=($i -eq 4);adhered=$false;ai='Patrol';gravity=$false;gravityEnd=0;
            position=[pscustomobject]@{x=0;y=0;z=0};rotation=[pscustomobject]@{x=0;y=0;z=0;w=1}}
        if($i -le 5){$s.bodies+=@($body)}else{$s.sentinels+=@($body)}
    };$s
}
# El proxy conserva un RemoteRenderTime anterior a After; no perder sus extremos al acotar.
$ctx.processes=@{Host=$true;Cliente=$true}
$hostPath=Join-Path $out 'Host/events.jsonl';$clientPath=Join-Path $out 'Cliente/events.jsonl'
$history=@(990..1003 | ForEach-Object {State-Cj $_})
$clients=@(1..3 | ForEach-Object {
    $s=State-Cj (1010+$_);foreach($b in $s.sentinels){$b.tick=1000+$_};$s.renderTime=(989.5+$_)*$s.dt;$s
})
Write-CjRows $hostPath $history;Write-CjRows $clientPath $clients
Converge-N2 $ctx 1000 {param($s) $s.gate} 0
Assert-Cj ($script:N2Checks[-1].resultado -eq 'PASA' -and $script:N2Conv[$out].history.ContainsKey('990') -and
    $script:N2Conv[$out].history.ContainsKey('993')) 'Convergencia conserva extremos atrasados y exige tres snapshots con poses alineadas'
foreach($scenario in 'sin-extremo','signo-distinto','sin-muestras'){
    $folder=Join-Path $out $scenario
    foreach($role in 'Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $folder $role)}
    $c=Clone-Cj $clients;$h=Clone-Cj $history
    if($scenario -eq 'sin-extremo'){$h=@($h | Where-Object tick -ge 991)}
    if($scenario -eq 'signo-distinto'){foreach($sample in $c){$sample.bodies[3].sign=1}}
    if($scenario -eq 'sin-muestras'){$c=@()}
    Write-CjRows (Join-Path $folder 'Host/events.jsonl') $h
    Write-CjRows (Join-Path $folder 'Cliente/events.jsonl') $c
    $local=[pscustomobject]@{case='S';variant=$scenario;folder=$folder;processes=@{Host=$true;Cliente=$true}}
    $failed=$false;try{Converge-N2 $local 1000 {param($s) $true} 0}catch{$failed=$_.Exception.Message.StartsWith('SIN EVIDENCIA: convergencia')}
    Assert-Cj $failed "Convergencia $scenario sigue SIN EVIDENCIA"
}
# Si el cliente llega en la segunda vuelta, no adelantar el cursor Host y descartar el pasado necesario.
$folder=Join-Path $out 'cliente-tardio'
foreach($role in 'Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $folder $role)}
Write-CjRows (Join-Path $folder 'Host/events.jsonl') $history
Write-CjRows (Join-Path $folder 'Cliente/events.jsonl') @()
$local=[pscustomobject]@{case='S';variant='cliente-tardio';folder=$folder;processes=@{Host=$true;Cliente=$true}}
function Start-Sleep {param($Milliseconds)
    [IO.File]::AppendAllText((Join-Path $folder 'Cliente/events.jsonl'),(@($clients | ForEach-Object {$_ | ConvertTo-Json -Compress -Depth 12}) -join "`n")+"`n")
}
try{Converge-N2 $local 1000 {param($s) $s.gate} 1}
finally{Remove-Item Function:Start-Sleep}
Assert-Cj ($script:N2Conv[$folder].history.ContainsKey('990')) 'Cliente tardio conserva el pasado Host hasta conocer el RemoteRenderTime necesario'
# Captura real del lector, con miles de registros anteriores que no deben deserializarse.
$past=1..999 | ForEach-Object { '{"eventName":"tick","tick":'+$_+',"ready":false}' }
$pre=State-Cj 1000;$pre.latched=0;$pre.gate=$false;$pre.bodies[3].latched=$false;$pre.bodies[3].gravity=$true;$pre.bodies[3].gravityEnd=12
$capture=State-Cj 1001
[IO.File]::WriteAllText($path,($past -join "`n")+"`n")
[IO.File]::AppendAllText($path,($pre|ConvertTo-Json -Compress -Depth 12)+"`n"+($capture|ConvertTo-Json -Compress -Depth 12)+"`n")
$originalWait=${function:Wait-N2}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){$capture}
try{
    $ctx.processes=@{}
    $null=Captured-N2 $ctx Offline M4 1001
    Assert-Cj ($script:N2Checks[-1].prueba -eq 'C1-M4-gravedad-vigente' -and $script:N2Checks[-1].resultado -eq 'PASA') 'Captura conserva muestra anterior, gravedad vigente y captura real tras acotar'
    $pre.bodies[3].gravity=$false
    Write-CjRows $path @($pre,$capture)
    $null=Captured-N2 $ctx Offline M4 1001
    Assert-Cj ($script:N2Checks[-1].resultado -eq 'FALLA') 'Captura sin gravedad previa conserva FALLA'
}finally{Set-Item Function:Wait-N2 $originalWait}
# Demora de lectura medida en S-8: una certificacion de 1300 ticks antes de empujar perderia la adhesion.
$saved=@{}
foreach($name in 'Shot-N2','Wait-N2','Read-N2','Prepare-N2','Resolutions-N2'){$saved[$name]=(Get-Item "Function:$name").ScriptBlock}
function Shot-N2($Context,[string]$Role,[string]$Target,[string]$Ability){
    $script:CjActions.Add("shot-$Target-$Ability-$Role")
    if($Ability -eq 'Magnetism'){$script:CjTick=7074;return [pscustomobject]@{id=42}}
    $script:CjPushTick=$script:CjTick+32
    if($script:CjPushTick -ge 7291){throw 'FALLA: adhesion vencida antes del empuje'}
}
function Read-N2($Context,[string]$Role){
    $script:CjPoseRole=$Role
    if($script:CjScenario -eq 'sin-pose'){return $null}
    $eye=if($Role -eq 'Cliente'){[pscustomobject]@{x=.1044921875;y=1.58;z=5.84375}}else{[pscustomobject]@{x=-.10366;y=1.58;z=5.84451}}
    if($script:CjScenario -eq 'sin-espacio'){$eye=[pscustomobject]@{x=0;y=1.58;z=13.5}}
    [pscustomobject]@{ready=$true;eye=$eye}
}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){
    $script:CjWaitRole=$Role
    $s=[pscustomobject]@{sentinels=@([pscustomobject]@{catalog=2;adhered=($script:CjScenario -notin 'rechazo','sin-entrada','vencida');position=[pscustomobject]@{x=-.423648;y=.0833;z=16.118238}})}
    if(!(&$Until $s)){throw 'SIN EVIDENCIA: timeout de observacion'};$s
}
function Prepare-N2($Context,[string]$Fixture,[string]$Target,$Position){
    $script:CjActions.Add("prepare-$Fixture-$Target");$script:CjBox=$Position;$script:CjTick+=8
}
function Resolutions-N2($Context,[string]$Role,[int]$Id){
    $script:CjActions.Add("certificar-$Role-$Id");$script:CjTick+=1300
    if($script:CjScenario -eq 'sin-entrada'){return}
    $reason=if($script:CjScenario -eq 'rechazo'){'InvalidTarget'}else{'Accepted'}
    [pscustomobject]@{detail="player=2;target=1031;action=Charge;reason=$reason"}
}
try{
    foreach($role in 'Offline','Host','Cliente'){
        $ctx.processes=if($role -eq 'Offline'){@{}}else{@{Host=$true;Cliente=$true}}
        foreach($scenario in 'aceptada','rechazo','sin-entrada','vencida','sin-pose','sin-espacio'){
            $script:CjScenario=$scenario;$script:CjActions=New-Object 'Collections.Generic.List[string]';$script:CjPushTick=0
            $failure='';try{Impact-SignalsN2 $ctx $role}catch{$failure=$_.Exception.Message}
            $pushed=@($script:CjActions | Where-Object {$_ -like 'shot-M3-*'})
            Assert-Cj (($scenario -eq 'aceptada') -eq ($pushed.Count -eq 1 -and !$failure)) "$role/$scenario empuja solo tras observar adhesion vigente y pose local valida"
            if($scenario -eq 'aceptada'){
                Assert-Cj ($script:CjPushTick -lt 7291 -and $script:CjActions[0] -eq "shot-S2-Magnetism-$role" -and
                    $script:CjActions[1] -eq 'prepare-body-M3' -and $script:CjActions[2] -eq "shot-M3-Push-$role" -and
                    $script:CjActions[3] -eq "certificar-$role-42") "$role envia impacto dentro de cuatro segundos incluso con consulta posterior de 1300 ticks"
                Assert-Cj ($script:CjPoseRole -eq $role -and $script:CjWaitRole -eq $(if($role -eq 'Offline'){'Offline'}else{'Host'})) "$role usa pose del operador y adhesion de la autoridad"
                $box=[pscustomobject]@{x=$script:CjBox[0];y=0;z=$script:CjBox[2]}
                $sentinel=[pscustomobject]@{x=-.423648;y=0;z=16.118238}
                Assert-Cj ([math]::Abs((Distance-N2 $box $sentinel)-2) -lt 1e-6 -and $script:CjBox[1] -eq .5) "$role prepara caja a dos metros de la pose detenida de S-8"
            }else{
                Assert-Cj ($pushed.Count -eq 0 -and ($failure.StartsWith('SIN EVIDENCIA:') -or $failure.StartsWith('FALLA: resultado-Accepted'))) "$role/$scenario nunca convierte ausencia o rechazo en impacto acreditado"
            }
        }
    }
}finally{foreach($name in $saved.Keys){Set-Item "Function:$name" $saved[$name]}}
$originalRead=${function:Read-N2}
function Read-N2($Context,[string]$Role){$script:CjPosition}
try{
    foreach($role in 'Offline','Host','Cliente'){
        foreach($operator in $true,$false){
            $x=if($operator){-3.5}else{-2.3};$z=if($operator){32.5}else{34}
            $script:CjPosition=[pscustomobject]@{ready=$true;feet=[pscustomobject]@{x=$x;y=.08;z=$z}}
            Check-PositionSignalsN2 $ctx $role $operator
            Assert-Cj ($script:N2Checks[-1].resultado -eq 'PASA') "$role puesto de operador=$operator permite continuar"
            $script:CjPosition.feet=[pscustomobject]@{x=-2;y=.08;z=3}
            $failed=$false;try{Check-PositionSignalsN2 $ctx $role $operator}catch{$failed=$_.Exception.Message.StartsWith('FALLA:')}
            Assert-Cj ($failed -and $script:N2Checks[-1].resultado -eq 'FALLA') "$role reaparicion S-8 detiene C1/retirada aunque Move hubiera terminado"
        }
        $script:CjPosition=$null
        $failed=$false;try{Check-PositionSignalsN2 $ctx $role}catch{$failed=$_.Exception.Message.StartsWith('SIN EVIDENCIA:')}
        Assert-Cj $failed "$role ausencia de pose mantiene SIN EVIDENCIA"
    }
}finally{Set-Item Function:Read-N2 $originalRead}
@{resultado='PASA';pruebas=$script:CjCount;tipo='CJ-sintetico-sin-Unity'} | ConvertTo-Json |
    Set-Content -LiteralPath (Join-Path $out 'pruebas-cj.json') -Encoding UTF8
Write-Output "PASA CJ: $script:CjCount comprobaciones. No verificado en Unity."
