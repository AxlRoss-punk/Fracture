# Solo funciones; importar no lanza procesos. PowerShell 5.1.
Set-StrictMode -Version Latest
$script:WindProcesses=New-Object 'Collections.Generic.List[Diagnostics.Process]'
$script:WindIds=@{}
$script:WindVerdicts=New-Object 'Collections.Generic.List[object]'
# Único lugar de coordenadas XZ (pies); ajustar aquí tras observar la build, nunca colocar avatares.
$script:WindRoutes=@{
    'Suma-Cliente-stage'=@(@(5.25,-10),@(5.25,-6))
    'Suma-Host-spawn'=@(@(5.25,-14),@(5.25,-10),@(3,-8))
    'Suma-Host-return'=@(@(5.25,-4.25),@(5.25,-8),@(3,-8))
    'Suma-Host-swap'=,@(3,-6)
    'Suma-Host-final'=,@(3,-8)
    'Suma-Cliente-spawn'=@(@(5.25,-14),@(5.25,-10),@(5.25,-8))
    'Suma-Cliente'=,@(5.25,-8)
    'Oposicion-Cliente'=@(@(5.25,-4.25),@(8.5,-4.25),@(8.5,1),@(6.5,1))
    'Oposicion-Host'=@(@(5.25,-8),@(5.25,-4.25),@(6.5,-4.25))
    'W7-reentrada'=@(@(5.25,-14),@(5.25,-10))
    'W9-park-Cliente'=@(@(5.25,-10),@(3,-6))
    'W9-2'=@(@(5.25,-14),@(5.25,-10),@(3,-8.5),@(-4.6,-8.5),@(-4.6,-10))
    'W9-4-desde2'=@(@(-4.6,-8.5),@(3,-8.5),@(5.25,-8.5),@(5.25,-4.25),@(6.5,-4.25))
    'W9-5'=@(@(8.5,-4.25),@(8.5,1),@(10,1))
    'W9-4-desde5'=@(@(8.5,1),@(8.5,-4.25),@(6.5,-4.25))
    'N2R1-4'=@(@(0,6),@(0,16),@(0,20),@(-3,20),@(-3,23.4),@(1,23.4),@(1,28.5),@(0,29))
}
function Quote-WQ([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Start-WQ([string]$Exe,[string]$Folder,[string]$Role,[string]$Room,[string]$Scene) {
    $null=New-Item -ItemType Directory -Force -Path $Folder
    $Folder=[IO.Path]::GetFullPath($Folder)
    if(Test-Path -LiteralPath (Join-Path $Folder "$Role.jsonl")){throw 'No se puede sobrescribir evidencia'}
    $launch=@('-fracture-windqa',$Folder,'-fracture-windqa-role',$Role,'-fracture-scene',$Scene,
        '-fracture-report','-fracture-nosentinel','-screen-fullscreen','0','-screen-width','960','-screen-height','540',
        '-logFile',(Join-Path $Folder "$Role.log"))
    if($Role -eq 'Host'){$launch+=@('-fracture-host',$Room)}else{$launch+=@('-fracture-join',$Room)}
    $p=Start-Process -FilePath $Exe -WorkingDirectory (Split-Path -Parent $Exe) -WindowStyle Hidden -PassThru `
        -ArgumentList (($launch | ForEach-Object {Quote-WQ $_}) -join ' ')
    $script:WindProcesses.Add($p)
    [ordered]@{pid=$p.Id;role=$Role;arguments=$launch;utc=[DateTime]::UtcNow.ToString('o')} |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Folder "$Role.launch.json") -Encoding UTF8
    $p
}
function Stop-WQ {
    foreach($p in $script:WindProcesses){if(!$p.HasExited){$p.Kill();$p.WaitForExit()}}
    $script:WindProcesses.Clear()
}
function Read-WQ([string]$Folder,[string]$Role) {
    $path=Join-Path $Folder "$Role.state.json"
    if(!(Test-Path -LiteralPath $path)){return $null}
    # File.Replace necesita compartir Delete; Get-Content retenía el archivo y podía devolver null en la carrera.
    try {
        $stream=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $reader=New-Object IO.StreamReader($stream,[Text.Encoding]::UTF8)
        try {$raw=$reader.ReadToEnd()}finally{$reader.Dispose()}
        Normalize-StateWQ ($raw | ConvertFrom-Json)
    } catch {return $null}
}
function Normalize-StateWQ($State) {
    if($null -eq $State){return $null}
    foreach($field in 'bodies','actors','currents','cooldowns'){
        if(!$State.PSObject.Properties[$field]){$State | Add-Member -NotePropertyName $field -NotePropertyValue @()}
        elseif($null -eq $State.$field){$State.$field=@()}
    }
    $State
}
function Wait-WQ([string]$Folder,[string]$Role,[scriptblock]$Until,[int]$Timeout=90) {
    $deadline=[DateTime]::UtcNow.AddSeconds($Timeout)
    do {
        $s=Read-WQ $Folder $Role
        if($s){
            if($s.errors -gt 0){throw "FALLA: $Role errors=$($s.errors): $($s.failure)"}
            if(&$Until $s){return $s}
        }
        Start-Sleep -Milliseconds 40
    }while([DateTime]::UtcNow -lt $deadline)
    throw "SIN EVIDENCIA: timeout $Role $Folder"
}
function Ready-WQ([string]$Folder,[string]$Role) {
    Wait-WQ $Folder $Role {param($s) $s.ready -and @($s.bodies).Count -eq 5 -and ($s.scene -ne 'Sandbox_Viento' -or $s.epoch -gt 0)}
}
function Send-WQ([string]$Folder,[string]$Role,[hashtable]$Command,[switch]$NoWait) {
    $key="$Folder/$Role"
    if(!$script:WindIds.ContainsKey($key)){$script:WindIds[$key]=0}
    $Command.id=++$script:WindIds[$key]
    if(!$Command.ContainsKey('tick')){
        # El Player programa InputTick+8 al recibirla; no fabricar una cita desde una lectura fallida/obsoleta.
        $Command.tick=0
    }
    $path=Join-Path $Folder "$Role.command.json"
    $Command | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$path.tmp" -Encoding UTF8
    Move-Item -LiteralPath "$path.tmp" -Destination $path -Force
    if($NoWait){return $Command.id}
    Wait-CommandWQ $Folder $Role $Command.id
}
function Wait-CommandWQ([string]$Folder,[string]$Role,[int]$Id) {
    $s=Wait-WQ $Folder $Role {param($s) $s.id -eq $Id -and $s.done}
    if($s.failure){throw $s.failure};$s
}
function Rows-WQ([string]$Folder,[string]$Role) {
    $path=Join-Path $Folder "$Role.jsonl"
    if(!(Test-Path -LiteralPath $path)){return}
    # Leer solo líneas completas; el escritor puede estar publicando la última.
    $stream=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
    $reader=New-Object IO.StreamReader($stream,[Text.Encoding]::UTF8)
    try {$content=$reader.ReadToEnd()}finally{$reader.Dispose()}
    $end=$content.LastIndexOf("`n")
    if($end -lt 0){return}
    foreach($raw in ($content.Substring(0,$end) -split '\r?\n')){
        $line=$raw.TrimEnd("`r")
        if(!$line){continue}
        if(!$line.EndsWith('}')){throw "FALLA: línea JSONL completa corrupta en $path"}
        try {$line | ConvertFrom-Json} catch {throw "FALLA: JSONL corrupto en $path"}
    }
}
function Result-WQ([string]$Case,[string]$Check,[string]$Verdict,[string]$Evidence) {
    $script:WindVerdicts.Add([pscustomobject]@{caso=$Case;prueba=$Check;resultado=$Verdict;evidencia=$Evidence})
    Write-Host "$Case/$Check : $Verdict"
}
function Check-WQ([string]$Case,[string]$Check,[bool]$Observed,[bool]$Passed,[string]$Evidence) {
    $verdict=if(!$Observed){'SIN EVIDENCIA'}elseif($Passed){'PASA'}else{'FALLA'}
    Result-WQ $Case $Check $verdict $Evidence
}
function Export-WQ([string]$Out,[string[]]$Cases) {
    $script:WindVerdicts | Export-Csv -LiteralPath (Join-Path $Out 'comprobaciones.csv') -NoTypeInformation -Encoding UTF8
    $summary=foreach($case in $Cases){
        $rows=@($script:WindVerdicts | Where-Object caso -eq $case)
        $verdict=if(@($rows | Where-Object resultado -eq 'FALLA').Count){'FALLA'}
            elseif(!$rows.Count -or @($rows | Where-Object resultado -ne 'PASA').Count){'SIN EVIDENCIA'}else{'PASA'}
        [pscustomobject]@{caso=$case;resultado=$verdict;comprobaciones=$rows.Count}
    }
    $summary | Export-Csv -LiteralPath (Join-Path $Out 'veredictos.csv') -NoTypeInformation -Encoding UTF8
    $summary
}
function Body-WQ($State,[int]$Catalog) {
    if($null -eq $State -or !$State.PSObject.Properties['bodies']){return $null}
    $State.bodies | Where-Object catalog -eq $Catalog | Select-Object -First 1
}
function Find-GravityCaptureWQ($Rows,[int]$AfterTick,[int]$Player,[uint32]$NetworkId) {
    # Solo muestras autoritativas listas, posteriores al tiro; nunca mezclar identidades del catálogo.
    $samples=@($Rows | Where-Object {$_.ready -and $_.tick -gt $AfterTick -and $_.eventName -in 'tick','snapshot'} | Sort-Object tick)
    $result=[pscustomobject]@{Observed=($samples.Count -gt 0);Passed=$false;Capture=$null;GravitySample=$null;GapSeconds=$null;ConsumedTick=$null}
    $sameBody=@($samples | Where-Object {$body=Body-WQ $_ 4;$body -and $body.networkId -eq $NetworkId})
    $result.Capture=$sameBody | Where-Object {$_.latched -eq $NetworkId -and (Body-WQ $_ 4).attached} | Select-Object -First 1
    if(!$result.Capture){return $result}
    $t=$result.Capture.tick
    $result.GravitySample=$sameBody | Where-Object tick -lt $t | Select-Object -Last 1
    # Compatibilidad con trazas que aún observan gravedad en la propia fila de captura.
    $body=Body-WQ $result.Capture 4
    if($body.gravity -eq $true -and $body.polarity -eq -1){$result.GravitySample=$result.Capture}
    $consumed=@($Rows | Where-Object {$_.ready -and $_.tick -gt $AfterTick -and $_.tick -le $t -and
        $_.eventName -eq 'consumed' -and $_.detail -match '(^|;)selection=Gravity(;|$)' -and
        $_.detail -match "(^|;)player=$Player(;|$)"} | ForEach-Object {$_.tick})
    # resultTick permite verificar el mismo consumo cuando no se exportó el evento.
    $consumed+=@($samples | Where-Object tick -le $t | ForEach-Object {
        $rowTick=$_.tick
        $_.actors | Where-Object {$_.player -eq $Player -and $_.resultTick -gt $AfterTick -and $_.resultTick -le $rowTick} |
            ForEach-Object {$_.resultTick}
    })
    $result.ConsumedTick=$consumed | Sort-Object | Select-Object -First 1
    if(!$result.GravitySample){return $result}
    $result.GapSeconds=($t-$result.GravitySample.tick)*$result.Capture.dt
    $body=Body-WQ $result.GravitySample 4
    $result.Passed=$NetworkId -ne 0 -and $body.gravity -eq $true -and $body.polarity -eq -1 -and
        $result.Capture.dt -gt 0 -and $result.GapSeconds -ge 0 -and $result.GapSeconds -le .25 -and $null -ne $result.ConsumedTick
    $result
}
function AbilitySignature-WQ($State) {
    @($State.actors | Sort-Object player | Select-Object player,life,pushReady,gravityReady,resultTick,windVersion,magneticVersion) |
        ConvertTo-Json -Depth 4 -Compress
}
function Move-WQ([string]$Folder,[string]$Role,[double]$X,[double]$Z) {
    $null=Send-WQ $Folder $Role @{action='move';x=$X;z=$Z;yaw=0;pitch=0;seconds=25}
}
function Route-WQ([string]$Folder,[string]$Role,[string]$Name) {
    if(!$script:WindRoutes.ContainsKey($Name)){throw "Ruta QA desconocida: $Name"}
    $points=@($script:WindRoutes[$Name] | ForEach-Object {@{x=$_[0];y=0;z=$_[1]}})
    $null=Send-WQ $Folder $Role @{action='move';route=$Name;waypoints=$points;yaw=0;pitch=0;seconds=25}
}
function Suma-WQ([string]$Folder) {
    $h=Ready-WQ $Folder Host;$c=Ready-WQ $Folder Cliente
    if($h.feet.z -lt -11){
        # El que ocupa B sale primero. R usa los checkpoints y puede intercambiar B/C entre roles.
        if($h.feet.x -lt $c.feet.x){
            Route-WQ $Folder Host Suma-Cliente-stage
            Route-WQ $Folder Cliente Suma-Host-spawn
            Route-WQ $Folder Host Suma-Host-swap
            Route-WQ $Folder Cliente Suma-Cliente
            Route-WQ $Folder Host Suma-Host-final
            return
        }
        Route-WQ $Folder Cliente Suma-Cliente-stage
        Route-WQ $Folder Host Suma-Host-spawn
    }elseif($h.feet.x -gt 4){Route-WQ $Folder Host Suma-Host-return}
    $c=Ready-WQ $Folder Cliente
    if($c.feet.z -lt -11){Route-WQ $Folder Cliente Suma-Cliente-spawn}
    elseif((Distance-WQ $c.feet ([pscustomobject]@{x=5.25;y=$c.feet.y;z=-8})) -gt .3){Route-WQ $Folder Cliente Suma-Cliente}
}
function Aim-WQ($State,[int]$Catalog) {
    $body=Body-WQ $State $Catalog
    if(!$body){throw 'SIN EVIDENCIA: objetivo ausente'}
    $x=$body.position.x-$State.eye.x;$z=$body.position.z-$State.eye.z
    $y=$body.position.y-$State.eye.y
    @{yaw=[math]::Atan2($x,$z)*180/[math]::PI;pitch=-[math]::Atan2($y,[math]::Sqrt($x*$x+$z*$z))*180/[math]::PI}
}
function Shot-WQ([string]$Folder,[string]$Role,[int]$Catalog,[string]$Ability='Wind',[int]$Tick=0,[switch]$NoWait) {
    $s=Ready-WQ $Folder $Role;$aim=Aim-WQ $s $Catalog
    $c=@{action='shot';ability=$Ability;yaw=$aim.yaw;pitch=$aim.pitch;seconds=.35}
    if($Tick -gt 0){$c.tick=$Tick}
    Send-WQ $Folder $Role $c -NoWait:$NoWait
}
function Reset-WQ([string]$Folder) {
    $null=Send-WQ $Folder Host @{action='reset';ability='Magnetism';seconds=.35}
    Start-Sleep -Milliseconds 500
}
function Distance-WQ($A,$B) {
    $distance=[math]::Sqrt([math]::Pow($A.x-$B.x,2)+[math]::Pow($A.y-$B.y,2)+[math]::Pow($A.z-$B.z,2))
    if([double]::IsNaN($distance) -or [double]::IsInfinity($distance)){return [double]::PositiveInfinity}
    $distance
}
function PoseAt-WQ($Index,[uint64]$Epoch,[double]$Dt,[double]$Time,[int]$Catalog,[uint32]$NetworkId) {
    if($Dt -le 0 -or [double]::IsNaN($Time) -or [double]::IsInfinity($Time)){return $null}
    $at=$Time/$Dt;$low=[int][math]::Floor($at);$high=$low+1
    $ka="${Epoch}:$low";$kb="${Epoch}:$high"
    if(!$Index.ContainsKey($ka) -or !$Index.ContainsKey($kb)){return $null}
    $a=Body-WQ $Index[$ka] $Catalog;$b=Body-WQ $Index[$kb] $Catalog
    if(!$a -or !$b -or $a.networkId -ne $NetworkId -or $b.networkId -ne $NetworkId){return $null}
    $t=$at-$low
    [pscustomobject]@{x=$a.position.x+($b.position.x-$a.position.x)*$t;y=$a.position.y+($b.position.y-$a.position.y)*$t;z=$a.position.z+($b.position.z-$a.position.z)*$t}
}
function WindowVelocity-WQ($Start,$End,[double]$Seconds) {
    [pscustomobject]@{x=($End.x-$Start.x)/$Seconds;y=($End.y-$Start.y)/$Seconds;z=($End.z-$Start.z)/$Seconds}
}
function AlignedMotion-WQ($HostRows,$ClientRows) {
    # Derivar ambos extremos del MISMO intervalo renderizado. 125 ms limita la amplificación
    # de error de pose; conservar 1 m/s y .25 m. No afirmar velocidad instantánea ni física proxy.
    $index=@{};foreach($r in $HostRows){$index["$($r.epoch):$($r.tick)"]=$r}
    $history=New-Object 'Collections.Generic.List[object]'
    foreach($r in $ClientRows){
        if($history.Count -and ($r.epoch -ne $history[$history.Count-1].epoch -or $r.remoteRenderTime -le $history[$history.Count-1].remoteRenderTime)){$history.Clear()}
        foreach($b in $r.bodies){
            if(!@($r.currents | Where-Object catalog -eq $b.catalog).Count){continue}
            $position=PoseAt-WQ $index $r.epoch $r.dt $r.remoteRenderTime $b.catalog $b.networkId
            if(!$position){continue}
            $poseError=Distance-WQ $position $b.position
            $from=$null;$fromBody=$null;$span=0
            for($j=$history.Count-1;$j -ge 0;$j--){
                $p=$history[$j];$span=$r.remoteRenderTime-$p.remoteRenderTime
                if($span -gt .25 -or $p.epoch -ne $r.epoch){break}
                if($span -lt .125 -or $p.dt -ne $r.dt){continue}
                $candidate=Body-WQ $p $b.catalog
                if($candidate -and $candidate.networkId -eq $b.networkId){$from=$p;$fromBody=$candidate;break}
            }
            $velocityError=$null
            if($from){
                $start=PoseAt-WQ $index $from.epoch $from.dt $from.remoteRenderTime $b.catalog $b.networkId
                if($start){
                    $authority=WindowVelocity-WQ $start $position $span
                    $proxy=WindowVelocity-WQ $fromBody.position $b.position $span
                    $velocityError=Distance-WQ $authority $proxy
                }
            }
            [pscustomobject]@{tick=$r.tick;catalog=$b.catalog;pose=$poseError;velocity=$velocityError;span=$span}
        }
        # Una discontinuidad del reloj/época no puede derivarse como velocidad.
        $history.Add($r)
        while($history.Count -gt 0 -and $r.remoteRenderTime-$history[0].remoteRenderTime -gt .25){$history.RemoveAt(0)}
    }
}
function Compare-SnapshotsWQ([string]$Case,[string]$Folder) {
    $h=@(Rows-WQ $Folder Host | Where-Object eventName -eq 'tick')
    $c=@(Rows-WQ $Folder Cliente | Where-Object eventName -eq 'snapshot')
    $index=@{};foreach($row in $h){$index["$($row.epoch):$($row.snapshotTick)"]=$row}
    $compared=0;$bad=0
    foreach($row in $c){
        $key="$($row.epoch):$($row.snapshotTick)"
        if(!$index.ContainsKey($key) -or !@($row.currents).Count){continue}
        $hostRow=$index[$key];++$compared
        foreach($field in 'currents','cooldowns'){
            $a=ConvertTo-Json -InputObject @($hostRow.$field) -Depth 8 -Compress
            $b=ConvertTo-Json -InputObject @($row.$field) -Depth 8 -Compress
            if($a -cne $b){++$bad}
        }
    }
    Check-WQ $Case 'snapshots-dos-roles' ($compared -ge 4) ($bad -eq 0) "$Folder; $compared ticks compartidos activos; $bad diferencias (identidad, época, intervalo, dirección, recarga, cupo)"
    # Velocidad del proxy se estima de su pose; nunca tratar rb.linearVelocity cinemática como réplica.
    $speedSamples=@($c | Where-Object {@($_.currents).Count -and @($_.bodies | Where-Object poseVelocityValid).Count})
    Check-WQ $Case 'velocidad-observador' ($speedSamples.Count -ge 4) ($speedSamples.Count -ge 4) "$Folder/Cliente.jsonl; poseVelocity estimada disponible; la comparación temporal está en velocidad-alineada"
    $aligned=@(AlignedMotion-WQ $h $c)
    $velocities=@($aligned | Where-Object {$null -ne $_.velocity})
    $poseBad=@($aligned | Where-Object pose -gt .25).Count
    $velocityBad=@($velocities | Where-Object velocity -gt 1).Count
    $maxPose=if($aligned.Count){($aligned | Measure-Object pose -Maximum).Maximum}else{'n/a'}
    $maxVelocity=if($velocities.Count){($velocities | Measure-Object velocity -Maximum).Maximum}else{'n/a'}
    Check-WQ $Case 'velocidad-alineada' ($velocities.Count -ge 4 -or $poseBad -gt 0 -or $velocityBad -gt 0) ($velocityBad -eq 0 -and $poseBad -eq 0) "$Folder; $($aligned.Count) poses, $($velocities.Count) velocidades al RemoteRenderTime en ventanas iguales de 125..250ms; pose <=.25m, velocidad media <=1m/s; divergencias pose=$poseBad velocidad=$velocityBad; max pose=$maxPose velocidad=$maxVelocity; no mide delta-v ni velocidad instantánea del cliente"
}
function Motion-WQ([string]$Case,[string]$Folder) {
    $motions=@(Rows-WQ $Folder Host | Where-Object eventName -eq 'motion')
    $bad=@($motions | Where-Object {
        $m=[regex]::Match($_.detail,';error=([^;]+);yError=([^;]+)')
        if(!$m.Success){$true}else{
            $err=[double]::Parse($m.Groups[1].Value,[cultureinfo]::InvariantCulture)
            $yerr=[double]::Parse($m.Groups[2].Value,[cultureinfo]::InvariantCulture)
            [double]::IsNaN($err) -or [double]::IsInfinity($err) -or $err -gt .001 -or
                [double]::IsNaN($yerr) -or [double]::IsInfinity($yerr) -or $yerr -gt .001
        }
    })
    Check-WQ $Case 'integracion-Y-tope' ($motions.Count -ge 4) (!$bad.Count) "$Folder/Host.jsonl: $($motions.Count) muestras antes/después de viento, error numérico <=.001m/s, Y conservada y tope XZ de configuración; fallos=$($bad.Count)"
}
function DeltaSpeed-WQ($Motion) {
    $m=[regex]::Match($Motion.detail,';before=([^;]+);after=([^;]+)')
    if(!$m.Success){throw 'SIN EVIDENCIA: faltan velocidades para delta-v'}
    $a=$m.Groups[1].Value.Split(',');$b=$m.Groups[2].Value.Split(',')
    $dx=[double]::Parse($b[0],[cultureinfo]::InvariantCulture)-[double]::Parse($a[0],[cultureinfo]::InvariantCulture)
    $dz=[double]::Parse($b[2],[cultureinfo]::InvariantCulture)-[double]::Parse($a[2],[cultureinfo]::InvariantCulture)
    [math]::Sqrt($dx*$dx+$dz*$dz)
}
