# Contrato B8 completo B7.2. No redefine ninguna función del validador D-053.
# Sondeo del cierre: lector persistente, JSON ligero una sola vez y límites de memoria.
# La conversión tipada y el contrato completo siguen ejecutándose al validar la evidencia final.
function New-D058LogCursor([string]$Path) {
    return @{path=$Path;reader=$null;pending='';rows=[Collections.Generic.List[object]]::new();labels=@{};autoReady=$false;b8hReady=$false;qbeamReady=$false;bytes=0L}
}
function Update-D058LogCursor($Cursor,[DateTime]$Deadline) {
    if ([DateTime]::UtcNow -ge $Deadline) {throw 'Timeout global del caso D058'}
    if (!$Cursor.reader) {
        if (!(Test-Path -LiteralPath $Cursor.path)) {return}
        $stream=[IO.FileStream]::new($Cursor.path,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $Cursor.reader=[IO.StreamReader]::new($stream,[Text.Encoding]::UTF8)
    }
    # Falla acotada incluso frente a una build antigua que todavía inunde los logs.
    if ($Cursor.reader.BaseStream.Length -gt 134217728) {throw 'Log D058 supera 128 MiB; posible inundación de snapshots'}
    $buffer=New-Object char[] 16384
    $readThisPoll=0
    do {
        if ([DateTime]::UtcNow -ge $Deadline) {throw 'Timeout global del caso D058'}
        $count=$Cursor.reader.Read($buffer,0,$buffer.Length)
        if ($count -eq 0) {break}
        $readThisPoll+=$count;$Cursor.bytes+=$count
        $text=$Cursor.pending+[string]::new($buffer,0,$count)
        $lines=$text.Split([char]10);$Cursor.pending=$lines[-1]
        for ($i=0;$i -lt $lines.Length-1;$i++) {
            if ([DateTime]::UtcNow -ge $Deadline) {throw 'Timeout global del caso D058'}
            $line=$lines[$i].TrimEnd([char]13)
            if ($line.Length -gt 262144) {throw 'Línea D058 supera 256 KiB'}
            if ($line -match '(?i)\[QA-Campaign-Error\]|\[QA-D058-Closure-Failure\]|Exception|Assertion failed|error CS\d+|^Error:') {
                throw ('Error en Player: '+$line.Substring(0,[Math]::Min(500,$line.Length)))
            }
            if ($line -ceq '[QA-D058-Closure-Auto-Capabilities] b8e-v1') {$Cursor.autoReady=$true}
            if ($line -ceq '[QA-D058-Closure-Auto-Capabilities] b8h-v1') {$Cursor.b8hReady=$true}
            if ($line -ceq '[QA-D058-Closure-Auto-Capabilities] qbeam-v1') {$Cursor.qbeamReady=$true}
            if ($line.StartsWith('[QA-D058-Closure] ')) {
                $row=$line.Substring(18) | ConvertFrom-Json
                $Cursor.rows.Add($row)
                if ($Cursor.rows.Count -gt 2) {$Cursor.rows.RemoveAt(0)}
                $Cursor.labels[$row.label]=1+[int]$Cursor.labels[$row.label]
            }
        }
        if ($Cursor.pending.Length -gt 262144) {throw 'Línea D058 incompleta supera 256 KiB'}
    } while ($readThisPoll -lt 4194304)
}
function Test-D058SyntheticEffect($Before,$After,[string]$Actor,[string]$Authority) {
    if (!$Before -or !$After -or !$Before.ContainsKey($Actor) -or !$Before.ContainsKey($Authority)) {return $false}
    $actorPlayers=@($Before[$Actor].players | Where-Object local)
    if ($actorPlayers.Count -ne 1) {return $false}
    $actorId=$actorPlayers[0].id
    $actorGeneration=$actorPlayers[0].generation
    if ($null -eq $actorId -or $actorGeneration -le 0) {return $false}
    foreach ($role in $Before.Keys) {
        $old=$Before[$role];$sample=$After[$role]
        if (!$old -or !$sample -or !$old.ready -or !$sample.ready -or $sample.run -ne $old.run -or $sample.epoch -ne $old.epoch -or
            $old.run -ne $Before[$Actor].run -or $old.epoch -ne $Before[$Actor].epoch -or
            $sample.movingBodies -le $old.movingBodies) {return $false}
    }
    # Actor/Authority son procesos. El ID local del proceso actor fija el MISMO jugador en ambos.
    foreach ($role in @($Actor,$Authority)) {
        $oldPlayers=@($Before[$role].players | Where-Object {$_.id -eq $actorId})
        $newPlayers=@($After[$role].players | Where-Object {$_.id -eq $actorId})
        if ($oldPlayers.Count -ne 1 -or $newPlayers.Count -ne 1) {return $false}
        $oldPlayer=$oldPlayers[0];$newPlayer=$newPlayers[0]
        if ($oldPlayer.generation -ne $actorGeneration -or $newPlayer.generation -ne $actorGeneration -or
            $null -eq $oldPlayer.charged -or $null -eq $newPlayer.charged -or $oldPlayer.charged -lt 0 -or
            $newPlayer.charged -le $oldPlayer.charged -or ($role -eq $Actor -and !$newPlayer.local)) {return $false}
    }
    return $true
}
function Test-D058RestoreMutation($Saved,$After,[string]$Actor) {
    $locals=@($Saved[$Actor].players | Where-Object local)
    if ($locals.Count -ne 1) {return $false}
    foreach ($role in $Saved.Keys) {
        $a=$Saved[$role];$b=$After[$role]
        if (!$b -or !$b.ready -or $b.run -ne $a.run -or $b.epoch -ne $a.epoch -or
            $b.inventory -ceq $a.inventory -or $b.world -ceq $a.world -or $b.saveRevision -ne $a.saveRevision -or
            $b.station -ne $a.station -or $b.pendingWrites) {return $false}
        $old=@($a.players | Where-Object {$_.id -eq $locals[0].id});$now=@($b.players | Where-Object {$_.id -eq $locals[0].id})
        if ($old.Count -ne 1 -or $now.Count -ne 1 -or $now[0].generation -ne $old[0].generation -or
            $null -eq $old[0].charged -or $old[0].charged -lt 0 -or $now[0].charged -le $old[0].charged -or
            $now[0].energy -eq $old[0].energy) {return $false}
    }
    return $true
}
function Wait-D058Condition([scriptblock]$Condition,[Diagnostics.Process[]]$Processes,[DateTime]$Deadline,[DateTime]$CaseDeadline,[string]$Message) {
    do {
        if ([DateTime]::UtcNow -ge $CaseDeadline) {throw "Timeout global del caso D058: $Message"}
        foreach ($process in $Processes) {if ($process.HasExited) {throw "Proceso terminó: $Message"}}
        $done=& $Condition
        # Una condición costosa nunca convierte una observación tardía en éxito.
        if ([DateTime]::UtcNow -ge $CaseDeadline) {throw "Timeout global del caso D058: $Message"}
        if ([DateTime]::UtcNow -ge $Deadline) {throw "Timeout: $Message"}
        if ($done) {return}
        Start-Sleep -Milliseconds 250
    } while ($true)
}
function Start-D058CaseWatchdog([string]$Registry,[string]$Signal,[DateTime]$Deadline) {
    # Proceso independiente: el límite se cumple aunque PowerShell esté bloqueado convirtiendo JSON.
    # Solo mata PID + StartTime registrados por ESTE caso; evita actuar sobre PID reutilizados.
    Start-Job -ArgumentList $Registry,$Signal,$Deadline -ScriptBlock {
        param($registry,$signal,$deadline)
        while ([DateTime]::UtcNow -lt $deadline) {Start-Sleep -Milliseconds 200}
        [IO.File]::WriteAllText($signal,'Timeout global del caso D058')
        $stream=[IO.FileStream]::new($registry,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $reader=[IO.StreamReader]::new($stream)
        try {$owned=$reader.ReadToEnd()} finally {$reader.Dispose()}
        foreach ($line in $owned.Split([char]10)) {
            $parts=$line.Trim().Split('|')
            if ($parts.Length -ne 2) {continue}
            try {
                $process=[Diagnostics.Process]::GetProcessById([int]$parts[0])
                if (!$process.HasExited -and $process.StartTime.ToUniversalTime().Ticks -eq [long]$parts[1]) {
                    $process.Kill();$null=$process.WaitForExit(5000)
                }
            } catch [ArgumentException] {} catch [InvalidOperationException] {}
        }
    }
}
function Get-D058Events([string]$Log) {
    foreach ($m in [regex]::Matches($Log,'(?m)^\[QA-D058\] (\{[^\r\n]*\})\r?$')) { $m.Groups[1].Value | ConvertFrom-Json }
}
function Assert-D058Log([string]$Log) {
    Require ($Log.Length -gt 0) 'SIN EVIDENCIA: log ausente'
    Require ([regex]::Matches($Log,'(?m)^\[QA-Campaign-Monitor\] active\r?$').Count -eq 1) 'Monitor de errores ausente/duplicado'
    Require ([regex]::Matches($Log,'(?m)^\[QA-D058-Capabilities\] d058-smoke-v1\r?$').Count -eq 1) 'Build sin observador D058 B8 único'
    Require ($Log -notmatch '(?im)\[QA-Campaign-Error\]|\[QA-N1\] SIN EVIDENCIA|Exception|Assertion failed|error CS\d+|^Error:|No se pudo aplicar|requiere una entrada válida') 'Errores en log D058'
    $events=@(Get-D058Events $Log)
    Require ($events.Count -eq [regex]::Matches($Log,'(?m)^\[QA-D058\] ').Count) 'Trazas D058 incompletas'
    Require (@($events | Where-Object contract -cne 'd058-smoke-v1').Count -eq 0) 'Contrato de observación desconocido'
    return $events
}
function Assert-D058Peer($Events,[string]$Role,[string]$Level,[string]$Key,[string]$Room,[int]$Count) {
    $scene=@{N1='N1_Experimento_D058';N2='N2_CampoMagnetico_D058';N3='N3_AccesoNucleo_D058'}[$Level]
    Require ($Events.Count -gt 0 -and @($Events | Where-Object { $_.role -cne $Role -or $_.key -cne $Key -or $_.room -cne $Room }).Count -eq 0) 'Rol/clave/sala no conservados'
    $ready=@($Events | Where-Object ready)
    Require ($ready.Count -ge 5) "SIN EVIDENCIA: $Role sin cinco muestras listas; último diagnóstico: $($Events[-1].diagnostic)"
    $expectedReady=@($ready | Where-Object { @($_.players).Count -eq $Count })
    Require ($expectedReady.Count -gt 0) 'SIN EVIDENCIA: no llegó el censo esperado'
    $first=$expectedReady[0]
    $tail=@($Events | Where-Object { $_.utcTicks -ge $first.utcTicks })
    Require (@($tail | Where-Object { !$_.ready }).Count -eq 0) 'El estado dejó de estar listo después de prepararse'
    # El host puede publicar una muestra con un solo jugador antes de la entrada del cliente.
    $paired=@($tail | Where-Object { @($_.players).Count -eq $Count })
    Require ($paired.Count -ge 5 -and $paired[-1].tick -gt $paired[0].tick -and
        $paired[-1].frame -gt $paired[0].frame -and ([long]$paired[-1].utcTicks-[long]$paired[0].utcTicks) -ge 10000000) 'SIN EVIDENCIA: censo final sin tiempo/ticks/frames suficientes'
    Require (@($paired | Where-Object {
        $_.systems -ne 127 -or $_.signature -cne '38606452490566022' -or !$_.profileReady -or !$_.catalogReady -or
        !$_.admission -or !$_.initial -or !$_.worldClean -or !$_.authorityRules -or $_.lives -ne 3 -or $_.recovery -cne 'Playing' -or
        $_.actorCount -ne $(@{N1=3;N2=5;N3=4}[$Level]) -or $_.catalog -cne 'Campana_D058' -or
        $_.networkVersion -cne 'D058.1-B7.10' -or $_.contentVersion -cne 'D058.1' -or
        $_.phase -cne 'Playing' -or $_.scene -cne "Assets/00_Scenes/Campana/D058/$scene.unity" -or $_.level -cne $Level -or
        $_.run -cnotmatch '^[1-9][0-9]*$' -or $_.epoch -cnotmatch '^[1-9][0-9]*$' -or
        $_.run -cne $first.run -or $_.epoch -cne $first.epoch -or !$_.inventory -or !$_.shared -or
        $_.authority -ne ($Role -ne 'Client') -or $_.runners -ne $(if ($Role -eq 'Offline') {0} else {1}) -or
        $_.offlineDrivers -ne $(if ($Role -eq 'Offline') {1} else {0})
    }).Count -eq 0) 'Perfil/catálogo/estado inicial/autoridades incoherentes'
    foreach ($e in $paired) {
        Require (@($e.players | Where-Object localInput).Count -eq 1) 'InputAuthority local ausente o duplicada'
        Require (@($e.players.id | Select-Object -Unique).Count -eq $Count) 'Identidad de avatar duplicada'
        Require (@($e.players | Where-Object { !$_.ready -or $_.stateAuthority -ne ($Role -ne 'Client') -or
            $_.rules -ne ($Role -ne 'Client') -or $_.generation -notmatch '^[1-9][0-9]*$' -or $_.energy -ne 100 -or
            $_.resourceGeneration -notmatch '^[1-9][0-9]*$' -or $_.selectionGeneration -cne $_.resourceGeneration -or
            $_.health -ne 100 -or $_.weapon -ne 0 -or $_.ability -ne 0 -or $_.camouflage -ne 0 }).Count -eq 0) 'Avatar inicial/autoridad incorrectos'
        if ($Level -eq 'N1') { Require ($e.saveRevision -ceq '0' -and $e.station -ceq '0') 'La llegada N1 confirmó un guardado sin estación' }
        else { Require ($e.saveRevision -match '^[1-9][0-9]*$' -and $e.station -match '^[1-9][0-9]*$') 'Semilla sin importación durable confirmada' }
    }
    return $paired
}
function Assert-D058Pair($HostEvents,$ClientEvents) {
    $pairs=@(foreach ($h in $HostEvents) {
        $match=@($ClientEvents | Where-Object { $_.shared -ceq $h.shared -and $_.inventory -ceq $h.inventory -and
            [Math]::Abs([long]$_.utcTicks-[long]$h.utcTicks) -le 10000000 })
        if ($match.Count) { $h }
    })
    Require ($pairs.Count -ge 3 -and ([long]$pairs[-1].utcTicks-[long]$pairs[0].utcTicks) -ge 10000000) 'SIN EVIDENCIA: réplicas completas sin convergencia sostenida de un segundo'
    $h=$HostEvents[-1]; $c=$ClientEvents[-1]
    Require (($h.players.id -join ',') -ceq ($c.players.id -join ',') -and
        @($h.players | Where-Object localInput)[0].id -ne @($c.players | Where-Object localInput)[0].id) 'Los peers no comparten pareja o controlan el mismo avatar'
}
