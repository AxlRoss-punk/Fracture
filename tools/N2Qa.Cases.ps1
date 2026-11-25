# Todas las afirmaciones se apoyan en estados medidos y/o resoluciones autoritativas.
function Authority-N2($Context) {if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}}
function Captured-N2($Context,[string]$Role,[string]$Target='M4',[uint64]$After=0) {
    $a=Authority-N2 $Context
    $s=Wait-N2 $Context $a {param($s) $b=Body-N2 $s $Target;$b.latched -and $s.latched -eq $b.id -and $s.gate} 9
    $from=if($Context.case -eq 'S' -and $After -gt 0){$After-1}else{0}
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
    To-C1N2 $Context Host
    $null=Solve-C1N2 $Context Host
    # Orden de entrada y, enseguida, carga de S1 (Claude, 23-nov): la adhesión dura 4 s y el cliente tardaba ~5,6 s en cargar
    # sin región fija (r_F3: carga en 1278, entrada en 1692); con región fija entra antes de 2,5 s (v_All: entrada 1401, carga 1450).
    # Así la carga sigue siendo anterior a la entrada (se comprueba por tick) y vigente en el primer snapshot del cliente.
    # Un Centinela navegando al alcance del puesto; no se toca el proxy ni se prolonga la adhesión.
    Prepare-N2 $Context sentinel S1 @(0,0,36) -Yaw 0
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
