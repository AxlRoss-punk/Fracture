<# Regresión sin Unity/Player. Ejecuta bloques REALES del runner con dobles de proceso/entrada.
   Los datos fabricados nunca se guardan como evidencia Player. Windows PowerShell 5.1. #>
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
function Require($Ok,[string]$Message) {if (!$Ok) {throw $Message}}
foreach ($helper in 'D058Qa.Common.ps1','D058Qa.Closure.ps1') {
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $helper))))
}
Import-D058ClosureContract $repo
$script:checks=0
function Check($Ok,[string]$Message) {Require $Ok $Message;$script:checks++}
function Reject([scriptblock]$Action,[string]$Pattern) {
    $errorText=''
    try {& $Action} catch {$errorText=$_.Exception.Message}
    Check ($errorText -match $Pattern) "No rechazó con '$Pattern': $errorText"
}
function Clone($Object) {return ($Object | ConvertTo-Json -Depth 15 | ConvertFrom-Json)}
function Sample([string]$Role) {
    return [pscustomobject]@{ready=$true;run=58;epoch=1;saveRevision=1;station=582000;pendingWrites=$false;writeSucceeded=$true;
        inventory='initial';world='origin';movingBodies=0;canonical=$false;lives=3;players=@(
            [pscustomobject]@{id=1;local=($Role -ne 'Client');generation=1;charged=0;energy=90},
            [pscustomobject]@{id=2;local=($Role -eq 'Client');generation=1;charged=0;energy=100})}
}
$before=@{Host=(Sample 'Host');Client=(Sample 'Client')};$after=Clone $before
# ConvertFrom-Json devuelve PSCustomObject: los helpers exigen hashtable, como el runner real.
$after=@{Host=$after.Host;Client=$after.Client}
foreach ($r in $after.Keys) {$after[$r].inventory='part';$after[$r].world='moved';$after[$r].movingBodies=1;$after[$r].players[0].charged=1;$after[$r].players[0].energy=80}
Check (Test-D058RestoreMutation $before $after 'Host') 'Mutación real replicada'
Check (Test-D058SyntheticEffect $before $after 'Host' 'Host') 'Gasto personal y movimiento replicados'
foreach ($defect in 'companion','unknown','generation','energy','inventory','world','revision','station','pending','epoch','run','unready') {
    $bad=Clone $after;$bad=@{Host=$bad.Host;Client=$bad.Client}
    switch ($defect) {
        companion {$bad.Client.players[0].charged=0;$bad.Client.players[1].charged=1}
        unknown {$bad.Client.players[0].charged=-1}
        generation {$bad.Client.players[0].generation=2}
        energy {$bad.Client.players[0].energy=90}
        inventory {$bad.Client.inventory='initial'}
        world {$bad.Client.world='origin'}
        revision {$bad.Client.saveRevision=2}
        station {$bad.Client.station=582001}
        pending {$bad.Client.pendingWrites=$true}
        epoch {$bad.Client.epoch=2}
        run {$bad.Client.run=59}
        unready {$bad.Client.ready=$false}
    }
    Check (!(Test-D058RestoreMutation $before $bad 'Host')) "Mutación rechaza $defect"
}
$tokens=$null;$errors=$null
$runnerPath=Join-Path $toolsDir 'Run-D058Scenario.ps1'
$ast=[Management.Automation.Language.Parser]::ParseFile($runnerPath,[ref]$tokens,[ref]$errors)
Check ($errors.Count -eq 0) 'Runner parsea'
# Importar funciones del motor sin ejecutar arranques, watchdogs ni validación final.
foreach ($name in 'Auto-Action','Auto-PrepareS1') {
    $node=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq $name},$true)
    Check ($null -ne $node) "Existe $name"
    . ([scriptblock]::Create($node.Extent.Text))
}
function Last([string]$Role) {return $script:samples[$Role]}
function Label-Count([string]$Role,[string]$Label) {return [int]$script:labels["$Role/$Label"]}
function Wait-Step([scriptblock]$Condition,[string]$Message,[int]$Seconds=900) {
    $script:waits.Add($Seconds)
    if (!(& $Condition)) {throw "Doble sin efecto: $Message"}
}
function Send([string]$Role,[string]$Label) {
    $script:orders.Add("$Role/$Label");$script:labels["$Role/$Label"]=1+(Label-Count $Role $Label)
    if ($Label -like 'watch-*') {return}
    foreach ($r in @($script:samples.Keys)) {
        $s=Clone $script:samples[$r]
        switch ($Label) {
            auto-part {$s.inventory+='-part'}
            auto-push {$s.players[0].charged++;$s.players[0].energy-=10;$s.movingBodies++;$s.world+='-moved'}
            auto-save-s1 {$s.saveRevision++;$s.station=582001}
            auto-defeat {$s.epoch++;$s.lives--;$s.canonical=$true}
            default {throw "Orden inesperada $Label"}
        }
        $script:samples[$r]=$s
    }
    $script:labels["$Role/auto-done"]=1+(Label-Count $Role 'auto-done')
}
function Mark([string]$Label,[string[]]$Roles=@($script:live.Keys)) {
    $script:orders.Add("mark/$Label")
    if ($Label -eq 'saved') {$script:baseline=Clone $script:samples}
}
function Stop-Owned {$script:orders.Add('stop');$script:live=@{}}
function Start-Composition([string]$Action,[string]$Stage) {
    $script:orders.Add("launch/$Action/$Stage")
    foreach ($r in $script:roles) {
        $script:samples[$r]=Clone $script:baseline.$r;$script:samples[$r].canonical=$true
        $script:live[$r]=$true;$script:labels["$r/resumed"]=1
    }
}
function Start-Peer([string]$Role,[string]$Action) {
    $script:orders.Add("launch/$Role/$Action");$script:live[$Role]=$true
    $script:labels['Host/joined']=$script:labels['Client/joined']=1
    return [pscustomobject]@{role=$Role}
}
function Ready([string[]]$Roles,[int]$Count) {$script:orders.Add("ready/$Count")}
foreach ($testCase in @(@{scenario='Q6a';roles=@('Offline')},@{scenario='Q6a';roles=@('Host','Client')},@{scenario='Q4b';roles=@('Host')})) {
    $Auto=$true;$authority=$testCase.roles[0];$script:roles=$testCase.roles
    $script:live=@{};$script:samples=@{};$script:labels=@{}
    $script:orders=[Collections.Generic.List[string]]::new();$script:waits=[Collections.Generic.List[int]]::new()
    foreach ($r in $script:roles) {$script:live[$r]=$true;$script:samples[$r]=Sample $r}
    $clause=$ast.FindAll({param($n) $n -is [Management.Automation.Language.SwitchStatementAst]},$true) |
        ForEach-Object Clauses | Where-Object {$_.Item1.Value -ceq $testCase.scenario} | Select-Object -First 1
    Check ($null -ne $clause) "Existe rama $($testCase.scenario)"
    $body=$clause.Item2.Extent.Text
    . ([scriptblock]::Create($body.Substring(1,$body.Length-2)))
    $trace=$script:orders -join '|'
    Check ($trace -like "*$authority/auto-part|$authority/auto-push|$authority/auto-save-s1|mark/saved*") 'Preparación en orden por autoridad'
    Check (($script:orders | Where-Object {$_ -like 'Client/auto-*'}).Count -eq 0) 'Acompañante sin acciones de preparación'
    if ($testCase.scenario -eq 'Q6a') {
        Check ($trace -like "*mark/saved|$authority/auto-part|$authority/auto-push|mark/mutated|stop|launch/continue/resume*") 'Mutación y Continuar sin nueva semilla'
        Check (($script:orders | Where-Object {$_ -like '*/auto-save-s1'}).Count -eq 1) 'No guarda después de mutar'
    } else {
        Check ($trace -like '*mark/saved|Host/auto-defeat|mark/restored|Host/watch-joined|launch/Client/join|ready/2') 'Cliente solo se lanza tras derrota y restauración'
    }
    Check (($script:waits | Measure-Object -Maximum).Maximum -le 135) 'Acciones con plazo local acotado'
}
# Rechazos tempranos reales de fachadas: build ausente y salida inexistente para demostrar el orden.
$missing='QA_Salida/Codex/D-058/B8h-no-launch-'+[guid]::NewGuid().ToString('N')
foreach ($facade in 'Run-D058Q6a.ps1','Run-D058Q4b.ps1') {
    $scriptBlock=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $facade)))
    foreach ($level in 'N1','N2','N3') { foreach ($actor in 'Host','Client','Both') {
        Reject {& $scriptBlock -Auto -Mode 2P -Operator $actor -Levels $level -Build 'absent.exe' -OutputDirectory $missing} 'Guiado Q[46][ab] \(B8h-fix1\).*ruta declarada con barridos de cápsula'
        Check (!(Test-Path (Join-Path $repo $missing))) 'Rechazo no crea salida ni resuelve build'
    }}
}
$q6=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Q6a.ps1')))
Reject {& $q6 -Auto -Mode 1P -Levels N2 -Build 'absent.exe' -OutputDirectory $missing} 'Guiado Q6a.*Parte_2001.*N2_S1'
Check (!(Test-Path (Join-Path $repo $missing))) 'Q6a Offline rechazado antes de resolver build/crear salida'
$q4a=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Q4a.ps1')))
Reject {& $q4a -Auto -Build 'absent.exe' -OutputDirectory $missing} 'prólogo/jefe/salida'
foreach ($scenario in 'Q6a','Q4b') {
    # La evidencia histórica conserva TODAS sus comprobaciones. Eso no habilita lanzamientos.
    Check (![Fracture.Contracts.D058QaClosureContract]::CanAuto($scenario)) "Auto deshabilitado también sin nivel $scenario"
    foreach ($level in 'N1','N2','N3') { foreach ($actor in 'Offline','Host','Client','Both') {
        Check (![Fracture.Contracts.D058QaClosureContract]::CanAuto($scenario,$level,$actor)) "Ruta no acreditada rechazada $scenario/$level/$actor"
    }}
    $reason=[Fracture.Contracts.D058QaClosureContract]::AutoUnavailableReason($scenario)
    Check ($reason -match 'B8h-fix1.*ruta declarada con barridos de cápsula') 'Motivo concreto disponible también sin nivel'
    if ($scenario -eq 'Q6a') {Check ($reason -match '2002/2003.*Barrera_Magnetismo.*2001 después de guardar.*compatible con B8b') 'No exige relajar B8b para una sola parte posterior'}
    else {Check ($reason -match 'Centinela_Z1.*PathPartial.*derrota/restauración') 'No equipara cercanía/NavMesh con captura real'}
    $row=[Fracture.Contracts.D058QaClosureSample]::new();$row.scenario=$scenario;$row.provenance='auto-script';$row.level='N2';$row.synthetic=$true;$row.role='Host';$row.operatorRole='Host';$row.label='resumed';$row.ready=$true;$row.canonical=$true
    $row.utcTicks=2;$rows=@($row)
    $watch=ConvertTo-D058Typed ($row | ConvertTo-Json -Depth 10 | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
    $watch.label='watch-resumed';$watch.utcTicks=1;$rows=@($watch,$row)
    [Fracture.Contracts.D058QaClosureContract]::ValidateProvenance($scenario,'auto-script',$rows);$script:checks++
    $row.canonical=$false
    Reject {[Fracture.Contracts.D058QaClosureContract]::ValidateProvenance($scenario,'auto-script',$rows)} 'pose canónica'
    $row.canonical=$true;$row.level='N3'
    Reject {[Fracture.Contracts.D058QaClosureContract]::ValidateProvenance($scenario,'auto-script',$rows)} 'solo acredita preparación N2'
}
# Parsear todos los scripts tocados y comprobar que las esperas siguen subordinadas al tope global.
foreach ($file in 'Run-D058Q6a.ps1','Run-D058Q4b.ps1','D058Qa.Common.ps1','D058Qa.Closure.ps1') {
    $null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsDir $file),[ref]$tokens,[ref]$errors)
    Check ($errors.Count -eq 0) "Parsea $file"
}
$waitNode=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq 'Wait-Step'},$true)
Check ($waitNode.Extent.Text.Contains('$script:caseDeadline')) 'El motor conserva el tope global por caso'
$peerNode=$ast.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq 'Start-Peer'},$true)
Check ($peerNode.Extent.Text.Contains("Send `$Role 'watch-resumed'")) 'Cada peer reabierto arma resumed, incluido Client que arranca con join'
# El rechazo del lanzador se complementa con puertas reales del Player (CLI directa/órdenes).
$runtime=[IO.File]::ReadAllText((Join-Path $repo 'Assets/01_Scripts/QA/D058QaClosureRuntime.cs'))
Check ($runtime.Contains('if (autoFlags == 1 && !D058QaClosureContract.CanAuto(scenario))')) 'Player rechaza CLI Auto B8h antes de crear el observador'
Check ($runtime.Contains('throw new InvalidOperationException(D058QaClosureContract.AutoUnavailableReason(_scenario));')) 'Player rechaza órdenes B8h sin ruta'
foreach ($file in 'Test-D058B8h.ps1','Run-D058Scenario.ps1','Test-D058B8eFix3.ps1') {
    $bytes=[IO.File]::ReadAllBytes((Join-Path $toolsDir $file))
    Check ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) "UTF-8 con BOM: $file"
}
# Cursor real: una capacidad B8e antigua no se interpreta como B8h.
foreach ($version in 'b8e-v1','b8h-v1') {
    $cursor=New-D058LogCursor 'unused'
    $bytes=[Text.Encoding]::UTF8.GetBytes("[QA-D058-Closure-Auto-Capabilities] $version`n")
    $cursor.reader=[IO.StreamReader]::new([IO.MemoryStream]::new($bytes))
    try {
        Update-D058LogCursor $cursor ([DateTime]::UtcNow.AddSeconds(5))
        Check ($cursor.b8hReady -eq ($version -eq 'b8h-v1')) "Capacidad exclusiva $version"
    } finally {$cursor.reader.Dispose()}
}
# Validación final REAL: se simula solo la lectura de archivos. Tras fix1 ni siquiera
# un log coherente de la ruta retirada puede volver a acreditar Q6a Auto.
function Get-D058ClosureLogPath([string]$Out,[string]$Relative) {return $Relative}
function Read-Log([string]$Path) {return $script:fixtureLogs[$Path]}
function GateFixture([string]$Defect) {
    $request=[pscustomobject]@{scenarios=@('Q6a');mode='1P';operator='Host';levels=@('N2');repetitions=1;cut='Both';auto=$true}
    $case=[pscustomobject]@{name='Q6a-1P-Offline-N2-r1-none';scenario='Q6a';mode='1P';operator='Offline';level='N2';provenance='auto-script';failure=$null;endUtcTicks=999L;launches=@()}
    $script:fixtureLogs=@{}
    foreach ($stage in 'initial','resume') {
        $row=[Fracture.Contracts.D058QaClosureSample]::new();$row.scenario='Q6a';$row.provenance='auto-script';$row.role=$row.operatorRole='Offline';$row.level='N2';$row.key='fracture.qa.campaign.D058.test';$row.room=$stage;$row.utcTicks=1;$row.process=$stage
        $args=@('-fracture-qa-d058-auto','-fracture-qa-d058-auto-avatars','1','-fracture-qa-campaign','continue',$stage)
        $log="[QA-Campaign-Monitor] active`n[QA-D058-Closure-Capabilities] d058-closure-v1`n[QA-D058-Closure-Auto-Capabilities] b8e-v1`n"
        if ($Defect -ne 'old-build') {$log+="[QA-D058-Closure-Auto-Capabilities] b8h-v1`n"}
        if ($stage -eq 'initial') {
            $args+=@('-fracture-qa-seed-level','N2')
            if ($Defect -ne 'no-seed-trace') {$log+="[QA-D058-Seed] importacion_sintetica=N2;no_acredita_recorrido;key=$($row.key)`n"}
            if ($Defect -eq 'wrong-seed') {$args[-1]='N3'}
            if ($Defect -eq 'duplicate-seed') {$args+=@('-fracture-qa-seed-level','N2')}
            if ($Defect -eq 'wrong-count') {$args[2]='2'}
        } else {
            if ($Defect -eq 'reseed') {$args+=@('-fracture-qa-seed-level','N2')}
            if ($Defect -eq 'new-instead-continue') {$args[4]='new'}
        }
        $log+='[QA-D058-Closure] '+($row | ConvertTo-Json -Compress -Depth 10)+"`n"
        $script:fixtureLogs[$stage]=$log
        $case.launches+=,[pscustomobject]@{role='Offline';purpose='scenario';key=$row.key;room=$stage;log=$stage;arguments=$args}
    }
    $manifest=[pscustomobject]@{profile='D058';contract='d058-closure-v1';evidenceKind='synthetic-validator-test';provenance='auto-script';region='sa';request=$request;cases=@($case)}
    return @(Test-D058ClosureRun $manifest 'unused')[0]
}
foreach ($gate in 'coherent','old-build','wrong-count','no-seed-trace','wrong-seed','duplicate-seed','reseed','new-instead-continue') {
    $result=GateFixture $gate
    Check ($result.result -ne 'PASA' -and $result.reason -match 'Guiado Q6a \(B8h-fix1\)') "Ruta retirada rechazada por validación final ${gate}: $($result.reason)"
}
Write-Output "$script:checks comprobaciones PASAN. Solo dobles/contrato; no es evidencia Unity/Player."
