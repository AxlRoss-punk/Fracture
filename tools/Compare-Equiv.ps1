param([string]$Offline, [string]$HostCsv, [string]$ClientCsv, [string]$Output, [switch]$LibraryOnly,
    [string]$ToolsDirectory=$PSScriptRoot)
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
function Import-EquivData($Path, [string]$Role) {
    if (!('Fracture.EquivTool.Csv' -as [type])) {
        $directory=$ToolsDirectory
        if (!$directory) { $directory=Join-Path $PWD 'tools' }
        Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $directory 'EquivCsv.cs')))
    }
    [Fracture.EquivTool.Csv]::Read($Path,$Role)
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
    if ($counts['abort']) { return 'Corrida abortada: '+($Rows | Where-Object event -eq 'abort' | Select-Object -First 1).detail }
    if ($counts['run_start'] -ne 1 -or $counts['run_end'] -ne 1 -or
        $Rows[-1].event -ne 'run_end') { return 'Corrida incompleta: falta cierre unico run_start/run_end' }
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
        if (@($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '1' }).Count) { return 'FALLA: derribo durante evasion' }
    }
    if ($Case -in @('T3','T12b')) {
        foreach ($kind in @('Push','Gravity')) {
            $count=@($accepted | Where-Object detail -match "ability=$kind;").Count
            $minimum=1; if ($Case -eq 'T12b') { $minimum=10 }
            if ($count -lt $minimum) { $issues.Add("$minimum $kind aceptados") }
        }
        if (!@($events | Where-Object { $_.event -eq 'gravity' -and $_.value -eq '1' }).Count -or
            !@($events | Where-Object { $_.event -eq 'gravity' -and $_.value -eq '0' }).Count) { $issues.Add('gravedad activa y restaurada') }
        if ($Case -eq 'T3' -and !@($events | Where-Object { $_.event -eq 'neutralized_cause' -and $_.target -eq 'S1' -and $_.value -eq 'Fall' }).Count) { $issues.Add('neutralizacion de S1 por Fall') }
        if ($Case -eq 'T12b') {
            # Diez pares del mismo cuerpo y cada restauración observada; un agregado no
            # acredita pares alternados ni el último efecto si el CSV termina antes de vencer.
            $pairs=@($accepted | Where-Object { $_.detail -match 'logical_target=C1;' })
            if ($pairs.Count -ne 20) { $issues.Add('10 pares gravedad/empuje sobre C1') }
            else {
                for ($i=0; $i -lt 20; ++$i) {
                    $kind='Gravity'; if ($i % 2) { $kind='Push' }
                    if ($pairs[$i].detail -notmatch "ability=$kind;" -or $pairs[$i].target -cne $pairs[0].target) {
                        return 'FALLA: pares T12b desordenados o sobre cuerpos distintos'
                    }
                }
                foreach ($value in @('1','0')) {
                    if (@($events | Where-Object { $_.event -eq 'gravity' -and $_.target -ceq $pairs[0].target -and $_.value -eq $value }).Count -ne 10) {
                        $issues.Add('10 activaciones y 10 restauraciones de gravedad T12b'); break
                    }
                }
                $gravity=@($events | Where-Object { $_.event -eq 'gravity' -and $_.target -ceq $pairs[0].target })
                if ($gravity.Count -eq 20) { for ($i=0; $i -lt 20; ++$i) {
                    $value='1'; if ($i % 2) { $value='0' }
                    if ($gravity[$i].value -cne $value) { return 'FALLA: activacion/restauracion T12b desordenada' }
                } }
            }
        }
    }
    if ($Case -in @('T4','T12c')) {
        $minimum=5; if ($Case -eq 'T12c') { $minimum=4 }
        if (@($events | Where-Object event -eq 'recovered').Count -lt $minimum) { $issues.Add("$minimum recuperaciones confirmadas") }
        if ($Case -eq 'T4' -and @($events | Where-Object event -eq 'recovered' | Select-Object -ExpandProperty target -Unique).Count -ne 5) { $issues.Add('5 cajas distintas recuperadas') }
        if ($accepted.Count -lt $minimum) { $issues.Add("$minimum habilidades aceptadas") }
        if ($Case -eq 'T4' -and @($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '1' }).Count) { return 'FALLA: derribo durante recuperacion de cajas' }
        if ($Case -eq 'T4') {
            foreach ($box in @('C1','C2','C3','C4','C5')) {
                if (!@($accepted | Where-Object { $_.detail -match 'ability=Push;' -and $_.detail -match "logical_target=$box;" }).Count) { $issues.Add("expulsion de $box con empuje") }
            }
            if (@($events | Where-Object { $_.event -eq 'recovered' -and $_.value -eq 'BelowVolume' } |
                Select-Object -ExpandProperty target -Unique).Count -ne 5) { $issues.Add('5 recuperaciones BelowVolume distintas') }
        }
    }
    if ($Case -in @('T5','T12c')) {
        $minimum=2; if ($Case -eq 'T12c') { $minimum=4 }
        if (@($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '1' }).Count -lt $minimum -or
            @($events | Where-Object { $_.event -eq 'downed' -and $_.value -eq '0' }).Count -lt $minimum) { $issues.Add("$minimum derribos/reapariciones") }
        if (!@($events | Where-Object event -eq 'downed_cause').Count) { $issues.Add('causa de derribo') }
        if ($Case -eq 'T5' -and !@($events | Where-Object { $_.event -eq 'checkpoint' -and $_.value -eq '2' }).Count) { $issues.Add('CP1 adquirido') }
        if ($Case -eq 'T5') {
            $causes=@($events | Where-Object event -eq 'downed_cause' | Select-Object -ExpandProperty value)
            $respawns=@($events | Where-Object event -eq 'respawn_checkpoint' | Select-Object -ExpandProperty value)
            if ($causes.Count -gt 3 -or ($causes.Count -eq 3 -and ($causes -join ',') -cne 'Fall,Fall,Sentinel')) { return 'FALLA: T5 exige Fall,Fall,Sentinel sin capturas adicionales' }
            if ($respawns.Count -gt 3 -or ($respawns.Count -eq 3 -and ($respawns -join ',') -cne '1,2,2')) { return 'FALLA: reapariciones T5 distintas de CP0,CP1,CP1' }
            if ($causes.Count -lt 3 -or $respawns.Count -lt 3) { $issues.Add('3 causas/reapariciones T5 confirmadas') }
            if (!@($objectives | Where-Object target -eq 'A').Count) { $issues.Add('A activado antes de CP1') }
            if (@($events | Where-Object { $_.event -eq 'objective' -and $_.target -eq 'A' -and $_.value -eq '0' }).Count) { return 'FALLA: A perdido tras reaparicion T5' }
        }
        if ($Case -eq 'T12c') {
            $causes=@($events | Where-Object event -eq 'downed_cause')
            $respawns=@($events | Where-Object event -eq 'respawn_checkpoint')
            $recoveries=@($events | Where-Object event -eq 'recovered')
            if ($causes.Count -gt 4 -or @($causes | Where-Object value -ne 'Fall').Count -or $respawns.Count -gt 4 -or
                $recoveries.Count -gt 4 -or @($recoveries | Where-Object value -ne 'BelowVolume').Count) {
                return 'FALLA: T12c exige 4 BelowVolume y 4 Fall/reapariciones sin capturas adicionales'
            }
            if ($causes.Count -ne 4 -or $respawns.Count -ne 4 -or $recoveries.Count -ne 4) { $issues.Add('4 recuperaciones BelowVolume y 4 Fall/reapariciones confirmadas') }
            $pushes=@($accepted | Where-Object { $_.detail -match 'ability=Push;' -and $_.detail -match 'logical_target=C2;' })
            if ($pushes.Count -ne 4) { $issues.Add('4 empujes aceptados sobre C2') }
            elseif (@($recoveries | Where-Object { $_.target -cne $pushes[0].target }).Count) { return 'FALLA: T12c recupera otro cuerpo' }
        }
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
function Get-EquivField($Row, [string]$Name) {
    $fields=[regex]::Matches($Row.detail, ('(^|;)'+[regex]::Escape($Name)+'=([0-9.Ee+-]+)(?=;|$)'))
    if (!$fields.Count) { return $null }
    try {
        $value=Convert-EquivNumber $fields[0].Groups[2].Value
        foreach ($field in $fields) { if ((Convert-EquivNumber $field.Groups[2].Value) -ne $value) { return $null } }
    } catch { return $null }
    $value
}
function Get-EquivSourceEpoch($Row) {
    $source=Get-EquivField $Row 'source_epoch'
    if ($null -ne $source) {
        if ($source -lt 0 -or $source -ne [math]::Floor($source)) { return 'INVALID' }
        return [string]$source
    }
    if ($Row.detail -match '(^|;)source_epoch=') { return 'INVALID' }
    [string]$Row.epoch
}
function Get-EquivWaitPlan([string]$Case) {
    # Comienzos nominales del catálogo C#: no se ajustan a los eventos que se comparan.
    switch ($Case) {
        { $_ -in @('T1','T12a') } { return [ordered]@{C2_impacto=12;B=25} }
        'T2' { return [ordered]@{B=21;A_despues_B=46;salida_evasion=54} }
        'T3' { return [ordered]@{S_gravedad=17;S_empuje_vacio=18.5;B=47.5} }
        'T4' { return [ordered]@{expulsar_seguro_C1=0;expulsar_seguro_C2=8;expulsar_seguro_C3=16;
            expulsar_seguro_C4_gravedad=24;expulsar_seguro_C4=25.5;expulsar_seguro_C5_gravedad=33.5;expulsar_seguro_C5=35} }
        'T5' { return [ordered]@{captura=28} }
        'T10' { return [ordered]@{B=12} }
        'T12c' { return [ordered]@{expulsar_seguro_ciclo_0=0;expulsar_seguro_ciclo_1=15;expulsar_seguro_ciclo_2=30;expulsar_seguro_ciclo_3=45} }
    }
    [ordered]@{}
}
function New-EquivClock($Rows, $Actor, [string]$Case) {
    if (@($Rows | Where-Object { $_.event -eq 'stage_wait_snapshot' -and $_.actor -eq $Actor -and $_.value -eq 'timeout' }).Count) { return $null }
    $routeNames=@('route_wait','route_departure','route_window')
    $hasRoute=@($Rows | Where-Object { $_.event -in $routeNames -and $_.actor -eq $Actor }).Count -gt 0
    $continuous=$Case -ceq 'T1' -and @($Rows | Where-Object {
        $_.event -eq 'run_start' -and $_.detail -cmatch '(^|;)teleport=False(;|$)' }).Count -eq 1
    if ($hasRoute -and !$continuous) { return $null }
    $plan=[Collections.Generic.List[object]]::new()
    if ($continuous) {
        if (@($Rows | Where-Object event -in @('qa_teleport','qa_body_place')).Count) { return $null }
        # T1 continuo pausa el guion al caminar y al esperar ventanas observadas. Su B dura
        # 2 s y NO emite stage_wait/B. Exigir el catálogo completo evita deducir esperas de
        # eventos de juego o de filas perdidas. Los límites son los del arnés, no tolerancias.
        $stages=[ordered]@{C1=0;rodeo_Z1=3;Z2=8;C2_impacto=12;rodeo_Z2=14;A=18;CP1=20;C3=22;rodeo_Z3=24;B=25;salida=27}
        $clocks=@($Rows | Where-Object { $_.event -eq 'qa_clock' -and $_.actor -eq $Actor })
        if ($clocks.Count -ne $stages.Count) { return $null }
        $index=0
        foreach ($stage in $stages.Keys) {
            $clock=$clocks[$index]
            $logical=Get-EquivField $clock 'logical_t'; $dt=Get-EquivField $clock 'source_dt'
            if ($clock.target -cne $stage -or $clock.value -cne [string]$index -or
                (Get-EquivSourceEpoch $clock) -ne '0' -or $null -eq $logical -or $null -eq $dt -or $dt -le 0 -or
                [math]::Abs($logical-$stages[$stage]) -gt 2*$dt) { return $null }
            ++$index
            if ($stage -eq 'C2_impacto') { $plan.Add(@{Name='route_departure';Stage=$stage;Logical=$stages[$stage];Limit=16;Crossing=$false}) }
            if ($stage -eq 'B') { $plan.Add(@{Name='route_wait';Stage=$stage;Logical=$stages[$stage];Limit=21;Crossing=$true}) }
            $plan.Add(@{Name='route_wait';Stage=$stage;Logical=$stages[$stage];Limit=12;Crossing=$false})
            if ($stage -eq 'C2_impacto') { $plan.Add(@{Name='stage_wait';Stage=$stage;Logical=$stages[$stage];Limit=16;Crossing=$false}) }
            if ($stage -eq 'C3') {
                # El apuntado puede cerrar y reabrir la ventana. Cada par debe estar completo;
                # el plazo de 21 s es absoluto desde el primer waiting, incluso al reabrirse.
                $windows=@($Rows | Where-Object { $_.event -eq 'route_window' -and $_.actor -eq $Actor })
                if (!$windows.Count -or $windows.Count % 2) { return $null }
                for ($j=0; $j -lt $windows.Count/2; ++$j) {
                    $plan.Add(@{Name='route_window';Stage=$stage;Logical=$stages[$stage];Limit=21;Crossing=$false})
                }
            }
        }
    } else {
        $preparedPlan=Get-EquivWaitPlan $Case
        # g3 declara la nueva preparación en run_start. Conservar la lectura de CSV
        # históricos; en una corrida nueva la pareja Z1 es obligatoria y verificable.
        if ($Case -in @('T1','T12a') -and @($Rows | Where-Object {
            $_.event -eq 'run_start' -and $_.detail -cmatch '(^|;)teleport_z1_window=required(;|$)' }).Count) {
            $preparedPlan=[ordered]@{rodeo_Z1=3;C2_impacto=12;B=25}
        }
        # g4 protege también el primer empuje de la colisión incidental con S3.
        # Solo descontar la espera declarada y completa; c12 conserva su resultado original.
        if (@($Rows | Where-Object { $_.event -eq 'run_start' -and
            $_.detail -cmatch '(^|;)teleport_c1_window=required(;|$)' }).Count) {
            if ($Case -notin @('T1','T12a') -or !$preparedPlan.Contains('rodeo_Z1')) { return $null }
            $preparedPlan=[ordered]@{C1=0;rodeo_Z1=3;C2_impacto=12;B=25}
        }
        foreach ($stage in $preparedPlan.Keys) {
            $limit=16; if ($stage -in @('B','A_despues_B','salida_evasion')) { $limit=21 }
            if ($stage -in @('C1','rodeo_Z1')) { $limit=32 }
            $plan.Add(@{Name='stage_wait';Stage=$stage;Logical=$preparedPlan[$stage];Limit=$limit;Crossing=$false})
        }
    }
    $waits=@($Rows | Where-Object { $_.actor -eq $Actor -and
        ($_.event -eq 'stage_wait' -or ($continuous -and $_.event -in $routeNames)) })
    if ($waits.Count -ne 2*$plan.Count) { return $null }
    $intervals=[Collections.Generic.List[object]]::new(); $n=0
    $windowStart=$null
    foreach ($spec in $plan) {
        $stage=$spec.Stage
        $start=$waits[$n++]; $ready=$waits[$n++]
        if ($start.event -cne $spec.Name -or $ready.event -cne $spec.Name -or
            $start.target -cne $stage -or $ready.target -cne $stage -or
            $start.value -cne 'waiting' -or $ready.value -cne 'ready' -or
            (Get-EquivSourceEpoch $start) -ne '0' -or (Get-EquivSourceEpoch $ready) -ne '0') { return $null }
        if ($continuous -and $spec.Name -eq 'route_wait') {
            foreach ($row in @($start,$ready)) {
                $crossing=$row.detail -cmatch '(^|;)phase=cruce_S2(;|$)'
                if ($crossing -ne $spec.Crossing -or (!$spec.Crossing -and $row.detail -match '(^|;)phase=')) { return $null }
            }
        }
        $first=Get-EquivField $start 'source_tick'; $last=Get-EquivField $ready 'source_tick'
        $dt=Get-EquivField $ready 'source_dt'
        if ($null -eq $dt) {
            if ($ready.detail -match '(^|;)source_dt=') { return $null }
            $dt=Convert-EquivNumber $ready.dt
        }
        $seconds=Get-EquivField $ready 'wait_s'; $zero=Get-EquivField $start 'wait_s'
        $logical=Get-EquivField $ready 'logical_t'; $begin=Get-EquivField $start 'logical_t'
        $limit=$spec.Limit
        $logicalLimit=2*$dt
        if ($continuous -and $spec.Name -eq 'route_window' -and $null -ne $windowStart) {
            # C3 puede avanzar antes de volver a bloquearse, hasta ShotDelay=.3. Ese tiempo
            # activo NO se resta: la corroboración de anclajes inferior también lo conserva.
            $logicalLimit+=.3
        }
        if ($null -eq $first -or $null -eq $last -or $null -eq $seconds -or $null -eq $logical -or $null -eq $begin -or
            $null -eq $zero -or $zero -ne 0 -or $dt -le 0 -or $first -lt 0 -or $first -ne [math]::Floor($first) -or
            $last -ne [math]::Floor($last) -or $last -lt $first -or $seconds -lt 0 -or $seconds -ge $limit -or
            [math]::Abs(($last-$first)*$dt-$seconds) -gt 2*$dt -or
            [math]::Abs($logical-$spec.Logical) -gt $logicalLimit -or [math]::Abs($logical-$begin) -gt 1e-6) { return $null }
        if ($continuous) {
            $startDt=Get-EquivField $start 'source_dt'
            if ($null -eq $startDt) {
                if ($start.detail -match '(^|;)source_dt=') { return $null }
                $startDt=Convert-EquivNumber $start.dt
            }
            if ([math]::Abs($startDt-$dt) -gt 1e-7) { return $null }
            if ($spec.Name -eq 'route_window') {
                if ($null -eq $windowStart) { $windowStart=$first }
                if (($last-$windowStart)*$dt -ge $limit) { return $null }
            }
        }
        if ($intervals.Count -and $first -lt $intervals[-1].End) { return $null }
        $intervals.Add([pscustomobject]@{Start=$first;End=$last;Dt=$dt;Seconds=$seconds;Logical=$logical})
    }
    $anchors=@{}
    # qa_clock mide arranque/reanudación desde el reloj del operador. El relé conserva dt/época
    # de origen. Nunca usar el primer evento de juego como origen ni su llegada al cliente.
    foreach ($row in @($Rows | Where-Object { $_.event -eq 'qa_clock' -and $_.actor -eq $Actor })) {
        $epoch=Get-EquivSourceEpoch $row
        if ($epoch -eq 'INVALID') { return $null }
        $tick=Get-EquivField $row 'source_tick'; $logical=Get-EquivField $row 'logical_t'
        $elapsed=Get-EquivField $row 'elapsed_s'; $dt=Get-EquivField $row 'source_dt'
        if ($null -eq $tick -or $tick -lt 0 -or $tick -ne [math]::Floor($tick) -or
            $null -eq $logical -or $logical -lt 0 -or $null -eq $elapsed -or $elapsed -lt $logical -or
            $null -eq $dt -or $dt -le 0) { return $null }
        if (!$anchors.ContainsKey($epoch)) { $anchors[$epoch]=[pscustomobject]@{Tick=$tick;Logical=$logical;Dt=$dt} }
        # Corroborar TODOS los anclajes; una recolocación no puede borrar un retraso residual.
        $anchor=$anchors[$epoch]; $deduct=0.0
        if ($epoch -eq '0') { foreach ($w in $intervals) {
            $deduct += [math]::Max(0,[math]::Min($tick,$w.End)-[math]::Max($anchor.Tick,$w.Start))*$w.Dt
        } }
        if ([math]::Abs($dt-$anchor.Dt) -gt 1e-7 -or
            [math]::Abs($logical-($anchor.Logical+($tick-$anchor.Tick)*$dt-$deduct)) -gt 2*$dt) { return $null }
        $total=0.0; if ($epoch -eq '0') { foreach ($w in $intervals) {
            $total += [math]::Max(0,[math]::Min($tick,$w.End)-$w.Start)*$w.Dt
        } }
        # Tras R el reloj mantiene las esperas anteriores; no se inventa un offset por evento.
        if ($epoch -eq '0' -and [math]::Abs(($elapsed-$logical)-$total) -gt 2*$dt) { return $null }
    }
    # Compatibilidad con fix2–fix4: solo anclajes observables del guion, no eventos de juego.
    if (!$anchors.ContainsKey('0') -and $intervals.Count) {
        $w=$intervals[0]; $anchors['0']=[pscustomobject]@{Tick=$w.Start;Logical=$w.Logical;Dt=$w.Dt}
    }
    if ($Rows[0].role -ne 'Cliente') {
        foreach ($stage in @($Rows | Where-Object { $_.event -eq 'stage' -and $_.actor -eq $Actor })) {
            $epoch=[string]$stage.epoch
            if ($anchors.ContainsKey($epoch)) { continue }
            $logical=$null
            if ($stage.value -eq '0') { $logical=0.0 }
            elseif ($Case -eq 'T6' -and $stage.target -eq 'soltar_larga') { $logical=13.3 }
            elseif ($Case -eq 'T10' -and $stage.target -eq 'soltar_victoria') { $logical=40.2 }
            if ($null -ne $logical) { $anchors[$epoch]=[pscustomobject]@{Tick=(Convert-EquivNumber $stage.tick);Logical=$logical;Dt=(Convert-EquivNumber $stage.dt)} }
        }
    }
    if (!$anchors.Count) { return $null }
    if ($intervals.Count) {
        $anchor=$anchors['0']; $deduct=0.0
        foreach ($w in $intervals) {
            if ([math]::Abs($w.Dt-$anchor.Dt) -gt 1e-7 -or
                [math]::Abs($w.Logical-($anchor.Logical+($w.Start-$anchor.Tick)*$anchor.Dt-$deduct)) -gt 2*$anchor.Dt) { return $null }
            $deduct += ($w.End-$w.Start)*$w.Dt
        }
    }
    [pscustomobject]@{Anchors=$anchors;Waits=$intervals.ToArray()}
}
function Get-EquivPreparedEventTime($Rows, $Row, $Actor, $Clock) {
    if ($null -eq $Clock) { return $null }
    $epoch=[string]$Row.epoch
    if (!$Clock.Anchors.ContainsKey($epoch)) { return $null }
    $origin=$Row
    $confirmed=$Row.event+'_confirmed'
    $matching=@($Rows | Where-Object { $_.event -eq $confirmed -and (Get-EquivSourceEpoch $_) -eq $epoch -and
        $_.target -ceq $Row.target -and $_.value -ceq $Row.value -and
        ($_.actor -ceq $Row.actor -or (!$Row.actor -and $_.actor -ceq $Actor)) })
    $same=@($Rows | Where-Object { $_.event -eq $Row.event -and $_.epoch -eq $epoch -and
        $_.target -ceq $Row.target -and $_.value -ceq $Row.value -and $_.actor -ceq $Row.actor })
    if ($matching.Count) {
        if ($matching.Count -ne $same.Count) { return $null }
        $index=[array]::IndexOf($same,$Row); if ($index -lt 0) { return $null }; $origin=$matching[$index]
    }
    elseif ($Row.event -in @('objective','victory')) { return $null }
    elseif ($Row.role -eq 'Cliente' -and $Row.event -notin @('neutralized')) { return $null }
    $tick=Get-EquivField $origin 'source_tick'
    if ($null -eq $tick) {
        if ($origin.role -eq 'Cliente' -or $origin.detail -match '(^|;)source_tick=') { return $null }
        $tick=Convert-EquivNumber $origin.tick
    }
    $anchor=$Clock.Anchors[$epoch]
    if ($tick -lt 0 -or $tick -ne [math]::Floor($tick)) { return $null }
    $dt=Get-EquivField $origin 'source_dt'
    if ($null -eq $dt) {
        if ($origin.detail -match '(^|;)source_dt=') { return $null }
        $dt=Convert-EquivNumber $origin.dt
    }
    if ([math]::Abs($dt-$anchor.Dt) -gt 1e-7) { return $null }
    $logical=$anchor.Logical+($tick-$anchor.Tick)*$anchor.Dt
    if ($epoch -eq '0') { foreach ($w in $Clock.Waits) {
        # Restar únicamente la parte de la espera anterior al evento, también si cae DENTRO.
        # Para eventos previos al primer anclaje se deshace la espera en sentido inverso.
        if ($tick -ge $anchor.Tick) {
            $logical -= [math]::Max(0,[math]::Min($tick,$w.End)-[math]::Max($anchor.Tick,$w.Start))*$w.Dt
        } else {
            $logical += [math]::Max(0,[math]::Min($anchor.Tick,$w.End)-[math]::Max($tick,$w.Start))*$w.Dt
        }
    } }
    $logical
}

function Get-EquivSequenceComparison($A, $B, $ActorA, $ActorB, [bool]$NetworkPair) {
    function Result($State,$Detail) { [pscustomobject]@{State=$State;Detail=$Detail} }
    $names=@('objective','victory','neutralized','downed','gravity','restart')
    $left=@($A | Where-Object { $_.event -in $names -and (!$_.actor -or $_.actor -eq $ActorA) -and
        ($_.event -notin @('objective','neutralized') -or $_.value -eq '1') })
    $right=@($B | Where-Object { $_.event -in $names -and (!$_.actor -or $_.actor -eq $ActorB) -and
        ($_.event -notin @('objective','neutralized') -or $_.value -eq '1') })
    if (!$left.Count -or !$right.Count) { return (Result 'SIN EVIDENCIA' 'Sin eventos en uno de los roles') }
    if ($left.Count -ne $right.Count) {
        if ($NetworkPair -and $right.Count -lt $left.Count) { return (Result 'SIN EVIDENCIA' "Recuento $($left.Count)/$($right.Count)") }
        return (Result 'FALLA' "Recuento $($left.Count)/$($right.Count); revisar eventos extra/ausentes")
    }
    $dtA=($A | Where-Object type -eq 'event' | Select-Object -First 1).dt
    $dtB=($B | Where-Object type -eq 'event' | Select-Object -First 1).dt
    $tau=[math]::Max(.05, 2 * [math]::Max((Convert-EquivNumber $dtA),(Convert-EquivNumber $dtB)))
    if ($NetworkPair) { $tau=.5 + $tau }
    $timing=[Collections.Generic.List[string]]::new()
    $normalization=[Collections.Generic.List[string]]::new()
    $prepared=$true
    $preparedDelta=0.0
    $caseA=$A[0].scenario; if ($caseA -eq 'Quieto') { $caseA=$A[0].peer }
    $caseB=$B[0].scenario; if ($caseB -eq 'Quieto') { $caseB=$B[0].peer }
    $knownEligible=!$NetworkPair -and $caseA -ceq $caseB -and $caseA -ne 'Quieto'
    $continuousA=@($A | Where-Object { $_.event -eq 'route_wait' -and $_.actor -eq $ActorA }).Count -gt 0
    $continuousB=@($B | Where-Object { $_.event -eq 'route_wait' -and $_.actor -eq $ActorB }).Count -gt 0
    if ($knownEligible -and $caseA -eq 'T1' -and $continuousA -ne $continuousB) {
        $knownEligible=$false
        $normalization.Add('Modalidades T1 preparado/continuo distintas')
    }
    $clockA=$null; $clockB=$null
    if ($knownEligible) {
        $clockA=New-EquivClock $A $ActorA $caseA
        $clockB=New-EquivClock $B $ActorB $caseB
        if ($null -eq $clockA -or $null -eq $clockB) { $prepared=$false }
    }
    for ($i=0; $i -lt $left.Count; ++$i) {
        $x=$left[$i]; $y=$right[$i]
        $identity="$($x.event)/$($x.target)/$($x.value)"
        if ($x.epoch -cne $y.epoch -or $identity -cne "$($y.event)/$($y.target)/$($y.value)") {
            return (Result 'FALLA' "Evento $i distinto: $identity / $($y.event)/$($y.target)/$($y.value); seq=$($x.seq)/$($y.seq)")
        }
        $tx=Convert-EquivNumber $x.t; $ty=Convert-EquivNumber $y.t
        if ($NetworkPair) { $tx=(Convert-EquivNumber $x.tick)*(Convert-EquivNumber $x.dt); $ty=(Convert-EquivNumber $y.tick)*(Convert-EquivNumber $y.dt) }
        if ([math]::Abs($tx-$ty) -gt $tau) { $timing.Add("$identity seq=$($x.seq)/$($y.seq) t=$tx/$ty") }
        if ($knownEligible) {
            $logicalX=Get-EquivPreparedEventTime $A $x $ActorA $clockA
            $logicalY=Get-EquivPreparedEventTime $B $y $ActorB $clockB
            # La clasificación conocida conserva 0,05 s; nunca toma prestado el margen de red.
            if ($null -eq $logicalX -or $null -eq $logicalY) {
                $prepared=$false
                if ($normalization.Count -lt 3) { $normalization.Add("${identity}: reloj/confirmacion de origen incompleto") }
            } else {
                $residual=[math]::Abs($logicalX-$logicalY)
                $preparedDelta=[math]::Max($preparedDelta,$residual)
                if ($residual -gt .05) {
                    $prepared=$false
                    if ($normalization.Count -lt 3) { $normalization.Add("$identity residual_s=$residual logico=$logicalX/$logicalY") }
                }
            }
        }
    }
    if (!$timing.Count) { return (Result 'PASA' 'Orden, identidad, epoca y tiempos dentro de tolerancia') }
    if ($knownEligible -and $prepared) {
        $criterion=$caseA+' preparado: desfase de arranque medido y esperas stage_wait completas.'
        if ($caseA -eq 'T1' -and $continuousA -and $continuousB) {
            $criterion='T1 continuo: desfase de arranque medido y esperas de recorrido/ventana completas.'
        }
        return (Result 'CONOCIDA' ($criterion+' Orden/identidad/epoca iguales y reloj de origen con residual <=0.05 s; desfase_logico_max_s='+$preparedDelta.ToString('R',[Globalization.CultureInfo]::InvariantCulture)+'; no certifica duracion ni recorrido continuo. '+($timing -join ' | ')))
    }
    Result 'FALLA' ("Tolerancia_s=$tau; "+($timing -join ' | ')+ '; normalizacion: '+($normalization -join ' | '))
}
function Compare-EquivSequence($A, $B, $ActorA, $ActorB, [bool]$NetworkPair) {
    (Get-EquivSequenceComparison $A $B $ActorA $ActorB $NetworkPair).State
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
    if ($null -ne $Rows -and $Rows.GetType().FullName -eq 'Fracture.EquivTool.FrameStats') {
        if (!$Rows.Count) { return 'SIN EVIDENCIA: sin frames' }
        $duration=$Rows.Last-$Rows.First
        $state='PASA'; if ($Case -like 'T12*' -and ($duration -lt 59.5 -or $Rows.Focused -ne $Rows.Count)) { $state='SIN EVIDENCIA' }
        if ([math]::Abs($Rows.Sum-$duration) -gt [math]::Max(.2,2*$Rows.Maximum)) { $state='SIN EVIDENCIA' }
        return "$state`: frames=$($Rows.Count); ventana_s=$duration; FPS=$([math]::Round($Rows.Count/$Rows.Sum,2)); p95_ms=$([math]::Round(1000*$Rows.P95,3)); foco=$($Rows.Focused)/$($Rows.Count); sin umbral FPS"
    }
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
    $sequence=Get-EquivSequenceComparison $A $B $actorA $actorB $network
    Equiv-Row $pair 'secuencia_eventos' $sequence.State $sequence.Detail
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
$a=Import-EquivData $Offline 'Offline'
$b=Import-EquivData $HostCsv 'Host'
$c=Import-EquivData $ClientCsv 'Cliente'
$report=@(Compare-EquivPrepared $a $b) + @(Compare-EquivPrepared $b $c) + @(Compare-EquivPrepared $a $c)
if ($Output) {
    $report | Export-Csv -LiteralPath $Output -NoTypeInformation -Encoding UTF8
    $report | Format-Table -AutoSize
} else { $report }
# No exit del shell del llamador: Run-N1Qa decide su salida y conserva informe con estados incompletos.
