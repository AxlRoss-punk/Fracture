<# B8b D058. GUIADO: requiere jugar en la build; no abre Unity. Consulte docs/QA/D-058/B8b_INFORME.md. #>
[CmdletBinding()]
param(
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateSet('Both','Host','Client')][string]$Operator='Both',
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@('N1'),
    [ValidateSet('All','early','edge','late')][string]$Trial='All',
    [ValidateRange(60,3600)][int]$TimeoutSeconds=900,
    [switch]$ValidateOnly
)
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1')))
$options=@{Scenario=$(if ($Trial -eq 'All') {@('Q3early','Q3edge','Q3late')} else {@('Q3'+$Trial)});Build=$Build;OutputDirectory=$OutputDirectory;Mode=$Mode;Operator=$Operator;Levels=$Levels;TimeoutSeconds=$TimeoutSeconds;ValidateOnly=$ValidateOnly}

& $runner @options

