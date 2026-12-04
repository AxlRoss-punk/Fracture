<# D058. Guiado por defecto; -Auto B8h: N2 Offline/Host con preparación QA declarada. No abre Unity. #>
[CmdletBinding()]
param(
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateSet('Both','Host','Client')][string]$Operator='Both',
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@('N2'),
    [ValidateRange(60,3600)][int]$TimeoutSeconds=900,
    [switch]$Auto,
    [switch]$ValidateOnly
)
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1')))
$options=@{Scenario=@('Q6a');Build=$Build;OutputDirectory=$OutputDirectory;Mode=$Mode;Operator=$Operator;Levels=$Levels;TimeoutSeconds=$TimeoutSeconds;ValidateOnly=$ValidateOnly}
$options.Auto=$Auto
if ($Auto -and !$PSBoundParameters.ContainsKey('Operator')) {$options.Operator='Host'}

& $runner @options

