<# W6–W9 y N2R1, Windows Player. Sin Editor; nunca infiere PASA de un comando enviado. #>
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Build,
    [ValidateSet('W6','W7','W8','W9','N2R1','All')][string]$Case='All',
    [Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$qaTools=$PSScriptRoot
if(!$qaTools){$qaTools=Join-Path (Get-Location).Path 'tools'}
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $qaTools 'WindQa.Common.ps1'))))
if(Test-Path -LiteralPath $OutputDirectory){throw 'OutputDirectory debe ser nueva'}
$exe=(Resolve-Path -LiteralPath $Build).Path
if([IO.Path]::GetExtension($exe) -ne '.exe'){throw 'Build debe ser un ejecutable Windows'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$cases=if($Case -eq 'All'){@('W6','W7','W8','W9','N2R1')}else{@($Case)}
[ordered]@{schema='windqa-v1';build=$exe;sha256=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash;
    utc=[DateTime]::UtcNow.ToString('o');cases=$cases;base='6663ec8';
    note='Dos procesos locales, misma build. Entrada normal y waypoints, sin escribir simulación ni poses. Velocidad media de pose en ventanas iguales de 125..250ms al RemoteRenderTime, tolerancia 1m/s/.25m. No sustituye dos equipos ni prueba humana.'} |
    ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $out 'manifest.json') -Encoding UTF8
function Room-WQ {'w69-'+[guid]::NewGuid().ToString('N').Substring(0,12)}
function Pair-WQ([string]$Folder,[string]$Scene='Sandbox_Viento') {
    $room=Room-WQ
    $null=Start-WQ $exe $Folder Host $room $Scene;$null=Ready-WQ $Folder Host
    $null=Start-WQ $exe $Folder Cliente $room $Scene;$null=Ready-WQ $Folder Cliente
    $null=Wait-WQ $Folder Host {param($s) $s.players -eq 2}
    $room
}
function Scheduled-WQ([string]$Folder,[int]$Lead=256) {
    $h=Ready-WQ $Folder Host;$c=Ready-WQ $Folder Cliente
    [int](@($h.tick,$c.tick,$h.inputTick,$c.inputTick) | Measure-Object -Maximum).Maximum+$Lead
}
function Opposition-WQ([string]$Folder) {
    Suma-WQ $Folder
    Route-WQ $Folder Cliente Oposicion-Cliente
    Route-WQ $Folder Host Oposicion-Host
}
function Fault-WQ([string]$Name,[string]$Check,[string]$Message) {
    $v=if($Message.StartsWith('FALLA:')){'FALLA'}else{'SIN EVIDENCIA'}
    Result-WQ $Name $Check $v $Message
}
function Test-W6 {
    foreach($variant in 'suma','oposicion'){
        $d=Join-Path $out "W6-$variant"
        try {
            $null=Pair-WQ $d
            if($variant -eq 'suma'){Suma-WQ $d}
            else{Opposition-WQ $d}
            $tick=Scheduled-WQ $d
            $hi=Shot-WQ $d Host 4 -Tick $tick -NoWait
            $ci=Shot-WQ $d Cliente 4 -Tick $tick -NoWait
            $null=Wait-CommandWQ $d Host $hi;$null=Wait-CommandWQ $d Cliente $ci
            $beforeThird=Read-WQ $d Host
            $versionBefore=($beforeThird.actors | Where-Object player -eq $beforeThird.localPlayer).windVersion
            $third=Shot-WQ $d Host 4 -Tick ($tick+64) -NoWait
            $null=Wait-CommandWQ $d Host $third
            Start-Sleep -Seconds 3
            $h=@(Rows-WQ $d Host | Where-Object eventName -eq 'tick')
            $both=@($h | Where-Object {@($_.currents | Where-Object catalog -eq 4).Count -eq 2})
            $same=@($both | Where-Object {$_.currents[0].start -eq $_.currents[1].start})
            Check-WQ W6 "$variant-simultaneidad" ($same.Count -gt 0) ($same.Count -gt 0) "$d/Host.jsonl: dos corrientes sobre CatalogId=4 con StartTick igual; sin ese solapamiento no se certifica simultaneidad"
            $directions=$false
            if($both.Count){
                $a=$both[0].currents[0].direction;$b=$both[0].currents[1].direction;$dot=$a.x*$b.x+$a.z*$b.z
                $directions=if($variant -eq 'suma'){$dot -gt .9}else{$dot -lt -.9}
            }
            Check-WQ W6 "$variant-direcciones" ($both.Count -gt 0) $directions "${d}: producto escalar horizontal >.9 suma / <-.9 oposición"
            $over=@($h | Where-Object {@($_.currents).Count -gt 2 -or @($_.currents | Group-Object player | Where-Object Count -gt 1).Count})
            $results=@($h | Where-Object id -eq $third | ForEach-Object {$_.actors | Where-Object {$_.player -eq $beforeThird.localPlayer -and $_.windVersion -gt $versionBefore}})
            $reject=@($results | Where-Object {$_.windReason -in 'Cooldown','PlayerLimit','TeamLimit'})
            $acceptedThird=@($results | Where-Object windReason -eq 'Accepted')
            Check-WQ W6 "$variant-cupos-tercer-intento" ($both.Count -gt 0 -and ($reject.Count -gt 0 -or $acceptedThird.Count -gt 0)) (!$over.Count -and !$acceptedThird.Count) "${d}: 1/jugador, 2/equipo, versión nueva del resultado del tercer tiro; Accepted durante solapamiento es FALLA"
            Compare-SnapshotsWQ W6 $d;Motion-WQ W6 $d
            # Selección desconocida atraviesa lector/mapper y no puede degradarse a Push.
            Reset-WQ $d
            $before=Read-WQ $d Host
            $null=Send-WQ $d Host @{action='unknown';seconds=.5;ability='None'}
            $after=Read-WQ $d Host
            $unchanged=(AbilitySignature-WQ $before) -ceq (AbilitySignature-WQ $after)
            Check-WQ W6 "$variant-seleccion-invalida" ($before.ready -and $after.ready) ($unchanged -and !@($after.currents).Count) "${d}: versiones/recargas/resultados sin cambios tras None por lector normal"
            # El lector normal nunca genera bits de selección incompatibles ni secuencias de dominio duplicadas.
            Result-WQ W6 "$variant-paquete-forjado-duplicado" 'SIN EVIDENCIA' 'No se inyectan paquetes fuera del lector. NetWindInputTests/NetWindSnapshotTests cubren esto de forma pura; falta observación de rechazo de paquete incompatible/duplicado en red real.'
        }catch{Fault-WQ W6 $variant $_.Exception.Message}finally{Stop-WQ}
    }
}
function Test-W7 {
    $d=Join-Path $out 'W7'
    try {
        $room=Pair-WQ $d
        Suma-WQ $d
        # Conservar dos procesos: salir/reentrar por el gateway, sin arrancar un tercer jugador.
        $null=Send-WQ $d Cliente @{action='leave'}
        $null=Wait-WQ $d Host {param($s) $s.players -eq 1}
        $id=Shot-WQ $d Host 4 -NoWait
        $null=Wait-WQ $d Host {param($s) @($s.currents).Count -eq 1}
        $null=Send-WQ $d Cliente @{action='session';room=$room}
        $null=Ready-WQ $d Cliente;$null=Wait-CommandWQ $d Host $id
        $rows=@(Rows-WQ $d Cliente)
        $bound=@($rows | Where-Object eventName -eq 'presentation_bound' | Select-Object -Last 1)
        $first=@($rows | Where-Object {$bound.Count -and $_.wall -ge $bound[0].wall -and $_.eventName -eq 'snapshot'} | Select-Object -First 1)
        Check-WQ W7 'entrada-durante-corriente' (@($first | Where-Object {@($_.currents).Count -eq 1}).Count -eq 1) ($true) "$d/Cliente.jsonl primer snapshot tras reentrada, sin recomenzar duración"
        Compare-SnapshotsWQ W7 $d
        $history=@($rows | Where-Object {$bound.Count -and $_.wall -ge $bound[0].wall -and $_.eventName -eq 'wind_message'})
        Check-WQ W7 'sin-mensaje-historico' ($first.Count -gt 0) (!$history.Count) "${d}: suscripción local WindResolved sin replay; no se ha disparado desde cliente"
        $client=@($rows | Where-Object {$_.eventName -eq 'snapshot' -and $_.ready})
        Check-WQ W7 'sin-simulacion-cliente' ($client.Count -gt 0) (!@($client | Where-Object {@($_.bodies | Where-Object {!$_.kinematic}).Count}).Count) "${d}: todas las cajas proxy cinemáticas; Motion-WQ solo observa host"
        # Preparar dos corrientes nuevas en oposición, salir y solicitar tercera desde una nueva vida.
        Reset-WQ $d;Opposition-WQ $d
        Start-Sleep -Seconds 4
        $tick=Scheduled-WQ $d
        $hi=Shot-WQ $d Host 4 -Tick $tick -NoWait;$ci=Shot-WQ $d Cliente 4 -Tick $tick -NoWait
        $null=Wait-CommandWQ $d Host $hi;$null=Wait-CommandWQ $d Cliente $ci
        $null=Send-WQ $d Cliente @{action='leave'}
        $left=Wait-WQ $d Host {param($s) $s.players -eq 1}
        Check-WQ W7 'salir-no-libera-plaza' ($left.ready) (@($left.currents).Count -eq 2) "${d}: snapshot host inmediatamente tras cierre cliente"
        $null=Send-WQ $d Cliente @{action='session';room=$room};$null=Ready-WQ $d Cliente
        # B -> pasillo libre; evita un tiro fuera de alcance desde B. La negociación y el trayecto
        # pueden agotar los 3s: conservar SIN EVIDENCIA, nunca reiniciar/ampliar las corrientes.
        Route-WQ $d Cliente W7-reentrada
        $s=Ready-WQ $d Cliente;$attemptTick=[math]::Max($s.tick,$s.inputTick)+32;$aim=Aim-WQ $s 4
        $third=Send-WQ $d Cliente @{action='shot';ability='Wind';tick=$attemptTick;seconds=.15;yaw=$aim.yaw;pitch=$aim.pitch} -NoWait
        $null=Wait-CommandWQ $d Cliente $third
        $h=@(Rows-WQ $d Host | Where-Object eventName -eq 'tick')
        $live=@($h | Where-Object {$_.tick -ge $attemptTick -and $_.tick -le $attemptTick+16 -and @($_.currents).Count -eq 2 -and
            @($_.actors | Where-Object {$_.player -eq $s.localPlayer -and $_.windVersion -gt 0 -and $_.windReason -ne 'OutOfRange' -and $_.windReason -ne 'NoTarget'}).Count})
        $rejected=@($live | Where-Object {@($_.actors | Where-Object {$_.player -eq $s.localPlayer -and $_.windVersion -gt 0 -and $_.windReason -in 'TeamLimit','PlayerLimit','Cooldown'}).Count})
        Check-WQ W7 'reentrada-tercera-rechazada' ($live.Count -gt 0) ($rejected.Count -gt 0) "${d}: rechazo solo certificado si las dos corrientes originales seguían vigentes al intentar tras reentrada"
    }catch{Fault-WQ W7 'recorrido' $_.Exception.Message}finally{Stop-WQ}
}
function Test-W8 {
    $d=Join-Path $out 'W8'
    try {
        $null=Pair-WQ $d
        Suma-WQ $d
        for($session=1;$session -le 2;$session++){
            foreach($actor in 'Host','Cliente'){
                $null=Shot-WQ $d $actor 4
                $before=Read-WQ $d Host
                Check-WQ W8 "s$session-$actor-precondicion" ($before.ready -and @($before.currents).Count -gt 0) $true "${d}: corriente realmente activa antes de frontera"
                $null=Send-WQ $d $actor @{action='capture';seconds=1.2;held=$true}
                Start-Sleep -Seconds 4
                $s=Read-WQ $d Host
                # Ids son por rol; para Cliente consultar su propio último id, no el id de Host.
                $captureId=(Read-WQ $d $actor).id
                $events=@(Rows-WQ $d $actor | Where-Object {$_.id -eq $captureId -and $_.eventName -in 'capture_lost','capture_restored'})
                $lost=@($events | Where-Object {$_.eventName -eq 'capture_lost' -and @($_.currents).Count -gt 0})
                Check-WQ W8 "s$session-$actor-captura" ($events.Count -eq 2 -and $lost.Count -eq 1) (!@($s.currents).Count) "${d}: OnDisable/OnEnable del lector con corriente vigente, botón mantenido descartado, sin resurrección"
                Reset-WQ $d;Start-Sleep -Seconds 4
                $null=Shot-WQ $d $actor 4
                $tick=Scheduled-WQ $d -Lead 64
                $shot=Shot-WQ $d $actor 4 -Tick $tick -NoWait
                $other=if($actor -eq 'Host'){'Cliente'}else{'Host'}
                $reset=Send-WQ $d $other @{action='reset';ability='Magnetism';tick=$tick;seconds=.35} -NoWait
                $null=Wait-CommandWQ $d $actor $shot;$null=Wait-CommandWQ $d $other $reset
                $s=Read-WQ $d Host
                $consumed=@(Rows-WQ $d Host | Where-Object {$_.eventName -eq 'consumed' -and $_.tick -eq $tick})
                $players=@($consumed | ForEach-Object {([regex]::Match($_.detail,'player=(\d+)')).Groups[1].Value} | Select-Object -Unique)
                $activeBefore=@(Rows-WQ $d Host | Where-Object {$_.eventName -eq 'tick' -and $_.tick -eq $tick-1 -and @($_.currents).Count -gt 0})
                Check-WQ W8 "s$session-$actor-reset-magnetico" ($s.ready -and $players.Count -eq 2 -and $activeBefore.Count -eq 1) (!@($s.currents).Count) "${d}: corriente activa el tick anterior, reset y tiro consumidos mismo tick por dos actores, sin corrientes"
                Reset-WQ $d;Start-Sleep -Seconds 4
                $prior=Read-WQ $d Host
                # R alcanza el umbral en ~4s, viento dura 3s: disparar desde el otro jugador junto al umbral.
                $start=Scheduled-WQ $d
                $r=Send-WQ $d $actor @{action='retry';tick=$start;seconds=4.4} -NoWait
                $wind=Shot-WQ $d $other 4 -Tick ($start+[int](3.5/$prior.dt)) -NoWait
                $null=Wait-CommandWQ $d $actor $r;$null=Wait-CommandWQ $d $other $wind
                $h=Wait-WQ $d Host {param($s) $s.restarts -gt $prior.restarts}
                $c=Wait-WQ $d Cliente {param($s) $s.restarts -eq $h.restarts}
                $live=@(Rows-WQ $d Host | Where-Object {$_.eventName -eq 'tick' -and $_.tick -gt $start+[int](3.3/$prior.dt) -and
                    $_.restarts -eq $prior.restarts -and @($_.currents).Count -gt 0})
                Check-WQ W8 "s$session-$actor-R-epoca" ($h.ready -and $c.ready -and $live.Count -gt 0) ($h.epoch -gt $prior.epoch -and $h.epoch -eq $c.epoch -and !@($h.currents).Count -and !@($c.currents).Count) "${d}: corriente activa junto al umbral real de R, época nueva en ambos, sin corrientes"
                Start-Sleep -Seconds 2
                $h=Read-WQ $d Host;$c=Read-WQ $d Cliente
                Check-WQ W8 "s$session-$actor-sin-resurreccion" ($h.ready -and $c.ready) (!@($h.currents).Count -and !@($c.currents).Count) "${d}: muestras dos segundos después de R"
                Suma-WQ $d
            }
            if($session -eq 1){
                $room=Room-WQ
                $null=Send-WQ $d Cliente @{action='leave'}
                $null=Send-WQ $d Host @{action='session';room=$room}
                $null=Ready-WQ $d Host
                $null=Send-WQ $d Cliente @{action='session';room=$room};$null=Ready-WQ $d Cliente
                Suma-WQ $d
                $h=Read-WQ $d Host;$c=Read-WQ $d Cliente
                $closed=@(Rows-WQ $d Host | Where-Object eventName -eq 'closed' | Select-Object -Last 1)
                Check-WQ W8 'dos-sesiones-limpias' ($closed.Count -gt 0) ($closed[0].runners -eq 0 -and $closed[0].windWorlds -eq 0 -and $h.runners -eq 1 -and $h.windWorlds -eq 1 -and $c.windWorlds -eq 1 -and !@($h.currents).Count) "${d}: mismos dos procesos, cierre gateway y sala nueva sin mundos anteriores"
            }
        }
    }catch{Fault-WQ W8 'recorrido' $_.Exception.Message}finally{Stop-WQ}
}
function Test-W9 {
    foreach($actor in 'Host','Cliente'){
        $d=Join-Path $out "W9-$actor"
        try {
            $null=Pair-WQ $d
            # Pareja nueva por actor: el compañero queda fuera del corredor medido.
            if($actor -eq 'Host'){Route-WQ $d Cliente W9-park-Cliente}
            $deltas=@()
            foreach($catalog in 2,4,5){
                Reset-WQ $d;Start-Sleep -Seconds 4
                $s=Read-WQ $d $actor;$b=Body-WQ $s $catalog
                $route=if($catalog -eq 2){'W9-2'}elseif($catalog -eq 4){'W9-4-desde2'}else{'W9-5'}
                Route-WQ $d $actor $route
                $tick=Scheduled-WQ $d
                $null=Shot-WQ $d $actor $catalog -Tick $tick
                Start-Sleep -Seconds 3
                $rows=@(Rows-WQ $d Host | Where-Object {$_.eventName -eq 'motion' -and $_.tick -ge $tick -and $_.tick -lt $tick+192 -and $_.detail -match "^catalog=$catalog;"})
                if($rows.Count){$deltas+=DeltaSpeed-WQ $rows[0]}
                $expectedMass=if($catalog -eq 2){10}elseif($catalog -eq 4){25}else{60}
                Check-WQ W9 "$actor-masa-$expectedMass" ($rows.Count -gt 0) ($b.mass -eq $expectedMass) "${d}: masa $($b.mass) kg; before/after/expected en motion, ventana del tiro actual"
            }
            $equal=$deltas.Count -eq 3
            if($equal){$equal=[math]::Abs($deltas[0]-$deltas[1]) -lt .001 -and [math]::Abs($deltas[0]-$deltas[2]) -lt .001 -and $deltas[0] -gt .01}
            Check-WQ W9 "$actor-igual-delta-v" ($deltas.Count -eq 3) $equal "${d}: primera integración observada por masa; delta-v=$($deltas -join ','); diferencia <=.001m/s"
            Route-WQ $d $actor W9-4-desde5
            foreach($order in 'Gravity-Wind','Wind-Gravity'){
                Reset-WQ $d;Start-Sleep -Seconds 4
                $s=Read-WQ $d $actor;$b=Body-WQ $s 4
                $tick=Scheduled-WQ $d;$a,$bkind=$order.Split('-')
                $i=Shot-WQ $d $actor 4 -Ability $a -Tick $tick -NoWait
                $null=Wait-CommandWQ $d $actor $i
                $j=Shot-WQ $d $actor 4 -Ability $bkind -Tick ($tick+64) -NoWait
                $null=Wait-CommandWQ $d $actor $j
                Start-Sleep -Seconds 2
                foreach($role in 'Host','Cliente'){
                    $rows=@(Rows-WQ $d $role | Where-Object { $_.tick -ge $tick -and $_.tick -le $tick+192 -and
                        @($_.currents | Where-Object catalog -eq 4).Count -gt 0 -and @( $_.bodies | Where-Object {$_.catalog -eq 4 -and $_.gravity}).Count -gt 0 })
                    Check-WQ W9 "$actor-$order-$role" ($rows.Count -gt 0) ($rows.Count -gt 0) "$d/$role.jsonl: gravedad y viento simultáneos sobre CatalogId=4, orden de entrada en input/consumed"
                }
            }
            Motion-WQ W9 $d;Compare-SnapshotsWQ W9 $d
        }catch{Fault-WQ W9 "$actor-recorrido" $_.Exception.Message}finally{Stop-WQ}
    }
}
function Test-N2R1 {
    foreach($actor in 'Host','Cliente'){
        $d=Join-Path $out "N2R1-$actor"
        try {
            $null=Pair-WQ $d N2_CampoMagnetico
            $s=Read-WQ $d $actor;$box=Body-WQ $s 4
            Check-WQ N2R1 "$actor-configuracion" $s.ready $s.captureRequiresGravity "${d}: CaptureRequiresAlteredGravity activo en N2"
            Route-WQ $d $actor N2R1-4
            $start=(Read-WQ $d Host).tick
            $null=Shot-WQ $d $actor 4 -Ability Magnetism
            Start-Sleep -Seconds 27
            foreach($role in 'Host','Cliente'){
                $rows=@(Rows-WQ $d $role | Where-Object {$_.tick -gt $start -and $_.ready -and $_.eventName -in 'tick','snapshot'})
                $charged=@($rows | Where-Object {@($_.bodies | Where-Object {$_.catalog -eq 4 -and $_.polarity -eq -1 -and !$_.gravity}).Count})
                $span=if($charged.Count -ge 2){($charged[-1].tick-$charged[0].tick)*$charged[0].dt}else{0}
                $bad=@($charged | Where-Object {$_.latched -ne 0 -or $_.gate})
                $continuous=$charged.Count -ge 2
                for($i=1;$i -lt $charged.Count;$i++){if(($charged[$i].tick-$charged[$i-1].tick)*$charged[$i].dt -gt .25){$continuous=$false}}
                Check-WQ N2R1 "$actor-sin-gravedad-$role" ($span -ge 25 -and $continuous) (!$bad.Count) "$d/$role.jsonl: carga opuesta y gravedad inactiva durante $span s (mínimo25, huecos<=.25s), sin captura ni compuerta"
            }
            $gravityStart=Read-WQ $d $actor
            $null=Shot-WQ $d $actor 4 -Ability Gravity
            $h=Wait-WQ $d Host {param($s) $s.latched -ne 0 -and $s.gate} -Timeout 12
            $c=Wait-WQ $d Cliente {param($s) $s.latched -eq $h.latched -and $s.gate} -Timeout 12
            $hostRows=@(Rows-WQ $d Host)
            $capture=Find-GravityCaptureWQ $hostRows $gravityStart.tick $gravityStart.localPlayer $box.networkId
            $target=Body-WQ $h 4
            $lastGravity=if($capture.GravitySample){"tick=$($capture.GravitySample.tick), gravity=$((Body-WQ $capture.GravitySample 4).gravity), polarity=$((Body-WQ $capture.GravitySample 4).polarity)"}else{'ausente'}
            $detail="${d}: CatalogId=4, T=$($capture.Capture.tick); última muestra con gravedad requerida: $lastGravity; distancia=$($capture.GapSeconds)s (<=.25s); consumo=$($capture.ConsumedTick) (<=T)"
            Check-WQ N2R1 "$actor-captura-misma-pieza" $capture.Observed ($capture.Passed -and $h.latched -eq $target.networkId -and $c.latched -eq $target.networkId -and $h.gate -and $c.gate) "$detail; misma identidad en ambos, compuerta abierta"
            $attached=@($hostRows | Where-Object {$capture.Capture -and $_.ready -and $_.eventName -in 'tick','snapshot' -and $_.tick -ge $capture.Capture.tick -and
                @($_.bodies | Where-Object {$_.catalog -eq 4 -and $_.networkId -eq $box.networkId -and $_.attached}).Count})
            $gravityRemaining=@($attached | Where-Object {(Body-WQ $_ 4).gravity -ne $false})
            Check-WQ N2R1 "$actor-gravedad-retirada-al-capturar" ($attached.Count -gt 0) (!$gravityRemaining.Count) "$detail; informativa D-041: gravity=false al estar attached desde T; muestras=$($attached.Count), sin retirada=$($gravityRemaining.Count)"
        }catch{Fault-WQ N2R1 $actor $_.Exception.Message}finally{Stop-WQ}
    }
}
try {
    foreach($name in $cases){
        switch($name){'W6'{Test-W6}'W7'{Test-W7}'W8'{Test-W8}'W9'{Test-W9}'N2R1'{Test-N2R1}}
        $null=Export-WQ $out $cases
    }
}finally{
    Stop-WQ
    foreach($name in $cases){
        $dirs=@(Get-ChildItem -LiteralPath $out -Directory | Where-Object {$_.Name -like "$name*"})
        $logs=@($dirs | Get-ChildItem -Filter '*.log' -Recurse -File)
        $bad=@($logs | Select-String -Pattern 'Exception|\[Error|\[Assert')
        Check-WQ $name 'logs' ($logs.Count -ge 2) (!$bad.Count) "Logs ambos roles, errores encontrados=$($bad.Count); revisar advertencias manualmente"
    }
    $summary=@(Export-WQ $out $cases)
    $summary | Format-Table -AutoSize
}
if(@($summary | Where-Object resultado -ne 'PASA').Count){throw "QA incompleto: $out/veredictos.csv"}
