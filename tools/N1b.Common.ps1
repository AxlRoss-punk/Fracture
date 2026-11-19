# Funciones compartidas por QA-N1b. No lanza ni termina procesos al importarse.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$script:N1bIds=@{}
$script:N1bProcesses=New-Object 'Collections.Generic.List[Diagnostics.Process]'
$script:N1bVerdicts=New-Object 'Collections.Generic.List[object]'
function Quote-N1b([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Start-N1b([string]$Build,[string]$Folder,[string]$Role,[string]$Room='', [string[]]$Extra=@(),[switch]$Visible) {
    $null=New-Item -ItemType Directory -Force -Path $Folder
    $Folder=[IO.Path]::GetFullPath($Folder)
    if (Test-Path -LiteralPath (Join-Path $Folder "$Role.csv")) { throw 'La evidencia de ese proceso ya existe' }
    $launch=@('-fracture-n1b',$Folder,'-fracture-n1b-role',$Role,'-fracture-report',
        '-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',(Join-Path $Folder "$Role.log"))
    if ($Role -eq 'Offline') { $launch+='-fracture-individual' }
    elseif ($Role -eq 'Host') { $launch+=@('-fracture-host',$Room) }
    else { $launch+=@('-fracture-join',$Room) }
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
    if (!(Test-Path -LiteralPath $path)) { return $null }
    try { Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json } catch { return $null }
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
    }
}
function Add-N1bVerdict([string]$Id,[string]$Result,[string]$Detail) {
    $script:N1bVerdicts.Add([pscustomobject]@{hito=$Id; resultado=$Result; evidencia=$Detail})
    Write-Host "$Id : $Result ($Detail)"
}
function Assert-N1b([string]$Id,[bool]$Passed,[string]$Detail) {
    Add-N1bVerdict $Id $(if($Passed){'PASA'}else{'FALLA'}) $Detail
}
function Export-N1b([string]$Folder) {
    $script:N1bVerdicts | Export-Csv -LiteralPath (Join-Path $Folder 'veredictos.csv') -NoTypeInformation -Encoding UTF8
}
function Compare-N1bPose([string]$Folder,[string]$ClientFolder=$Folder) {
    $h=@(Import-Csv -LiteralPath (Join-Path $Folder 'Host.csv') | Where-Object event -eq 'body_pose')
    $c=@(Import-Csv -LiteralPath (Join-Path $ClientFolder 'Cliente.csv') | Where-Object event -eq 'body_pose')
    if (!$h.Count -or !$c.Count) { return $false }
    foreach ($target in @($h.target | Select-Object -Unique)) {
        $a=$h | Where-Object target -eq $target | Select-Object -Last 1
        $b=$c | Where-Object target -eq $target | Select-Object -Last 1
        if (!$b) { return $false }
        $d=[math]::Sqrt([math]::Pow([double]$a.x-[double]$b.x,2)+[math]::Pow([double]$a.y-[double]$b.y,2)+[math]::Pow([double]$a.z-[double]$b.z,2))
        if ($d -gt .10) { return $false }
        $qa=([regex]::Match($a.detail,'rotation=([^;]+);([^;]+);([^;]+);([^;]+)')).Groups
        $qb=([regex]::Match($b.detail,'rotation=([^;]+);([^;]+);([^;]+);([^;]+)')).Groups
        if ($qa.Count -ne 5 -or $qb.Count -ne 5) { return $false }
        $dot=0.0
        for($i=1;$i -le 4;$i++) { $dot += [double]::Parse($qa[$i].Value,[cultureinfo]::InvariantCulture)*[double]::Parse($qb[$i].Value,[cultureinfo]::InvariantCulture) }
        if (2*[math]::Acos([math]::Min(1,[math]::Abs($dot)))*180/[math]::PI -gt 3) { return $false }
    }
    $true
}
