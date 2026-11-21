[CmdletBinding()]
param([string]$OutputDirectory='')
$ErrorActionPreference='Stop'
if(!$OutputDirectory){throw 'Uso: Resumen-QaN2.ps1 -OutputDirectory <salida de Run-QaN2>'}
$path=Join-Path $OutputDirectory 'resumen.csv'
if(!(Test-Path -LiteralPath $path)){throw 'SIN EVIDENCIA: resumen.csv ausente; corrida incompleta'}
$rows=@(Import-Csv -LiteralPath $path)
$rows | Select-Object caso,rol,resultado,variantes | Format-Table -AutoSize
if(!$rows.Count -or @($rows | Where-Object resultado -ne 'PASA').Count){exit 2}
