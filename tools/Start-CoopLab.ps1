<#
.SYNOPSIS
Lanza una build común en dos procesos, con sala única y logs separados (F3-08d/D-030).
.EXAMPLE
./tools/Start-CoopLab.ps1 -Build ./Builds/MVP/Fracture.exe -JoinDelay 6 -Seconds 30
.EXAMPLE
./tools/Start-CoopLab.ps1 -Build ./Builds/MVP/Fracture.exe -JoinDelay 15 -Seconds 0 -Visible
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Build,
    [ValidateRange(0, 600)][double]$JoinDelay = 6,
    [ValidateRange(0, 3600)][int]$Seconds = 30,
    [string[]]$HostArguments = @(),
    [string[]]$ClientArguments = @(),
    [string]$OutputDirectory,
    [switch]$Visible
)
$ErrorActionPreference = 'Stop'
$buildPath = (Resolve-Path -LiteralPath $Build).Path
if ([IO.Path]::GetExtension($buildPath) -ne '.exe') { throw 'Build debe ser el ejecutable de Windows.' }
$room = 'f308d-' + [guid]::NewGuid().ToString('N').Substring(0, 12)
if (!$OutputDirectory) { $OutputDirectory = Join-Path $PSScriptRoot "../Temp/F3-08d-runs/$room" }
$null = New-Item -ItemType Directory -Path $OutputDirectory -Force
$outputPath = (Resolve-Path -LiteralPath $OutputDirectory).Path
$hostLog = Join-Path $outputPath 'host.log'
$clientLog = Join-Path $outputPath 'client.log'
if ((Test-Path -LiteralPath $hostLog) -or (Test-Path -LiteralPath $clientLog)) { throw 'Usa un directorio sin logs previos.' }

function Quote-Argument([string]$value) {
    # Escape de argumentos Windows; no se ejecuta un shell intermedio.
    '"' + (($value -replace '(\\*)"', '$1$1\"') -replace '(\\+)$', '$1$1') + '"'
}
function Launch([string[]]$arguments) {
    $style = if ($Visible) { 'Normal' } else { 'Hidden' }
    Start-Process -FilePath $buildPath -WorkingDirectory (Split-Path -Parent $buildPath) -WindowStyle $style `
        -ArgumentList (($arguments | ForEach-Object { Quote-Argument $_ }) -join ' ') -PassThru
}

$hostArgs = @('-fracture-host', $room, '-fracture-report', '-logFile', $hostLog) + $HostArguments
$clientArgs = @('-fracture-join', $room, '-fracture-join-delay', $JoinDelay.ToString([Globalization.CultureInfo]::InvariantCulture),
    '-fracture-report', '-logFile', $clientLog) + $ClientArguments
$hostProcess = $null
$clientProcess = $null
try {
    $hostProcess = Launch $hostArgs
    $deadline = [DateTime]::UtcNow.AddSeconds(45)
    do {
        if ($hostProcess.HasExited) { throw "El host terminó. Revisa $hostLog" }
        $ready = (Test-Path -LiteralPath $hostLog) -and
            (Select-String -LiteralPath $hostLog -Encoding UTF8 -Pattern '\[Sesión\] Playing' -Quiet)
        if (!$ready) { Start-Sleep -Milliseconds 200 }
    } while (!$ready -and [DateTime]::UtcNow -lt $deadline)
    if (!$ready) { throw "El host no llegó a Playing en 45 s. Revisa $hostLog" }
    $clientProcess = Launch $clientArgs
    $run = [pscustomobject]@{ Room = $room; Build = $buildPath; HostPid = $hostProcess.Id; ClientPid = $clientProcess.Id
        HostLog = $hostLog; ClientLog = $clientLog; HostArguments = $hostArgs; ClientArguments = $clientArgs }
    $run | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $outputPath 'run.json') -Encoding UTF8
    $run
    if ($Seconds -eq 0) { return } # QA interactiva: el usuario conserva ambos procesos.
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    while ([DateTime]::UtcNow -lt $deadline -and !$hostProcess.HasExited -and !$clientProcess.HasExited) {
        Start-Sleep -Milliseconds 250
    }
} finally {
    if ($Seconds -gt 0 -or $null -eq $clientProcess) {
        # Solo procesos creados por esta ejecución; no busca ni termina otras partidas.
        foreach ($process in @($clientProcess, $hostProcess)) {
            if ($null -ne $process -and !$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        }
    }
}
