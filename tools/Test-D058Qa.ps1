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
                    signature='38606452490566022';profileReady=$true;catalogReady=$true;initial=$true;worldClean=$true;
                    actorCount=$(@{N1=4;N2=6;N3=4}[$level]);catalog='Campana_D058';networkVersion='D058.1-B7.12';contentVersion='D058.1';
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
function ClosureFixture([string]$Scenario='Q2',[string]$Mode='1P') {
    $role=if ($Mode -eq '2P') {'Host'} else {'Offline'};$level=if ($Scenario -eq 'T1Synthetic') {'N2'} else {'N1'}
    $name="$Scenario-$Mode-$role-$level-r1-none"
    $rows=@();$i=0
    foreach ($label in [Fracture.Contracts.D058QaClosureContract]::Steps($Scenario)) {
        $s=[Fracture.Contracts.D058QaClosureSample]::new();$s.scenario=$Scenario;$s.role=$s.operatorRole=$role
        $s.label=$label;$s.process='synthetic-process';$s.key='fracture.qa.campaign.D058.synthetic.Offline';$s.room='synthetic'
        $s.utcTicks=10000000L*(++$i);$s.frame=$i;$s.run=[UInt64]::MaxValue;$s.epoch=$s.campaignEpoch=$s.operation=1;$s.level=$s.scene=$level
        $s.simulationTime=$i;$s.regenerationRate=5;$s.regenerationCeiling=40
        $s.phase=$s.recovery='Playing';$s.ready=$s.compatible=$s.authority=$s.authorityRules=$s.admission=$true
        $s.lives=3;$s.avatars=1;$s.offline=1;$s.inventory='complete-inventory';$s.logical='logical';$s.synthetic=($Scenario -eq 'T1Synthetic')
        $p=[Fracture.Contracts.D058QaActor]::new();$p.id=1;$p.playerRole='Host';$p.local=$p.active=$true;$p.generation=1;$p.health=100;$p.energy=if ($label -eq 'start') {100} else {70};$s.players=@($p)
        $s.parts=@(foreach ($id in 1001,1002,1003,2001,2002,2003,3001,3002,3003) {$part=[Fracture.Contracts.D058QaPart]::new();$part.id=$id;$part.generation=1;$part})
        if ($Scenario -notin @('T1Synthetic','Q6b') -and $label -ne 'start') {$s.permissions=3;$s.bosses=1;$s.baseShots=$s.trapChanges=1}
        if ($Scenario -eq 'Q6b') {
            $s.actorCount=4;$s.census='stable-census';$s.subscriptions='stable-subscriptions';$p.energy=100
            if ($label -like 'play*') {$s.run=[uint64](100+[int]$label.Substring(4))}
            else {$s.ready=$false;$s.menu=$true;$s.runners=$s.avatars=$s.offline=0;$s.players=@()}
        }
        if ($label -in @('savedN1','beforeExit','arrivedN2','savedN2')) {
            $s.saveRevision=$s.durableRevision=2;$s.station=$s.durableStation=581000;$s.durable='durable-slots';$s.writeSucceeded=$true
        }
        if ($label -in @('arrivedN2','savedN2')) {$s.level='N2';$s.epoch=2}
        if ($label -eq 'savedN2') {$s.saveRevision=$s.durableRevision=3;$s.station=$s.durableStation=582000}
        if ($label -eq 'regression') {$s.charged=$s.movingBodies=1}
        if ($Scenario -eq 'Q5b') {
            $s.durable='existing-client-slots'
            if ($label -ne 'start') {$s.saveRevision=$s.durableRevision=2;$s.station=$s.durableStation=581000;$s.writeSucceeded=$true}
            if ($label -eq 'clientMenu') {$s.ready=$false;$s.menu=$true;$s.runners=$s.avatars=$s.offline=0;$s.players=@()}
        }
        $rows+=,$s
    }
    function Copy-Row($row,[string]$label,[long]$offset) {
        $copy=ConvertTo-D058Typed ($row | ConvertTo-Json -Depth 10 | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
        $copy.label=$label;$copy.utcTicks+=$offset;return $copy
    }
    if ($Scenario -eq 'Q2') {
        $departure=Copy-Row $rows[3] 'q2_departure' 10;$departure.phase='Loading';$departure.operation=2
        $frozen=Copy-Row $rows[3] 'q2_frozen' 5;$frozen.phase='VictoryCountdown'
        $entry=Copy-Row $rows[4] 'q2_entry' -10;$entry.operation=2;$entry.simulationTime=$entry.sceneStartTime=0
        $rows+=@($frozen,$departure,$entry)
    }
    if ($Scenario -like 'Q3*') {
        $late=$Scenario -eq 'Q3late';$end=$rows[-1];$end.lives=2;$end.cause='LevelRestart';$end.recoveryId=1
        $end.level=if ($late) {'N2'} else {'N1'};$end.epoch=$end.campaignEpoch=$end.operation=if ($late) {3} else {2}
        $origin=Copy-Row $rows[2] 'q3_countdown' 10;$origin.phase='VictoryCountdown';$origin.target='N2';$origin.canRestart=$true;$origin.deadline=100
        $press=Copy-Row $origin 'q3_press' 10;$press.inputTick=if ($late) {108} elseif ($Scenario -eq 'Q3early') {92} else {100}
        $request=Copy-Row $origin 'restart_request' 20;$request.requestTick=$request.tick=$press.inputTick
        $decision=Copy-Row $origin 'q3_decision' 30;$decision.phase='Loading';$decision.canRestart=$false;$decision.target=$end.level;$decision.operation=2
        $decision.decisionTick=$decision.tick=if ($late) {100} else {$press.inputTick+2};$decision.requestTick=if ($late) {-1} else {$press.inputTick}
        $arrival=Copy-Row $end 'q3_arrival' -100;$arrival.epoch=$arrival.campaignEpoch=$arrival.operation=2
        $check=Copy-Row $arrival 'q3_checked' 10
        if ($late) {
            $press.utcTicks=$decision.utcTicks+1;$arrival.lives=3
            $request=Copy-Row $arrival 'restart_request' 20;$request.phase='Playing';$request.requestTick=$request.tick=400
            $fresh=Copy-Row $request 'q3_decision' 10;$fresh.phase='Loading';$fresh.target='N2';$fresh.canRestart=$false;$fresh.operation=3;$fresh.decisionTick=$fresh.tick=402
            $rows+=,$fresh
        }
        $rows+=@($origin,$press,$request,$decision,$arrival,$check)
    }
    if ($Scenario -eq 'T1') {
        $rows[2].grenade=$true;$rows[2].parts[0].state=$rows[2].parts[1].state=2
        $flight=Copy-Row $rows[2] '' 10;$flight.flight=$true;$rows+=,$flight
        foreach ($part in $rows[3].parts[0..1]) {$part.state=1;$part.generation=2;$part.bank=1}
        $saved=$rows | Where-Object label -ceq 'saved';$saved.saveRevision=$saved.durableRevision=2;$saved.station=$saved.durableStation=581000;$saved.durable='durable';$saved.writeSucceeded=$true
        $defeat=$rows | Where-Object label -ceq 'defeated';$defeat.lives=2;$defeat.epoch=$defeat.campaignEpoch=$defeat.operation=2;$defeat.cause='TeamDown'
        foreach ($s in $rows | Where-Object {$_.label -in 'N2boss','N3boss','final'}) {
            $s.lives=2;$s.level=if ($s.label -eq 'N2boss') {'N2'} else {'N3'}
            $s.epoch=$s.campaignEpoch=$s.operation=if ($s.level -eq 'N2') {3} else {4}
            $s.bosses=if ($s.level -eq 'N2') {3} else {7};$s.permissions=if ($s.level -eq 'N2') {7} else {15}
        }
        $final=$rows | Where-Object label -ceq 'final';$final.phase='Final';$final.weapons=7;foreach ($p in $final.parts) {$p.state=3}
    }
    $rows=@($rows | Sort-Object utcTicks);for ($j=0;$j -lt $rows.Count;$j++) {$rows[$j].frame=$j+1}
    $peers=@{};$peers[$role]=$rows
    if ($Mode -eq '2P') {
        foreach ($s in $rows) {
            if ($s.menu) {continue}
            $s.avatars=2;$s.offline=0;$s.runners=1
            $p=[Fracture.Contracts.D058QaActor]::new();$p.id=2;$p.playerRole='Companion';$p.active=$true;$p.generation=1;$p.health=100;$p.energy=$s.players[0].energy
            $s.players+=,$p
        }
        $peers.Client=@(foreach ($s in $rows) {
            $c=Copy-Row $s $s.label 0;$c.role='Client';$c.authority=$false;$c.key='fracture.qa.campaign.D058.synthetic.Client'
            if ($c.players.Count -gt 0) {$c.players[0].local=$false;$c.players[1].local=$true};$c
        })
    }
    $manifest=[ordered]@{profile='D058';contract='d058-closure-v1';evidenceKind='synthetic-validator-test';region='sa';warmup=30
        request=@{scenarios=@($Scenario);mode=$Mode;operator=$(if ($Mode -eq '2P') {'Host'} else {'Both'});levels=@($level);repetitions=1;cut='Both'}
        cases=@([pscustomobject]@{name=$name;scenario=$Scenario;mode=$Mode;operator=$role;level=$level;repetition=1;cut='none';failure=$null;endUtcTicks=1000000000L
            launches=@(foreach ($r in $peers.Keys) {[pscustomobject]@{role=$r;purpose='scenario';key=$peers[$r][0].key;room='synthetic';log="$name/initial-$($r.ToLowerInvariant()).log";
                arguments=$(if ($Scenario -eq 'T1Synthetic' -and $r -ne 'Client') {@('-fracture-qa-seed-level',$level)} else {@()})}})})}
    $seedRows=@()
    if ($Scenario -eq 'Q5b') {
        $peers.Host=@($peers.Host | Where-Object label -cne 'clientMenu');$rows=$peers.Host
        $seed=Copy-Row $peers.Client[1] 'saved' -1;$seed.role='Offline';$seed.process='seed-process';$seed.room='seed'
        $seed.players=@($seed.players[0]);$seed.players[0].local=$true;$seed.avatars=$seed.offline=1;$seed.runners=0
        $seedRows=@($seed)
        $manifest.cases[0].launches+=,[pscustomobject]@{role='Offline';purpose='clientSeed';key=$seed.key;room='seed';log="$name/clientSeed-offline.log"}
    }
    return @{manifest=$manifest;rows=$rows;peers=$peers;seedRows=$seedRows;extra='';name=$name}
}
function Set-ClosureAuto($f,[string]$Operator='Host') {
    $f.manifest.provenance='auto-script';$f.manifest.request.auto=$true
    $case=$f.manifest.cases[0];$case | Add-Member -NotePropertyName provenance -NotePropertyValue 'auto-script'
    if ($case.mode -eq '2P') {
        # El nombre de la matriz incluye el rol, por lo que se actualizan juntos caso, petición y rutas.
        $case.operator=$Operator;$f.manifest.request.operator=$Operator
        $case.name=$case.name.Replace('-Host-','-'+$Operator+'-');$f.name=$case.name
    }
    foreach ($role in @($f.peers.Keys)) {
        $rows=@($f.peers[$role]);$scenario=$case.scenario
        $actor=if ($case.mode -eq '1P') {'Offline'} else {$Operator}
        foreach ($s in $rows) {$s.provenance='auto-script';$s.operatorRole=$actor}
        if ($scenario -eq 'T1Synthetic') {
            foreach ($s in $rows) {
                $s.subject=if ($actor -eq 'Client') {2} else {1}
                foreach ($p in $s.players) {$p.charged=if ($s.label -eq 'regression' -and $p.id -eq $s.subject) {1} else {0}}
            }
        }
        function Auto-Receipt([string]$label,[long]$ticks) {
            $r=ConvertTo-D058Typed ($rows[0] | ConvertTo-Json -Depth 10 | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
            $r.label=$label;$r.utcTicks=$ticks;return $r
        }
        if ($scenario -eq 'T1Synthetic' -and $role -eq $actor) {$rows+=,(Auto-Receipt 'auto-push' ($rows[0].utcTicks+1))}
        if ($scenario -eq 'Q5b' -and $role -eq 'Host') {$rows+=,(Auto-Receipt 'auto-save' ($rows[0].utcTicks+1))}
        if ($scenario -eq 'Q6b') {
            foreach ($cycle in 1..10) {
                $play=$rows | Where-Object label -ceq "play$cycle";$menu=$rows | Where-Object label -ceq "menu$cycle"
                $rows+=,(Auto-Receipt 'auto-menu' ($play.utcTicks+1))
                if ($cycle -lt 10) {$rows+=,(Auto-Receipt $(if ($role -eq 'Client') {'auto-join'} else {'auto-new'}) ($menu.utcTicks+1))}
            }
        }
        $rows=@($rows | Sort-Object utcTicks);for ($j=0;$j -lt $rows.Count;$j++) {$rows[$j].frame=$j+1}
        $f.peers[$role]=$rows
    }
    $f.rows=$f.peers[$case.operator]
    if ($f.seedRows.Count -gt 0) {
        $seed=$f.seedRows[0];$seed.provenance='auto-script';$seed.operatorRole=$case.operator
        $command=ConvertTo-D058Typed ($seed | ConvertTo-Json -Depth 10 | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
        $command.label='auto-save';$command.utcTicks--;$f.seedRows=@($command,$seed)
    }
    foreach ($launch in $case.launches) {
        $launch.log=if ($launch.purpose -eq 'clientSeed') {"$($f.name)/clientSeed-offline.log"} else {"$($f.name)/initial-$($launch.role.ToLowerInvariant()).log"}
        $arguments=@($launch.arguments | Where-Object { $null -ne $_ })+@('-fracture-qa-d058-auto')
        $launch | Add-Member -Force -NotePropertyName arguments -NotePropertyValue $arguments
    }
}
$closureTests=@(
    @{name='closure-Q2';scenario='Q2';ok=$true;change={param($f)}},
    @{name='closure-legacy-provenance';scenario='Q2';ok=$true;change={param($f) $f.omitProvenance=$true}},
    @{name='closure-legacy-without-beam';scenario='Q2';ok=$true;change={param($f) $f.omitBeam=$true}},
    @{name='closure-Q2-2P';scenario='Q2';mode='2P';ok=$true;change={param($f)}},
    @{name='closure-Q2-refill-1P';scenario='Q2';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'arrivedN2').players[0].energy=100}},
    @{name='closure-Q2-refill-2P';scenario='Q2';mode='2P';ok=$false;change={param($f) foreach ($peer in $f.peers.Values) {($peer | Where-Object label -ceq 'arrivedN2').players[1].energy=100}}},
    @{name='closure-Q2-refill-2P-host';scenario='Q2';mode='2P';ok=$false;change={param($f) foreach ($peer in $f.peers.Values) {($peer | Where-Object label -ceq 'arrivedN2').players[0].energy=100}}},
    @{name='closure-Q3-early';scenario='Q3early';ok=$true;change={param($f)}},
    @{name='closure-Q3-early-2P';scenario='Q3early';mode='2P';ok=$true;change={param($f)}},
    @{name='closure-Q3-edge';scenario='Q3edge';ok=$true;change={param($f)}},
    @{name='closure-Q3-late';scenario='Q3late';ok=$true;change={param($f)}},
    @{name='closure-Q3-wrong-target';scenario='Q3early';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'returned').level='N2'}},
    @{name='closure-Q3-wrong-arbitration';scenario='Q3early';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'q3_decision').requestTick=91}},
    @{name='closure-Q3-wrong-requester';scenario='Q3early';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'restart_request').subject=999}},
    @{name='closure-T1';scenario='T1';ok=$true;change={param($f)}},
    @{name='closure-T1-2P';scenario='T1';mode='2P';ok=$true;change={param($f)}},
    @{name='closure-T1-mixed-run';scenario='T1';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.label -in 'N2boss','N3boss','final'}) {$s.run=57}}},
    @{name='closure-T1-mixed-run-2P';scenario='T1';mode='2P';ok=$false;change={param($f) foreach ($peer in $f.peers.Values) {foreach ($s in $peer | Where-Object {$_.label -in 'N2boss','N3boss','final'}) {$s.run=57}}}},
    @{name='closure-T1-epoch';scenario='T1';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'N2boss').epoch=1}},
    @{name='closure-T1-campaign-restart';scenario='T1';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'N2boss').menu=$true}},
    @{name='closure-synthetic-T1';scenario='T1Synthetic';ok=$true;change={param($f)}},
    @{name='auto-synthetic-T1';scenario='T1Synthetic';ok=$true;change={param($f) Set-ClosureAuto $f}},
    @{name='auto-synthetic-T1-host';scenario='T1Synthetic';mode='2P';ok=$true;change={param($f) Set-ClosureAuto $f}},
    @{name='auto-synthetic-T1-client';scenario='T1Synthetic';mode='2P';ok=$true;change={param($f) Set-ClosureAuto $f 'Client'}},
    @{name='auto-Q6b-1P';scenario='Q6b';ok=$true;change={param($f) Set-ClosureAuto $f}},
    @{name='auto-Q6b-2P';scenario='Q6b';mode='2P';ok=$true;change={param($f) Set-ClosureAuto $f}},
    @{name='auto-Q5b-host';scenario='Q5b';mode='2P';ok=$true;change={param($f) Set-ClosureAuto $f}},
    @{name='auto-Q5b-client';scenario='Q5b';mode='2P';ok=$true;change={param($f) Set-ClosureAuto $f 'Client'}},
    @{name='auto-Q5b-overwritten';scenario='Q5b';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;($f.peers.Client | Where-Object label -ceq 'clientMenu').durable='overwritten'}},
    @{name='auto-Q5b-seed-overwritten';scenario='Q5b';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;foreach($s in $f.seedRows) {$s.durable='other-slots'}}},
    @{name='auto-Q5b-host-not-durable';scenario='Q5b';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;($f.peers.Host | Where-Object label -ceq 'saved').durableRevision=0}},
    @{name='auto-Q5b-seed-no-order';scenario='Q5b';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;($f.seedRows | Where-Object label -ceq 'auto-save').label=''}},
    @{name='auto-Q6b-missing-order';scenario='Q6b';ok=$false;change={param($f) Set-ClosureAuto $f;($f.rows | Where-Object label -ceq 'auto-menu' | Select-Object -First 1).label=''}},
    @{name='auto-no-cost';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;($f.rows | Where-Object label -ceq 'regression').charged=0}},
    @{name='auto-no-motion';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;($f.rows | Where-Object label -ceq 'regression').movingBodies=0}},
    @{name='auto-no-import';scenario='T1Synthetic';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;$f.noSeedMarker=$true}},
    @{name='auto-wrong-import-level';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.manifest.cases[0].launches[0].arguments[1]='N3'}},
    @{name='auto-client-no-inherited-origin';scenario='T1Synthetic';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;foreach($s in $f.peers.Client) {$s.synthetic=$false}}},
    @{name='auto-no-order';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;($f.rows | Where-Object label -ceq 'auto-push').label=''}},
    @{name='auto-mixed-peer';scenario='T1Synthetic';mode='2P';ok=$false;change={param($f) Set-ClosureAuto $f;foreach ($s in $f.peers.Client) {$s.provenance='guiado'}}},
    @{name='auto-mixed-case';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.manifest.cases[0].provenance='guiado'}},
    @{name='auto-missing-provenance';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.omitProvenance=$true}},
    @{name='auto-request-mismatch';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.manifest.request.auto=$false}},
    @{name='auto-kind-mismatch';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.manifest.evidenceKind='player-guided'}},
    @{name='auto-missing-flag';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.manifest.cases[0].launches[0].arguments=@()}},
    @{name='auto-missing-capability';scenario='T1Synthetic';ok=$false;change={param($f) Set-ClosureAuto $f;$f.noAutoCapability=$true}},
    @{name='auto-unsupported-route';scenario='Q2';ok=$false;change={param($f) Set-ClosureAuto $f}},
    @{name='closure-arrival-save';scenario='Q2';ok=$false;change={param($f) ($f.rows | Where-Object label -ceq 'arrivedN2').saveRevision++}},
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
    $mode=if ($test.mode) {$test.mode} else {'1P'}
    $f=ClosureFixture $test.scenario $mode;& $test.change $f
    $folder=Join-Path $root $test.name;$dir=Join-Path $folder $f.name;$null=New-Item -ItemType Directory -Path $dir
    foreach ($role in $f.peers.Keys) {
        $lines=@('[QA-Campaign-Monitor] active','[QA-D058-Closure-Capabilities] d058-closure-v1')
        if ($f.manifest.provenance -eq 'auto-script' -and !$f.noAutoCapability) {$lines+='[QA-D058-Closure-Auto-Capabilities] b8e-v1'}
        if ($test.scenario -eq 'T1Synthetic' -and $role -ne 'Client' -and !$f.noSeedMarker) {$lines+="[QA-D058-Seed] importacion_sintetica=$($f.manifest.cases[0].level);no_acredita_recorrido;key=$($f.peers[$role][0].key)"}
        foreach ($s in $f.peers[$role]) {
            $json=$s | ConvertTo-Json -Depth 10 -Compress
            if ($f.omitProvenance) {$obj=$json | ConvertFrom-Json;$obj.PSObject.Properties.Remove('provenance');$json=$obj | ConvertTo-Json -Depth 10 -Compress}
            if ($f.omitBeam) {$obj=$json | ConvertFrom-Json;$obj.PSObject.Properties.Remove('beam');$json=$obj | ConvertTo-Json -Depth 10 -Compress}
            $lines+='[QA-D058-Closure] '+$json
        }
        $lines+=$f.extra;$lines | Set-Content -LiteralPath (Join-Path $dir ('initial-'+$role.ToLowerInvariant()+'.log')) -Encoding UTF8
    }
    if ($f.seedRows.Count -gt 0) {
        $lines=@('[QA-Campaign-Monitor] active','[QA-D058-Closure-Capabilities] d058-closure-v1','[QA-D058-Closure-Auto-Capabilities] b8e-v1')
        foreach ($s in $f.seedRows) {$lines+='[QA-D058-Closure] '+($s | ConvertTo-Json -Depth 10 -Compress)}
        $lines | Set-Content -LiteralPath (Join-Path $dir 'clientSeed-offline.log') -Encoding UTF8
    }
    $f.manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $folder 'd058-closure-run.json') -Encoding UTF8
    $file=if ($test.scenario -like 'T1*') {'Run-D058T1.ps1'} elseif ($test.scenario -like 'Q3*') {'Run-D058Q3.ps1'} elseif ($test.scenario -in @('Q6b','Q5b')) {"Run-D058$($test.scenario).ps1"} else {'Run-D058Q2.ps1'}
    $wrapper=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $file)))
    $options=@{ValidateOnly=$true;OutputDirectory=$folder};if($test.scenario -eq 'T1Synthetic') {$options.Preparation='Synthetic'}
    if ($f.manifest.provenance -eq 'auto-script' -and $test.scenario -ne 'Q2') {$options.Auto=$true}
    $passed=$false;$reason=''
    try {$null=& $wrapper @options;$passed=$true} catch {$reason=$_.Exception.Message}
    Require ($passed -eq $test.ok) "Cierre inesperado $($test.name): esperado=$($test.ok), observado=$passed; $reason"
    $results+=,[pscustomobject]@{test=$test.name;result='PASA';validatorAccepted=$passed;scope='JSON sintético del cierre; NO Player'}
}
# Las rutas aún guiadas rechazan Auto antes de resolver una build o iniciar un proceso.
foreach ($suffix in 'Q3','Q4a','Q5a','FPS','T1') {
    $wrapper=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir "Run-D058$suffix.ps1")))
    $folder=Join-Path $root ('unsupported-auto-'+$suffix);$reason=''
    try {$null=& $wrapper -Auto -Build 'NO-PLAYER-MUST-NOT-RESOLVE.exe' -OutputDirectory $folder} catch {$reason=$_.Exception.Message}
    Require ($reason -like 'Guiado:*' -and !(Test-Path -LiteralPath $folder)) "Auto no rechazó temprano la fachada guiada $suffix : $reason"
    $results+=,[pscustomobject]@{test="unsupported-auto-$suffix";result='PASA';scope='Rechazo antes de resolver build; NO Player'}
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
# D-060: datos deliberadamente sintéticos; prueban rechazo de falsos positivos, jamás un jefe jugado.
function QBeamFixture([string]$Mode='1P',[string]$Actor='Host',[switch]$ImmuneSecond) {
    $f=ClosureFixture 'QBeam' $Mode
    Set-ClosureAuto $f $Actor
    $authority=if ($Mode -eq '1P') {'Offline'} else {'Host'}
    $actorRole=if ($Mode -eq '1P') {'Offline'} else {$Actor}
    $template=$f.peers[$authority][0]
    # Orden D-060 ronda 4: ventana segura (180–460) ANTES de las ráfagas (+300 sobre el orden anterior).
    $plan=@(@(1,'start'),@(180,'auto-beam-safe'))
    foreach ($tick in 190..460 | Where-Object {$_%10 -eq 0}) {
        $plan+=,@($tick,$(if ($tick -eq 190) {'beam-safe-start'} elseif ($tick -eq 460) {'beam-safe-end'} else {''}))
        # QBeam-06: LOS rasante perdida y corregida por el arnés en el mismo tick (beam-observed → beam-standoff).
        if ($tick -eq 300) {$plan+=@(@(305,'beam-observed'),@(305,'beam-standoff'))}
    }
    $plan+=@(@(550,'auto-beam-first'),@(551,''),@(560,'beam-shot-warning'),@(600,''),@(611,'beam-shot-flash'),@(661,''),@(662,'auto-beam-first-done'),
        @(665,'auto-beam-shield'),@(848,'auto-beam-second'),@(850,''),@(860,'beam-shot-shield'),@(900,''),@(910,''),@(960,''),@(961,'auto-beam-second-done'),@(1190,''),@(1200,'end'))
    foreach ($role in @($f.peers.Keys)) {
        $rows=@();$i=0
        foreach ($point in $plan) {
            $tick=[int]$point[0];$label=[string]$point[1]
            if ($label -in @('auto-beam-first','auto-beam-second','auto-beam-safe','auto-beam-first-done','auto-beam-second-done','beam-standoff') -and $role -ne $authority) {$label=''}
            if (($label -eq 'auto-beam-shield' -or $label -like 'beam-shot-*') -and $role -ne $actorRole) {$label=''}
            $s=ConvertTo-D058Typed ($template | ConvertTo-Json -Depth 10 | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
            $s.role=$role;$s.operatorRole=$actorRole;$s.process='synthetic-'+$role;$s.key='fracture.qa.campaign.D058.synthetic.'+$role
            $s.subject=if ($Actor -eq 'Client' -and $Mode -eq '2P') {2} else {1}
            $s.authority=$role -ne 'Client';$s.synthetic=$true;$s.provenance='auto-script';$s.tick=$tick;$s.delta=.02
            $s.frame=++$i;$s.simulationTime=$tick*.02;$s.utcTicks=$tick*200000L+$i;$s.label=$label
            $s.players=@(foreach ($id in 1..$(if ($Mode -eq '1P') {1} else {2})) {
                $p=[Fracture.Contracts.D058QaActor]::new();$p.id=$id;$p.generation=1;$p.active=$true;$p.energy=100;$p.health=100
                $p.local=$id -eq $(if ($role -eq 'Client') {2} else {1});$p.playerRole=if ($id -eq 1) {'Host'} else {'Companion'};$p
            })
            $b=[Fracture.Contracts.D058QaBeam]::new();$b.maximum=$b.charges=3;$b.available=$true;$b.rules=$s.authority;$b.state='Chase';$b.cause='None'
            $b.damage=15;$b.warning=1.2;$b.interval=1;$b.cooldown=3.5;$b.visible=$b.targeted=$true;$b.distance=6
            $b.bx=$b.ox=-5;$b.bz=$b.oz=13.6;$b.oy=1;$b.dz=-1;$b.healthRevision=$b.shieldRevision=1
            $b.phase='Cooldown';$b.end=175;$b.safe=$tick -lt 550 -or $tick -ge 1190
            if ($tick -ge 180) {$b.phase='Idle';$b.start=175}
            if ($tick -ge 551) {$b.discharge=1;$b.phase='Warning';$b.start=551;$b.end=611}
            if ($tick -ge 611) {$b.pulse=1;$b.pulseTick=611;$b.phase='Firing';$b.start=611;$b.end=661}
            if ($tick -ge 661) {$b.pulse=2;$b.pulseTick=661;$b.phase='Cooldown';$b.start=661;$b.end=836}
            if ($tick -ge 665) {$b.active=$true;$b.shieldRevision=2}
            if ($tick -ge 850) {$b.discharge=2;$b.phase='Warning';$b.start=850;$b.end=910}
            if ($tick -ge 910) {$b.pulse=3;$b.pulseTick=910;$b.phase='Firing';$b.start=910;$b.end=960;$b.charges=2;$b.shieldRevision=3}
            if ($tick -ge 960) {$b.pulse=4;$b.pulseTick=960;$b.phase='Cooldown';$b.start=960;$b.end=1135;$b.charges=if ($ImmuneSecond) {2} else {1};$b.shieldRevision=if ($ImmuneSecond) {3} else {4}}
            if ($tick -ge 1190) {$b.phase='Idle';$b.start=1135;$b.end=1135;$b.distance=4;$b.visible=$false}
            $subject=$s.players | Where-Object id -eq $s.subject
            if ($tick -ge 611) {$subject.health=85;$b.cause='Beam';$b.healthRevision=2;$b.invulnerableUntil=12.22+$(if($ImmuneSecond){1.25}else{.6})}
            if ($tick -ge 661 -and !$ImmuneSecond) {$subject.health=70;$b.healthRevision=3;$b.invulnerableUntil=13.22+.6}
            if ($tick -ge 910) {$b.healthRevision++;$b.invulnerableUntil=18.2+$(if($ImmuneSecond){1.25}else{.6})}
            if ($tick -ge 960 -and !$ImmuneSecond) {$b.healthRevision++;$b.invulnerableUntil=19.2+.6}
            if ($tick -eq 305 -and $label -eq 'beam-observed') {$b.visible=$false;$b.distance=9.7}
            $s.beam=@($b);$rows+=,$s
        }
        $f.peers[$role]=$rows
    }
    foreach ($launch in $f.manifest.cases[0].launches) {$launch.key='fracture.qa.campaign.D058.synthetic.'+$launch.role}
    $f.rows=$f.peers[$authority];return $f
}
$beamTests=@(
    @{name='1P';ok=$true;change={param($f)}},
    @{name='2P-host';mode='2P';ok=$true;change={param($f)}},
    @{name='2P-client';mode='2P';actor='Client';ok=$true;change={param($f)}},
    @{name='2P-client-interpolates-pose';mode='2P';ok=$true;change={param($f) ($f.peers.Client | Where-Object tick -eq 600).beam[0].bx+=.1}},
    @{name='invulnerability-real-values';immune=$true;ok=$true;change={param($f)}},
    @{name='missing-pulse';ok=$false;change={param($f) $f.peers.Offline=@($f.rows | Where-Object {$_.beam[0].pulse -ne 1})}},
    @{name='second-only-one-pulse';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.beam[0].pulse -eq 4}) {$s.beam[0].pulse=3}}},
    @{name='second-no-pulses';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.tick -ge 850}) {$s.beam[0].pulse=2}}},
    @{name='missing-first-completion';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'auto-beam-first-done').label=''}},
    @{name='missing-second-completion';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'auto-beam-second-done').label=''}},
    @{name='premature-second-completion';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'auto-beam-second-done').beam[0].pulse=2}},
    @{name='direction-tracks-player';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 600).beam[0].dx=.4}},
    @{name='boss-moves';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 600).beam[0].bx++}},
    @{name='health-restored';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 850).players[0].health=100}},
    @{name='capture-during-cooldown';ok=$false;change={param($f)
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 665}) { $s.players[0].health-=25;$s.beam[0].healthRevision++ }
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 665 -and $_.tick -lt 910}) {$s.beam[0].cause='Sentinel'}
    }},
    @{name='capture-cause-without-health-loss';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 665).beam[0].cause='Sentinel'}},
    @{name='capture-hidden-by-next-beam';ok=$false;change={param($f)
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 910}) {$s.beam[0].healthRevision++}
    }},
    @{name='health-loss-between-pulses';ok=$false;change={param($f)
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 665}) {$s.players[0].health-=25}
    }},
    @{name='capture-during-shield-warning';ok=$false;change={param($f)
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 860}) {$s.players[0].health-=25;$s.beam[0].healthRevision++}
        ($f.rows | Where-Object tick -eq 860).beam[0].cause='Sentinel'
    }},
    @{name='capture-after-second';ok=$false;change={param($f)
        foreach ($s in $f.rows | Where-Object {$_.tick -ge 1190}) {$s.players[0].health-=25;$s.beam[0].healthRevision++;$s.beam[0].cause='Sentinel'}
    }},
    @{name='client-capture-observed';mode='2P';ok=$false;change={param($f) ($f.peers.Client | Where-Object tick -eq 665).beam[0].cause='Sentinel'}},
    @{name='damage-not-15';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 611).players[0].health=90}},
    @{name='second-pulse-unexplained-zero';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 661).players[0].health=85}},
    @{name='shield-not-raised';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 850).beam[0].active=$false}},
    @{name='shield-did-not-spend';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 910).beam[0].charges=3}},
    @{name='shield-took-damage';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 910).players[0].health=55}},
    @{name='initial-grace';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 611).beam[0].grace=$true}},
    @{name='safe-no-los';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'beam-safe-start').beam[0].visible=$false}},
    @{name='safe-lost-target';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].targeted=$false}},
    @{name='safe-out-of-range';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].distance=11}},
    @{name='safe-new-warning';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].phase='Warning'}},
    @{name='safe-window-spans-bursts';ok=$false;change={param($f)
        ($f.rows | Where-Object label -eq 'beam-safe-end').label='';($f.rows | Where-Object tick -eq 1190).label='beam-safe-end'
    }},
    @{name='safe-capture';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.tick -ge 300}) {$s.players[0].health-=25;$s.beam[0].healthRevision++};($f.rows | Where-Object tick -eq 300).beam[0].cause='Sentinel'}},
    @{name='safe-too-close';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].distance=1.2}},
    @{name='safe-patrol-only';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].state='Patrol'}},
    @{name='safe-los-lost-uncorrected';ok=$false;change={param($f) ($f.rows | Where-Object tick -eq 300).beam[0].visible=$false}},
    @{name='safe-los-mostly-lost';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.tick -ge 200 -and $_.tick -le 400}) {$s.beam[0].visible=$false;$s.label='beam-standoff'}}},
    @{name='safe-beam-not-ready';ok=$false;change={param($f) foreach ($s in $f.rows | Where-Object {$_.tick -ge 190 -and $_.tick -le 460}) {$s.beam[0].phase='Cooldown'}}},
    @{name='client-stale-avatar-at-warning';mode='2P';ok=$true;change={param($f) foreach ($s in $f.peers.Client | Where-Object {$_.tick -in 551,560}) {$s.beam[0].safe=$true;$s.beam[0].distance=3.1}}},
    @{name='authority-safe-at-warning';mode='2P';ok=$false;change={param($f) ($f.peers.Host | Where-Object tick -eq 551).beam[0].safe=$true}},
    @{name='safe-too-short';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'beam-safe-end').simulationTime=5}},
    @{name='client-wrong-phase';mode='2P';ok=$false;change={param($f) ($f.peers.Client | Where-Object tick -eq 611).beam[0].phase='Cooldown'}},
    @{name='client-wrong-charges';mode='2P';ok=$false;change={param($f) ($f.peers.Client | Where-Object tick -eq 910).beam[0].charges=0}},
    @{name='missing-png';ok=$false;change={param($f) $f.noPng=$true}},
    @{name='wrong-png-size';ok=$false;change={param($f) $f.smallPng=$true}},
    @{name='missing-capability';ok=$false;change={param($f) $f.noBeamCapability=$true}},
    @{name='missing-input';ok=$false;change={param($f) ($f.rows | Where-Object label -eq 'auto-beam-shield').label=''}}
)
Add-Type -AssemblyName System.Drawing
foreach ($test in $beamTests) {
    $mode=if ($test.mode) {$test.mode} else {'1P'};$actor=if ($test.actor) {$test.actor} else {'Host'}
    $f=QBeamFixture $mode $actor -ImmuneSecond:([bool]$test.immune);& $test.change $f
    $folder=Join-Path $root ('QBeam-'+$test.name);$dir=Join-Path $folder $f.name;$null=New-Item -ItemType Directory -Path $dir
    foreach ($role in $f.peers.Keys) {
        $lines=@('[QA-Campaign-Monitor] active','[QA-D058-Closure-Capabilities] d058-closure-v1','[QA-D058-Closure-Auto-Capabilities] b8e-v1')
        if (!$f.noBeamCapability) {$lines+='[QA-D058-Closure-Auto-Capabilities] qbeam-v1'}
        foreach ($s in $f.peers[$role]) {$lines+='[QA-D058-Closure] '+($s | ConvertTo-Json -Depth 10 -Compress)}
        $lines | Set-Content -LiteralPath (Join-Path $dir ('initial-'+$role.ToLowerInvariant()+'.log')) -Encoding UTF8
    }
    if (!$f.noPng) {
        $width=if ($f.smallPng) {64} else {1280};$height=if ($f.smallPng) {64} else {720}
        $bitmap=[Drawing.Bitmap]::new($width,$height)
        try {foreach ($shot in 'warning','shield','flash') {$bitmap.Save((Join-Path $dir ('qbeam-'+$f.manifest.cases[0].operator.ToLowerInvariant()+'-'+$shot+'.png')),[Drawing.Imaging.ImageFormat]::Png)}} finally {$bitmap.Dispose()}
    }
    $f.manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $folder 'd058-closure-run.json') -Encoding UTF8
    $wrapper=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058QBeam.ps1')))
    $passed=$false;$reason=''
    try {$null=& $wrapper -Auto -ValidateOnly -OutputDirectory $folder;$passed=$true} catch {$reason=$_.Exception.Message}
    Require ($passed -eq $test.ok) "QBeam inesperado $($test.name): esperado=$($test.ok), observado=$passed; $reason"
    $results+=,[pscustomobject]@{test=('QBeam-'+$test.name);result='PASA';validatorAccepted=$passed;scope='JSON e imágenes sintéticos; NO Player'}
}
# Ejecuta la función real del driver con un Player simulado: una confirmación anterior
# y el acuse de la orden actual jamás deben permitir enviar la siguiente orden.
$beamDriverTokens=$null;$beamDriverErrors=$null
$beamDriverAst=[Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsDir 'Run-D058Scenario.ps1'),[ref]$beamDriverTokens,[ref]$beamDriverErrors)
$beamFunction=$beamDriverAst.Find({param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Beam-Action'},$true)
Require ($null -ne $beamFunction) 'Falta la espera QBeam del driver'
foreach ($beamProbeMode in 'delayed','timeout','false-receipt','exited') {
    & {
        param($definition,$probeMode)
        . ([scriptblock]::Create($definition))
        $script:beamProbeMode=$probeMode;$script:beamProbeStage=0;$script:beamProbeSends=0;$script:beamProbeWaits=0
        $script:caseDeadline=[DateTime]::UtcNow.AddSeconds(60)
        $script:live=@{Host=[pscustomobject]@{role='Host';process=[pscustomobject]@{HasExited=($probeMode -eq 'exited')}}}
        function Last([string]$Role) {
            [pscustomobject]@{beam=@([pscustomobject]@{pulse=$(if ($script:beamProbeStage -eq 2 -and $script:beamProbeMode -eq 'delayed') {4} else {2});
                state='Search';targeted=$false;visible=$true;phase='Idle';active=$true;distance=6.5})}
        }
        function Label-Count([string]$Role,[string]$Label) {
            if ($Label -eq 'auto-done') {return 1} # Confirmación vieja, como QBeam-03.
            if ($script:beamProbeStage -eq 2 -or ($script:beamProbeStage -eq 1 -and $script:beamProbeMode -eq 'false-receipt')) {return 1}
            return 0
        }
        function Send([string]$Role,[string]$Label) {
            $script:beamProbeSends++;$script:beamProbeStage=1
            if ($script:beamProbeMode -eq 'timeout') {$script:caseDeadline=[DateTime]::UtcNow.AddSeconds(-1)}
        }
        function Start-Sleep([int]$Milliseconds) {$script:beamProbeWaits++;$script:beamProbeStage=2}
        $beamProbeFailure=''
        try {Beam-Action 'Host' 'auto-beam-second';Send 'Host' 'end'} catch {$beamProbeFailure=$_.Exception.Message}
        if ($probeMode -eq 'delayed') {
            Require ($beamProbeFailure -eq '' -and $script:beamProbeWaits -eq 1 -and $script:beamProbeSends -eq 2) 'Driver avanzó antes de confirmar dos pulsos'
        } else {
            Require ($beamProbeFailure -match 'QBeam FALLA' -and $script:beamProbeSends -eq 1) "Driver envió orden siguiente o perdió motivo de fallo: $probeMode; $beamProbeFailure"
            if ($probeMode -eq 'timeout') {Require ($beamProbeFailure -match 'state=Search; targeted=False; visible=True') 'Timeout QBeam sin diagnóstico de adquisición'}
        }
    } $beamFunction.Extent.Text $beamProbeMode
    $results+=,[pscustomobject]@{test=('QBeam-driver-'+$beamProbeMode);result='PASA';scope='Driver real con Player simulado; NO Player'}
}
$results | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $root 'tests.json') -Encoding UTF8
Write-Output "$($results.Count) comprobaciones D058 pasan (humo, cierre, sintaxis y wrappers). NO es evidencia en build: $root"
