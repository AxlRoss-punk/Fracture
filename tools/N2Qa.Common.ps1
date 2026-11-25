# F5-2.e/f. Importar no inicia Players. Compatible con Windows PowerShell 5.1.
Set-StrictMode -Version Latest
if(!('Fracture.QaTools.N2QaTrace' -as [type])){
    $n2TraceRoot=$PSScriptRoot
    if(!$n2TraceRoot){$n2TraceRoot=Get-Variable n2ToolRoot -ValueOnly -ErrorAction SilentlyContinue}
    if(!$n2TraceRoot){$n2TraceRoot=Join-Path (Get-Location).Path tools}
    Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $n2TraceRoot 'N2QaTrace.cs')))
}
$script:N2Checks=New-Object 'Collections.Generic.List[object]'
$script:N2Results=New-Object 'Collections.Generic.List[object]'
function Quote-N2([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Distance-N2($A,$B) {
    if(!$A -or !$B){return [double]::PositiveInfinity}
    $d=[math]::Sqrt([math]::Pow($A.x-$B.x,2)+[math]::Pow($A.y-$B.y,2)+[math]::Pow($A.z-$B.z,2))
    if([double]::IsNaN($d)){return [double]::PositiveInfinity};$d
}
function Read-N2($Context,[string]$Role) {
    $path=Join-Path (Join-Path $Context.folder $Role) 'state.json'
    if(!(Test-Path -LiteralPath $path)){return $null}
    try {
        $stream=[IO.File]::Open($path,'Open','Read',([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $reader=New-Object IO.StreamReader($stream,[Text.Encoding]::UTF8)
        try {$raw=$reader.ReadToEnd()} finally {$reader.Dispose()}
        $raw | ConvertFrom-Json
    } catch {return $null}
}
function Rows-N2($Context,[string]$Role,[string]$Event='',[uint64]$FromTick=0,[int]$Id=-1) {
    $path=Join-Path (Join-Path $Context.folder $Role) 'events.jsonl'
    if(!(Test-Path -LiteralPath $path)){return}
    # Recorrer/dividir 70 MB en PowerShell costaba ~10 s aunque solo se convirtieran dos filas.
    # El auxiliar nativo devuelve solo registros completos seleccionados; no interpreta resultados.
    foreach($line in [Fracture.QaTools.N2QaTrace]::Read($path,$Event,$FromTick,$Id,0).Lines){
        try {$row=$line | ConvertFrom-Json} catch {throw "FALLA: JSONL corrupto: $path"}
        if((!$FromTick -or [uint64]$row.tick -ge $FromTick) -and ($Id -lt 0 -or $row.id -eq $Id)){$row}
    }
}
function Wait-N2($Context,[string]$Role,[scriptblock]$Until,[int]$Seconds=45) {
    $deadline=[DateTime]::UtcNow.AddSeconds($Seconds)
    $firstTick=$null;$lastTick=$null;$lastProgress=[DateTime]::UtcNow
    $hardDeadline=[DateTime]::UtcNow.AddSeconds([math]::Max(60,$Seconds*8))
    do {
        $s=Read-N2 $Context $Role
        if($s){
            if($s.errors -gt 0){throw "FALLA: errores de Player en $Role; consultar events.jsonl"}
            if(&$Until $s){return $s}
            if($Context.case -eq 'S' -and $Seconds -gt 0 -and $s.ready){
                if($null -eq $firstTick){$firstTick=$s.tick}
                if($lastTick -ne $s.tick){$lastTick=$s.tick;$lastProgress=[DateTime]::UtcNow}
                # Presupuesto de simulación; reloj real solo como watchdog de Player/reloj detenido.
                if(($s.tick-$firstTick)*$s.dt -ge $Seconds){break}
                $deadline=$lastProgress.AddSeconds(30)
            }
        }
        if($Context.processes.ContainsKey($Role) -and $Context.processes[$Role].HasExited){
            throw "SIN EVIDENCIA: $Role terminó antes de la evidencia requerida"
        }
        Start-Sleep -Milliseconds 40
    } while([DateTime]::UtcNow -lt $deadline -and [DateTime]::UtcNow -lt $hardDeadline)
    $detail=if($s){"tick=$($s.tick);id=$($s.id);accion=$($s.action);cita=$($s.start)..$($s.end);$($s.failure)"}else{'sin estado'}
    throw "SIN EVIDENCIA: timeout $Role; $detail"
}
function Ready-N2($Context,[string]$Role) {
    Wait-N2 $Context $Role {param($s) $s.ready -and @($s.bodies).Count -eq 5 -and @($s.sentinels).Count -eq 2} 120
}
function Start-N2($Context,[string]$Role,[switch]$Deferred) {
    $folder=Join-Path $Context.folder $Role
    $null=New-Item -ItemType Directory -Path $folder
    $stdin=Join-Path $folder 'stdin.empty';[IO.File]::WriteAllText($stdin,'')
    $launch=@('-fracture-qa-n2',$Context.case,'-fracture-qa-out',$folder,'-fracture-scene','N2_CampoMagnetico',
        '-fracture-report','-screen-fullscreen','0','-screen-width','800','-screen-height','450','-logFile',(Join-Path $folder 'Player.log'))
    if($Role -eq 'Offline'){$launch+='-fracture-individual'}
    elseif($Role -eq 'Host'){$launch+=@('-fracture-host',$Context.room)}
    else {$launch+=@('-fracture-join',$Context.room);if($Deferred){$launch+=@('-fracture-join-delay','999')}}
    # Región fija en 2P: por ping, host y cliente podían elegir «cae» y «sa» y el cliente recibía GameNotFound (u_All) (Claude, 23-nov).
    if($Role -ne 'Offline' -and $Context.PSObject.Properties['region'] -and $Context.region){$launch+=@('-fracture-region',$Context.region)}
    # S necesita framebuffer por rol. Se solicita expresamente una ventana visible por Player.
    $windowStyle=if($Context.case -eq 'S'){'Normal'}else{'Hidden'}
    $p=Start-Process -FilePath $Context.exe -WorkingDirectory (Split-Path -Parent $Context.exe) -WindowStyle $windowStyle -PassThru `
        -ArgumentList (($launch | ForEach-Object {Quote-N2 $_}) -join ' ') -RedirectStandardInput $stdin `
        -RedirectStandardOutput (Join-Path $folder 'stdout.log') -RedirectStandardError (Join-Path $folder 'stderr.log')
    $null=$p.Handle  # PS 5.1: sin leer Handle, ExitCode queda vacío al salir (Claude)
    $Context.processes[$Role]=$p;$Context.ids[$Role]=0
    @{pid=$p.Id;arguments=$launch;windowStyle=$windowStyle;utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Depth 6 |
        Set-Content -LiteralPath (Join-Path $folder 'launch.json') -Encoding UTF8
}
function Stop-N2($Context) {
    foreach($p in $Context.processes.Values){
        if(!$p.HasExited){$p.Kill();$null=$p.WaitForExit(5000)}
        $p.Dispose()
    }
}
function Send-N2($Context,[string]$Role,[hashtable]$Command,[switch]$NoWait) {
    $Command.id=++$Context.ids[$Role]
    $path=Join-Path (Join-Path $Context.folder $Role) 'command.json'
    $Command | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$path.tmp" -Encoding UTF8
    # El Player lee command.json cada 25 ms; si lo tiene abierto, reemplazarlo falla con «No se puede crear un archivo
    # que ya existe» (E7 empuje, o_E7). Se reintenta durante 1 s (Claude, 23-nov).
    for($try=0;;$try++){
        try {Move-Item -LiteralPath "$path.tmp" -Destination $path -Force -ErrorAction Stop;break}
        catch {if($try -ge 50){throw};Start-Sleep -Milliseconds 20}
    }
    if($NoWait){return $Command.id}
    Done-N2 $Context $Role $Command.id
}
function Done-N2($Context,[string]$Role,[int]$Id) {
    $s=Wait-N2 $Context $Role {param($s) $s.id -eq $Id -and $s.done} 100
    if($s.failure){throw $s.failure};$s
}
function Body-N2($State,[string]$Target) {
    if(!$State){return $null}
    if($Target -eq 'G'){if($State.PSObject.Properties['guardian']){return $State.guardian};return $null}
    if($Target -eq 'Caja_06'){if($State.PSObject.Properties['guardianBox']){return $State.guardianBox};return $null}
    if($Target.StartsWith('M')){
        if(!$State.PSObject.Properties['bodies']){return $null}
        return $State.bodies | Where-Object catalog -eq ([int]$Target.Substring(1)) | Select-Object -First 1
    }
    if(!$State.PSObject.Properties['sentinels']){return $null}
    $State.sentinels | Where-Object catalog -eq ([int]$Target.Substring(1)) | Select-Object -First 1
}
function Check-N2($Context,[string]$Name,[bool]$Observed,[bool]$Passed,[string]$Detail,[switch]$ContinueOnFailure,[switch]$ExecutionFailure) {
    $v=if(!$Observed){'SIN EVIDENCIA'}elseif($Passed){'PASA'}else{'FALLA'}
    $script:N2Checks.Add([pscustomobject]@{caso=$Context.case;variante=$Context.variant;prueba=$Name;resultado=$v;evidencia=$Detail})
    Write-Host "$($Context.case)/$($Context.variant)/$Name : $v"
    # S recoge todos los criterios; solo una orden no ejecutada/rechazada corta su recorrido.
    # Los demás casos conservan su comportamiento anterior.
    if($v -ne 'PASA' -and ($ExecutionFailure -or (!$ContinueOnFailure -and $Context.case -ne 'S'))){throw "${v}: $Name; $Detail"}
}
function Verdict-N2([int]$First,[string]$Result,[string]$Reason) {
    # Los hallazgos no bloqueantes nunca se convierten en PASA al completar el recorrido.
    $checks=@($script:N2Checks | Select-Object -Skip $First)
    $failed=@($checks | Where-Object resultado -eq 'FALLA')
    $missing=@($checks | Where-Object resultado -eq 'SIN EVIDENCIA')
    if($failed.Count){$Result='FALLA';$Reason+='; hallazgos: '+(($failed | ForEach-Object prueba) -join ', ')}
    elseif($missing.Count -and $Result -eq 'PASA'){$Result='SIN EVIDENCIA';$Reason+='; faltan: '+(($missing | ForEach-Object prueba) -join ', ')}
    [pscustomobject]@{result=$Result;reason=$Reason}
}
function Pause-N2($Context,[string]$Role,[double]$Seconds) {
    Send-N2 $Context $Role @{action='wait';seconds=$Seconds}
}
function Preflight-N2($Context,[string]$Role,[string]$Target,[string]$Ability,[string]$Action='shot',[int]$Sign=1,[string]$Expected='Accepted') {
    if($Context.case -notin 'S','G'){return}
    $local=if($Context.case -eq 'G'){Ready-N2 $Context $Role}else{Read-N2 $Context $Role}
    if(!$local -or !$local.ready -or !$local.PSObject.Properties['localPlayer']){throw 'SIN EVIDENCIA: requiere Player CK y pose local para precondiciones'}
    $player=[int]$local.localPlayer
    $authority=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    $s=Send-N2 $Context $authority @{action='probe';player=$player;target=$Target;ability=$Ability;fixture=$Action;sign=$Sign}
    if(!$s.PSObject.Properties['preflight'] -or !$s.preflight){throw 'SIN EVIDENCIA: falta consulta autoritativa CK'}
    $p=$s.preflight
    if($p.player -ne $player -or $p.target -cne $Target -or $p.action -cne $Action -or $p.ability -cne $Ability){throw 'FALLA: identidad de precondicion CK'}
    if(!$p.ok){throw "SIN EVIDENCIA: precondicion $Role/$Action/$Target;reason=$($p.reason);collider=$($p.collider);distancia=$($p.distance);alcance=$($p.range)"}
    $current=Read-N2 $Context $Role
    if(!$current -or !$current.ready -or $current.localPlayer -ne $player -or (Distance-N2 $current.eye $p.origin) -gt .35){throw 'SIN EVIDENCIA: pose local/autoridad no coincide antes de ordenar'}
    if(!$Context.PSObject.Properties['signalLives']){$Context | Add-Member signalLives @{}}
    if($Context.signalLives.ContainsKey($Role) -and $Context.signalLives[$Role] -ne $p.lifeGeneration){throw "SIN EVIDENCIA: $Role reaparecio; recorrido invalidado"}
    $Context.signalLives[$Role]=$p.lifeGeneration
    if($Action -ne 'reset'){
        $b=Body-N2 $s $Target
        if(!$b -or $s.recoveryPending){throw 'SIN EVIDENCIA: objetivo ausente o recuperacion pendiente'}
        if($Context.case -eq 'S' -and $Target.StartsWith('S') -and ($b.ai -eq 'Neutralized' -or $b.adhered -or $b.immuneUntil -gt $s.tick)){
            throw 'SIN EVIDENCIA: Centinela no disponible para nueva adhesion'
        }
        # Margen de recorrido QA para 32 ticks de preparacion y el transporte; el alcance del juego no cambia.
        if(($Target.StartsWith('S') -or $Target -eq 'G') -and $p.distance -gt $p.range-2){throw 'SIN EVIDENCIA: Centinela sin margen de alcance antes de ordenar'}
        if($Action -eq 'shot' -and $Ability -eq 'Magnetism'){
            $count=if($Sign -gt 0){$s.positive}else{$s.negative}
            $wanted=if($Expected -eq 'ChargeLimit'){$count -eq $s.capacity -and $b.sign -ne $Sign}else{$count -lt $s.capacity -or $b.sign -eq $Sign}
            if(!$wanted -or ($Target.StartsWith('M') -and $b.latched)){throw "SIN EVIDENCIA: precondicion de cupo/objetivo $Target;esperado=$Expected"}
            if($Target -eq 'M4' -and $s.requiresGravity -and (!$b.gravity -or $b.gravityEnd -le $s.time+.6)){
                throw 'SIN EVIDENCIA: C1 sin gravedad vigente durante la preparacion del disparo'
            }
        }
    }
    @{role=$Role;tick=$s.tick;probeId=$s.id;expected=$Expected;probe=$p} | ConvertTo-Json -Compress -Depth 6 |
        Add-Content -LiteralPath (Join-Path $Context.folder 'precondiciones.jsonl') -Encoding UTF8
}
function Shot-N2($Context,[string]$Role,[string]$Target,[string]$Ability='Magnetism',[int]$Sign=1,[uint64]$Tick=0,[switch]$NoWait,[string]$Expected='Accepted') {
    Preflight-N2 $Context $Role $Target $Ability shot $Sign $Expected
    $seconds=if($Context.case -eq 'S'){.6}else{.12}
    $s=Send-N2 $Context $Role @{action='shot';target=$Target;ability=$Ability;sign=$Sign;seconds=$seconds;tick=$Tick} -NoWait:$NoWait
    if($NoWait){return $s}
    $state=Authority-StateN2 $Context $s
    if($Ability -ne 'Magnetism'){
        $a=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
        $applied=@(Rows-N2 $Context $a ability-applied -FromTick ($s.start-1) | Where-Object {$_.eventName -eq 'ability-applied' -and $_.tick+1 -ge $s.start -and $_.tick -le $s.end -and $_.detail -eq "target=$Target;kind=$Ability"})
        # En Host, ability-applied se registra con el tick previo (_step de NetworkBefore aún no avanzado: 731 para la cita 732 en o_F3) (Claude, 23-nov).
        Check-N2 $Context "entrada-aceptada-$Target-$Ability" ($applied.Count -eq 1) ($applied.Count -eq 1) "cita=$($s.start);eventos=$($applied.Count)" -ExecutionFailure
    }
    $state
}
function Remove-N2($Context,[string]$Role,[string]$Target) {
    Preflight-N2 $Context $Role $Target Magnetism remove
    $s=Send-N2 $Context $Role @{action='remove';target=$Target;seconds=.12}
    Expect-ReasonN2 $Context $Role $s.id Accepted
    Authority-StateN2 $Context $s
}
function Reset-N2($Context,[string]$Role) {
    Preflight-N2 $Context $Role M1 Magnetism reset
    $command=Send-N2 $Context $Role @{action='reset';seconds=.2}
    Expect-ReasonN2 $Context $Role $command.id Accepted
    $null=Authority-StateN2 $Context $command
    $a=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    $s=Wait-N2 $Context $a {param($s) $s.ready -and !$s.recoveryPending} 15
    Check-N2 $Context 'Backspace-limpia' $true ($s.positive -eq 0 -and $s.negative -eq 0 -and $s.latched -eq 0 -and (!$s.gate -or $s.gatePending)) "tick=$($s.tick);plazas=$($s.positive)/$($s.negative);latched=$($s.latched);gate=$($s.gate);pending=$($s.gatePending)"
}
function Move-N2($Context,[string]$Role,$Points) {
    $waypoints=@(foreach($point in $Points){
        if($point -isnot [array] -or $point.Count -ne 2){throw 'SIN EVIDENCIA: ruta requiere pares x/z;un punto debe conservar su array'}
        @{x=$point[0];y=0;z=$point[1]}
    })
    $null=Send-N2 $Context $Role @{action='move';waypoints=$waypoints;seconds=60}
}
function To-C1N2($Context,[string]$Role) {
    # Lado oeste hasta el puesto seguro (-4;33) del diseño, rodeando Pantalla_Puesto por el este: evita la patrulla de S1 (x1..5, z23..28) (Claude).
    # Preparación explícita: S1 a Z3 tras G cerrada. La evasión de S1 es habilidad del jugador (guion manual M-1..M5); aquí se mide C1.
    # G mantiene S1 aislado de forma explícita; no esperar en Cliente una pose que se restaurará en el siguiente tick.
    if($Context.case -notin 'G','F3'){Prepare-N2 $Context sentinel S1 @(-4,0,46)}
    Move-N2 $Context $Role @(@(0,6),@(0,16),@(0,20),@(-3,20),@(-3,23.4),@(-3,28),@(-1.4,29.6),@(-1.4,31.6),@(-3.5,32.5))
}
function Prepare-N2($Context,[string]$Fixture,[string]$Target,$Position=@(0,0,0),[Nullable[float]]$Yaw=$null) {
    $authority=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    $command=@{action='prepare';fixture=$Fixture;target=$Target;
        position=@{x=$Position[0];y=$Position[1];z=$Position[2]}}
    # Omitir yaw conserva la preparación anterior; 0 explícito mira a +z.
    if($null -ne $Yaw){$command.yaw=$Yaw}
    $null=Send-N2 $Context $authority $command
    # En red, el cliente apunta a su copia: esperar a que vea la pose preparada antes de cualquier disparo suyo
    # (rayo=nada en q_F5 Cliente-cupo1: el proxy de S1 aún no había saltado) (Claude, 23-nov).
    $cs=if($Context.processes.ContainsKey('Cliente')){Read-N2 $Context Cliente}else{$null}
    if($authority -eq 'Host' -and $Context.processes.ContainsKey('Cliente') -and !($Context.PSObject.Properties['peerLeft'] -and $Context.peerLeft) -and $Fixture -in 'body','sentinel' -and $cs -and $cs.ready){
        $want=[pscustomobject]@{x=$Position[0];y=$Position[1];z=$Position[2]}
        $null=Wait-N2 $Context Cliente {param($s) $b=Body-N2 $s $Target;$b -and [math]::Sqrt([math]::Pow($b.position.x-$want.x,2)+[math]::Pow($b.position.z-$want.z,2)) -lt 1.5} 5
    }
}
function Park-GuardianN2($Context) {
    if($Context.case -eq 'G'){throw 'FALLA: aparcamiento artificial prohibido en G'}
    $authority=Authority-N2 $Context
    $s=Send-N2 $Context $authority @{action='prepare';fixture='guardian-park';target='G'}
    Check-N2 $Context 'ARTIFICIAL-guardian-aparcado' ($s.PSObject.Properties['guardianParked'] -and $null -ne $s.guardian) `
        ($s.guardianParked -and !$s.guardian.encounterActive -and !$s.guardian.canCatchLocal) 'ARTIFICIAL: encuentro detenido durante E/F/S; puesto (9;0;54); no acredita reglas G'
}
function Resolutions-N2($Context,[string]$Role,[int]$Id) {
    $authority=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    # En red, id pertenece al operador; identificar por el PlayerId del avatar y por la cita, nunca por id local del host.
    $command=@(Rows-N2 $Context $Role armed -Id $Id | Where-Object {$_.id -eq $Id -and $_.eventName -eq 'armed'}) | Select-Object -Last 1
    if(!$command){throw 'SIN EVIDENCIA: falta cita armada'}
    $rows=@(Rows-N2 $Context $authority resolved -FromTick $command.start | Where-Object {$_.eventName -eq 'resolved' -and $_.tick -ge $command.start -and $_.tick -le $command.end})
    if($Role -ne 'Offline'){
        $sample=@(Rows-N2 $Context $Role input -Id $Id | Where-Object {$_.eventName -eq 'input' -and $_.id -eq $Id}) | Select-Object -Last 1
        if($sample){$rows=@($rows | Where-Object player -eq $sample.player)}else{$rows=@()}
    }
    $rows
}
function Expect-ReasonN2($Context,[string]$Role,[int]$Id,[string]$Expected) {
    $deadline=[DateTime]::UtcNow.AddSeconds(3)
    $rows=@(Resolutions-N2 $Context $Role $Id)
    if(!$rows.Count -and $Context.case -eq 'S'){
        $found=@{rows=@()}
        $resolutionRole=$Role
        try {$null=Wait-N2 $Context (Authority-N2 $Context) {param($s)
            $found.rows=@(Resolutions-N2 $Context $resolutionRole $Id);$found.rows.Count -gt 0} 3}
        catch {if(!$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')){throw}}
        $rows=$found.rows
    }elseif(!$rows.Count){
        do {$rows=@(Resolutions-N2 $Context $Role $Id);if($rows.Count){break};Start-Sleep -Milliseconds 40}while([DateTime]::UtcNow -lt $deadline)
    }
    $detail=@($rows | ForEach-Object {$_.detail}) -join '|'
    if(!$rows.Count -and $Context.case -in 'S','G','F3'){$detail=Explain-UnresolvedN2 $Context $Role $Id}
    Check-N2 $Context "resultado-$Expected" ($rows.Count -eq 1) ($rows.Count -eq 1 -and $rows[0].detail -match ";reason=$Expected`$") "id=$Id;resoluciones=$($rows.Count);$detail" -ExecutionFailure
    if($Expected -eq 'ChargeLimit'){
        try {$s=Wait-N2 $Context $Role {param($s) $s.ready -and $s.hudLimit} 3}
        catch {
            if($Context.case -ne 'S' -or !$_.Exception.Message.StartsWith('SIN EVIDENCIA: timeout')){throw}
            $s=Read-N2 $Context $Role
        }
        $hud=if($s){"tick=$($s.tick);HUD=$($s.hud -replace '\r?\n',' / ')"}else{'sin estado'}
        Check-N2 $Context 'aviso-cupo-HUD' ($null -ne $s) ($null -ne $s -and $s.hudLimit) $hud
    }
}
function Explain-UnresolvedN2($Context,[string]$Role,[int]$Id) {
    $armed=@(Rows-N2 $Context $Role armed -Id $Id) | Select-Object -Last 1
    $inputRow=@(Rows-N2 $Context $Role input -Id $Id) | Select-Object -Last 1
    if(!$armed -or !$inputRow){return 'sin cita/entrada identificada;no acredita ejecucion'}
    $a=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    $s=Read-N2 $Context $a
    $actor=if($s -and $s.PSObject.Properties['actors']){@($s.actors | Where-Object {$_ -and $_.PSObject.Properties['player'] -and $_.player -eq $inputRow.player}) | Select-Object -First 1}else{$null}
    $before=if($armed.PSObject.Properties['actors']){@($armed.actors | Where-Object {$_ -and $_.PSObject.Properties['player'] -and $_.player -eq $inputRow.player}) | Select-Object -First 1}else{$null}
    $consumed=@(Rows-N2 $Context $a consumed -FromTick ($armed.start-1) | Where-Object {
        $_.tick -le $armed.end+1 -and $_.detail -match ('player='+$inputRow.player+';')})
    if($actor -and $before){return "consumed=$($consumed.Count);version=$($before.magneticVersion)->$($actor.magneticVersion);motivoActual=$($actor.magneticReason);generacion=$($before.lifeGeneration)->$($actor.lifeGeneration);sin resolved no acredita Accepted"}
    "consumed=$($consumed.Count);sin resultado autoritativo identificado"
}
function Authority-StateN2($Context,$CommandState) {
    $a=if($Context.processes.ContainsKey('Host')){'Host'}else{'Offline'}
    $s=Wait-N2 $Context $a {param($s) $s.ready -and $s.tick -ge $CommandState.end} 5
    $s.id=$CommandState.id;$s.start=$CommandState.start;$s.end=$CommandState.end
    $s
}
function Charge-N2($Context,[string]$Role,[string]$Target,[int]$Sign=1,[string]$Expected='Accepted',[uint64]$Tick=0) {
    $s=Shot-N2 $Context $Role $Target Magnetism $Sign $Tick -Expected $Expected
    if($Context.case -eq 'S' -and $Role -ne 'Offline' -and !$Tick){
        # Un solo reintento, solo tras cerrar la ventana host SIN entrada consumida ni resolución.
        # Nunca repetir un rechazo real ni una acción que pudo haberse aplicado.
        $rows=@(Resolutions-N2 $Context $Role $s.id)
        if(!$rows.Count){
            $retryEnd=$s.end
            $null=Wait-N2 $Context Host {param($h) $h.tick -gt $retryEnd+32} 5
            if(Test-UnconsumedN2 $Context $Role $s.id){
                @{role=$Role;id=$s.id;start=$s.start;end=$s.end;reason='ventana host cerrada;sin consumed ni resolved';target=$Target} |
                    ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $Context.folder 'reintentos.jsonl') -Encoding UTF8
                $s=Shot-N2 $Context $Role $Target Magnetism $Sign -Expected $Expected
            }
        }
    }
    Expect-ReasonN2 $Context $Role $s.id $Expected
    Authority-StateN2 $Context $s
}
function Test-UnconsumedN2($Context,[string]$Role,[int]$Id) {
    $armed=@(Rows-N2 $Context $Role armed -Id $Id | Where-Object id -eq $Id) | Select-Object -Last 1
    $inputRow=@(Rows-N2 $Context $Role input -Id $Id | Where-Object id -eq $Id) | Select-Object -Last 1
    if(!$armed -or !$inputRow -or @(Resolutions-N2 $Context $Role $Id).Count){return $false}
    $hostState=Read-N2 $Context Host
    if(!$hostState -or !$hostState.ready -or $hostState.tick -le $armed.end+32){return $false}
    # Ausencia de evento consumed por si sola no prueba ausencia de ejecucion: exigir tambien
    # identidad/vida y version estable del resultado en la autoridad (incluye rechazos de TryQuery).
    if(!$armed.PSObject.Properties['actors'] -or !$hostState.PSObject.Properties['actors']){return $false}
    $before=@($armed.actors | Where-Object {$_ -and $_.PSObject.Properties['player'] -and $_.player -eq $inputRow.player})
    $after=@($hostState.actors | Where-Object {$_ -and $_.PSObject.Properties['player'] -and $_.player -eq $inputRow.player})
    if($before.Count -ne 1 -or $after.Count -ne 1 -or $after[0].downed -or
        $before[0].lifeGeneration -ne $after[0].lifeGeneration -or
        $before[0].magneticVersion -ne $after[0].magneticVersion -or
        ($after[0].resultTick -ge $armed.start-1 -and $after[0].resultTick -le $armed.end+1)){return $false}
    $consumed=@(Rows-N2 $Context Host consumed -FromTick ($armed.start-1) | Where-Object {
        $_.tick -ge $armed.start-1 -and $_.tick -le $armed.end+1 -and $_.detail -match ('player='+$inputRow.player+';')})
    $consumed.Count -eq 0
}
function Signature-N2($State) {
    $b=@($State.bodies | Sort-Object catalog | Select-Object catalog,id,sign,expires,latched)
    $s=@($State.sentinels | Sort-Object catalog | Select-Object catalog,id,sign,expires,adhered,ai)
    $signature=@($State.positive,$State.negative,$State.capacity,$State.latched,$State.gate,$State.gatePending,$State.recoveryPending,
        ($b | ConvertTo-Json -Compress),($s | ConvertTo-Json -Compress)) -join '|'
    if($State.PSObject.Properties['qaCase'] -and $State.qaCase -eq 'G'){
        # entity de ManipulableBody es local (Caja_06: Host=6, Cliente=0). Object.Id sí es replicado.
        # encounter*, canCatchLocal, nav, kinematic y actors tampoco forman parte de esta firma.
        $signature+='|'+((Body-N2 $State G) | Select-Object id,sign,expires,adhered,ai | ConvertTo-Json -Compress)
        $signature+='|'+((Body-N2 $State Caja_06) | Select-Object id,sign,expires,latched | ConvertTo-Json -Compress)
    }
    $signature
}
function Compare-PairN2($HostRow,$ClientRow,$History) {
    if((Signature-N2 $HostRow) -cne (Signature-N2 $ClientRow)){return $false}
    $at=$ClientRow.renderTime/$ClientRow.dt;$lo=[uint64][math]::Floor($at);$hi=$lo+1
    if(!$History.ContainsKey("$lo") -or !$History.ContainsKey("$hi")){return $false}
    $a=$History["$lo"];$b=$History["$hi"];$fraction=$at-$lo
    $targets=@('M1','M2','M3','M4','M5','S1','S2')
    if($HostRow.PSObject.Properties['qaCase'] -and $HostRow.qaCase -eq 'G'){$targets+=@('G','Caja_06')}
    foreach($target in $targets){
        $p=Body-N2 $a $target;$q=Body-N2 $b $target;$r=Body-N2 $ClientRow $target
        if(!$p -or !$q -or !$r){return $false}
        $interpolated=[pscustomobject]@{x=$p.position.x+($q.position.x-$p.position.x)*$fraction;
            y=$p.position.y+($q.position.y-$p.position.y)*$fraction;z=$p.position.z+($q.position.z-$p.position.z)*$fraction}
        if((Distance-N2 $interpolated $r.position) -gt .25){return $false}
        $dot=[math]::Abs($p.rotation.x*$r.rotation.x+$p.rotation.y*$r.rotation.y+$p.rotation.z*$r.rotation.z+$p.rotation.w*$r.rotation.w)
        if($dot -lt [math]::Cos(10*[math]::PI/360)){return $false}
    }
    $true
}
# Lectura incremental del JSONL (Claude, 23-nov): releer y parsear el archivo entero en cada vuelta costaba ~1,6 s
# con 4,6 MB, y Converge-N2 solo daba dos vueltas en su plazo; con los mismos datos de o_F2, 632/634 pares coinciden.
$script:N2Tail=@{}
function Tail-N2($Context,[string]$Role,[string]$Event,[uint64]$FromTick=0) {
    $path=Join-Path (Join-Path $Context.folder $Role) 'events.jsonl'
    if(!(Test-Path -LiteralPath $path)){return}
    $key="$path|$Event";$offset=if($script:N2Tail.ContainsKey($key)){[long]$script:N2Tail[$key]}else{[long]0}
    $batch=[Fracture.QaTools.N2QaTrace]::Read($path,$Event,$FromTick,-1,$offset)
    $script:N2Tail[$key]=$batch.Offset
    foreach($line in $batch.Lines){
        try {$row=$line | ConvertFrom-Json} catch {throw "FALLA: JSONL corrupto: $path"}
        if(!$FromTick -or [uint64]$row.tick -ge $FromTick){$row}
    }
}
# Historia del host y snapshots del cliente se conservan por variante entre llamadas: un retorno tras tres
# coincidencias ya no descarta filas leídas que otra comprobación necesite (revisión 2 de Codex) (Claude, 23-nov).
$script:N2Conv=@{}
function Converge-N2($Context,[uint64]$After=0,[scriptblock]$Predicate={param($s) $true},[int]$Seconds=12) {
    if(!$Context.processes.ContainsKey('Cliente')){return}
    if($Context.PSObject.Properties['peerLeft'] -and $Context.peerLeft){return}
    # Solo el cliente diferido de F3, antes de su RequestJoin, queda fuera; cualquier otro cliente no listo agota el
    # plazo y da SIN EVIDENCIA (revisión 2 de Codex) (Claude, 23-nov).
    if($Context.PSObject.Properties['deferredClient'] -and $Context.deferredClient){return}
    if(!$script:N2Conv.ContainsKey($Context.folder)){$script:N2Conv[$Context.folder]=@{history=@{};rows=(New-Object 'Collections.Generic.List[object]')}}
    $store=$script:N2Conv[$Context.folder];$history=$store.history;$rows=$store.rows
    # Cada snapshot del cliente (fila tick de su JSONL, StateTick distinto) se compara con la historia del host en ese
    # tick; se espera a que el host haya escrito los ticks que necesita (Claude, 23-nov).
    $deadline=[DateTime]::UtcNow.AddSeconds($Seconds);$matched=0;$last=[uint64]0;$i=0;$seen=0;$failed=0
    do {
        $from=if($Context.case -eq 'S'){$After}else{0}
        foreach($c in @(Tail-N2 $Context Cliente tick -FromTick $from)){if($c.ready -and @($c.sentinels).Count -eq 2){$rows.Add($c)}}
        # Conservar todos los extremos de interpolación que las muestras locales necesitan,
        # también si RemoteRenderTime está atrasado respecto de After. Sin ventana fija supuesta.
        if($from){
            foreach($c in $rows){
                if([uint64]$c.sentinels[0].tick -le $After){continue}
                $from=[math]::Min($from,[math]::Floor($c.renderTime/$c.dt))
            }
        }
        if($Context.case -ne 'S' -or @($rows | Where-Object {$_.sentinels[0].tick -gt $After}).Count){
            foreach($h in @(Tail-N2 $Context Host tick -FromTick $from)){if($h.ready){$history["$($h.tick)"]=$h}}
        }
        for(;$i -lt $rows.Count;$i++){
            $c=$rows[$i];$tick=[uint64]$c.sentinels[0].tick
            if($tick -le $After -or $tick -eq $last){continue}
            $at=[uint64][math]::Floor($c.renderTime/$c.dt)
            if(!$history.ContainsKey("$tick") -or !$history.ContainsKey("$($at+1)")){break}  # el host aún no escribió esos ticks
            if(!(&$Predicate $c)){continue}
            $last=$tick;$seen++
            if(Compare-PairN2 $history["$tick"] $c $history){$matched++}else{$matched=0;$failed++}
            if($matched -ge 3){Check-N2 $Context 'convergencia' $true $true "3 snapshots;StateTick=$tick;poses a RemoteRenderTime;<=.25m/10grados;comparados=$seen;distintos=$failed";return}
        }
        Start-Sleep -Milliseconds 70
    }while([DateTime]::UtcNow -lt $deadline)
    throw "SIN EVIDENCIA: convergencia no demostrada en tres snapshots con ticks/poses alineados (comparados=$seen;distintos=$failed;filas=$($rows.Count);pendientes=$($rows.Count-$i))"
}
# Primera muestra lista del rol en el tick dado o después: mide el estado autoritativo de ese tick aunque el lanzador
# lo lea más tarde (la adhesión dura 256 ticks y una lectura tardía la encuentra vencida) (Claude, 23-nov).
function TickRow-N2($Context,[string]$Role,[uint64]$Tick) {
    Rows-N2 $Context $Role tick -FromTick $Tick | Where-Object {$_.ready -and $_.eventName -eq 'tick'} | Select-Object -First 1
}
