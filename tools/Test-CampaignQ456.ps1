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
# Compila el plan real aislado (sin Unity, Fusion ni dobles de sus contratos).
$controlSource=[IO.File]::ReadAllText((Join-Path $repo 'Assets/01_Scripts/Contracts/CampaignQaControl.cs'))
$planSource=[regex]::Match($controlSource,'(?s)    public sealed class CampaignQaTickPlan.*?(?=    /// <summary>Buzón)').Value
Require ($planSource.Length -gt 0) 'No se encontró el plan puro Q3'
if (!('Fracture.Contracts.CampaignQaTickPlan' -as [type])) {
    Add-Type -TypeDefinition ('using System; namespace Fracture.Contracts {'+$planSource+'}')
}
$pureChecks=0
foreach ($delta in @(.01,(1.0/60),(1.0/30))) {
    foreach ($offset in @(-8,0,8)) {
        $plan=New-Object Fracture.Contracts.CampaignQaTickPlan -ArgumentList 1000,4.0,$delta,$offset
        Require ($plan.PressTick -eq 1000+$offset -and $plan.HoldTicks -eq [Math]::Ceiling(4.0/$delta) -and
            !$plan.Held($plan.PressTick-1) -and $plan.Held($plan.PressTick) -and $plan.Held(2000)) 'Plan Q3 no conserva primera pulsación/ticks al cambiar de escena'
        ++$pureChecks
        $otherHold=New-Object Fracture.Contracts.CampaignQaTickPlan -ArgumentList 1000,2.0,$delta,$offset
        Require ($otherHold.PressTick -eq $plan.PressTick) 'D-028 primera pulsación depende del umbral de juego'
        ++$pureChecks
        $checkpoint=[Fracture.Contracts.CampaignQaTickPlan]::DurationTicks(1.0,$delta)
        $plan.ObserveArrival($plan.PressTick+1,$checkpoint)
        Require (!$plan.StartsInDestination -and $plan.ReleaseTick -eq 0 -and $plan.Held(2000)) 'Q3 arrastre perdió observación larga'
        ++$pureChecks
        foreach ($arrival in @(($plan.PressTick-1),$plan.PressTick)) {
            $plan.ObserveArrival($arrival,$checkpoint)
            Require ($plan.StartsInDestination -and $plan.ReleaseTick-$plan.PressTick -gt 0 -and
                $plan.ReleaseTick-$plan.PressTick -lt $checkpoint -and $plan.Held($plan.ReleaseTick-1) -and
                !$plan.Held($plan.ReleaseTick) -and !$plan.Held(2000)) 'Q3 pulso nuevo no se soltó por tick antes de CheckpointHold'
            ++$pureChecks
        }
    }
}
foreach ($bad in @(@(0.0,.01),@([double]::NaN,.01),@(4.0,0.0),@(4.0,[double]::PositiveInfinity))) {
    $rejected=$false
    try { $null=[Fracture.Contracts.CampaignQaTickPlan]::DurationTicks($bad[0],$bad[1]) } catch { $rejected=$true }
    Require $rejected 'Plan Q3 aceptó duración/delta inválido'; ++$pureChecks
}
# Ejecutar solo la función pura de selección, sin lanzar el runner.
$runnerAst=[System.Management.Automation.Language.Parser]::ParseInput($source,[ref]$null,[ref]$null)
$selection=$runnerAst.Find({param($a) $a -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $a.Name -eq 'Select-CampaignCases'},$true)
. ([scriptblock]::Create($selection.Extent.Text))
Require (@(Select-CampaignCases 'All' $false $false).Count -eq 8 -and
    @(Select-CampaignCases 'All' $false $true).Count -eq 10 -and
    @(Select-CampaignCases 'All' $true $true).Count -eq 11 -and
    (@(Select-CampaignCases 'Q3-Client' $false $false) -join ',') -ceq 'Q3-Client') 'Selección Q3 o All incorrecta'
++$pureChecks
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
    if ($Entry.PSObject.Properties['campaigns']) { $Entry.campaigns=0 }
}
function Q1-Control($Role,$Event,$Phase,$Seconds,$Tick) {
    $e=Control $Event 'N1' $Phase
    $props=@{run='6adab941e2614e59879f24a691013ad9'; room='q456-synthetic'; runner="runner-$Role";
        player=$(if ($Role -eq 'Host') {1} else {2}); players='1,2'; epoch=2; operation=1;
        target='N2'; message='N2 aun no disponible en esta version';
        presentation='N1 completado — N2 aun no disponible en esta version — R: repetir N1 — F10: menú';
        canRestart=$true; countdownSeconds=5; deltaTime=.01; n2Available=$false; progress='1|fracture|N1'; tick=$Tick; campaigns=1}
    foreach ($key in $props.Keys) { $e | Add-Member -NotePropertyName $key -NotePropertyValue $props[$key] -Force }
    $e.utcTicks=[long]($Seconds*1e7); $e.scene='N1_Experimento'
    $e.completed=($Phase -eq 'Unavailable'); $e.first=$e.completed; $e.second=$e.completed
    $e
}
function Q3-Fixture($Name,[string]$Policy='RestartsLevel',[int]$EdgeOffset=0,[switch]$FastLate,[int]$LateSampleDelay=0) {
    $f=[pscustomobject]@{ pass=[pscustomobject]@{name=$Name;room='q456-synthetic';marginTicks=8;cycles=1;failure=$null;
        hostKey='fracture.qa.campaign.synthetic.Host';clientKey='fracture.qa.campaign.synthetic.Client'};
        peers=@{};extra=@{Host='';Client=''} }
    $actor=$Name.Substring(3)
    foreach ($trial in @('early','edge','late')) {
        $offset=if ($trial -eq 'early') {-8} elseif ($trial -eq 'late') {8} else {0}
        $request=if ($trial -eq 'early') {992} elseif ($trial -eq 'edge') {1000+$EdgeOffset} else {-1}
        $valid=$request -ge 0 -and $request -le 1000
        $target=if ($valid -and $Policy -eq 'RestartsLevel') {'N1'} else {'N2'}
        $decision=if ($target -eq 'N1') {$request} else {1000}
        $short=$FastLate -and $trial -eq 'late'
        $arrival=if ($short) {$decision+4} else {$decision+20}
        $release=if ($short) {1008+49} else {0}
        $check=if ($short) {$release+1} else {$arrival+420}
        $fresh=$check+51; $secondRequest=$fresh+400
        foreach ($role in @('Host','Client')) {
            $q=@()
            $events=@(@('capabilities',1,'Playing','N1',2,1,'q456-v2'),
                @('q3_capabilities',2,'Playing','N1',2,1,'q3-v2;D028-first-press;tick-input;NetLife-log;CampaignFlow-event;no-rule-override'),
                @('campaign_snapshot',500,'VictoryCountdown','N1',2,1,'SnapshotChanged'))
            if ($role -eq $actor) {
                $events+=,@('q3_armed',501,'VictoryCountdown','N1',2,1,'PlayerInputReader.ScriptedInput;D028-first-press;scheduled-not-received')
                $events+=,@('q3_input',502,'VictoryCountdown','N1',2,1,'released')
                if ($trial -ne 'late') { $events+=,@('q3_input',(1000+$offset),'VictoryCountdown','N1',2,1,'held') }
            }
            if ($role -eq 'Host') {
                if ($valid) { $events+=,@('q3_request',$request,'VictoryCountdown','N1',2,1,'NetLife.RestartMission;before-RequestRestart') }
                $events+=,@('q3_decision',$decision,'Loading','N1',2,2,'CampaignFlow.SnapshotChanged;inside-Step')
            }
            $events+=,@('scene_start',($decision+1),'Loading','N1',2,2,'')
            if ($role -eq $actor -and $trial -eq 'late' -and !$short -and !$LateSampleDelay) {
                $events+=,@('q3_input',1008,'Loading','N1',2,2,'held')
            }
            $sceneDone=if ($short) {$decision+2} elseif ($trial -eq 'late' -and $LateSampleDelay) {1007} else {$decision+10}
            $events+=,@('scene_done',$sceneDone,'Loading','N1',2,2,'')
            if ($role -eq $actor) {
                if ($trial -eq 'late' -and !$short -and $LateSampleDelay) {
                    $events+=,@('q3_input',(1008+$LateSampleDelay),'Playing','N2',3,2,'held')
                }
                $events+=,@('q3_arrival',$arrival,'Playing',$target,3,2,'first-arrival')
                if ($short) {
                    $events+=,@('q3_input',(1008+$LateSampleDelay),'Playing',$target,3,2,'held')
                    $events+=,@('q3_input',$release,'Playing',$target,3,2,'released')
                    $events+=,@('q3_postdeadline_checked',$check,'Playing',$target,3,2,'destination-press-released-before-checkpoint')
                } else {
                    $events+=,@('q3_held_checked',$check,'Playing',$target,3,2,'held-through-load-no-second-restart')
                }
                $events+=,@('q3_fresh_armed',$check,'Playing',$target,3,2,'release-then-press')
                if (!$short) { $events+=,@('q3_input',($check+1),'Playing',$target,3,2,'released') }
                $events+=,@('q3_input',$fresh,'Playing',$target,3,2,'held')
            }
            $finalEpoch=3; $finalOp=2; $finalTick=$check+1
            if ($role -eq 'Host') {
                $events+=,@('q3_request',$secondRequest,'Playing',$target,3,2,'NetLife.RestartMission;before-RequestRestart')
                $events+=,@('q3_decision',$secondRequest,'Loading',$target,3,3,'CampaignFlow.SnapshotChanged;inside-Step')
            }
            $events+=,@('scene_start',($secondRequest+1),'Loading',$target,3,3,'')
            $events+=,@('scene_done',($secondRequest+10),'Loading',$target,3,3,'')
            $finalEpoch=4; $finalOp=3; $finalTick=$secondRequest+20
            if ($role -eq $actor) { $events+=,@('q3_done',$finalTick,'Playing',$target,$finalEpoch,$finalOp,'complete') }
            $events+=,@('sample',($finalTick+1),'Playing',$target,$finalEpoch,$finalOp,'')
            foreach ($item in $events) {
                $e=Q1-Control $role $item[0] $item[2] ($item[1]/100.0) $item[1]
                $e.level=$item[3]; $e.epoch=$item[4]; $e.operation=$item[5]; $e.detail=$item[6]
                $e.room+='-'+$trial; $e.scene=if ($e.level -eq 'N1') {'N1_Experimento'} else {'N2_CampoMagnetico'}
                $e.target=$target; $e.message=''; $e.presentation=''; $e.n2Available=$true
                $e.ready=$e.phase -ne 'Loading'; $e.loadingActive=$e.eventName -eq 'scene_start'
                $e.transitioning=$e.phase -ne 'Playing' -or $e.epoch -gt 2
                $e.canRestart=$e.phase -ne 'Loading' -and ($e.phase -ne 'VictoryCountdown' -or $Policy -eq 'RestartsLevel')
                $e.completed=$e.phase -eq 'VictoryCountdown'; $e.first=$e.completed; $e.second=$e.completed
                $e.progress=if ($e.level -eq 'N2') {'1|fracture|N2'} else {'1|fracture|N1'}
                $p=@{q3Role=$actor;q3Trial=$trial;marginTicks=8;restartPolicy=$Policy;restartHold=4.0;
                    holdTicks=400;checkpointTicks=100;releaseTick=$release;deadlineTick=1000;pressTick=(1000+$offset);
                    inputTick=$e.tick;requestTick=-1;decisionTick=-1;requester=$(if ($actor -eq 'Host') {1} else {2})}
                if ($e.eventName -eq 'q3_request') { $p.requestTick=$e.tick }
                if ($e.eventName -eq 'q3_decision') {
                    $p.decisionTick=$e.tick
                    $p.requestTick=if ($e.epoch -eq 2 -and $valid) {$request} elseif ($e.epoch -gt 2) {$secondRequest} else {-1}
                }
                foreach ($key in $p.Keys) { $e | Add-Member -NotePropertyName $key -NotePropertyValue $p[$key] -Force }
                $q+=,$e
            }
            $initial=Campaign $role 'state' 'N1' 'Playing' 2
            $initial.scene='N1_Experimento'
            $entries=@($initial)
            for ($i=0; $i -lt 2; ++$i) {
                if ($role -eq 'Host') { $load=Campaign $role 'load' $(if ($i -eq 0) {'N1'} else {$target}) 'Loading' 2
                    $load.target=$target; $load.epoch=2+$i; $load.operation=2+$i; $entries+=,$load }
                if ($target -eq 'N2') { $save=Campaign $role 'save' 'N2' 'Playing' 2
                    $save.epoch=3+$i; $save.operation=2+$i; $entries+=,$save }
            }
            $end=Campaign $role 'state' $target 'Playing' 2; $end.epoch=$finalEpoch; $end.operation=$finalOp
            $entries+=,$end
            foreach ($e in $entries) { $e.room+='-'+$trial }
            $f.peers["$trial-$role"]=[pscustomobject]@{qa=$q;campaign=$entries}
        }
    }
    $f
}
function Fixture($Name) {
    $script:clock=1000
    if ($Name -like 'Q3-*') { return Q3-Fixture $Name }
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
    if ($Name -eq 'Q1') {
        foreach ($role in @('Host','Client')) {
            $peer=$f.peers["seed-$role"]
            $initial=Campaign $role 'state' 'N1' 'Playing' 2; $initial.scene='N1_Experimento'
            $save=Campaign $role 'save' 'N1' 'Playing' 2; $save.highest='N1'; $save.readback='1|fracture|N1'; $save.scene='N1_Experimento'
            $unavailable=Campaign $role 'state' 'N1' 'Unavailable' 2
            $unavailable.scene='N1_Experimento'
            $load=Campaign $role 'load' 'N1' 'Loading' 2; $load.target='N1'; $load.operation=2; $load.scene='N1_Experimento'
            $arrival=Campaign $role 'state' 'N1' 'Playing' 2; $arrival.epoch=3; $arrival.operation=2; $arrival.scene='N1_Experimento'
            $peer.campaign=@($initial,$save,$unavailable)
            if ($role -eq 'Host') { $peer.campaign+=,$load }
            $peer.campaign+=,$arrival
            $cap=Q1-Control $role 'capabilities' 'Playing' 0 1; $cap.detail='q456-v2'
            $q1=Q1-Control $role 'q1_capabilities' 'Playing' .1 2
            $q1.detail='q1-v2;snapshot-event;retry-scripted-input;scenes=Assets/00_Scenes/Campana/N1_Experimento.unity'
            $pub=Q1-Control $role 'campaign_snapshot' 'Unavailable' 1 100; $pub.detail='SnapshotChanged'
            $begin=Q1-Control $role 'sample' 'Unavailable' 2 200; $begin.id=1
            $end=Q1-Control $role 'sample' 'Unavailable' 8 800; $end.id=2
            $peer.qa=@($cap,$q1,$pub,$begin,$end)
            if ($role -eq 'Client') {
                $cmd=Q1-Control $role 'command' 'Unavailable' 9 900; $cmd.command='retry'; $cmd.id=3
                $arm=Q1-Control $role 'retry_armed' 'Unavailable' 9.01 901; $arm.command='retry'; $arm.id=3
                $arm.detail='PlayerInputReader.ScriptedInput;RestartHold=4'
                $release=Q1-Control $role 'retry_input' 'Unavailable' 9.1 910; $release.command='retry'; $release.id=3; $release.detail='released'
                $hold=Q1-Control $role 'retry_input' 'Unavailable' 9.6 960; $hold.command='retry'; $hold.id=3; $hold.detail='held'
                $peer.qa+=@($cmd,$arm,$release,$hold)
            }
            $start=Q1-Control $role 'scene_start' 'Loading' 14 1400
            $done=Q1-Control $role 'scene_done' 'Loading' 14.5 1450
            $done.loadingActive=$false
            $after=Q1-Control $role 'sample' 'Playing' 15 1500; $after.epoch=3; $after.operation=2
            $after.id=$(if ($role -eq 'Host') {3} else {4})
            $cmd=Q1-Control $role 'command' 'Playing' 16 1600; $cmd.command='menu'; $cmd.id=$after.id+1
            $closing=Q1-Control $role 'session' 'Playing' 16.1 1610; $closing.detail='Closing;reason=None'
            $inactive=Q1-Control $role 'session' 'Playing' 16.2 1620; $inactive.detail='Inactive;reason=None'
            $closed=Q1-Control $role 'command_done' '' 17 0; Menu $closed; $closed.gateways=0
            $closed.command='menu'; $closed.id=$cmd.id
            $final=Q1-Control $role 'sample' '' 18 0; Menu $final; $final.gateways=0
            $final.id=$cmd.id+1
            $peer.qa+=@($start,$done,$after,$cmd,$closing,$inactive,$closed,$final)
        }
    } elseif ($Name -like 'Q5a*') {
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
    @{name='q3-host-exact';case='Q3-Host';ok=$true},
    @{name='q3-client-exact';case='Q3-Client';ok=$true},
    @{name='q3-host-fast-late-destination';case='Q3-Host';ok=$true;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate; $f.peers=$new.peers }},
    @{name='q3-client-fast-late-destination';case='Q3-Client';ok=$true;change={param($f)
        $new=Q3-Fixture 'Q3-Client' -FastLate; $f.peers=$new.peers }},
    @{name='q3-client-late-local-gap-2-ticks';case='Q3-Client';ok=$true;change={param($f)
        $new=Q3-Fixture 'Q3-Client' -LateSampleDelay 2; $f.peers=$new.peers }},
    @{name='q3-client-fast-late-local-gap';case='Q3-Client';ok=$true;change={param($f)
        $new=Q3-Fixture 'Q3-Client' -FastLate -LateSampleDelay 2; $f.peers=$new.peers }},
    @{name='q3-host-local-gap-rejected';case='Q3-Host';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate -LateSampleDelay 2; $f.peers=$new.peers }},
    @{name='q3-client-gap-beyond-margin';case='Q3-Client';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Client' -LateSampleDelay 9; $f.peers=$new.peers }},
    @{name='q3-client-gap-without-load';case='Q3-Client';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Client' -LateSampleDelay 2; $f.peers=$new.peers
        ($f.peers['late-Client'].qa | Where-Object eventName -eq 'scene_done' | Select-Object -First 1).tick=980 }},
    @{name='q3-early-local-press-host-receives-after-D';case='Q3-Client';ok=$false;change={param($f)
        $e=@($f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_request')[0]
        $e.tick=1001; $e.requestTick=1001 }},
    @{name='q3-short-pulse-held-to-checkpoint';case='Q3-Host';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate; $f.peers=$new.peers
        $e=@($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_input')[2]
        $e.tick=1108; $e.inputTick=1108 }},
    @{name='q3-short-pulse-without-release';case='Q3-Host';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate; $f.peers=$new.peers
        @($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_input')[2].detail='held' }},
    @{name='q3-short-pulse-wrong-arrival-epoch';case='Q3-Host';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate; $f.peers=$new.peers
        ($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_arrival').epoch=4 }},
    @{name='q3-short-pulse-cannot-claim-carry';case='Q3-Host';ok=$false;change={param($f)
        $new=Q3-Fixture 'Q3-Host' -FastLate; $f.peers=$new.peers
        ($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_postdeadline_checked').eventName='q3_held_checked' }},
    @{name='q3-carry-cannot-claim-short-pulse';case='Q3-Host';ok=$false;change={param($f)
        ($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_held_checked').eventName='q3_postdeadline_checked' }},
    @{name='q3-client-bracket';case='Q3-Client';ok=$true;change={param($f) $new=Q3-Fixture 'Q3-Client' 'RestartsLevel' 1; $f.peers=$new.peers}},
    @{name='q3-ignored';case='Q3-Client';ok=$true;change={param($f) $new=Q3-Fixture 'Q3-Client' 'Ignored'; $f.peers=$new.peers}},
    @{name='q3-host-ignored';case='Q3-Host';ok=$true;change={param($f) $new=Q3-Fixture 'Q3-Host' 'Ignored'; $f.peers=$new.peers}},
    @{name='q3-valid-request-after-loading-cannot-cancel';case='Q3-Client';ok=$true;change={param($f)
        $q=$f.peers['late-Host'].qa; $index=0
        while ($q[$index].eventName -ne 'scene_start') { ++$index }
        $e=$q[$index-1].PSObject.Copy(); $e.eventName='q3_request'; $e.detail='NetLife.RestartMission;before-RequestRestart'
        $e.tick=1008; $e.requestTick=1008; $q[$index].tick=1009
        $f.peers['late-Host'].qa=@($q[0..($index-1)])+@($e)+@($q[$index..($q.Count-1)]) }},
    @{name='q3-current-completed-first-tick-request';case='Q3-Client';ok=$true;change={param($f)
        $arm=$f.peers['early-Client'].qa | Where-Object eventName -eq 'q3_armed'
        $request=@($f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_request')[0]
        $request.tick=$arm.pressTick; $request.requestTick=$arm.pressTick }},
    @{name='q3-request-before-press';case='Q3-Host';ok=$false;change={param($f)
        $request=@($f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_request')[0]
        $request.tick=991; $request.requestTick=991 }},
    @{name='q3-obsolete-hold-threshold';case='Q3-Client';ok=$false;change={param($f)
        $request=@($f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_request')[0]
        $request.tick+=399; $request.requestTick+=399 }},
    @{name='q3-old-hooks-rejected';case='Q3-Host';ok=$false;change={param($f)
        ($f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_capabilities').detail='q3-v1;tick-input;NetLife-log;CampaignFlow-event;no-rule-override' }},
    @{name='q3-peer-policy-mismatch';case='Q3-Host';ok=$false;change={param($f)
        ($f.peers['early-Client'].qa | Where-Object eventName -eq 'campaign_snapshot').restartPolicy='Ignored' }},
    @{name='q3-missing-decision';case='Q3-Client';ok=$false;change={param($f) $f.peers['edge-Host'].qa=@($f.peers['edge-Host'].qa | Where-Object eventName -ne 'q3_decision')}},
    @{name='q3-missing-request';case='Q3-Client';ok=$false;change={param($f) $f.peers['early-Host'].qa=@($f.peers['early-Host'].qa | Where-Object eventName -ne 'q3_request')}},
    @{name='q3-request-wrong-player';case='Q3-Client';ok=$false;change={param($f) foreach ($e in $f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_request') {$e.requester=1}}},
    @{name='q3-wrong-policy-target';case='Q3-Host';ok=$false;change={param($f) foreach ($e in $f.peers['early-Host'].qa | Where-Object eventName -eq 'q3_decision') {$e.target='N2'}}},
    @{name='q3-expiry-wrong-tick';case='Q3-Host';ok=$false;change={param($f) foreach ($e in $f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_decision') {$e.decisionTick++}}},
    @{name='q3-input-late';case='Q3-Client';ok=$false;change={param($f) @($f.peers['edge-Client'].qa | Where-Object eventName -eq 'q3_input')[1].inputTick++}},
    @{name='q3-arm-late';case='Q3-Host';ok=$false;change={param($f) ($f.peers['edge-Host'].qa | Where-Object eventName -eq 'q3_armed').tick=999}},
    @{name='q3-no-right-side';case='Q3-Host';ok=$false;change={param($f) ($f.peers['late-Host'].qa | Where-Object eventName -eq 'q3_armed').pressTick=1000}},
    @{name='q3-no-held-observation';case='Q3-Client';ok=$false;change={param($f) ($f.peers['late-Client'].qa | Where-Object eventName -eq 'q3_held_checked').tick=1040}},
    @{name='q3-release-in-loading';case='Q3-Client';ok=$false;change={param($f)
        $q=$f.peers['late-Client'].qa; $e=$q[6].PSObject.Copy(); $e.detail='released'; $e.tick=1009; $e.inputTick=1009
        $f.peers['late-Client'].qa=@($q[0..6])+@($e)+@($q[7..($q.Count-1)])}},
    @{name='q3-extra-load';case='Q3-Host';ok=$false;change={param($f) $f.peers['late-Host'].campaign+=,$f.peers['late-Host'].campaign[1]}},
    @{name='q3-dirty-arrival';case='Q3-Client';ok=$false;change={param($f) $f.peers['late-Client'].qa[-1].first=$true}},
    @{name='q3-duplicates-outside-loading';case='Q3-Client';ok=$false;change={param($f) $f.peers['late-Client'].qa[-1].missions=2}},
    @{name='q3-missing-callback';case='Q3-Host';ok=$false;change={param($f) $f.peers['late-Client'].qa=@($f.peers['late-Client'].qa | Where-Object eventName -ne 'scene_done')}},
    @{name='q1-missing-n2';case='Q1';ok=$true},
    @{name='q1-guid-d-control-n-campaign';case='Q1';ok=$true;change={param($f)
        foreach ($role in @('Host','Client')) {
            foreach ($e in $f.peers["seed-$role"].qa) { $e.run=([guid]$e.run).ToString('D') }
        } }},
    @{name='q1-stale-menu-snapshots-without-runner';case='Q1';ok=$true;change={param($f)
        foreach ($role in @('Host','Client')) {
            foreach ($e in $f.peers["seed-$role"].qa | Where-Object menu) {
                $e.phase='Playing'; $e.level='N1'; $e.runner=''; $e.player=-1; $e.players=''; $e.room=''
            }
        } }},
    @{name='q1-client-reload-overlap-converges';case='Q1';ok=$true;change={param($f)
        $q=$f.peers['seed-Client'].qa
        $q[9].phase='Playing'; $q[9].epoch=3; $q[9].operation=2
        $q[9].ready=$false; $q[9].missions=2; $q[9].avatarObjects=4
        $q[10].missions=0; $q[10].avatarObjects=0; $q[10].avatars=0; $q[10].ready=$false
        $e=Q1-Control 'Client' 'census' 'Playing' 14.2 1420
        $e.loadingActive=$true; $e.ready=$false; $e.missions=2; $e.avatarObjects=4
        $e.epoch=3; $e.operation=2
        $f.peers['seed-Client'].qa=@($q[0..9]) + @($e) + @($q[10..($q.Count-1)]) }},
    @{name='q1-overlap-before-scene-start';case='Q1';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa
        $e=Q1-Control 'Client' 'census' 'Loading' 13 1300
        $e.ready=$false; $e.missions=2; $e.avatarObjects=4
        $f.peers['seed-Client'].qa=@($q[0..8]) + @($e) + @($q[9..($q.Count-1)]) }},
    @{name='q1-overlap-at-scene-done';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[10]; $e.ready=$false; $e.missions=2; $e.avatarObjects=4 }},
    @{name='q1-overlap-after-scene-done';case='Q1';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa
        $e=Q1-Control 'Client' 'census' 'Loading' 14.7 1470
        $e.ready=$false; $e.missions=2; $e.avatarObjects=4
        $f.peers['seed-Client'].qa=@($q[0..10]) + @($e) + @($q[11..($q.Count-1)]) }},
    @{name='q1-overlap-does-not-converge';case='Q1';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa
        foreach ($e in @($q[9],$q[11])) { $e.missions=2; $e.avatarObjects=4; $e.ready=$false } }},
    @{name='q1-overlap-missing-scene-done';case='Q1';ok=$false;change={param($f)
        $q=$f.peers['seed-Client'].qa; $q[9].ready=$false; $q[9].missions=2; $q[9].avatarObjects=4
        $q[10].eventName='census'; $q[10].loadingActive=$true }},
    @{name='q1-overlap-missing-loading-signal';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[9]; $e.ready=$false; $e.missions=2; $e.avatarObjects=4; $e.loadingActive=$false }},
    @{name='q1-overlap-exceeds-two-generations';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[9]; $e.ready=$false; $e.missions=3; $e.avatarObjects=6 }},
    @{name='q1-overlap-ready-avatars';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[9]; $e.missions=2; $e.avatarObjects=4 }},
    @{name='q1-overlap-extra-valid-avatars';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[9]; $e.ready=$false; $e.avatars=4; $e.missions=2; $e.avatarObjects=4 }},
    @{name='q1-overlap-host-duplicates';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Host'].qa[5]; $e.ready=$false; $e.missions=2; $e.avatarObjects=4 }},
    @{name='q1-overlap-offline-remains-invalid';case='Q1';ok=$false;change={param($f)
        $e=$f.peers['seed-Client'].qa[9]; $e.ready=$false; $e.missions=2; $e.avatarObjects=4; $e.offline=1 }},
    @{name='q1-confirmation-other-run';case='Q1';ok=$false;change={param($f)
        $f.peers['seed-Host'].campaign[-1].run=[guid]::NewGuid().ToString('N') }},
    @{name='q1-confirmation-malformed-guid';case='Q1';ok=$false;change={param($f)
        $f.peers['seed-Host'].campaign[-1].run='invalid-guid' }},
    @{name='q1-load-other-run';case='Q1';ok=$false;change={param($f)
        $f.peers['seed-Host'].campaign[3].run=[guid]::NewGuid().ToString('N') }},
    @{name='q1-no-snapshot-publication';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[2].eventName='census'}},
    @{name='q1-missing-client-publication';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[2].eventName='census'}},
    @{name='q1-wrong-target';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[2].target='N3'}},
    @{name='q1-missing-reason';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[2].message=''}},
    @{name='q1-missing-presentation';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[2].presentation=''}},
    @{name='q1-snapshot-from-other-run';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[2].run=[guid]::NewGuid().ToString()}},
    @{name='q1-no-completed-mission';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[4].completed=$false}},
    @{name='q1-publication-precedes-mission-replication';case='Q1';ok=$true;change={param($f)
        $f.peers['seed-Client'].qa[2].completed=$false; $f.peers['seed-Client'].qa[2].ready=$false}},
    @{name='q1-n2-included';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[1].n2Available=$true}},
    @{name='q1-old-hooks';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[1].detail='q1-v1;scenes='}},
    @{name='q1-short-wall-wait';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[4].utcTicks=6e7}},
    @{name='q1-stopped-simulation';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[4].tick=201}},
    @{name='q1-loads-n2';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].campaign[3].target='N2'}},
    @{name='q1-client-dispatches-load';case='Q1';ok=$false;change={param($f)
        $e=Campaign 'Client' 'load' 'N1' 'Loading' 2; $e.target='N1'; $f.peers['seed-Client'].campaign+=,$e}},
    @{name='q1-saves-n2';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].campaign[1].highest='N2'}},
    @{name='q1-playerprefs-n2';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[4].progress='1|fracture|N2'}},
    @{name='q1-scene-load-during-wait';case='Q1';ok=$false;change={param($f)
        $e=Q1-Control 'Host' 'scene_start' 'Unavailable' 3 300; $f.peers['seed-Host'].qa+=,$e}},
    @{name='q1-no-r-command';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[5].command='sample'}},
    @{name='q1-r-bypasses-input';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[6].detail='RequestRestart'}},
    @{name='q1-r-no-release';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[7].detail='held'}},
    @{name='q1-r-no-press';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[8].detail='released'}},
    @{name='q1-unchanged-epoch';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[7].epoch=2}},
    @{name='q1-arrival-not-confirmed-by-campaign';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].campaign[-1].epoch=2}},
    @{name='q1-different-peer-epoch';case='Q1';ok=$false;change={param($f)
        $f.peers['seed-Client'].qa[11].epoch=4; $f.peers['seed-Client'].campaign[-1].epoch=4}},
    @{name='q1-changed-runner';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[7].runner='new-runner'}},
    @{name='q1-changed-playerref';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[11].player=3}},
    @{name='q1-changed-room';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[7].room='new-room'}},
    @{name='q1-changed-run';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[11].run=[guid]::NewGuid().ToString()}},
    @{name='q1-mission-not-reset';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[11].first=$true}},
    @{name='q1-duplicate-load';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].campaign+=,$f.peers['seed-Host'].campaign[3]}},
    @{name='q1-menu-no-ack';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-2].eventName='census'}},
    @{name='q1-menu-no-inactive';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-3].detail='Closing;reason=None'}},
    @{name='q1-menu-residual-gateway';case='Q1';ok=$false;change={param($f) $f.peers['seed-Host'].qa[-1].gateways=1}},
    @{name='q1-menu-residual-campaign';case='Q1';ok=$false;change={param($f) $f.peers['seed-Client'].qa[-1].campaigns=1}},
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
@{result='PASA';checks=$pureChecks} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'pure.json') -Encoding UTF8
Write-Output "$pureChecks pruebas puras y $($results.Count)/$($tests.Count) pruebas del validador pasan. Evidencia sintética: $root"
