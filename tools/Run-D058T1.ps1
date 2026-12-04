<# B8b/B8e D058. Guiado por defecto; -Auto solo con -Preparation Synthetic (acción/efecto N2/N3). Véase docs/QA/D-058/B8e_AUTO_INFORME.md. #>
[CmdletBinding()]
param(
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateSet('Both','Host','Client')][string]$Operator='Both',
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@(),
    [ValidateSet('Continuous','Synthetic')][string]$Preparation='Continuous',
    [ValidateSet('N2','N3')][string]$SyntheticLevel='N2',
    [ValidateRange(60,3600)][int]$TimeoutSeconds=900,
    [switch]$Auto,
    [switch]$ValidateOnly
)
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
if ($Levels.Count -eq 0) { $Levels=if ($Preparation -eq 'Continuous') {@('N1')} else {@($SyntheticLevel)} }
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1')))
$options=@{Scenario=$(if ($Preparation -eq 'Continuous') {@('T1')} else {@('T1Synthetic')});Build=$Build;OutputDirectory=$OutputDirectory;Mode=$Mode;Operator=$Operator;Levels=$Levels;TimeoutSeconds=$TimeoutSeconds;ValidateOnly=$ValidateOnly}

$options.Auto=$Auto
& $runner @options

