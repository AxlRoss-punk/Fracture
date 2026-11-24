<#
.SYNOPSIS
Casos Q1/Q3/Q4/Q5/Q6 con un máximo de dos Players simultáneos. Nunca abre Unity.
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q5a-Countdown
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case All -Cycles 10
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -NoN2Build ./Builds/SinN2/Fracture.exe -Case Q1
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q3-Client -Q3MarginTicks 8
.EXAMPLE
./tools/Run-CampaignQ456.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ456/corrida
#>
[CmdletBinding()]
param(
    [string]$Build,
    [string]$NoN2Build,
    [ValidateSet('All','Q1','Q3-Host','Q3-Client','Q5a-Countdown','Q5a-Loading','Q5b','Q4a-Countdown','Q4a-Loading','Q4b','Q6a','Q6b')]
    [string]$Case='All',
    [ValidateRange(1,100)][int]$Cycles=10,
    [ValidateRange(60,900)][int]$TimeoutSeconds=300,
    # Photon tarda ~5,4 s desde Join; 12 s cubre conexión y sondeo sin cambiar ticks de campaña.
    [ValidateRange(6000,30000)][int]$AdmissionWindowMilliseconds=12000,
    [string]$OutputDirectory,
    [switch]$ValidateOnly,
    [switch]$IncludeQ3,
    [ValidateRange(2,24)][int]$Q3MarginTicks=8,
    # Región Photon fija para Host y Cliente (-fracture-region, solo QA); vacía = mejor región por ping (Claude, 24-nov).
    [ValidateScript({$_ -cmatch '^([a-z]{2,6})?$'})][string]$Region='sa',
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
$knownCases=@('Q1','Q3-Host','Q3-Client')+$allCases

function Select-CampaignCases([string]$Selected,[bool]$HasNoN2,[bool]$WithQ3) {
    if ($Selected -in @('Q3-Host','Q3-Client')) { return $Selected }
    Select-Q456Cases $Selected $HasNoN2
    if ($Selected -eq 'All' -and $WithQ3) { 'Q3-Host'; 'Q3-Client' }
}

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
    if ($script:pass.name -like 'Q3-*') { $room+='-'+$Stage }
    $arguments=@('-fracture-qa-campaign',$Action,$room,'-fracture-qa-progress-key',$key,
        '-fracture-qa-control',(Join-Path $script:dir ($Role.ToLowerInvariant() + '.control')),'-logFile',$log)
    if ($Region) { $arguments+=@('-fracture-region',$Region) }
    if ($Defer) { $arguments+='-fracture-qa-defer' }
    if ($Solo) { $arguments+='-fracture-qa-solo' }
    if ($Solo -and $script:pass.name -like 'Q4a-*') {
        $windowAt=if ($script:pass.name -eq 'Q4a-Loading') { 'Loading' } else { 'VictoryCountdown' }
        $arguments+=@('-fracture-qa-window-ms',[string]$AdmissionWindowMilliseconds,'-fracture-qa-window-at',$windowAt)
    }
    if ($QuitAt) { $arguments+=@('-fracture-qa-quit-at',$QuitAt) }
    if ($script:pass.name -like 'Q3-*') {
        $arguments+=@('-fracture-qa-q3',"$($script:pass.name.Substring(3)):$($Stage):$($script:pass.marginTicks)",'-fracture-report')
    }
    if ($Plan) {
        $peerPlan=if ($Plan -eq 'T1') { 'Quieto' } else { 'T1' }
        $arguments+=@('-fracture-qa-run',$Plan,'-fracture-qa-peer-run',$peerPlan,
            # Q3 ejecuta varias pasadas T1 en la misma carpeta: un id por etapa evita que T1 rechace
            # el CSV de la pasada anterior («File already exists»).
            '-fracture-qa-out',$script:dir,'-fracture-qa-id',$(if ($Stage -eq 'seed') { 'q456' } else { 'q456-' + $Stage }))
    }
    $process=Launch $arguments
    $script:processes+=,$process
    $script:pass.launches+=,[pscustomobject]@{ role=$Role; stage=$Stage; pid=$process.Id; arguments=$arguments }
    # Fallar pronto con una build vieja; nunca interpretar ausencia de ganchos como PASA.
    Wait-Step { @(Control-Events $log | Where-Object { $_.eventName -eq 'capabilities' -and $_.detail -eq 'q456-v2' }).Count -eq 1 } "capabilities $Role (requiere build con ganchos Q456 v2)" -Seconds 30
    if ($script:pass.name -eq 'Q1') {
        Wait-Step { @(Control-Events $log | Where-Object { $_.eventName -eq 'q1_capabilities' -and
            $_.detail -clike 'q1-v2;snapshot-event;retry-scripted-input;scenes=*' -and $_.n2Available -ceq $false }).Count -eq 1 } "Q1 $Role requiere ganchos nuevos y N2 ausente en SceneUtility" -Seconds 30
    }
    if ($script:pass.name -like 'Q3-*') {
        Wait-Step { @(Control-Events $log | Where-Object { $_.eventName -ceq 'q3_capabilities' -and
            $_.detail -ceq 'q3-v2;D028-first-press;tick-input;NetLife-log;CampaignFlow-event;no-rule-override' }).Count -eq 1 } "Q3 $Role requiere ganchos D-028 por tick" -Seconds 30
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
    if ($Pass.name -like 'Q3-*') {
        foreach ($trial in @('early','edge','late')) {
            try {
                $script:ids=@{ Host=0; Client=0 }
                foreach ($role in @('host','client')) {
                    $controlPath=Join-Path $script:dir ($role+'.control')
                    [IO.File]::WriteAllText($controlPath,'0 sample')
                }
                $h=Join-Path $script:dir ($trial+'-host.log'); $c=Join-Path $script:dir ($trial+'-client.log')
                $null=Start-Peer 'Host' $trial 'new' 'T1'
                Wait-Step { Has-Ready $h 'N1' $false } "Q3 $trial host N1"
                $null=Start-Peer 'Client' $trial 'join' 'Quieto'
                $actor=if ($Pass.name -eq 'Q3-Host') { $h } else { $c }
                Wait-Step { $null -ne (Latest $actor 'q3_done') } "Q3 $trial frontera, R mantenida y nueva pulsación"
                Wait-Step { $a=Latest $h; $b=Latest $c
                    $a.ready -and $b.ready -and $a.phase -eq 'Playing' -and $b.phase -eq 'Playing' -and
                    $a.epoch -eq $b.epoch -and $a.level -eq $b.level -and $a.avatars -eq 2 -and $b.avatars -eq 2 } "Q3 $trial convergencia"
                Sample 'Host' $h; Sample 'Client' $c
            } finally { Stop-Owned }
        }
        return
    }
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
        } elseif ($Pass.name -eq 'Q1') {
            Wait-Step { (Q1-Unavailable (Latest $h)) -and (Q1-Unavailable (Latest $c)) } 'pareja N1: N2 no disponible publicado'
            Sample 'Host' $h; Sample 'Client' $c
            $beforeH=Latest $h 'sample'; $beforeC=Latest $c 'sample'
            # Dos relojes: no basta con dormir si la simulación se ha detenido.
            $waitSeconds=[Math]::Ceiling([Math]::Max($beforeH.countdownSeconds,$beforeC.countdownSeconds))+2
            Observe-Stable { (Q1-Unavailable (Latest $h)) -and (Q1-Unavailable (Latest $c)) } -Seconds $waitSeconds
            Sample 'Host' $h; Sample 'Client' $c
            $afterH=Latest $h 'sample'; $afterC=Latest $c 'sample'
            Require (($afterH.tick-$beforeH.tick)*$afterH.deltaTime -gt $beforeH.countdownSeconds -and
                ($afterC.tick-$beforeC.tick)*$afterC.deltaTime -gt $beforeC.countdownSeconds) 'Q1 espera no superó aviso en ticks'
            # El cliente solicita mediante la entrada normal. El host conserva autoridad sobre R/carga.
            Send-Control 'Client' 'retry'
            Wait-Step { $a=Latest $h; $b=Latest $c
                (Paired-Ready $h $c 'N1') -and $a.ready -and $b.ready -and
                $a.epoch -gt $beforeH.epoch -and $b.epoch -eq $a.epoch } 'R del cliente repite N1 con época nueva'
            Sample 'Host' $h; Sample 'Client' $c
            foreach ($role in @('Client','Host')) {
                $log=if ($role -eq 'Host') { $h } else { $c }
                Send-Control $role 'menu'
                $expected=$script:ids[$role]
                Wait-Step { $done=Latest $log 'command_done'; $done.id -eq $expected -and
                    $done.command -eq 'menu' -and (Clean-Menu (Latest $log)) } "Q1 $role menu cerrado"
                Sample $role $log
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
    if ($Pass.name -like 'Q3-*') { $room+='-'+$Stage }
    Require (@($campaign | Where-Object { $_.key -cne $key -or $_.role -cne $Role -or $_.room -cne $room }).Count -eq 0) "$Stage/$Role perdió clave/rol/sala"
    # Q1/Q3 Client difieren el censo de misiones: sus validadores exigen callbacks de la recarga R,
    # límites de solapamiento y convergencia. Offline/runner/gateway/world siguen siendo estrictos.
    Require (@($qa | Where-Object { $_.offline -ne 0 -or $_.runners -gt 1 -or $_.gateways -gt 1 -or $_.worlds -gt 1 -or
        ($_.missions -gt 1 -and !(($Pass.name -ceq 'Q1' -or $Pass.name -like 'Q3-*') -and $Role -ceq 'Client')) }).Count -eq 0) "$Stage/$Role Offline o composiciones duplicadas"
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
    $runGuid=[guid]::Empty; $afterGuid=[guid]::Empty
    # Control publica Guid.ToString() (D); las trazas de campaña usan N. Comparar el valor,
    # también al contrastar la llegada con state y el estado previo con load.
    Require ($null -ne $Before -and $null -ne $After -and ![string]::IsNullOrWhiteSpace($Before.runner) -and
        $Before.runner -ne 0 -and [guid]::TryParse([string]$Before.run,[ref]$runGuid) -and $runGuid -ne [guid]::Empty -and $Before.player -ge 0 -and
        [guid]::TryParse([string]$After.run,[ref]$afterGuid) -and $runGuid -eq $afterGuid -and
        $Before.runner -eq $After.runner -and $Before.player -eq $After.player -and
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
function Q1-PublishedUnavailable($Entry) {
    return $null -ne $Entry -and $Entry.phase -ceq 'Unavailable' -and $Entry.level -ceq 'N1' -and
        $Entry.target -ceq 'N2' -and $Entry.message -ceq 'N2 aun no disponible en esta version' -and
        $Entry.canRestart -ceq $true -and $Entry.n2Available -ceq $false -and $Entry.scene -ceq 'N1_Experimento'
}
function Q1-Unavailable($Entry) {
    return (Q1-PublishedUnavailable $Entry) -and $Entry.completed -ceq $true -and
        $Entry.ready -ceq $true -and $Entry.avatars -eq 2 -and $Entry.avatarObjects -eq 2 -and
        $Entry.runners -eq 1 -and $Entry.gateways -eq 1 -and $Entry.missions -eq 1 -and $Entry.campaigns -eq 1 -and $Entry.worlds -eq 1 -and
        !$Entry.loadingActive
}
function Validate-Q1($HostEvidence,$ClientEvidence) {
    $pairs=@()
    $clientRetry=@($ClientEvidence.qa | Where-Object { $_.eventName -ceq 'command' -and $_.command -ceq 'retry' })
    Require ($clientRetry.Count -eq 1 -and $clientRetry[0].id -gt 0) 'Q1 sin orden retry única del cliente'
    $retryTime=[long]$clientRetry[0].utcTicks
    foreach ($peer in @($HostEvidence,$ClientEvidence)) {
        $qa=$peer.qa; $campaign=$peer.campaign
        Require (@($qa | Where-Object { $_.eventName -ceq 'q1_capabilities' -and
            $_.detail -clike 'q1-v2;snapshot-event;retry-scripted-input;scenes=*' -and $_.n2Available -ceq $false }).Count -eq 1) 'Q1 build sin observación/entrada nueva o con N2 incluido'
        Require (@($qa | Where-Object { $_.n2Available -cne $false }).Count -eq 0) 'Q1 N2 incluido o disponibilidad sin observar'
        Require (@($qa | Where-Object { $null -eq $_.campaigns -or $_.campaigns -gt 1 }).Count -eq 0) 'Q1 censo de campaña ausente o duplicado'
        Require (@($campaign | Where-Object { $_.eventName -ceq 'failure' -or $_.level -ceq 'N2' -or
            ($_.eventName -ceq 'load' -and $_.target -cne 'N1') -or
            ($_.eventName -ceq 'save' -and ($_.highest -cne 'N1' -or !$_.saved -or !$_.ready -or $_.readback -cnotmatch '^1\|[^|]+\|N1$')) }).Count -eq 0) 'Q1 cargó/acreditó otro nivel o falló campaña'
        Require (@($qa | Where-Object { $_.level -ceq 'N2' -or $_.scene -ceq 'N2_CampoMagnetico' -or
            ($_.progress -and $_.progress -cnotmatch '^1\|[^|]+\|N1$') }).Count -eq 0) 'Q1 escena o PlayerPrefs acreditó N2/dato inesperado'
        $published=@($qa | Where-Object { $_.eventName -ceq 'campaign_snapshot' -and $_.detail -ceq 'SnapshotChanged' -and
            (Q1-PublishedUnavailable $_) -and [long]$_.utcTicks -lt $retryTime })
        Require ($published.Count -eq 1 -and $published[0].presentation -clike '*N1 completado*N2 aun no disponible en esta version*R: repetir N1*F10: menú*') 'Q1 falta publicación real de N2 no disponible con victoria/R/menú'
        $wait=@($qa | Where-Object { $_.eventName -ceq 'sample' -and $_.qaIndex -gt $published[0].qaIndex -and
            [long]$_.utcTicks -lt $retryTime -and (Q1-Unavailable $_) })
        Require ($wait.Count -eq 2) 'Q1 sin muestras de inicio/fin de espera'
        $begin=$wait[0]; $end=$wait[1]
        Check-Identity $published[0] $begin
        Check-Identity $begin $end
        Require ($published[0].epoch -eq $begin.epoch -and $published[0].operation -eq $begin.operation -and
            $begin.epoch -eq $end.epoch -and $begin.operation -eq $end.operation -and
            $begin.countdownSeconds -ge 0 -and $begin.countdownSeconds -eq $end.countdownSeconds -and
            $begin.deltaTime -gt 0 -and $begin.deltaTime -eq $end.deltaTime -and
            ([long]$end.utcTicks-[long]$begin.utcTicks)/1e7 -gt $begin.countdownSeconds -and
            ($end.tick-$begin.tick)*$end.deltaTime -gt $begin.countdownSeconds) 'Q1 espera insuficiente o simulación detenida'
        Require ($begin.progress -cmatch '^1\|[^|]+\|N1$' -and $begin.progress -ceq $end.progress) 'Q1 progreso cambió durante espera o falta guardado inicial'
        $waiting=@($qa | Where-Object { $_.qaIndex -ge $begin.qaIndex -and [long]$_.utcTicks -lt $retryTime })
        Require (@($waiting | Where-Object { !(Q1-Unavailable $_) -or $_.epoch -ne $begin.epoch -or
            $_.operation -ne $begin.operation -or $_.progress -cne $begin.progress -or $_.runner -cne $begin.runner -or
            $_.eventName -in @('scene_start','scene_done','shutdown','disconnected','left') }).Count -eq 0) 'Q1 cargó/perdió estado mientras esperaba'
        Require (@($campaign | Where-Object { $_.eventName -ceq 'state' -and $_.phase -ceq 'VictoryCountdown' }).Count -eq 0) 'Q1 inició aviso hacia destino ausente'
        $menu=@($qa | Where-Object { $_.eventName -ceq 'command' -and $_.command -ceq 'menu' })
        Require ($menu.Count -eq 1 -and [long]$menu[0].utcTicks -gt $retryTime) 'Q1 sin cierre menu único tras R'
        $after=@($qa | Where-Object { $_.eventName -ceq 'sample' -and [long]$_.utcTicks -gt $retryTime -and
            $_.qaIndex -lt $menu[0].qaIndex -and $_.phase -ceq 'Playing' -and $_.level -ceq 'N1' })
        Require ($after.Count -eq 1) 'Q1 falta llegada N1 tras R'
        $arrival=$after[0]
        Check-Identity $end $arrival
        $confirmed=Ready-State $peer 'N1' 2
        Check-Identity $arrival $confirmed
        Require ($arrival.epoch -gt $end.epoch -and $arrival.operation -gt $end.operation -and $arrival.ready -and
            $arrival.epoch -eq $confirmed.epoch -and $arrival.operation -eq $confirmed.operation -and
            $arrival.avatars -eq 2 -and $arrival.avatarObjects -eq 2 -and $arrival.runners -eq 1 -and $arrival.gateways -eq 1 -and
            $arrival.worlds -eq 1 -and $arrival.missions -eq 1 -and $arrival.campaigns -eq 1 -and $arrival.scene -ceq 'N1_Experimento' -and
            !$arrival.first -and !$arrival.second -and !$arrival.completed -and $arrival.progress -ceq $end.progress) 'Q1 R sin época/operación nueva, misión limpia o pareja'
        $reload=@($qa | Where-Object { $_.qaIndex -gt $end.qaIndex -and $_.qaIndex -lt $arrival.qaIndex -and
            $_.eventName -cin @('scene_start','scene_done') })
        Require ($reload.Count -eq 2 -and $reload[0].eventName -ceq 'scene_start' -and $reload[0].loadingActive -and
            $reload[1].eventName -ceq 'scene_done' -and !$reload[1].loadingActive -and !$arrival.loadingActive) 'SIN EVIDENCIA: Q1 recarga R sin ventana scene_start/scene_done cerrada'
        foreach ($entry in $qa) {
            if ($entry.missions -le 1 -and $entry.avatarObjects -le 2 -and $entry.avatars -le 2) { continue }
            # FindObjectsByType incluye objetos viejos pendientes de retirar. Solo el cliente,
            # desde scene_start (inclusive) hasta scene_done (exclusive), puede ver dos generaciones.
            # La llegada anterior ya exige identidad conservada, época nueva y misión/pareja 1/2.
            Require ([object]::ReferenceEquals($peer,$ClientEvidence) -and
                $entry.qaIndex -ge $reload[0].qaIndex -and $entry.qaIndex -lt $reload[1].qaIndex -and
                $entry.loadingActive -and !$entry.ready -and $entry.missions -le 2 -and
                $entry.avatarObjects -le 4 -and $entry.avatars -le 2) 'SIN EVIDENCIA: Q1 composiciones duplicadas fuera del solapamiento acotado de carga del cliente'
        }
        $done=@($qa | Where-Object { $_.eventName -ceq 'command_done' -and $_.command -ceq 'menu' -and
            $_.id -eq $menu[0].id -and $_.qaIndex -gt $menu[0].qaIndex -and $_.campaigns -eq 0 -and (Clean-Menu $_) })
        Require ($done.Count -eq 1 -and (Clean-Menu $peer.final) -and $peer.final.qaIndex -gt $done[0].qaIndex -and
            $peer.final.gateways -eq 0 -and $peer.final.campaigns -eq 0 -and $peer.final.progress -ceq $end.progress) 'Q1 menu sin cierre completado o con residuos/progreso cambiado'
        foreach ($state in @('Closing','Inactive')) {
            Require (@($qa | Where-Object { $_.eventName -ceq 'session' -and $_.detail -clike "$state;*" -and
                $_.qaIndex -gt $menu[0].qaIndex -and $_.qaIndex -lt $done[0].qaIndex }).Count -eq 1) "Q1 falta $state entre menu y command_done"
        }
        Require (@($qa | Where-Object eventName -ceq 'command' | Group-Object id | Where-Object Count -gt 1).Count -eq 0) 'Q1 orden duplicada'
        $pairs+=,[pscustomobject]@{before=$begin;after=$arrival;published=$published[0]}
    }
    Match-Peers $pairs[0].before $pairs[1].before
    Match-Peers $pairs[0].after $pairs[1].after
    $client=$ClientEvidence.qa
    $armed=@($client | Where-Object { $_.eventName -ceq 'retry_armed' -and $_.id -eq $clientRetry[0].id -and
        $_.detail -clike 'PlayerInputReader.ScriptedInput;RestartHold=*' -and $_.qaIndex -gt $clientRetry[0].qaIndex })
    $inputs=@($client | Where-Object { $_.eventName -ceq 'retry_input' -and $_.id -eq $clientRetry[0].id })
    Require ($armed.Count -eq 1 -and $inputs.Count -ge 2 -and $inputs[0].detail -ceq 'released' -and
        $inputs[1].detail -ceq 'held' -and $inputs[0].qaIndex -gt $armed[0].qaIndex -and
        $inputs[1].qaIndex -gt $inputs[0].qaIndex -and $inputs[1].phase -ceq 'Unavailable') 'Q1 R no recorrió liberación/pulsación por entrada QA'
    $loads=@($HostEvidence.campaign | Where-Object eventName -ceq 'load')
    Require ($loads.Count -eq 1 -and $loads[0].target -ceq 'N1' -and
        $loads[0].epoch -eq $pairs[0].before.epoch -and $loads[0].operation -eq $pairs[0].after.operation -and
        @( $ClientEvidence.campaign | Where-Object eventName -ceq 'load').Count -eq 0) 'Q1 recarga N1 ausente/duplicada o física/carga del cliente'
    Check-Identity $pairs[0].before $loads[0]
    foreach ($peer in @($HostEvidence,$ClientEvidence)) {
        $starts=@($peer.qa | Where-Object { $_.eventName -ceq 'scene_start' -and
            [long]$_.utcTicks -ge [long]$pairs[0].published.utcTicks })
        Require ($starts.Count -eq 1 -and [long]$starts[0].utcTicks -gt [long]$inputs[1].utcTicks) 'Q1 recargó antes de R o más de una vez'
    }
}
function Validate-Q3($Pass) {
    $actorRole=$Pass.name.Substring(3)
    $observed=@()
    $policy=$null
    foreach ($trial in @('early','edge','late')) {
        $h=Load-Evidence $Pass $trial 'Host'; $c=Load-Evidence $Pass $trial 'Client'
        $actor=if ($actorRole -ceq 'Host') { $h } else { $c }
        foreach ($peer in @($h,$c)) {
            $cap=@($peer.qa | Where-Object { $_.eventName -ceq 'q3_capabilities' -and
                $_.detail -ceq 'q3-v2;D028-first-press;tick-input;NetLife-log;CampaignFlow-event;no-rule-override' })
            Require ($cap.Count -eq 1) 'Q3 sin capacidades por tick únicas'
            Require (@($peer.qa | Where-Object { $_.q3Role -cne $actorRole -or $_.q3Trial -cne $trial -or
                $_.marginTicks -ne $Pass.marginTicks }).Count -eq 0) 'Q3 rol/pasada/margen distinto del manifiesto'
            Require (@($peer.campaign | Where-Object eventName -ceq 'failure').Count -eq 0) 'Q3 fallo de campaña'
            # Todo solapamiento de generaciones debe estar dentro de callbacks reales del cliente.
            foreach ($e in $peer.qa) {
                if ($e.missions -le 1 -and $e.avatarObjects -le 2 -and $e.avatars -le 2) { continue }
                $last=@($peer.qa | Where-Object { $_.qaIndex -le $e.qaIndex -and
                    $_.eventName -cin @('scene_start','scene_done') }) | Select-Object -Last 1
                Require ([object]::ReferenceEquals($peer,$c) -and $null -ne $last -and
                    $last.eventName -ceq 'scene_start' -and $e.loadingActive -and !$e.ready -and
                    $e.missions -le 2 -and $e.avatarObjects -le 4 -and $e.avatars -le 2) 'Q3 duplicados fuera de ventana cliente'
            }
        }
        $arms=@($actor.qa | Where-Object eventName -ceq 'q3_armed')
        Require ($arms.Count -eq 1) 'Q3 plan por ticks ausente/duplicado'
        $arm=$arms[0]
        Check-Identity $arm $actor.final
        Require ($arm.detail -ceq 'PlayerInputReader.ScriptedInput;D028-first-press;scheduled-not-received' -and
            $arm.phase -ceq 'VictoryCountdown' -and $arm.level -ceq 'N1' -and $arm.ready -and
            $arm.restartPolicy -cin @('RestartsLevel','Ignored') -and $arm.restartHold -gt 0 -and $arm.deltaTime -gt 0 -and
            $arm.holdTicks -gt 1 -and $arm.holdTicks -le [Math]::Ceiling($arm.restartHold/$arm.deltaTime)+1 -and
            $arm.holdTicks -ge [Math]::Ceiling($arm.restartHold/$arm.deltaTime)-1 -and
            $arm.pressTick -gt $arm.tick+1) 'Q3 plan inválido o armado tarde'
        if ($null -eq $policy) { $policy=$arm.restartPolicy }
        Require ($policy -ceq $arm.restartPolicy) 'Q3 cambió la política entre pasadas'
        $offset=if ($trial -eq 'early') { -$Pass.marginTicks } elseif ($trial -eq 'late') { $Pass.marginTicks } else { 0 }
        Require ($arm.pressTick -eq $arm.deadlineTick+$offset) 'Q3 primera pulsación no corresponde al lado de frontera'
        foreach ($peer in @($h,$c)) {
            $countdown=@($peer.qa | Where-Object { $_.eventName -ceq 'campaign_snapshot' -and $_.phase -ceq 'VictoryCountdown' })
            Require ($countdown.Count -eq 1 -and $countdown[0].deadlineTick -eq $arm.deadlineTick -and
                $countdown[0].restartPolicy -ceq $policy -and
                $countdown[0].canRestart -eq ($policy -ceq 'RestartsLevel')) 'Q3 vencimiento/política de los peers no coincide'
        }
        $inputs=@($actor.qa | Where-Object eventName -ceq 'q3_input')
        # La carga puede suspender el muestreo local del cliente (build w: D+8 -> D+10).
        # Solo late admite ese hueco acotado; la frontera sigue usando requestTick del host.
        $sampleTolerance=if ($actorRole -ceq 'Client' -and $trial -ceq 'late') { $Pass.marginTicks } else { 0 }
        Require ($inputs.Count -ge 2 -and $inputs[0].detail -ceq 'released' -and $inputs[1].detail -ceq 'held' -and
            $inputs[0].qaIndex -gt $arm.qaIndex -and $inputs[1].qaIndex -gt $inputs[0].qaIndex -and
            $inputs[0].inputTick -lt $arm.pressTick -and $inputs[1].inputTick -ge $arm.pressTick -and
            $inputs[1].inputTick -le $arm.pressTick+$sampleTolerance -and
            (($trial -ne 'late' -and $inputs[1].phase -ceq 'VictoryCountdown') -or
                ($trial -eq 'late' -and $inputs[1].phase -cin @('VictoryCountdown','Loading','Playing')))) 'Q3 input no empezó en tick programado'
        if ($inputs[1].inputTick -ne $arm.pressTick) {
            Require (@($actor.qa | Where-Object { $_.eventName -ceq 'scene_done' -and
                $_.qaIndex -lt $inputs[1].qaIndex -and
                [Math]::Abs($_.tick-$arm.pressTick) -le $sampleTolerance }).Count -eq 1) 'Q3 retraso local sin carga próxima al tick programado'
        }
        $decisions=@($h.qa | Where-Object eventName -ceq 'q3_decision')
        $requests=@($h.qa | Where-Object eventName -ceq 'q3_request')
        $loads=@($h.campaign | Where-Object eventName -ceq 'load')
        $arrivals=@($actor.qa | Where-Object eventName -ceq 'q3_arrival')
        $checks=@($actor.qa | Where-Object { $_.eventName -cin @('q3_held_checked','q3_postdeadline_checked') })
        $done=@($actor.qa | Where-Object eventName -ceq 'q3_done')
        $expectedLoads=2
        Require ($decisions.Count -eq $expectedLoads -and $loads.Count -eq $expectedLoads -and
            @($c.campaign | Where-Object eventName -ceq 'load').Count -eq 0 -and
            @($c.qa | Where-Object { $_.eventName -cin @('q3_request','q3_decision') }).Count -eq 0) 'Q3 decisiones/cargas ausentes, duplicadas o de cliente'
        Require ($arrivals.Count -eq 1 -and $checks.Count -eq 1 -and $done.Count -eq 1) 'Q3 sin llegada/comprobación/final únicos'
        $d=$decisions[0]; $arrival=$arrivals[0]; $check=$checks[0]
        $initialRequests=@($requests | Where-Object epoch -eq $arm.epoch)
        Require ($initialRequests.Count -le 1) 'Q3 varias peticiones iniciales'
        $r=if ($initialRequests.Count) { $initialRequests[0] } else { $null }
        $before=$null -ne $r -and $r.phase -ceq 'VictoryCountdown' -and $r.requestTick -le $arm.deadlineTick
        if ($null -ne $r) {
            Require ($r.requestTick -ge $arm.pressTick) 'Q3 petición anterior a la primera pulsación programada'
            if ($actorRole -ceq 'Host' -and $trial -ne 'late') {
                Require ($r.requestTick -eq $arm.pressTick) 'Q3 host no pidió reinicio en el primer flanco (D-028)'
            }
            Require ($r.detail -ceq 'NetLife.RestartMission;before-RequestRestart' -and
                $r.requestTick -eq $r.tick -and $r.requester -eq $arm.player -and
                (($before -and $r.qaIndex -lt $d.qaIndex) -or
                    ($r.phase -ceq 'Loading' -and $r.requestTick -ge $arm.deadlineTick -and $r.qaIndex -gt $d.qaIndex))) 'Q3 no acredita primera pulsación/petición del rol y su orden respecto a decisión'
        }
        $target=if ($before -and $policy -ceq 'RestartsLevel') { 'N1' } else { 'N2' }
        Require ($d.detail -ceq 'CampaignFlow.SnapshotChanged;inside-Step' -and $d.phase -ceq 'Loading' -and
            !$d.canRestart -and $d.target -ceq $target -and $d.decisionTick -eq $d.tick -and
            $loads[0].target -ceq $target -and $d.operation -eq $arm.operation+1 -and
            $arrival.level -ceq $target -and $arrival.epoch -eq $arm.epoch+1 -and
            $arrival.operation -eq $d.operation -and $arrival.phase -ceq 'Playing' -and $arrival.ready) 'Q3 decisión no coincide con CampaignFlow'
        if ($target -ceq 'N1') {
            Require ($d.decisionTick -eq $r.requestTick -and $d.requestTick -eq $r.requestTick) 'Q3 R válida no ganó en el mismo tick'
        } else {
            Require ($d.decisionTick -eq $arm.deadlineTick -and
                $d.requestTick -eq $(if ($before) {$r.requestTick} else {-1})) 'Q3 avance fuera del tick de vencimiento/petición registrada'
        }
        if ($trial -eq 'early') {
            Require ($before -and $r.requestTick -lt $arm.deadlineTick -and
                $arm.deadlineTick-$r.requestTick -le $Pass.marginTicks+1) 'SIN EVIDENCIA: Q3 lado anterior no alcanzado cerca del vencimiento; ajustar margen'
        } elseif ($trial -eq 'late') {
            Require (!$before -and $target -ceq 'N2') 'SIN EVIDENCIA: Q3 lado posterior no alcanzado'
        }
        $destinationPress=$arm.pressTick -ge $arrival.tick
        Require ($check.epoch -eq $arrival.epoch -and $check.operation -eq $arrival.operation -and
            $check.level -ceq $arrival.level -and $check.ready -and $check.phase -ceq 'Playing') 'Q3 comprobación fuera de la primera llegada'
        if ($destinationPress) {
            Require ($trial -ceq 'late' -and $target -ceq 'N2' -and $initialRequests.Count -eq 0 -and
                $check.eventName -ceq 'q3_postdeadline_checked' -and
                $check.detail -ceq 'destination-press-released-before-checkpoint' -and
                $arm.checkpointTicks -ge 2 -and $arrival.releaseTick -gt $arm.pressTick -and
                $arrival.releaseTick-$arm.pressTick -lt $arm.checkpointTicks -and
                $inputs.Count -ge 4 -and $inputs[2].detail -ceq 'released' -and
                $inputs[2].inputTick -ge $arrival.releaseTick -and
                $inputs[2].inputTick-$inputs[1].inputTick -gt 0 -and
                $inputs[2].inputTick-$inputs[1].inputTick -lt $arm.checkpointTicks -and
                $inputs[2].qaIndex -lt $check.qaIndex) 'Q3 pulsación nueva en destino no se soltó antes de CheckpointHold'
        } else {
            Require ($check.eventName -ceq 'q3_held_checked' -and
                $check.detail -ceq 'held-through-load-no-second-restart' -and
                $check.tick-$arrival.tick -gt $arm.holdTicks+$Pass.marginTicks) 'Q3 no observó R arrastrada más de un umbral en destino'
        }
        foreach ($peer in @($h,$c)) {
            $initial=Ready-State $peer 'N1' 2
            Check-Identity $initial $peer.final
            foreach ($load in @($peer.campaign | Where-Object eventName -ceq 'load')) { Check-Identity $initial $load }
            Require ($peer.final.ready -and $peer.final.phase -ceq 'Playing' -and $peer.final.level -ceq $target -and
                $peer.final.epoch -eq $arm.epoch+$expectedLoads -and $peer.final.avatars -eq 2 -and
                $peer.final.avatarObjects -eq 2 -and $peer.final.missions -eq 1 -and $peer.final.worlds -eq 1 -and
                $peer.final.campaigns -eq 1 -and !$peer.final.first -and !$peer.final.second -and !$peer.final.completed) 'Q3 destino final no está limpio/listo'
            $callbacks=@($peer.qa | Where-Object { $_.eventName -cin @('scene_start','scene_done') -and $_.transitioning })
            Require ($callbacks.Count -eq 2*$expectedLoads) 'Q3 callbacks de carga ausentes/duplicados'
            for ($i=0; $i -lt $callbacks.Count; $i+=2) {
                Require ($callbacks[$i].eventName -ceq 'scene_start' -and $callbacks[$i].loadingActive -and
                    $callbacks[$i+1].eventName -ceq 'scene_done' -and !$callbacks[$i+1].loadingActive) 'Q3 carga sin ventana cerrada'
            }
            if ($target -eq 'N2') {
                $saves=@($peer.campaign | Where-Object { $_.eventName -ceq 'save' -and $_.level -ceq 'N2' })
                Require ($saves.Count -eq $expectedLoads -and $peer.final.progress -cmatch '^1\|[^|]+\|N2$') 'Q3 guardado N2 ausente/duplicado'
                for ($i=0; $i -lt $saves.Count; ++$i) {
                    Check-Identity $initial $saves[$i]
                    Require ($saves[$i].epoch -eq $arm.epoch+1+$i -and $saves[$i].operation -eq $arm.operation+1+$i -and
                        $saves[$i].ready -and $saves[$i].saved -and $saves[$i].highest -ceq 'N2' -and
                        $saves[$i].readback -cmatch '^1\|[^|]+\|N2$') 'Q3 guardado sin llegada confirmada'
                }
            }
        }
        Match-Peers $h.final $c.final
        $fresh=@($actor.qa | Where-Object eventName -ceq 'q3_fresh_armed')
        Require ($fresh.Count -eq 1 -and $fresh[0].qaIndex -ge $check.qaIndex -and $inputs.Count -ge 4 -and
            $inputs[2].detail -ceq 'released' -and ($destinationPress -or $inputs[2].inputTick -ge $check.tick) -and
            $inputs[3].detail -ceq 'held' -and $inputs[3].inputTick-$inputs[2].inputTick -ge 2) 'Q3 no soltó/pulsó después de mantener R'
        $freshRequests=@($requests | Where-Object epoch -eq $arrival.epoch)
        Require ($freshRequests.Count -eq 1 -and $requests.Count -eq $initialRequests.Count+1 -and
            $freshRequests[0].requester -eq $arm.player -and $freshRequests[0].phase -ceq 'Playing' -and
            $freshRequests[0].requestTick -ge $inputs[3].inputTick+$arm.holdTicks-1 -and
            $decisions[1].decisionTick -eq $freshRequests[0].requestTick -and
            $decisions[1].target -ceq $target -and $loads[1].target -ceq $target) 'Q3 R arrastrada reinició o nueva pulsación no reinició'
        # El arrastre exige R continua; el pulso nuevo exige exactamente una liberación previa.
        Require (@($inputs | Where-Object { $_.detail -ceq 'released' -and
            $_.qaIndex -gt $inputs[1].qaIndex -and $_.qaIndex -lt $check.qaIndex }).Count -eq $(if ($destinationPress) {1} else {0})) 'Q3 liberaciones inesperadas durante carga/destino'
        $observed+=,[pscustomobject]@{ trial=$trial; deadline=$arm.deadlineTick; scheduledPress=$arm.pressTick;
            sampledPress=$inputs[1].inputTick; destinationPress=$destinationPress;
            received=$(if ($null -ne $r) {$r.requestTick} else {$null}); decision=$d.decisionTick; target=$target;
            receivedOffset=$(if ($null -ne $r) {$r.requestTick-$arm.deadlineTick} else {$null}) }
    }
    $edge=$observed | Where-Object trial -eq 'edge'
    $late=$observed | Where-Object trial -eq 'late'
    [pscustomobject]@{ case=$Pass.name; result='PASA'; policy=$policy; trials=$observed;
        frontier=$(if ($null -ne $edge.received -and $edge.received -eq $edge.deadline) {'Exacta: petición válida en vencimiento'}
            elseif ($null -ne $late.received) {'Acotada: peticiones válidas antes y después; Loading conserva N2'}
            else {'Acotada: petición válida antes y pulsación muestreada después; retirada/bloqueo de época impide petición N1'});
        scope='D-028 tras victoria; dos procesos; arrastre o pulso nuevo corto según llegada; pendiente Unity/dos equipos' }
}

function Validate-Case($Pass) {
    Require ($Pass.name -cin $knownCases -and $Pass.cycles -ge 1 -and $Pass.cycles -le 100) 'Caso/ciclos inválidos en manifiesto'
    Require (!$Pass.failure) "Lanzamiento: $($Pass.failure)"
    Require ($Pass.hostKey -cne $Pass.clientKey) 'Claves QA compartidas'
    foreach ($key in @($Pass.hostKey,$Pass.clientKey)) {
        Require ($key.Length -le 160 -and $key -cmatch '^fracture\.qa\.campaign\.[A-Za-z0-9._-]+$') 'Clave fuera del espacio QA'
    }
    if ($Pass.name -like 'Q3-*') { return Validate-Q3 $Pass }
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
        'Q1' { Validate-Q1 $h $c }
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
    Require ($Case -eq 'Q1' -or ![string]::IsNullOrWhiteSpace($Build)) 'Build es obligatorio para Q3/Q4/Q5/Q6'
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
    $selected=@(Select-CampaignCases $Case (![string]::IsNullOrWhiteSpace($NoN2Build)) $IncludeQ3.IsPresent)
    $passes=@(foreach ($name in $selected) {
        [pscustomobject]@{ name=$name; room=$(if ($name -like 'Q3-*') {"q3-$($runId.Substring(0,12))-$($name.Substring(3,1))"} else {"q456-$($runId.Substring(0,12))-$name"});
            hostKey="fracture.qa.campaign.q456.$runId.$name.Host";
            clientKey="fracture.qa.campaign.q456.$runId.$name.Client"; cycles=$Cycles; marginTicks=$Q3MarginTicks; launches=@(); failure=$null }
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
    notAutomated=@(if ('Q1' -cnotin @($manifest.passes.name)) { 'Q1: omitido; requiere NoN2Build compatible en ambos procesos' }
        if ('Q3-Host' -cnotin @($manifest.passes.name) -or 'Q3-Client' -cnotin @($manifest.passes.name)) {
            'Q3: omitido total/parcialmente; usar -Case Q3-Host/Q3-Client o -IncludeQ3' }
        'Q3: checkpoint individual y R común antes de victoria siguen manuales; política alternativa requiere otra build compatible') } |
    ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $out 'q456-result.json') -Encoding UTF8
$results | Format-Table -AutoSize
if (!$ok) { throw "Q456 FALLA; revisar $out/q456-result.json y logs" }
Write-Output "Q456 PASA. Evidencia: $out (En revisión; no sustituye QA en Unity/dos equipos)"
