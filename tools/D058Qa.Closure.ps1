# Infraestructura de B8b. Carga el mismo contrato puro usado en EditMode; no ejecuta Unity/Player al importar.
function Import-D058ClosureContract([string]$Repo) {
    if (!('Fracture.Contracts.D058QaClosureContract' -as [type])) {
        Add-Type -Path (Join-Path $Repo 'Assets/01_Scripts/Contracts/D058QaClosureContract.cs')
    }
}
function Get-D058ClosureEvents([string]$Log) {
    foreach ($m in [regex]::Matches($Log,'(?m)^\[QA-D058-Closure\] (\{[^\r\n]*\})\r?$')) {
        ConvertTo-D058Typed ($m.Groups[1].Value | ConvertFrom-Json) ([Fracture.Contracts.D058QaClosureSample])
    }
}
function ConvertTo-D058Typed($Object,[type]$Type) {
    $result=[Activator]::CreateInstance($Type)
    foreach ($field in $Type.GetFields()) {
        $value=$Object.($field.Name)
        # Evidencia B8b anterior a B8e: ausencia de procedencia equivale a guiado.
        if ($field.Name -eq 'provenance' -and $null -eq $value) {$value='guiado'}
        # Extensión aditiva v1: un log antiguo se conserva como desconocido, sin inventar gasto.
        if ($Type -eq [Fracture.Contracts.D058QaActor] -and $field.Name -eq 'charged' -and $null -eq $value) {$value=-1}
        if ($Type -eq [Fracture.Contracts.D058QaClosureSample] -and $field.Name -eq 'beam' -and $null -eq $value) {$value=@()}
        Require ($null -ne $value) "Campo de evidencia ausente: $($field.Name)"
        if ($field.FieldType.IsArray) {
            $element=$field.FieldType.GetElementType()
            $items=@($value);$array=[Array]::CreateInstance($element,$items.Count)
            for ($i=0;$i -lt $items.Count;$i++) { $array.SetValue((ConvertTo-D058Typed $items[$i] $element),$i) }
            $field.SetValue($result,$array)
        } else { $field.SetValue($result,[Convert]::ChangeType($value,$field.FieldType,[cultureinfo]::InvariantCulture)) }
    }
    return $result
}
function Assert-D058ClosureLog([string]$Log) {
    Require ([regex]::Matches($Log,'(?m)^\[QA-Campaign-Monitor\] active\r?$').Count -eq 1) 'Monitor de errores ausente/duplicado'
    Require ([regex]::Matches($Log,'(?m)^\[QA-D058-Closure-Capabilities\] d058-closure-v1\r?$').Count -eq 1) 'Build sin arnés B8b único'
    Require ($Log -notmatch '(?im)\[QA-Campaign-Error\]|\[QA-D058-Closure-Failure\]|Exception|Assertion failed|error CS\d+|^Error:') 'Errores en el log B8b'
    $events=@(Get-D058ClosureEvents $Log)
    Require ($events.Count -eq [regex]::Matches($Log,'(?m)^\[QA-D058-Closure\] ').Count) 'JSON truncado en evidencia B8b'
    return $events
}
function Get-D058ClosureLogPath([string]$Out,[string]$Relative) {
    $path=[IO.Path]::GetFullPath((Join-Path $Out $Relative))
    Require ($path.StartsWith($Out+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) 'Log fuera del ensayo'
    $parent=$path
    while ($parent.Length -ge $Out.Length) {
        if (Test-Path -LiteralPath $parent) {Require (((Get-Item -LiteralPath $parent -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0) 'La evidencia no admite enlaces'}
        $parent=Split-Path -Parent $parent
    }
    return $path
}
function Get-D058ClosureCaseNames($Request) {
    Require ($null -ne $Request -and $Request.mode -cin @('1P','2P','All') -and $Request.operator -cin @('Host','Client','Both')) 'Matriz solicitada ausente/inválida'
    Require (@($Request.scenarios).Count -gt 0 -and @($Request.levels).Count -gt 0 -and $Request.repetitions -in 1..3) 'Matriz solicitada vacía/inválida'
    Require (@($Request.levels | Where-Object { $_ -cnotin @('N1','N2','N3') }).Count -eq 0 -and $Request.cut -cin @('Both','VictoryCountdown','Loading')) 'Niveles/cortes desconocidos en matriz'
    $modes=if ($Request.mode -eq 'All') {@('1P','2P')} else {@($Request.mode)}
    foreach ($s in $Request.scenarios) { foreach ($m in $modes) {
        Require ($s -cin [Fracture.Contracts.D058QaClosureContract]::Scenarios) 'Escenario de matriz desconocido'
        if ($m -eq '1P' -and $s -in @('Q4a','Q4b','Q5b')) {continue}
        $operators=if ($m -eq '1P') {@('Offline')} elseif ($s -eq 'Q4a') {@('Host')} elseif ($Request.operator -eq 'Both') {@('Host','Client')} else {@($Request.operator)}
        $cuts=if ($s -eq 'Q5a' -and $Request.cut -eq 'Both') {@('VictoryCountdown','Loading')} elseif ($s -eq 'Q5a') {@($Request.cut)} else {@('none')}
        foreach ($op in $operators) {foreach ($l in $Request.levels) {foreach ($r in 1..$Request.repetitions) {foreach ($cut in $cuts) {"$s-$m-$op-$l-r$r-$cut"}}}}
    }}
}
function Test-D058ClosureRun($Manifest,[string]$Out) {
    Require ($Manifest.profile -ceq 'D058' -and $Manifest.contract -ceq 'd058-closure-v1') 'Manifiesto de otro perfil'
    Require ($Manifest.evidenceKind -cin @('player-guided','player-auto-script','synthetic-validator-test')) 'Procedencia ausente'
    $provenance=if ($Manifest.provenance) {$Manifest.provenance} elseif ($Manifest.evidenceKind -ne 'player-auto-script') {'guiado'} else {''}
    Require ($provenance -cin @('guiado','auto-script')) 'Procedencia de conducción ausente/inválida'
    if ($Manifest.evidenceKind -ne 'synthetic-validator-test') {
        Require (($Manifest.evidenceKind -ceq 'player-auto-script') -eq ($provenance -ceq 'auto-script')) 'Tipo de evidencia y procedencia divergentes'
    }
    Require (([bool]$Manifest.request.auto) -eq ($provenance -ceq 'auto-script')) 'Solicitud Auto y procedencia divergentes'
    Require (@($Manifest.cases).Count -gt 0) 'Matriz vacía'
    Require ($Manifest.region -ceq 'sa') 'Región de evidencia distinta de sa'
    $expected=@(Get-D058ClosureCaseNames $Manifest.request | Sort-Object)
    $actual=@($Manifest.cases | ForEach-Object name | Sort-Object)
    Require ($expected.Count -eq $actual.Count -and ($expected -join '|') -ceq ($actual -join '|') -and @($actual | Select-Object -Unique).Count -eq $actual.Count) 'Matriz incompleta/duplicada'
    $results=@(foreach ($case in $Manifest.cases) {
        try {
            Require (!$case.failure) "SIN EVIDENCIA: $($case.failure)"
            $caseSource=if ($case.provenance) {$case.provenance} else {'guiado'}
            Require ($caseSource -ceq $provenance) 'Procedencia de caso divergente'
            if ($provenance -eq 'auto-script') { Require ([Fracture.Contracts.D058QaClosureContract]::CanAuto($case.scenario)) ([Fracture.Contracts.D058QaClosureContract]::AutoUnavailableReason($case.scenario)) }
            Require ($case.endUtcTicks -gt 0 -and @($case.launches).Count -gt 0) 'Corte/procesos ausentes'
            $roles=if ($case.mode -eq '1P') {@('Offline')} else {@('Host','Client')}
            if ($case.scenario -eq 'Q4a') {$roles=@('Host')}
            $peers=@{}
            foreach ($role in $roles) {
                $rows=@()
                $roleLaunches=@($case.launches | Where-Object { $_.role -ceq $role -and $_.purpose -ceq 'scenario' })
                if ($provenance -eq 'auto-script' -and $case.scenario -in @('Q6a','Q4b')) {
                    Require ($roleLaunches.Count -eq $(if ($case.scenario -eq 'Q6a') {2} else {1})) 'Auto B8h sin procesos inicial/Continuar exactos'
                }
                foreach ($launch in $roleLaunches) {
                    $fullLog=Get-D058ClosureLogPath $Out $launch.log
                    $log=Read-Log $fullLog
                    $events=@(Assert-D058ClosureLog $log | Where-Object { $_.utcTicks -le [long]$case.endUtcTicks })
                    [Fracture.Contracts.D058QaClosureContract]::ValidateProvenance($case.scenario,$provenance,$events)
                    if ($provenance -eq 'auto-script') {
                        Require (@($launch.arguments | Where-Object { $_ -ceq '-fracture-qa-d058-auto' }).Count -eq 1) 'Proceso sin flag Auto único'
                        Require ([regex]::Matches($log,'(?m)^\[QA-D058-Closure-Auto-Capabilities\] b8e-v1\r?$').Count -eq 1) 'Build sin capacidad Auto B8e única'
                        if ($case.scenario -in @('Q6a','Q4b')) {
                            Require ($case.level -ceq 'N2') 'Auto B8h solo acredita preparación N2'
                            Require ($case.scenario -ne 'Q6a' -or $case.operator -cin @('Offline','Host')) 'Auto Q6a solo conduce Offline/Host'
                            Require ([regex]::Matches($log,'(?m)^\[QA-D058-Closure-Auto-Capabilities\] b8h-v1\r?$').Count -eq 1) 'Build sin capacidad Auto B8h única'
                            $argsB8h=@($launch.arguments);$countAt=[Array]::IndexOf($argsB8h,'-fracture-qa-d058-auto-avatars')
                            Require ($countAt -ge 0 -and $countAt+1 -lt $argsB8h.Count -and $argsB8h[$countAt+1] -ceq $(if ($case.mode -eq '1P') {'1'} else {'2'}) -and [Array]::LastIndexOf($argsB8h,'-fracture-qa-d058-auto-avatars') -eq $countAt) 'Auto B8h sin censo esperado único'
                            if ($role -eq 'Client') {Require (@($launch.arguments | Where-Object {$_ -ceq '-fracture-qa-seed-level'}).Count -eq 0) 'El cliente B8h no puede importar semilla'}
                        }
                    }
                    Require (@($events | Where-Object { $_.key -cne $launch.key -or $_.room -cne $launch.room -or $_.role -cne $role -or $_.operatorRole -cne $case.operator }).Count -eq 0) 'Identidad/operador de proceso divergente'
                    if (($case.scenario -eq 'T1Synthetic' -or ($provenance -eq 'auto-script' -and $case.scenario -in @('Q6a','Q4b') -and $launch -eq $roleLaunches[0])) -and $role -ne 'Client') {
                        Require ($case.level -cin @('N2','N3')) 'T1 sintético requiere N2/N3'
                        $seedPattern='(?m)^\[QA-D058-Seed\] importacion_sintetica='+$case.level+';no_acredita_recorrido;key='+[regex]::Escape($launch.key)+'\r?$'
                        Require ([regex]::Matches($log,$seedPattern).Count -eq 1) 'T1 sintético sin importación real de la autoridad'
                        $launchArguments=@($launch.arguments);$seedAt=[Array]::IndexOf($launchArguments,'-fracture-qa-seed-level')
                        Require ($seedAt -ge 0 -and $seedAt+1 -lt $launchArguments.Count -and $launchArguments[$seedAt+1] -ceq $case.level -and [Array]::LastIndexOf($launchArguments,'-fracture-qa-seed-level') -eq $seedAt) 'T1 sintético sin flag de importación único del nivel pedido'
                    }
                    if ($provenance -eq 'auto-script' -and $case.scenario -eq 'Q6a' -and $launch -eq $roleLaunches[1]) {
                        Require (@($launch.arguments | Where-Object {$_ -ceq '-fracture-qa-seed-level'}).Count -eq 0) 'Continuar B8h no puede reimportar semilla'
                        $resumeArgs=@($launch.arguments);$actionAt=[Array]::IndexOf($resumeArgs,'-fracture-qa-campaign')
                        Require ($actionAt -ge 0 -and $actionAt+1 -lt $resumeArgs.Count -and [Array]::LastIndexOf($resumeArgs,'-fracture-qa-campaign') -eq $actionAt -and $resumeArgs[$actionAt+1] -ceq $(if ($role -eq 'Client') {'join'} else {'continue'})) 'Reapertura B8h no usa Continuar/Unirse únicos'
                    }
                    $rows+=$events
                }
                $peers[$role]=[Fracture.Contracts.D058QaClosureSample[]]@($rows | Sort-Object utcTicks)
                # Q4b solo observa al cliente tras entrar; su historia anterior pertenece al host.
                if (!(($case.scenario -in @('Q4b','Q5a') -and $role -eq 'Client') -or ($case.scenario -eq 'Q5b' -and $role -eq 'Host'))) {
                    [Fracture.Contracts.D058QaClosureContract]::Validate($case.scenario,$role,$peers[$role])
                }
            }
            if ($case.mode -eq '2P' -and $case.scenario -notin @('Q4a','Q5b','FPSb','FPSc')) {
                $labels=@([Fracture.Contracts.D058QaClosureContract]::Steps($case.scenario) | Where-Object {
                    $_ -notmatch '^menu|^closed|^armed$'
                })
                if ($case.scenario -eq 'Q4b') {$labels=@('joined')}
                if ($case.scenario -eq 'Q5a') {$labels=@('savedN1','resumed')}
                [Fracture.Contracts.D058QaClosureContract]::ValidatePair($peers.Host,$peers.Client,$labels)
                if ($case.scenario -eq 'QBeam') {[Fracture.Contracts.D058QaClosureContract]::ValidateBeamPair($peers.Host,$peers.Client)}
                if ($case.scenario -like 'Q3*') {
                    [Fracture.Contracts.D058QaClosureContract]::ValidateQ3Pair($case.scenario,$peers.Host,$peers.Client)
                }
            }
            if ($case.scenario -eq 'QBeam') {
                Require ($provenance -ceq 'auto-script' -and $case.level -ceq 'N1') 'QBeam requiere Auto N1'
                $beamAuthority=if ($case.mode -eq '1P') {'Offline'} else {'Host'}
                foreach ($command in 'auto-beam-first','auto-beam-second') {
                    $issued=@($peers[$beamAuthority] | Where-Object label -ceq $command)
                    $completed=@($peers[$beamAuthority] | Where-Object label -ceq ($command+'-done'))
                    Require ($issued.Count -eq 1 -and $completed.Count -eq 1) "QBeam sin orden/confirmación única: $command"
                    Require ($completed[0].tick -gt $issued[0].tick -and $completed[0].beam[0].pulse -eq $issued[0].beam[0].pulse+2) "QBeam confirmó sin dos pulsos nuevos: $command"
                }
                # Examinar toda la exposición, no solo los cuatro fotogramas de impacto.
                # Una captura durante recarga puede quedar oculta por cause=Beam en el siguiente pulso.
                $beamFirstTick=($peers[$beamAuthority] | Where-Object label -ceq 'auto-beam-first').tick
                foreach ($beamRole in $peers.Keys) {
                    $beamPrevious=$null
                    foreach ($row in @($peers[$beamRole] | Where-Object {$_.tick -ge $beamFirstTick -and $_.beam.Count -eq 1})) {
                        $beamNow=$row.beam[0]
                        Require ($beamNow.cause -cin @('None','Beam')) "QBeam FALLA: captura/daño incidental; role=$beamRole; tick=$($row.tick); cause=$($beamNow.cause)"
                        if ($beamRole -eq $beamAuthority -and $null -ne $beamPrevious) {
                            $oldHealth=@($beamPrevious.players | Where-Object id -eq $beamPrevious.subject)[0].health
                            $newHealth=@($row.players | Where-Object id -eq $row.subject)[0].health
                            $pulseDelta=[long]$beamNow.pulse-[long]$beamPrevious.beam[0].pulse
                            $revisionDelta=[long]$beamNow.healthRevision-[long]$beamPrevious.beam[0].healthRevision
                            $healthLoss=$oldHealth-$newHealth
                            Require ($healthLoss -ge 0 -and $revisionDelta -ge 0 -and $revisionDelta -le $pulseDelta) "QBeam FALLA: salud/revisión cambió fuera de pulsos; tick=$($row.tick); loss=$healthLoss; revisions=$revisionDelta; pulses=$pulseDelta"
                            if ($healthLoss -gt 0) {
                                Require ($pulseDelta -gt 0 -and $revisionDelta -gt 0 -and $beamNow.cause -ceq 'Beam' -and $healthLoss -le $beamNow.damage*$pulseDelta+.001) "QBeam FALLA: pérdida de salud ajena a pulsos; tick=$($row.tick); loss=$healthLoss; pulses=$pulseDelta"
                            }
                        }
                        $beamPrevious=$row
                    }
                }
                foreach ($launch in $case.launches) {
                    $log=Read-Log (Get-D058ClosureLogPath $Out $launch.log)
                    Require ([regex]::Matches($log,'(?m)^\[QA-D058-Closure-Auto-Capabilities\] qbeam-v1\r?$').Count -eq 1) 'Build sin QBeam v1'
                }
                $actor=$peers[$case.operator]
                foreach ($shot in 'warning','shield','flash') {
                    $marks=@($actor | Where-Object label -ceq ('beam-shot-'+$shot))
                    Require ($marks.Count -eq 1) "QBeam sin marca ScreenCapture única: $shot"
                    if ($shot -ne 'flash') {Require ($marks[0].beam[0].phase -ceq 'Warning' -and ($shot -ne 'shield' -or $marks[0].beam[0].active)) 'ScreenCapture fuera del aviso/escudo'}
                    $relative=$case.name+'/qbeam-'+$case.operator.ToLowerInvariant()+'-'+$shot+'.png'
                    $image=Get-D058ClosureLogPath $Out $relative
                    Require (Test-Path -LiteralPath $image -PathType Leaf) "QBeam sin PNG: $relative"
                    $bytes=[IO.File]::ReadAllBytes($image)
                    Require ($bytes.Length -gt 1024 -and [BitConverter]::ToString($bytes[0..7]) -ceq '89-50-4E-47-0D-0A-1A-0A' -and
                        [BitConverter]::ToString($bytes[16..23]) -ceq '00-00-05-00-00-00-02-D0') 'QBeam captura inválida o distinta de 1280x720'
                }
            }
            if ($case.scenario -in @('FPSb','FPSc')) {
                Require ($Manifest.request.repetitions -eq 3 -and $Manifest.warmup -ge 10) 'FPS sin tres repeticiones/calentamiento'
                $authority=if ($case.mode -eq '1P') {'Offline'} else {'Host'}
                [Fracture.Contracts.D058QaClosureContract]::ValidateFps($case.scenario,$peers[$case.operator])
                [Fracture.Contracts.D058QaClosureContract]::ValidateLoad($case.scenario,$peers[$authority])
                $file=Join-Path (Join-Path $Out $case.name) ('d058-fps-'+$case.operator.ToLowerInvariant()+'.json')
                $fps=Get-Content -LiteralPath $file -Encoding UTF8 -Raw | ConvertFrom-Json
                Require ($fps.contract -ceq 'd058-closure-v1' -and $fps.role -ceq $case.operator -and $fps.valid -and $fps.seconds -ge 60 -and $fps.frames -gt 0 -and $fps.p95ms -gt 0 -and $fps.mean -ge 60) 'FPS sin frames/foco/duración válidos o media inferior a 60'
                $csv=Join-Path (Split-Path $file -Parent) ('d058-fps-'+$case.operator.ToLowerInvariant()+'.csv')
                Require (@(Import-Csv -LiteralPath $csv).Count -eq $fps.frames) 'CSV de frames incompleto'
            }
            if ($case.scenario -eq 'Q4a') {
                foreach ($label in 'closedVictory','closedLoading','closedRestore','closedGameOver') {
                    $attempt=@($case.launches | Where-Object purpose -ceq $label)
                    Require ($attempt.Count -eq 1) "Sin intento de entrada: $label"
                    $rows=@(Assert-D058ClosureLog (Read-Log (Get-D058ClosureLogPath $Out $attempt[0].log)))
                    Require (@($rows | Where-Object { $_.avatars -gt 0 -or $_.ready }).Count -eq 0) 'Q4a admitió un avatar parcial'
                    $refusal=@($rows | Where-Object { $_.notice -match 'rechaz|cerrada|admite|GameClosed' })
                    Require ($refusal.Count -gt 0) 'Q4a sin rechazo observado (timeout no acredita rechazo)'
                    $h=@($peers.Host | Where-Object label -ceq $label)[0]
                    $at=@($peers.Host | Where-Object { $_.utcTicks -le $refusal[0].utcTicks } | Select-Object -Last 1)[0]
                    Require ($at.phase -ceq $h.phase -and $at.recovery -ceq $h.recovery -and !$at.admission -and $at.avatars -le 1) 'Q4a rechazo fuera de la fase cerrada; repetir, sin alargar reglas'
                }
            }
            if ($case.scenario -eq 'Q5b') {
                [Fracture.Contracts.D058QaClosureContract]::ValidatePair($peers.Host,$peers.Client,@('saved'))
                $savedHost=@($peers.Host | Where-Object label -ceq 'saved')[0]
                Require ($savedHost.writeSucceeded -and $savedHost.durableRevision -eq $savedHost.saveRevision -and $savedHost.durableStation -eq $savedHost.station) 'Q5b sin escritura durable del host'
                $seed=@($case.launches | Where-Object purpose -ceq 'clientSeed')[0]
                Require ($null -ne $seed) 'Falta guardado local preexistente del cliente'
                # La orden auto-save precede a la revisión durable: validar la traza auxiliar completa.
                $seedLog=Read-Log (Get-D058ClosureLogPath $Out $seed.log)
                $seedAll=@(Assert-D058ClosureLog $seedLog)
                $seedRows=@($seedAll | Where-Object { $_.durableRevision -gt 0 })
                [Fracture.Contracts.D058QaClosureContract]::ValidateProvenance($case.scenario,$provenance,$seedAll)
                if ($provenance -eq 'auto-script') {
                    Require (@($seed.arguments | Where-Object { $_ -ceq '-fracture-qa-d058-auto' }).Count -eq 1) 'Preparación del cliente sin Auto'
                    Require ([regex]::Matches($seedLog,'(?m)^\[QA-D058-Closure-Auto-Capabilities\] b8e-v1\r?$').Count -eq 1) 'Preparación sin capacidad Auto B8e única'
                    Require ($seedAll.Count -gt 0 -and @($seedAll | Where-Object { $_.key -cne $seed.key -or $_.room -cne $seed.room -or $_.role -cne 'Offline' -or $_.scenario -cne 'Q5b' -or $_.operatorRole -cne $case.operator }).Count -eq 0) 'Identidad de preparación del cliente divergente'
                }
                $client=@($peers.Client | Where-Object label -ceq 'clientSeed')[0]
                Require ($seedRows.Count -gt 0 -and $seedRows[-1].durable -ceq $client.durable) 'El cliente ya había sobrescrito su guardado al unirse'
            }
            $result=[ordered]@{case=$case.name;result='PASA';provenance=$provenance;scope=$(if ($Manifest.evidenceKind -eq 'synthetic-validator-test') {'SOLO prueba sintética del validador; NO Player'} elseif ($case.scenario -eq 'T1Synthetic') {'Solo regresión sintética; NO jefe/partes/campaña'} elseif ($case.scenario -eq 'QBeam') {'D-060 N1 con preparación sintética y entrada normal. PNG para revisión visual de Claude; no acredita recorrido ni dos equipos.'} elseif ($provenance -eq 'auto-script' -and $case.scenario -in @('Q6a','Q4b')) {'Preparación QA N2 importada; acciones normales y restauración S1. No acredita recorrido N1, receptor capturado ni dos equipos.'} else {"Evidencia Player $provenance; dos procesos no acreditan dos equipos"})}
            if ($case.scenario -eq 'QBeam') {
                $authority=if ($case.mode -eq '1P') {'Offline'} else {'Host'}
                $rows=@($peers[$authority] | Where-Object {$_.beam.Count -eq 1})
                $result.reason='Avisos fijos, dos pulsos por ráfaga, salud/cargas e invulnerabilidad observadas; zona segura sin nuevos avisos; réplica y PNG presentes.'
                $result.pulses=@(foreach ($group in ($rows | Where-Object {$_.beam[0].phase -ceq 'Warning'} | Group-Object {$_.beam[0].discharge})) {
                    $previous=$group.Group[-1];$base=$previous.beam[0].pulse
                    foreach ($pulse in ($base+1)..($base+2)) {
                        $hit=@($rows | Where-Object {$_.beam[0].discharge -eq $previous.beam[0].discharge -and $_.beam[0].pulse -eq $pulse})[0]
                        $oldPlayer=@($previous.players | Where-Object id -eq $previous.subject)[0];$newPlayer=@($hit.players | Where-Object id -eq $hit.subject)[0]
                        [ordered]@{discharge=$hit.beam[0].discharge;pulse=$pulse;tick=$hit.beam[0].pulseTick;shield=$hit.beam[0].active;
                            healthBefore=$oldPlayer.health;healthAfter=$newPlayer.health;loss=$oldPlayer.health-$newPlayer.health;
                            chargesBefore=$previous.beam[0].charges;chargesAfter=$hit.beam[0].charges;invulnerableUntilBefore=$previous.beam[0].invulnerableUntil;
                            impactTime=$hit.beam[0].pulseTick*$hit.delta;grace=$hit.beam[0].grace;cause=$hit.beam[0].cause}
                        $previous=$hit
                    }
                })
                $result.screenshots=@(foreach ($shot in 'warning','shield','flash') {
                    $relative=$case.name+'/qbeam-'+$case.operator.ToLowerInvariant()+'-'+$shot+'.png'
                    [ordered]@{path=$relative;sha256=(Get-FileHash -LiteralPath (Get-D058ClosureLogPath $Out $relative)).Hash}
                })
            }
            [pscustomobject]$result
        } catch { [pscustomobject]@{case=$case.name;result='SIN EVIDENCIA / FALLA';provenance=$provenance;reason=$_.Exception.Message} }
    })
    return $results
}
