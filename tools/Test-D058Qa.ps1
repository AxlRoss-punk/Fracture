# Regresión del validador B8 con JSON sintético. No ejecuta Unity, Players, Photon ni métricas FPS.
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'CampaignQa.Common.ps1'))))
if (!$OutputDirectory) { $OutputDirectory=Join-Path $repo ('QA_Salida/Codex/D-058/B8-tests-'+[guid]::NewGuid().ToString('N')) }
$root=Resolve-QaOutput $repo $OutputDirectory
Require (!(Test-Path -LiteralPath $root)) 'Usar una carpeta nueva de pruebas'
$null=New-Item -ItemType Directory -Path $root
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Humo.ps1')))
function Fixture {
    $f=@{manifest=[ordered]@{profile='D058';contract='d058-smoke-v1';build='SYNTHETIC-NO-PLAYER';
        evidenceKind='synthetic-validator-test';cases=@()};logs=@{}}
    foreach ($level in 'N1','N2','N3') { foreach ($mode in '1P','2P') {
        $name="$level-$mode"; $roles=if ($mode -eq '1P') {@('Offline')} else {@('Host','Client')}
        $case=[pscustomobject]@{name=$name;level=$level;mode=$mode;room='synthetic';launches=@();failure=$null;observationEndUtcTicks=120000000L}
        $f.manifest.cases+=,$case
        foreach ($role in $roles) {
            $key="fracture.qa.campaign.D058.synthetic.$name.$role"
            $case.launches+=,[pscustomobject]@{role=$role;key=$key}
            $events=@(foreach ($i in 0..5) {
                $count=if ($mode -eq '1P') {1} else {2}
                [pscustomobject]@{contract='d058-smoke-v1';role=$role;key=$key;room='synthetic';
                    utcTicks=[long](100000000+$i*3000000);frame=100+$i;tick=100+$i;systems=127;
                    signature='13244531404724112522';profileReady=$true;catalogReady=$true;initial=$true;worldClean=$true;
                    actorCount=$(@{N1=3;N2=5;N3=4}[$level]);catalog='Campana_D058';networkVersion='D058.1-B7.2';contentVersion='D058.1';
                    admission=$true;authorityRules=$true;lives=3;recovery='Playing';phase='Playing';ready=$true;diagnostic='';
                    scene="Assets/00_Scenes/Campana/D058/$(@{N1='N1_Experimento_D058';N2='N2_CampoMagnetico_D058';N3='N3_AccesoNucleo_D058'}[$level]).unity";
                    level=$level;run='12345678901234567890';epoch='2';inventory='synthetic-complete-inventory';shared='synthetic-full-projection';
                    saveRevision=$(if ($level -eq 'N1') {'0'} else {'1'});station=$(if ($level -eq 'N1') {'0'} else {'582001'});
                    authority=($role -ne 'Client');runners=$(if ($role -eq 'Offline') {0} else {1});offlineDrivers=$(if ($role -eq 'Offline') {1} else {0});
                    players=@(foreach ($p in 1..$count) { [pscustomobject]@{id=$p;localInput=($p -eq $(if ($role -eq 'Client') {2} else {1}));
                        stateAuthority=($role -ne 'Client');rules=($role -ne 'Client');ready=$true;generation='1';resourceGeneration='1';selectionGeneration='1';
                        energy=100;health=100;weapon=0;ability=0;camouflage=0} })}
            })
            $f.logs["$name/$role"]=[pscustomobject]@{events=$events;extra='';key=$key;level=$level;role=$role}
        }
    } }
    return $f
}
$tests=@(
    @{name='full-matrix';ok=$true;change={param($f)}},
    @{name='legacy-profile';ok=$false;change={param($f) $f.manifest.profile='Legacy'}},
    @{name='partial-systems';ok=$false;change={param($f) foreach ($e in $f.logs['N1-1P/Offline'].events) {$e.systems=63}}},
    @{name='wrong-signature';ok=$false;change={param($f) foreach ($e in $f.logs['N2-2P/Client'].events) {$e.signature='1'}}},
    @{name='missing-b7net';ok=$false;change={param($f) foreach ($e in $f.logs['N3-2P/Host'].events) {$e.ready=$false;$e.diagnostic='B7net ausente'}}},
    @{name='wrong-catalog';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.catalogReady=$false}}},
    @{name='actor-missing';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.actorCount=4}}},
    @{name='changed-world';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.worldClean=$false}}},
    @{name='wrong-scene';ok=$false;change={param($f) foreach ($e in $f.logs['N1-1P/Offline'].events) {$e.scene='Assets/Legacy.unity'}}},
    @{name='proxy-rules';ok=$false;change={param($f) foreach ($e in $f.logs['N1-2P/Client'].events) {$e.players[0].rules=$true}}},
    @{name='wrong-authority';ok=$false;change={param($f) foreach ($e in $f.logs['N2-2P/Client'].events) {$e.authority=$true}}},
    @{name='two-local-inputs';ok=$false;change={param($f) foreach ($e in $f.logs['N2-2P/Client'].events) {$e.players[0].localInput=$true}}},
    @{name='arrival-must-not-save';ok=$false;change={param($f) foreach ($e in $f.logs['N1-2P/Host'].events) {$e.saveRevision='1'}}},
    @{name='missing-seed-confirmation';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.saveRevision='0'}}},
    @{name='replica-diverges';ok=$false;change={param($f) foreach ($e in $f.logs['N3-2P/Client'].events) {$e.shared='different'}}},
    @{name='same-count-different-inventory';ok=$false;change={param($f) foreach ($e in $f.logs['N3-2P/Client'].events) {$e.inventory='same-count-other-generations'}}},
    @{name='no-clock-progress';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.tick=1}}},
    @{name='too-short';ok=$false;change={param($f) $f.logs['N2-1P/Offline'].events=@($f.logs['N2-1P/Offline'].events[0..2])}},
    @{name='later-not-ready';ok=$false;change={param($f) $f.logs['N3-2P/Client'].events[-1].ready=$false}},
    @{name='teardown-after-cut';ok=$true;change={param($f)
        $last=$f.logs['N3-2P/Client'].events[-1] | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        $last.ready=$false;$last.utcTicks=130000000L;$f.logs['N3-2P/Client'].events+=,$last}},
    @{name='join-warmup';ok=$true;change={param($f)
        $first=$f.logs['N3-2P/Host'].events[0] | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        $first.players=@($first.players[0]);$first.ready=$false;$first.utcTicks=90000000L
        $f.logs['N3-2P/Host'].events=@($first)+$f.logs['N3-2P/Host'].events}},
    @{name='old-generation';ok=$false;change={param($f) foreach ($e in $f.logs['N1-1P/Offline'].events) {$e.players[0].generation='0'}}},
    @{name='energy-missing';ok=$false;change={param($f) foreach ($e in $f.logs['N2-1P/Offline'].events) {$e.players[0].energy=0}}},
    @{name='second-offline-driver';ok=$false;change={param($f) foreach ($e in $f.logs['N2-2P/Host'].events) {$e.offlineDrivers=1}}},
    @{name='truncated-json';ok=$false;change={param($f) $f.logs['N1-1P/Offline'].extra='[QA-D058] {broken'}},
    @{name='unity-error';ok=$false;change={param($f) $f.logs['N1-1P/Offline'].extra='[QA-Campaign-Error] Error: failure'}},
    @{name='duplicate-monitor';ok=$false;change={param($f) $f.logs['N2-1P/Offline'].extra='[QA-Campaign-Monitor] active'}}
)
$results=@(foreach ($test in $tests) {
    $f=Fixture; & $test.change $f
    $folder=Join-Path $root $test.name; $null=New-Item -ItemType Directory -Path $folder
    foreach ($entry in $f.logs.GetEnumerator()) {
        $pair=$entry.Key.Split('/');$data=$entry.Value;$dir=Join-Path $folder $pair[0]
        $null=New-Item -ItemType Directory -Force -Path $dir
        $lines=@('[QA-Campaign-Monitor] active','[QA-D058-Capabilities] d058-smoke-v1')
        if ($data.level -ne 'N1' -and $data.role -ne 'Client') { $lines+="[QA-D058-Seed] importacion_sintetica=$($data.level);no_acredita_recorrido;key=$($data.key)" }
        foreach ($e in $data.events) { $lines+='[QA-D058] '+($e | ConvertTo-Json -Depth 8 -Compress) }
        $lines+=$data.extra
        $lines | Set-Content -LiteralPath (Join-Path $dir ($pair[1].ToLowerInvariant()+'.log')) -Encoding UTF8
    }
    $f.manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $folder 'd058-smoke-run.json') -Encoding UTF8
    $passed=$false
    try { $null=& $runner -ValidateOnly -OutputDirectory $folder; $passed=$true } catch { }
    Require ($passed -eq $test.ok) "Prueba inesperada $($test.name): esperado=$($test.ok), observado=$passed; revisar $folder"
    [pscustomobject]@{test=$test.name;result='PASA';validatorAccepted=$passed;scope='Evidencia sintética del validador; NO Player'}
})
# B8b: sintaxis de todos los puntos de entrada y validación real de JSON/contrato compartido.
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'D058Qa.Closure.ps1'))))
Import-D058ClosureContract $repo
$closureFiles=@('D058Qa.Closure.ps1','Run-D058Scenario.ps1')+@(Get-ChildItem -LiteralPath $toolsDir -Filter 'Run-D058*.ps1' | ForEach-Object Name)
foreach ($file in $closureFiles) {
    $tokens=$null;$parseErrors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsDir $file),[ref]$tokens,[ref]$parseErrors)
    Require ($parseErrors.Count -eq 0) "Sintaxis inválida: $file"
    $results+=,[pscustomobject]@{test="syntax-$file";result='PASA';scope='Parser PowerShell; NO Player'}
}
function ClosureFixture([string]$Scenario='Q2') {
    $role='Offline';$level=if ($Scenario -eq 'T1Synthetic') {'N2'} else {'N1'}
    $name="$Scenario-1P-Offline-$level-r1-none"
    $rows=@();$i=0
    foreach ($label in [Fracture.Contracts.D058QaClosureContract]::Steps($Scenario)) {
        $s=[Fracture.Contracts.D058QaClosureSample]::new();$s.scenario=$Scenario;$s.role=$s.operatorRole=$role
        $s.label=$label;$s.process='synthetic-process';$s.key='fracture.qa.campaign.D058.synthetic.Offline';$s.room='synthetic'
        $s.utcTicks=10000000L*(++$i);$s.frame=$i;$s.run=[UInt64]::MaxValue;$s.epoch=1;$s.level=$s.scene=$level
        $s.phase=$s.recovery='Playing';$s.ready=$s.compatible=$s.authority=$s.authorityRules=$s.admission=$true
        $s.lives=3;$s.avatars=1;$s.offline=1;$s.inventory='complete-inventory';$s.logical='logical';$s.synthetic=($Scenario -eq 'T1Synthetic')
        $p=[Fracture.Contracts.D058QaActor]::new();$p.id=1;$p.local=$p.active=$true;$p.generation=1;$p.health=$p.energy=100;$s.players=@($p)
        $s.parts=@(foreach ($id in 1001,1002,1003,2001,2002,2003,3001,3002,3003) {$part=[Fracture.Contracts.D058QaPart]::new();$part.id=$id;$part.generation=1;$part})
        if ($Scenario -eq 'Q2' -and $label -ne 'start') {$s.permissions=3;$s.bosses=1;$s.baseShots=$s.trapChanges=1}
        if ($label -in @('savedN1','beforeExit','arrivedN2','savedN2')) {
            $s.saveRevision=$s.durableRevision=2;$s.station=$s.durableStation=581000;$s.durable='durable-slots';$s.writeSucceeded=$true
        }
        if ($label -in @('arrivedN2','savedN2')) {$s.level='N2';$s.epoch=2}
        if ($label -eq 'savedN2') {$s.saveRevision=$s.durableRevision=3;$s.station=$s.durableStation=582000}
        if ($label -eq 'regression') {$s.charged=$s.movingBodies=1}
        $rows+=,$s
    }
    $manifest=[ordered]@{profile='D058';contract='d058-closure-v1';evidenceKind='synthetic-validator-test';region='sa';warmup=30
        request=@{scenarios=@($Scenario);mode='1P';operator='Both';levels=@($level);repetitions=1;cut='Both'}
        cases=@([pscustomobject]@{name=$name;scenario=$Scenario;mode='1P';operator='Offline';level=$level;repetition=1;cut='none';failure=$null;endUtcTicks=1000000000L
            launches=@([pscustomobject]@{role='Offline';purpose='scenario';key=$rows[0].key;room='synthetic';log="$name/initial-offline.log"})})}
    return @{manifest=$manifest;rows=$rows;extra='';name=$name}
}
$closureTests=@(
    @{name='closure-Q2';scenario='Q2';ok=$true;change={param($f)}},
    @{name='closure-synthetic-T1';scenario='T1Synthetic';ok=$true;change={param($f)}},
    @{name='closure-arrival-save';scenario='Q2';ok=$false;change={param($f) $f.rows[4].saveRevision++}},
    @{name='closure-missing-mark';scenario='Q2';ok=$false;change={param($f) $f.rows[2].label=''}},
    @{name='closure-wrong-authority';scenario='Q2';ok=$false;change={param($f) $f.rows[4].authority=$false}},
    @{name='closure-proxy-rules';scenario='Q2';ok=$false;change={param($f) $f.rows[4].authorityRules=$false}},
    @{name='closure-durable';scenario='Q2';ok=$false;change={param($f) $f.rows[2].durableRevision=0}},
    @{name='closure-mixed-role';scenario='Q2';ok=$false;change={param($f) $f.rows[4].role='Client'}},
    @{name='closure-missing-process';scenario='Q2';ok=$false;change={param($f) $f.rows[4].process=''}},
    @{name='closure-wrong-profile';scenario='Q2';ok=$false;change={param($f) $f.manifest.profile='Legacy'}},
    @{name='closure-partial-matrix';scenario='Q2';ok=$false;change={param($f) $f.manifest.request.levels=@('N1','N2')}},
    @{name='closure-truncated-json';scenario='Q2';ok=$false;change={param($f) $f.extra='[QA-D058-Closure] {broken'}},
    @{name='closure-build-error';scenario='Q2';ok=$false;change={param($f) $f.extra='[QA-Campaign-Error] failure'}},
    @{name='closure-log-traversal';scenario='Q2';ok=$false;change={param($f) $f.manifest.cases[0].launches[0].log='../escape.log'}}
)
foreach ($test in $closureTests) {
    $f=ClosureFixture $test.scenario;& $test.change $f
    $folder=Join-Path $root $test.name;$dir=Join-Path $folder $f.name;$null=New-Item -ItemType Directory -Path $dir
    $lines=@('[QA-Campaign-Monitor] active','[QA-D058-Closure-Capabilities] d058-closure-v1')
    foreach ($s in $f.rows) {$lines+='[QA-D058-Closure] '+($s | ConvertTo-Json -Depth 10 -Compress)}
    $lines+=$f.extra;$lines | Set-Content -LiteralPath (Join-Path $dir 'initial-offline.log') -Encoding UTF8
    $f.manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $folder 'd058-closure-run.json') -Encoding UTF8
    $file=if ($test.scenario -eq 'T1Synthetic') {'Run-D058T1.ps1'} else {'Run-D058Q2.ps1'}
    $wrapper=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $file)))
    $options=@{ValidateOnly=$true;OutputDirectory=$folder};if($test.scenario -eq 'T1Synthetic') {$options.Preparation='Synthetic'}
    $passed=$false;$reason=''
    try {$null=& $wrapper @options;$passed=$true} catch {$reason=$_.Exception.Message}
    Require ($passed -eq $test.ok) "Cierre inesperado $($test.name): esperado=$($test.ok), observado=$passed; $reason"
    $results+=,[pscustomobject]@{test=$test.name;result='PASA';validatorAccepted=$passed;scope='JSON sintético del cierre; NO Player'}
}
# Todas las fachadas deben rechazar una corrida sin sus marcas; no se inicia ningún ejecutable.
foreach ($suffix in 'Q3','Q4a','Q4b','Q5a','Q5b','Q6a','Q6b','FPS','Camuflaje') {
    $folder=Join-Path $root ('wrapper-'+$suffix);$null=New-Item -ItemType Directory -Path $folder
    $f=ClosureFixture;$f.manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $folder 'd058-closure-run.json') -Encoding UTF8
    $wrapper=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir "Run-D058$suffix.ps1")))
    $rejected=$false
    try {$null=& $wrapper -ValidateOnly -OutputDirectory $folder} catch {$rejected=$true}
    Require $rejected "Wrapper $suffix aceptó evidencia Q2 ajena"
    $results+=,[pscustomobject]@{test="wrapper-$suffix-rejects-foreign-evidence";result='PASA';scope='ValidateOnly; NO Player'}
}
$results | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $root 'tests.json') -Encoding UTF8
Write-Output "$($results.Count) comprobaciones D058 pasan (humo, cierre, sintaxis y wrappers). NO es evidencia en build: $root"
