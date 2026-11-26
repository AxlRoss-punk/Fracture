<# CR F5-08.b: sintéticas G2/G5 y relectura acotada de i_G; no ejecuta Unity ni Players. #>
[CmdletBinding()]
param([string]$OutputDirectory,[string]$EvidenceRoot='D:/RV/Fracture/QA_Salida/F5-08b/i_G',[switch]$SyntheticOnly)
$ErrorActionPreference='Stop'
if(!$OutputDirectory -or (Test-Path -LiteralPath $OutputDirectory)){throw 'Se requiere salida nueva'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$n2ToolRoot=$PSScriptRoot
foreach($name in 'N2Qa.Common.ps1','N2Qa.Cases.ps1'){
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot $name))))
}
$script:crCount=0
function Assert-Cr([bool]$Passed,[string]$Message){
    if(!$Passed){throw "FALLA CR: $Message"};$script:crCount++;Write-Output "PASA CR: $Message"
}
function Copy-Cr($Value){$Value | ConvertTo-Json -Depth 12 | ConvertFrom-Json}
$ctx=[pscustomobject]@{case='G';variant='CR-sintetica';folder=$out;processes=@{}}
$base=[pscustomobject]@{time=2;guardian=[pscustomobject]@{
    ai='Neutralized';support=$true;kinematic=$false;gravity=$true;mass=80;
    colliderCenter=[pscustomobject]@{x=9;y=.45;z=44};velocity=[pscustomobject]@{x=.09;y=0;z=0}};
    sentinels=@([pscustomobject]@{catalog=2;kinematic=$false;gravity=$true;mass=60;
        velocity=[pscustomobject]@{x=0;y=.0974160134792328;z=0}})}
foreach($scenario in 'arranque','limite-inferior','limite-superior','fuera-inferior','fuera-superior',
    'velocidad-cero','velocidad-negativa','sin-gravedad-S2','sin-gravedad-G','masa-S2','masa-G','sin-muestra','cinematico'){
    $s=Copy-Cr $base;$g=Copy-Cr $base;$ratio=.75
    switch($scenario){
        limite-inferior {$ratio=.62}
        limite-superior {$ratio=.88}
        fuera-inferior {$ratio=.619}
        fuera-superior {$ratio=.881}
        velocidad-cero {$s.sentinels[0].velocity.y=0}
        velocidad-negativa {$s.sentinels[0].velocity.y=-.1}
        sin-gravedad-S2 {$s.sentinels[0].gravity=$false}
        sin-gravedad-G {$g.guardian.gravity=$false}
        masa-S2 {$s.sentinels[0].mass=80}
        masa-G {$g.guardian.mass=60}
        cinematico {$g.guardian.kinematic=$true}
    }
    $g.guardian.velocity.y=$s.sentinels[0].velocity.y*$ratio
    $rows=if($scenario -eq 'sin-muestra'){@()}else{@($g)}
    $first=$script:N2Checks.Count
    try{Guardian-MassN2 $ctx @($s) $rows Gravity}catch{}
    $expected=if($scenario -in 'arranque','limite-inferior','limite-superior'){'PASA'}
        elseif($scenario -in 'sin-muestra','cinematico'){'SIN EVIDENCIA'}else{'FALLA'}
    Assert-Cr ($script:N2Checks[$first].resultado -eq $expected) "G2 $scenario conserva proporcion, ascenso, gravedad y masas"
}
foreach($scenario in 'deslizamiento','sin-apoyo','en-vuelo','vivo','desplazamiento','sin-ventana','ausente'){
    $before=Copy-Cr $base;$after=Copy-Cr $base;$after.time=2.26;$after.guardian.colliderCenter.x+=.09*.26
    switch($scenario){
        sin-apoyo {$after.guardian.support=$false}
        en-vuelo {$after.guardian.velocity.y=-.2}
        vivo {$after.guardian.ai='Chase'}
        desplazamiento {$after.guardian.colliderCenter.x+=.1}
        sin-ventana {$after.time=2.1}
        ausente {$before=$null}
    }
    Assert-Cr ((Guardian-RemainsStableN2 $before $after) -eq ($scenario -eq 'deslizamiento')) "G5 estabilidad/$scenario no exige inmovilidad ni admite vuelo"
}
foreach($eyeY in 1.58,1.65){foreach($centerY in .4468,.45){
    $center=[pscustomobject]@{x=9.3;y=$centerY;z=44.5}
    $eye=[pscustomobject]@{x=9.3;y=$eyeY;z=50.5}
    $target=Guardian-RayTargetN2 $eye $center
    $crossY=[math]::Max($centerY,.8);$t=($crossY-$eyeY)/($target.y-$eyeY)
    $cross=[pscustomobject]@{x=$eye.x+($target.x-$eye.x)*$t;y=$crossY;z=$eye.z+($target.z-$eye.z)*$t}
    Assert-Cr ($t -gt 0 -and $t -lt 1 -and [math]::Abs($cross.z-$center.z) -lt .0001 -and
        $target.y -eq .5 -and $target.z -lt $center.z -and (Distance-N2 $eye $target) -lt 10) "G5 alineacion ojo=$eyeY centro=$centerY cruza candidato superior dentro de alcance"
}}
# Regresión del captor G5: geometría real de j_G y obstáculos a ambos lados.
$feet=[pscustomobject]@{x=9.521484375;y=.08;z=42.7939453125}
$center=[pscustomobject]@{x=9.462997436523438;y=.45;z=44.80099105834961}
$box=[pscustomobject]@{x=9.516928672790528;y=.5;z=39.11514663696289}
foreach($scenario in 'j_G','M1-junto-al-jugador','lateral-ocupado','ambos-ocupados','sin-M1','sin-G','NaN','infinito','sin-eje','reflejado'){
    $f=Copy-Cr $feet;$g=Copy-Cr $center;$b=Copy-Cr $box
    switch($scenario){
        M1-junto-al-jugador {$b.z=42.46}
        lateral-ocupado {$b.x=$f.x-2;$b.z=$f.z}
        ambos-ocupados {$b.x=$f.x-2;$b.z=$f.z;$g.x=$f.x+2;$g.z=$f.z}
        sin-M1 {$b=$null}
        sin-G {$g=$null}
        NaN {$g.x=[double]::NaN}
        infinito {$b.z=[double]::PositiveInfinity}
        sin-eje {$b.PSObject.Properties.Remove('z')}
        reflejado {$f.x=-$f.x;$g.x=-$g.x;$b.x=-$b.x}
    }
    $pose=Guardian-CaptorPoseN2 $f $g $b
    if($scenario -in 'ambos-ocupados','sin-M1','sin-G','NaN','infinito','sin-eje'){
        Assert-Cr ($null -eq $pose) "G5 captor/$scenario rechaza preparacion sin espacio o sin geometria"
    }else{
        $expectedSide=if($scenario -in 'lateral-ocupado','reflejado'){1}else{-1}
        $yaw=if($expectedSide -eq -1){90}else{270}
        Assert-Cr ($pose -and $pose.x -eq $f.x+2*$expectedSide -and $pose.z -eq $f.z -and $pose.yaw -eq $yaw -and
            $pose.guardianDistance -ge 2 -and $pose.boxDistance -ge 1.5) "G5 captor/$scenario elige lado libre y mira al jugador sin solapar G/M1"
    }
}
$saved=@{}
foreach($name in 'Ready-N2','Prepare-N2','Send-N2'){$saved[$name]=(Get-Item "Function:$name").ScriptBlock}
function Ready-N2($Context,[string]$Role){
    $script:crCalls.Add("pose/$Role")
    [pscustomobject]@{eye=[pscustomobject]@{x=9.3;y=1.58;z=50.5};guardian=$script:crBody;localPlayer=2}
}
function Prepare-N2($Context,[string]$Fixture,[string]$Target,$Position){
    $script:crCalls.Add("preparar/$Target");$script:crTarget=$Position
}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    $script:crCalls.Add("$Role/$($Command.action)/$($Command.ability)/$($Command.player)")
    [pscustomobject]@{preflight=[pscustomobject]@{ok=($script:crScenario -ne 'rechazo');
        crossesGuardian=($script:crScenario -ne 'sin-cruce');reason='Accepted'}}
}
try{
    foreach($role in 'Offline','Host','Cliente'){foreach($ability in 'Magnetism','Push'){
        $ctx.processes=if($role -eq 'Offline'){@{}}else{@{Host=$true}}
        foreach($scenario in 'valido','sin-cruce','rechazo'){
            $script:crScenario=$scenario;$script:crCalls=New-Object 'Collections.Generic.List[string]'
            $script:crBody=Copy-Cr $base.guardian
            $first=$script:N2Checks.Count;$failed=$false
            try{Guardian-RemainsRayN2 $ctx $role $ability}catch{$failed=$true}
            $a=if($role -eq 'Offline'){'Offline'}else{'Host'}
            Assert-Cr (($script:crCalls -join '|') -eq "pose/$role|pose/$a|preparar/M1|$a/probe/$ability/2") "G5 $role/$ability/$scenario prepara desde pose local y consulta autoridad"
            $expected=if($scenario -eq 'sin-cruce'){'SIN EVIDENCIA'}elseif($scenario -eq 'rechazo'){'FALLA'}else{'PASA'}
            Assert-Cr ($script:N2Checks[$first].resultado -eq $expected -and $failed -eq ($scenario -ne 'valido')) "G5 $role/$ability/$scenario exige cruce y aceptacion reales"
        }
    }}
}finally{foreach($name in $saved.Keys){Set-Item "Function:$name" $saved[$name]}}
# Recorrido completo: el deslizamiento no bloquea la espera y un probe fallido impide disparar.
$saved=@{}
foreach($name in 'Ready-N2','Prepare-N2','Send-N2','Wait-N2','Move-N2','Charge-N2','Remove-N2','Shot-N2','Guardian-RowsN2','Converge-GuardianN2'){
    $saved[$name]=(Get-Item "Function:$name").ScriptBlock
}
function Ready-N2($Context,[string]$Role){
    [pscustomobject]@{tick=200;localPlayer=2;guardian=$script:crBody;actors=@([pscustomobject]@{player=2;lifeGeneration=1});
        bodies=@([pscustomobject]@{catalog=1;position=$script:crBox});
        feet=$script:crFeet;eye=[pscustomobject]@{x=$script:crFeet.x;y=1.58;z=$script:crFeet.z}}
}
function Prepare-N2($Context,[string]$Fixture,[string]$Target,$Position,$Yaw){
    $script:crCalls.Add("preparar/$Target")
    if($Target -eq 'S1'){$script:crCaptor=[pscustomobject]@{x=$Position[0];y=$Position[1];z=$Position[2];yaw=$Yaw}}
}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds){
    $script:crWait++
    if($script:crWait -eq 1){
        $script:crCalls.Add('esperar-estabilidad')
        foreach($time in 2,2.12,2.26){
            $s=Copy-Cr $base;$s.guardian=Copy-Cr $script:crBody
            $s.time=$time;$s.guardian.colliderCenter.x+=.09*($time-2)
            if(&$Until $s){return $s}
        }
    }else{
        $s=[pscustomobject]@{actors=@([pscustomobject]@{player=2;downed=$false;lifeGeneration=2})}
        if(&$Until $s){return $s}
    }
    throw 'SIN EVIDENCIA: espera sintetica no satisfecha'
}
function Move-N2($Context,[string]$Role,$Points){
    $script:crFeet=[pscustomobject]@{x=$Points[-1][0];y=0;z=$Points[-1][1]}
    if($script:crScenario -eq 'bloqueado'){
        # Jugador desplazado lateralmente: un lado toca G y el otro M1.
        $script:crFeet.x=$script:crBody.colliderCenter.x+2;$script:crFeet.z=$script:crBody.colliderCenter.z
        $script:crBox=[pscustomobject]@{x=$script:crFeet.x+2;y=.5;z=$script:crFeet.z}
    }
    $script:crCalls.Add('mover')
}
function Send-N2($Context,[string]$Role,[hashtable]$Command){
    if($Command.fixture -eq 'sentinel-unpark'){$script:crCalls.Add('liberar/S1')}
    if($Command.action -eq 'probe'){
        [pscustomobject]@{preflight=[pscustomobject]@{ok=($script:crScenario -ne 'rechazo');
            crossesGuardian=($script:crScenario -ne 'sin-cruce');reason='Accepted'}}
    }
}
function Charge-N2($Context,[string]$Role,[string]$Target,[int]$Sign){$script:crCalls.Add('cargar')}
function Remove-N2($Context,[string]$Role,[string]$Target){$script:crCalls.Add('retirar')}
function Shot-N2($Context,[string]$Role,[string]$Target,[string]$Ability){
    $script:crCalls.Add('empujar');[pscustomobject]@{start=300}
}
function Guardian-RowsN2($Context,[uint64]$From){
    [pscustomobject]@{guardian=$script:crBody;actors=@([pscustomobject]@{player=2;downed=$true})}
    [pscustomobject]@{guardian=$script:crBody;actors=@([pscustomobject]@{player=2;downed=$false})}
}
function Converge-GuardianN2($Context,[uint64]$After){$script:crCalls.Add('converger')}
try{
    foreach($role in 'Offline','Host','Cliente'){foreach($scenario in 'valido','sin-cruce','rechazo','bloqueado','sin-M1'){
        $ctx.processes=if($role -eq 'Offline'){@{}}else{@{Host=$true}}
        $script:crBody=Copy-Cr $base.guardian
        $script:crBody | Add-Member layer 11;$script:crBody | Add-Member neutralizedLayers $true
        $script:crScenario=$scenario;$script:crWait=0;$script:crCalls=New-Object 'Collections.Generic.List[string]'
        $script:crBox=if($scenario -eq 'sin-M1'){$null}else{[pscustomobject]@{x=9;y=.5;z=39}}
        $script:crCaptor=$null
        $script:crFeet=[pscustomobject]@{x=5;y=0;z=40};$failed=$false;$failure=''
        try{Test-GuardianRemainsN2 $ctx $role ([pscustomobject]@{tick=111})}catch{$failed=$true;$failure=$_.Exception.Message}
        Assert-Cr ($script:crCalls[0] -eq 'preparar/Caja_06' -and $script:crCalls[1] -eq 'esperar-estabilidad') "G5 $role/$scenario retira impactor antes de esperar geometria estable"
        Assert-Cr ($failed -eq ($scenario -ne 'valido') -and
            ('cargar' -in $script:crCalls) -eq ($scenario -notin 'sin-cruce','rechazo') -and
            ('empujar' -in $script:crCalls) -eq ($scenario -notin 'sin-cruce','rechazo')) "G5 $role/$scenario solo dispara tras prueba de cruce aceptada; $failure"
        if($scenario -eq 'valido'){
            Assert-Cr ($script:crFeet.z -lt $script:crBody.colliderCenter.z-.6 -and
                $script:crCalls[-1] -eq 'converger') "G5 $role atraviesa hacia el sur y conserva derribo, reaparicion y convergencia"
            Assert-Cr ($script:crCaptor.x -eq $script:crFeet.x-2 -and $script:crCaptor.z -eq $script:crFeet.z -and
                $script:crCaptor.yaw -eq 90 -and 'liberar/S1' -in $script:crCalls) "G5 $role prepara S1 en lateral libre con rumbo al jugador"
        }else{
            Assert-Cr ($null -eq $script:crCaptor -and 'liberar/S1' -notin $script:crCalls -and $script:crWait -eq 1) "G5 $role/$scenario corta antes de liberar S1 y esperar reaparicion"
        }
    }}
}finally{foreach($name in $saved.Keys){Set-Item "Function:$name" $saved[$name]}}
# Relectura: solo variantes G2-gravedad/G3-impacto-G5 autorizadas. No acredita el G5 corregido.
$replay=New-Object 'Collections.Generic.List[object]'
if(!$SyntheticOnly){
foreach($role in 'Offline','Host','Cliente'){
    $a=if($role -eq 'Offline'){'Offline'}else{'Host'}
    $ctx.folder=Join-Path $EvidenceRoot "G-$role-G2-gravedad";$ctx.variant="CR-relectura-$role"
    $shots=@(Rows-N2 $ctx $role done | Where-Object {$_.action -eq 'shot' -and $_.target -in 'S2','G'})
    $sr=@();$gr=@()
    foreach($shot in $shots){
        $rows=@(Rows-N2 $ctx $a tick -FromTick $shot.start | Where-Object {$_.ready -and $_.tick -le $shot.start+[math]::Ceiling(.12/$_.dt)})
        if($shot.target -eq 'S2'){$sr=$rows}else{$gr=$rows}
    }
    $first=$script:N2Checks.Count;Guardian-MassN2 $ctx $sr $gr Gravity
    Assert-Cr ($script:N2Checks[$first].resultado -eq 'PASA') "G2 $role relectura real PASA sin cambiar proporcion"
    $replay.Add($script:N2Checks[$first])
    $ctx.folder=Join-Path $EvidenceRoot "G-$role-G3-impacto-G5"
    $causes=@(Rows-N2 $ctx $a neutralized | Where-Object {$_.detail -match 'cause=Impact;.*sentinel=1002$'})
    Assert-Cr ($causes.Count -eq 1 -and $causes[0].impactor -eq $causes[0].guardianBox.entity) "G3 $role neutralizado por Caja_06 antes de G5"
    $replay.Add([pscustomobject]@{variante=$role;tick=$causes[0].tick;impactor=$causes[0].impactor;causa=$causes[0].detail})
    $history=@(Rows-N2 $ctx $a tick -FromTick $causes[0].tick)
    $last=$history[-1];$prior=@($history | Where-Object {$last.time-$_.time -ge .24}) | Select-Object -Last 1
    Assert-Cr (Guardian-RemainsStableN2 $prior $last) "G5 $role geometria final real satisface estabilidad aunque pueda deslizar"
}
}
$replay | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $out 'relectura.json') -Encoding UTF8
@{tipo=$(if($SyntheticOnly){'CR-solo-sintetico'}else{'CR-sintetico-y-relectura'});pruebas=$script:crCount;resultado='PASA';nota='No acredita G5 corregido ni ejecucion Unity'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'pruebas-puras.json') -Encoding UTF8
Write-Output "PASA CR: $script:crCount comprobaciones. No verificado en Unity."
