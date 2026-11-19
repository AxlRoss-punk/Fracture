<# QA-N1b: arnés de ejecutable; evidencia real por hito, sin certificar una build que no se ejecutó. #>
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Build,
    [ValidateSet('All','T7','T8','T9')][string]$Scenario='All',
    [Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'N1b.Common.ps1')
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
            $c=Wait-N1b $d Cliente {param($s) $s.ready -and ($stage -ne 'S1' -or ($s.gravity -and $s.neutral))}
            $h=Read-N1b $d Host
            $matches=if($stage -eq 'A') {$c.a -and !$c.b -and !$c.victory} elseif($stage -eq 'AB') {$c.a -and $c.b -and !$c.victory} else {$c.neutral -and $c.gravity}
            Assert-N1b "T7-$stage-estado" $matches 'Snapshots locales de ambos procesos; no usa eventos históricos relayados'
            $spawn=@(Import-Csv (Join-Path $d 'Cliente.csv') | Where-Object event -eq 'bound' | Select-Object -First 1)
            Assert-N1b "T7-$stage-aparicion" ($spawn.Count -eq 1 -and $spawn[0].detail -eq 'free=True' -and $c.z -lt 10) 'Primera pose antes de colocar al cliente; cápsula libre'
            if ($stage -eq 'A') {
                $null=Send-N1b $d Host @{action='place';peer=$true;x=-10.5;y=1;z=40.5}
                $cp=Wait-N1b $d Host {param($s) $s.peerCheckpoint -ne 0 -and $s.peerCheckpoint -ne $initial.checkpoint}
                Assert-N1b 'T7-CP1-previo' ($cp.peerCheckpoint -ne $initial.checkpoint) 'Checkpoint autoritativo del cliente antes de salir'
                $closed=Send-N1b $d Cliente @{action='leave'}
                Assert-N1b 'T7-cierre-cliente' ($closed.runners -eq 0 -and $closed.avatars -eq 0 -and $closed.bodies -eq 0 -and $closed.missions -eq 0 -and $closed.closing -eq 1 -and $closed.inactive -eq 1) 'Doble solicitud de salir; una transición Closing/Inactive'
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
        } catch { Add-N1bVerdict "T7-$stage" 'SIN EVIDENCIA' $_.Exception.Message }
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
    } catch { Add-N1bVerdict 'T7-rechazo-victoria' 'SIN EVIDENCIA' $_.Exception.Message } finally {Stop-N1b}
    # No ensancha artificialmente el tick de reinicio: intento real sincronizado con R.
    $d=Join-Path $out 'T7-reinicio';$room=Room-N1b
    try {
        $null=Start-N1b $exe $d Host $room; $null=Ready-N1b $d Host
        $null=Send-N1b $d Host @{action='retry';seconds=4.3} -NoWait
        $null=Start-N1b $exe $d Cliente $room
        $null=Wait-N1b $d Host {param($s) $s.restarts -gt 0}
        Start-Sleep -Seconds 3
        $events=@(Import-Csv (Join-Path $d 'Host.csv') | Where-Object {$_.event -eq 'connect_request' -and $_.value -match 'restarting=True'})
        $c=Read-N1b $d Cliente
        if (!$events.Count) { Add-N1bVerdict 'T7-rechazo-reinicio' 'SIN EVIDENCIA' 'La negociación no coincidió con el tick real de reinicio; repetir. Host.csv conserva cierre de admisión.' }
        else { Assert-N1b 'T7-rechazo-reinicio' ($c -and !$c.ready -and $c.inactive -gt 0) 'connect_request real con restarting=True y cliente rechazado' }
    } catch {Add-N1bVerdict 'T7-rechazo-reinicio' 'SIN EVIDENCIA' $_.Exception.Message} finally {Stop-N1b}
}
function Test-T8 {
    foreach($leaving in 'Cliente','Host') {
        $d=Join-Path $out "T8-sale-$leaving";$room=Room-N1b
        try {
            $null=Start-N1b $exe $d Host $room;$null=Ready-N1b $d Host
            $null=Start-N1b $exe $d Cliente $room;$null=Ready-N1b $d Cliente
            $null=Send-N1b $d Host @{action='plan';plan='T1';target='A'}
            $closed=Send-N1b $d $leaving @{action='leave'}
            Assert-N1b "T8-$leaving-cierre-unico" ($closed.closing -eq 1 -and $closed.inactive -eq 1 -and $closed.runners -eq 0 -and $closed.avatars -eq 0 -and $closed.bodies -eq 0 -and $closed.missions -eq 0) 'Cierre solicitado dos veces, sin objetos de red vivos'
            if($leaving -eq 'Cliente') {
                $null=Wait-N1b $d Host {param($s) $s.players -eq 1}
                $h=Send-N1b $d Host @{action='plan';plan='T1';target='victory'}
                Assert-N1b 'T8-host-termina-solo' ($h.victory -and $h.players -eq 1) 'Host continúa la misión conservada y gana'
            } else {
                $c=Wait-N1b $d Cliente {param($s) $s.menu -and $s.runners -eq 0}
                Assert-N1b 'T8-cliente-menu-aviso' ($c.notice -and $c.closing -eq 1 -and $c.inactive -eq 1 -and $c.avatars -eq 0 -and $c.bodies -eq 0 -and $c.missions -eq 0) 'Menú real + texto visible de pérdida del host + objetos retirados'
            }
        } catch { Add-N1bVerdict "T8-$leaving" 'SIN EVIDENCIA' $_.Exception.Message } finally {Stop-N1b}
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
            $null=Send-N1b $d Host @{action='shot';target='C2';tick=$tick;seconds=10} -NoWait
            $offset=if($variant -eq 'aproximados'){1}else{0}
            $null=Send-N1b $d Cliente @{action='shot';target='C2';tick=$tick+$offset;seconds=10} -NoWait
            $null=Wait-N1b $d Host {param($s) $s.done}
            $null=Wait-N1b $d Cliente {param($s) $s.done}
            Start-Sleep -Seconds 3
            $rows=@(Import-Csv (Join-Path $d 'Host.csv'))
            $accepted=@($rows | Where-Object {$_.event -eq 'ability_result' -and $_.value -eq 'Accepted' -and $_.detail -match 'logical_target=C2;'})
            $apps=@($rows | Where-Object {$_.event -eq 'application' -and $_.value -eq 'Push'})
            $keys=@($accepted | ForEach-Object { $_.actor+':'+([regex]::Match($_.detail,'command=\d+;generation=\d+')).Value } | Select-Object -Unique)
            Assert-N1b "T9-$variant-dos-comandos" ($accepted.Count -eq 2 -and $keys.Count -eq 2 -and @($accepted.actor | Select-Object -Unique).Count -eq 2) 'Dos actores, command/generation distintos, Accepted sobre la misma caja lógica'
            Assert-N1b "T9-$variant-aplicaciones" ($apps.Count -eq 2 -and $accepted.Count -eq 2) 'ManipulationAccepted: exactamente dos aplicaciones físicas'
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
            Assert-N1b "T9-$variant-pose-final" (Compare-N1bPose $d) 'Poses y rotaciones de todas las cajas: 0.10 m / 3 grados tras asentamiento'
        } catch {Add-N1bVerdict "T9-$variant" 'SIN EVIDENCIA' $_.Exception.Message} finally {Stop-N1b}
    }
}
try {
    if($Scenario -in 'All','T7'){Test-T7}
    if($Scenario -in 'All','T8'){Test-T8}
    if($Scenario -in 'All','T9'){Test-T9}
} finally {Stop-N1b;Export-N1b $out}
$logs=@(Get-ChildItem -LiteralPath $out -Recurse -Filter '*.log' | ForEach-Object {
    $count=@(Select-String -LiteralPath $_.FullName -Pattern 'Exception|\[Error').Count
    [pscustomobject]@{log=$_.FullName;errores=$count}
})
$logs | Export-Csv -LiteralPath (Join-Path $out 'errores.csv') -NoTypeInformation -Encoding UTF8
Assert-N1b 'logs-sin-errores' (@($logs | Where-Object errores -gt 0).Count -eq 0) 'errores.csv; revisar también advertencias de Fusion'
Export-N1b $out
if (@($script:N1bVerdicts | Where-Object resultado -ne 'PASA').Count) { throw "QA-N1b incompleto: revisar $out\veredictos.csv" }
