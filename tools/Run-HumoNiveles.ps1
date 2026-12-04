<#
.SYNOPSIS
Humo 1P/2P de N1–N3 en un ejecutable (F5-10): arranca cada nivel en individual y en cooperativo
(Start-CoopLab) durante unos segundos y cuenta excepciones/errores en los logs. No certifica jugabilidad.
.EXAMPLE
./tools/Run-HumoNiveles.ps1 -Build ./Builds/F5-10b/Fracture.exe -OutputDirectory ./QA_Salida/F5-10/humo_b
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Build,
    [Parameter(Mandatory = $true)][string]$OutputDirectory,
    [string[]]$Scenes = @('N1_Experimento', 'N2_CampoMagnetico', 'N3_AccesoNucleo'),
    [ValidateRange(10, 300)][int]$Seconds = 25,
    [ValidateSet('Legacy','D058')][string]$Profile = 'Legacy'
)
$ErrorActionPreference = 'Stop'
$toolsDir = if ($PSScriptRoot) { $PSScriptRoot } else { Join-Path (Get-Location).Path 'tools' }
if ($Profile -eq 'D058') {
    if ($PSBoundParameters.ContainsKey('Scenes')) { throw 'D058 usa exclusivamente el catálogo Campana_D058; para un subconjunto usar Run-D058Humo -Levels' }
    & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Humo.ps1')))) -Build $Build -OutputDirectory $OutputDirectory -Seconds $Seconds
    return
}
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Usa una carpeta nueva para conservar evidencia' }
$null = New-Item -ItemType Directory -Path $OutputDirectory
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$buildPath = (Resolve-Path -LiteralPath $Build).Path

function Measure-Log([string]$path) {
    if (!(Test-Path -LiteralPath $path)) { return [pscustomobject]@{ Exceptions = -1; Errors = -1 } }
    $exc = @(Select-String -LiteralPath $path -Pattern 'Exception' -SimpleMatch).Count
    # Además de los errores de Unity, los fallos de montaje de red que el proyecto registra como avisos
    # (plantilla o disposición que no casa entre host y cliente).
    $err = @(Select-String -LiteralPath $path -Pattern '^(Error|.*\[Error\])|No se pudo aplicar|requiere una entrada válida').Count
    [pscustomobject]@{ Exceptions = $exc; Errors = $err }
}

$rows = @()
foreach ($scene in $Scenes) {
    $log1 = Join-Path $out "$scene`_1P.log"
    $p = Start-Process -FilePath $buildPath -WorkingDirectory (Split-Path -Parent $buildPath) -WindowStyle Hidden -PassThru `
        -ArgumentList ('-fracture-individual -fracture-scene ' + $scene + ' -fracture-report -logFile "' + $log1 + '"')
    Start-Sleep -Seconds $Seconds
    if (!$p.HasExited) { $p.Kill(); $p.WaitForExit() }
    $m = Measure-Log $log1
    $rows += [pscustomobject]@{ Escena = $scene; Modo = '1P'; Excepciones = $m.Exceptions; Errores = $m.Errors }

    $dir2 = Join-Path $out "$scene`_2P"
    & (Join-Path $toolsDir 'Start-CoopLab.ps1') -Build $buildPath -JoinDelay 6 -Seconds $Seconds -OutputDirectory $dir2 `
        -HostArguments @('-fracture-scene', $scene) -ClientArguments @('-fracture-scene', $scene) | Out-Null
    foreach ($role in 'host', 'client') {
        $m = Measure-Log (Join-Path $dir2 "$role.log")
        $playing = (Test-Path (Join-Path $dir2 "$role.log")) -and (Select-String -LiteralPath (Join-Path $dir2 "$role.log") -Pattern '\[Sesión\] Playing' -Quiet)
        $rows += [pscustomobject]@{ Escena = $scene; Modo = "2P-$role"; Excepciones = $m.Exceptions; Errores = $m.Errors; Playing = $playing }
    }
}
$rows | Format-Table -AutoSize | Out-String | Set-Content -LiteralPath (Join-Path $out 'RESUMEN.txt') -Encoding UTF8
$rows | Format-Table -AutoSize
