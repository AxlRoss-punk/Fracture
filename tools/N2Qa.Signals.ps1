# CB/F5-2.b: validar vistas locales, nunca sustituirlas por el estado del host.
function Roles-SignalsN2($Context) {
    if($Context.processes.ContainsKey('Host')){@('Host','Cliente')}else{@('Offline')}
}
function Label-SignalsN2($Row,[string]$Target) {
    $labels=@($Row.signals.labels | Where-Object target -eq $Target)
    # Compatibilidad con trazas anteriores que incluían también el template inactivo.
    # Dos vistas activas para la misma pieza siguen siendo ambiguas y no acreditan el criterio.
    if($labels.Count -gt 1){$labels=@($labels | Where-Object active)}
    if($labels.Count -eq 1){$labels[0]}
}
function Test-LabelSignalsN2($Row,[string]$Target,[string]$Text,[string]$Color='',[bool]$Visible=$true) {
    $label=Label-SignalsN2 $Row $Target
    if(!$label -or $label.text -cne $Text){return $false}
    $sign=if($Text.StartsWith('−')){-1}elseif($Text.StartsWith('+') -or $Text.StartsWith('IMÁN FIJO +')){1}else{0}
    $attached=$Text.Contains('UNIDO') -or $Text.Contains('INMÓVIL')
    if($label.sign -ne $sign -or $label.attached -ne $attached){return $false}
    if($Visible -and (!$label.active -or !$label.onScreen -or $label.occluded)){return $false}
    if($Color){
        $rgb=switch($Color){'+'{@(1,.45,.25)};'-'{@(.25,.8,1)};'metal'{@(1,1,1)};default{throw 'Color QA desconocido'}}
        if([math]::Abs($label.color.r-$rgb[0]) -gt .01 -or [math]::Abs($label.color.g-$rgb[1]) -gt .01 -or
            [math]::Abs($label.color.b-$rgb[2]) -gt .01){return $false}
    }
    $true
}
function Test-HighlightSignalsN2($Row,[string]$Target) {
    if($Row.signals.PSObject.Properties['proxyGeometrySupported'] -and !$Row.signals.proxyGeometrySupported){return $false}
    $views=@($Row.signals.highlights)
    if(!$views.Count -or !$Row.signals.rayCollider -or $Row.signals.rayTarget -cne $Target){return $false}
    if($Target){
        return @($views | Where-Object {$_.target -eq $Target -and $_.slots -gt 0 -and $_.painted}).Count -eq 1 -and
            @($views | Where-Object {$_.target -and $_.target -ne $Target}).Count -eq 0
    }
    @($views | Where-Object {$_.target -or $_.slots -ne 0}).Count -eq 0
}
function Assert-HighlightSignalsN2($Context,[string]$Role,$Row) {
    $aimed=$null -ne $Row -and !!$Row.signals.rayCollider -and $Row.signals.rayTarget -ceq 'M1'
    if($Row -and $Row.signals.PSObject.Properties['proxyGeometrySupported']){$aimed=$aimed -and $Row.signals.proxyGeometrySupported}
    $hud=[string]$Row.hud
    $selected=$null -ne $Row -and ($hud.Contains('MAGNETISMO +') -or $hud.Contains('MAGNETISMO −'))
    $cause=if(!$aimed){'SIN EVIDENCIA: el rol no apunta a M1;causa-arnes=apuntado local no acreditado'}
        elseif(!$selected){'SIN EVIDENCIA: el rol no tiene magnetismo seleccionado;causa-arnes=seleccion local no acreditada'}
        else{'criterio=D-047;apuntado propio a M1 con magnetismo;se exige silueta local pintada'}
    $detail=$cause+';hud='+$Row.hud+';'+($Row.signals | ConvertTo-Json -Compress -Depth 5)
    Check-N2 $Context "$Role-base-metal-apuntado-M1" $aimed $true $detail -ContinueOnFailure
    Check-N2 $Context "$Role-base-metal-magnetismo" $selected $true $detail -ContinueOnFailure
    Check-N2 $Context "$Role-silueta-caja" ($aimed -and $selected) (Test-HighlightSignalsN2 $Row M1) $detail -ContinueOnFailure
}
function Measure-DurationSignalsN2($Frames,[string]$Target) {
    $result=[pscustomobject]@{passed=$false;visible_s=0.0;adhesion_s=0.0;hueco_max_s=0.0;causa='muestras insuficientes'}
    $on=@($Frames | Where-Object {(Body-N2 $_ $Target).adhered})
    if($on.Count -lt 3){return $result}
    $first=Body-N2 $on[0] $Target
    $off=@($Frames | Where-Object {$s=Body-N2 $_ $Target;$s.tick -ge $first.expires -and !$s.adhered}) | Select-Object -First 1
    $result.adhesion_s=$first.duration
    $result.visible_s=$on[-1].wall-$on[0].wall
    # wall mide frames presentados. StateTick puede detenerse y recuperar ticks en un proxy.
    # Un intervalo sin muestras solo invalida la duración si sus extremos cambian de visibilidad.
    $gapAtTransition=$false;$previous=$null
    foreach($frame in $Frames){
        $label=Label-SignalsN2 $frame $Target
        $visible=$null -ne $label -and $label.active -and $label.onScreen -and !$label.occluded -and !!$label.text
        if($previous){
            $gap=$frame.wall-$previous.wall
            $result.hueco_max_s=[math]::Max($result.hueco_max_s,$gap)
            if($gap -lt 0 -or ($gap -gt .3 -and $visible -ne $previous.visible)){$gapAtTransition=$true}
        }
        $previous=@{wall=$frame.wall;visible=$visible}
    }
    if($gapAtTransition){$result.causa='hueco en cambio de visibilidad o reloj invertido';return $result}
    if(!$off){$result.causa='sin vencimiento local observado';return $result}
    $released=Body-N2 $off $Target
    # El reloj de la fuente local (StateTick en proxy) evita confundir el tick adelantado del cliente con el remoto.
    if([math]::Abs($result.adhesion_s-4) -gt .3 -or
        [math]::Abs(($first.expires-$first.tick)*$on[0].dt-$result.adhesion_s) -gt .3 -or
        [math]::Abs($result.visible_s-$result.adhesion_s) -gt .3 -or
        ($released.tick-$first.expires)*$off.dt -gt .3 -or $released.sign -ne 0 -or $released.ai -eq 'Neutralized') {
        $result.causa='duracion fuera de tolerancia o vencimiento no natural';return $result
    }
    $previous=$first.tick
    foreach($frame in @($Frames | Where-Object {$_.wall -ge $on[0].wall -and $_.wall -le $on[-1].wall})){
        $s=Body-N2 $frame $Target
        $text=$(if($s.sign -gt 0){'+'}else{'−'})+' · INMÓVIL'
        $color=if($s.sign -gt 0){'+'}else{'-'}
        if(!$s.adhered -or $s.tick -lt $previous -or $s.expires -ne $first.expires -or $s.sign -ne $first.sign -or
            !(Test-LabelSignalsN2 $frame $Target $text $color $true)){
            $result.causa='etiqueta o adhesion local interrumpida';return $result
        }
        $previous=$s.tick
    }
    $result.passed=Test-LabelSignalsN2 $off $Target '' '' $false
    $result.causa=if($result.passed){'primer/ultimo frame visible;vencimiento local sin neutralizacion'}else{'etiqueta persiste tras vencer'}
    $result
}
function Test-DurationSignalsN2($Frames,[string]$Target) {
    (Measure-DurationSignalsN2 $Frames $Target).passed
}
function Test-HudSignalsN2($Row,[bool]$Operator) {
    $Row.hud.Contains('MAGNETISMO +') -and $Row.hud.Contains('+ 2/2') -and $Row.hud.Contains('− 0/2') -and
        (!$Operator -or $Row.hudLimit)
}
function Look-SignalsN2($Context,[string]$Role,[string]$Target,[int]$Sign=1,[string]$Watch='') {
    $action=if($Watch){'signals-watch'}else{'signals-look'}
    $null=Send-N2 $Context $Role @{action=$action;target=$Target;sign=$Sign;reason=$Watch}
}
function Read-CaptureSignalsN2([string]$Path) {
    if(!(Test-Path -LiteralPath $Path)){return $null}
    try {[IO.File]::ReadAllText($Path,[Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop}
    catch {return $null} # File.WriteAllText puede estar creando el archivo: esperar el JSON completo.
}
function Capture-SignalsN2($Context,[string]$Role,[string]$Moment,[switch]$Automatic) {
    if(!$Automatic){$null=Send-N2 $Context $Role @{action='signals-capture';reason=$Moment}}
    $capturePath=Join-Path (Join-Path $Context.folder $Role) "senales/$Moment.json"
    $captureSample=@{row=$null}
    $null=Wait-N2 $Context $Role {param($s)
        $captureSample.row=Read-CaptureSignalsN2 $capturePath;$null -ne $captureSample.row} 24
    # El JSON por momento evita releer megabytes de JSONL mientras vence una adhesión de cuatro segundos.
    $row=$captureSample.row
    Check-N2 $Context "$Role-$Moment-muestra" ($null -ne $row) ($null -ne $row) 'Captura de este Player y este momento'
    if(!$row){throw "SIN EVIDENCIA: timeout de captura $Role/$Moment"}
    Check-N2 $Context "$Role-$Moment-identidad" $true ($row.role -ceq $Role -and $row.qaCase -ceq 'S' -and $row.ready -and
        $row.eventName -ceq 'signals-capture' -and $row.detail -ceq $Moment) `
        "rolLocal=$($row.role);caso=$($row.qaCase);ready=$($row.ready)"
    $expected="senales/$Moment.png"
    $path=Join-Path (Join-Path $Context.folder $Role) $expected
    $exists=$row.signals.png -ceq $expected -and (Test-Path -LiteralPath $path) -and (Get-Item -LiteralPath $path).Length -gt 8
    Check-N2 $Context "$Role-$Moment-PNG" ($exists -and $row.signals.blackFraction -lt .99 -and !!$row.signals.camera) $true `
        "png=$path;negro=$($row.signals.blackFraction);camara=$($row.signals.camera);foco=$($row.signals.focused)"
    $hash=if($exists){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}else{'sin archivo valido'}
    Check-N2 $Context "$Role-$Moment-resolucion" $true ($row.signals.width -ge 800 -and $row.signals.height -ge 450) "SHA256=$hash"
    $row
}
function Assert-LabelSignalsN2($Context,[string]$Role,$Row,[string]$Target,[string]$Text,[string]$Color='',[bool]$Visible=$true) {
    $label=Label-SignalsN2 $Row $Target
    Check-N2 $Context "$Role-$($Row.detail)-etiqueta-$Target" ($null -ne $label) `
        (Test-LabelSignalsN2 $Row $Target $Text $Color $false) ($label | ConvertTo-Json -Compress -Depth 4)
    if($Visible){
        $png=Join-Path (Join-Path $Context.folder $Role) "senales/$($Row.detail).png"
        Check-N2 $Context "$Role-$($Row.detail)-legibilidad-$Target" ($null -ne $label) `
            ($null -ne $label -and $label.active -and $label.onScreen -and !$label.occluded) `
            ("png=$png;occlusion/superposicion requiere revision visual;"+($label | ConvertTo-Json -Compress -Depth 4))
    }
}
function Moment-SignalsN2($Context,[string]$Moment,[string]$Target,[string]$Text,[string]$Color='',[int]$Sign=1,[bool]$Visible=$true) {
    foreach($role in @(Roles-SignalsN2 $Context)){Look-SignalsN2 $Context $role $Target $Sign}
    $null=Pause-N2 $Context (Authority-N2 $Context) .35
    foreach($role in @(Roles-SignalsN2 $Context)){
        $row=Capture-SignalsN2 $Context $role $Moment
        Assert-LabelSignalsN2 $Context $role $row $Target $Text $Color $Visible
        $hudSign=if($Sign -gt 0){'+'}else{'−'}
        # En base-metal, la selección forma parte de la preparación para medir la silueta.
        $selected=$Moment -ne 'base-metal' -or $row.hud.Contains('MAGNETISMO +') -or $row.hud.Contains('MAGNETISMO −')
        Check-N2 $Context "$role-$Moment-HUD-signo" $selected ($row.hud.Contains("MAGNETISMO $hudSign")) $row.hud
    }
}
function Impact-SignalsN2($Context,[string]$Role) {
    # No consultar JSONL entre adhesión y empuje: en S-8 Charge-N2 tardaba ~20 s
    # en certificar la resolución. Primero observar adhesión actual en state.json.
    $charged=Shot-N2 $Context $Role S2 Magnetism
    try {$adhered=Wait-N2 $Context (Authority-N2 $Context) {param($s) (Body-N2 $s S2).adhered} 1}
    catch {
        # Un rechazo real o una entrada perdida sigue cortando; nunca empujar sin adhesión.
        Expect-ReasonN2 $Context $Role $charged.id Accepted
        throw
    }
    # S2 puede avanzar mientras se preparan las dos cámaras. Alinear la caja a dos metros
    # de su pose YA inmóvil, en el rayo horizontal del operador, conserva un impacto ambiental
    # reproducible por entrada normal, sin cambiar fuerzas, adhesión ni el estado del Centinela.
    $operatorState=Read-N2 $Context $Role
    if(!$operatorState -or !$operatorState.ready){throw 'SIN EVIDENCIA: falta pose local para preparar impacto'}
    $sentinel=(Body-N2 $adhered S2).position
    $dx=$sentinel.x-$operatorState.eye.x;$dz=$sentinel.z-$operatorState.eye.z
    $distance=[math]::Sqrt($dx*$dx+$dz*$dz)
    if($distance -le 3){throw 'SIN EVIDENCIA: falta espacio entre operador y Centinela para la caja de impacto'}
    Prepare-N2 $Context body M3 @(($sentinel.x-2*$dx/$distance),.5,($sentinel.z-2*$dz/$distance))
    $null=Shot-N2 $Context $Role M3 Push
    Expect-ReasonN2 $Context $Role $charged.id Accepted
}
function Check-PositionSignalsN2($Context,[string]$Role,[bool]$Operator=$true) {
    $s=Read-N2 $Context $Role
    $lastX=if($Operator){-3.5}else{-2.3};$lastZ=if($Operator){32.5}else{34}
    $distance=if($s){Distance-N2 $s.feet ([pscustomobject]@{x=$lastX;y=$s.feet.y;z=$lastZ})}else{[double]::PositiveInfinity}
    # La llegada de Move no prueba que el avatar siga allí después de un derribo/reaparición.
    $feet=if($s){$s.feet | ConvertTo-Json -Compress}else{'sin estado'}
    Check-N2 $Context "$Role-C1-posicion" ($null -ne $s -and $s.ready) ($distance -le .6) `
        "distanciaPuesto=$distance;pies=$feet" -ExecutionFailure
}
function Test-SignalsN2($Context,[string]$Role) {
    $roles=@(Roles-SignalsN2 $Context);$a=Authority-N2 $Context
    # Rodear al operador inmóvil en su spawn: (2,3) está ocupado por el Cliente.
    # La ruta anterior bloqueaba al Host observador en x=.92 antes de ordenar mover al Cliente.
    foreach($observer in @($roles | Where-Object {$_ -ne $Role})){Move-N2 $Context $observer @(@(0,6),@(2,6))}
    Move-N2 $Context $Role (,@(0,6))
    # Ambos roles apuntan por sí mismos: el observador mide su silueta local, no la del operador (D-047).
    Moment-SignalsN2 $Context base-metal M1 'METAL ○' metal
    foreach($r in $roles){
        $row=@(Rows-N2 $Context $r signals-capture | Where-Object detail -eq 'base-metal')[-1]
        Assert-HighlightSignalsN2 $Context $r $row
        Look-SignalsN2 $Context $r NoAfectable
    }
    $null=Pause-N2 $Context $a .35
    foreach($r in $roles){
        $row=Capture-SignalsN2 $Context $r no-afectable
        Check-N2 $Context "$r-sin-silueta-no-afectable" $true (Test-HighlightSignalsN2 $row '') ($row.signals | ConvertTo-Json -Compress -Depth 5)
    }
    $null=Charge-N2 $Context $Role M1 1
    Moment-SignalsN2 $Context positiva M1 '+ · ∞' '+'
    $null=Charge-N2 $Context $Role M2 -1
    Moment-SignalsN2 $Context negativa M2 '− · ∞' '-' -1
    $null=Pause-N2 $Context $a 4.5
    Moment-SignalsN2 $Context persiste-positiva M1 '+ · ∞' '+'
    Moment-SignalsN2 $Context persiste-negativa M2 '− · ∞' '-' -1
    $null=Remove-N2 $Context $Role M1
    Moment-SignalsN2 $Context retirada M1 'METAL ○' metal
    Reset-N2 $Context $Role
    Prepare-N2 $Context body M3 @(0,.5,11.5)
    $null=Charge-N2 $Context $Role M1 1;$null=Charge-N2 $Context $Role M2 1
    foreach($r in $roles){Look-SignalsN2 $Context $r M3}
    $null=Charge-N2 $Context $Role M3 1 ChargeLimit
    foreach($r in $roles){
        $row=Capture-SignalsN2 $Context $r cupo
        # El rechazo es personal; el observador debe ver el cupo compartido, no heredar el rechazo de otro jugador.
        Check-N2 $Context "$r-HUD-habilidad-signo-cupo" $true (Test-HudSignalsN2 $row ($r -eq $Role)) $row.hud
    }
    Reset-N2 $Context $Role
    Prepare-N2 $Context sentinel S1 @(0,0,12) -Yaw 0
    foreach($r in $roles){Look-SignalsN2 $Context $r S1 1 -Watch duracion}
    # Warp conserva la fase de patrulla: en S-9 S1 se alejaba; en S-8 esperaba en el nodo.
    # Renovar la pose tras armar ambas vistas, a seis metros, sin detener IA ni prolongar adhesion.
    Prepare-N2 $Context sentinel S1 @(0,0,12) -Yaw 0
    $null=Charge-N2 $Context $Role S1 1
    foreach($r in $roles){
        $row=Capture-SignalsN2 $Context $r duracion-adherido -Automatic
        Assert-LabelSignalsN2 $Context $r $row S1 '+ · INMÓVIL' '+'
    }
    foreach($r in $roles){
        $row=Capture-SignalsN2 $Context $r duracion-vencido -Automatic
        Assert-LabelSignalsN2 $Context $r $row S1 '' '' $false
        $frames=@(Rows-N2 $Context $r signals-frame | Where-Object detail -eq duracion)
        $duration=Measure-DurationSignalsN2 $frames S1
        Check-N2 $Context "$r-duracion-visible-4s" ($frames.Count -ge 3) $duration.passed `
            ("frames=$($frames.Count);fuente-local;tol=.3s;"+($duration | ConvertTo-Json -Compress))
    }
    # Contraste observado con neutralización ambiental, sin llamar métodos de neutralización.
    Prepare-N2 $Context sentinel S1 @(-4,0,46) -Yaw 0
    Prepare-N2 $Context sentinel S2 @(0,0,12) -Yaw 0
    Prepare-N2 $Context body M3 @(0,.5,10)
    foreach($r in $roles){Look-SignalsN2 $Context $r S2 1 -Watch impacto}
    Prepare-N2 $Context sentinel S2 @(0,0,12) -Yaw 0
    Impact-SignalsN2 $Context $Role
    foreach($r in $roles){
        try {
            $row=Capture-SignalsN2 $Context $r antes-impacto -Automatic
            Assert-LabelSignalsN2 $Context $r $row S2 '+ · INMÓVIL' '+'
        }catch {
            if(!$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')){throw}
            Check-N2 $Context "$r-antes-impacto-muestra" $false $false $_.Exception.Message
        }
    }
    foreach($r in $roles){
        try {
            $null=Wait-N2 $Context $r {param($s) (Body-N2 $s S2).ai -eq 'Neutralized'} 6
            $row=Capture-SignalsN2 $Context $r neutralizado -Automatic
            Assert-LabelSignalsN2 $Context $r $row S2 '' '' $false
            Check-N2 $Context "$r-inmovil-distinto-neutralizado" $true ((Body-N2 $row S2).ai -eq 'Neutralized' -and
                !(Body-N2 $row S2).adhered -and (Body-N2 $row S2).sign -eq 0) 'Antes: + · INMÓVIL; neutralizado: etiqueta vacía; impacto por caja'
        }catch {
            if(!$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')){throw}
            Check-N2 $Context "$r-neutralizado-muestra" $false $false $_.Exception.Message
        }
    }
    # Carril oeste: x=2 cruza M1 restaurada en (2,.5,10) y atasca la cápsula en z=9.10.
    foreach($r in @($Role)+@($roles | Where-Object {$_ -ne $Role})){
        # Observador mas alla de M4 (z=33), fuera del segmento de carga al ascender (S-9/51).
        $lastX=if($r -eq $Role){-3.5}else{-2.3};$lastZ=if($r -eq $Role){32.5}else{34}
        $route=@(@(-4,6),@(-4,16),@(-4,20),@(-3,20),@(-3,23.4),@(-3,28),@(-1.4,29.6),@(-1.4,31.6))
        # Bandeja_Receptor empieza en z=32.25, x=-1.5: salir primero a su lado oeste.
        if($r -ne $Role){$route+=,@(-2.3,31.6)}
        $route+=,@($lastX,$lastZ)
        Move-N2 $Context $r $route
    }
    # S1 vuelve a su patrulla tras la preparación anterior y derribó al operador en S-8.
    # Renovar solo su pose de fixture; sigue navegando y conserva todas sus reglas.
    Prepare-N2 $Context sentinel S1 @(-4,0,46) -Yaw 0
    foreach($r in $roles){Check-PositionSignalsN2 $Context $r ($r -eq $Role)}
    Moment-SignalsN2 $Context iman-fijo A 'IMÁN FIJO + · ∞' '+'
    $null=Solve-C1N2 $Context $Role M4
    Prepare-N2 $Context sentinel S1 @(-4,0,46) -Yaw 0
    Moment-SignalsN2 $Context unido M4 '− · UNIDO' '-' -1
    Check-PositionSignalsN2 $Context $Role
    $null=Remove-N2 $Context $Role M4
    Moment-SignalsN2 $Context separado M4 'METAL ○' metal
}
