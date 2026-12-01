# Funciones compartidas por QA-N1b. No lanza ni termina procesos al importarse.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$script:N1bIds=@{}
$script:N1bProcesses=New-Object 'Collections.Generic.List[Diagnostics.Process]'
$script:N1bVerdicts=New-Object 'Collections.Generic.List[object]'
# Región Photon fija para Host y Cliente (-fracture-region, solo QA); vacía = mejor región por ping (Claude, 25-nov).
$script:N1bRegion=''
# El Hub también se llama unity.exe (resources\unity.exe serve): solo cuenta el Editor (Claude, 25-nov).
function Test-N1bEditorOpen { @(Get-Process -Name Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path -like '*\Editor\Unity.exe' }).Count -gt 0 }
function Quote-N1b([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Get-N1bSceneName([ValidateSet('N1','N2','N3')][string]$Scene='N1') {
    @{N1='N1_Experimento';N2='N2_CampoMagnetico';N3='N3_AccesoNucleo'}[$Scene]
}
function Test-N1bFpsSummary([string]$Text,[ValidateSet('N1','N2','N3')][string]$Scene='N1') {
    $expected=[regex]::Escape((Get-N1bSceneName $Scene))
    $Text -match '(?<!\S)valida=si(?=\s|$)' -and $Text -match ("(?<!\S)escena=$expected(?=\s|$)")
}
function Start-N1b([string]$Build,[string]$Folder,[string]$Role,[string]$Room='', [string[]]$Extra=@(),[switch]$Visible,
    [ValidateSet('N1','N2','N3')][string]$Scene='N1') {
    $null=New-Item -ItemType Directory -Force -Path $Folder
    $Folder=[IO.Path]::GetFullPath($Folder)
    if (Test-Path -LiteralPath (Join-Path $Folder "$Role.csv")) { throw 'La evidencia de ese proceso ya existe' }
    $launch=@('-fracture-n1b',$Folder,'-fracture-n1b-role',$Role,'-fracture-report','-fracture-scene',(Get-N1bSceneName $Scene),
        '-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',(Join-Path $Folder "$Role.log"))
    if ($Role -eq 'Offline') { $launch+='-fracture-individual' }
    elseif ($Role -eq 'Host') { $launch+=@('-fracture-host',$Room) }
    else { $launch+=@('-fracture-join',$Room) }
    if ($Role -ne 'Offline' -and $script:N1bRegion) { $launch+=@('-fracture-region',$script:N1bRegion) }
    $launch+=$Extra
    $style=if ($Visible) {'Normal'} else {'Hidden'}
    $p=Start-Process -FilePath $Build -WorkingDirectory (Split-Path -Parent $Build) -WindowStyle $style -PassThru `
        -ArgumentList (($launch | ForEach-Object { Quote-N1b $_ }) -join ' ')
    $script:N1bProcesses.Add($p)
    [pscustomobject]@{pid=$p.Id; role=$Role; arguments=$launch} | ConvertTo-Json -Depth 5 |
        Set-Content -LiteralPath (Join-Path $Folder "$Role.launch.json") -Encoding UTF8
    $p
}
function Stop-N1b {
    foreach ($p in $script:N1bProcesses) { if (!$p.HasExited) { $p.Kill(); $p.WaitForExit() } }
    $script:N1bProcesses.Clear()
}
function Read-N1b([string]$Folder,[string]$Role) {
    $path=Join-Path $Folder "$Role.state.json"
    # El juego reemplaza el archivo cada 250 ms (File.Replace): una lectura puede caer en el reemplazo y fallar.
    # Reintentar unas veces evita falsos FALLA en los veredictos que leen el estado una sola vez (1-dic).
    for ($i=0; $i -lt 10; $i++) {
        if (Test-Path -LiteralPath $path) {
            try { $s=Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json; if ($null -ne $s) { return $s } } catch {}
        }
        Start-Sleep -Milliseconds 30
    }
    return $null
}
function Wait-N1b([string]$Folder,[string]$Role,[scriptblock]$Until,[int]$Timeout=120) {
    $deadline=[DateTime]::UtcNow.AddSeconds($Timeout)
    do {
        $s=Read-N1b $Folder $Role
        if ($null -ne $s -and (& $Until $s)) { return $s }
        Start-Sleep -Milliseconds 100
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "SIN EVIDENCIA: timeout $Role en $Folder. Estado: $($s | ConvertTo-Json -Compress)"
}
function Send-N1b([string]$Folder,[string]$Role,[hashtable]$Command,[switch]$NoWait) {
    $key="$Folder/$Role"
    if (!$script:N1bIds.ContainsKey($key)) { $script:N1bIds[$key]=0 }
    $script:N1bIds[$key]++
    $Command['id']=$script:N1bIds[$key]
    $path=Join-Path $Folder "$Role.command.json"
    $Command | ConvertTo-Json | Set-Content -LiteralPath "$path.tmp" -Encoding UTF8
    Move-Item -LiteralPath "$path.tmp" -Destination $path -Force
    if (!$NoWait) {
        $expected=$Command.id
        $s=Wait-N1b $Folder $Role {param($s) $s.id -eq $expected -and $s.done}
        if ($s.failure) { throw "FALLA: $($s.failure)" }
        $s
    } else { $Command.id }
}
function Wait-N1bCommand([string]$Folder,[string]$Role,[int]$Id) {
    $s=Wait-N1b $Folder $Role {param($s) $s.id -eq $Id -and $s.done}
    if ($s.failure) { throw "FALLA: $($s.failure)" }
    $s
}
function Add-N1bVerdict([string]$Id,[string]$Result,[string]$Detail) {
    $script:N1bVerdicts.Add([pscustomobject]@{hito=$Id; resultado=$Result; evidencia=$Detail})
    Write-Host "$Id : $Result ($Detail)"
}
function Assert-N1b([string]$Id,[bool]$Passed,[string]$Detail) {
    Add-N1bVerdict $Id $(if($Passed){'PASA'}else{'FALLA'}) $Detail
}
function Error-N1bVerdict([string]$Id,[string]$Detail) {
    Add-N1bVerdict $Id $(if($Detail.StartsWith('FALLA:')){'FALLA'}else{'SIN EVIDENCIA'}) $Detail
}
function Test-N1bClean($State) {
    $State.runners -eq 0 -and $State.avatars -eq 0 -and $State.bodies -eq 0 -and $State.missions -eq 0 -and
        $State.sentinels -eq 0 -and $State.physicsWorlds -eq 0 -and $State.closing -eq 1 -and $State.inactive -eq 1
}
function Test-N1bExpectedRejection([string]$Message) {
    # Solo los mensajes completos del rechazo de la sala cerrada; nunca una excepción genérica.
    $fusion='(?:<color=#[0-9a-fA-F]{6}>\[Fusion\]</color> )?'
    $stack='  at Fusion\.NetworkRunner\.StartGameModeCloud \(Fusion\.StartGameArgs args\) \[0x[0-9a-fA-F]+\] in <[0-9a-fA-F]+>:0 '
    $Message -cmatch ('^'+$fusion+'Photon\.Realtime\.OperationException: Game closed \(ErrorCode: 32764\)\z') -or
        $Message -ceq 'OnJoinRoomFailed(32764, "Game closed")' -or
        $Message -cmatch ('^'+$fusion+'\[Client\] \[StartGame\] StartGame Failed: \[StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed \(ErrorCode: 32764\), StackTrace='+$stack+'\]\z')
}
function Get-N1bErrors([string]$Folder) {
    foreach($file in Get-ChildItem -LiteralPath $Folder -Recurse -File) {
        $expectedClient=$file.Directory.Name -ceq 'T7-victoria' -and $file.BaseName -ceq 'Cliente'
        if($file.Extension -eq '.log') {
            $errors=@(Select-String -LiteralPath $file.FullName -Pattern 'Exception|\[Error' | Where-Object {
                !($expectedClient -and (Test-N1bExpectedRejection $_.Line))
            })
            [pscustomobject]@{archivo=$file.FullName;errores=$errors.Count}
        } elseif($file.Name -in 'Host.csv','Cliente.csv','Offline.csv') {
            $errors=@(Import-Csv -LiteralPath $file.FullName | Where-Object {
                $_.event -eq 'error' -and !($expectedClient -and $_.role -ceq 'Cliente' -and (Test-N1bExpectedRejection $_.value))
            })
            [pscustomobject]@{archivo=$file.FullName;errores=$errors.Count}
        }
    }
}
function Export-N1b([string]$Folder) {
    $script:N1bVerdicts | Export-Csv -LiteralPath (Join-Path $Folder 'veredictos.csv') -NoTypeInformation -Encoding UTF8
}
function Compare-N1bPose([string]$Folder,[string]$ClientFolder=$Folder,[switch]$RequireRest) {
    $h=@(Import-Csv -LiteralPath (Join-Path $Folder 'Host.csv') | Where-Object event -eq 'body_pose')
    $c=@(Import-Csv -LiteralPath (Join-Path $ClientFolder 'Cliente.csv') | Where-Object event -eq 'body_pose')
    if (!$h.Count -or !$c.Count) { return $false }
    $targets=@($h.target | Select-Object -Unique)
    if($targets.Count -ne 5 -or @($c.target | Select-Object -Unique).Count -ne 5) {return $false}
    foreach ($target in $targets) {
        $a=$h | Where-Object target -eq $target | Select-Object -Last 1
        $b=$c | Where-Object target -eq $target | Select-Object -Last 1
        if (!$b) { return $false }
        if($RequireRest) {
            $speed=[regex]::Match($a.detail,'velocity=([^;]+);([^;]+);([^;]+)')
            if(!$speed.Success) {return $false}
            $v2=0.0
            for($i=1;$i -le 3;$i++) {$v=[double]::Parse($speed.Groups[$i].Value,[cultureinfo]::InvariantCulture);$v2+=$v*$v}
            if([double]::IsNaN($v2) -or [double]::IsInfinity($v2) -or $v2 -gt .0025) {return $false}
        }
        $d=[math]::Sqrt([math]::Pow([double]$a.x-[double]$b.x,2)+[math]::Pow([double]$a.y-[double]$b.y,2)+[math]::Pow([double]$a.z-[double]$b.z,2))
        if ([double]::IsNaN($d) -or [double]::IsInfinity($d) -or $d -gt .10) { return $false }
        $qa=([regex]::Match($a.detail,'rotation=([^;]+);([^;]+);([^;]+);([^;]+)')).Groups
        $qb=([regex]::Match($b.detail,'rotation=([^;]+);([^;]+);([^;]+);([^;]+)')).Groups
        if ($qa.Count -ne 5 -or $qb.Count -ne 5) { return $false }
        $dot=0.0
        for($i=1;$i -le 4;$i++) { $dot += [double]::Parse($qa[$i].Value,[cultureinfo]::InvariantCulture)*[double]::Parse($qb[$i].Value,[cultureinfo]::InvariantCulture) }
        if ([double]::IsNaN($dot) -or [double]::IsInfinity($dot) -or [math]::Abs($dot) -gt 1.001 -or 2*[math]::Acos([math]::Min(1.0,[math]::Abs($dot)))*180/[math]::PI -gt 3) { return $false }
    }
    $true
}
