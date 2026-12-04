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
$results | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $root 'tests.json') -Encoding UTF8
Write-Output "$($results.Count)/$($tests.Count) pruebas del validador D058 pasan. NO es evidencia en build: $root"
