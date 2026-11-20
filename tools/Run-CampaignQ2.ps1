<#
.SYNOPSIS
Q2: dos procesos de campaña, T1 continuo alternando operador y evidencia estricta de N1 -> N2.
.EXAMPLE
./tools/Run-CampaignQ2.ps1 -Build ./Builds/Fracture.exe
.EXAMPLE
./tools/Run-CampaignQ2.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ2/corrida
.EXAMPLE
./tools/Run-CampaignQ2.ps1 -Build ./Builds/Fracture.exe -Campaign continue -HostProgressKey fracture.qa.campaign.q2.Host -ClientProgressKey fracture.qa.campaign.q2.Client
#>
[CmdletBinding()]
param(
    [string]$Build,
    [string]$OutputDirectory,
    [ValidateSet('new','continue')][string]$Campaign='new',
    [ValidateSet('Host','Client','Both')][string]$ExitRole='Both',
    [string]$HostProgressKey,
    [string]$ClientProgressKey,
    [ValidateRange(60,600)][int]$TimeoutSeconds=300,
    [switch]$ValidateOnly,
    [switch]$Visible
)
$ErrorActionPreference='Stop'
$Campaign=$Campaign.ToLowerInvariant()
$ExitRole=switch ($ExitRole.ToLowerInvariant()) { 'host' { 'Host' }; 'client' { 'Client' }; 'both' { 'Both' } }
$repo=if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
$qaRoot=[IO.Path]::GetFullPath((Join-Path $repo 'QA_Salida'))
if (!$OutputDirectory) {
    if ($ValidateOnly) { throw 'ValidateOnly requiere OutputDirectory existente' }
    $OutputDirectory=Join-Path $qaRoot ('CampaignQ2/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,8))
}
$outputPath=if ([IO.Path]::IsPathRooted($OutputDirectory)) { $OutputDirectory } else { Join-Path (Get-Location).Path $OutputDirectory }
$out=[IO.Path]::GetFullPath($outputPath)
if (!$out.StartsWith($qaRoot + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory debe estar dentro de QA_Salida del proyecto; nunca Temp'
}
function Require([bool]$Condition,[string]$Message) { if (!$Condition) { throw $Message } }
function Read-Log([string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { return '' }
    $value=Get-Content -LiteralPath $Path -Encoding UTF8 -Raw
    if ($null -eq $value) { return '' }; return $value
}
function Events([string]$Log) {
    $index=0
    foreach ($match in [regex]::Matches($Log,'(?m)^\[QA-Campaign\] (\{[^\r\n]*\})\r?$')) {
        $entry=$match.Groups[1].Value | ConvertFrom-Json
        $entry | Add-Member -NotePropertyName qaIndex -NotePropertyValue $index
        ++$index
        $entry
    }
}
function Validate-Pass($Pass) {
    Require ($Pass.name -cin @('HostExit','ClientExit')) 'Nombre de pasada inválido'
    Require ($Pass.campaign -cin @('new','continue') -and $Pass.exitRole -cin @('Host','Client')) 'Modo/operador inválido'
    $peers=@{}
    foreach ($role in @('Host','Client')) {
        $log=Read-Log (Join-Path (Join-Path $out $Pass.name) ($role.ToLowerInvariant() + '.log'))
        Require ($log.Length -gt 0) "$role sin log"
        Require ([regex]::Matches($log,'(?m)^\[QA-Campaign-Monitor\] active\r?$').Count -eq 1) "$role sin monitor único de errores"
        $errors=[regex]::Matches($log,'(?im)^.*(?:\[QA-Campaign-Error\]|\[QA-N1\] SIN EVIDENCIA|\[Sesión\] Fusion OnShutdown|\bNullReferenceException\b|\bInvalidOperationException\b|\bError:|\bException:|Assertion failed|error CS\d+).*$')
        Require ($errors.Count -eq 0) "$role tiene errores, aborto QA o cierre de sesión: $($errors.Count)"
        $entries=@(Events $log)
        Require ($entries.Count -eq [regex]::Matches($log,'(?m)^\[QA-Campaign\] ').Count) "$role contiene trazas incompletas o mensajes de fallo"
        Require (@($entries | Where-Object eventName -eq 'failure').Count -eq 0) "$role informó fallo de campaña"
        $ready=@($entries | Where-Object { $_.eventName -eq 'state' -and $_.level -eq 'N2' -and $_.phase -eq 'Playing' -and $_.ready -and $_.players -match '^\d+,\d+$' })
        Require ($ready.Count -gt 0) "$role sin N2 Playing listo con dos jugadores"
        $after=$ready[-1]
        $runGuid=[guid]::Empty
        Require (![string]::IsNullOrWhiteSpace($after.runner) -and ![string]::IsNullOrWhiteSpace($after.scene) -and
            [guid]::TryParse($after.run,[ref]$runGuid) -and $runGuid -ne [guid]::Empty -and $after.epoch -gt 0 -and
            $null -ne $after.player -and $after.player -ge 0 -and @($after.players -split ',') -contains [string]$after.player) "$role sin identidades válidas"
        $key=if ($role -eq 'Host') { $Pass.hostKey } else { $Pass.clientKey }
        Require (@($entries | Where-Object { $_.runner -ne $after.runner -or $_.room -cne $Pass.room -or $_.player -ne $after.player -or $_.role -cne $role -or $_.key -cne $key }).Count -eq 0) "$role cambió runner/sala/PlayerRef/rol/clave"
        Require ($after.runner -ne 0 -and $after.player -ge 0 -and $after.run -match '^[0-9a-fA-F-]{32,36}$') "$role identidades ausentes"
        $loaded=@($entries | Where-Object { $_.eventName -eq 'scene_done' -and $_.scene -ceq $after.scene })
        Require ($loaded.Count -eq 1) "$role debe cargar N2 exactamente una vez"
        $loads=@($entries | Where-Object eventName -eq 'load')
        $expected=if ($role -eq 'Host' -and $Pass.campaign -eq 'new') { 1 } else { 0 }
        Require ($loads.Count -eq $expected) "$role número de despachos LoadScene incorrecto"
        if ($expected -eq 1) { Require ($loads[0].target -eq 'N2') 'El host despachó otro destino' }
        $saves=@($entries | Where-Object { $_.eventName -eq 'save' -and $_.level -eq 'N2' })
        Require ($saves.Count -eq 1) "$role debe confirmar un guardado de N2"
        $save=$saves[0]
        Require ($loaded[0].qaIndex -lt $save.qaIndex -and $save.qaIndex -lt $after.qaIndex) "$role confirmó llegada antes de terminar la carga"
        Require ($save.saved -and $save.ready -and $save.highest -eq 'N2' -and $save.readback -match '^1\|[^|]+\|N2$' -and
            $save.run -ceq $after.run -and $save.epoch -eq $after.epoch -and $save.operation -eq $after.operation) "$role guardado N2 sin lectura confirmada o con llegada distinta"
        $before=$null
        $countdown=@()
        if ($Pass.campaign -eq 'new') {
            $initial=@($entries | Where-Object { $_.eventName -eq 'state' -and $_.level -eq 'N1' -and $_.phase -eq 'Playing' -and $_.ready -and $_.players -ceq $after.players })
            Require ($initial.Count -gt 0) "$role sin N1 Playing con la misma pareja"
            $before=$initial[-1]
            Require ($before.run -ceq $after.run -and ($before.epoch + 1) -eq $after.epoch -and
                ($before.operation + 1) -eq $after.operation -and $before.scene -cne $after.scene) "$role partida/época/operación no conservan una transición"
            $countdown=@($entries | Where-Object { $_.eventName -eq 'state' -and $_.level -eq 'N1' -and $_.phase -eq 'VictoryCountdown' -and $_.deadlineTick -gt 0 })
            Require ($countdown.Count -gt 0) "$role sin aviso común antes de cargar"
            Require ($before.qaIndex -lt $countdown[-1].qaIndex -and $countdown[-1].qaIndex -lt $loaded[0].qaIndex) "$role orden de aviso/carga inválido"
            if ($role -eq 'Host') {
                Require ($countdown[-1].qaIndex -lt $loads[0].qaIndex -and $loads[0].qaIndex -lt $loaded[0].qaIndex -and
                    $loads[0].tick -ge $countdown[-1].deadlineTick) 'El host cargó antes del vencimiento o fuera de orden'
            }
            if ($role -ceq $Pass.exitRole) {
                $inputRole=if ($role -eq 'Host') { 'Host' } else { 'Cliente' }
                Require ($log.Contains("[QA-Campaign-Input] exit role=$inputRole stage=salida")) "$role no confirmó la salida real de T1 continuo"
            }
        }
        $peers[$role]=[pscustomobject]@{ before=$before; after=$after; save=$save; countdown=$countdown }
    }
    $hostPeer=$peers.Host; $clientPeer=$peers.Client
    Require ($Pass.hostKey -cne $Pass.clientKey -and $Pass.hostKey -cmatch '^fracture\.qa\.campaign\.[A-Za-z0-9._-]+$' -and
        $Pass.clientKey -cmatch '^fracture\.qa\.campaign\.[A-Za-z0-9._-]+$') 'Claves QA inválidas o compartidas por roles'
    Require ($hostPeer.after.player -ne $clientPeer.after.player -and $hostPeer.after.players -ceq $clientPeer.after.players -and
        $hostPeer.after.run -ceq $clientPeer.after.run -and $hostPeer.after.epoch -eq $clientPeer.after.epoch -and
        $hostPeer.after.operation -eq $clientPeer.after.operation -and $hostPeer.save.readback -ceq $clientPeer.save.readback) 'Los roles no coinciden en sala, pareja, partida, llegada y progreso'
    if ($Pass.campaign -eq 'new') {
        Require ($hostPeer.before.run -ceq $clientPeer.before.run -and $hostPeer.before.epoch -eq $clientPeer.before.epoch -and
            $hostPeer.before.operation -eq $clientPeer.before.operation) 'Los roles no compartían N1'
        $deadlines=@($hostPeer.countdown.deadlineTick) + @($clientPeer.countdown.deadlineTick) | Select-Object -Unique
        Require (@($deadlines).Count -eq 1) 'Los roles no comparten el vencimiento del aviso'
    }
    [pscustomobject]@{ pass=$Pass.name; result='PASA'; room=$Pass.room; run=$hostPeer.after.run;
        hostPlayer=$hostPeer.after.player; clientPlayer=$clientPeer.after.player; errors=0 }
}
function Quote-Argument([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Launch([string[]]$Arguments) {
    $style=if ($Visible) { 'Normal' } else { 'Hidden' }
    Start-Process -FilePath $buildPath -WorkingDirectory (Split-Path -Parent $buildPath) -WindowStyle $style `
        -ArgumentList (($Arguments | ForEach-Object { Quote-Argument $_ }) -join ' ') -PassThru
}
function Wait-For([scriptblock]$Condition,[Diagnostics.Process[]]$Processes,[DateTime]$Deadline,[string]$Message) {
    do {
        foreach ($process in $Processes) { if ($process.HasExited) { throw "Proceso terminó: $Message" } }
        if (& $Condition) { return }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $Deadline)
    throw "Timeout: $Message"
}
function Has-Ready([string]$Path,[string]$Level,[bool]$RequireSave) {
    $entries=@(Events (Read-Log $Path))
    $ready=@($entries | Where-Object { $_.eventName -eq 'state' -and $_.level -eq $Level -and $_.phase -eq 'Playing' -and $_.ready })
    if (!$RequireSave) { return $ready.Count -gt 0 }
    return $ready.Count -gt 0 -and @($entries | Where-Object { $_.eventName -eq 'save' -and $_.level -eq $Level -and $_.saved }).Count -gt 0
}
$manifestPath=Join-Path $out 'q2-run.json'
if ($ValidateOnly) {
    $manifest=Get-Content -LiteralPath $manifestPath -Encoding UTF8 -Raw | ConvertFrom-Json
} else {
    Require (![string]::IsNullOrWhiteSpace($Build)) 'Build es obligatorio'
    Require (!(Test-Path -LiteralPath $out)) 'Usa una carpeta nueva para conservar evidencia'
    $buildPath=(Resolve-Path -LiteralPath $Build).Path
    Require ([IO.Path]::GetExtension($buildPath) -eq '.exe') 'Build debe ser un ejecutable Windows'
    if ($Campaign -eq 'continue') {
        Require ($HostProgressKey -and $ClientProgressKey) 'Continue requiere claves explícitas; el host debe tener N2 guardado'
    }
    $roles=if ($Campaign -eq 'continue') { @('Host') } elseif ($ExitRole -eq 'Both') { @('Host','Client') } else { @($ExitRole) }
    Require (!($roles.Count -gt 1 -and ($HostProgressKey -or $ClientProgressKey))) 'Claves explícitas requieren una sola pasada (-ExitRole Host o Client)'
    $runId=[guid]::NewGuid().ToString('N')
    $passes=@(foreach ($operator in $roles) {
        $keyBase="fracture.qa.campaign.q2.$runId.$operator"
        [pscustomobject]@{ name=($operator + 'Exit'); room="q2-$($runId.Substring(0,16))-$operator";
            hostKey=$(if ($HostProgressKey) { $HostProgressKey } else { "$keyBase.Host" });
            clientKey=$(if ($ClientProgressKey) { $ClientProgressKey } else { "$keyBase.Client" }); campaign=$Campaign; exitRole=$operator }
    })
    foreach ($pass in $passes) {
        Require ($pass.hostKey -cne $pass.clientKey) 'Host y cliente requieren claves distintas'
        foreach ($key in @($pass.hostKey,$pass.clientKey)) {
            Require ($key.Length -le 160 -and $key -cmatch '^fracture\.qa\.campaign\.[A-Za-z0-9._-]+$') 'Clave fuera del espacio QA'
        }
    }
    $null=New-Item -ItemType Directory -Path $out
    $manifest=[ordered]@{ utc=[DateTime]::UtcNow.ToString('o'); build=$buildPath;
        sha256=(Get-FileHash -LiteralPath $buildPath -Algorithm SHA256).Hash; passes=$passes; launchFailure=$null }
    try {
        foreach ($pass in $passes) {
            $dir=Join-Path $out $pass.name
            $null=New-Item -ItemType Directory -Path $dir
            $hostLog=Join-Path $dir 'host.log'; $clientLog=Join-Path $dir 'client.log'
            $hostArgs=@('-fracture-qa-campaign',$Campaign,$pass.room,'-fracture-qa-progress-key',$pass.hostKey,'-logFile',$hostLog)
            $clientArgs=@('-fracture-qa-campaign','join',$pass.room,'-fracture-qa-progress-key',$pass.clientKey,'-logFile',$clientLog)
            if ($Campaign -eq 'new') {
                $hostPlan=if ($pass.exitRole -eq 'Host') { 'T1' } else { 'Quieto' }
                $clientPlan=if ($pass.exitRole -eq 'Client') { 'T1' } else { 'Quieto' }
                $common=@('-fracture-qa-out',$dir,'-fracture-qa-id','q2')
                $hostArgs+=@('-fracture-qa-run',$hostPlan,'-fracture-qa-peer-run',$clientPlan) + $common
                $clientArgs+=@('-fracture-qa-run',$clientPlan,'-fracture-qa-peer-run',$hostPlan) + $common
            }
            $processes=@()
            try {
                $hostProcess=Launch $hostArgs; $processes+=,$hostProcess
                $initial=if ($Campaign -eq 'new') { 'N1' } else { 'N2' }
                Wait-For { Has-Ready $hostLog $initial $false } $processes ([DateTime]::UtcNow.AddSeconds(60)) 'host Playing listo'
                $clientProcess=Launch $clientArgs; $processes+=,$clientProcess
                [ordered]@{ hostPid=$hostProcess.Id; clientPid=$clientProcess.Id; hostArguments=$hostArgs; clientArguments=$clientArgs } |
                    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'processes.json') -Encoding UTF8
                Wait-For { (Has-Ready $hostLog 'N2' $true) -and (Has-Ready $clientLog 'N2' $true) } $processes `
                    ([DateTime]::UtcNow.AddSeconds($TimeoutSeconds)) 'ambos roles en N2 con progreso guardado'
                # Margen para observar errores/cargas duplicadas antes de cerrar exclusivamente estos procesos.
                $settle=[DateTime]::UtcNow.AddSeconds(3)
                while ([DateTime]::UtcNow -lt $settle) {
                    foreach ($process in $processes) { Require (!$process.HasExited) 'Salida inesperada al estabilizar N2' }
                    Start-Sleep -Milliseconds 250
                }
            } finally {
                foreach ($process in $processes) {
                    if (!$process.HasExited) { $process.Kill(); $null=$process.WaitForExit(10000) }
                }
            }
        }
    } catch { $manifest.launchFailure=$_.Exception.Message }
    finally { $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding UTF8 }
}
$results=@(foreach ($pass in $manifest.passes) {
    try { Validate-Pass $pass }
    catch { [pscustomobject]@{ pass=$pass.name; result='FALLA'; reason=$_.Exception.Message } }
})
$ok=$results.Count -gt 0 -and @($results | Where-Object result -ne 'PASA').Count -eq 0 -and !$manifest.launchFailure
[ordered]@{ result=$(if ($ok) { 'PASA' } else { 'FALLA' }); launchFailure=$manifest.launchFailure; passes=$results } |
    ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'q2-result.json') -Encoding UTF8
$results | Format-Table -AutoSize
if (!$ok) { throw "Q2 FALLA; revisar $out/q2-result.json y logs" }
Write-Output "Q2 PASA. Evidencia: $out (no sustituye QA en dos equipos)"
