<#
.SYNOPSIS
Casos Q1/Q4/Q5/Q6 con un máximo de dos Players simultáneos. Nunca abre Unity.
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q5a-Countdown
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case All -Cycles 10
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -NoN2Build ./Builds/SinN2/Fracture.exe -Case Q1
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ456/corrida
#>
[CmdletBinding()]
param(
    [string]$Build,
    [string]$NoN2Build,
    [ValidateSet('All','Q1','Q5a-Countdown','Q5a-Loading','Q5b','Q4a-Countdown','Q4a-Loading','Q4b','Q6a','Q6b')]
    [string]$Case='All',
    [ValidateRange(1,100)][int]$Cycles=10,
    [ValidateRange(60,900)][int]$TimeoutSeconds=300,
    # Photon tarda ~5,4 s desde Join; 12 s cubre conexión y sondeo sin cambiar ticks de campaña.
    [ValidateRange(6000,30000)][int]$AdmissionWindowMilliseconds=12000,
    [string]$OutputDirectory,
    [switch]$ValidateOnly,
    [switch]$Visible
)
$ErrorActionPreference='Stop'
$repo=if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Join-Path $repo 'tools') 'CampaignQa.Common.ps1'))))
if (!$OutputDirectory) {
    Require (!$ValidateOnly) 'ValidateOnly requiere OutputDirectory existente'
    $OutputDirectory=Join-Path $repo ('QA_Salida/CampaignQ456/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,8))
}
$out=Resolve-QaOutput $repo $OutputDirectory
$manifestPath=Join-Path $out 'q456-run.json'
$allCases=@('Q5a-Countdown','Q5a-Loading','Q5b','Q4a-Countdown','Q4a-Loading','Q4b','Q6a','Q6b')
$knownCases=@('Q1')+$allCases

function Control-Events([string]$Path) {
    $log=Read-Log $Path
    $index=0
    foreach ($match in [regex]::Matches($log,'(?m)^\[QA-Campaign-Control\] (\{[^\r\n]*\})\r?$')) {
        $entry=$match.Groups[1].Value | ConvertFrom-Json
        $entry | Add-Member -NotePropertyName qaIndex -NotePropertyValue $index
        ++$index
        $entry
    }
}
function Latest([string]$Path,[string]$Event='census') {
    @(Control-Events $Path | Where-Object eventName -ceq $Event) | Select-Object -Last 1
}
function Has-Phase([string]$Path,[string]$Phase) {
    return @(Events (Read-Log $Path) | Where-Object { $_.eventName -eq 'state' -and $_.phase -ceq $Phase }).Count -gt 0
}
function Clean-Menu($Entry) {
    return $null -ne $Entry -and $Entry.menu -and $Entry.runners -eq 0 -and $Entry.avatars -eq 0 -and
        $Entry.avatarObjects -eq 0 -and $Entry.worlds -eq 0 -and $Entry.missions -eq 0 -and $Entry.offline -eq 0 -and $Entry.gateways -le 1
}
function Paired-Ready([string]$HostLog,[string]$ClientLog,[string]$Level) {
    $h=Latest $HostLog; $c=Latest $ClientLog
    return (Has-Ready $HostLog $Level $false) -and (Has-Ready $ClientLog $Level $false) -and
        $h.avatars -eq 2 -and $c.avatars -eq 2 -and $h.phase -eq 'Playing' -and $c.phase -eq 'Playing' -and
        $h.level -eq $Level -and $c.level -eq $Level
}
function Send-Control([string]$Role,[string]$Command) {
    $script:ids[$Role]++
    $path=Join-Path $script:dir ($Role.ToLowerInvariant() + '.control')
    $next=$path + '.next'
    [IO.File]::WriteAllText($next,"$($script:ids[$Role]) $Command",[Text.UTF8Encoding]::new($false))
    $deadline=[DateTime]::UtcNow.AddSeconds(3)
    do {
        try {
            if (Test-Path -LiteralPath $path) { [IO.File]::Replace($next,$path,[NullString]::Value) } else { [IO.File]::Move($next,$path) }
            return
        } catch [IO.IOException] {
            if ([DateTime]::UtcNow -ge $deadline) { throw }
            Start-Sleep -Milliseconds 10
        }
    } while ($true)
}
function Wait-Step([scriptblock]$Condition,[string]$Message,[Diagnostics.Process[]]$Watching=$script:processes,[int]$Seconds=$TimeoutSeconds) {
    Wait-For $Condition $Watching ([DateTime]::UtcNow.AddSeconds($Seconds)) $Message
}
function Sample([string]$Role,[string]$Log) {
    Send-Control $Role 'sample'
    $expected=$script:ids[$Role]
    Wait-Step { $e=Latest $Log 'sample'; $null -ne $e -and $e.id -eq $expected } "sample $Role"
}
function Stop-Owned {
    foreach ($process in $script:processes) {
        if (!$process.HasExited) { $process.Kill(); $null=$process.WaitForExit(10000) }
    }
    $script:processes=@()
}
function Start-Peer([string]$Role,[string]$Stage,[string]$Action,[string]$Plan,[switch]$Defer,[switch]$Solo,[string]$QuitAt) {
    $log=Join-Path $script:dir ($Stage + '-' + $Role.ToLowerInvariant() + '.log')
    $key=if ($Role -eq 'Host') { $script:pass.hostKey } else { $script:pass.clientKey }
    # Q6a reanuda en otra sala: Photon conserva unos segundos la sala de los procesos cerrados (32766).
    # El progreso depende de la clave QA, no de la sala.
    $room=if ($Stage -eq 'resume') { $script:pass.room + '-r' } else { $script:pass.room }
    $arguments=@('-fracture-qa-campaign',$Action,$room,'-fracture-qa-progress-key',$key,
        '-fracture-qa-control',(Join-Path $script:dir ($Role.ToLowerInvariant() + '.control')),'-logFile',$log)
    if ($Defer) { $arguments+='-fracture-qa-defer' }
    if ($Solo) { $arguments+='-fracture-qa-solo' }
    if ($Solo -and $script:pass.name -like 'Q4a-*') {
        $windowAt=if ($script:pass.name -eq 'Q4a-Loading') { 'Loading' } else { 'VictoryCountdown' }
        $arguments+=@('-fracture-qa-window-ms',[string]$AdmissionWindowMilliseconds,'-fracture-qa-window-at',$windowAt)
    }
    if ($QuitAt) { $arguments+=@('-fracture-qa-quit-at',$QuitAt) }
    if ($Plan) {
        $peerPlan=if ($Plan -eq 'T1') { 'Quieto' } else { 'T1' }
        $arguments+=@('-fracture-qa-run',$Plan,'-fracture-qa-peer-run',$peerPlan,
            '-fracture-qa-out',$script:dir,'-fracture-qa-id','q456')
    }
    $process=Launch $arguments
    $script:processes+=,$process
    $script:pass.launches+=,[pscustomobject]@{ role=$Role; stage=$Stage; pid=$process.Id; arguments=$arguments }
    # Fallar pronto con una build vieja; nunca interpretar ausencia de ganchos como PASA.
    Wait-Step { @(Control-Events $log | Where-Object { $_.eventName -eq 'capabilities' -and $_.detail -eq 'q456-v2' }).Count -eq 1 } "capabilities $Role (requiere build con ganchos Q456 v2)" -Seconds 30
    if ($script:pass.name -eq 'Q1') {
        Wait-Step { @(Control-Events $log | Where-Object { $_.eventName -eq 'q1_capabilities' -and
            $_.detail -clike 'q1-v1;scenes=*' -and $_.n2Available -ceq $false }).Count -eq 1 } "Q1 $Role requiere ganchos nuevos y N2 ausente en SceneUtility" -Seconds 30
    }
    return $process
}
function Observe-Stable([scriptblock]$Condition,[int]$Seconds=3) {
    $deadline=[DateTime]::UtcNow.AddSeconds($Seconds)
    do {
        foreach ($process in $script:processes) { Require (!$process.HasExited) 'Proceso terminó durante estabilización' }
        Require (& $Condition) 'El estado no permaneció estable'
        Start-Sleep -Milliseconds 100
    } while ([DateTime]::UtcNow -lt $deadline)
}

function Run-Case($Pass) {
    $script:pass=$Pass; $script:dir=Join-Path $out $Pass.name
    # Launch resuelve buildPath en este ámbito: ambos peers del caso usan el mismo ejecutable.
    $buildPath=if ($Pass.name -eq 'Q1') { $noN2Path } else { $normalBuildPath }
    $null=New-Item -ItemType Directory -Path $script:dir
    $script:ids=@{ Host=0; Client=0 }; $script:processes=@()
    $h=Join-Path $script:dir 'seed-host.log'; $c=Join-Path $script:dir 'seed-client.log'
    $admission=$Pass.name -like 'Q4*'
    $cycles=$Pass.name -eq 'Q6b'
    $quitAt=switch ($Pass.name) { 'Q5a-Countdown' { 'VictoryCountdown' }; 'Q5a-Loading' { 'Loading' }; default { '' } }
    try {
        $hostPlan=if ($cycles) { '' } else { 'T1' }
        $null=Start-Peer 'Host' 'seed' 'new' $hostPlan -Defer:$admission -Solo:$admission
        if (!$admission) { Wait-Step { Has-Ready $h 'N1' $false } 'host N1 listo' }
        $clientPlan=if ($admission -or $cycles) { '' } else { 'Quieto' }
        $clientProcess=Start-Peer 'Client' 'seed' 'join' $clientPlan -Defer:$admission -QuitAt $quitAt
        if ($admission) {
            # Ambos Players ya están calientes antes de dejar avanzar el T1 del host solo.
            Send-Control 'Host' 'new'
            Wait-Step { Has-Ready $h 'N1' $false } 'host N1 listo con cliente prearmado'
            if ($Pass.name -eq 'Q4b') {
                Wait-Step { Has-Ready $h 'N2' $true } 'host solo N2 guardado'
                Sample 'Host' $h
                Send-Control 'Client' 'join'
                Wait-Step { Paired-Ready $h $c 'N2' } 'late join N2 con pareja'
            } else {
                $phase=if ($Pass.name -eq 'Q4a-Loading') { 'Loading' } else { 'VictoryCountdown' }
                # La ventana ya está abierta cuando se libera Join. No dependemos de que el snapshot
                # Loading salga antes de scene_start, ni de conectar dentro de un aviso de 5 s.
                Wait-Step { @(Control-Events $h | Where-Object { $_.eventName -eq 'window_begin' -and
                    $_.detail -like "target=$phase;*" }).Count -eq 1 } "ventana QA $phase"
                Send-Control 'Client' 'join'
                Wait-Step { $e=Latest $c; $null -ne $e -and $e.id -eq $script:ids.Client -and (Clean-Menu $e) } 'cliente rechazado en menú limpio'
                Wait-Step { Has-Ready $h 'N2' $true } 'host sigue solo en N2'
            }
        } elseif ($quitAt) {
            Wait-Step { $clientProcess.HasExited } "cliente sale en $quitAt" -Watching @($script:processes[0])
            $null=$clientProcess.WaitForExit(10000)
            # Loading termina el proceso con Process.Kill (código distinto de 0): solo se acepta si el propio
            # cliente registró quit_actual en su scene_start.
            $killed=$quitAt -eq 'Loading' -and @(Control-Events (Join-Path $script:dir 'seed-client.log') | Where-Object {
                $_.eventName -eq 'quit_actual' -and $_.detail -ceq 'qa_process_exit_on_scene_start' }).Count -eq 1
            Require ($clientProcess.ExitCode -eq 0 -or $killed) 'El cliente no terminó con la salida QA esperada'
            $script:processes=@($script:processes[0])
            Wait-Step { $e=Latest $h; (Has-Ready $h 'N2' $true) -and $e.avatars -eq 1 -and $e.phase -eq 'Playing' } 'host termina solo en N2'
        } elseif ($Pass.name -eq 'Q5b') {
            Wait-Step { Paired-Ready $h $c 'N2' } 'pareja N2'
            Sample 'Client' $c
            Send-Control 'Host' 'quit'
            $hostProcess=$script:processes[0]
            Wait-Step { $hostProcess.HasExited } 'host sale' -Watching @($clientProcess)
            $null=$hostProcess.WaitForExit(10000)
            $script:processes=@($clientProcess)
            Wait-Step { $e=Latest $c; (Clean-Menu $e) -and $e.notice } 'cliente vuelve al menú con aviso y sin residuos'
        } elseif ($Pass.name -eq 'Q6a') {
            Wait-Step { (Paired-Ready $h $c 'N2') -and (Has-Ready $h 'N2' $true) -and (Has-Ready $c 'N2' $true) } 'pareja N2 guardado'
            Sample 'Host' $h; Sample 'Client' $c
            $baseline=Latest $h 'sample'
            Send-Control 'Host' 'mutate'
            Wait-Step { $null -ne (Latest $h 'mutation_done') } 'preparación artificial: checkpoint avanzado de ambos'
            $mutation=Latest $h 'mutation_done'
            Require (@($mutation.checkpoints).Count -eq 2 -and @($mutation.checkpoints | Where-Object { $_.checkpoint -eq $baseline.checkpoints[0].checkpoint }).Count -eq 0) 'La preparación QA no avanzó los checkpoints; revisar trigger N2'
            Stop-Owned
            # Cada proceso conserva exclusivamente su clave QA; no se toca la clave de producción.
            $script:ids=@{ Host=0; Client=0 }
            foreach ($role in @('host','client')) {
                $path=Join-Path $script:dir ($role + '.control')
                if (Test-Path -LiteralPath $path) { [IO.File]::WriteAllText($path,'0 sample') }
            }
            $h=Join-Path $script:dir 'resume-host.log'; $c=Join-Path $script:dir 'resume-client.log'
            $null=Start-Peer 'Host' 'resume' 'continue' ''
            Wait-Step { Has-Ready $h 'N2' $true } 'Continuar host directo a N2'
            $null=Start-Peer 'Client' 'resume' 'join' ''
            Wait-Step { (Paired-Ready $h $c 'N2') -and (Has-Ready $c 'N2' $true) } 'Continuar N2 pareja'
            Sample 'Host' $h; Sample 'Client' $c
        } elseif ($cycles) {
            Wait-Step { Paired-Ready $h $c 'N1' } 'ciclo inicial pareja N1'
            for ($i=1; $i -le $Pass.cycles; ++$i) {
                Send-Control 'Client' 'menu'
                Wait-Step { Clean-Menu (Latest $c) } "ciclo $i cliente menú"
                Sample 'Client' $c
                Send-Control 'Host' 'menu'
                Wait-Step { Clean-Menu (Latest $h) } "ciclo $i host menú"
                Sample 'Host' $h
                if ($i -lt $Pass.cycles) {
                    Send-Control 'Host' 'new'
                    Wait-Step { $e=Latest $h; $e.level -eq 'N1' -and $e.phase -eq 'Playing' -and $e.avatars -eq 1 } "ciclo $i nuevo host"
                    Send-Control 'Client' 'join'
                    Wait-Step { Paired-Ready $h $c 'N1' } "ciclo $i nueva pareja"
                }
            }
        }
        Observe-Stable { $true }
        # Sample identifica el estado final en vez de aceptar un estado transitorio antiguo.
        foreach ($role in @('Host','Client')) {
            $log=if ($role -eq 'Host') { $h } else { $c }
            $alive=@($script:processes | Where-Object { !$_.HasExited -and $_.Id -eq @($Pass.launches | Where-Object role -eq $role)[-1].pid })
            if ($alive.Count -eq 1) { Sample $role $log }
        }
    } finally { Stop-Owned }
}

function Test-Q456ExpectedRejection([string]$Line) {
    # Solo las líneas completas del rechazo de sala cerrada (mismo criterio que Test-N1bExpectedRejection).
    $p='^(?:\[QA-Campaign-Error\] Error: )?(?:<color=#[0-9a-fA-F]{6}>\[Fusion\]</color> )?'
    if ($Line -cmatch ($p+'OnJoinRoomFailed\(32764, "Game closed"\)\r?$') -or
        $Line -cmatch ($p+'Photon\.Realtime\.OperationException: Game closed \(ErrorCode: 32764\)\r?$')) { return $true }
    # StartGameResult puede traer frames, pero nunca descarta otro diagnóstico en la misma línea.
    if ($Line -cmatch ($p+'\[Client\] \[StartGame\] StartGame Failed: \[StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed \(ErrorCode: 32764\), StackTrace=(?<stack>[^\r\n]*)\]\r?$')) {
        return $Matches.stack -notmatch 'Exception|Error:|Assertion failed|error CS\d+|\[QA-Campaign-Error\]'
    }
    return $false
}

function In-TargetWindow($Entries,$Entry,[string]$Target) {
    if ($null -eq $Entry -or !$Entry.transitioning) { return $false }
    # La fase publicada puede seguir en VictoryCountdown. Exigir el callback de este proceso
    # y que todavía no haya un scene_done evita aceptar un snapshot Loading tardío o sintético.
    $scene=@($Entries | Where-Object { $_.qaIndex -le $Entry.qaIndex -and
        $_.eventName -in @('scene_start','scene_done') }) | Select-Object -Last 1
    if ($Target -eq 'VictoryCountdown') {
        return $Entry.phase -ceq $Target -and !$Entry.loadingActive -and ($null -eq $scene -or !$scene.transitioning)
    }
    return $Entry.loadingActive -and $null -ne $scene -and $scene.transitioning -and $scene.eventName -ceq 'scene_start'
}

function Load-Evidence($Pass,[string]$Stage,[string]$Role) {
    $path=Join-Path (Join-Path $out $Pass.name) ($Stage + '-' + $Role.ToLowerInvariant() + '.log')
    $log=Read-Log $path
    Require ($log.Length -gt 0) "$Stage/$Role sin log"
    Require ([regex]::Matches($log,'(?m)^\[QA-Campaign-Monitor\] active\r?$').Count -eq 1) "$Stage/$Role monitor ausente o duplicado"
    # Q4a: el rechazo GameClosed 32764 es el resultado esperado del cliente; cualquier otro error falla.
    $errorText=$log
    if ($Pass.name -like 'Q4a-*' -and $Role -eq 'Client') {
        $errorText=(($log -split '\r?\n') | Where-Object { !(Test-Q456ExpectedRejection $_) }) -join "`n"
    }
    Require (![regex]::IsMatch($errorText,'(?im)\[QA-Campaign-Error\]|\[QA-N1\] SIN EVIDENCIA|\b(?:NullReferenceException|InvalidOperationException|Exception:|Error:)|Assertion failed|error CS\d+')) "$Stage/$Role tiene errores"
    $qa=@(Control-Events $path); $campaign=@(Events $log)
    Require ($qa.Count -eq [regex]::Matches($log,'(?m)^\[QA-Campaign-Control\] ').Count) "$Stage/$Role trazas de control inválidas"
    Require ($campaign.Count -eq [regex]::Matches($log,'(?m)^\[QA-Campaign\] ').Count) "$Stage/$Role trazas de campaña inválidas"
    Require (@($qa | Where-Object { $_.eventName -eq 'capabilities' -and $_.detail -eq 'q456-v2' }).Count -eq 1) "$Stage/$Role build sin ganchos Q456 v2 únicos"
    $key=if ($Role -eq 'Host') { $Pass.hostKey } else { $Pass.clientKey }
    $room=if ($Stage -eq 'resume') { $Pass.room + '-r' } else { $Pass.room }
    Require (@($campaign | Where-Object { $_.key -cne $key -or $_.role -cne $Role -or $_.room -cne $room }).Count -eq 0) "$Stage/$Role perdió clave/rol/sala"
    Require (@($qa | Where-Object { $_.offline -ne 0 -or $_.runners -gt 1 -or $_.gateways -gt 1 -or $_.worlds -gt 1 -or $_.missions -gt 1 }).Count -eq 0) "$Stage/$Role Offline o composiciones duplicadas"
    return [pscustomobject]@{ qa=$qa; campaign=$campaign; final=@($qa | Where-Object eventName -eq 'sample')[-1]; log=$log }
}
function Ready-State($Evidence,[string]$Level,[int]$Players) {
    @($Evidence.campaign | Where-Object { $_.eventName -eq 'state' -and $_.level -eq $Level -and $_.phase -eq 'Playing' -and $_.ready -and
        @($_.players -split ',').Count -eq $Players -and $_.players -match '^\d+(,\d+)*$' }) | Select-Object -Last 1
}
function Saved-N2($Evidence) {
    $saves=@($Evidence.campaign | Where-Object { $_.eventName -eq 'save' -and $_.level -eq 'N2' })
    Require ($saves.Count -eq 1 -and $saves[0].saved -and $saves[0].ready -and $saves[0].highest -eq 'N2' -and
        $saves[0].readback -match '^1\|[^|]+\|N2$') 'N2 sin guardado único confirmado'
    $arrival=@($Evidence.campaign | Where-Object { $_.eventName -eq 'state' -and $_.level -eq 'N2' -and $_.phase -eq 'Playing' -and $_.ready }) | Select-Object -Last 1
    Require ($null -ne $arrival -and $saves[0].run -ceq $arrival.run -and $saves[0].epoch -eq $arrival.epoch -and
        $saves[0].operation -eq $arrival.operation -and $saves[0].scene -ceq $arrival.scene) 'Guardado pertenece a otra llegada'
}
function Require-Playing($Evidence,[int]$Players) {
    $e=$Evidence.final
    Require ($null -ne $e -and $e.level -eq 'N2' -and $e.phase -eq 'Playing' -and $e.ready -and
        $e.avatars -eq $Players -and $e.avatarObjects -eq $Players -and $e.runners -eq 1 -and
        $e.missions -eq 1 -and $e.worlds -eq 1) 'Sin composición final N2 Playing estable'
}
function Check-Identity($Before,$After) {
    $runGuid=[guid]::Empty
    Require ($null -ne $Before -and $null -ne $After -and ![string]::IsNullOrWhiteSpace($Before.runner) -and
        $Before.runner -ne 0 -and [guid]::TryParse([string]$Before.run,[ref]$runGuid) -and $runGuid -ne [guid]::Empty -and $Before.player -ge 0 -and
        $Before.runner -eq $After.runner -and $Before.player -eq $After.player -and $Before.run -ceq $After.run -and
        $Before.room -ceq $After.room -and @($Before.players -split ',') -contains [string]$Before.player -and
        @($After.players -split ',') -contains [string]$After.player) 'Identidad de partida/runner/PlayerRef inválida o cambiada'
}
function Match-Peers($HostState,$ClientState) {
    Check-Identity $HostState $HostState; Check-Identity $ClientState $ClientState
    Require ($HostState.run -ceq $ClientState.run -and $HostState.epoch -eq $ClientState.epoch -and
        $HostState.operation -eq $ClientState.operation -and $HostState.player -ne $ClientState.player -and
        $HostState.players -ceq $ClientState.players) 'Los peers no comparten partida/época/operación/pareja'
}
function Compare-Poses($Initial,$Restored,[double]$Tolerance=.25) {
    Require (@($Initial).Count -gt 0 -and @($Initial).Count -eq @($Restored).Count) 'Catálogo de cajas ausente o distinto'
    foreach ($body in $Initial) {
        $other=@($Restored | Where-Object catalog -eq $body.catalog)
        Require ($other.Count -eq 1) 'Catálogo de cajas duplicado o ausente'
        $a=$body.position; $b=$other[0].position
        $distance=[Math]::Sqrt([Math]::Pow($a.x-$b.x,2)+[Math]::Pow($a.y-$b.y,2)+[Math]::Pow($a.z-$b.z,2))
        Require ($distance -le $Tolerance) "Caja $($body.catalog) no regresó a la pose inicial ($distance m)"
    }
}
function Validate-Case($Pass) {
    Require ($Pass.name -cin $knownCases -and $Pass.cycles -ge 1 -and $Pass.cycles -le 100) 'Caso/ciclos inválidos en manifiesto'
    Require (!$Pass.failure) "Lanzamiento: $($Pass.failure)"
    # Q1 no puede aprobarse por omisión mientras se define su evidencia específica.
    Require ($Pass.name -ne 'Q1') 'Q1 pendiente: confirmar publicación de destino ausente y ruta pública R'
    Require ($Pass.hostKey -cne $Pass.clientKey) 'Claves QA compartidas'
    foreach ($key in @($Pass.hostKey,$Pass.clientKey)) {
        Require ($key.Length -le 160 -and $key -cmatch '^fracture\.qa\.campaign\.[A-Za-z0-9._-]+$') 'Clave fuera del espacio QA'
    }
    $h=Load-Evidence $Pass 'seed' 'Host'; $c=Load-Evidence $Pass 'seed' 'Client'
    if ($Pass.name -notin @('Q1','Q6b')) {
        Saved-N2 $h
        $n1=Ready-State $h 'N1' $(if ($Pass.name -like 'Q4*') { 1 } else { 2 })
        $n2=Ready-State $h 'N2' $(if ($Pass.name -like 'Q5a*' -or $Pass.name -like 'Q4a*') { 1 } else { 2 })
        Check-Identity $n1 $n2
        Require (@($h.campaign | Where-Object { $_.eventName -eq 'load' -and $_.target -eq 'N2' }).Count -eq 1) 'Host sin una sola carga de N2'
        Require (@($h.campaign | Where-Object eventName -eq 'failure').Count -eq 0) 'Host informó fallo de campaña'
    }
    switch -Wildcard ($Pass.name) {
        'Q5a-*' {
            $phase=if ($Pass.name -eq 'Q5a-Loading') { 'Loading' } else { 'VictoryCountdown' }
            $requested=@($c.qa | Where-Object eventName -eq 'quit_requested'); $actual=@($c.qa | Where-Object eventName -eq 'quit_actual')
            Require ($requested.Count -eq 1 -and $actual.Count -eq 1 -and (In-TargetWindow $c.qa $requested[0] $phase) -and
                (In-TargetWindow $c.qa $actual[0] $phase) -and
                $actual[0].qaIndex -gt $requested[0].qaIndex) 'SIN EVIDENCIA: el cierre no ocurrió en la fase exigida'
            Require (@($c.qa | Where-Object { $_.qaIndex -gt $requested[0].qaIndex -and $_.qaIndex -lt $actual[0].qaIndex -and
                ($_.eventName -eq 'scene_done' -or $_.eventName -eq 'after_quit_trace' -or ($_.phase -eq 'Playing' -and $_.level -eq 'N2') -or
                    ($phase -eq 'VictoryCountdown' -and ($_.phase -eq 'Loading' -or $_.eventName -eq 'scene_start' -or $_.loadingActive))) }).Count -eq 0) 'SIN EVIDENCIA: la fase terminó antes del cierre'
            if ($phase -eq 'Loading') {
                Require ($requested[0].detail -ceq 'scene_start' -and $actual[0].detail -ceq 'qa_process_exit_on_scene_start' -and
                    $c.qa[$requested[0].qaIndex-1].eventName -ceq 'scene_start') 'El cierre no se disparó en el callback real del cliente'
            }
            Require (@($c.campaign | Where-Object { $_.eventName -eq 'save' -and $_.level -eq 'N2' }).Count -eq 0) 'El cliente que salió durante transición obtuvo progreso de N2'
            Require-Playing $h 1
        }
        'Q5b' {
            Match-Peers (Ready-State $h 'N2' 2) (Ready-State $c 'N2' 2)
            Require (@($h.qa | Where-Object eventName -eq 'quit_requested').Count -eq 1) 'Host sin cierre solicitado'
            Require ((Clean-Menu $c.final) -and $c.final.notice) 'Cliente sin menú limpio y aviso'
            # Con la caída del host, Fusion puede cerrar el runner sin pasar por el observador QA; el gateway
            # publica entonces Closing/Inactive con reason=ConnectionLost, que también acredita la desconexión.
            Require (@($c.qa | Where-Object { $_.eventName -in @('shutdown','disconnected') -or
                ($_.eventName -eq 'session' -and $_.detail -match '^(Closing|Inactive);reason=ConnectionLost$') }).Count -gt 0) 'Sin callback de desconexión observado'
        }
        'Q4a-*' {
            $phase=if ($Pass.name -eq 'Q4a-Loading') { 'Loading' } else { 'VictoryCountdown' }
            $attempt=@($c.qa | Where-Object { $_.eventName -eq 'command' -and $_.command -eq 'join' })
            Require ($attempt.Count -eq 1) 'Sin intento único de unión prearmado'
            $requests=@($h.qa | Where-Object { $_.eventName -eq 'connect_request' -and
                [long]$_.utcTicks -ge [long]$attempt[0].utcTicks })
            $refused=@($c.qa | Where-Object { ($_.eventName -eq 'connect_failed' -or $_.eventName -eq 'session') -and
                $_.detail -match 'GameClosed|GameIsFull|ServerRefused|ConnectionRefused' })
            # El gateway publica el rechazo de sala cerrada como Closing;reason=ConnectionLost. Solo cuenta
            # como rechazo si el log del cliente contiene la línea completa OnJoinRoomFailed(32764).
            if ($refused.Count -eq 0 -and @(($c.log -split '\r?\n') | Where-Object {
                (Test-Q456ExpectedRejection $_) -and $_ -cmatch 'OnJoinRoomFailed\(32764, "Game closed"\)' }).Count -gt 0) {
                $refused=@($c.qa | Where-Object { $_.eventName -eq 'session' -and $_.detail -ceq 'Closing;reason=ConnectionLost' } | Select-Object -First 1)
            }
            $refused=@($refused | Where-Object { [long]$_.utcTicks -ge [long]$attempt[0].utcTicks })
            $inWindow=@($requests | Where-Object { In-TargetWindow $h.qa $_ $phase }).Count -gt 0
            # Fusion/Photon puede rechazar una sala cerrada antes del callback de conexión del host.
            if (!$inWindow -and $refused.Count -gt 0) {
                $t=[long]$refused[0].utcTicks
                $before=@($h.qa | Where-Object { [long]$_.utcTicks -le $t }) | Select-Object -Last 1
                $after=@($h.qa | Where-Object { [long]$_.utcTicks -ge $t }) | Select-Object -First 1
                $inWindow=(In-TargetWindow $h.qa $before $phase) -and (In-TargetWindow $h.qa $after $phase)
            }
            Require ($inWindow) 'SIN EVIDENCIA: la conexión no alcanzó la ventana exigida; repetir, no equivale a rechazo durante la fase'
            Require ($refused.Count -gt 0 -and (Clean-Menu $c.final)) 'Rechazo sin razón verificable o sin menú limpio'
            Require (@($c.campaign | Where-Object { $_.eventName -eq 'save' -or $_.ready }).Count -eq 0) 'Un cliente rechazado obtuvo llegada/progreso'
            Require (@($h.qa | Where-Object { ($_.eventName -eq 'joined' -and [long]$_.utcTicks -ge [long]$attempt[0].utcTicks) -or
                $_.avatars -gt 1 -or $_.avatarObjects -gt 1 }).Count -eq 0) 'Se admitió un avatar nuevo'
            Require-Playing $h 1
        }
        'Q4b' {
            Saved-N2 $c
            Require-Playing $h 2; Require-Playing $c 2
            $client=Ready-State $c 'N2' 2
            Match-Peers $n2 $client
            Require (@($c.campaign | Where-Object { $_.level -eq 'N1' -and $_.ready }).Count -eq 0) 'Late join pasó por N1'
            $baseline=@($h.qa | Where-Object eventName -eq 'sample')[0]
            Require (@($baseline.checkpoints).Count -eq 1 -and @($h.final.checkpoints).Count -eq 2) 'Sin checkpoints inicial y de pareja'
            Require (@($h.final.checkpoints | Where-Object checkpoint -ne $baseline.checkpoints[0].checkpoint).Count -eq 0) 'El cliente no entró en checkpoint Inicio'
            $attempt=@($c.qa | Where-Object { $_.eventName -eq 'command' -and $_.command -eq 'join' })
            Require ($attempt.Count -eq 1) 'Late join sin intento único registrado'
            Require (@($h.qa | Where-Object { $_.eventName -eq 'scene_start' -and
                [long]$_.utcTicks -ge [long]$attempt[0].utcTicks }).Count -eq 0) 'Late join recargó el host'
        }
        'Q6a' {
            Saved-N2 $c
            Match-Peers (Ready-State $h 'N2' 2) (Ready-State $c 'N2' 2)
            $initial=@($h.qa | Where-Object eventName -eq 'sample')[0]
            $mutated=@($h.qa | Where-Object eventName -eq 'mutation_done')
            Require ($mutated.Count -eq 1 -and @($initial.checkpoints).Count -eq 2 -and @($mutated[0].checkpoints).Count -eq 2) 'Sin preparación comprobada de pareja'
            foreach ($cp in $mutated[0].checkpoints) {
                $old=@($initial.checkpoints | Where-Object player -eq $cp.player)
                Require ($old.Count -eq 1 -and $cp.checkpoint -ne $old[0].checkpoint) 'Checkpoint no cambió antes de cerrar'
            }
            $changed=$false
            foreach ($body in $initial.bodies) {
                $other=@($mutated[0].bodies | Where-Object catalog -eq $body.catalog)
                if ($other.Count -eq 1 -and [Math]::Abs($body.position.y-$other[0].position.y) -gt .5) { $changed=$true }
            }
            Require ($changed) 'Ninguna caja cambió antes de cerrar'
            $rh=Load-Evidence $Pass 'resume' 'Host'; $rc=Load-Evidence $Pass 'resume' 'Client'
            foreach ($peer in @($rh,$rc)) {
                Saved-N2 $peer
                Require-Playing $peer 2
                Require ($null -ne (Ready-State $peer 'N2' 2)) 'Continuar no inició N2 con pareja'
                Require (@($peer.campaign | Where-Object { $_.level -eq 'N1' -and $_.ready }).Count -eq 0) 'Continuar regresó a N1'
                Require (!$peer.final.first -and !$peer.final.second -and !$peer.final.completed) 'Continuar restauró objetivos o victoria'
            }
            $resumedHost=Ready-State $rh 'N2' 2
            Match-Peers $resumedHost (Ready-State $rc 'N2' 2)
            Require ($resumedHost.run -cne $n2.run) 'Continuar reutilizó el RunId del proceso cerrado'
            Require (@($rh.final.checkpoints).Count -eq 2 -and
                @($rh.final.checkpoints | Where-Object checkpoint -ne $initial.checkpoints[0].checkpoint).Count -eq 0) 'Continuar restauró checkpoint avanzado'
            Compare-Poses $initial.bodies $rh.final.bodies
            Compare-Poses $rh.final.bodies $rc.final.bodies .5
        }
        'Q6b' {
            foreach ($peer in @($h,$c)) {
                $menus=@($peer.qa | Where-Object { $_.eventName -eq 'sample' -and $_.command -eq 'sample' -and $_.menu })
                # Una muestra por ciclo y una muestra final adicional del runner.
                Require ($menus.Count -eq ($Pass.cycles+1)) 'Número de ciclos de menú distinto del solicitado'
                Require (@($menus | Where-Object { !(Clean-Menu $_) }).Count -eq 0) 'Runner/avatar/mundo residual al acabar un ciclo'
                $commands=@($peer.qa | Where-Object eventName -eq 'command')
                Require (@($commands.id | Select-Object -Unique).Count -eq $commands.Count) 'Orden ejecutada dos veces'
                Require (@($peer.qa | Where-Object { $_.eventName -eq 'session' -and $_.detail -like 'Closing;*' }).Count -eq $Pass.cycles) 'Closing duplicado o ausente'
                Require (@($peer.qa | Where-Object { $_.eventName -eq 'session' -and $_.detail -like 'Inactive;*' }).Count -eq $Pass.cycles) 'Inactive duplicado o ausente'
                Require (@($peer.qa | Where-Object eventName -eq 'callback_bound').Count -eq $Pass.cycles) 'Observador registrado más/menos de una vez por runner'
                $bound=@($peer.qa | Where-Object eventName -eq 'callback_bound')
                Require (@($bound.runner | Select-Object -Unique).Count -eq $Pass.cycles) 'Un runner tuvo registros de callbacks duplicados'
                $joins=@($peer.qa | Where-Object eventName -eq 'joined' | Group-Object { $_.runner + '|' + $_.detail.Split(';')[0] })
                Require (@($joins | Where-Object Count -gt 1).Count -eq 0) 'OnPlayerJoined duplicado para un jugador/runner'
                Require (@($peer.campaign | Where-Object eventName -eq 'failure').Count -eq 0) 'Fallo de campaña durante los ciclos'
                Require ($peer.final.closing -eq $Pass.cycles -and $peer.final.inactive -eq $Pass.cycles) 'Contadores de callbacks no coinciden'
            }
        }
    }
    [pscustomobject]@{ case=$Pass.name; result='PASA'; scope='Dos procesos en un PC; requiere QA en dos equipos'; cycles=$Pass.cycles }
}

if ($ValidateOnly) {
    $manifest=Get-Content -LiteralPath $manifestPath -Encoding UTF8 -Raw | ConvertFrom-Json
} else {
    Require ($Case -ne 'Q1' -or ![string]::IsNullOrWhiteSpace($NoN2Build)) 'Q1 requiere NoN2Build (variante sin N2 para ambos peers)'
    Require ($Case -eq 'Q1' -or ![string]::IsNullOrWhiteSpace($Build)) 'Build es obligatorio para Q4/Q5/Q6'
    Require (!(Test-Path -LiteralPath $out)) 'Usa una carpeta nueva para conservar evidencia'
    $normalBuildPath=$null; $noN2Path=$null
    if ($Build) {
        $normalBuildPath=(Resolve-Path -LiteralPath $Build).Path
        Require ([IO.Path]::GetExtension($normalBuildPath) -eq '.exe') 'Build debe ser ejecutable Windows'
    }
    if ($NoN2Build) {
        $noN2Path=(Resolve-Path -LiteralPath $NoN2Build).Path
        Require ([IO.Path]::GetExtension($noN2Path) -eq '.exe') 'NoN2Build debe ser ejecutable Windows'
    }
    $runId=[guid]::NewGuid().ToString('N')
    $selected=@(Select-Q456Cases $Case (![string]::IsNullOrWhiteSpace($NoN2Build)))
    $passes=@(foreach ($name in $selected) {
        [pscustomobject]@{ name=$name; room="q456-$($runId.Substring(0,12))-$name";
            hostKey="fracture.qa.campaign.q456.$runId.$name.Host";
            clientKey="fracture.qa.campaign.q456.$runId.$name.Client"; cycles=$Cycles; launches=@(); failure=$null }
    })
    $null=New-Item -ItemType Directory -Path $out
    $manifest=[ordered]@{ utc=[DateTime]::UtcNow.ToString('o'); build=$normalBuildPath;
        sha256=$(if ($normalBuildPath) { (Get-FileHash -LiteralPath $normalBuildPath -Algorithm SHA256).Hash });
        noN2Build=$noN2Path; noN2Sha256=$(if ($noN2Path) { (Get-FileHash -LiteralPath $noN2Path -Algorithm SHA256).Hash }); passes=$passes }
    foreach ($pass in $passes) {
        try { Run-Case $pass } catch { $pass.failure=$_.Exception.Message }
        finally { $manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $manifestPath -Encoding UTF8 }
    }
}
Require (@($manifest.passes).Count -gt 0 -and @($manifest.passes.name | Select-Object -Unique).Count -eq @($manifest.passes).Count) 'Manifiesto vacío o con casos duplicados'
$results=@(foreach ($pass in $manifest.passes) {
    try { Validate-Case $pass }
    catch { [pscustomobject]@{ case=$pass.name; result='FALLA'; reason=$_.Exception.Message } }
})
$ok=@($results | Where-Object result -ne 'PASA').Count -eq 0
[ordered]@{ result=$(if ($ok) { 'PASA' } else { 'FALLA' }); cases=$results;
    notAutomated=@('Q1: requiere variante de build sin N2 compatible en ambos procesos',
        'Q3: requiere entrada R y petición válida coordinadas con tick de vencimiento, no reloj de pared') } |
    ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $out 'q456-result.json') -Encoding UTF8
$results | Format-Table -AutoSize
if (!$ok) { throw "Q456 FALLA; revisar $out/q456-result.json y logs" }
Write-Output "Q456 PASA. Evidencia: $out (En revisión; no sustituye QA en Unity/dos equipos)"
