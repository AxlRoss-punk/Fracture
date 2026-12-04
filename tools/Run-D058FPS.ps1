<# B8b/B8e D058. GUIADO: requiere carga natural, expulsiones y foco. Auto rechaza esta ruta. Véase docs/QA/D-058/B8e_AUTO_INFORME.md. #>
[CmdletBinding()]
param(
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateSet('Both','Host','Client')][string]$Operator='Both',
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@('N1','N2','N3'),
    [ValidateSet('Both','b','c')][string]$Load='Both',
    [ValidateRange(10,120)][int]$Warmup=30,
    [ValidateRange(60,3600)][int]$TimeoutSeconds=900,
    [switch]$Auto,
    [switch]$ValidateOnly
)
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1')))
$options=@{Scenario=$(if ($Load -eq 'Both') {@('FPSb','FPSc')} else {@('FPS'+$Load)});Build=$Build;OutputDirectory=$OutputDirectory;Mode=$Mode;Operator=$Operator;Levels=$Levels;TimeoutSeconds=$TimeoutSeconds;ValidateOnly=$ValidateOnly}
$options.Repetitions=3;$options.Warmup=$Warmup
$options.Auto=$Auto
& $runner @options

