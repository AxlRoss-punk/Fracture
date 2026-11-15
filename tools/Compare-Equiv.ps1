param([string]$Offline, [string]$HostCsv, [string]$ClientCsv, [string]$Output, [switch]$LibraryOnly)
# Campaña QA-ARN. Validación de CSV y cuatro estados extraídos de D-038; sin supuestos del laboratorio.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:EquivCases = @('T1','T2','T3','T4','T5','T6','T10','T12a','T12b','T12c','Quieto')
$script:EquivDurations = @{T1=51;T2=59;T3=73.5;T4=43;T5=36;T6=19.3;T10=45.2;T12a=60;T12b=60;T12c=60;Quieto=120}

function Convert-EquivNumber([object]$Value) {
    $n = 0.0
    if (![double]::TryParse([string]$Value, [Globalization.NumberStyles]::Float,
        [Globalization.CultureInfo]::InvariantCulture, [ref]$n) -or [double]::IsNaN($n) -or [double]::IsInfinity($n)) {
        throw "Numero invalido: $Value"
    }
    $n
}
function Merge-EquivStatus([string[]]$States) {
    if ($States -contains 'FALLA') { return 'FALLA' }
    if (!$States.Count -or $States -contains 'SIN EVIDENCIA') { return 'SIN EVIDENCIA' }
    if ($States -contains 'CONOCIDA') { return 'CONOCIDA' }
    'PASA'
}
function Equiv-Row($Pair, $Metric, $State, $Detail = '') {
    [pscustomobject]@{ Par=$Pair; Magnitud=$Metric; Resultado=$State; Detalle=$Detail }
}
function Import-Equiv($Path) {
    if (!$Path -or !(Test-Path -LiteralPath $Path)) { return @() }
    try { @(Import-Csv -LiteralPath $Path -Encoding UTF8) }
    catch { [pscustomobject]@{load_error=$_.Exception.Message} }
}
function Test-EquivData([object[]]$Rows, [string]$Role) {
    if (!$Rows.Count) { return 'CSV ausente/vacio' }
    if ($Rows[0].PSObject.Properties.Name -contains 'load_error') { return "CSV ilegible: $($Rows[0].load_error)" }
    $columns = 'schema,run,scenario,peer,role,scene,seq,epoch,t,tick,dt,type,event,actor,target,value,x,y,z,detail'.Split(',')
    foreach ($column in $columns) { if ($Rows[0].PSObject.Properties.Name -notcontains $column) { return "Falta columna $column" } }
    $sequence = 0.0; $time = -1.0; $epoch = -1.0
    $seen = [Collections.Generic.HashSet[string]]::new()
    $counts=@{}; $frameCount=0; $start=$null
    $numbers=[double[]]::new(8); $numericFields=@('seq','t','epoch','tick','dt','x','y','z')
    try {
        foreach ($row in $Rows) {
            if ($row.schema -cne '1' -or $row.role -cne $Role -or $row.scene -cne 'N1_Experimento' -or
                $row.run -cne $Rows[0].run -or $row.scenario -cne $Rows[0].scenario -or $row.peer -cne $Rows[0].peer -or
                $script:EquivCases -cnotcontains $row.scenario -or $script:EquivCases -cnotcontains $row.peer) { return 'Cabecera/rol/escena/guion incoherente' }
            if ($row.run -notmatch '^[\p{L}\p{Nd}_-]{1,80}$') { return 'Identificador de corrida invalido' }
            # Validar TODAS las filas, incluidas poses que luego no se comparan. Evitar millones de llamadas PS.
            for ($i=0; $i -lt $numericFields.Count; ++$i) {
                $value=$row.($numericFields[$i]); $n=0.0
                if (![double]::TryParse([string]$value,[Globalization.NumberStyles]::Float,
                    [Globalization.CultureInfo]::InvariantCulture,[ref]$n) -or [double]::IsNaN($n) -or [double]::IsInfinity($n)) {
                    return "Numero invalido: $value"
                }
                $numbers[$i]=$n
            }
            $q=$numbers[0]; $t=$numbers[1]; $e=$numbers[2]; $tick=$numbers[3]; $dt=$numbers[4]
            if ($row.event -in @('capsule_height','capsule_radius') -and (Convert-EquivNumber $row.value) -le 0) { return 'Capsula invalida' }
            if ($row.event -match '^(initial_)?(objective|victory|neutralized|downed|gravity)$' -and $row.value -notin @('0','1')) { return 'Estado booleano invalido' }
            if ($row.event -eq 'ability_used' -and $row.value -notin @('Push','Gravity')) { return 'Habilidad desconocida' }
            if ($row.event -eq 'ability_result' -and $row.value -notin @('Invalid','Accepted','NoTarget','Blocked','OutOfRange',
                'MissingCapability','Cooldown','DuplicateOrObsolete','ExcessiveMass','Downed','UnavailableBody')) { return 'Resultado desconocido' }
            if ($row.event -eq 'neutralized_cause' -and $row.value -notin @('Impact','Fall')) { return 'Causa de neutralizacion desconocida' }
            if ($row.event -eq 'downed_cause' -and $row.value -notin @('Sentinel','Fall')) { return 'Causa de derribo desconocida' }
            if ($q -ne $sequence + 1 -or $t -lt $time - 1e-6 -or $t -lt 0 -or $e -lt $epoch -or $e -ne [math]::Floor($e) -or
                $tick -lt 0 -or $tick -ne [math]::Floor($tick) -or $dt -le 0) { return 'Secuencia/reloj/dt invalido o duplicado' }
            if ($row.type -cnotin @('frame','event','pose')) { return 'Tipo CSV desconocido' }
            if ($row.type -eq 'frame') {
                ++$frameCount
                $fps=Convert-EquivNumber $row.value
                if ($fps -le 0 -or [math]::Abs($fps * $dt - 1) -gt 1e-5) { return 'FPS/dt incoherente' }
            }
            $eventName=[string]$row.event
            if (!$counts.ContainsKey($eventName)) { $counts[$eventName]=0 }
            ++$counts[$eventName]
            if ($row.event -eq 'run_start') { $start=$row }
            if ($row.event -in @('input_consumed','input_submitted')) {
                if (!$seen.Add("$e/$tick/$($row.event)/$($row.actor)")) { return 'Entrada duplicada por tick/actor' }
                if ($row.value -notin @('Push','Gravity') -or $row.detail -notmatch ';fire=[01];jump=[01];E=[01];R=[01]$') { return 'Entrada incompleta' }
            }
            $sequence=$q; $time=$t; $epoch=$e
        }
    } catch { return $_.Exception.Message }
    if ($counts['relay_incomplete']) { return 'Rele causal incompleto' }
    if ($counts['run_start'] -ne 1 -or $counts['run_end'] -ne 1 -or
        $Rows[-1].event -ne 'run_end' -or $counts['abort']) { return 'Corrida incompleta/abortada' }
    if ($Rows[-1].value -ne '1') { return 'Fin no confirmado' }
    if ($frameCount -lt 2 -or $counts['input_submitted'] -lt 2) {
        return 'Sin frames o entrada efectiva'
    }
    if ($Role -ne 'Cliente' -and $counts['input_consumed'] -lt 2) { return 'Sin entrada consumida por autoridad' }
    if ($start.detail -notmatch 'duration=([0-9.Ee+-]+)') { return 'Sin duracion declarada' }
    $duration=Convert-EquivNumber $Matches[1]
    $expected=$script:EquivDurations[$Rows[0].scenario]
    if ($Rows[0].scenario -eq 'Quieto') { $expected=$script:EquivDurations[$Rows[0].peer]+1 }
    if ([math]::Abs($duration-$expected) -gt .0001) { return 'Duracion no corresponde al catalogo' }
    if ((Convert-EquivNumber $Rows[-1].t) -lt $duration - .1) { return 'Fin prematuro' }
    ''
}
function Get-EquivActor($Rows, $Case) {
    if ($Rows[0].scenario -eq $Case) { return 'local' }
    if ($Rows[0].peer -eq $Case) { return 'peer' }
    ''
}
function Get-EquivViolations($Rows) {
    $a=$false; $b=$false; $won=$false; $lastEpoch=''
    $down=@{}
    foreach ($r in $Rows) {
        if ($r.epoch -ne $lastEpoch) { $a=$false; $b=$false; $won=$false; $lastEpoch=$r.epoch; $down=@{} }
        if ($r.event -eq 'error') { return 'Error de ejecucion registrado' }
        if ($r.event -in @('stage_wait','stage_wait_snapshot') -and $r.value -eq 'timeout') { return "Ventana de Centinela agotada: $($r.target)" }
        if ($r.event -in @('objective','initial_objective')) {
            if ($r.target -eq 'A') { $a=$r.value -eq '1' }; if ($r.target -eq 'B') { $b=$r.value -eq '1' }
        }
        if ($r.event -eq 'victory' -and $r.value -eq '1') {
            if (!$a -or !$b) { return 'Victoria sin A+B' }
            if ($won) { return 'Victoria duplicada en la misma epoca' }
            if ($down.Count -and @($down.Values | Where-Object { !$_ }).Count -eq 0) { return 'Victoria con todos derribados' }
            $won=$true
        }
        if ($r.event -in @('downed','initial_downed')) { $down[$r.actor]=$r.value -eq '1' }
        if ($won -and $r.event -eq 'ability_result' -and $r.value -eq 'Accepted') { return 'Habilidad aceptada tras victoria' }
    }
    ''
}
function Test-EquivMilestones($Rows, $Case, $Actor) {
    if (@($Rows | Where-Object { $_.event -in @('stage_wait','stage_wait_snapshot') -and $_.value -eq 'timeout' -and (!$_.actor -or $_.actor -eq $Actor) }).Count) {
        return 'FALLA: timeout de ventana de Centinela'
    }
    $issues=[Collections.Generic.List[string]]::new()
    $events=@($Rows | Where-Object { $_.type -eq 'event' -and (!$_.actor -or $_.actor -eq $Actor) })
    $initial=@($Rows | Where-Object { $_.epoch -eq '0' -and $_.event -eq 'initial_objective' -and $_.value -eq '0' })
    if (@($initial | Select-Object -ExpandProperty target -Unique).Count -ne 2) { $issues.Add('A+B iniciales a cero') }
    if (@($Rows | Where-Object { $_.epoch -eq '0' -and $_.event -eq 'initial_victory' -and $_.value -eq '0' }).Count -ne 1) { $issues.Add('sin victoria inicial') }
    if (@($Rows | Where-Object { $_.epoch -eq '0' -and $_.event -eq 'initial_neutralized' -and $_.value -eq '0' } |
        Select-Object -ExpandProperty target -Unique).Count -ne 2) { $issues.Add('2 Centinelas iniciales activos') }
    if (@($Rows | Where-Object { $_.epoch -eq '0' -and $_.event -eq 'body_pose' } |
        Select-Object -ExpandProperty target -Unique).Count -ne 5) { $issues.Add('catalogo de 5 cajas') }
    $objectives=@($events | Where-Object { $_.event -eq 'objective' -and $_.value -eq '1' })
    $wins=@($events | Where-Object { $_.event -eq 'victory' -and $_.value -eq '1' })
    $results=@($events | Where-Object event -eq 'ability_result')
    $accepted=@($results | Where-Object value -eq 'Accepted')
    $inputs=@($Rows | Where-Object { $_.event -in @('input_submitted','input_consumed') -and $_.actor -eq $Actor })
    # El cliente no posee todos los eventos autoritativos: esa ausencia es explicita, nunca se reconstruye como exito.
    switch ($Case) {
        { $_ -in @('T1','T2','T3','T10','T12a') } {
            if (@($objectives | Select-Object -ExpandProperty target -Unique).Count -ne 2) { $issues.Add('activaciones A+B') }
            if (!$wins.Count) { $issues.Add('victoria') }
        }
    }
    if ($Case -in @('T1','T12a')) {
        if (@($inputs | Where-Object { $_.value -eq 'Gravity' -and $_.detail -match ';fire=1;' }).Count) { return 'FALLA: gravedad en ruta solo empuje' }
        if (@($accepted | Where-Object detail -match 'ability=Push;').Count -lt 3) { $issues.Add('3 empujes aceptados C1/C2/C3') }
        foreach ($box in @('C1','C2','C3')) {
            if (!@($accepted | Where-Object { $_.detail -match 'ability=Push;' -and $_.detail -match "logical_target=$box;" }).Count) { $issues.Add("empuje sobre $box") }
        }
        if (!@($events | Where-Object { $_.event -eq 'neutralized_cause' -and $_.value -eq 'Impact' -and $_.detail -match 'impactor_logical=C2;' }).Count) { $issues.Add('neutralizacion por Impact con C2') }
    }
    if ($Case -eq 'T2') {
        if ($objectives.Count -ge 2 -and ($objectives[0].target -ne 'B' -or $objectives[1].target -ne 'A')) { return 'FALLA: orden distinto de B,A' }
        if (@($events | Where-Object { $_.event -eq 'neutralized' -and $_.value -eq '1' }).Count) { return 'FALLA: Centinela neutralizado en evasion' }
    }
    if ($Case -in @('T3','T12b')) {
        foreach ($kind in @('Push','Gravity')) {
            $count=@($accepted | Where-Object detail -match "ability=$kind;").Count
            $minimum=1; if ($Case -eq 'T12b') { $minimum=10 }
            if ($count -lt $minimum) { $issues.Add("$minimum $kind aceptados") }
        }
        if (!@($events | Where-Object { $_.event -eq 'gravity' -and $_.value -eq '1' }).Count -or
            !@($events | Where-Object { $_.event -eq 'gravity' -and $_.value -eq '0' }).Count) { $issues.Add('gravedad activa y restaurada') }
        if ($Case -eq 'T3' -and !@($events | Where-Object { $_.event -eq 'neutralized_cause' -and $_.value -eq 'Fall' }).Count) { $issues.Add('neutralizacion por Fall') }
    }
    if ($Case -in @('T4','T12c')) {
        $minimum=5; if ($Case -eq 'T12c') { $minimum=4 }
        if (@($events | Where-Object event -eq 'recovered').Count -lt $minimum) { $issues.Add("$minimum recuperaciones confirmadas") }
        if ($Case -eq 'T4' -and @($events | Where-Object event -eq 'recovered' | Select-Object -ExpandProperty target -Unique).Count -ne 5) { $issues.Add('5 cajas distintas recuperadas') }
        if ($accepted.Count -lt $minimum) { $issues.Add("$minimum habilidades aceptadas") }
    }
    if ($Case -in @('T5','T12c')) {
        $minimum=2; if ($Case -eq 'T12c') { $minimum=4 }
        if (@($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '1' }).Count -lt $minimum -or
            @($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '0' }).Count -lt $minimum) { $issues.Add("$minimum derribos/reapariciones") }
        if (!@($events | Where-Object event -eq 'downed_cause').Count) { $issues.Add('causa de derribo') }
        if ($Case -eq 'T5' -and !@($events | Where-Object { $_.event -eq 'checkpoint' -and $_.value -eq '2' }).Count) { $issues.Add('CP1 adquirido') }
    }
    if ($Case -eq 'T6') {
        if (@($events | Where-Object { $_.event -eq 'retry' -and $_.value -eq '1' }).Count -ne 3) { $issues.Add('3 pulsaciones R recibidas') }
        if (@($events | Where-Object event -eq 'restart').Count -ne 1) { $issues.Add('un reinicio global') }
        if (!@($events | Where-Object event -eq 'respawn_checkpoint').Count) { $issues.Add('retorno individual de R intermedia') }
    }
    if ($Case -eq 'T10') {
        foreach ($stage in @('salida_0','salida_1','acciones_tras_victoria','R_tras_victoria')) {
            if (!@($events | Where-Object { $_.event -eq 'stage' -and $_.target -eq $stage }).Count) { $issues.Add("etapa $stage") }
        }
        if (@($events | Where-Object event -eq 'restart').Count -ne 1) { $issues.Add('R tras victoria') }
    }
    if ($issues.Count) { return 'SIN EVIDENCIA: ' + ($issues -join ', ') }
    'PASA'
}
function Compare-EquivSequence($A, $B, $ActorA, $ActorB, [bool]$NetworkPair) {
    $names=@('objective','victory','neutralized','downed','gravity','restart')
    $left=@($A | Where-Object { $_.event -in $names -and (!$_.actor -or $_.actor -eq $ActorA) -and
        ($_.event -notin @('objective','neutralized') -or $_.value -eq '1') })
    $right=@($B | Where-Object { $_.event -in $names -and (!$_.actor -or $_.actor -eq $ActorB) -and
        ($_.event -notin @('objective','neutralized') -or $_.value -eq '1') })
    if (!$left.Count -or !$right.Count) { return 'SIN EVIDENCIA' }
    if ($left.Count -ne $right.Count) {
        if ($NetworkPair -and $right.Count -lt $left.Count) { return 'SIN EVIDENCIA' }
        return 'FALLA'
    }
    $dtA=($A | Where-Object type -eq 'event' | Select-Object -First 1).dt
    $dtB=($B | Where-Object type -eq 'event' | Select-Object -First 1).dt
    $tau=[math]::Max(.05, 2 * [math]::Max((Convert-EquivNumber $dtA),(Convert-EquivNumber $dtB)))
    if ($NetworkPair) { $tau=.5 + $tau }
    for ($i=0; $i -lt $left.Count; ++$i) {
        $x=$left[$i]; $y=$right[$i]
        if ("$($x.event)/$($x.target)/$($x.value)" -cne "$($y.event)/$($y.target)/$($y.value)") { return 'FALLA' }
        $tx=Convert-EquivNumber $x.t; $ty=Convert-EquivNumber $y.t
        if ($NetworkPair) { $tx=(Convert-EquivNumber $x.tick)*(Convert-EquivNumber $x.dt); $ty=(Convert-EquivNumber $y.tick)*(Convert-EquivNumber $y.dt) }
        if ([math]::Abs($tx-$ty) -gt $tau) { return 'FALLA' }
    }
    'PASA'
}
function Compare-EquivCapsule($A, $B, $Metric, [bool]$NetworkPair) {
    $a=@($A | Where-Object event -eq $Metric); $b=@($B | Where-Object event -eq $Metric)
    if (!$a.Count -or !$b.Count) { return 'SIN EVIDENCIA' }
    $x=Convert-EquivNumber $a[0].value; $y=Convert-EquivNumber $b[0].value
    if ([math]::Abs($x-$y) -le .00001) { return 'PASA' }
    if (!$NetworkPair) {
        $offline=1.8; $network=2.0
        if ($Metric -eq 'capsule_radius') { $offline=.35; $network=.5 }
        if ([math]::Abs($x-$offline) -le .00001 -and [math]::Abs($y-$network) -le .00001) { return 'CONOCIDA' }
    }
    'FALLA'
}
function Get-EquivFrames($Rows, [string]$Case='') {
    if (!$Case) { $Case=$Rows[0].scenario; if ($Case -eq 'Quieto') { $Case=$Rows[0].peer } }
    $frames=@($Rows | Where-Object type -eq 'frame')
    if (!$frames.Count) { return 'SIN EVIDENCIA: sin frames' }
    $values=@($frames | ForEach-Object { Convert-EquivNumber $_.dt } | Sort-Object)
    $sum=($values | Measure-Object -Sum).Sum
    $focused=@($frames | Where-Object detail -match '(^|;)focus=1(;|$)').Count
    $duration=(Convert-EquivNumber $frames[-1].t)-(Convert-EquivNumber $frames[0].t)
    $state='PASA'; if ($Case -like 'T12*' -and ($duration -lt 59.5 -or $focused -ne $frames.Count)) { $state='SIN EVIDENCIA' }
    if ([math]::Abs($sum-$duration) -gt [math]::Max(.2,2*$values[-1])) { $state='SIN EVIDENCIA' }
    "$state`: frames=$($frames.Count); ventana_s=$duration; FPS=$([math]::Round($frames.Count/$sum,2)); p95_ms=$([math]::Round(1000*$values[[math]::Ceiling(.95*$values.Count)-1],3)); foco=$focused/$($frames.Count); sin umbral FPS"
}
function Get-EquivStablePose($Rows,$Event,$Target,$Actor,[bool]$Network,[double]$End) {
    if ($null -eq $Rows) { return $null }
    function Pose-Time($row) {
        if ($Network) { return (Convert-EquivNumber $row.tick)*(Convert-EquivNumber $row.dt) }
        Convert-EquivNumber $row.t
    }
    $samples=@($Rows | Where-Object { $_.event -eq $Event -and $_.target -eq $Target -and $_.actor -eq $Actor -and
        (Pose-Time $_) -le $End+1e-7 })
    if ($samples.Count -lt 3) { return $null }
    $last=$samples[-1]
    $time=Pose-Time $last
    $dt=Convert-EquivNumber $last.dt
    if ($dt -le 0 -or $End-$time -gt $dt+1e-7) { return $null } # no usar poses obsoletas
    $first=$samples.Count-1
    while ($first -gt 0 -and (Pose-Time $samples[$first]) -gt $time-.25+1e-7) { --$first }
    if ((Pose-Time $samples[$first]) -gt $time-.25+1e-7) { return $null }
    # Toda la ventana debe pertenecer a una época y tener una muestra por paso.
    # Comparar su diámetro impide aprobar una ida/vuelta o una oscilación por sus extremos.
    for ($i=$first; $i -lt $samples.Count; ++$i) {
        if ($samples[$i].epoch -cne $last.epoch) { return $null }
        if ($i -gt $first) {
            $gap=(Pose-Time $samples[$i])-(Pose-Time $samples[$i-1])
            $cadence=[math]::Max((Convert-EquivNumber $samples[$i].dt),(Convert-EquivNumber $samples[$i-1].dt))
            if ($gap -le 0 -or $gap -gt $cadence+1e-7) { return $null }
        }
        for ($j=$first; $j -lt $i; ++$j) {
            $distance=0.0
            foreach ($axis in @('x','y','z')) {
                $d=(Convert-EquivNumber $samples[$i].$axis)-(Convert-EquivNumber $samples[$j].$axis); $distance+=$d*$d
            }
            if ($distance -gt .02*.02+1e-10) { return $null }
        }
    }
    $last
}
function Test-EquivPosition($A,$B,[bool]$KnownFeet) {
    if ($null -eq $A -or $null -eq $B) { return 'SIN EVIDENCIA' }
    foreach ($axis in @('x','z')) {
        if ([math]::Abs((Convert-EquivNumber $A.$axis)-(Convert-EquivNumber $B.$axis)) -gt .1+1e-7) { return 'FALLA' }
    }
    $dy=(Convert-EquivNumber $B.y)-(Convert-EquivNumber $A.y)
    if ([math]::Abs($dy) -le .05+1e-7) { return 'PASA' }
    if ($KnownFeet -and [math]::Abs($dy-.1) -le .05+1e-7) { return 'CONOCIDA' }
    'FALLA'
}
function New-EquivData([object[]]$Rows,[string]$Role) {
    $validation=Test-EquivData $Rows $Role
    if ($validation) { return [pscustomobject]@{Validation=$validation;Role=$Role} }
    $events=[Collections.Generic.List[object]]::new(); $frames=[Collections.Generic.List[object]]::new()
    $poses=@{}; $catalog=@{}
    foreach ($row in $Rows) {
        # Conservar también nombres semánticos con un type inesperado: las reglas originales
        # consultan event, y no deben perder un error/estado solo por estar etiquetado como pose.
        if ($row.type -eq 'event' -or $row.event -notin @('frame','body_pose','player_pose','sentinel_pose')) { $events.Add($row) }
        if ($row.type -eq 'frame') { $frames.Add($row) }
        if ($row.event -in @('body_pose','player_pose')) {
            $key="$($row.event)/$($row.target)/$($row.actor)"
            if (!$poses.ContainsKey($key)) { $poses[$key]=[Collections.Generic.List[object]]::new() }
            $poses[$key].Add($row)
            if ($row.event -eq 'body_pose' -and $row.epoch -eq '0') { $catalog[$row.target]=$row }
        }
    }
    [pscustomobject]@{Validation='';Role=$Role;First=$Rows[0];Last=$Rows[-1];Events=$events.ToArray();
        Evidence=($events.ToArray()+@($catalog.Values));Frames=$frames.ToArray();Poses=$poses}
}
function Compare-EquivData([object[]]$A, [object[]]$B, [string]$RoleA='Offline', [string]$RoleB='Host') {
    Compare-EquivPrepared (New-EquivData $A $RoleA) (New-EquivData $B $RoleB)
}
function Compare-EquivPrepared($PreparedA,$PreparedB) {
    $RoleA=$PreparedA.Role; $RoleB=$PreparedB.Role
    $pair="$RoleA-$RoleB"; $network=$RoleA -eq 'Host' -and $RoleB -eq 'Cliente'
    $va=$PreparedA.Validation; $vb=$PreparedB.Validation
    if ($va -or $vb) { Equiv-Row $pair 'integridad' 'SIN EVIDENCIA' "$va | $vb"; return }
    $A=$PreparedA.Events; $B=$PreparedB.Events
    if ($A[0].run -cne $B[0].run) { Equiv-Row $pair 'identidad' 'SIN EVIDENCIA' 'run distintos'; return }
    $case=$A[0].scenario
    if ($case -eq 'Quieto') { $case=$A[0].peer }
    $actorA=Get-EquivActor $A $case; $actorB=Get-EquivActor $B $case
    if (!$actorA -or !$actorB -or $case -eq 'Quieto') { Equiv-Row $pair 'guion' 'SIN EVIDENCIA' 'Sin operador del mismo caso'; return }
    Equiv-Row $pair 'integridad' 'PASA' "caso=$case"
    foreach ($data in @(@{Data=$PreparedA;Actor=$actorA},@{Data=$PreparedB;Actor=$actorB})) {
        $role=$data.Data.Role
        $violation=Get-EquivViolations $data.Data.Events
        $state='PASA'; if ($violation) { $state='FALLA' }
        Equiv-Row $pair "reglas_$role" $state $violation
        $milestones=Test-EquivMilestones $data.Data.Evidence $case $data.Actor
        $state=($milestones -split ':',2)[0]
        Equiv-Row $pair "hitos_$role" $state $milestones
        $frame=Get-EquivFrames $data.Data.Frames $case
        Equiv-Row $pair "frames_$role" ($frame -split ':',2)[0] $frame
    }
    Equiv-Row $pair 'secuencia_eventos' (Compare-EquivSequence $A $B $actorA $actorB $network) 'Orden, identidad y tiempo; no igualar trayectorias por fuerza'
    foreach ($metric in @('capsule_height','capsule_radius')) {
        Equiv-Row $pair $metric (Compare-EquivCapsule $A $B $metric $network) 'D-041.5: solo 1.8/2 y 0.35/0.5'
    }
    $end=$script:EquivDurations[$case]-.5
    $endA=$end; $endB=$end
    # Con esperas explícitas, tomar la misma ventana final asentada respecto al fin real de cada guion.
    # t incluye la espera; no restarla de secuencias ni ampliar tolerancias de equivalencia.
    if (@($A | Where-Object event -eq 'stage_wait').Count) { $endA=(Convert-EquivNumber $PreparedA.Last.t)-.5 }
    if (@($B | Where-Object event -eq 'stage_wait').Count) { $endB=(Convert-EquivNumber $PreparedB.Last.t)-.5 }
    if ($network) { $end=[math]::Min((Convert-EquivNumber $A[-1].tick)*(Convert-EquivNumber $A[-1].dt),
        (Convert-EquivNumber $B[-1].tick)*(Convert-EquivNumber $B[-1].dt))-.5; $endA=$end; $endB=$end }
    foreach ($target in @('C1','C2','C3','C4','C5')) {
        $x=Get-EquivStablePose $PreparedA.Poses["body_pose/$target/"] 'body_pose' $target '' $network $endA
        $y=Get-EquivStablePose $PreparedB.Poses["body_pose/$target/"] 'body_pose' $target '' $network $endB
        Equiv-Row $pair "pose_$target" (Test-EquivPosition $x $y $false) 'Solo pose asentada >=0.25 s; 0.1 m X/Z, 0.05 m Y'
    }
    $x=Get-EquivStablePose $PreparedA.Poses["player_pose//$actorA"] 'player_pose' '' $actorA $network $endA
    $y=Get-EquivStablePose $PreparedB.Poses["player_pose//$actorB"] 'player_pose' '' $actorB $network $endB
    Equiv-Row $pair 'pose_pies' (Test-EquivPosition $x $y (!$network)) 'D-041.5: +0.1 +/-0.05 m Y solo Offline-red'
    foreach ($data in @(@{Rows=$A;Role=$RoleA},@{Rows=$B;Role=$RoleB})) {
        $state='PASA'; if (@($data.Rows | Where-Object event -in @('qa_teleport','qa_body_place')).Count) { $state='SIN EVIDENCIA' }
        Equiv-Row $pair "recorrido_continuo_$($data.Role)" $state 'Con preparacion artificial solo se validan microcasos'
    }
    # Causas/confirmaciones se comparan aparte de snapshots. Fusion no replica todos estos eventos.
    foreach ($metric in @('ability_used','ability_result','neutralized_cause','downed_cause','checkpoint','recovered')) {
        $x=@($A | Where-Object { $_.event -eq $metric -and (!$_.actor -or $_.actor -eq $actorA) })
        $y=@($B | Where-Object { $_.event -eq $metric -and (!$_.actor -or $_.actor -eq $actorB) })
        $state='SIN EVIDENCIA'
        if ($x.Count -and $y.Count) {
            $state='PASA'
            if ($x.Count -ne $y.Count) { $state='FALLA' }
            else { for ($i=0;$i -lt $x.Count;++$i) {
                if ("$($x[$i].target)/$($x[$i].value)" -cne "$($y[$i].target)/$($y[$i].value)") { $state='FALLA' }
            } }
        }
        Equiv-Row $pair $metric $state 'Evento autoritativo; no inferir causa ni recuperacion a partir de pose'
    }
    foreach ($caseManual in @('T7','T8','T9','T11','T10_simultaneo','T4_origen_ocupado','T5_poses_ocupadas','usuario_dos_laptops')) {
        Equiv-Row $pair $caseManual 'SIN EVIDENCIA' 'Requiere acta de usuario/dos procesos o preparacion dedicada'
    }
}
if ($LibraryOnly) { return }
$a=New-EquivData @(Import-Equiv $Offline) 'Offline'
$b=New-EquivData @(Import-Equiv $HostCsv) 'Host'
$c=New-EquivData @(Import-Equiv $ClientCsv) 'Cliente'
$report=@(Compare-EquivPrepared $a $b) + @(Compare-EquivPrepared $b $c) + @(Compare-EquivPrepared $a $c)
if ($Output) {
    $report | Export-Csv -LiteralPath $Output -NoTypeInformation -Encoding UTF8
    $report | Format-Table -AutoSize
} else { $report }
# No exit del shell del llamador: Run-N1Qa decide su salida y conserva informe con estados incompletos.
