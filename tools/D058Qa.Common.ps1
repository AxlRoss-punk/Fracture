# Contrato B8 completo B7.2. No redefine ninguna función del validador D-053.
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
        $_.systems -ne 127 -or $_.signature -cne '14871994734543819015' -or !$_.profileReady -or !$_.catalogReady -or
        !$_.admission -or !$_.initial -or !$_.worldClean -or !$_.authorityRules -or $_.lives -ne 3 -or $_.recovery -cne 'Playing' -or
        $_.actorCount -ne $(@{N1=3;N2=5;N3=4}[$Level]) -or $_.catalog -cne 'Campana_D058' -or
        $_.networkVersion -cne 'D058.1-B7.5' -or $_.contentVersion -cne 'D058.1' -or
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
