<# D-060: combate sintético N1; no acredita recorrido ni certificación visual humana. -Build es una build existente, nunca abre Unity. #>
[CmdletBinding()]
param(
    [string]$Build='Builds/D058-B8/Fracture.exe',
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('All','1P','2P')][string]$Mode='All',
    [ValidateRange(60,3600)][int]$TimeoutSeconds=180,
    [switch]$Auto,
    [switch]$ValidateOnly
)
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$runner=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'Run-D058Scenario.ps1')))
& $runner -Scenario @('QBeam') -Build $Build -OutputDirectory $OutputDirectory -Mode $Mode -Operator Both -Levels @('N1') -TimeoutSeconds $TimeoutSeconds -Auto:$Auto -ValidateOnly:$ValidateOnly
