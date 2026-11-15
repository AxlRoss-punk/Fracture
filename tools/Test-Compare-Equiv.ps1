param([string]$ToolsDirectory=$PSScriptRoot)
# Fixtures sinteticas: prueban la herramienta; nunca son evidencia de Unity ni cambian ExecutionPolicy.
$ErrorActionPreference='Stop'
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $ToolsDirectory 'Compare-Equiv.ps1')))) -LibraryOnly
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
$temp=Join-Path ([IO.Path]::GetTempPath()) ('fracture-equiv-'+[guid]::NewGuid().ToString('N')+'.csv')
try {
    $a[0].detail="teleport=False;duration=59;texto=coma, comillas `"x`"`nsalto"
    $a | Export-Csv -LiteralPath $temp -NoTypeInformation -Encoding UTF8
    $read=@(Import-Equiv $temp)
    Assert-Equal $read[0].detail $a[0].detail 'CSV escape roundtrip'
    Assert-Equal (Test-EquivData $read 'Offline') '' 'CSV importado valido'
    [IO.File]::WriteAllText($temp,"columna,columna`n1,2")
    $invalid=@(Import-Equiv $temp)
    Assert-Equal ([bool](Test-EquivData $invalid 'Offline')) $true 'CSV ilegible conserva falta de evidencia'
} finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp } }
$source=Join-Path (Split-Path -Parent $ToolsDirectory) 'Assets/01_Scripts/Contracts/EquivalenceSequence.cs'
$block=[regex]::Match([IO.File]::ReadAllText($source),'Cases = \{(.*?)\}').Groups[1].Value
$cases=@([regex]::Matches($block,'"([^"]+)"') | ForEach-Object {$_.Groups[1].Value})
Assert-Equal (@(Compare-Object $cases $script:EquivCases).Count) 0 'catalogo C# y comparador iguales'
"PASA: $($checks.Count) comprobaciones sinteticas; sin evidencia de Unity."
