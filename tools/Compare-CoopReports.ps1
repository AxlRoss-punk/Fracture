<#
.SYNOPSIS
Compara muestras [Mundo] de la misma sala/época/identidad. Es una sonda de convergencia, no una prueba visual.
.EXAMPLE
./tools/Compare-CoopReports.ps1 -HostLog ./host.log -ClientLog ./client.log -RequireRestart
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$HostLog,
    [Parameter(Mandatory = $true)][string]$ClientLog,
    [ValidateRange(1, 100)][int]$ExpectedBodies = 5,
    [ValidateRange(0.01, 10)][double]$PositionTolerance = 0.35,
    [ValidateRange(0.1, 180)][double]$AngleTolerance = 10,
    [ValidateRange(0.01, 10)][double]$TimeTolerance = 0.75,
    [ValidateRange(1, 10000)][int]$MinimumMatches = 3,
    [ValidateRange(0, 100)][int]$MaxIncompleteStreak = 3,
    [switch]$RequireMoved,
    [switch]$RequireGravity,
    [switch]$RequireRestart
)
$ErrorActionPreference = 'Stop'
function Read-Reports([string]$path, [string]$role) {
    $seenComplete = $false
    $incompleteStreak = 0
    foreach ($line in Get-Content -LiteralPath $path -Encoding UTF8) {
        $index = $line.IndexOf('[Mundo] ')
        if ($index -lt 0) { continue }
        $sample = $line.Substring($index + 8) | ConvertFrom-Json
        if ($sample.role -ne $role) { throw "Rol incorrecto en $path" }
        if ($sample.expectedBodies -ne $ExpectedBodies) { throw "Catálogo incorrecto en $path" }
        # La llegada de objetos puede repartirse entre snapshots, y un reinicio los recrea: se tolera una
        # transición acotada sin comparar la muestra parcial, pero no la pérdida persistente de un cuerpo.
        if (@($sample.bodies).Count -ne $ExpectedBodies) {
            if ($seenComplete -and ++$incompleteStreak -gt $MaxIncompleteStreak) {
                throw "Pérdida persistente de cuerpos en ${path}: $incompleteStreak muestras seguidas incompletas."
            }
            continue
        }
        $seenComplete = $true
        $incompleteStreak = 0
        $ids = @($sample.bodies | ForEach-Object { $_.catalog })
        if (@($ids | Select-Object -Unique).Count -ne $ExpectedBodies -or
            @($ids | Where-Object { $_ -lt 1 -or $_ -gt $ExpectedBodies }).Count -gt 0) {
            throw "CatalogId ausente o duplicado en $path"
        }
        $sample
    }
}
function Distance($a, $b) {
    [Math]::Sqrt([Math]::Pow($a.x - $b.x, 2) + [Math]::Pow($a.y - $b.y, 2) + [Math]::Pow($a.z - $b.z, 2))
}
function Angle($a, $b) {
    $dot = [Math]::Abs($a.x*$b.x + $a.y*$b.y + $a.z*$b.z + $a.w*$b.w)
    2 * [Math]::Acos([Math]::Min(1, $dot)) * 180 / [Math]::PI
}
function Equivalent($hostSample, $clientSample) {
    if ($hostSample.first -ne $clientSample.first -or $hostSample.second -ne $clientSample.second -or
        $hostSample.completed -ne $clientSample.completed -or $hostSample.sentinels -ne $clientSample.sentinels -or
        $hostSample.sentinelState -ne $clientSample.sentinelState -or
        [Math]::Abs($hostSample.firstProgress - $clientSample.firstProgress) -gt 0.15 -or
        [Math]::Abs($hostSample.secondProgress - $clientSample.secondProgress) -gt 0.15 -or
        $hostSample.sentinelGravity -ne $clientSample.sentinelGravity -or
        [Math]::Abs($hostSample.sentinelExpires - $clientSample.sentinelExpires) -gt 0.05 -or
        [Math]::Abs($hostSample.sentinelDuration - $clientSample.sentinelDuration) -gt 0.001) { return $false }
    if ($hostSample.sentinels -gt 0 -and (Distance $hostSample.sentinelPosition $clientSample.sentinelPosition) -gt $PositionTolerance) { return $false }
    foreach ($body in $clientSample.bodies) {
        $other = @($hostSample.bodies | Where-Object { $_.catalog -eq $body.catalog })[0]
        if ($other.networkId -ne $body.networkId -or [Math]::Abs($other.mass - $body.mass) -gt 0.001 -or
            (Distance $other.scale $body.scale) -gt 0.001 -or
            (Distance $other.position $body.position) -gt $PositionTolerance -or
            (Angle $other.rotation $body.rotation) -gt $AngleTolerance -or
            $other.gravity -ne $body.gravity -or [Math]::Abs($other.expires - $body.expires) -gt 0.05 -or
            [Math]::Abs($other.duration - $body.duration) -gt 0.001) { return $false }
    }
    return $true
}
$hostSamples = @(Read-Reports $HostLog 'host')
$clientSamples = @(Read-Reports $ClientLog 'cliente')
if ($hostSamples.Count -eq 0 -or $clientSamples.Count -eq 0) { throw 'Faltan informes completos en uno de los procesos.' }
$rooms = @(@($hostSamples.room) + @($clientSamples.room) | Select-Object -Unique)
if ($rooms.Count -ne 1) { throw 'Los logs deben pertenecer a una sola sala común.' }
$matches = @()
$misses = 0
foreach ($clientSample in $clientSamples) {
    $inWindow = @($hostSamples | Where-Object { [Math]::Abs($_.time - $clientSample.time) -le $TimeTolerance })
    if ($inWindow.Count -eq 0) { continue } # fuera del intervalo temporal compartido con el host
    $candidates = @($inWindow | Where-Object { $_.restart -eq $clientSample.restart } |
        Sort-Object { [Math]::Abs($_.time - $clientSample.time) })
    # Coincidir en el tiempo con otra época es una divergencia, no una muestra sin pareja.
    if ($candidates.Count -eq 0) { ++$misses; continue }
    $matched = $false
    foreach ($candidate in $candidates) {
        if (Equivalent $candidate $clientSample) { $matched = $true; break }
    }
    if ($matched) { $matches += $clientSample } else { ++$misses }
}
if ($matches.Count -lt $MinimumMatches) { throw "Solo $($matches.Count) muestras concordantes; se requieren $MinimumMatches (discrepancias: $misses)." }
# Las transiciones/interpolación pueden perder una muestra, pero no una divergencia persistente.
if ($misses -gt [Math]::Max(2, [Math]::Floor(($matches.Count + $misses) * 0.2))) {
    throw "Divergencia persistente: $misses muestras discrepantes frente a $($matches.Count) concordantes."
}
if ($RequireMoved -and @($matches | Where-Object {
    @($_.bodies | Where-Object { (Distance $_.position $_.initialPosition) -gt 0.5 }).Count -gt 0
}).Count -eq 0) { throw 'No se observó ninguna caja desplazada en muestras concordantes.' }
if ($RequireGravity -and @($matches | Where-Object { @($_.bodies | Where-Object { $_.gravity }).Count -gt 0 }).Count -eq 0) {
    throw 'No se observó gravedad activa con caducidad concordante.'
}
if ($RequireRestart) {
    $restarts = @($hostSamples | Where-Object { $_.reason -eq 'reinicio' })
    if ($restarts.Count -eq 0) { throw 'Falta el informe autoritativo del reinicio.' }
    foreach ($restart in $restarts) {
        if ($restart.first -or $restart.second -or $restart.completed -or $restart.sentinels -ne 1 -or $restart.sentinelState -ne 0 -or
            $restart.sentinelGravity -or $restart.sentinelExpires -ne 0 -or $restart.sentinelDuration -ne 0 -or
            (Distance $restart.sentinelPosition $restart.initialSentinelPosition) -gt 0.01 -or
            (Angle $restart.sentinelRotation $restart.initialSentinelRotation) -gt 0.1 -or
            @($restart.bodies | Where-Object { $_.gravity -or $_.expires -ne 0 -or $_.duration -ne 0 -or
                (Distance $_.scale $_.initialScale) -gt 0.001 -or [Math]::Abs($_.mass - $_.initialMass) -gt 0.001 -or
                (Distance $_.position $_.initialPosition) -gt 0.01 -or (Angle $_.rotation $_.initialRotation) -gt 0.1 }).Count -gt 0) {
            throw "Reinicio $($restart.restart) no restauró el laboratorio."
        }
        if (@($restart.players).Count -ne 2 -or @($restart.players | Where-Object { $_.downed -or $_.blocked -or
            $_.retry -ne 0 -or $_.graceUntil -le $restart.time }).Count -gt 0) { throw 'Reinicio sin dos jugadores activos con gracia.' }
        foreach ($player in $restart.players) {
            if (@($restart.initialSpawns | Where-Object { (Distance $_ $player.position) -le 0.01 }).Count -eq 0) {
                throw 'Un jugador no reapareció en Inicio.'
            }
        }
        if (@($matches | Where-Object { $_.restart -eq $restart.restart }).Count -eq 0) { throw 'El cliente no confirmó la época reiniciada.' }
    }
}
[pscustomobject]@{ Room = $rooms[0]; Matched = $matches.Count; Mismatched = $misses
    Epochs = @($matches.restart | Select-Object -Unique); Result = 'Convergencia observada dentro de las tolerancias' }
