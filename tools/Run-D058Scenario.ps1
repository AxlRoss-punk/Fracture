<# Motor reutilizable B8b/B8e. Guiado por defecto; Auto solo para recorridos conducidos completos.
   Q3 programa exclusivamente R por ticks. FPS usa carga natural medida, sin energía infinita.
   Los wrappers Run-D058*.ps1 fijan la matriz; ValidateOnly nunca inicia procesos. #>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string[]]$Scenario,
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateSet('Both','Host','Client')][string]$Operator='Both',
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@('N1'),
    [ValidateRange(1,3)][int]$Repetitions=1,
    [ValidateRange(10,120)][int]$Warmup=30,
    [ValidateRange(60,3600)][int]$TimeoutSeconds=900,
    [ValidateSet('Both','VictoryCountdown','Loading')][string]$Cut='Both',
    [switch]$Auto,
    [switch]$ValidateOnly
)
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
foreach ($helper in 'CampaignQa.Common.ps1','D058Qa.Common.ps1','D058Qa.Closure.ps1') {
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $helper))))
}
Import-D058ClosureContract $repo
$out=Resolve-QaOutput $repo $OutputDirectory
$manifestPath=Join-Path $out 'd058-closure-run.json'
if ($ValidateOnly) {
    $manifest=Get-Content -LiteralPath $manifestPath -Encoding UTF8 -Raw | ConvertFrom-Json
    Require (@($manifest.cases | Where-Object { $_.scenario -cnotin $Scenario }).Count -eq 0) 'La evidencia no pertenece a este runner'
    if ($Auto) { Require ($manifest.provenance -ceq 'auto-script') 'ValidateOnly -Auto requiere evidencia auto-script' }
} else {
    Require (!(Test-Path -LiteralPath $out)) 'Conservar evidencia: usar una carpeta nueva'
    Require (@($Scenario | Where-Object { $_ -cnotin [Fracture.Contracts.D058QaClosureContract]::Scenarios }).Count -eq 0) 'Escenario desconocido'
    Require (@($Scenario | Select-Object -Unique).Count -eq $Scenario.Count) 'Escenarios duplicados'
    if ($Auto) {
        foreach ($s in $Scenario) { Require ([Fracture.Contracts.D058QaClosureContract]::CanAuto($s)) ([Fracture.Contracts.D058QaClosureContract]::AutoUnavailableReason($s)) }
        if (@($Scenario | Where-Object {$_ -in @('Q6a','Q4b')}).Count) {
            foreach ($s in $Scenario) { foreach ($level in $Levels) {
                $op=if ($Mode -eq '1P') {'Offline'} else {$Operator}
                Require ([Fracture.Contracts.D058QaClosureContract]::CanAuto($s,$level,$op)) ([Fracture.Contracts.D058QaClosureContract]::AutoUnavailableReason($s,$level,$op))
            }}
        }
    }
    if (@($Scenario | Where-Object { $_ -in @('Q2','Q3early','Q3edge','Q3late','Q5a','Q6b','T1') }).Count) {
        Require (($Levels -join ',') -ceq 'N1') 'Este recorrido debe comenzar en N1 sin semilla'
    }
    Require (!($Mode -eq '1P' -and @($Scenario | Where-Object { $_ -in @('Q4a','Q4b','Q5b') }).Count)) 'Q4a/Q4b/Q5b requieren dos roles de red; 1P no aplica'
    if ($Scenario -contains 'T1Synthetic') { Require (@($Levels | Where-Object { $_ -notin @('N2','N3') }).Count -eq 0) 'Regresión sintética requiere N2/N3' }
    if ($Scenario -contains 'QBeam') {Require ($Auto -and ($Levels -join ',') -ceq 'N1') 'QBeam requiere -Auto y N1'}
    if (@($Scenario | Where-Object { $_ -in @('FPSb','FPSc') }).Count) { Require ($Repetitions -eq 3) 'FPS requiere tres repeticiones por nivel y rol' }
    $buildPath=(Resolve-Path -LiteralPath $Build).Path
    Require ([IO.Path]::GetExtension($buildPath) -eq '.exe') 'Build debe ser ejecutable Windows'
    $null=New-Item -ItemType Directory -Path $out
    $uid=[guid]::NewGuid().ToString('N')
    $provenance=if ($Auto) {'auto-script'} else {'guiado'}
    $manifest=[ordered]@{profile='D058';contract='d058-closure-v1';evidenceKind=$(if ($Auto) {'player-auto-script'} else {'player-guided'});provenance=$provenance;build=$buildPath;
        sha256=(Get-FileHash -LiteralPath $buildPath).Hash;contractSha256=(Get-FileHash (Join-Path $repo 'Assets/01_Scripts/Contracts/D058QaClosureContract.cs')).Hash;
        region='sa';warmup=$Warmup;caseTimeoutSeconds=$TimeoutSeconds;utc=[DateTime]::UtcNow.ToString('o');cases=@();
        request=[ordered]@{scenarios=$Scenario;mode=$Mode;operator=$Operator;levels=$Levels;repetitions=$Repetitions;cut=$Cut;auto=[bool]$Auto};
        scope='Procedencia declarada por caso y Player. Una máquina, máximo dos procesos; no certifica dos equipos. T1Synthetic solo acredita acción/efecto sintéticos. B8h-fix1: Q6a/Q4b solo guiados hasta acreditar rutas de cápsula y captura real en N2. FPS carga natural medida.'}
    function Persist { $manifest | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath $manifestPath -Encoding UTF8 }
    function Stop-Owned {
        foreach ($entry in @($script:live.Values)) {
            try {if (!$entry.process.HasExited) { $entry.process.Kill();$null=$entry.process.WaitForExit(10000) }}
            catch [InvalidOperationException] {} # El watchdog puede haberlo cerrado entre HasExited y Kill.
            finally {if ($entry.cursor.reader) {$entry.cursor.reader.Dispose()}}
        }
        $script:live=@{}
    }
    function Start-Peer([string]$Role,[string]$Action,[string]$Stage='initial',[string]$Purpose='scenario',[string]$Seed='N1') {
        if ([DateTime]::UtcNow -ge $script:caseDeadline) {throw 'Timeout global del caso D058 antes del lanzamiento'}
        $key=$script:keys[$Role]
        $room=$case.room+'-'+$Stage
        $logTag=if ($Purpose -eq 'scenario') {$Stage} else {$Purpose}
        $logName="$($case.name)/$logTag-$($Role.ToLowerInvariant()).log"
        $log=Join-Path $out $logName
        $control=Join-Path $script:dir ($logTag+'-'+$Role.ToLowerInvariant()+'.control')
        $arguments=@('-fracture-qa-profile','D058','-fracture-qa-campaign',$Action,$room,'-fracture-qa-progress-key',$key,
            '-fracture-qa-d058-scenario',$case.scenario,'-fracture-qa-d058-control',$control,'-fracture-qa-d058-operator',$case.operator,
            '-logFile',$log,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720')
        if ($Role -eq 'Offline') {$arguments+='-fracture-qa-offline'} else {$arguments+=@('-fracture-region','sa')}
        if ($Seed -ne 'N1' -and $Role -ne 'Client') {$arguments+=@('-fracture-qa-seed-level',$Seed)}
        if ($case.scenario -eq 'Q5a') {$arguments+=@('-fracture-qa-d058-cut',$case.cut)}
        if ($Auto) {$arguments+='-fracture-qa-d058-auto'}
        if ($Auto -and $case.scenario -in @('Q6a','Q4b')) { $arguments+=@('-fracture-qa-d058-auto-avatars',$(if ($case.mode -eq '1P') {'1'} else {'2'})) }
        # QBeam necesita un framebuffer visible del operador para ScreenCapture (oculto no renderiza).
        $Visible=(!$Auto -and ($case.scenario -notin @('FPSb','FPSc') -or $Role -eq $case.operator)) -or ($case.scenario -eq 'QBeam' -and $Role -eq $case.operator)
        $p=Launch $arguments
        $entry=[pscustomobject]@{process=$p;log=$log;control=$control;id=0;role=$Role;cursor=(New-D058LogCursor $log)}
        $script:live[$Role]=$entry
        $script:owned+=(''+$p.Id+'|'+$p.StartTime.ToUniversalTime().Ticks)
        $next=$script:registry+'.next'
        [IO.File]::WriteAllLines($next,[string[]]$script:owned)
        [IO.File]::Replace($next,$script:registry,[NullString]::Value)
        $case.launches+=,[pscustomobject]@{role=$Role;purpose=$Purpose;key=$key;room=$room;log=$logName;pid=$p.Id;arguments=$arguments}
        Persist
        if ($Auto) {
            Wait-Step { Update-D058LogCursor $entry.cursor $script:caseDeadline; $entry.cursor.autoReady } 'build con Auto B8e' 30
            if ($case.scenario -eq 'QBeam') {Wait-Step { Update-D058LogCursor $entry.cursor $script:caseDeadline; $entry.cursor.qbeamReady } 'build con QBeam v1' 30}
            if ($case.scenario -in @('Q6a','Q4b')) {Wait-Step { Update-D058LogCursor $entry.cursor $script:caseDeadline; $entry.cursor.b8hReady } 'build con Auto B8h' 30}
            if ($case.scenario -eq 'Q6a' -and $Stage -eq 'resume') {Send $Role 'watch-resumed'}
        }
        return $entry
    }
    function Rows([string]$Role) {
        $cursor=$script:live[$Role].cursor;Update-D058LogCursor $cursor $script:caseDeadline
        $cursor.rows.ToArray()
    }
    function Label-Count([string]$Role,[string]$Label) {
        $cursor=$script:live[$Role].cursor;Update-D058LogCursor $cursor $script:caseDeadline
        [int]$cursor.labels[$Label]
    }
    function Last([string]$Role) {
        $cursor=$script:live[$Role].cursor;Update-D058LogCursor $cursor $script:caseDeadline
        if ($cursor.rows.Count) {$cursor.rows[$cursor.rows.Count-1]}
    }
    function Wait-Step([scriptblock]$Condition,[string]$Message,[int]$Seconds=$TimeoutSeconds) {
        Wait-D058Condition $Condition @($script:live.Values | ForEach-Object process) ([DateTime]::UtcNow.AddSeconds($Seconds)) $script:caseDeadline $Message
    }
    function Send([string]$Role,[string]$Label) {
        $previous=Label-Count $Role $Label
        $entry=$script:live[$Role];$entry.id++
        $next=$entry.control+'.next'
        [IO.File]::WriteAllText($next,"$($entry.id) $Label",[Text.UTF8Encoding]::new($false))
        if (Test-Path -LiteralPath $entry.control) { [IO.File]::Replace($next,$entry.control,[NullString]::Value) }
        else {[IO.File]::Move($next,$entry.control)}
        Wait-Step { (Label-Count $Role $Label) -gt $previous } "marca nueva $Role/$Label" 15
    }
    function Mark([string]$Label,[string[]]$Roles=@($script:live.Keys)) {
        foreach ($r in $Roles) {Send $r $Label}
    }
    function Ready([string[]]$Roles=@($script:live.Keys),[int]$Count=0) {
        Wait-Step {
            @($Roles | Where-Object { $s=Last $_; !$s -or !$s.ready -or ($Count -gt 0 -and $s.avatars -ne $Count) }).Count -eq 0
        } 'perfil, autoridades y composición preparados' 90
    }
    function Guide([string]$Label,[string]$Instruction,[string[]]$Roles=@($script:live.Keys)) {
        Require (!$Auto) "Auto alcanzó un paso guiado: $Label"
        Write-Host "[$($case.name)] $Label : $Instruction"
        $null=Read-Host 'Juega y después pulsa Enter aquí para capturar (no aprueba la prueba)'
        Mark $Label $Roles
    }
    function Auto-Save([string]$Role,[string]$Label,[string[]]$Roles=@($script:live.Keys)) {
        $before=(Last $Role).saveRevision
        Send $Role 'auto-save'
        Wait-Step { (Label-Count $Role 'auto-done') -eq 1 } 'E real y confirmación durable' 45
        Wait-Step { @($Roles | Where-Object { $s=Last $_; !$s.ready -or !$s.writeSucceeded -or $s.pendingWrites -or $s.saveRevision -le $before }).Count -eq 0 } 'réplica de guardado confirmada'
        Mark $Label $Roles
    }
    function Auto-Action([string]$Role,[string]$Command,[int]$Seconds=135) {
        $done=Label-Count $Role 'auto-done'
        Send $Role $Command
        Wait-Step { (Label-Count $Role 'auto-done') -eq $done+1 } "efecto nuevo de $Role/$Command" $Seconds
    }
    function Beam-Action([string]$Role,[string]$Command) {
        $beamPulseBefore=(Last $Role).beam[0].pulse
        $beamReceipt=$Command+'-done'
        $beamReceiptBefore=Label-Count $Role $beamReceipt
        $beamDeadline=[DateTime]::UtcNow.AddSeconds(30)
        Send $Role $Command
        # Espera aislada de las variables dinámicas de Wait-Step/Wait-D058Condition ($done).
        while ($true) {
            $beamReceiptCount=Label-Count $Role $beamReceipt
            $beamLatest=Last $Role
            $beamState=$beamLatest.beam[0]
            if ($beamReceiptCount -gt $beamReceiptBefore) {
                Require ($beamState.pulse -eq $beamPulseBefore+2) "QBeam FALLA: $Command confirmó sin dos pulsos reales"
                return
            }
            if ([DateTime]::UtcNow -ge $beamDeadline -or [DateTime]::UtcNow -ge $script:caseDeadline) {
                throw "QBeam FALLA: $Command pendiente sin confirmación; pulsos=$($beamState.pulse-$beamPulseBefore)/2; state=$($beamState.state); targeted=$($beamState.targeted); visible=$($beamState.visible); phase=$($beamState.phase); active=$($beamState.active); distance=$($beamState.distance)"
            }
            foreach ($beamPeer in $script:live.Values) {
                Require (!$beamPeer.process.HasExited) "QBeam FALLA: Player $($beamPeer.role) terminó con $Command pendiente"
            }
            Start-Sleep -Milliseconds 100
        }
    }
    function Auto-PrepareS1 {
        Auto-Action $authority 'auto-part'
        $before=@{};foreach ($r in $script:live.Keys) {$before[$r]=Last $r}
        Auto-Action $authority 'auto-push' 45
        Wait-Step {
            $after=@{};foreach ($r in $script:live.Keys) {$after[$r]=Last $r}
            Test-D058SyntheticEffect $before $after $authority $authority
        } 'gasto personal y movimiento replicados de preparación' 45
        $revision=(Last $authority).saveRevision
        Auto-Action $authority 'auto-save-s1'
        Wait-Step { @($script:live.Keys | Where-Object {
            $s=Last $_; !$s.ready -or !$s.writeSucceeded -or $s.pendingWrites -or $s.station%10 -ne 1 -or $s.saveRevision -le $revision
        }).Count -eq 0 } 'guardado S1 replicado' 45
        Mark 'saved'
    }
    function Clean-Menu([string]$Role) {
        $s=Last $Role
        return $s -and $s.menu -and $s.runners -eq 0 -and $s.avatars -eq 0 -and $s.offline -eq 0 -and !$s.pendingWrites
    }
    function Stable-Play {
        foreach ($r in @($script:live.Keys)) {
            Wait-Step {
                $rows=@(Rows $r)
                $rows.Count -ge 2 -and $rows[-1].ready -and $rows[-2].ready -and $rows[-1].run -eq $rows[-2].run -and
                    $rows[-1].census -ceq $rows[-2].census -and $rows[-1].subscriptions -ceq $rows[-2].subscriptions
            } "censo jugable estable $r" 30
        }
    }
    function Observe([string]$Label,[string]$Instruction) {
        foreach ($r in @($script:live.Keys)) {Send $r ('watch-'+$Label)}
        Write-Host "[$($case.name)] $Label : $Instruction (captura automática; mantén el foco del juego)"
        Wait-Step { @($script:live.Keys | Where-Object { (Label-Count $_ $Label) -ne 1 }).Count -eq 0 } $Label
    }
    function Start-Composition([string]$Action='new',[string]$Stage='initial',[string]$Seed='N1',[switch]$HostOnly) {
        $authority=if ($case.mode -eq '1P') {'Offline'} else {'Host'}
        $null=Start-Peer $authority $Action $Stage 'scenario' $Seed;Ready @($authority) 1
        if ($case.mode -eq '2P' -and !$HostOnly) {$null=Start-Peer 'Client' 'join' $Stage;Ready @('Host','Client') 2}
    }
    $modes=if ($Mode -eq 'All') {@('1P','2P')} else {@($Mode)}
    foreach ($scenarioName in $Scenario) { foreach ($modeName in $modes) {
        if ($modeName -eq '1P' -and $scenarioName -in @('Q4a','Q4b','Q5b')) {continue}
        $operators=if ($modeName -eq '1P') {@('Offline')} elseif ($scenarioName -eq 'Q4a') {@('Host')}
            elseif ($Operator -eq 'Both') {@('Host','Client')} else {@($Operator)}
        foreach ($actor in $operators) { foreach ($level in $Levels) { foreach ($rep in 1..$Repetitions) {
            $cuts=if ($scenarioName -eq 'Q5a' -and $Cut -eq 'Both') {@('VictoryCountdown','Loading')} elseif ($scenarioName -eq 'Q5a') {@($Cut)} else {@('none')}
            foreach ($cutAt in $cuts) {
                $name="$scenarioName-$modeName-$actor-$level-r$rep-$cutAt"
                $case=[pscustomobject]@{name=$name;scenario=$scenarioName;mode=$modeName;operator=$actor;level=$level;repetition=$rep;cut=$cutAt;provenance=$provenance;
                    room="b8b-$($uid.Substring(0,10))-$($manifest.cases.Count)";launches=@();failure=$null;endUtcTicks=0L}
                $manifest.cases+=,$case;$script:dir=Join-Path $out $name;$null=New-Item -ItemType Directory -Path $script:dir
                $script:keys=@{Offline="fracture.qa.campaign.D058.B8b.$uid.$($manifest.cases.Count).Offline";
                    Host="fracture.qa.campaign.D058.B8b.$uid.$($manifest.cases.Count).Host";Client="fracture.qa.campaign.D058.B8b.$uid.$($manifest.cases.Count).Client"}
                $script:live=@{};$script:owned=@();$script:caseDeadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
                $script:registry=Join-Path $script:dir 'owned-processes.txt'
                $timeoutSignal=Join-Path $script:dir 'case-timeout.txt'
                [IO.File]::WriteAllText($script:registry,'')
                $watchdog=$null;$authority=if ($modeName -eq '1P') {'Offline'} else {'Host'}
                try {
                    $watchdog=Start-D058CaseWatchdog $script:registry $timeoutSignal $script:caseDeadline
                    if ($scenarioName -eq 'Q5b') {
                        # Guardado previo del cliente en su propio espacio QA, mediante estación real.
                        $script:keys.Offline=$script:keys.Client
                        $null=Start-Peer 'Offline' 'new' 'seed' 'clientSeed';Ready @('Offline') 1
                        if ($Auto) { Auto-Save 'Offline' 'saved' @('Offline') }
                        else { Guide 'saved' 'En 1P activa N1_S0 con E 1 s y espera Guardado.' @('Offline') }
                        Wait-Step { (Last 'Offline').durableRevision -gt 0 } 'guardado local del futuro cliente'
                        Stop-Owned
                    }
                    $startAction=if ($level -eq 'N1') {'new'} else {'continue'}
                    Start-Composition $startAction 'initial' $level -HostOnly:($scenarioName -in @('Q4a','Q4b'))
                    $startLabel=if ($scenarioName -eq 'Q6b') {'play1'} else {'start'}
                    if ($Auto -and $scenarioName -eq 'Q6b') {Stable-Play}
                    Mark $startLabel
                    switch -Regex ($scenarioName) {
                        '^(Q2|Q3early|Q3edge|Q3late|Q5a|T1)$' {
                            Guide 'boss' 'Operador designado: N1 desde cero; disparo inicial 0, trampa E, neutraliza al jefe y verifica Empuje/Gravedad. Sin teletransporte.'
                        }
                    }
                    switch ($scenarioName) {
                        'QBeam' {
                            Wait-Step {
                                $s=Last $authority;$b=$s.beam[0]
                                $b -and !$b.grace -and $s.simulationTime -gt $b.cooldown+1 -and $s.simulationTime -gt $b.invulnerableUntil
                            } 'gracia y recarga inicial reales' 30
                            # Probar el umbral antes de que dos recargas arrastren al jefe hasta la sala inicial.
                            # auto-beam-safe no es acción con recibo: solo coloca; la siguiente orden (auto-beam-first)
                            # sale tras la ventana completa, y Beam-Action espera su propio recibo antes de seguir.
                            Send $authority 'auto-beam-safe'
                            Wait-Step {
                                @($script:live.Keys | Where-Object {
                                    $s=Last $_;$b=$s.beam[0]
                                    !$b.safe -or $b.state -ne 'Chase' -or !$b.visible -or $b.distance -gt 10 -or $b.distance -lt 1.5
                                }).Count -eq 0 -and (Last $authority).beam[0].targeted
                            } 'réplica de pose segura elegible con visión y alcance (el Player reintenta 25 s mientras el jefe patrulla)' 30
                            Mark 'beam-safe-start';$safeTime=(Last $authority).simulationTime
                            Wait-Step { $s=Last $authority;$s.simulationTime-$safeTime -ge $s.beam[0].cooldown+$s.beam[0].warning+.3 } 'zona segura sin aviso durante recarga y aviso completos' 20
                            Mark 'beam-safe-end'
                            Beam-Action $authority 'auto-beam-first'
                            Send $actor 'auto-beam-shield'
                            Wait-Step {
                                $s=Last $authority;$b=$s.beam[0]
                                $b.active -and $b.state -eq 'Chase' -and $b.targeted -and $b.visible -and !$b.safe -and $b.distance -le 10
                            } 'Q aceptada, Chase y operador seguido con visión antes de segunda ráfaga' 15
                            Beam-Action $authority 'auto-beam-second'
                            Mark 'end'
                            Wait-Step {
                                @('warning','shield','flash' | Where-Object { !(Test-Path -LiteralPath (Join-Path $script:dir ('qbeam-'+$actor.ToLowerInvariant()+'-'+$_+'.png'))) }).Count -eq 0
                            } 'ScreenCapture guardadas en evidencia' 15
                        }
                        'Q2' {
                            Guide 'savedN1' 'Activa una estación N1 con E y espera Guardado en ambos peers.'
                            Guide 'beforeExit' 'Recoge partes libremente; detente ANTES de salir N1, con el estado que se transportará.'
                            Guide 'arrivedN2' 'Sal de N1 normalmente. Espera N2 Playing en ambos peers SIN activar una estación N2.'
                            Guide 'savedN2' 'Ahora activa N2_S0 con E y espera nueva revisión confirmada.'
                        }
                        {$_ -like 'Q3*'} {
                            Mark 'armed';Mark 'arm'
                            Write-Host 'Completa N1 y su salida. R se pulsa por ticks al vencer el aviso; no pulses R manualmente. Ensayo con claves nuevas y 3 vidas.'
                            $before=(Last $authority).epoch
                            Wait-Step { $s=Last $authority; $s.ready -and $s.lives -eq 2 -and $s.epoch -gt $before } 'una sola recuperación por R'
                            # Esperar la liberación y observar R arrastrada más allá de RestartHold.
                            $until=[DateTime]::UtcNow.AddSeconds(7)
                            while ([DateTime]::UtcNow -lt $until) {Start-Sleep -Milliseconds 250}
                            Mark 'returned'
                        }
                        'Q4a' {
                            foreach ($closed in 'closedVictory','closedLoading','closedRestore','closedGameOver') {
                                Send 'Host' ('watch-'+$closed)
                                Write-Host "Provoca $closed en el host. El script intentará conectar un cliente durante esa fase; no se alarga ningún estado."
                                Wait-Step {
                                    (Label-Count 'Host' $closed) -eq 1
                                } $closed
                                $entry=Start-Peer 'Client' 'join' 'initial' $closed
                                # Nombre de log único por intento, conservado antes del siguiente arranque.
                                Wait-Step { $s=Last 'Client'; $s.menu -and $s.notice -match 'rechaz|cerrada|admite|GameClosed' } 'rechazo de entrada sin avatar' 45
                                if (!$entry.process.HasExited) {$entry.process.Kill();$null=$entry.process.WaitForExit(10000)}
                                $script:live.Remove('Client')
                            }
                        }
                        'Q4b' {
                            if ($Auto) {
                                Auto-PrepareS1
                                Auto-Action 'Host' 'auto-defeat'
                                Mark 'restored' @('Host')
                                Send 'Host' 'watch-joined'
                            } else {
                                Guide 'saved' 'Host solo: llega a una estación S1, modifica progreso/partes/energía y GUARDA con E.' @('Host')
                                Guide 'restored' 'Provoca una derrota 1P del host y espera restauración en la S1. No te muevas al reaparecer.' @('Host')
                            }
                            $null=Start-Peer 'Client' 'join';Ready @('Host','Client') 2
                            if ($Auto) {Wait-Step { (Label-Count 'Host' 'joined') -eq 1 -and (Label-Count 'Client' 'joined') -eq 1 } 'poses canónicas de entrada tardía' 30}
                            else {Mark 'joined'}
                        }
                        'Q5a' {
                            Guide 'savedN1' 'Guarda en una estación N1 con E. El destino de Continuar debe seguir siendo esta estación.'
                            Write-Host "Completa N1 y sal. El cierre automático será en $cutAt; después se reabren los mismos espacios QA en una sala nueva."
                            Wait-D058Condition { (Label-Count $authority 'beforeClose') -eq 1 } @() $script:caseDeadline $script:caseDeadline "cierre en $cutAt"
                            Stop-Owned
                            Start-Composition 'continue' 'resume';Mark 'resumed'
                        }
                        'Q5b' {
                            if ($Auto) { Auto-Save 'Host' 'saved' }
                            else { Guide 'saved' 'Host activa una estación y espera confirmación en el cliente.' }
                            Mark 'clientSeed'
                            $hostEntry=$script:live.Host;$hostEntry.process.Kill();$null=$hostEntry.process.WaitForExit(10000);$script:live.Remove('Host')
                            Wait-Step { (Last 'Client').menu -and (Last 'Client').runners -eq 0 } 'cliente vuelve al menú tras salida del host' 90
                            Mark 'clientMenu' @('Client')
                        }
                        'Q6a' {
                            if ($Auto) {
                                Auto-PrepareS1
                                $saved=@{};foreach ($r in $script:live.Keys) {$saved[$r]=Last $r}
                                Auto-Action $authority 'auto-part'
                                $before=@{};foreach ($r in $script:live.Keys) {$before[$r]=Last $r}
                                Auto-Action $authority 'auto-push' 45
                                Wait-Step {
                                    $after=@{};foreach ($r in $script:live.Keys) {$after[$r]=Last $r}
                                    (Test-D058SyntheticEffect $before $after $authority $authority) -and (Test-D058RestoreMutation $saved $after $authority)
                                } 'partes, gasto personal y mundo alterados sin guardar en ambos peers' 45
                                Mark 'mutated'
                            } else {
                                Guide 'saved' 'Usa S1 (preferible N2 con receptor capturado). Ten alguna parte recogida y energía menor de 100; guarda con E.'
                                Guide 'mutated' 'Después de guardar, cambia partes, gasta energía y mueve cajas. NO vuelvas a guardar.'
                            }
                            Stop-Owned;Start-Composition 'continue' 'resume'
                            if ($Auto) {Wait-Step { @($script:live.Keys | Where-Object { (Label-Count $_ 'resumed') -ne 1 }).Count -eq 0 } 'restauración canónica inmediata por Continuar' 30}
                            else {Mark 'resumed'}
                        }
                        'Q6b' {
                            for ($cycle=1;$cycle -le 10;$cycle++) {
                                if ($Auto) {
                                    if ($cycle -gt 1) {
                                        Send $authority 'auto-new';Ready @($authority) 1
                                        if ($modeName -eq '2P') {Send 'Client' 'auto-join';Ready @('Host','Client') 2}
                                        Stable-Play
                                        Mark "play$cycle"
                                    }
                                    # Salida normal del cliente primero; después host, como Q456.
                                    $leaveRoles=if ($modeName -eq '2P') {@('Client','Host')} else {@('Offline')}
                                    foreach ($r in $leaveRoles) {Send $r 'auto-menu';Wait-Step { Clean-Menu $r } "menú limpio $r" 90}
                                    # Destroy diferido y suscripciones se observan tras dos muestras de menú.
                                    foreach ($r in $leaveRoles) {
                                        Wait-Step { $rows=@(Rows $r); $rows.Count -ge 2 -and $rows[-1].menu -and $rows[-2].menu -and $rows[-1].census -ceq $rows[-2].census -and $rows[-1].subscriptions -ceq $rows[-2].subscriptions } "censo estable $r" 30
                                    }
                                    Mark "menu$cycle"
                                    continue
                                }
                                if ($cycle -gt 1) {Guide "play$cycle" "Desde el menú: 1P Nueva campaña; 2P host crea de nuevo la sala $($case.room)-initial y cliente se une. Espera ambos en N1 y guardado sin pendientes."}
                                Guide "menu$cycle" 'Vuelve al menú mediante el flujo normal (salir sesión). Espera desmontaje completo y sin escrituras pendientes en ambos peers.'
                            }
                        }
                        'T1' {
                            Guide 'grenadeReady' 'Recoge DOS partes N1, F prepara la granada antes de instalar el arma (aún no recojas la tercera).'
                            Guide 'grenadeRecovered' 'G lanza; observa explosión/recuperación y vuelve a recoger AMBAS partes en sus bancos nuevos.'
                            Guide 'saved' 'Recoge la tercera parte, verifica arma N1 (la 1003 despierta la emboscada D-062: esperado), gasta energía y guarda en estación con E.'
                            Guide 'defeated' 'Derrota real: 1P salud cero, o ambos derribados simultáneamente en 2P. Espera restauración; exactamente una vida menos.'
                            Guide 'N2boss' 'Avance normal a N2; neutraliza Guardián, recoge 2001/2002/2003 (la 2003 despierta la emboscada D-062: esperado) y resuelve N2-R1.'
                            Guide 'N3boss' 'Avance normal a N3; jefe Z1 concede Viento. Recoge 3001/3002/3003 y resuelve C3.'
                            Guide 'final' 'Resuelve las DOS fases ambientales de NEXUS y la salida. Captura Final con las nueve partes instaladas.'
                        }
                        'T1Synthetic' {
                            if ($Auto) {
                                $beforeEffect=@{};foreach ($r in $script:live.Keys) {$beforeEffect[$r]=Last $r}
                                Send $actor 'auto-push'
                                Wait-Step { (Label-Count $actor 'auto-done') -eq 1 } 'gasto y movimiento reales' 45
                                Wait-Step {
                                    $afterEffect=@{};foreach ($r in $script:live.Keys) {$afterEffect[$r]=Last $r}
                                    Test-D058SyntheticEffect $beforeEffect $afterEffect $actor $authority
                                } 'gasto del mismo jugador actor en actor/autoridad y movimiento nuevo en ambos peers' 45
                                Mark 'regression'
                            } else {Guide 'regression' 'Importación QA declarada (N2/N3): usa una habilidad desbloqueada sobre una caja; verifica gasto aceptado y movimiento efectivo. NO acredita prólogo, búsqueda ni campaña completa ni el resto del antiguo T1.'}
                        }
                        {$_ -in @('FPSb','FPSc')} {
                            Write-Host "FPS carga NATURAL medida. $actor debe conservar el foco durante calentamiento + 60 s. No cambiar a esta consola."
                            if ($_ -eq 'FPSb') {Write-Host 'Resuelve jefe y prepara un circuito de acciones/cápsulas normales. Cada tramo de 10 s necesita gasto confirmado y cuerpos en movimiento.'}
                            else {Write-Host 'Expulsa y recupera cuerpos, usa R corto (soltar entre 1,5 y 4 s). Evita daño letal. Derrotas/estación/game over se miden fuera de esta ventana.'}
                            $null=Read-Host "Prepara la carga; Enter inicia $Warmup s de calentamiento y 60 s de medición. Después enfoca $actor"
                            $until=[DateTime]::UtcNow.AddSeconds($Warmup)
                            while ([DateTime]::UtcNow -lt $until) {Start-Sleep -Milliseconds 250}
                            Mark 'window'
                            Wait-Step { @($script:live.Keys | Where-Object { (Label-Count $_ 'windowEnd') -ne 1 }).Count -eq 0 } 'ventana de 60 s y CSV de frames' 90
                        }
                        'Camouflage' {
                            Guide 'hidden' 'Operador: entra lento en un escondite; espera Camuflado (>=1 s). Compañero permanece fuera.'
                            Observe 'exit' 'Sal del volumen y observa Expuesto/Outside.'
                            Guide 'hiddenAgain' 'Regresa despacio y espera Camuflado.'
                            Observe 'sprint' 'Corre dentro del escondite: el estado debe romperse.'
                            Guide 'hiddenFire' 'Vuelve a estar Camuflado. Selecciona 0 para el disparo inicial.'
                            Observe 'fire' 'Dispara 0: captura Expuesto durante el bloqueo de 1 s.'
                            Guide 'chase' 'Deja que un Centinela inicie persecución sobre el operador.'
                            Guide 'chaseHidden' 'Entra lento al escondite: vuelve a Camuflado con la misma persecución activa.'
                            Guide 'near' 'Camuflado, espera un enemigo en rango de captura, sin gracia y con salud suficiente.'
                            Observe 'caught' 'Espera captura real: salud debe bajar mientras siga camuflado.'
                        }
                    }
                } catch {$case.failure=$_.Exception.Message}
                finally {
                    if ([DateTime]::UtcNow -ge $script:caseDeadline -or (Test-Path -LiteralPath $timeoutSignal)) {
                        $case.failure='Timeout global del caso D058 ('+$TimeoutSeconds+' s); '+$case.failure
                    }
                    $case.endUtcTicks=[DateTime]::UtcNow.Ticks
                    Stop-Owned
                    if ($watchdog) {
                        Stop-Job $watchdog
                        if ($watchdog.State -eq 'Failed') {$case.failure='Watchdog D058 falló; '+$case.failure}
                        Remove-Job $watchdog
                    }
                    Persist
                }
            }
        } } }
    } }
}
$results=@(Test-D058ClosureRun $manifest $out)
$ok=@($results | Where-Object result -cne 'PASA').Count -eq 0
[ordered]@{profile='D058';contract='d058-closure-v1';evidenceKind=$manifest.evidenceKind;provenance=$manifest.provenance;result=$(if ($ok) {'PASA'} else {'SIN EVIDENCIA / FALLA'});cases=$results} |
    ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $out 'd058-closure-result.json') -Encoding UTF8
$results | Format-Table -AutoSize
if (!$ok) {throw "B8b incompleto: $out/d058-closure-result.json"}
Write-Output "B8b: evidencia validada. Revisar alcance y procedencia en $out/d058-closure-result.json"
