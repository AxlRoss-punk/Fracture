# Pruebas del validador con evidencia sintética; nunca ejecuta un Player ni Photon.
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$repo=if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
$toolsDir=Join-Path $repo 'tools'
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'CampaignQa.Common.ps1'))))
if (!$OutputDirectory) { $OutputDirectory=Join-Path $repo ('QA_Salida/CampaignQ456-tests/' + [guid]::NewGuid().ToString('N')) }
$root=Resolve-QaOutput $repo $OutputDirectory
Require (!(Test-Path -LiteralPath $root)) 'Usar una carpeta nueva de pruebas'
$null=New-Item -ItemType Directory -Path $root
# ScriptBlock permite ejecutar en equipos con políticas de scripts restringidas sin cambiarlas.
$source=[IO.File]::ReadAllText((Join-Path $toolsDir 'Run-CampaignQ456.ps1'))
$runner=[scriptblock]::Create($source)
# Selección pura: All conserva los ocho casos históricos hasta recibir una variante explícita.
Require (@(Select-Q456Cases 'All' $false).Count -eq 8 -and
    'Q1' -cnotin @(Select-Q456Cases 'All' $false)) 'All incluyó Q1 sin variante'
Require (@(Select-Q456Cases 'All' $true).Count -eq 9 -and
    'Q1' -cin @(Select-Q456Cases 'All' $true)) 'All omitió Q1 con variante'
Require ((@(Select-Q456Cases 'Q1' $true) -join ',') -ceq 'Q1') 'Selección Q1 incorrecta'
$rejected=$false
try { $null=Select-Q456Cases 'Q1' $false } catch { $rejected=$true }
Require $rejected 'Q1 aceptó ausencia de variante'
function Campaign($Role,$Event,$Level,$Phase,$Count) {
    [pscustomobject]@{ eventName=$Event; role=$Role; room='q456-synthetic'; runner="runner-$Role";
        player=$(if ($Role -eq 'Host') { 1 } else { 2 }); players=$(if ($Count -eq 2) { '1,2' } else { '1' });
        run='6adab941e2614e59879f24a691013ad9'; level=$Level; phase=$Phase; epoch=2; operation=1;
        key="fracture.qa.campaign.synthetic.$Role"; ready=$true; saved=$true; highest='N2'; readback='1|fracture|N2';
        scene=$Level; target='N2'; deadlineTick=100; tick=101 }
}
function Control($Event,$Level='N2',$Phase='Playing',$Count=2) {
    $script:clock+=10
    [pscustomobject]@{ eventName=$Event; detail=''; phase=$Phase; level=$Level; scene=$Level; utcTicks=$script:clock;
        command='sample'; id=1; runner='bound-1'; runners=1; gateways=1; avatars=$Count; avatarObjects=$Count; missions=1; worlds=1; offline=0;
        menu=$false; notice=$false; ready=$true; first=$false; second=$false; completed=$false; loadingActive=($Phase -eq 'Loading');
        transitioning=($Phase -in @('Loading','VictoryCountdown')); closing=0; inactive=0;
        bodies=@([pscustomobject]@{ catalog=1; position=[pscustomobject]@{x=0;y=1;z=0} });
        checkpoints=@(foreach ($p in 1..$Count) { [pscustomobject]@{player=$p;checkpoint=1} }) }
}
function Menu($Entry) {
    $Entry.menu=$true; $Entry.runners=0; $Entry.avatars=0; $Entry.avatarObjects=0; $Entry.missions=0; $Entry.worlds=0
    $Entry.level=''; $Entry.phase=''; $Entry.ready=$false; $Entry.checkpoints=@(); $Entry.bodies=@()
}
function Fixture($Name) {
    $script:clock=1000
    $f=[pscustomobject]@{ pass=[pscustomobject]@{name=$Name; room='q456-synthetic';
        hostKey='fracture.qa.campaign.synthetic.Host'; clientKey='fracture.qa.campaign.synthetic.Client'; cycles=2; failure=$null};
        peers=@{}; extra=@{Host='';Client=''} }
    foreach ($role in @('Host','Client')) {
        $one=$Name -like 'Q4*'
        $n1=Campaign $role 'state' 'N1' 'Playing' $(if ($one) {1} else {2})
        $load=Campaign $role 'load' 'N1' 'Loading' 1
        $save=Campaign $role 'save' 'N2' 'Playing' 2
        $n2=Campaign $role 'state' 'N2' 'Playing' $(if ($Name -like 'Q5a*' -or $Name -like 'Q4a*') {1} else {2})
        $entries=@($n1)
        if ($role -eq 'Host' -and $Name -ne 'Q6b') { $entries+=,$load }
        if ($Name -ne 'Q6b') { $entries+=@($save,$n2) }
        $cap=Control 'capabilities'; $cap.detail='q456-v2'
        $cap.avatars=0; $cap.avatarObjects=0
        $f.peers["seed-$role"]=[pscustomobject]@{campaign=$entries; qa=@($cap,(Control 'sample'))}
    }
    $h=$f.peers['seed-Host']; $c=$f.peers['seed-Client']
    if ($Name -like 'Q5a*') {
        $phase=if ($Name -eq 'Q5a-Loading') {'Loading'} else {'VictoryCountdown'}
        $c.qa=@($c.qa[0])
        if ($phase -eq 'Loading') { $c.qa+=,(Control 'scene_start' 'N1' $phase) }
        $c.qa+=@((Control 'quit_requested' 'N1' $phase),(Control 'quit_actual' 'N1' $phase))
        if ($phase -eq 'Loading') {
            $c.qa[-2].detail='scene_start'; $c.qa[-1].detail='qa_process_exit_on_scene_start'
        }
        $c.campaign=@($c.campaign | Where-Object level -eq 'N1')
        $h.qa[-1].avatars=1
        $h.qa[-1].avatarObjects=1
    } elseif ($Name -eq 'Q5b') {
        $h.qa+=,(Control 'quit_requested')
        $menu=Control 'sample'; Menu $menu; $menu.notice=$true
        $c.qa=@($c.qa[0],(Control 'disconnected'),$menu)
    } elseif ($Name -like 'Q4a*') {
        $phase=if ($Name -eq 'Q4a-Loading') {'Loading'} else {'VictoryCountdown'}
        $command=Control 'command' 'N1' $phase 1; $command.command='join'
        $start=Control 'scene_start' 'N1' $phase 1
        $begin=Control 'window_begin' 'N1' $phase 1
        $request=Control 'connect_request' 'N1' $phase 1
        $end=Control 'window_end' 'N1' $phase 1
        $done=Control 'scene_done' 'N2' 'Playing' 1; $done.loadingActive=$false; $done.transitioning=$true
        $h.qa=@($h.qa[0])
        if ($phase -eq 'Loading') { $h.qa+=,$start }
        $h.qa+=@($begin,$request,$end)
        if ($phase -eq 'Loading') { $h.qa+=,$done }
        $h.qa+=,(Control 'sample' 'N2' 'Playing' 1)
        $refused=Control 'connect_failed' 'N1' $phase 1; $refused.detail='GameClosed'
        $refused.utcTicks=$request.utcTicks+1
        $menu=Control 'sample'; Menu $menu
        $c.qa=@($c.qa[0],$command,$refused,$menu); $c.campaign=@()
    } elseif ($Name -eq 'Q4b') {
        $baseline=Control 'sample' 'N2' 'Playing' 1
        $join=Control 'command'; $join.command='join'
        $h.qa=@($h.qa[0],$baseline,(Control 'sample'))
        $c.qa=@($c.qa[0],$join,(Control 'sample'))
        $c.campaign=@($c.campaign | Where-Object level -eq 'N2')
    } elseif ($Name -eq 'Q6a') {
        $mutated=Control 'mutation_done'; $mutated.bodies[0].position.y=5
        foreach ($cp in $mutated.checkpoints) { $cp.checkpoint=2 }
        $h.qa+=,$mutated
        foreach ($role in @('Host','Client')) {
            $cap=Control 'capabilities'; $cap.detail='q456-v2'
            $f.peers["resume-$role"]=[pscustomobject]@{
                campaign=@((Campaign $role 'save' 'N2' 'Playing' 2),(Campaign $role 'state' 'N2' 'Playing' 2));
                qa=@($cap,(Control 'sample')) }
            foreach ($entry in $f.peers["resume-$role"].campaign) {
                $entry.run='a938944db23c4f2fbadf839a345c858f'; $entry.room=$f.pass.room+'-r'
            }
        }
    } elseif ($Name -eq 'Q6b') {
        foreach ($role in @('Host','Client')) {
            $peer=$f.peers["seed-$role"]; $peer.qa=@($peer.qa[0])
            for ($cycle=1; $cycle -le 2; ++$cycle) {
                $bound=Control 'callback_bound'; $bound.runner="bound-$cycle"
                $closing=Control 'session'; $closing.detail='Closing;reason=None'
                $inactive=Control 'session'; $inactive.detail='Inactive;reason=None'
                $command=Control 'command'; $command.id=$cycle; $command.command='menu'
                $sample=Control 'sample'; Menu $sample; $sample.closing=$cycle; $sample.inactive=$cycle
                $peer.qa+=@($bound,$command,$closing,$inactive,$sample)
            }
            $final=Control 'sample'; Menu $final; $final.closing=2; $final.inactive=2; $peer.qa+=,$final
        }
    }
    return $f
}
$tests=@(
    @{name='countdown';case='Q5a-Countdown';ok=$true},
    @{name='loading';case='Q5a-Loading';ok=$true},
    @{name='host-leave';case='Q5b';ok=$true},
    @{name='reject-countdown';case='Q4a-Countdown';ok=$true},
    @{name='reject-loading';case='Q4a-Loading';ok=$true},
    @{name='initial-host-join-is-allowed';case='Q4a-Countdown';ok=$true;change={param($f)
        $e=Control 'joined' 'N1' 'Playing' 1; $e.utcTicks=900; $f.peers['seed-Host'].qa+=,$e}},
    @{name='late-join';case='Q4b';ok=$true},
    @{name='host-initial-scene-callbacks-allowed';case='Q4b';ok=$true;change={param($f)
        $a=Control 'scene_start' 'N1' 'Loading' 1; $a.utcTicks=900
        $b=Control 'scene_start' 'N2' 'Loading' 1; $b.utcTicks=950; $f.peers['seed-Host'].qa+=@($a,$b)}},
    @{name='continue';case='Q6a';ok=$true},
    @{name='cycles';case='Q6b';ok=$true},
    @{name='quit-without-loading-signal';case='Q5a-Loading';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-2].loadingActive=$false}},
    @{name='quit-not-actual';case='Q5a-Countdown';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].eventName='census'}},
    @{name='quit-before-real-loading';case='Q5a-Loading';ok=$false;change={param($f) $f.peers['seed-Client'].qa[1].eventName='census'}},
    @{name='quit-countdown-crossed-loading';case='Q5a-Countdown';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $f.peers['seed-Client'].qa=@($q[0],$q[1],(Control 'scene_start' 'N1' 'Loading'),$q[2])}},
    @{name='host-new-runner';case='Q5a-Countdown';ok=$false;change={param($f) $f.peers['seed-Host'].campaign[-1].runner='other'}},
    @{name='missing-run-id';case='Q5a-Countdown';ok=$false;change={param($f) foreach ($e in $f.peers['seed-Host'].campaign) {$e.run=''} }},
    @{name='save-from-other-arrival';case='Q5a-Countdown';ok=$false;change={param($f) $f.peers['seed-Host'].campaign[-2].epoch=99}},
    @{name='save-failed';case='Q5a-Countdown';ok=$false;change={param($f) $f.peers['seed-Host'].campaign[-2].saved=$false}},
    @{name='host-errors';case='Q5a-Countdown';ok=$false;change={param($f) $f.extra.Host='[QA-Campaign-Error] native error'}},
    @{name='client-offline';case='Q5b';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].offline=1}},
    @{name='residual-runner';case='Q5b';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].runners=1}},
    @{name='residual-invalid-avatar';case='Q5b';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].avatarObjects=1}},
    @{name='missing-notice';case='Q5b';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].notice=$false}},
    @{name='join-missed-window';case='Q4a-Loading';ok=$false;change={param($f)
        foreach ($e in $f.peers['seed-Host'].qa) { $e.loadingActive=$false } }},
    @{name='join-avatar-spawned';case='Q4a-Countdown';ok=$false;change={param($f) $f.peers['seed-Host'].qa[1].avatars=2}},
    @{name='join-callback-after-attempt';case='Q4a-Countdown';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa+=,(Control 'joined' 'N2' 'Playing' 1)}},
    @{name='reject-granted-progress';case='Q4a-Countdown';ok=$false;change={param($f) $f.peers['seed-Client'].campaign=@(Campaign 'Client' 'save' 'N2' 'Playing' 1)}},
    @{name='wrong-late-checkpoint';case='Q4b';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-1].checkpoints[1].checkpoint=2}},
    @{name='different-live-run';case='Q4b';ok=$false;change={param($f) $f.peers['seed-Client'].campaign[-1].run='another-run'}},
    @{name='late-join-lost-after-arrival';case='Q4b';ok=$false;change={param($f) Menu $f.peers['seed-Client'].qa[-1]}},
    @{name='late-join-reloaded-host';case='Q4b';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa+=,(Control 'scene_start' 'N2' 'Loading' 1)}},
    @{name='unmutated-checkpoint';case='Q6a';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-1].checkpoints[0].checkpoint=1}},
    @{name='unmutated-boxes';case='Q6a';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-1].bodies[0].position.y=1}},
    @{name='continued-old-checkpoint';case='Q6a';ok=$false;change={param($f) $f.peers['resume-Host'].qa[-1].checkpoints[0].checkpoint=2}},
    @{name='continued-boxes';case='Q6a';ok=$false;change={param($f) $f.peers['resume-Host'].qa[-1].bodies[0].position.y=5}},
    @{name='continued-objective';case='Q6a';ok=$false;change={param($f) $f.peers['resume-Host'].qa[-1].first=$true}},
    @{name='continued-n1';case='Q6a';ok=$false;change={param($f) $f.peers['resume-Client'].campaign[-1].level='N1'}},
    @{name='duplicate-session-callback';case='Q6b';ok=$false;change={param($f) $f.peers['seed-Host'].qa+=,$f.peers['seed-Host'].qa[3]}},
    @{name='duplicate-command';case='Q6b';ok=$false;change={param($f) $f.peers['seed-Client'].qa+=,$f.peers['seed-Client'].qa[2]}},
    @{name='duplicate-observer';case='Q6b';ok=$false;change={param($f) $f.peers['seed-Host'].qa[6].runner='bound-1'}},
    @{name='duplicate-player-joined';case='Q6b';ok=$false;change={param($f)
        $a=Control 'joined'; $a.detail='Player:1;tick=10'; $b=Control 'joined'; $b.detail='Player:1;tick=11';
        $f.peers['seed-Host'].qa+=@($a,$b)}},
    @{name='extra-world';case='Q6b';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-1].worlds=2}},
    @{name='malformed-trace';case='Q5b';ok=$false;change={param($f) $f.extra.Client='[QA-Campaign-Control] {broken'}},
    @{name='old-hooks-rejected';case='Q5b';ok=$false;change={param($f) $f.peers['seed-Client'].qa[0].detail='q456-v1'}},
    @{name='loading-quit-with-stale-countdown';case='Q5a-Loading';ok=$true;change={param($f)
        foreach ($e in $f.peers['seed-Client'].qa | Select-Object -Skip 1) { $e.phase='VictoryCountdown' } }},
    @{name='loading-quit-without-transition';case='Q5a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Client'].qa[1].transitioning=$false }},
    @{name='loading-quit-delayed-from-callback';case='Q5a-Loading';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $f.peers['seed-Client'].qa=@($q[0],$q[1],(Control 'census' 'N1' 'Loading'),$q[2],$q[3]) }},
    @{name='loading-quit-after-done';case='Q5a-Loading';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $f.peers['seed-Client'].qa=@($q[0],$q[1],(Control 'scene_done' 'N1' 'Loading'),$q[2],$q[3]) }},
    @{name='loading-done-before-actual-exit';case='Q5a-Loading';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $f.peers['seed-Client'].qa=@($q[0],$q[1],$q[2],(Control 'scene_done' 'N1' 'Loading'),$q[3]) }},
    @{name='loading-quit-missing-sync-exit';case='Q5a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Client'].qa[-1].detail='' }},
    @{name='countdown-quit-crosses-stale-scene-start';case='Q5a-Countdown';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $start=Control 'scene_start' 'N1' 'VictoryCountdown'; $start.loadingActive=$true
        $f.peers['seed-Client'].qa=@($q[0],$q[1],$start,$q[2]) }},
    @{name='loading-reject-stale-countdown';case='Q4a-Loading';ok=$true;change={param($f)
        foreach ($e in $f.peers['seed-Host'].qa | Where-Object loadingActive) { $e.phase='VictoryCountdown' } }},
    @{name='loading-reject-no-host-callback';case='Q4a-Loading';ok=$true;change={param($f)
        $f.peers['seed-Host'].qa=@($f.peers['seed-Host'].qa | Where-Object eventName -ne 'connect_request') }},
    @{name='loading-reject-no-real-scene-start';case='Q4a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa[1].eventName='census' }},
    @{name='loading-reject-signal-from-initial-scene';case='Q4a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa[1].transitioning=$false }},
    @{name='loading-reject-after-scene-done';case='Q4a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa[1].eventName='scene_done' }},
    @{name='loading-reject-outside-bracket';case='Q4a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Host'].qa=@($f.peers['seed-Host'].qa | Where-Object eventName -ne 'connect_request')
        $f.peers['seed-Client'].qa[-2].utcTicks=9999 }},
    @{name='loading-reject-before-join';case='Q4a-Loading';ok=$false;change={param($f)
        $f.peers['seed-Client'].qa[1].utcTicks=9999 }},
    @{name='countdown-reject-on-real-loading';case='Q4a-Countdown';ok=$false;change={param($f)
        foreach ($e in $f.peers['seed-Host'].qa) { $e.loadingActive=$true } }},
    @{name='exact-gameclosed-lines-allowed';case='Q4a-Loading';ok=$true;change={param($f)
        $f.extra.Client=@('[QA-Campaign-Error] Error: OnJoinRoomFailed(32764, "Game closed")',
            'Photon.Realtime.OperationException: Game closed (ErrorCode: 32764)',
            '[QA-Campaign-Error] Error: [Client] [StartGame] StartGame Failed: [StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed (ErrorCode: 32764), StackTrace=]') -join "`n" }},
    @{name='gameclosed-cannot-mask-extra-exception';case='Q4a-Loading';ok=$false;change={param($f)
        $f.extra.Client='[QA-Campaign-Error] Error: [Client] [StartGame] StartGame Failed: [StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed (ErrorCode: 32764), StackTrace=NullReferenceException: extra]' }},
    @{name='gameclosed-cannot-mask-trailing-error';case='Q4a-Loading';ok=$false;change={param($f)
        $f.extra.Client='[QA-Campaign-Error] Error: [Client] [StartGame] StartGame Failed: [StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed (ErrorCode: 32764), StackTrace=] Error: extra' }},
    @{name='exact-gameclosed-closing-fallback';case='Q4a-Loading';ok=$true;change={param($f)
        $e=$f.peers['seed-Client'].qa[-2]; $e.eventName='session'; $e.detail='Closing;reason=ConnectionLost'
        $f.extra.Client='[QA-Campaign-Error] Error: OnJoinRoomFailed(32764, "Game closed")' }},
    @{name='gameclosed-substring-not-rejection';case='Q4a-Loading';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[-2]; $e.eventName='session'; $e.detail='Closing;reason=ConnectionLost'
        $f.extra.Client='arbitrary prefix OnJoinRoomFailed(32764, "Game closed") arbitrary suffix' }},
    @{name='connectionlost-without-gameclosed-not-rejection';case='Q4a-Loading';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[-2]; $e.eventName='session'; $e.detail='Closing;reason=ConnectionLost' }},
    @{name='q5b-connectionlost-session';case='Q5b';ok=$true;change={param($f)
        $e=$f.peers['seed-Client'].qa[1]; $e.eventName='session'; $e.detail='Closing;reason=ConnectionLost' }},
    @{name='q5b-other-reason-not-disconnect';case='Q5b';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[1]; $e.eventName='session'; $e.detail='Closing;reason=None' }},
    @{name='resume-room-must-be-new';case='Q6a';ok=$false;change={param($f)
        foreach ($e in $f.peers['resume-Host'].campaign) { $e.room=$f.pass.room } }},
    @{name='shared-progress';case='Q5b';ok=$false;change={param($f) $f.pass.clientKey=$f.pass.hostKey}}
)
$results=@(foreach ($test in $tests) {
    $f=Fixture $test.case
    if ($test.change) { & $test.change $f }
    $output=Join-Path $root $test.name; $passDir=Join-Path $output $test.case
    $null=New-Item -ItemType Directory -Path $passDir -Force
    foreach ($pair in $f.peers.GetEnumerator()) {
        $parts=$pair.Key.Split('-'); $role=$parts[1]
        $lines=@('[QA-Campaign-Monitor] active')
        foreach ($e in $pair.Value.campaign) { $lines+='[QA-Campaign] '+($e | ConvertTo-Json -Depth 8 -Compress) }
        foreach ($e in $pair.Value.qa) { $lines+='[QA-Campaign-Control] '+($e | ConvertTo-Json -Depth 8 -Compress) }
        $lines+=$f.extra[$role]
        $lines | Set-Content -LiteralPath (Join-Path $passDir ($parts[0]+'-'+$role.ToLowerInvariant()+'.log')) -Encoding UTF8
    }
    @{build='SYNTHETIC - NO PLAYER';passes=@($f.pass)} | ConvertTo-Json -Depth 8 |
        Set-Content -LiteralPath (Join-Path $output 'q456-run.json') -Encoding UTF8
    try { $null=& $runner -ValidateOnly -OutputDirectory $output } catch { }
    $result=Get-Content -LiteralPath (Join-Path $output 'q456-result.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    Require (($result.result -eq 'PASA') -eq $test.ok) "Prueba $($test.name): $($result | ConvertTo-Json -Depth 8)"
    [pscustomobject]@{name=$test.name;result='PASA';validator=$result.result}
})
$results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $root 'tests.json') -Encoding UTF8
Write-Output "$($results.Count)/$($tests.Count) pruebas del validador pasan. Evidencia sintética: $root"
