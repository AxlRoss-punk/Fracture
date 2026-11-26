# Todas las afirmaciones se apoyan en estados medidos y/o resoluciones autoritativas.
function Authority-N2($Context) {if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}}

# F5-08.b: partidas nuevas por variante; ninguna preparación libera, adhiere, neutraliza o revive G.
function Guardian-RowsN2($Context,[uint64]$From=0) {
    @(Rows-N2 $Context (Authority-N2 $Context) tick -FromTick $From | Where-Object {$_.ready -and (Body-N2 $_ G)})
}
function Guardian-InactiveN2($Context,$Before,[int]$Player,[int]$Life) {
    # Excluir el tick ya emitido antes del Warp: las preparaciones no reescriben el JSONL.
    $rows=@(Guardian-RowsN2 $Context ($Before.tick+1))
    $bad=@($rows | Where-Object {$_.guardian.encounterActive -or $_.guardian.canCatchLocal -or $_.guardian.ai -eq 'Chase' -or
        (Distance-N2 $_.guardian.position $Before.guardian.position) -gt .05 -or
        @($_.actors | Where-Object {$_.player -eq $Player -and ($_.downed -or $_.lifeGeneration -ne $Life)}).Count -or
        @($_.actors | Where-Object player -eq $Player).Count -ne 1})
    Check-N2 $Context 'G1-inactivo-sin-persecucion-ni-captura' ($rows.Count -gt 0 -and $rows[-1].time-$rows[0].time -ge 1) (!$bad.Count) `
        "ARTIFICIAL: pose cercana;solo ticks posteriores a preparacion=$($Before.tick);quietud/vida/captura;filasInvalidas=$($bad.Count)"
}
function Guardian-RayTargetN2($Eye,$Center) {
    # Tumbado, el centro está a ~.45 y queda por debajo del centro de M1 (.5).
    # Apuntar a la parte superior (.8) es solo una preparación candidata: el probe
    # debe demostrar la intersección con el collider real, sin máscara, antes de cada tiro.
    $crossY=[math]::Max([double]$Center.y,.8)
    if($Eye.y -le $crossY){throw 'SIN EVIDENCIA: restos fuera del segmento ojo/suelo'}
    $scale=($Eye.y-.5)/($Eye.y-$crossY)
    if($scale -le 1 -or [double]::IsNaN($scale) -or [double]::IsInfinity($scale)){
        throw 'SIN EVIDENCIA: no hay prolongacion del rayo ojo/restos sobre el suelo'
    }
    [pscustomobject]@{x=$Eye.x+($Center.x-$Eye.x)*$scale;y=.5;z=$Eye.z+($Center.z-$Eye.z)*$scale}
}
function Isolate-SentinelN2($Context,[string]$Target) {
    $s=Send-N2 $Context (Authority-N2 $Context) @{action='prepare';fixture='sentinel-park';target=$Target;
        position=@{x=$(if($Target -eq 'S1'){-9}else{-6});y=0;z=54};yaw=0}
    $b=Body-N2 $s $Target
    Check-N2 $Context "ARTIFICIAL-$Target-aislado" ($null -ne $b -and $null -ne $b.PSObject.Properties['qaIsolated']) `
        ($null -ne $b -and $b.PSObject.Properties['qaIsolated'] -and ($b.qaIsolated -or $b.ai -eq 'Neutralized')) `
        'Pose mantenida del actor auxiliar vivo;si ya esta neutralizado se omite sin revivirlo;no acredita su IA'
}
function Guardian-StageN2($Context,[string]$Target='G') {
    $s=Wait-N2 $Context (Authority-N2 $Context) {param($s)
        $b=Body-N2 $s $Target;$b -and ($b.ai -eq 'Neutralized' -or ($b.nav -and !$b.adhered))} 18
    Check-N2 $Context "preparacion-$Target-vivo" $true ((Body-N2 $s $Target).ai -ne 'Neutralized') 'No se revive al actor para repetir la muestra'
    # Al sur del tabique (z~38): desde C1 no se puede disparar al antiguo puesto z39.
    Prepare-N2 $Context sentinel $Target @(-3.5,0,36) -Yaw 0
}
function Guardian-MassN2($Context,$Standard,$Guardian,[string]$Ability) {
    $sv=@($Standard | Where-Object {$_ -and !(Body-N2 $_ S2).kinematic})
    $gv=@($Guardian | Where-Object {$_ -and !$_.guardian.kinematic})
    $observed=$sv.Count -gt 0 -and $gv.Count -gt 0
    $vs=0.0;$vg=0.0
    if($observed){
        if($Ability -eq 'Push'){
            $s=(Body-N2 $sv[0] S2).velocity;$g=$gv[0].guardian.velocity
            $vs=[math]::Sqrt($s.x*$s.x+$s.z*$s.z);$vg=[math]::Sqrt($g.x*$g.x+$g.z*$g.z)
            $valid=[math]::Abs($vs-1.3333) -le .22 -and [math]::Abs($vg-1) -le .18
        }else{
            $vs=($sv | ForEach-Object {(Body-N2 $_ S2).velocity.y} | Measure-Object -Maximum).Maximum
            $vg=($gv | ForEach-Object {$_.guardian.velocity.y} | Measure-Object -Maximum).Maximum
            # R2 compara la respuesta relativa durante el ascenso, que aún acelera
            # en esta ventana. Los máximos teóricos no son una precondición de R2.
            $valid=@($sv | Where-Object {(Body-N2 $_ S2).gravity}).Count -gt 0 -and
                @($gv | Where-Object {$_.guardian.gravity}).Count -gt 0
        }
        $valid=$valid -and $vg -gt 0 -and $vs -gt 0 -and $vg/$vs -ge .62 -and $vg/$vs -le .88 -and
            [math]::Abs((Body-N2 $sv[0] S2).mass-60) -lt .01 -and [math]::Abs($gv[0].guardian.mass-80) -lt .01
    }else{$valid=$false}
    $ratio=if($vs -gt 0){$vg/$vs}else{'indefinida'}
    Check-N2 $Context "G2-masa-$Ability" $observed $valid "vS2=$vs;vG=$vg;proporcion=$ratio;esperada=[0.62,0.88];muestras=$($sv.Count)/$($gv.Count);impulso/ascenso real;ventana inicial de 0.12s"
}
function Guardian-RemainsStableN2($Before,$After) {
    if(!$Before -or !$After){return $false}
    $g=Body-N2 $After G;$b=Body-N2 $Before G
    # El cadáver puede deslizar despacio (Cliente i_G: .09 m/s) sin estar en vuelo.
    # Exigir apoyo y geometría estable durante .24 s, sin frenar ni recolocar los restos.
    $b -and $g -and $b.ai -eq 'Neutralized' -and $g.ai -eq 'Neutralized' -and
        $b.support -and $g.support -and [math]::Abs($g.velocity.y) -lt .05 -and
        $After.time-$Before.time -ge .24 -and (Distance-N2 $b.colliderCenter $g.colliderCenter) -lt .05
}
function Guardian-RemainsRayN2($Context,[string]$Role,[string]$Ability) {
    $a=Authority-N2 $Context
    $local=Ready-N2 $Context $Role;$current=Ready-N2 $Context $a
    $target=Guardian-RayTargetN2 $local.eye $current.guardian.colliderCenter
    Prepare-N2 $Context body M1 @($target.x,$target.y,$target.z)
    $query=Send-N2 $Context $a @{action='probe';fixture='shot';ability=$Ability;target='M1';player=$local.localPlayer}
    Check-N2 $Context "G5-rayo-$Ability-cruza-cadaver" $query.preflight.crossesGuardian $query.preflight.ok `
        "rayo real consultado antes de disparar;target=M1;motivo=$($query.preflight.reason);geometria del cadaver intersectada sin mascara"
}
function Guardian-DurationN2($Context,$Rows) {
    $on=@($Rows | Where-Object {$_.guardian.adhered}) | Select-Object -First 1
    if(!$on){Check-N2 $Context 'G4-duracion-4s' $false $false 'No se observo adhesion';return}
    $off=@($Rows | Where-Object {$_.tick -ge $on.guardian.expires -and !$_.guardian.adhered}) | Select-Object -First 1
    $offTick=if($off){$off.tick}else{'ausente'}
    $drift=0.0;foreach($r in @($Rows | Where-Object {$_.guardian.adhered})){$drift=[math]::Max($drift,(Distance-N2 $r.guardian.position $on.guardian.position))}
    Check-N2 $Context 'G4-duracion-4s' ($null -ne $off) ($null -ne $off -and
        [math]::Abs(($on.guardian.expires-$on.tick)*$on.dt-4) -le $on.dt*2 -and $off.tick -eq $on.guardian.expires -and
        $off.guardian.sign -eq 0 -and $off.positive -eq 0 -and $drift -lt .02) "inicio=$($on.tick);vence=$($on.guardian.expires);liberacion=$offTick;deriva=$drift"
}
function Guardian-ImpactN2($Context,$Shot,$Adhesion=$null) {
    $a=Authority-N2 $Context
    $s=Wait-N2 $Context $a {param($s) $g=Body-N2 $s G;$g -and $g.ai -eq 'Neutralized'} 6
    $first=@(Guardian-RowsN2 $Context $Shot.start | Where-Object {$_.guardian.ai -eq 'Neutralized'}) | Select-Object -First 1
    Check-N2 $Context 'G3-muestra-neutralizada' ($null -ne $first -and $null -ne (Body-N2 $s Caja_06)) $true 'Requiere muestra de tick e identidad de Caja_06'
    $entity=$s.guardian.entity
    $box=$s.guardianBox.entity
    $causes=@(Rows-N2 $Context $a neutralized -FromTick ($Shot.start-1) | Where-Object {
        $_.detail -match 'cause=Impact;' -and $_.detail -match "sentinel=$entity`$" -and $_.impactor -eq $box -and $_.tick -le $first.tick})
    Check-N2 $Context 'G3-Caja06-impacto-real' ($null -ne $first -and $causes.Count -eq 1) `
        ($causes.Count -eq 1 -and $first.guardian.ai -eq 'Neutralized') "cause=Impact;impactor=Caja_06/$box;empujada por operador;tick=$($first.tick);entidad=$entity"
    if($Adhesion){
        $on=@(Guardian-RowsN2 $Context $Adhesion.start | Where-Object {$_.guardian.adhered}) | Select-Object -First 1
        $prior=@(Guardian-RowsN2 $Context $Shot.start | Where-Object {$_.tick -lt $first.tick}) | Select-Object -Last 1
        Check-N2 $Context 'G4-impacto-adherido-cancela-y-libera' ($null -ne $on -and $null -ne $prior -and $prior.guardian.adhered) `
            ($first.tick -lt $on.guardian.expires -and !$first.guardian.adhered -and $first.guardian.sign -eq 0 -and $first.positive -eq 0) `
            "impacto=$($first.tick);vence=$($on.guardian.expires);adheridoAntes=$($prior.guardian.adhered);plazas=$($first.positive)"
        Converge-GuardianN2 $Context $Adhesion.start {param($s) $s.guardian.adhered}
    }
    Converge-GuardianN2 $Context $first.tick {param($s) $s.guardian.ai -eq 'Neutralized'}
    $first
}
function Converge-GuardianN2($Context,[uint64]$After,[scriptblock]$Predicate={param($s) $true}) {
    # Reutilizar historia persistida por Converge-N2: también prueba adhesiones que ya vencieron al leerlas.
    Converge-N2 $Context $After $Predicate 15
}
function Test-GuardianN2($Context,[string]$Role,[string]$Part) {
    $a=Authority-N2 $Context;$initial=Ready-N2 $Context $a
    if(!(Body-N2 $initial G) -or !(Body-N2 $initial Caja_06)){
        Check-N2 $Context 'G-catalogo' $false $false 'Requiere Player compilado con arnes CO';return
    }
    Check-N2 $Context 'G-catalogo' $true `
        (!$initial.guardianParked -and $initial.guardian.entity -eq 1002 -and $initial.guardian.mass -eq 80 -and $initial.guardianBox.mass -eq 10) 'G y Caja_06 aparte;sin aparcamiento;build CO requerida'
    Isolate-SentinelN2 $Context S1
    Isolate-SentinelN2 $Context S2
    if($Part -eq 'G1'){
        $local=Ready-N2 $Context $Role;$pos=$local.feet
        Prepare-N2 $Context sentinel G @($pos.x,0,($pos.z+1.2)) -Yaw 180
        $before=Ready-N2 $Context $a
        $localPlayer=$local.localPlayer;$life=@($before.actors | Where-Object player -eq $localPlayer)[0].lifeGeneration
        $null=Pause-N2 $Context $Role 1
        Guardian-InactiveN2 $Context $before $localPlayer $life
        Prepare-N2 $Context sentinel G @(9,0,44) -Yaw 180
    }
    $peer=$Role
    if($Part -eq 'G4-cupo' -and $Role -ne 'Offline'){
        $peer=if($Role -eq 'Host'){'Cliente'}else{'Host'}
        # Llevar al compañero antes de N2-R1, con G aún inactivo por regla real del encuentro.
        Prepare-N2 $Context sentinel S1 @(-9,0,54) -Yaw 0
        Move-N2 $Context $peer @(@(0,6),@(0,16),@(0,20),@(-3,20),@(-3,23.4),@(-3,28),@(-1.4,29.6),@(-1.4,31.6),@(-5.5,32.5))
    }
    To-C1N2 $Context $Role
    $c1=Solve-C1N2 $Context $Role
    $released=Wait-N2 $Context $a {param($s) $g=Body-N2 $s G;$g -and $g.encounterKnown -and $g.encounterActive} 3
    Check-N2 $Context 'G1-N2R1-libera' $released.gate $released.guardian.encounterActive "capturaC1=$($c1.tick);liberado=$($released.tick)"
    if($Part -eq 'G1'){
        # Alejarlo del puesto mientras se verifica la persistencia del encuentro (pose artificial registrada).
        Prepare-N2 $Context sentinel G @(9,0,50) -Yaw 0
        $r=Remove-N2 $Context $Role M4;$null=Pause-N2 $Context $Role .7
        $rows=@(Guardian-RowsN2 $Context $r.end)
        Check-N2 $Context 'G1-retirar-no-reinicia' ($rows.Count -gt 0 -and @($rows | Where-Object {!$_.gate}).Count -gt 0) `
            (@($rows | Where-Object {!$_.guardian.encounterActive}).Count -eq 0) "retirada=$($r.start);muestras=$($rows.Count)"
        Prepare-N2 $Context sentinel G @(-3.5,0,36) -Yaw 180
        $chase=Wait-N2 $Context $a {param($s) $g=Body-N2 $s G;$g -and $g.ai -eq 'Chase'} 4
        Check-N2 $Context 'G1-persigue-tras-retirar' $true $chase.guardian.encounterActive 'Pose artificial visible desde el puesto;persecucion decidida por IA normal'
        Converge-GuardianN2 $Context $r.end;return
    }
    if($Part -like 'G2-*'){
        $ability=if($Part -eq 'G2-empuje'){'Push'}else{'Gravity'}
        # Ensayos desde la misma pose, con actores frescos, sin colisiones con cajas ni cambio de fuerza.
        Prepare-N2 $Context sentinel G @(9,0,50) -Yaw 0
        $null=Send-N2 $Context $a @{action='prepare';fixture='sentinel-unpark';target='S2'}
        Guardian-StageN2 $Context S2
        $s2=Shot-N2 $Context $Role S2 $ability
        $null=Pause-N2 $Context $Role 6
        $null=Wait-N2 $Context $a {param($s) (Body-N2 $s S2).nav} 18
        Isolate-SentinelN2 $Context S2
        Guardian-StageN2 $Context G
        $g=Shot-N2 $Context $Role G $ability
        $sr=@(Rows-N2 $Context $a tick -FromTick $s2.start | Where-Object {$_.ready -and $_.tick -le $s2.start+[math]::Ceiling(.12/$_.dt)})
        $gr=@(Guardian-RowsN2 $Context $g.start | Where-Object {$_.tick -le $g.start+[math]::Ceiling(.12/$_.dt)})
        Guardian-MassN2 $Context $sr $gr $ability;Converge-GuardianN2 $Context $g.end;return
    }
    if($Part -eq 'G3-directo'){
        $start=$released.tick
        foreach($attempt in 1..3){
            Guardian-StageN2 $Context
            $p=Shot-N2 $Context $Role G Push
            $null=Pause-N2 $Context $Role 6
            $rows=@(Guardian-RowsN2 $Context $p.start)
            Check-N2 $Context "G3-empuje-directo-$attempt-no-neutraliza" ($rows.Count -gt 0) `
                (@($rows | Where-Object {$_.guardian.ai -eq 'Neutralized'}).Count -eq 0) "cita=$($p.start);observacion6s;sin daño directo"
        }
        Converge-GuardianN2 $Context $start;return
    }
    if($Part -in 'G3-impacto-G5','G4-impacto'){
        Prepare-N2 $Context sentinel S1 @(-9,0,54) -Yaw 0
        Prepare-N2 $Context sentinel G @(9,0,54) -Yaw 0
        # Operador/caja/G alineados con el tramo diagonal de navegación (9,44)->(8,43).
        # Reduce el error lateral del proxy interpolado, sin detener ni modificar la IA.
        Move-N2 $Context $Role @(@(-3.5,36),@(0,40),@(5,40))
        Prepare-N2 $Context body Caja_06 @(7,.5,42)
        Prepare-N2 $Context sentinel G @(9,0,44) -Yaw 0
        $adh=$null;if($Part -eq 'G4-impacto'){$adh=Charge-N2 $Context $Role G 1}
        $p=Shot-N2 $Context $Role Caja_06 Push
        $dead=Guardian-ImpactN2 $Context $p $adh
        if($Part -eq 'G3-impacto-G5'){Test-GuardianRemainsN2 $Context $Role $dead}
        return
    }
    Guardian-StageN2 $Context
    if($Part -eq 'G4-cupo'){
        Prepare-N2 $Context body M1 @(-1,.5,35);Prepare-N2 $Context body M2 @(-6,.5,35)
        $null=Charge-N2 $Context $peer M1 1;$null=Charge-N2 $Context $peer M2 1
        Guardian-StageN2 $Context
        $rejected=Charge-N2 $Context $Role G 1 ChargeLimit
        Check-N2 $Context 'G4-equipo-cajas-rechazan-guardian' $true (!$rejected.guardian.adhered -and $rejected.positive -eq 2) 'Cargas del compañero comparten cupo con G'
        $null=Remove-N2 $Context $peer M2
        Guardian-StageN2 $Context
        $adh=Charge-N2 $Context $Role G 1
        $blocked=Charge-N2 $Context $peer M2 1 ChargeLimit
        $on=TickRow-N2 $Context $a $blocked.end
        Check-N2 $Context 'G4-guardian-ocupa-cupo-equipo' ($on.guardian.adhered -and $blocked.end -lt $on.guardian.expires) `
            ($on.positive -eq 2 -and (Body-N2 $on M2).sign -eq 0) "G adherido bloquea caja del compañero;tick=$($on.tick)"
        Converge-GuardianN2 $Context $adh.start {param($s) $s.guardian.adhered};return
    }
    $adh=Charge-N2 $Context $Role G 1
    $on=@(Guardian-RowsN2 $Context $adh.start | Where-Object {$_.guardian.adhered}) | Select-Object -First 1
    Check-N2 $Context 'G4-adherido' ($null -ne $on) ($null -ne $on -and $on.positive -eq 1) 'Carga real;4s/inmunidad2s;comparte cupo'
    if($Part -eq 'G4-tiempo'){
        $null=Pause-N2 $Context $Role 4.4
        Guardian-DurationN2 $Context (Guardian-RowsN2 $Context $adh.start)
    }elseif($Part -eq 'G4-empuje'){
        $p=Shot-N2 $Context $Role G Push
        $off=@(Guardian-RowsN2 $Context $p.start | Where-Object {!$_.guardian.adhered}) | Select-Object -First 1
        if(!$off){Check-N2 $Context 'G4-empuje-termina-antes-de-vencer' $false $false 'No se observo liberacion tras el empuje'}
        Check-N2 $Context 'G4-empuje-termina-antes-de-vencer' ($null -ne $off -and $p.start -lt $on.guardian.expires) `
            ($off.tick -lt $on.guardian.expires -and $off.positive -eq 0 -and $off.guardian.sign -eq 0) "empuje=$($p.start);liberacion=$($off.tick);vence=$($on.guardian.expires)"
    }elseif($Part -eq 'G4-inmunidad'){
        $r=Remove-N2 $Context $Role G
        $early=Charge-N2 $Context $Role G 1 AdhesionImmune
        $off=@(Guardian-RowsN2 $Context $r.start | Where-Object {!$_.guardian.adhered}) | Select-Object -First 1
        if(!$off){Check-N2 $Context 'G4-inmunidad-2s-rechaza' $false $false 'No se observo liberacion tras la retirada'}
        $until=$off.guardian.immuneUntil
        Check-N2 $Context 'G4-inmunidad-2s-rechaza' ($early.start -lt $until) `
            ([math]::Abs(($until-$off.tick)*$off.dt-2) -le 2*$off.dt -and !$early.guardian.adhered) "liberacion=$($off.tick);inmuneHasta=$until;intento=$($early.start)"
        $current=Ready-N2 $Context $Role
        $late=Charge-N2 $Context $Role G 1 -Tick ([math]::Max($until+2,[math]::Max($current.tick,$current.inputTick)+32))
        $again=@(Guardian-RowsN2 $Context $late.start | Where-Object {$_.guardian.adhered}) | Select-Object -First 1
        Check-N2 $Context 'G4-inmunidad-vence-permite' ($null -ne $again) ($late.start -ge $until -and $again.guardian.adhered) "intento=$($late.start);inmuneHasta=$until"
    }
    Converge-GuardianN2 $Context $adh.start {param($s) $s.guardian.adhered}
}
function Guardian-CaptorPoseN2($Feet,$Center,$Box) {
    # Solo preparación G5: distancia horizontal conservadora al cadáver tumbado y a M1.
    # Preferir el lateral hacia el centro de la sala; nunca volver a pies.z+2 (dentro de G).
    foreach($point in @($Feet,$Center,$Box)){
        if(!$point){return $null}
        foreach($axis in 'x','z'){
            if(!$point.PSObject.Properties[$axis] -or $null -eq $point.$axis -or
                [double]::IsNaN($point.$axis) -or [double]::IsInfinity($point.$axis)){return $null}
        }
    }
    $first=if($Feet.x -ge 0){-1}else{1}
    foreach($side in $first,(-$first)){
        $x=$Feet.x+2*$side;$z=$Feet.z
        $dg=[math]::Sqrt([math]::Pow($x-$Center.x,2)+[math]::Pow($z-$Center.z,2))
        $dm=[math]::Sqrt([math]::Pow($x-$Box.x,2)+[math]::Pow($z-$Box.z,2))
        if($dg -ge 2 -and $dm -ge 1.5){
            # Unity: +x = yaw 90; -x = yaw 270. Mira al jugador, a dos metros.
            return [pscustomobject]@{x=$x;y=0;z=$z;yaw=$(if($side -lt 0){90}else{270});guardianDistance=$dg;boxDistance=$dm}
        }
    }
    $null
}
function Test-GuardianRemainsN2($Context,[string]$Role,$Dead) {
    $a=Authority-N2 $Context
    # Retirar el impactor antes de esperar estabilidad: puede seguir empujando al cadáver.
    Prepare-N2 $Context body Caja_06 @(-9,.5,50)
    $window=@{sample=$null}
    $settled=Wait-N2 $Context $a {param($s)
        if(Guardian-RemainsStableN2 $window.sample $s){return $true}
        if(!$window.sample -or $s.time-$window.sample.time -ge .24){$window.sample=$s}
        $false
    } 8
    $g=$settled.guardian
    Check-N2 $Context 'G5-restos-capa11' $true ($g.layer -eq 11 -and $g.neutralizedLayers) "capa=$($g.layer);todosLosColliders=$($g.neutralizedLayers)"
    # Aproximar desde el norte: deja M1 al sur del cadáver y al norte del tabique z~38.
    # Seis metros separan la caja del cuerpo y mantienen el blanco dentro del alcance.
    Move-N2 $Context $Role (,@($g.colliderCenter.x,($g.colliderCenter.z+6)))
    Guardian-RemainsRayN2 $Context $Role Magnetism
    $null=Charge-N2 $Context $Role M1 1
    $null=Remove-N2 $Context $Role M1
    # Recalcular después de cargar/retirar, por si los restos continúan deslizándose.
    Guardian-RemainsRayN2 $Context $Role Push
    $ray=Shot-N2 $Context $Role M1 Push
    Check-N2 $Context 'G5-rayos-atraviesan-restos' ($ray.start -gt $Dead.tick) $true 'Push y Magnetism aceptados sobre caja detrás del cadáver (no se modifica capa ni collider)'
    $current=Ready-N2 $Context $a;$center=$current.guardian.colliderCenter
    Move-N2 $Context $Role (,@($center.x,($center.z-2)))
    $walk=Ready-N2 $Context $Role
    Check-N2 $Context 'G5-jugador-atraviesa-restos' $true ($walk.feet.z -lt $center.z-.6) "pies=$($walk.feet | ConvertTo-Json -Compress);centroCadaver=$($center | ConvertTo-Json -Compress);recorrido=norte-sur"
    $before=Ready-N2 $Context $a;$player=$walk.localPlayer
    $life=@($before.actors | Where-Object player -eq $player)[0].lifeGeneration
    # Releer la geometría en autoridad después del paseo/empuje; M1 puede haberse desplazado.
    # Validar antes de liberar/colocar S1: sin lado libre no se fabrica evidencia de reaparición.
    $pose=Guardian-CaptorPoseN2 $walk.feet $before.guardian.colliderCenter (Body-N2 $before M1).position
    Check-N2 $Context 'ARTIFICIAL-G5-captor-sin-solape' ($null -ne $pose) ($null -ne $pose) `
        "precondicion;pose=$($pose | ConvertTo-Json -Compress);centroCadaver=$($before.guardian.colliderCenter | ConvertTo-Json -Compress);M1=$((Body-N2 $before M1).position | ConvertTo-Json -Compress);minimosHorizontales=G:2m,M1:1.5m;derribo/reaparicion por logica normal"
    $null=Send-N2 $Context $a @{action='prepare';fixture='sentinel-unpark';target='S1'}
    Prepare-N2 $Context sentinel S1 @($pose.x,$pose.y,$pose.z) -Yaw $pose.yaw
    $null=Wait-N2 $Context $a {param($s) @($s.actors | Where-Object {$_.player -eq $player -and !$_.downed -and $_.lifeGeneration -gt $life}).Count -eq 1} 20
    $rows=@(Guardian-RowsN2 $Context $before.tick)
    $down=@($rows | Where-Object {@($_.actors | Where-Object {$_.player -eq $player -and $_.downed}).Count})
    Check-N2 $Context 'G5-persiste-tras-derribo-reaparicion' ($down.Count -gt 0) `
        (@($rows | Where-Object {$_.guardian.ai -ne 'Neutralized' -or !$_.guardian.neutralizedLayers}).Count -eq 0) "derribosObservados=$($down.Count);generacionInicial=$life;guardianNeutralizadoDuranteTodoElFlujo"
    Converge-GuardianN2 $Context $Dead.tick
}
function Captured-N2($Context,[string]$Role,[string]$Target='M4',[uint64]$After=0) {
    $a=Authority-N2 $Context
    $s=Wait-N2 $Context $a {param($s) $b=Body-N2 $s $Target;$b.latched -and $s.latched -eq $b.id -and $s.gate} 9
    $from=if($Context.case -in 'S','G' -and $After -gt 0){$After-1}else{0}
    $rows=@(Rows-N2 $Context $a tick -FromTick $from | Where-Object {$_.ready -and $_.eventName -eq 'tick'})
    $capture=@($rows | Where-Object {$b=Body-N2 $_ $Target;$_.tick -ge $After -and $b.latched -and $_.latched -eq $b.id}) | Select-Object -First 1
    $before=@($rows | Where-Object tick -lt $capture.tick) | Select-Object -Last 1
    $b=Body-N2 $before $Target;$cb=Body-N2 $capture $Target
    # La carga y la captura pueden caer en el mismo tick: gravedad vigente en la muestra previa y signo - en la de captura;
    # la compuerta abierta ya la exige la espera de arriba (Claude).
    Check-N2 $Context "C1-$Target-gravedad-vigente" ($null -ne $before) ($b.gravity -and $b.gravityEnd -gt $before.time -and $cb.sign -eq -1 -and $capture.requiresGravity -and $s.gate) "signoCaptura=$($cb.sign);preTick=$($before.tick);captureTick=$($capture.tick);gravityEnd=$($b.gravityEnd);time=$($before.time);latched=$($capture.latched)"
    Converge-N2 $Context $capture.tick {param($c) $c.gate -and (Body-N2 $c $Target).latched}
    $s
}
function Solve-C1N2($Context,[string]$Role,[string]$Target='M4') {
    $null=Shot-N2 $Context $Role $Target Gravity
    $charged=Charge-N2 $Context $Role $Target -1
    Captured-N2 $Context $Role $Target $charged.start
}
function Test-E1N2($Context,[string]$Role,[switch]$Lateral) {
    To-C1N2 $Context $Role
    if($Lateral){Prepare-N2 $Context body M4 @(-3,1.15,33);$null=Solve-C1N2 $Context $Role M5;return}
    $charged=Charge-N2 $Context $Role M4 -1
    $null=Pause-N2 $Context $Role 8
    $rows=@(Rows-N2 $Context (Authority-N2 $Context) tick | Where-Object {$_.ready -and $_.eventName -eq 'tick' -and $_.tick -ge $charged.start})
    $bad=@($rows | Where-Object {$_.latched -ne 0 -or $_.gate -or (Body-N2 $_ M4).gravity})
    Check-N2 $Context 'N2-R1-solo-negativa' ($rows.Count -gt 0 -and ($rows[-1].time-$rows[0].time) -ge 8) (!$bad.Count) "muestras=$($rows.Count);duracion=$($rows[-1].time-$rows[0].time);capturas/aberturas/gravedad=$($bad.Count)"
    $null=Remove-N2 $Context $Role M4
    $null=Solve-C1N2 $Context $Role M4
}
function Test-E2N2($Context,[string]$Role) {
    Move-N2 $Context $Role (,@(0,6))
    # Cada par empieza en las poses iniciales de M1/M2 (preparación registrada): tras el par +,+ las cajas quedaban a
    # 8,6 m, fuera del radio magnético de 8 m, y el par -,- no podía medirse (o_E2) (Claude, 23-nov).
    $initial=Read-N2 $Context $Role;$p1=(Body-N2 $initial M1).position;$p2=(Body-N2 $initial M2).position
    foreach($pair in @(@(1,-1),@(1,1),@(-1,-1))){
        Reset-N2 $Context $Role
        Prepare-N2 $Context body M1 @($p1.x,$p1.y,$p1.z);Prepare-N2 $Context body M2 @($p2.x,$p2.y,$p2.z)
        $null=Charge-N2 $Context $Role M1 $pair[0]
        $s=Charge-N2 $Context $Role M2 $pair[1]
        $d0=Distance-N2 (Body-N2 $s M1).position (Body-N2 $s M2).position
        $s=Pause-N2 $Context $Role 1
        $d1=Distance-N2 (Body-N2 $s M1).position (Body-N2 $s M2).position
        $attract=$pair[0] -ne $pair[1]
        Check-N2 $Context "distancia-$($pair -join ',')" $true $(if($attract){$d1 -lt $d0-.1}else{$d1 -gt $d0+.1}) "inicio=$d0;fin=$d1;signos=$($pair -join ',');tick=$($s.tick)"
        $r=Remove-N2 $Context $Role M1
        Check-N2 $Context 'clic-derecho-caja' $true ((Body-N2 $r M1).sign -eq 0) "tick=$($r.tick);signo=$((Body-N2 $r M1).sign)"
    }
}
function Test-E3N2($Context,[string]$Role,[int]$Sign) {
    Move-N2 $Context $Role (,@(0,6))
    Prepare-N2 $Context body M3 @(0,.5,11.5)
    $null=Charge-N2 $Context $Role M1 $Sign
    $null=Charge-N2 $Context $Role M2 $Sign
    $null=Charge-N2 $Context $Role M3 $Sign ChargeLimit
    # Cupo y adhesión no requieren persecución: rumbo +z, de espaldas al operador situado en z=6.
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $s=Charge-N2 $Context $Role S1 $Sign ChargeLimit
    Check-N2 $Context 'Centinela-tercero' $true (!(Body-N2 $s S1).adhered -and $(if($Sign -gt 0){$s.positive}else{$s.negative}) -eq 2) "signo=$Sign;plazas=$($s.positive)/$($s.negative);tick=$($s.tick)"
    Converge-N2 $Context $s.start
    Reset-N2 $Context $Role
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $null=Charge-N2 $Context $Role S1 $Sign
    $null=Charge-N2 $Context $Role M1 $Sign
    $s=Charge-N2 $Context $Role M2 $Sign ChargeLimit
    # Medido en la fila del tick de la resolución de M2, con la adhesión aún vigente (precondición observada); una lectura
    # tardía la encontraba vencida bajo carga (u_All: vence=0) (Claude, 23-nov).
    $adh=Body-N2 (TickRow-N2 $Context (Authority-N2 $Context) $s.start) S1;$m=TickRow-N2 $Context (Authority-N2 $Context) ($s.end+1)
    Check-N2 $Context 'Centinela-ocupa-plaza' ($adh.adhered -and $s.end -lt $adh.expires) ((Body-N2 $m S1).adhered -and (Body-N2 $m M2).sign -eq 0 -and $(if($Sign -gt 0){$m.positive}else{$m.negative}) -eq 2) "signo=$Sign;tick=$($m.tick);plazas=$($m.positive)/$($m.negative);vence=$($adh.expires)"
    Converge-N2 $Context $s.start {param($c) (Body-N2 $c S1).adhered}
}
function Test-E4N2($Context,[string]$Role,[int]$Sign) {
    Move-N2 $Context $Role (,@(0,6))
    $null=Charge-N2 $Context $Role M1 $Sign
    $s=Remove-N2 $Context $Role M1
    Check-N2 $Context 'retirada-caja-libera' $true ($s.positive -eq 0 -and $s.negative -eq 0 -and (Body-N2 $s M1).sign -eq 0) "tick=$($s.tick);plazas=$($s.positive)/$($s.negative)"
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $before=Charge-N2 $Context $Role S1 $Sign
    $s=Remove-N2 $Context $Role S1
    # Liberación por la retirada: primera muestra sin adhesión desde la cita, anterior al vencimiento original. La convergencia
    # de la adhesión se comprueba después sobre las filas ya registradas: antes retrasaba la retirada hasta el vencimiento
    # (u_All: tick=1390, vence=1377) (Claude, 23-nov).
    $off=@(Rows-N2 $Context (Authority-N2 $Context) tick | Where-Object {$_.ready -and [uint64]$_.tick -ge $s.start -and !(Body-N2 $_ S1).adhered}) | Select-Object -First 1
    Check-N2 $Context 'retirada-Centinela-libera-antes' ($null -ne $off -and $s.start -lt (Body-N2 $before S1).expires) ((Body-N2 $off S1).expires -eq 0 -and [uint64]$off.tick -lt (Body-N2 $before S1).expires -and $off.positive -eq 0 -and $off.negative -eq 0) "tick=$($off.tick);cita=$($s.start);venceAnterior=$((Body-N2 $before S1).expires);plazas=$($off.positive)/$($off.negative)"
    Converge-N2 $Context $before.start {param($c) (Body-N2 $c S1).adhered}
    Converge-N2 $Context $s.start {param($c) !(Body-N2 $c S1).adhered}
}
function Test-E5N2($Context,[string]$Role) {
    Move-N2 $Context $Role (,@(0,6))
    Prepare-N2 $Context body M3 @(0,.5,13)
    $null=Charge-N2 $Context $Role M1 1
    $charged=Charge-N2 $Context $Role M2 -1
    $g=Shot-N2 $Context $Role M3 Gravity
    $null=Pause-N2 $Context $Role 31
    $rows=@(Rows-N2 $Context $Role tick | Where-Object {$_.ready -and $_.eventName -eq 'tick' -and $_.tick -ge $charged.end})
    $bad=@($rows | Where-Object {(Body-N2 $_ M1).sign -ne 1 -or (Body-N2 $_ M2).sign -ne -1 -or (Body-N2 $_ M1).expires -ne 0 -or (Body-N2 $_ M2).expires -ne 0})
    Check-N2 $Context 'persistencia-30s-ExpiresTick0' ($rows.Count -gt 0 -and ($rows[-1].time-$rows[0].time) -ge 30) (!$bad.Count) "ticks=$($rows[0].tick)..$($rows[-1].tick);segundos=$($rows[-1].time-$rows[0].time);muestrasInvalidas=$($bad.Count)"
    $active=@($rows | Where-Object {(Body-N2 $_ M3).gravity})
    $lastActive=$active | Select-Object -Last 1
    $released=@($rows | Where-Object {$_.tick -gt $lastActive.tick -and !(Body-N2 $_ M3).gravity}) | Select-Object -First 1
    $end=(Body-N2 $lastActive M3).gravityEnd
    Check-N2 $Context 'gravedad-vence-5s' ($active.Count -gt 0 -and $null -ne $released) ([math]::Abs(($end-$active[0].time)-5) -le 2*$released.dt -and $released.time -ge $end-$released.dt -and $released.time -le $end+2*$released.dt) "activa=$($active[0].tick)..$($lastActive.tick);liberada=$($released.tick);venceTiempo=$end;tiempo=$($released.time)"
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $adhered=Charge-N2 $Context $Role S1 1
    $end=(Body-N2 $adhered S1).expires
    $null=Pause-N2 $Context $Role 4.3
    $rows=@(Rows-N2 $Context $Role tick | Where-Object {$_.ready -and $_.eventName -eq 'tick' -and $_.tick -ge $adhered.start})
    $on=$rows | Where-Object {(Body-N2 $_ S1).adhered} | Select-Object -First 1
    $off=$rows | Where-Object {$_.tick -ge $end -and !(Body-N2 $_ S1).adhered} | Select-Object -First 1
    $drift=0.0;foreach($r in @($rows | Where-Object {(Body-N2 $_ S1).adhered})){$drift=[math]::Max($drift,(Distance-N2 (Body-N2 $r S1).position (Body-N2 $on S1).position))}
    Check-N2 $Context 'adhesion-4s-libera' ($null -ne $on -and $null -ne $off) ([math]::Abs(($end-$on.tick)*$on.dt-4) -le $on.dt -and $off.tick -eq $end -and $off.positive -eq 1 -and $off.negative -eq 1 -and (Body-N2 $off S1).sign -eq 0 -and (Body-N2 $off S1).ai -eq 'Search' -and $drift -lt .02) "inicio=$($on.tick);vence=$end;liberacion=$($off.tick);IA=$((Body-N2 $off S1).ai);deriva=$drift;plazas=$($off.positive)/$($off.negative)"
}
function Test-E6N2($Context,[string]$Role) {
    To-C1N2 $Context $Role
    $null=Solve-C1N2 $Context $Role
    Reset-N2 $Context $Role
    $original=Body-N2 (Read-N2 $Context $Role) M1
    Prepare-N2 $Context body M1 @(20,.5,10)
    $null=Pause-N2 $Context $Role ($original.recoveryDelay+2)
    $s=Read-N2 $Context $Role
    $events=@(Rows-N2 $Context $Role recovered | Where-Object {$_.eventName -eq 'recovered' -and $_.detail -match "body=$($original.entity);"})
    Check-N2 $Context 'BodyRecovery-fuera-limites' ($events.Count -gt 0) ((Distance-N2 (Body-N2 $s M1).position $original.position) -lt .15) "retornos=$($events.Count);pose=$((Body-N2 $s M1).position | ConvertTo-Json -Compress)"
    $null=Solve-C1N2 $Context $Role
}
function Test-E7N2($Context,[string]$Role,[string]$Part) {
    $a=Authority-N2 $Context
    Move-N2 $Context $Role (,@(0,6))
    if($Part -eq 'empuje'){
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $first=Charge-N2 $Context $Role S1 1
    $again=Charge-N2 $Context $Role S1 1 AlreadyCharged
    # Empuje inmediato tras la segunda carga; las comprobaciones se hacen después sobre las filas por tick. Antes, las
    # lecturas del lanzador en 2P hacían llegar el empuje tras el vencimiento (q_F5 Host-empuje: tick=1017, vence=968) (Claude, 23-nov).
    $p=Shot-N2 $Context $Role S1 Push
    # Vencimientos medidos en el tick de cada cita, no en lecturas tardías del lanzador (venceSegundo=0 en o_F5: la
    # adhesión ya había vencido cuando se leyó) (Claude, 23-nov).
    $e1=Body-N2 (TickRow-N2 $Context $a $first.end) S1;$e2=Body-N2 (TickRow-N2 $Context $a $again.end) S1
    Check-N2 $Context 'readherir-no-prolonga' ($e1.adhered -and $e2.adhered -and $again.end -lt $e1.expires) ($e2.expires -eq $e1.expires) "venceInicial=$($e1.expires);venceSegundo=$($e2.expires);citaSegunda=$($again.start)..$($again.end)"
    Converge-N2 $Context $again.start {param($c) (Body-N2 $c S1).adhered}
    # Liberación por el empuje: primera muestra sin adhesión tras la cita, y ANTERIOR al vencimiento original; si llega en el
    # vencimiento o después, es el vencimiento natural y no cuenta (revisión 2 de Codex) (Claude, 23-nov).
    $s=@(Rows-N2 $Context $a tick | Where-Object {$_.ready -and [uint64]$_.tick -ge $p.start -and !(Body-N2 $_ S1).adhered}) | Select-Object -First 1
    Check-N2 $Context 'empuje-interrumpe-y-libera' ($null -ne $s -and $p.start -lt $e1.expires) ([uint64]$s.tick -lt $e1.expires -and $s.positive -eq 0) "tick=$($s.tick);citaEmpuje=$($p.start);vence=$($e1.expires);IA=$((Body-N2 $s S1).ai);plazas=$($s.positive)"
    Converge-N2 $Context $p.start {param($c) !(Body-N2 $c S1).adhered}
    }
    if($Part -eq 'inmunidad-gravedad'){
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw 0
    $first=Charge-N2 $Context $Role S1 -1
    $removed=Remove-N2 $Context $Role S1
    $early=Charge-N2 $Context $Role S1 -1 AdhesionImmune
    $immune=(Body-N2 (Read-N2 $Context $a) S1).immuneUntil
    Check-N2 $Context 'inmunidad-dentro-2s' $true ($early.start -lt $immune -and !(Body-N2 $early S1).adhered) "intento=$($early.start);immuneUntil=$immune"
    # Cita en el límite autoritativo +2 ticks: no añade una espera de 2 s después del rechazo temprano.
    $late=Charge-N2 $Context $Role S1 -1 -Tick ($immune+2)
    Check-N2 $Context 'inmunidad-despues-2s' $true ($late.start -ge $immune -and (Body-N2 $late S1).adhered) "intento=$($late.start);immuneUntil=$immune;vence=$((Body-N2 $late S1).expires)"
    $g=Shot-N2 $Context $Role S1 Gravity
    # Igual que el empuje: liberación antes del vencimiento original, medida por tick; convergencia después (Claude, 23-nov).
    $s=@(Rows-N2 $Context $a tick | Where-Object {$_.ready -and [uint64]$_.tick -ge $g.start -and !(Body-N2 $_ S1).adhered}) | Select-Object -First 1
    Check-N2 $Context 'gravedad-interrumpe-y-libera' ($null -ne $s -and $g.start -lt (Body-N2 $late S1).expires) ([uint64]$s.tick -lt (Body-N2 $late S1).expires -and $s.negative -eq 0) "tick=$($s.tick);cita=$($g.start);vence=$((Body-N2 $late S1).expires);IA=$((Body-N2 $s S1).ai);plazas=$($s.negative)"
    Converge-N2 $Context $late.start {param($c) (Body-N2 $c S1).adhered}
    Converge-N2 $Context $g.start {param($c) !(Body-N2 $c S1).adhered}
    }
    if($Part -eq 'impacto'){
    # S2 fresco: no se revive al S1 ni se llaman métodos de neutralización.
    Prepare-N2 $Context sentinel S2 @(0,0,14) -Yaw 0
    # M3 a 2 m de S2: desde z=10 el rozamiento y el vuelco la frenaban a ~3,6 m/s (momento 36 < 40, o_E7); el impacto se mide, no se fuerza (Claude, 23-nov).
    Prepare-N2 $Context body M3 @(0,.5,12)
    $adhered=Charge-N2 $Context $Role S2 1
    $p=Shot-N2 $Context $Role M3 Push
    $null=Wait-N2 $Context $a {param($s) (Body-N2 $s S2).ai -eq 'Neutralized'} 5
    $rows=@(Rows-N2 $Context $a neutralized)
    $entity=(Body-N2 $adhered S2).entity
    $cause=@($rows | Where-Object {$_.eventName -eq 'neutralized' -and $_.tick -gt $adhered.start -and $_.tick -lt (Body-N2 $adhered S2).expires -and $_.detail -match 'cause=Impact;' -and $_.detail -match "sentinel=$entity`$"})
    $s=Read-N2 $Context $a
    Check-N2 $Context 'impacto-ambiental-durante-adhesion' ($cause.Count -gt 0) (!(Body-N2 $s S2).adhered -and $s.positive -eq 0 -and (Body-N2 $s S2).sign -eq 0) "eventosImpacto=$($cause.Count);tick=$($s.tick);vencePrevio=$((Body-N2 $adhered S2).expires);plazas=$($s.positive)"
    Converge-N2 $Context $p.start {param($c) (Body-N2 $c S2).ai -eq 'Neutralized'}
    }
}
function Test-E8N2($Context,[string]$Variant) {
    $role='Offline'
    # Borde: desde z=6 el borde más cercano a S1 quedaba a 11,06 m, fuera del alcance magnético de 10 m (o_E8: sin
    # comando, rechazo correcto del juego); desde z=9 queda dentro (Claude, 23-nov).
    Move-N2 $Context $role (,@(0,$(if($Variant -eq 'borde-Chase'){9}else{6})))
    # Solo borde-Chase busca detección: mirar al operador; las otras variantes miran a +z.
    Prepare-N2 $Context sentinel S1 @(0,0,15) -Yaw $(if($Variant -eq 'borde-Chase'){180}else{0})
    if($Variant -eq 'borde-Chase'){
        $null=Wait-N2 $Context $role {param($s) (Body-N2 $s S1).ai -eq 'Chase'} 8
        Prepare-N2 $Context edge S1
    }elseif($Variant -eq 'aire-tras-empuje'){
        $null=Shot-N2 $Context $role S1 Push
        # Pose elevada artificial explícita después del empuje real; conserva velocidad y estado Manipulated.
        Prepare-N2 $Context dynamic-air S1
    }
    $before=Read-N2 $Context $role
    $adhered=Charge-N2 $Context $role S1 1
    if($Variant -eq 'sin-soporte'){Prepare-N2 $Context withdraw-support S1}
    if($Variant -eq 'borde-Chase'){
        $edge=(Body-N2 $adhered S1).edgeDistance
        Check-N2 $Context 'precondicion-Chase-borde' ((Body-N2 $before S1).ai -eq 'Chase' -and $edge -ge 0 -and $edge -le .6) $true "IAprevia=$((Body-N2 $before S1).ai);distanciaBorde=$edge"
    }
    if($Variant -eq 'aire-tras-empuje'){
        Check-N2 $Context 'precondicion-aire' (!(Body-N2 $adhered S1).support -and (Body-N2 $before S1).ai -eq 'Manipulated') $true "poseFijada=$((Body-N2 $adhered S1).position | ConvertTo-Json -Compress)"
    }
    $end=(Body-N2 $adhered S1).expires
    $null=Pause-N2 $Context $role ([math]::Max(8,(Body-N2 $adhered S1).recoveryTimeout+6))
    $rows=@(Rows-N2 $Context $role tick | Where-Object {$_.ready -and $_.eventName -eq 'tick' -and $_.tick -ge $adhered.start})
    $fixed=@($rows | Where-Object {(Body-N2 $_ S1).adhered})
    $drift=0.0;foreach($row in $fixed){$drift=[math]::Max($drift,(Distance-N2 (Body-N2 $row S1).position (Body-N2 $adhered S1).position))}
    $s=$rows[-1];$sentinel=Body-N2 $s S1
    $valid=$sentinel.ai -eq 'Neutralized' -or ($sentinel.nav -and $sentinel.support -and $sentinel.ai -in 'Search','Patrol','Chase')
    $hung=0;$maxHung=0
    foreach($row in @($rows | Where-Object tick -ge $end)){
        $ss=Body-N2 $row S1
        if($ss.ai -ne 'Neutralized' -and $ss.kinematic -and !$ss.support){$hung++;$maxHung=[math]::Max($maxHung,$hung)}else{$hung=0}
    }
    Check-N2 $Context "liberacion-valida-$Variant" ($fixed.Count -gt 0 -and $s.tick -gt $end) (!$sentinel.adhered -and $s.positive -eq 0 -and $drift -lt .02 -and $valid -and $maxHung*$s.dt -le .25) "vence=$end;tickFinal=$($s.tick);deriva=$drift;colgadoMaxSeg=$($maxHung*$s.dt);IA=$($sentinel.ai);nav=$($sentinel.nav);soporte=$($sentinel.support);pose=$($sentinel.position | ConvertTo-Json -Compress)"
    if($Variant -eq 'aire-tras-empuje'){
        $fall=@($rows | Where-Object {$_.tick -ge $end -and (Body-N2 $_ S1).position.y -lt (Body-N2 $adhered S1).position.y-.3})
        Check-N2 $Context 'caida-tras-vencer' ($fall.Count -gt 0) ($fall.Count -gt 0) "muestrasDescenso=$($fall.Count)"
    }
}
function Test-F1N2($Context,[int]$Sign,[switch]$Sentinel) {
    Move-N2 $Context Host (,@(-2,6));Move-N2 $Context Cliente (,@(2,6))
    Prepare-N2 $Context body M3 @(0,.5,12)
    $null=Charge-N2 $Context Host M3 $Sign
    # S1 a z=10,5 (entre M1/M2 y M3) y cita a +48 ticks: a z=14 con +96 se alejaba patrullando hasta 11,11 m, fuera del alcance de 10 m (p_F1) (Claude, 23-nov).
    if($Sentinel){Prepare-N2 $Context sentinel S1 @(0,0,10.5) -Yaw 0}
    $h=Read-N2 $Context Host;$c=Read-N2 $Context Cliente
    $tick=[uint64](@($h.tick,$c.tick,$h.inputTick,$c.inputTick) | Measure-Object -Maximum).Maximum+48
    $ht=if($Sentinel){'S1'}else{'M1'};$ct=if($Sentinel){'S1'}else{'M2'}
    $hi=Shot-N2 $Context Host $ht Magnetism $Sign $tick -NoWait
    $ci=Shot-N2 $Context Cliente $ct Magnetism $Sign $tick -NoWait
    $null=Done-N2 $Context Host $hi;$null=Done-N2 $Context Cliente $ci
    $null=Wait-N2 $Context Host {param($s) $s.tick -ge $tick+16} 5
    $hr=@(Resolutions-N2 $Context Host $hi);$cr=@(Resolutions-N2 $Context Cliente $ci)
    $rows=@($hr)+@($cr)
    $accepted=@($rows | Where-Object {$_.detail -match ';reason=Accepted$'})
    $expected=if($Sentinel){'AlreadyCharged'}else{'ChargeLimit'}
    $rejected=@($rows | Where-Object {$_.detail -match ";reason=$expected`$"})
    $same=$hr.Count -eq 1 -and $cr.Count -eq 1 -and $hr[0].tick -eq $tick -and $cr[0].tick -eq $tick
    $detail=@($rows | ForEach-Object {$_.detail}) -join '|'
    Check-N2 $Context 'misma-cita-resuelta-host' $same ($accepted.Count -eq 1 -and $rejected.Count -eq 1) "cita=$tick;resoluciones=$detail;rechazoEsperado=$expected"
    if(!$Sentinel){$loser=if($cr[0].detail -match 'reason=ChargeLimit$'){'Cliente'}else{'Host'};$null=Wait-N2 $Context $loser {param($s) $s.hudLimit} 3}
    # Plazas en el tick siguiente a la cita: M3 + la carga aceptada = 2. Con el Centinela, una lectura tardía encontraba
    # la adhesión de 4 s ya vencida (1/0 en o_F1, con 2/0 en la resolución del tick 1155); no es un defecto (Claude, 23-nov).
    $s=TickRow-N2 $Context Host ($tick+1)
    Check-N2 $Context 'cupo-final-dos' ($null -ne $s) ($(if($Sign -gt 0){$s.positive}else{$s.negative}) -eq 2) "tick=$($s.tick);plazas=$($s.positive)/$($s.negative);signo=$Sign"
    Converge-N2 $Context $tick
}
function Test-F2N2($Context,[switch]$FinishC1) {
    Move-N2 $Context Cliente (,@(2,6))
    $null=Charge-N2 $Context Cliente M2 -1
    Prepare-N2 $Context sentinel S1 @(2,0,15) -Yaw 0
    $before=Charge-N2 $Context Cliente S1 1
    Converge-N2 $Context $before.start {param($c) (Body-N2 $c S1).adhered}
    $null=Send-N2 $Context Cliente @{action='leave'}
    $Context.peerLeft=$true
    $s=Wait-N2 $Context Host {param($s) $s.players -eq 1} 10
    $persist=(Body-N2 $s M2).sign -eq -1
    $adh=Body-N2 $s S1
    $timely=$s.tick -lt (Body-N2 $before S1).expires
    Check-N2 $Context 'salida-cliente-cargas-equipo' $timely ($persist -and $adh.adhered -and $adh.expires -eq (Body-N2 $before S1).expires -and $s.positive -eq 1 -and $s.negative -eq 1) "tick=$($s.tick);vence=$($adh.expires);plazas=$($s.positive)/$($s.negative);cargasPersistenPorDiseno"
    $null=Pause-N2 $Context Host 4.2
    $s=Read-N2 $Context Host
    Check-N2 $Context 'sin-plaza-huerfana-tras-vencer' $true ($s.positive -eq 0 -and $s.negative -eq 1 -and !(Body-N2 $s S1).adhered -and (Body-N2 $s M2).sign -eq -1) "tick=$($s.tick);plazas=$($s.positive)/$($s.negative);IA=$((Body-N2 $s S1).ai)"
    if($FinishC1){
        To-C1N2 $Context Host
        $s=Solve-C1N2 $Context Host
        Check-N2 $Context 'host-restante-completa-C1' $true ($s.players -eq 1 -and $s.gate -and (Body-N2 $s M4).latched) "jugadores=$($s.players);latched=$($s.latched);compuerta=$($s.gate)"
    }
}
function Test-F3N2($Context) {
    # Precargar la composición de cliente con el retraso CLI de sesión ya existente. Se libera por RequestJoin.
    # Antes de C1 (Claude, 23-nov): con G abierta, S1 volvía desde Z3 durante la carga del cliente y derribaba al host
    # (generación 3 en p_F3), y la carga de S1 no se consumía.
    $Context | Add-Member -NotePropertyName deferredClient -NotePropertyValue $true -Force  # Converge-N2 solo lo omite hasta su RequestJoin
    Start-N2 $Context Cliente -Deferred
    $null=Wait-N2 $Context Cliente {param($s) $s.joinReady} 90
    Isolate-SentinelN2 $Context S1
    Isolate-SentinelN2 $Context S2
    To-C1N2 $Context Host
    $null=Solve-C1N2 $Context Host
    # Orden de entrada y, enseguida, carga de S1 (Claude, 23-nov): la adhesión dura 4 s y el cliente tardaba ~5,6 s en cargar
    # sin región fija (r_F3: carga en 1278, entrada en 1692); con región fija entra antes de 2,5 s (v_All: entrada 1401, carga 1450).
    # Así la carga sigue siendo anterior a la entrada (se comprueba por tick) y vigente en el primer snapshot del cliente.
    # Un Centinela navegando al alcance del puesto; no se toca el proxy ni se prolonga la adhesión.
    $null=Send-N2 $Context Host @{action='prepare';fixture='sentinel-unpark';target='S1'}
    Prepare-N2 $Context sentinel S1 @(-3.5,0,36) -Yaw 0
    $null=Send-N2 $Context Cliente @{action='join';room=$Context.room}
    $adh=Charge-N2 $Context Host S1 1
    $c=Ready-N2 $Context Cliente
    $Context.deferredClient=$false
    $first=@(Rows-N2 $Context Cliente | Where-Object {$_.ready}) | Select-Object -First 1
    $entered=@(Rows-N2 $Context Host tick | Where-Object {$_.ready -and $_.players -eq 2}) | Select-Object -First 1
    $within=$null -ne $entered -and $adh.end -lt $entered.tick -and (Body-N2 $first S1).tick -ge $adh.start -and (Body-N2 $first S1).tick -lt (Body-N2 $adh S1).expires
    Check-N2 $Context 'entrada-tardia-estado-inicial' $within ($first.gate -and (Body-N2 $first M4).latched -and (Body-N2 $first S1).adhered -and (Body-N2 $first S1).expires -eq (Body-N2 $adh S1).expires -and $first.positive -eq 1 -and $first.negative -eq 1) "cargaHost=$($adh.start)..$($adh.end);entradaHost=$($entered.tick);primerTickS=$((Body-N2 $first S1).tick);vence=$((Body-N2 $first S1).expires);latched=$($first.latched);gate=$($first.gate);si-arriba-despues-del-vencimiento-repetir"
    Converge-N2 $Context $adh.start {param($s) (Body-N2 $s S1).adhered -and $s.gate -and (Body-N2 $s M4).latched}
}
