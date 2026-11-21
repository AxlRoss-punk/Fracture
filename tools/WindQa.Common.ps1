# Solo funciones; importar no lanza procesos. PowerShell 5.1.
Set-StrictMode -Version Latest
$script:WindProcesses=New-Object 'Collections.Generic.List[Diagnostics.Process]'
$script:WindIds=@{}
$script:WindVerdicts=New-Object 'Collections.Generic.List[object]'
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
    try {Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json} catch {return $null}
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
        $s=Read-WQ $Folder $Role
        $Command.tick=if($s){$s.tick+128}else{0}
    }
    $path=Join-Path $Folder "$Role.command.json"
    $Command | ConvertTo-Json | Set-Content -LiteralPath "$path.tmp" -Encoding UTF8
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
function Body-WQ($State,[int]$Catalog) {$State.bodies | Where-Object catalog -eq $Catalog | Select-Object -First 1}
function AbilitySignature-WQ($State) {
    @($State.actors | Sort-Object player | Select-Object player,life,pushReady,gravityReady,resultTick,windVersion,magneticVersion) |
        ConvertTo-Json -Depth 4 -Compress
}
function Move-WQ([string]$Folder,[string]$Role,[double]$X,[double]$Z) {
    $null=Send-WQ $Folder $Role @{action='move';x=$X;z=$Z;yaw=0;pitch=0;seconds=25}
}
function Aim-WQ($State,[int]$Catalog) {
    $body=Body-WQ $State $Catalog
    if(!$body){throw 'SIN EVIDENCIA: objetivo ausente'}
    $x=$body.position.x-$State.eye.x;$z=$body.position.z-$State.eye.z
    $y=$body.position.y-$State.eye.y
    @{yaw=[math]::Atan2($x,$z)*180/[math]::PI;pitch=-[math]::Atan2($y,[math]::Sqrt($x*$x+$z*$z))*180/[math]::PI}
}
function Shot-WQ([string]$Folder,[string]$Role,[int]$Catalog,[string]$Ability='Wind',[int]$Tick=0,[switch]$NoWait) {
    $s=Read-WQ $Folder $Role;$aim=Aim-WQ $s $Catalog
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
    $byTick=@{};foreach($row in $h){$byTick[[int]$row.tick]=$row}
    $n=0;$velocityBad=0;$poseBad=0
    foreach($row in $speedSamples){
        $at=$row.remoteRenderTime/$row.dt;$low=[int][math]::Floor($at);$high=$low+1
        if(!$byTick.ContainsKey($low) -or !$byTick.ContainsKey($high)){continue}
        foreach($b in @($row.bodies | Where-Object poseVelocityValid)){
            if(!@($row.currents | Where-Object catalog -eq $b.catalog).Count){continue}
            $a=Body-WQ $byTick[$low] $b.catalog;$z=Body-WQ $byTick[$high] $b.catalog
            $t=$at-$low
            $position=[pscustomobject]@{x=$a.position.x+($z.position.x-$a.position.x)*$t;y=$a.position.y+($z.position.y-$a.position.y)*$t;z=$a.position.z+($z.position.z-$a.position.z)*$t}
            $velocity=[pscustomobject]@{x=($z.position.x-$a.position.x)/$row.dt;y=($z.position.y-$a.position.y)/$row.dt;z=($z.position.z-$a.position.z)/$row.dt}
            ++$n
            if((Distance-WQ $position $b.position) -gt .25){++$poseBad}
            if((Distance-WQ $velocity $b.poseVelocity) -gt 1.0){++$velocityBad}
        }
    }
    Check-WQ $Case 'velocidad-alineada' ($n -ge 4) ($velocityBad -eq 0 -and $poseBad -eq 0) "$Folder; $n muestras al RemoteRenderTime; pose <=.25m, velocidad estimada <=1m/s; divergencias pose=$poseBad velocidad=$velocityBad; no mide delta-v del cliente"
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
