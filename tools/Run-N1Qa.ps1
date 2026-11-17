<#
.SYNOPSIS
QA-ARN: ejecutable Windows, 1P y/o dos procesos; conserva CSV/logs y compara sin certificar Unity.
.EXAMPLE
./tools/Run-N1Qa.ps1 -Build ./Builds/N1/Fracture.exe -Scenario T1 -OutputDirectory ./QA_Salida/N1/T1 -Teleport
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Build,
    [ValidateSet('All','Offline','Coop')][string]$Mode='All',
    [ValidateSet('T1','T2','T3','T4','T5','T6','T10','T12a','T12b','T12c')][string]$Scenario='T1',
    [string]$HostScenario,
    [string]$ClientScenario='Quieto',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$RunId='n1',
    [ValidateRange(60,600)][int]$TimeoutSeconds=240,
    [switch]$Teleport,
    [switch]$Visible
)
$ErrorActionPreference='Stop'
# Invocado como scriptblock (guía), $PSScriptRoot está vacío: usar tools/ bajo el directorio actual.
$toolsDir=if ($PSScriptRoot) { $PSScriptRoot } else { Join-Path (Get-Location).Path 'tools' }
if (!$HostScenario) { $HostScenario=$Scenario }
if ($RunId -notmatch '^[\p{L}\p{Nd}_-]{1,80}$') { throw 'RunId invalido' }
$cases=@('T1','T2','T3','T4','T5','T6','T10','T12a','T12b','T12c','Quieto')
if ($cases -cnotcontains $HostScenario -or $cases -cnotcontains $ClientScenario) { throw 'Guion de rol invalido' }
if ($HostScenario -ne $Scenario -and $ClientScenario -ne $Scenario) { throw 'Un rol debe ejecutar Scenario para comparar con Offline' }
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Usa una carpeta nueva para conservar evidencia' }
$buildPath=(Resolve-Path -LiteralPath $Build).Path
if ([IO.Path]::GetExtension($buildPath) -ne '.exe') { throw 'Build debe ser un ejecutable Windows' }
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
function Quote-Argument([string]$value) { '"' + (($value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Qa-Arguments([string]$Case,[string]$Peer) {
    $result=@('-fracture-qa-run',$Case,'-fracture-qa-peer-run',$Peer,'-fracture-qa-out',$out,'-fracture-qa-id',$RunId)
    if ($Teleport) { $result+='-fracture-qa-teleport' }
    $result
}
function Wait-Qa([Diagnostics.Process[]]$Processes,[string[]]$CsvPaths) {
    $deadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    do {
        $done=$true
        foreach ($path in $CsvPaths) {
            if (!(Test-Path -LiteralPath $path) -or !(Select-String -LiteralPath $path -Pattern '"event","(run_end|abort)"' -Quiet)) { $done=$false }
        }
        if ($done) { return }
        foreach ($process in $Processes) { if ($process.HasExited) { return } }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    # Timeout conserva CSV truncado y log; el comparador emite SIN EVIDENCIA.
}
$manifest=[ordered]@{ build=$buildPath; sha256=(Get-FileHash -LiteralPath $buildPath -Algorithm SHA256).Hash;
    run=$RunId; scenario=$Scenario; host=$HostScenario; client=$ClientScenario; teleport=[bool]$Teleport;
    utc=[DateTime]::UtcNow.ToString('o'); mode=$Mode; args=@(); note='Conservar ademas hash/commit del build completo y XML de pruebas' }
$offline=Join-Path $out "equiv_${RunId}_Offline.csv"
$hostCsv=Join-Path $out "equiv_${RunId}_Host.csv"
$clientCsv=Join-Path $out "equiv_${RunId}_Cliente.csv"
try {
    if ($Mode -in @('All','Offline')) {
        $args1=@('-fracture-individual','-logFile',(Join-Path $out 'offline.log')) + @(Qa-Arguments $Scenario 'Quieto')
        $manifest.args+=,@($args1)
        $process=$null
        try {
            $style=if ($Visible) { 'Normal' } else { 'Hidden' }
            $process=Start-Process -FilePath $buildPath -WorkingDirectory (Split-Path -Parent $buildPath) -WindowStyle $style `
                -ArgumentList (($args1 | ForEach-Object { Quote-Argument $_ }) -join ' ') -PassThru
            Wait-Qa @($process) @($offline)
        } finally { if ($process -and !$process.HasExited) { $process.Kill(); $process.WaitForExit() } }
    }
    if ($Mode -in @('All','Coop')) {
        $hostArgs=@(Qa-Arguments $HostScenario $ClientScenario)
        $clientArgs=@(Qa-Arguments $ClientScenario $HostScenario)
        $manifest.args+=,@($hostArgs); $manifest.args+=,@($clientArgs)
        $processes=@()
        try {
            $launch=Join-Path $toolsDir 'Start-CoopLab.ps1'
            $run=& ([scriptblock]::Create([IO.File]::ReadAllText($launch))) -Build $buildPath -JoinDelay 0 -Seconds 0 `
                -HostArguments $hostArgs -ClientArguments $clientArgs -OutputDirectory (Join-Path $out 'coop') -Visible:$Visible
            $processes=@([Diagnostics.Process]::GetProcessById($run.HostPid),[Diagnostics.Process]::GetProcessById($run.ClientPid))
            Wait-Qa $processes @($hostCsv,$clientCsv)
        } finally {
            foreach ($process in $processes) { if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() } }
        }
    }
} catch {
    $manifest['failure']=$_.Exception.Message
    Write-Warning ('Corrida incompleta: ' + $_.Exception.Message)
} finally {
    $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'qa-run.json') -Encoding UTF8
}
$compare=Join-Path $toolsDir 'Compare-Equiv.ps1'
& ([scriptblock]::Create([IO.File]::ReadAllText($compare))) -ToolsDirectory $toolsDir -Offline $offline -HostCsv $hostCsv -ClientCsv $clientCsv -Output (Join-Path $out 'comparacion.csv')
Get-ChildItem -LiteralPath $out -Recurse -Filter '*.log' | ForEach-Object {
    $hits=@(Select-String -LiteralPath $_.FullName -Pattern 'Exception|\[Error|\[QA-N1\] SIN EVIDENCIA')
    [pscustomobject]@{ Log=$_.FullName; ErroresOAbortos=$hits.Count }
} | Export-Csv -LiteralPath (Join-Path $out 'errores.csv') -NoTypeInformation -Encoding UTF8
Write-Output "Evidencia: $out. Visible no garantiza foco; revisar la columna focus de cada rol."
