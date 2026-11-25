<# QA-N1b: arnés de ejecutable; evidencia real por hito, sin certificar una build que no se ejecutó. #>
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Build,
    [ValidateSet('All','T7','T8','T9')][string]$Scenario='All',
    [ValidateRange(1,30)][int]$RestartAttempts=6,
    [string]$Region='',
    [Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'N1b.Common.ps1')
$script:N1bRegion=$Region
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Usa una carpeta nueva para conservar evidencia' }
$exe=(Resolve-Path -LiteralPath $Build).Path
if ([IO.Path]::GetExtension($exe) -ne '.exe') { throw 'Build debe ser .exe' }
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
[ordered]@{build=$exe;sha256=(Get-FileHash -LiteralPath $exe).Hash;utc=[DateTime]::UtcNow.ToString('o');scenario=$Scenario;
    note='Dos procesos locales. No reemplaza prueba humana/dos laptops. Tolerancias de pose QA: 0.10 m / 3 grados.'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'manifest.json') -Encoding UTF8
function Room-N1b { 'n1b-'+[guid]::NewGuid().ToString('N').Substring(0,12) }
function Ready-N1b([string]$d,[string]$r) { Wait-N1b $d $r {param($s) $s.ready -and $s.errors -eq 0} }
function Close-Pair([string]$d) {
    foreach($r in 'Cliente','Host') {
        $s=Read-N1b $d $r
        if ($s -and !$s.menu) { $null=Send-N1b $d $r @{action='leave'} }
    }
}
function Test-T7 {
    foreach($stage in 'A','AB','S1') {
        $d=Join-Path $out "T7-$stage"; $room=Room-N1b
        try {
            $null=Start-N1b $exe $d Host $room
            $initial=Ready-N1b $d Host
            $plan=if($stage -eq 'S1'){'T3'}else{'T1'}
            $h=Send-N1b $d Host @{action='plan';plan=$plan;target=$stage}
            Assert-N1b "T7-$stage-host-solo" ($h.players -eq 1 -and !$h.victory) 'Host.csv: avance con un jugador, sin salida'
            if ($stage -eq 'S1') {
                # Carga b refresca gravedad con comandos reales durante la negociación, no cambia su duración.
                $null=Send-N1b $d Host @{action='load';load='b';target='C1';tick=$h.tick+128} -NoWait
                $h=Wait-N1b $d Host {param($s) $s.gravity -and $s.neutral}
            }
            $null=Start-N1b $exe $d Cliente $room
            $c=Wait-N1b $d Cliente {param($s)
                $currentHost=Read-N1b $d Host
                $s.ready -and $currentHost -and $s.a -eq $currentHost.a -and $s.b -eq $currentHost.b -and
                    $s.victory -eq $currentHost.victory -and $s.neutral -eq $currentHost.neutral -and
                    ($stage -ne 'S1' -or ($s.gravity -and $s.neutral -and $currentHost.gravity))
            }
            $h=Read-N1b $d Host
            $matches=($c.a -eq $h.a -and $c.b -eq $h.b -and $c.victory -eq $h.victory -and $c.neutral -eq $h.neutral)
            $matches=$matches -and $(if($stage -eq 'A') {$c.a -and !$c.b -and !$c.victory} elseif($stage -eq 'AB') {$c.a -and $c.b -and !$c.victory} else {$c.neutral -and $c.gravity -and $h.gravity})
            Assert-N1b "T7-$stage-estado" $matches 'Snapshots locales de ambos procesos; no usa eventos históricos relayados'
            $spawn=@(Import-Csv (Join-Path $d 'Cliente.csv') | Where-Object event -eq 'bound' | Select-Object -First 1)
            Assert-N1b "T7-$stage-aparicion" ($spawn.Count -eq 1 -and $spawn[0].detail -eq 'free=True' -and $c.z -lt 10) 'Primera pose antes de colocar al cliente; cápsula libre'
            if($stage -ne 'S1') {
                Start-Sleep -Seconds 2
                Assert-N1b "T7-$stage-poses" (Compare-N1bPose $d) 'Las cinco cajas recibidas convergen tras entrar, 0.10 m / 3 grados'
            }
            if ($stage -eq 'A') {
                $null=Send-N1b $d Host @{action='place';peer=$true;x=-10.5;y=1;z=40.5}
                $cp=Wait-N1b $d Host {param($s) $s.peerCheckpoint -ne 0 -and $s.peerCheckpoint -ne $initial.checkpoint}
                Assert-N1b 'T7-CP1-previo' ($cp.peerCheckpoint -ne $initial.checkpoint) 'Checkpoint autoritativo del cliente antes de salir'
                $closed=Send-N1b $d Cliente @{action='leave'}
                Assert-N1b 'T7-cierre-cliente' (Test-N1bClean $closed) 'Doble solicitud de salir; una transición Closing/Inactive; cero objetos/mundos de red'
                # Termina solo el proceso ya cerrado para mantener un máximo de dos procesos del juego.
                $p=$script:N1bProcesses | Select-Object -Last 1
                if (!$p.HasExited) {$p.Kill();$p.WaitForExit()}
                $null=Wait-N1b $d Host {param($s) $s.players -eq 1}
                $again=Join-Path $d 'reentrada'
                $null=Start-N1b $exe $again Cliente $room
                $c=Ready-N1b $again Cliente
                $h=Wait-N1b $d Host {param($s) $s.players -eq 2}
                Assert-N1b 'T7-reentrada-CP-inicial' ($h.peerCheckpoint -eq $initial.checkpoint -and $c.z -lt 10 -and $c.free) 'Reconexión mediante nuevo proceso; checkpoint del servidor y pose inicial'
                $null=Send-N1b $again Cliente @{action='leave'}
            }
        } catch { Error-N1bVerdict "T7-$stage" $_.Exception.Message }
        finally { Stop-N1b }
    }
    # Victoria: la sala ya cerrada debe rechazar la negociación, sin avatar ni Playing cliente.
    $d=Join-Path $out 'T7-victoria';$room=Room-N1b
    try {
        $null=Start-N1b $exe $d Host $room; $null=Ready-N1b $d Host
        $null=Send-N1b $d Host @{action='plan';plan='T1';target='victory'}
        $null=Start-N1b $exe $d Cliente $room
        $deadline=[DateTime]::UtcNow.AddSeconds(45)
        do { $c=Read-N1b $d Cliente; if($c -and ($c.ready -or $c.inactive -gt 0)){break};Start-Sleep -Milliseconds 200 } while([DateTime]::UtcNow -lt $deadline)
        $h=Read-N1b $d Host
        Assert-N1b 'T7-rechazo-victoria' ($null -ne $c -and !$c.ready -and $c.inactive -eq 1 -and $c.avatars -eq 0 -and $h.players -eq 1 -and $h.victory) 'Host ya en victoria; negociación cliente termina sin avatar'
    } catch { Error-N1bVerdict 'T7-rechazo-victoria' $_.Exception.Message } finally {Stop-N1b}
    # No ensancha artificialmente el tick de reinicio: intento real sincronizado con R.
    $overlapped=$false
    for($attempt=0;$attempt -lt $RestartAttempts -and !$overlapped;$attempt++) {
      $d=Join-Path $out "T7-reinicio-$attempt";$room=Room-N1b
      try {
        $null=Start-N1b $exe $d Host $room; $null=Ready-N1b $d Host
        $null=Send-N1b $d Host @{action='retry';seconds=4.3} -NoWait
        # Barrido de la latencia de arranque, sin alargar IsRestarting ni cerrar admisión desde QA.
        Start-Sleep -Milliseconds (1000+$attempt*300)
        $null=Start-N1b $exe $d Cliente $room
        $null=Wait-N1b $d Host {param($s) $s.restarts -gt 0}
        Start-Sleep -Seconds 3
        $events=@(Import-Csv (Join-Path $d 'Host.csv') | Where-Object {$_.event -in 'connect_request','joined' -and $_.value -match 'restarting=True'})
        $c=Read-N1b $d Cliente
        if ($events.Count) {
            $overlapped=$true
            $c=Wait-N1b $d Cliente {param($s) $s.ready -or $s.inactive -gt 0} -Timeout 45
            Assert-N1b 'T7-rechazo-reinicio' (!$c.ready -and $c.inactive -gt 0 -and $c.avatars -eq 0) 'connect_request real con restarting=True y cliente rechazado'
        }
      } catch {Error-N1bVerdict "T7-reinicio-intento-$attempt" $_.Exception.Message} finally {Stop-N1b}
    }
    if (!$overlapped) { Add-N1bVerdict 'T7-rechazo-reinicio' 'SIN EVIDENCIA' 'Ninguna negociación coincidió con el tick real de reinicio. No se sustituye por el cierre de IsOpen: repetir con más intentos.' }
}
function Test-T8 {
    foreach($leaving in 'Cliente','Host') {
        $d=Join-Path $out "T8-sale-$leaving";$room=Room-N1b
        try {
            $null=Start-N1b $exe $d Host $room;$null=Ready-N1b $d Host
            $null=Start-N1b $exe $d Cliente $room;$null=Ready-N1b $d Cliente
            $planId=Send-N1b $d Host @{action='plan';plan='T3';target='victory'} -NoWait
            $null=Wait-N1b $d Host {param($s) $s.id -eq $planId -and $s.gravity -and $s.sentinel -eq 'Manipulated' -and !$s.neutral}
            $closed=Send-N1b $d $leaving @{action='leave'}
            Assert-N1b "T8-$leaving-cierre-unico" (Test-N1bClean $closed) 'Cierre solicitado dos veces, sin objetos ni mundos de red vivos'
            if($leaving -eq 'Cliente') {
                $null=Wait-N1b $d Host {param($s) $s.players -eq 1}
                $h=Wait-N1bCommand $d Host $planId
                Assert-N1b 'T8-host-termina-solo' ($h.victory -and $h.players -eq 1) 'Host continúa la misión conservada y gana'
            } else {
                $c=Wait-N1b $d Cliente {param($s) $s.menu -and $s.runners -eq 0}
                Assert-N1b 'T8-cliente-menu-aviso' ($c.notice -and (Test-N1bClean $c)) 'Menú real + texto visible de pérdida del host + objetos retirados'
            }
        } catch { Error-N1bVerdict "T8-$leaving" $_.Exception.Message } finally {Stop-N1b}
    }
}
function Test-T9 {
    foreach($variant in 'mismo-tick','aproximados','opuestos') {
        $d=Join-Path $out "T9-$variant";$room=Room-N1b
        try {
            $null=Start-N1b $exe $d Host $room;$null=Ready-N1b $d Host
            $null=Start-N1b $exe $d Cliente $room;$null=Ready-N1b $d Cliente
            $null=Send-N1b $d Host @{action='body';target='C2';x=0;y=.55;z=8}
            $null=Send-N1b $d Host @{action='place';x=-3;y=0;z=7.4}
            $peerX=if($variant -eq 'opuestos'){3}else{-3}
            $h=Send-N1b $d Host @{action='place';peer=$true;x=$peerX;y=0;z=8.6}
            $tick=$h.tick+256
            $hostId=Send-N1b $d Host @{action='shot';target='C2';tick=$tick;seconds=10} -NoWait
            $offset=if($variant -eq 'aproximados'){1}else{0}
            $clientId=Send-N1b $d Cliente @{action='shot';target='C2';tick=$tick+$offset;seconds=10} -NoWait
            $null=Wait-N1bCommand $d Host $hostId
            $null=Wait-N1bCommand $d Cliente $clientId
            Start-Sleep -Seconds 3
            $rows=@(Import-Csv (Join-Path $d 'Host.csv'))
            $accepted=@($rows | Where-Object {$_.event -eq 'ability_result' -and $_.value -eq 'Accepted' -and $_.detail -match 'logical_target=C2;'})
            $apps=@($rows | Where-Object {$_.event -eq 'application' -and $_.value -eq 'Push' -and $_.target -eq 'C2'})
            $impulses=@($rows | Where-Object {$_.event -eq 'impulse_check' -and $_.target -eq 'C2'})
            $keys=@($accepted | ForEach-Object { $_.actor+':'+([regex]::Match($_.detail,'command=\d+;generation=\d+')).Value } | Select-Object -Unique)
            Assert-N1b "T9-$variant-dos-comandos" ($accepted.Count -eq 2 -and $keys.Count -eq 2 -and @($accepted.actor | Select-Object -Unique).Count -eq 2) 'Dos actores, command/generation distintos, Accepted sobre la misma caja lógica'
            Assert-N1b "T9-$variant-aplicaciones" ($apps.Count -eq 2 -and $accepted.Count -eq 2) 'ManipulationAccepted: exactamente dos aplicaciones físicas'
            Assert-N1b "T9-$variant-impulsos" ($impulses.Count -eq 2 -and @($impulses | Where-Object value -ne 'PASA').Count -eq 0) 'Antes del siguiente paso físico: clamp(v + dirección * J/masa, maxSpeed), tolerancia numérica 0.001 m/s'
            if($variant -eq 'opuestos' -and $impulses.Count -eq 2) {
                $directions=@($rows | Where-Object {$_.event -eq 'consumed' -and $_.detail -match 'fire=True'} | ForEach-Object {
                    $m=[regex]::Match($_.detail,'direction=([^;]+);([^;]+);([^;]+)')
                    if($m.Success) { ,@([double]$m.Groups[1].Value,[double]$m.Groups[2].Value,[double]$m.Groups[3].Value) }
                })
                $opposed=$false
                if($directions.Count -eq 2) {
                    $dot=$directions[0][0]*$directions[1][0]+$directions[0][2]*$directions[1][2]
                    $lengths=[math]::Sqrt(($directions[0][0]*$directions[0][0]+$directions[0][2]*$directions[0][2])*
                        ($directions[1][0]*$directions[1][0]+$directions[1][2]*$directions[1][2]))
                    $opposed=$lengths -gt .001 -and ($dot/$lengths) -lt -.9
                }
                Assert-N1b 'T9-opuestos-direcciones' $opposed 'Producto escalar horizontal < -0.9 observado al consumir'
            }
            $limitOk=$apps.Count -eq 2
            foreach($a in $apps) {
                $speed=[math]::Sqrt([double]$a.x*[double]$a.x+[double]$a.y*[double]$a.y+[double]$a.z*[double]$a.z)
                $limit=[double]::Parse(([regex]::Match($a.detail,'limit=([^;]+)')).Groups[1].Value,[cultureinfo]::InvariantCulture)
                $limitOk=$limitOk -and $speed -le $limit+.001
            }
            Assert-N1b "T9-$variant-limite" $limitOk 'Velocidad inmediatamente después de cada aplicación; límite obtenido de AbilityData'
            if($accepted.Count -eq 2) {
                $delta=[math]::Abs([int]$accepted[0].tick-[int]$accepted[1].tick)
                $expected=if($variant -eq 'aproximados'){$delta -ge 1 -and $delta -le 2}else{$delta -eq 0}
                Add-N1bVerdict "T9-$variant-temporizacion" $(if($expected){'PASA'}else{'SIN EVIDENCIA'}) "Separación real entre aplicaciones: $delta ticks"
            } else {Add-N1bVerdict "T9-$variant-temporizacion" 'SIN EVIDENCIA' 'Faltan comandos aceptados'}
            Assert-N1b "T9-$variant-pose-final" (Compare-N1bPose $d -RequireRest) 'Cinco cajas con velocidad <=0.05 m/s: 0.10 m / 3 grados tras asentamiento'
        } catch {Error-N1bVerdict "T9-$variant" $_.Exception.Message} finally {Stop-N1b}
    }
}
try {
    if($Scenario -in 'All','T7'){Test-T7}
    if($Scenario -in 'All','T8'){Test-T8}
    if($Scenario -in 'All','T9'){Test-T9}
} finally {Stop-N1b;Export-N1b $out}
$logs=@(Get-N1bErrors $out)
$logs | Export-Csv -LiteralPath (Join-Path $out 'errores.csv') -NoTypeInformation -Encoding UTF8
Assert-N1b 'logs-sin-errores' (@($logs | Where-Object errores -gt 0).Count -eq 0) 'errores.csv; revisar también advertencias de Fusion'
Export-N1b $out
if (@($script:N1bVerdicts | Where-Object resultado -ne 'PASA').Count) { throw "QA-N1b incompleto: revisar $out\veredictos.csv" }
