param([string]$ToolsDirectory=$PSScriptRoot)
# Fixtures sinteticas: prueban la herramienta; nunca son evidencia de Unity ni cambian ExecutionPolicy.
$ErrorActionPreference='Stop'
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $ToolsDirectory 'Compare-Equiv.ps1')))) -LibraryOnly -ToolsDirectory $ToolsDirectory
$checks=[pscustomobject]@{Count=0}
function Assert-Equal($Actual,$Expected,$Message) {
    if ($Actual -cne $Expected) { throw "$Message`: esperado=$Expected; obtenido=$Actual" }
    $checks.Count++
}
function Synthetic([string]$Role) {
    $rows=[Collections.Generic.List[object]]::new()
    function Add($Time,$Event,$Actor='',$Target='',$Value='',$Detail='',$Type='event') {
        $rows.Add([pscustomobject]@{schema='1';run='test';scenario='T2';peer='Quieto';role=$Role;scene='N1_Experimento';
            seq='0';epoch='0';t="$Time";tick="$([math]::Round(50*$Time))";dt='0.02';type=$Type;event=$Event;
            actor=$Actor;target=$Target;value=$Value;x='0';y='0';z='0';detail=$Detail})
    }
    Add 0 'run_start' '' '' '1' 'teleport=False;duration=59'
    Add 0 'epoch_start' '' '' '0'
    Add 0 'initial_objective' '' 'A' '0'; Add 0 'initial_objective' '' 'B' '0'
    Add 0 'initial_victory' '' '' '0'; Add 0 'initial_downed' 'local' '' '0'
    Add 0 'initial_neutralized' '' 'S1' '0'; Add 0 'initial_neutralized' '' 'S2' '0'
    foreach ($id in 1..5) { Add 0 'body_pose' '' "C$id" '' '' 'pose' }
    $height='2'; $radius='.5'; if ($Role -eq 'Offline') {$height='1.8';$radius='.35'}
    Add 0 'capsule_height' 'local' '' $height; Add 0 'capsule_radius' 'local' '' $radius
    Add .1 'frame' '' '' '50' 'focus=1;wall=100' 'frame'
    foreach ($t in @(1,2)) {
        Add $t 'input_submitted' 'local' '' 'Push' 'move=0;1;yaw=0;pitch=0;fire=0;jump=0;E=1;R=0'
        if ($Role -ne 'Cliente') { Add $t 'input_consumed' 'local' '' 'Push' 'move=0;1;yaw=0;pitch=0;fire=0;jump=0;E=1;R=0' }
    }
    Add 20 'objective' '' 'B' '1'; Add 40 'objective' '' 'A' '1'; Add 55 'victory' '' '' '1'
    Add 58.9 'frame' '' '' '50' 'focus=1;wall=158.8' 'frame'
    Add 59 'run_end' '' '' '1'
    $seq=0; foreach ($r in $rows) { ++$seq; $r.seq=[string]$seq; $r }
}
function Status($A,$B,$Metric,$Ra='Offline',$Rb='Host') {
    $row=@(Compare-EquivData $A $B $Ra $Rb | Where-Object Magnitud -eq $Metric)
    if (!$row.Count) { throw "Falta fila $Metric" }; $row[0].Resultado
}
$a=@(Synthetic 'Offline'); $b=@(Synthetic 'Host'); $c=@(Synthetic 'Cliente')
Assert-Equal (Test-EquivData $a 'Offline') '' 'fixture valida'
Assert-Equal (Status $a $b 'hitos_Offline') 'PASA' 'hitos observados'
Assert-Equal (Status $a $b 'secuencia_eventos') 'PASA' 'secuencia ordenada'
# F5-fix7: el 12/14 de T3 contiene captura y reaparicion reales, no ruido del rele.
function T3-CountSequence([string]$Role, [bool]$Capture=$false) {
    $template=@(Synthetic $Role)[0]
    $events=@(@('gravity','C2','1'),@('gravity','C2','0'),@('neutralized','S1','1'),
        @('gravity','C4','1'),@('gravity','C4','0'),@('gravity','C5','1'),@('gravity','C5','0'),
        @('objective','A','1'),@('gravity','C1','1'),@('gravity','C1','0'),@('objective','B','1'),@('victory','','1'))
    $index=0
    foreach ($event in $events) {
        $row=$template.PSObject.Copy(); $row.scenario='T3'; $row.event=$event[0]
        $row.target=$event[1]; $row.value=$event[2]; $row.actor=''
        $row.t=[string](++$index*3); $row.tick=[string]($index*150); $row.seq=[string]$index
        $row
    }
    if ($Capture) { foreach ($state in @('1','0')) {
        $row=$template.PSObject.Copy(); $row.scenario='T3'; $row.event='downed'; $row.target=''
        $row.value=$state; $row.actor=if ($Role -eq 'Cliente') {'peer'} else {'local'}
        $row.t=if ($state -eq '1') {'7'} else {'8.5'}; $row.tick=[string](50*[double]$row.t)
        $row
    } }
}
$t3Offline=@(T3-CountSequence 'Offline'); $t3Host=@(T3-CountSequence 'Host' $true)
$t3Client=@(T3-CountSequence 'Cliente' $true)
$t3Count=Get-EquivSequenceComparison $t3Offline $t3Host 'local' 'local' $false
Assert-Equal $t3Count.State 'FALLA' 'T3 conserva captura adicional'
Assert-Equal $t3Count.Detail 'Recuento 12/14; revisar eventos extra/ausentes' 'T3 identifica dos estados adicionales'
Assert-Equal (Compare-EquivSequence $t3Offline $t3Client 'local' 'peer' $false) 'FALLA' 'T3 no filtra el derribo replicado'
Assert-Equal (Compare-EquivSequence $t3Offline @(T3-CountSequence 'Host') 'local' 'local' $false) 'PASA' 'T3 sin captura conserva doce eventos'
Assert-Equal (Status $a $b 'capsule_height') 'CONOCIDA' 'capsula D-041'
Assert-Equal (Status $b $c 'capsule_height' 'Host' 'Cliente') 'PASA' 'misma capsula red'
Assert-Equal (Status $a $b 'neutralized_cause') 'SIN EVIDENCIA' 'causa ausente no inventada'
Assert-Equal (Status $a $b 'T9') 'SIN EVIDENCIA' 'dos comandos requiere ensayo dedicado'
Assert-Equal (Merge-EquivStatus @('PASA','CONOCIDA','SIN EVIDENCIA')) 'SIN EVIDENCIA' 'ausencia prevalece'
Assert-Equal (Merge-EquivStatus @('SIN EVIDENCIA','FALLA')) 'FALLA' 'fallo no desaparece'
Assert-Equal (Status @() @() 'integridad') 'SIN EVIDENCIA' 'vacio'
$bad=@(Synthetic 'Host'); $bad[-1].event='abort'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'abortada'
$bad=@(Synthetic 'Host'); $bad[1].event='relay_incomplete'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'hueco causal del rele invalida evidencia'
$bad=@(Synthetic 'Host'); $bad=$bad[0..($bad.Length-2)]
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'truncada'
$bad=@(Synthetic 'Host'); $bad[1].t='NaN'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'NaN'
$bad=@(Synthetic 'Host'); $bad[1].dt='Infinity'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'Infinity'
$bad=@(Synthetic 'Host'); $bad[1].seq='1'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'seq duplicada'
$bad=@(Synthetic 'Host'); $bad[1].role='Cliente'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'rol mezclado'
$bad=@(Synthetic 'Host'); $bad[1].scene='Mision_Laboratorio'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'escena distinta'
$bad=@(Synthetic 'Host'); foreach ($r in $bad) {$r.run='otra'}
Assert-Equal (Status $a $bad 'identidad') 'SIN EVIDENCIA' 'run distinto'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'capsule_height').value='3'
Assert-Equal (Status $a $bad 'capsule_height') 'FALLA' 'no ampliar conocida'
$bad=@(Synthetic 'Host'); ($bad | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'A' }).t='40.3'
Assert-Equal (Status $a $bad 'secuencia_eventos') 'FALLA' 'fuera de tolerancia de tiempo'
$bad=@(Synthetic 'Host'); ($bad | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'B' }).target='A'
Assert-Equal (Status $a $bad 'hitos_Host') 'FALLA' 'orden B antes A'
$bad=@(Synthetic 'Host'); ($bad | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'B' }).event='omitido'
Assert-Equal (Status $a $bad 'hitos_Host') 'SIN EVIDENCIA' 'hito ausente'
Assert-Equal (Status $a $bad 'reglas_Host') 'FALLA' 'victoria sin B'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'capsule_radius').event='qa_teleport'
Assert-Equal (Status $a $bad 'recorrido_continuo_Host') 'SIN EVIDENCIA' 'teleport no demuestra recorrido'
$bad=@(Synthetic 'Host'); ($bad | Where-Object type -eq 'frame' | Select-Object -First 1).value='0'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'FPS invalido'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'run_start').detail='duration=1'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'duracion falsa'
$bad=@(Synthetic 'Host'); $input=@($bad | Where-Object event -eq 'input_submitted'); $input[1].tick=$input[0].tick
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'poll duplicado'
$poseA=[pscustomobject]@{x='0';y='0';z='0'}
$poseB=[pscustomobject]@{x='.1';y='.1';z='0'}
Assert-Equal (Test-EquivPosition $poseA $poseB $true) 'CONOCIDA' 'pies de capsula heredados'
Assert-Equal (Test-EquivPosition $poseA $poseB $false) 'FALLA' 'Host-Cliente no hereda diferencia de pies'
$poseB.y='1'
Assert-Equal (Test-EquivPosition $poseA $poseB $true) 'FALLA' 'pose grande no exenta'
Assert-Equal (Test-EquivPosition $null $poseB $true) 'SIN EVIDENCIA' 'pose no asentada no aprueba'
function Stable-Samples {
    @(0..15 | ForEach-Object {
        [pscustomobject]@{event='body_pose';target='C1';actor='';epoch='0';t=($_*.02).ToString('R',[Globalization.CultureInfo]::InvariantCulture);
            tick=[string](1000+$_);dt='.02';x='0';y='0';z='0'}
    })
}
foreach ($network in @($false,$true)) {
    $end=.3; if ($network) { $end=20.3 }
    $samples=Stable-Samples
    Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end)) $true 'ventana completa asentada'
    $samples[8].x='.2'
    Assert-Equal (Test-EquivPosition (Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end) $poseA $false) 'SIN EVIDENCIA' 'ida y vuelta no asienta'
    $samples=Stable-Samples; $samples[8].z='.019'; $samples[9].z='-.019'
    Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end)) $false 'diametro de oscilacion completo'
    $samples=Stable-Samples; $samples=@($samples | Where-Object tick -ne '1008')
    Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end)) $false 'hueco de un paso no es cobertura continua'
    $samples=Stable-Samples; $samples[8].epoch='1'
    Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end)) $false 'no cruzar epocas'
    $samples=Stable-Samples
    Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network ($end+.1))) $false 'pose obsoleta'
    Assert-Equal ([bool](Get-EquivStablePose @($samples[0],$samples[-1]) 'body_pose' 'C1' '' $network $end)) $false 'solo extremos sin muestras intermedias'
    Assert-Equal ([bool](Get-EquivStablePose $samples[5..15] 'body_pose' 'C1' '' $network $end)) $false 'menos de 0.25 segundos'
    $samples=Stable-Samples; foreach ($sample in $samples) { $sample.t='99' }
    if ($network) {
        Assert-Equal ([bool](Get-EquivStablePose $samples 'body_pose' 'C1' '' $network $end)) $true 'red usa tick por dt en toda la ventana'
    }
}
$frames=@(1..600 | ForEach-Object { [pscustomobject]@{type='frame';scenario='T12b';dt='.1';t=($_/10.0).ToString([Globalization.CultureInfo]::InvariantCulture);detail='focus=1'} })
Assert-Equal ((Get-EquivFrames $frames) -split ':',2)[0] 'PASA' '60 segundos con foco'
$frames[0].detail='focus=0'
Assert-Equal ((Get-EquivFrames $frames) -split ':',2)[0] 'SIN EVIDENCIA' 'falta foco invalida ventana'
$netA=@(Synthetic 'Host'); $netB=@(Synthetic 'Cliente')
($netB | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'A' }).tick='2025'
Assert-Equal (Status $netA $netB 'secuencia_eventos' 'Host' 'Cliente') 'PASA' '0.5 s observacion de red'
($netB | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'A' }).tick='2030'
Assert-Equal (Status $netA $netB 'secuencia_eventos' 'Host' 'Cliente') 'FALLA' 'red fuera de tolerancia'
$bad=@(Synthetic 'Host'); foreach ($row in $bad) { $row.peer='desconocido' }
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'guion remoto desconocido'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'run_end').value='0'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'fin no confirmado'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'input_consumed' | Select-Object -First 1).event='omitido'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'sin consumo suficiente'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'capsule_radius').value='NaN'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'NaN en metrica tambien invalida CSV'
# La selección para comparar ocurre DESPUÉS de validar: filas descartadas no ocultan corrupción.
$bad=@(Synthetic 'Host'); $discard=$bad[8].PSObject.Copy(); $discard.event='sentinel_pose'; $discard.type='pose'; $discard.x='NaN'
$bad=@($bad[0..7]) + @($discard) + @($bad[8..($bad.Length-1)])
$seq=0; foreach ($row in $bad) { $row.seq=[string](++$seq) }
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'NaN en pose no comparada sigue invalidando'
$bad=@(Synthetic 'Host'); $bad[1].event='sentinel_pose'; $bad[1].type='desconocido'
Assert-Equal (Status $a $bad 'integridad') 'SIN EVIDENCIA' 'tipo no comparado sigue validandose'
$bad=@(Synthetic 'Host'); $bad[1].event='error'; $bad[1].type='pose'
Assert-Equal (Status $a $bad 'reglas_Host') 'FALLA' 'error etiquetado pose sigue fallando'
$bad=@(Synthetic 'Host'); ($bad | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'A' }).type='pose'
Assert-Equal (Status $a $bad 'secuencia_eventos') 'PASA' 'secuencia conserva estados independientemente de type'
Assert-Equal (Status $a $bad 'hitos_Host') 'SIN EVIDENCIA' 'hitos siguen exigiendo type event'
$bad=@(Synthetic 'Host'); $bad[1].event='stage_wait'; $bad[1].target='B'; $bad[1].value='timeout'
Assert-Equal (Status $a $bad 'reglas_Host') 'FALLA' 'timeout explicito nunca pasa aunque haya victoria'
Assert-Equal (Status $a $bad 'hitos_Host') 'FALLA' 'timeout invalida los hitos del operador'
$bad[1].event='stage_wait_snapshot'
Assert-Equal (Status $a $bad 'hitos_Host') 'FALLA' 'timeout observado localmente tambien falla'
$bad=@(Synthetic 'Host'); $bad[1].event='stage_wait'; $bad[1].value='ready'
Assert-Equal (Status $a $bad 'hitos_Host') 'PASA' 'ventana disponible conserva criterio de hitos'
Assert-Equal ((Test-EquivMilestones $bad 'T1' 'local') -split ':',2)[0] 'SIN EVIDENCIA' 'ready no inventa habilidades ni impacto'
$indexed=New-EquivData @(Synthetic 'Host') 'Host'
Assert-Equal $indexed.Frames.Count 2 'indice conserva todos los frames'
Assert-Equal $indexed.Poses.Count 5 'indice conserva poses por caja'
Assert-Equal @($indexed.Evidence | Where-Object event -eq 'body_pose').Count 5 'indice conserva catalogo inicial'
Assert-Equal (Get-EquivStablePose $null 'body_pose' 'C1' '' $false 58.5) $null 'grupo de poses ausente no aprueba'
# T1 medido: diferencias SOLO en preparación; el reloj real nunca se presenta como PASA.
function Prepared-T1([string]$Role,[double]$S1Wait,[double]$BWait) {
    function Event($Name,$Target,$Value,$Tick,$Detail='',$Actor='') {
        [pscustomobject]@{role=$Role;scenario='T1';peer='Quieto';epoch='0';event=$Name;target=$Target;value=$Value;
            actor=$Actor;tick=[string]$Tick;dt='.02';t=([string]($Tick*.02));seq=[string]$Tick;type='event';detail=$Detail}
    }
    Event 'run_start' '' '1' 0
    Event 'stage_wait' 'C2_impacto' 'waiting' 600 'logical_t=12;wait_s=0;source_tick=600' 'local'
    $ready1=600+50*$S1Wait
    Event 'stage_wait' 'C2_impacto' 'ready' $ready1 "logical_t=12;wait_s=$S1Wait;source_tick=$ready1" 'local'
    Event 'neutralized' 'S1' '1' ($ready1+30)
    Event 'objective_confirmed' 'A' '1' ($ready1+350) ('source_tick='+($ready1+350))
    Event 'objective' 'A' '1' ($ready1+350)
    $startB=$ready1+650
    Event 'stage_wait' 'B' 'waiting' $startB "logical_t=25;wait_s=0;source_tick=$startB" 'local'
    $readyB=$startB+50*$BWait
    Event 'stage_wait' 'B' 'ready' $readyB "logical_t=25;wait_s=$BWait;source_tick=$readyB" 'local'
    Event 'objective_confirmed' 'B' '1' ($readyB+50) ('source_tick='+($readyB+50))
    Event 'objective' 'B' '1' ($readyB+50)
    Event 'victory_confirmed' '' '1' ($readyB+1050) ('source_tick='+($readyB+1050))
    Event 'victory' '' '1' ($readyB+1050)
}
$preparedA=@(Prepared-T1 'Offline' 11.52 3.26); $preparedB=@(Prepared-T1 'Host' .82 2.68)
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'CONOCIDA' 'T1 solo espera explica los cuatro tiempos distintos'
$preparedB=@(Prepared-T1 'Host' .82 2.68)
($preparedB | Where-Object event -eq 'victory_confirmed').detail='source_tick=2420'
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'FALLA' 'retardo de juego residual no queda exento'
$preparedB=@(Prepared-T1 'Host' .82 2.68); ($preparedB | Where-Object event -eq 'neutralized').target='S2'
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'FALLA' 'identidad distinta nunca conocida'
$preparedB=@(Prepared-T1 'Host' .82 2.68); ($preparedB | Where-Object { $_.event -eq 'stage_wait' -and $_.target -eq 'B' -and $_.value -eq 'ready' }).value='timeout'
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'FALLA' 'timeout no entra en excepcion temporal'
$preparedB=@(Prepared-T1 'Host' .82 2.68 | Where-Object event -ne 'objective_confirmed')
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'FALLA' 'sin confirmacion no se reconstruye reloj'
$preparedB=@(Prepared-T1 'Host' .82 2.68); foreach ($r in $preparedB) { $r.scenario='T5' }
Assert-Equal (Compare-EquivSequence $preparedA $preparedB 'local' 'local' $false) 'FALLA' 'T5 no hereda excepcion de T1'
$preparedC=@(Prepared-T1 'Cliente' .82 2.68)
foreach ($r in $preparedC) {
    $r.scenario='Quieto'; $r.peer='T1'; if ($r.actor -eq 'local') { $r.actor='peer' }
    # El origen es anterior al reloj/arribo del cliente; simula transporte con desfase grande.
    if ($r.event -eq 'neutralized') { $r.detail='source_tick='+$r.tick }
    $r.tick=[string]([int]$r.tick+7); $r.t=[string]([double]$r.t-.1)
}
Assert-Equal (Compare-EquivSequence $preparedA $preparedC 'local' 'peer' $false) 'CONOCIDA' 'cliente usa tick original y confirmaciones, no llegada'
($preparedC | Where-Object event -eq 'neutralized').detail='relay=host'
Assert-Equal (Compare-EquivSequence $preparedA $preparedC 'local' 'peer' $false) 'FALLA' 'cliente sin origen no es conocido'
# D-053-g3: la espera de S3 se descuenta solo con declaración y pareja completa.
function Prepared-Z1([string]$Role,[double]$Wait,[string]$Case='T1') {
    $rows=@(Prepared-T1 $Role 2 3)
    foreach ($row in $rows) {
        $row.scenario=$Case
        if ([int]$row.tick -ge 150) {
            $row.tick=[string]([int]$row.tick+50*$Wait); $row.t=[string]([double]$row.t+$Wait)
            if ($row.detail -match 'source_tick=(\d+)') {
                $sourceTick=[int]$Matches[1]+50*$Wait
                $row.detail=$row.detail -replace 'source_tick=\d+',"source_tick=$sourceTick"
            }
        }
    }
    $rows[0].detail='teleport=True;teleport_z1_window=required'
    $template=$rows[1]
    $first=$template.PSObject.Copy(); $first.target='rodeo_Z1'; $first.value='waiting'; $first.tick='150'; $first.t='3'
    $first.detail='logical_t=3;wait_s=0;source_tick=150'
    $last=$first.PSObject.Copy(); $last.value='ready'; $last.tick=[string](150+50*$Wait); $last.t=[string](3+$Wait)
    $last.detail="logical_t=3;wait_s=$Wait;source_tick=$($last.tick)"
    $rows=@($rows[0],$first,$last)+@($rows | Select-Object -Skip 1)
    if ($Role -eq 'Cliente') {
        foreach ($row in $rows) {
            $row.scenario='Quieto'; $row.peer=$Case
            if ($row.actor -eq 'local') { $row.actor='peer' }
            if ($row.event -eq 'neutralized') { $row.detail='source_tick='+$row.tick }
            $row.tick=[string]([int]$row.tick+7); $row.t=[string]([double]$row.t+.14)
        }
    }
    $rows
}
foreach ($case in @('T1','T12a')) {
    $z1a=@(Prepared-Z1 'Offline' 10 $case); $z1b=@(Prepared-Z1 'Host' .5 $case); $z1c=@(Prepared-Z1 'Cliente' .5 $case)
    Assert-Equal (New-EquivClock $z1b 'local' $case).Waits.Count 3 "$case exige las tres ventanas"
    Assert-Equal (Compare-EquivSequence $z1a $z1b 'local' 'local' $false) 'CONOCIDA' "$case descuenta solo espera observada de S3"
    Assert-Equal (Compare-EquivSequence $z1b $z1c 'local' 'peer' $true) 'PASA' "$case host y cliente conservan la misma secuencia"
    Assert-Equal (Compare-EquivSequence $z1a $z1c 'local' 'peer' $false) 'CONOCIDA' "$case conserva ticks de origen del rele"
    foreach ($mutation in @('sin_pareja','sin_declaracion','timeout','limite','duracion_falsa','logical_falso','duplicada')) {
        $bad=@(Prepared-Z1 'Host' .5 $case)
        $ready=@($bad | Where-Object { $_.target -eq 'rodeo_Z1' -and $_.value -eq 'ready' })[0]
        switch ($mutation) {
            'sin_pareja' { $bad=@($bad | Where-Object target -ne 'rodeo_Z1') }
            'sin_declaracion' { $bad[0].detail='teleport=True' }
            'timeout' { $ready.value='timeout' }
            'limite' { $bad=@(Prepared-Z1 'Host' 32 $case) }
            'duracion_falsa' { $ready.detail=$ready.detail.Replace('wait_s=0.5','wait_s=1.5') }
            'logical_falso' { $ready.detail=$ready.detail.Replace('logical_t=3','logical_t=4') }
            'duplicada' { $bad+=,$ready.PSObject.Copy() }
        }
        Assert-Equal (New-EquivClock $bad 'local' $case) $null "$case rechaza Z1 $mutation"
        Assert-Equal (Compare-EquivSequence $z1a $bad 'local' 'local' $false) 'FALLA' "$case no oculta Z1 $mutation"
    }
    $bad=@(Prepared-Z1 'Host' .5 $case)
    $extra=$bad[1].PSObject.Copy(); $extra.event='downed'; $extra.target=''; $extra.value='1'
    Assert-Equal (Compare-EquivSequence $z1a @($bad+$extra) 'local' 'local' $false) 'FALLA' "$case nunca exime un derribo adicional"
}
# D-053-g4: C1 añade una espera previa, sin eximir diferencias físicas de pose.
function Prepared-C1([string]$Role,[double]$Wait,[string]$Case='T1') {
    $rows=@(Prepared-Z1 'Offline' .5 $Case)
    $rows[0].detail+=';teleport_c1_window=required'
    foreach ($row in @($rows | Select-Object -Skip 1)) {
        $row.tick=[string]([int]$row.tick+50*$Wait); $row.t=[string]([double]$row.t+$Wait)
        if ($row.detail -match 'source_tick=(\d+)') {
            $row.detail=$row.detail -replace 'source_tick=\d+',('source_tick='+([int]$Matches[1]+50*$Wait))
        }
    }
    $first=$rows[1].PSObject.Copy(); $first.target='C1'; $first.value='waiting'; $first.tick='0'; $first.t='0'
    $first.detail='logical_t=0;wait_s=0;source_tick=0'
    $last=$first.PSObject.Copy(); $last.value='ready'; $last.tick=[string](50*$Wait); $last.t=[string]$Wait
    $last.detail="logical_t=0;wait_s=$Wait;source_tick=$($last.tick)"
    $rows=@($rows[0],$first,$last)+@($rows | Select-Object -Skip 1)
    foreach ($row in $rows) {
        $row.role=$Role
        if ($Role -eq 'Cliente') {
            $row.scenario='Quieto'; $row.peer=$Case
            if ($row.actor -eq 'local') { $row.actor='peer' }
            if ($row.event -eq 'neutralized') { $row.detail='source_tick='+$row.tick }
            $row.tick=[string]([int]$row.tick+7); $row.t=[string]([double]$row.t+.14)
        }
    }
    $rows
}
foreach ($case in @('T1','T12a')) {
    $c1a=@(Prepared-C1 'Offline' 10 $case); $c1b=@(Prepared-C1 'Host' 2 $case); $c1c=@(Prepared-C1 'Cliente' 2 $case)
    Assert-Equal (New-EquivClock $c1b 'local' $case).Waits.Count 4 "$case exige C1 y las tres ventanas anteriores"
    Assert-Equal (Compare-EquivSequence $c1a $c1b 'local' 'local' $false) 'CONOCIDA' "$case descuenta C1 observado"
    Assert-Equal (Compare-EquivSequence $c1b $c1c 'local' 'peer' $true) 'PASA' "$case conserva los ticks fuente"
    foreach ($mutation in @('sin_pareja','sin_declaracion','sin_Z1','timeout','limite','duracion_falsa','logical_falso','duplicada')) {
        $bad=@(Prepared-C1 'Host' 2 $case)
        $ready=@($bad | Where-Object { $_.target -eq 'C1' -and $_.value -eq 'ready' })[0]
        switch ($mutation) {
            'sin_pareja' { $bad=@($bad | Where-Object target -ne 'C1') }
            'sin_declaracion' { $bad[0].detail=$bad[0].detail.Replace(';teleport_c1_window=required','') }
            'sin_Z1' { $bad[0].detail=$bad[0].detail.Replace(';teleport_z1_window=required','') }
            'timeout' { $ready.value='timeout' }
            'limite' { $bad=@(Prepared-C1 'Host' 32 $case) }
            'duracion_falsa' { $ready.detail=$ready.detail.Replace('wait_s=2','wait_s=3') }
            'logical_falso' { $ready.detail=$ready.detail.Replace('logical_t=0','logical_t=1') }
            'duplicada' { $bad+=,$ready.PSObject.Copy() }
        }
        Assert-Equal (New-EquivClock $bad 'local' $case) $null "$case rechaza C1 $mutation"
        Assert-Equal (Compare-EquivSequence $c1a $bad 'local' 'local' $false) 'FALLA' "$case no oculta C1 $mutation"
    }
}
$c12offline=[pscustomobject]@{x='0.1207693368';y='0.5000002980';z='14.7310190201'}
$c12host=[pscustomobject]@{x='0.0126392562';y='0.5000000596';z='15.3470344543'}
$c12client=[pscustomobject]@{x='0.0126953125';y='0.5';z='15.3466796875'}
Assert-Equal (Test-EquivPosition $c12offline $c12host $false) 'FALLA' 'c12 conserva la diferencia física Offline-Host'
Assert-Equal (Test-EquivPosition $c12offline $c12client $false) 'FALLA' 'c12 conserva la diferencia física Offline-Cliente'
Assert-Equal (Test-EquivPosition $c12host $c12client $false) 'PASA' 'c12 conserva Host-Cliente'
# D-052: T1 continuo tiene once llegadas, partida de S1, tiro y cruce de S2.
# Relojes de 50/64 Hz, orígenes distintos y transporte independiente del tick fuente.
function Continuous-T1([string]$Role,[double]$Departure=2,[double]$Crossing=3,[double]$Aim=0,
    [int]$Reopen=0,[double]$Dt=.02,[int]$StartTick=137) {
    $rows=[Collections.Generic.List[object]]::new(); $actor='local'
    if ($Role -eq 'Cliente') { $actor='peer' }
    function Event($Name,$Target,$Value,[double]$Elapsed,$Detail='',$Actor='') {
        $tick=$StartTick+[math]::Round($Elapsed/$Dt)
        $arrival=$tick; if ($Role -eq 'Cliente') { $arrival+=17 }
        $rows.Add([pscustomobject]@{role=$Role;scenario=$(if ($Role -eq 'Cliente') {'Quieto'} else {'T1'});
            peer=$(if ($Role -eq 'Cliente') {'T1'} else {'Quieto'});epoch='0';event=$Name;target=$Target;value=$Value;
            actor=$Actor;tick=[string]$arrival;dt=$Dt.ToString('R',[Globalization.CultureInfo]::InvariantCulture);
            t=($Elapsed+$(if ($Role -eq 'Cliente') {3} else {0})).ToString('R',[Globalization.CultureInfo]::InvariantCulture);
            seq=[string]($rows.Count+1);type='event';detail=($Detail+";source_tick=$tick;source_epoch=0;source_dt="+
            $Dt.ToString('R',[Globalization.CultureInfo]::InvariantCulture))})
    }
    $time=0.0; $logical=0.0; $index=0
    Event 'run_start' '' '1' 0 'teleport=False;duration=51'
    foreach ($leg in @(@('C1',3),@('rodeo_Z1',5),@('Z2',4),@('C2_impacto',2),@('rodeo_Z2',4),
        @('A',2),@('CP1',2),@('C3',2),@('rodeo_Z3',1),@('B',2),@('salida',5))) {
        $stage=$leg[0]
        Event 'qa_clock' $stage ([string]$index) $time "logical_t=$logical;elapsed_s=$time" $actor
        $gates=@()
        if ($stage -eq 'C2_impacto') { $gates+=,@('route_departure',$Departure,'') }
        if ($stage -eq 'B') { $gates+=,@('route_wait',$Crossing,'phase=cruce_S2;') }
        $gates+=,@('route_wait',1,'')
        if ($stage -eq 'C2_impacto') { $gates+=,@('stage_wait',1,'') }
        if ($stage -eq 'C3') { foreach ($i in 0..$Reopen) { $gates+=,@('route_window',$Aim,'') } }
        $active=0.0; $seenWindow=$false
        foreach ($gate in $gates) {
            if ($gate[0] -eq 'route_window') {
                if ($seenWindow) { $time+=.125; $active+=.125 }
                $seenWindow=$true
            }
            $gateLogical=$logical+$active
            Event $gate[0] $stage 'waiting' $time ($gate[2]+"wait_s=0;logical_t=$gateLogical") $actor
            if ($stage -eq 'salida') {
                # Victoria durante el recorrido: descontar solo la parte anterior al evento.
                Event 'victory_confirmed' '' '1' ($time+.5) '' $actor
                Event 'victory' '' '1' ($time+.5)
            }
            $time+=[double]$gate[1]
            Event $gate[0] $stage 'ready' $time ($gate[2]+"wait_s=$($gate[1]);logical_t=$gateLogical") $actor
        }
        if ($stage -eq 'C2_impacto') { Event 'neutralized' 'S1' '1' ($time+.42) }
        if ($stage -in @('A','B')) {
            Event 'objective_confirmed' $stage '1' ($time+1)
            Event 'objective' $stage '1' ($time+1)
        }
        $time+=[double]$leg[1]-$active; $logical+=[double]$leg[1]; ++$index
    }
    $rows.ToArray()
}
$continuousA=@(Continuous-T1 'Offline')
$continuousB=@(Continuous-T1 'Host' 5 8 1 -Dt .015625 -StartTick 822)
$continuousC=@(Continuous-T1 'Cliente' 5 8 1 -Dt .015625 -StartTick 822)
Assert-Equal (Compare-EquivSequence $continuousA $continuousB 'local' 'local' $false) 'CONOCIDA' 'T1 continuo descuenta solo esperas completas medidas a 50/64 Hz'
Assert-Equal (Compare-EquivSequence $continuousA $continuousC 'local' 'peer' $false) 'CONOCIDA' 'T1 continuo cliente usa confirmaciones y tick fuente con desfase de llegada'
$clock=New-EquivClock $continuousA 'local' 'T1'
Assert-Equal $clock.Waits.Count 15 'T1 continuo conserva once llegadas y cuatro ventanas'
Assert-Equal (Get-EquivPreparedEventTime $continuousA @($continuousA | Where-Object event -eq 'victory')[0] 'local' $clock) 27 'victoria durante llegada descuenta solo prefijo de salida'
$reopened=@(Continuous-T1 'Host' 5 8 1 -Reopen 2 -Dt .015625 -StartTick 822)
Assert-Equal (Compare-EquivSequence $continuousA $reopened 'local' 'local' $false) 'CONOCIDA' 'C3 puede reabrirse con todos los pares medidos'
$row=@($reopened | Where-Object { $_.event -eq 'route_window' -and $_.value -eq 'ready' })[-1].PSObject.Copy()
$row.event='neutralized'; $row.target='S1'; $row.value='1'; $row.actor=''
Assert-Equal (Get-EquivPreparedEventTime $reopened $row 'local' (New-EquivClock $reopened 'local' 'T1')) 22.25 'C3 conserva tiempo activo entre reaperturas'
$tooLate=@(Continuous-T1 'Host' 5 8 1 -Reopen 3 -Dt .015625 -StartTick 822)
Assert-Equal ($null -eq (New-EquivClock $tooLate 'local' 'T1')) $true 'no inventar reapertura C3 posterior al umbral de disparo'
$expired=@(Continuous-T1 'Host' 5 8 8 -Reopen 2)
Assert-Equal ($null -eq (New-EquivClock $expired 'local' 'T1')) $true 'C3 conserva limite absoluto de 21 s al reabrirse'
Assert-Equal (Compare-EquivSequence $continuousA @(Prepared-T1 'Host' 5 8) 'local' 'local' $false) 'FALLA' 'T1 continuo no se compara como preparado'
$placed=@(Continuous-T1 'Host' 5 8 1)
$row=$placed[0].PSObject.Copy(); $row.event='qa_body_place'; $placed+=,$row
Assert-Equal (Compare-EquivSequence $continuousA $placed 'local' 'local' $false) 'FALLA' 'colocacion artificial no recibe criterio de continuo'
foreach ($mutation in @('sin_llegada','sin_ready','duplicado','timeout','solapamiento','duracion_falsa',
    'tick_conflictivo','dt_conflictivo','epoca','sin_anclaje','anclaje_falso','anclaje_fuera_plan',
    'sin_confirmacion_A','sin_confirmacion_victoria','residual','identidad','orden','captura_extra',
    'otra_etapa','fase_cruce','preparado','otro_caso')) {
    $test=@(Continuous-T1 'Host' 5 8 1 -Dt .015625 -StartTick 822)
    $waiting=@($test | Where-Object event -eq 'route_wait')[0]
    $ready=@($test | Where-Object event -eq 'route_wait')[1]
    switch ($mutation) {
        'sin_llegada' { $test=@($test | Where-Object { $_.event -ne 'route_wait' -or $_.target -ne 'C1' }) }
        'sin_ready' { $test=@($test | Where-Object { $_ -ne $ready }) }
        'duplicado' { $test+=,$ready.PSObject.Copy() }
        'timeout' { $ready.value='timeout' }
        'solapamiento' { $ready.detail='wait_s=10;logical_t=0;source_tick=1462' }
        'duracion_falsa' { $ready.detail=$ready.detail.Replace('wait_s=1;','wait_s=2;') }
        'tick_conflictivo' { $ready.detail+=';source_tick=1' }
        'dt_conflictivo' { $waiting.detail+=';source_dt=.02' }
        'epoca' { $ready.detail=$ready.detail.Replace('source_epoch=0','source_epoch=1') }
        'sin_anclaje' { $test=@($test | Where-Object { $_.event -ne 'qa_clock' -or $_.target -ne 'CP1' }) }
        'anclaje_falso' { ($test | Where-Object { $_.event -eq 'qa_clock' -and $_.target -eq 'CP1' }).detail='logical_t=20;elapsed_s=20;source_tick=9999;source_dt=.015625' }
        'anclaje_fuera_plan' { ($test | Where-Object { $_.event -eq 'qa_clock' -and $_.target -eq 'CP1' }).target='otro' }
        'sin_confirmacion_A' { $test=@($test | Where-Object { $_.event -ne 'objective_confirmed' -or $_.target -ne 'A' }) }
        'sin_confirmacion_victoria' { $test=@($test | Where-Object event -ne 'victory_confirmed') }
        'residual' { $row=@($test | Where-Object event -eq 'neutralized')[0]; $tick=(Get-EquivField $row 'source_tick')+4; $row.detail="source_tick=$tick" }
        'identidad' { ($test | Where-Object event -eq 'neutralized').target='S2' }
        'orden' { $r=@($test | Where-Object event -eq 'objective'); $r[0].target='B'; $r[1].target='A' }
        'captura_extra' { $row=$ready.PSObject.Copy(); $row.event='downed'; $row.actor='local'; $row.value='1'; $test+=,$row }
        'otra_etapa' { $ready.target='Z2' }
        'fase_cruce' { ($test | Where-Object { $_.event -eq 'route_wait' -and $_.target -eq 'B' -and $_.value -eq 'ready' } | Select-Object -First 1).detail=($test | Where-Object { $_.event -eq 'route_wait' -and $_.target -eq 'B' -and $_.value -eq 'ready' } | Select-Object -First 1).detail.Replace('phase=cruce_S2;','') }
        'preparado' { $test[0].detail=$test[0].detail.Replace('teleport=False','teleport=True') }
        'otro_caso' { foreach ($row in $test) { $row.scenario='T12a' } }
    }
    Assert-Equal (Compare-EquivSequence $continuousA $test 'local' 'local' $false) 'FALLA' "T1 continuo guarda $mutation"
}
$test=@(Continuous-T1 'Cliente' 5 8 1 -Dt .015625 -StartTick 822)
($test | Where-Object event -eq 'neutralized').detail='relay=host'
Assert-Equal (Compare-EquivSequence $continuousA $test 'local' 'peer' $false) 'FALLA' 'continuo cliente sin tick fuente no hereda reloj de llegada'
foreach ($steps in @(3,4)) {
    $test=@(Continuous-T1 'Host' 5 8 1 -Dt .015625 -StartTick 822)
    $row=@($test | Where-Object { $_.event -eq 'objective_confirmed' -and $_.target -eq 'A' })[0]
    $tick=(Get-EquivField $row 'source_tick')+$steps; $row.detail="source_tick=$tick"
    $expected='CONOCIDA'; if ($steps -eq 4) { $expected='FALLA' }
    Assert-Equal (Compare-EquivSequence $continuousA $test 'local' 'local' $false) $expected "objetivo residual $($steps*.015625) s conserva umbral 0.05"
}
$test=@(Continuous-T1 'Host' 5 8 1 -Dt .015625 -StartTick 822)
$end=@($test | Where-Object { $_.event -eq 'route_wait' -and $_.target -eq 'salida' -and $_.value -eq 'ready' })[0]
$tick=(Get-EquivField $end 'source_tick')+4
($test | Where-Object event -eq 'victory_confirmed').detail="source_tick=$tick"
Assert-Equal (Compare-EquivSequence $continuousA $test 'local' 'local' $false) 'FALLA' 'victoria retrasada despues de llegada no se descuenta como recorrido'
$late=@(Continuous-T1 'Cliente' 5 8 1 -Dt .015625 -StartTick 822)
($late | Where-Object event -eq 'neutralized').tick=[string]([int]($late | Where-Object event -eq 'neutralized').tick+40)
Assert-Equal (Compare-EquivSequence $continuousB $late 'local' 'peer' $true) 'FALLA' 'Host-Cliente conserva tolerancia de observacion de red'
# Reloj general: tres esperas de T2 y desfase de arranque autoritativo; llegada independiente.
function Prepared-T2([string]$Role,[double]$Wait,[int]$StartTick=1000) {
    function Event($Name,$Target,$Value,[double]$Elapsed,$Detail='',$Actor='') {
        $tick=$StartTick+[int][math]::Round(50*$Elapsed)
        $epoch='0'; $arrival=$tick
        if ($Role -eq 'Cliente') { $arrival+=17 }
        [pscustomobject]@{role=$Role;scenario='T2';peer='Quieto';epoch=$epoch;event=$Name;target=$Target;value=$Value;
            actor=$Actor;tick=[string]$arrival;dt='.02';t=[string]($Elapsed+($StartTick*.02));seq=[string]$arrival;type='event';
            detail=($Detail+";source_tick=$tick;source_epoch=0;source_dt=.02")}
    }
    Event 'run_start' '' '1' 0
    Event 'qa_clock' 'inicio' '0' 0 'logical_t=0;elapsed_s=0' 'local'
    $elapsedWait=0.0
    foreach ($item in @(@('B',21,'objective','B',22),@('A_despues_B',46,'objective','A',47),@('salida_evasion',54,'victory','',54.2))) {
        $begin=[double]$item[1]; $at=$begin+$elapsedWait
        Event 'stage_wait' $item[0] 'waiting' $at "logical_t=$begin;wait_s=0" 'local'
        Event 'stage_wait' $item[0] 'ready' ($at+$Wait) "logical_t=$begin;wait_s=$Wait" 'local'
        $elapsedWait+=$Wait; $at=[double]$item[4]+$elapsedWait
        Event ($item[2]+'_confirmed') $item[3] '1' $at
        Event $item[2] $item[3] '1' $at
    }
}
$t2a=@(Prepared-T2 'Offline' 4 0); $t2b=@(Prepared-T2 'Host' .5 1000)
Assert-Equal (Compare-EquivSequence $t2a $t2b 'local' 'local' $false) 'CONOCIDA' 'T2 descuento medido de tres esperas y arranque'
$t2c=@(Prepared-T2 'Cliente' .5 1000)
foreach ($row in $t2c) { $row.scenario='Quieto';$row.peer='T2'; if ($row.actor -eq 'local') { $row.actor='peer' }; $row.t='0' }
Assert-Equal (Compare-EquivSequence $t2a $t2c 'local' 'peer' $false) 'CONOCIDA' 'T2 no depende de llegada ni reloj de presentacion del cliente'
foreach ($mutation in @('sin_waiting','duplicado','duracion_falsa','logical_falso','inicio_falso','timeout','otra_etapa','epoca','sin_confirmacion','residual')) {
    $test=@(Prepared-T2 'Host' .5 1000)
    $waiting=@($test | Where-Object event -eq 'stage_wait')[0]
    $ready=@($test | Where-Object event -eq 'stage_wait')[1]
    switch ($mutation) {
        'sin_waiting' { $test=@($test | Where-Object { $_ -ne $waiting }) }
        'duplicado' { $test+=,$ready.PSObject.Copy() }
        'duracion_falsa' { $ready.detail=$ready.detail.Replace('wait_s=0.5','wait_s=1.5') }
        'logical_falso' { $ready.detail=$ready.detail.Replace('logical_t=21','logical_t=22') }
        'inicio_falso' { ($test | Where-Object event -eq 'qa_clock').detail='logical_t=1;elapsed_s=0;source_tick=1000;source_dt=.02' }
        'timeout' { $ready.value='timeout' }
        'otra_etapa' { $ready.target='captura' }
        'epoca' { ($test | Where-Object event -eq 'victory').epoch='1' }
        'sin_confirmacion' { $test=@($test | Where-Object event -ne 'objective_confirmed') }
        'residual' { ($test | Where-Object event -eq 'victory_confirmed').detail='source_tick=4000' }
    }
    Assert-Equal (Compare-EquivSequence $t2a $test 'local' 'local' $false) 'FALLA' "T2 guarda $mutation"
}
# Evento físico que ocurre durante una espera: solo se descuenta el prefijo observado.
$during=@(Prepared-T2 'Host' 4 0)
$clock=New-EquivClock $during 'local' 'T2'
$row=$during[0].PSObject.Copy(); $row.event='neutralized';$row.target='S1';$row.value='1';$row.tick='1150';$row.detail='';$row.seq='1150'
Assert-Equal (Get-EquivPreparedEventTime $during $row 'local' $clock) 21 'evento dentro de la primera espera no descuenta su futuro'
$row.tick='500'
Assert-Equal (Get-EquivPreparedEventTime $during $row 'local' $clock) 10 'evento anterior a la primera espera no la descuenta'
# Las épocas tienen anclajes propios; una R nunca autoriza a ajustar el residual de cada evento.
function Restart-Clock([string]$Role,[int]$StartTick) {
    $first=[pscustomobject]@{role=$Role;scenario='T6';peer='Quieto';epoch='0';event='qa_clock';target='inicio';value='0';actor='local';
        tick=[string]$StartTick;dt='.02';t='0';seq='1';type='event';detail="source_tick=$StartTick;source_dt=.02;source_epoch=0;logical_t=0;elapsed_s=0"}
    $first
    $restart=$first.PSObject.Copy();$restart.event='restart';$restart.target='';$restart.value='1';$restart.actor='';$restart.t=[string](13+$StartTick*.02);$restart.seq='2';$restart.tick=[string]($StartTick+650);$restart.detail='';$restart
    $confirm=$restart.PSObject.Copy();$confirm.event='restart_confirmed';$confirm.seq='3';$confirm.detail='source_tick='+($StartTick+650)+';source_epoch=0';$confirm
    $second=$first.PSObject.Copy();$second.epoch='1';$second.seq='4';$second.t='13.3';$second.detail="source_tick=$StartTick;source_dt=.02;source_epoch=1;logical_t=13.3;elapsed_s=13.3";$second
    $down=$second.PSObject.Copy();$down.event='downed';$down.target='';$down.actor='local';$down.value='1';$down.tick=[string]($StartTick+50);$down.t=[string](14.3+$StartTick*.02);$down.seq='5';$down.detail='';$down
    $confirmed=$down.PSObject.Copy();$confirmed.event='downed_confirmed';$confirmed.seq='6';$confirmed.detail='source_tick='+($StartTick+50)+';source_epoch=1';$confirmed
}
$restartA=@(Restart-Clock 'Offline' 0);$restartB=@(Restart-Clock 'Cliente' 2000)
Assert-Equal (Compare-EquivSequence $restartA $restartB 'local' 'local' $false) 'CONOCIDA' 'R usa confirmacion y reloj independiente por epoca'
$restartB=@(Restart-Clock 'Cliente' 2000 | Where-Object { $_.event -ne 'qa_clock' -or $_.epoch -ne '1' })
Assert-Equal (Compare-EquivSequence $restartA $restartB 'local' 'local' $false) 'FALLA' 'no trasladar anclaje de epoca anterior tras R'
$restartB=@(Restart-Clock 'Cliente' 2000);($restartB | Where-Object event -eq 'downed_confirmed').detail='source_tick=2053;source_epoch=1'
Assert-Equal (Compare-EquivSequence $restartA $restartB 'local' 'local' $false) 'FALLA' 'residual de 0.06 s tras R no es conocido'
# Mensaje perdido de gravedad: nunca fechar la restauración por la llegada del snapshot.
$gravityA=@(Restart-Clock 'Offline' 0);$gravityB=@(Restart-Clock 'Cliente' 2000)
foreach ($data in @($gravityA,$gravityB)) { foreach ($row in $data) {
    if ($row.event -eq 'downed') { $row.event='gravity';$row.actor='';$row.target='C1' }
    if ($row.event -eq 'downed_confirmed') { $row.event='gravity_confirmed';$row.actor='';$row.target='C1' }
} }
Assert-Equal (Compare-EquivSequence $gravityA $gravityB 'local' 'local' $false) 'CONOCIDA' 'gravedad usa confirmacion de origen'
$conflicted=@(Restart-Clock 'Cliente' 2000)
($conflicted | Where-Object event -eq 'downed_confirmed').detail+=';source_tick=999'
Assert-Equal (Compare-EquivSequence $restartA $conflicted 'local' 'local' $false) 'FALLA' 'ticks de origen repetidos contradictorios no son conocidos'
$conflicted=@(Restart-Clock 'Cliente' 2000)
($conflicted | Where-Object event -eq 'downed_confirmed').detail+=';source_dt=.02;source_dt=.03'
Assert-Equal (Compare-EquivSequence $restartA $conflicted 'local' 'local' $false) 'FALLA' 'dt de origen contradictorio no cae al dt de llegada'
$conflicted=@(Restart-Clock 'Cliente' 2000)
($conflicted | Where-Object event -eq 'downed_confirmed').detail='source_tick=1e999;source_epoch=1'
Assert-Equal (Compare-EquivSequence $restartA $conflicted 'local' 'local' $false) 'FALLA' 'origen no finito falla sin abortar el comparador'
$gravityB=@($gravityB | Where-Object event -ne 'gravity_confirmed')
Assert-Equal (Compare-EquivSequence $gravityA $gravityB 'local' 'local' $false) 'FALLA' 'gravedad sin confirmacion permanece FALLA'
function Load-Milestones([string]$Case) {
    $rows=@(Synthetic 'Host')
    function Extra($Name,$Value,$Target='',$Detail='') {
        $row=$rows[0].PSObject.Copy();$row.event=$Name;$row.value=$Value;$row.target=$Target;$row.detail=$Detail;$row.actor='local';$row
    }
    if ($Case -eq 'T12b') {
        foreach ($i in 0..9) {
            Extra 'ability_result' 'Accepted' 'C2' 'ability=Gravity;logical_target=C1;'
            Extra 'gravity' '1' 'C2'
            Extra 'ability_result' 'Accepted' 'C2' 'ability=Push;logical_target=C1;'
            Extra 'gravity' '0' 'C2'
        }
    } else {
        foreach ($i in 0..3) {
            Extra 'ability_result' 'Accepted' 'C3' 'ability=Push;logical_target=C2;'
            Extra 'recovered' 'BelowVolume' 'C3'
            Extra 'downed_cause' 'Fall';Extra 'downed' '1';Extra 'respawn_checkpoint' '1';Extra 'downed' '0'
        }
    }
    $rows
}
$loadB=@(Load-Milestones 'T12b')
Assert-Equal (Test-EquivMilestones $loadB 'T12b' 'local') 'PASA' 'T12b diez pares y diez restauraciones'
$withoutLast=@($loadB | Where-Object { $_ -ne @($loadB | Where-Object { $_.event -eq 'gravity' -and $_.value -eq '0' })[-1] })
Assert-Equal ((Test-EquivMilestones $withoutLast 'T12b' 'local') -split ':',2)[0] 'SIN EVIDENCIA' 'T12b no aprueba ultima gravedad aun activa'
($loadB | Where-Object event -eq 'ability_result' | Select-Object -First 1).detail='ability=Push;logical_target=C1;'
Assert-Equal ((Test-EquivMilestones $loadB 'T12b' 'local') -split ':',2)[0] 'FALLA' 'T12b exige pares alternados'
$loadC=@(Load-Milestones 'T12c')
Assert-Equal (Test-EquivMilestones $loadC 'T12c' 'local') 'PASA' 'T12c cuatro recuperaciones y cuatro caidas con reaparicion'
$extra=$loadC[-1].PSObject.Copy();$extra.event='downed_cause';$extra.value='Sentinel';$extra.actor='local'
Assert-Equal ((Test-EquivMilestones @($loadC+$extra) 'T12c' 'local') -split ':',2)[0] 'FALLA' 'T12c captura adicional no acredita una caida'
($loadC | Where-Object event -eq 'recovered' | Select-Object -First 1).target='C4'
Assert-Equal ((Test-EquivMilestones $loadC 'T12c' 'local') -split ':',2)[0] 'FALLA' 'T12c recuperacion de otro cuerpo no acredita la carga'
$bad=@(Synthetic 'Host'); ($bad | Where-Object event -eq 'capsule_radius').event='downed'; ($bad | Where-Object event -eq 'downed').value='1'
Assert-Equal (Test-EquivMilestones $bad 'T2' 'local') 'FALLA: derribo durante evasion' 'T2 no pasa con captura aunque haya victoria'
Assert-Equal (Test-EquivMilestones $bad 'T4' 'local') 'FALLA: derribo durante recuperacion de cajas' 'T4 no pasa con captura aunque recupere cajas'
function T5-Milestones {
    $rows=@(Synthetic 'Host')
    foreach ($pair in @(@('checkpoint','2'),@('downed_cause','Fall'),@('respawn_checkpoint','1'),
        @('downed_cause','Fall'),@('respawn_checkpoint','2'),@('downed_cause','Sentinel'),@('respawn_checkpoint','2'))) {
        $row=$rows[0].PSObject.Copy(); $row.event=$pair[0]; $row.value=$pair[1]; $row.actor='local'; $rows+=,$row
        if ($pair[0] -eq 'downed_cause') {
            foreach ($value in @('1','0')) { $down=$row.PSObject.Copy(); $down.event='downed'; $down.value=$value; $rows+=,$down }
        }
    }
    $rows
}
$t5=@(T5-Milestones)
Assert-Equal (Test-EquivMilestones $t5 'T5' 'local') 'PASA' 'T5 caidas y captura deliberadas son esperables'
$extra=$t5[-1].PSObject.Copy(); $extra.event='downed_cause'; $extra.value='Sentinel'
Assert-Equal ((Test-EquivMilestones @($t5+$extra) 'T5' 'local') -split ':',2)[0] 'FALLA' 'captura adicional en A no es esperable'
$t5=@(T5-Milestones); ($t5 | Where-Object event -eq 'respawn_checkpoint' | Select-Object -Last 1).value='1'
Assert-Equal ((Test-EquivMilestones $t5 'T5' 'local') -split ':',2)[0] 'FALLA' 'captura debe volver a CP1'
$t5=@(T5-Milestones | Where-Object event -ne 'downed_cause')
Assert-Equal ((Test-EquivMilestones $t5 'T5' 'local') -split ':',2)[0] 'SIN EVIDENCIA' 'causas ausentes no se infieren del derribo'
$bad=@(Synthetic 'Host'); $bad[-1].event='abort'; $bad[-1].detail='capture: InvalidOperationException: NetSentinel.State'
Assert-Equal (Test-EquivData $bad 'Host') 'Corrida abortada: capture: InvalidOperationException: NetSentinel.State' 'integridad conserva la causa del aborto'
function With-WaitAndFinalPoses([string]$Role) {
    $rows=@(Synthetic $Role)
    $rows[1].event='stage_wait'; $rows[1].target='B'; $rows[1].value='ready'
    $rows=$rows[0..($rows.Length-2)]
    foreach ($sample in (Stable-Samples)) {
        $row=$rows[8].PSObject.Copy()
        $row.event='body_pose'; $row.type='pose'; $row.target='C1'; $row.actor=''
        $row.t=(63.2+[double]::Parse($sample.t,[Globalization.CultureInfo]::InvariantCulture)).ToString('R',[Globalization.CultureInfo]::InvariantCulture)
        $row.tick=[string](50*[double]::Parse($row.t,[Globalization.CultureInfo]::InvariantCulture))
        $rows+=,$row
    }
    $end=$rows[-1].PSObject.Copy(); $end.event='run_end'; $end.type='event'; $end.value='1'; $end.t='64'; $end.tick='3200'
    $rows+=,$end
    $seq=0; foreach ($row in $rows) { $row.seq=[string](++$seq); $row }
}
$waitA=@(With-WaitAndFinalPoses 'Offline'); $waitB=@(With-WaitAndFinalPoses 'Host')
Assert-Equal (Status $waitA $waitB 'pose_C1') 'PASA' 'pose final tras espera usa fin real y misma ventana de 0.25 s'
$waitB[-7].x='.2'
Assert-Equal (Status $waitA $waitB 'pose_C1') 'SIN EVIDENCIA' 'espera no exime oscilacion de la ventana final'
# CSV real con coma, comillas y salto de linea; importar no rompe las columnas.
$temp=Join-Path (Split-Path -Parent $ToolsDirectory) ('Temp/fracture-equiv-'+[guid]::NewGuid().ToString('N')+'.csv')
try {
    $a[0].detail="teleport=False;duration=59;texto=coma, comillas `"x`"`nsalto"
    $a | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    $read=@(Import-Equiv $temp)
    Assert-Equal $read[0].detail $a[0].detail 'CSV escape roundtrip'
    Assert-Equal (Test-EquivData $read 'Offline') '' 'CSV importado valido'
    $stream=Import-EquivData $temp 'Offline'
    Assert-Equal $stream.Validation '' 'stream CSV valido'
    Assert-Equal $stream.First.detail $a[0].detail 'stream comas comillas y salto de linea'
    $a[0].detail="duration=59;texto=dos`r`nlineas"
    $a | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    Assert-Equal (Import-EquivData $temp 'Offline').First.detail (@(Import-Equiv $temp))[0].detail 'stream conserva CRLF dentro de celda'
    [IO.File]::WriteAllText($temp,"columna,columna`n1,2")
    $invalid=@(Import-Equiv $temp)
    Assert-Equal ([bool](Test-EquivData $invalid 'Offline')) $true 'CSV ilegible conserva falta de evidencia'
} finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp } }

# Comparación diferencial contra la ruta original en memoria: criterios, filas, orden y detalle.
function Assert-StreamReport($RowsA,$RowsB) {
    $RowsA | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    $preparedA=Import-EquivData $temp 'Offline'
    $RowsB | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    $preparedB=Import-EquivData $temp 'Host'
    $reference=@(Compare-EquivData $RowsA $RowsB | ConvertTo-Csv -NoTypeInformation) -join "`n"
    $streamed=@(Compare-EquivPrepared $preparedA $preparedB | ConvertTo-Csv -NoTypeInformation) -join "`n"
    Assert-Equal $streamed $reference 'stream conserva todas las filas y detalles'
}
try {
    Assert-StreamReport @(Synthetic 'Offline') @(Synthetic 'Host')
    foreach ($field in @('seq','t','epoch','tick','dt','x','y','z')) {
        $bad=@(Synthetic 'Host'); $bad[8].$field='NaN' # Pose descartable, validación obligatoria.
        $bad | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
        Assert-Equal (Import-EquivData $temp 'Host').Validation (Test-EquivData $bad 'Host') "stream valida $field de poses"
    }
    $mutations=@(
        {param($r) $r[1].schema='2'}, {param($r) $r[1].role='Cliente'},
        {param($r) $r[1].scene='Otra'}, {param($r) $r[1].run='otro'},
        {param($r) $r[1].scenario='t2'}, {param($r) $r[1].peer='otro'},
        {param($r) foreach($row in $r) {$row.run='../invalido'}},
        {param($r) $r[1].seq='1'}, {param($r) $r[1].tick='.5'}, {param($r) $r[1].dt='0'},
        {param($r) $r[1].epoch='-.1'}, {param($r) $r[1].type='otro'},
        {param($r) $r[1].event='capsule_height'; $r[1].value='-1'},
        {param($r) $r[1].event='downed'; $r[1].value='2'},
        {param($r) $r[1].event='ability_used'; $r[1].value='Laser'},
        {param($r) $r[1].event='ability_result'; $r[1].value='Unknown'},
        {param($r) $r[1].event='neutralized_cause'; $r[1].value='Damage'},
        {param($r) $r[1].event='downed_cause'; $r[1].value='Unknown'},
        {param($r) $r[1].type='frame'; $r[1].value='1'},
        {param($r) $r[1].event='relay_incomplete'},
        {param($r) $r[1].event='abort'; $r[1].detail='causa, con comillas "test"'},
        {param($r) $r[-1].event='frame'}, {param($r) $r[-1].value='0'},
        {param($r) $r[0].detail='duration=58'}, {param($r) $r[0].detail='sin duration'},
        {param($r) $r[-1].t='58.9'},
        {param($r) $r[1].event='input_submitted'; $r[1].value='Push'; $r[1].detail='incompleta'}
    )
    foreach ($mutation in $mutations) {
        $bad=@(Synthetic 'Host'); & $mutation $bad
        $bad | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
        Assert-Equal (Import-EquivData $temp 'Host').Validation (Test-EquivData $bad 'Host') 'stream conserva validacion'
    }
    foreach($role in @('Offline','Host','Cliente')) {
        $rows=@(Synthetic $role)
        $rows | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
        Assert-Equal (Import-EquivData $temp $role).Validation '' "stream rol $role"
        $columns=@($rows[0].PSObject.Properties.Name); [array]::Reverse($columns)
        $rows | Select-Object $columns | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
        Assert-Equal (Import-EquivData $temp $role).Validation '' 'stream orden de columnas independiente'
    }
    $wrongType=@(Synthetic 'Host'); $wrongType[8].event='error' # Conserva semántica aunque type=pose.
    Assert-StreamReport @(Synthetic 'Offline') $wrongType
    $wrongType=@(Synthetic 'Host'); $wrongType[8].event='downed'; $wrongType[8].value='1'
    Assert-StreamReport @(Synthetic 'Offline') $wrongType
    [IO.File]::WriteAllText($temp,"schema,run`n1,test")
    Assert-Equal (Import-EquivData $temp 'Host').Validation 'Falta columna scenario' 'stream columnas ausentes'
    [IO.File]::WriteAllText($temp,'')
    Assert-Equal (Import-EquivData $temp 'Host').Validation 'CSV ausente/vacio' 'stream vacio'
    [IO.File]::WriteAllText($temp,"schema,schema`n1,1")
    Assert-Equal ([bool](Import-EquivData $temp 'Host').Validation) $true 'stream rechaza cabecera duplicada'
    [IO.File]::WriteAllText($temp,'schema,run'+"`n"+'1,"sin cierre')
    Assert-Equal ([bool](Import-EquivData $temp 'Host').Validation) $true 'stream rechaza comillas sin cierre'
    $rows=@(Synthetic 'Host'); $rows | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    [IO.File]::AppendAllText($temp,"`r`n`r`n")
    Assert-Equal (Import-EquivData $temp 'Host').Validation '' 'stream ignora lineas vacias'
} finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp } }
$source=Join-Path (Split-Path -Parent $ToolsDirectory) 'Assets/01_Scripts/Contracts/EquivalenceSequence.cs'
$block=[regex]::Match([IO.File]::ReadAllText($source),'Cases = \{(.*?)\}').Groups[1].Value
$cases=@([regex]::Matches($block,'"([^"]+)"') | ForEach-Object {$_.Groups[1].Value})
Assert-Equal (@(Compare-Object $cases $script:EquivCases).Count) 0 'catalogo C# y comparador iguales'
"PASA: $($checks.Count) comprobaciones sinteticas; sin evidencia de Unity."
