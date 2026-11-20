<# Compilación C# externa, sin abrir Unity ni ejecutar weaving/pruebas del Editor.
   Usa las referencias de una importación existente del MISMO Unity/Fusion. #>
[CmdletBinding()]
param([string]$ReferenceProject='D:\RV\Fracture', [string]$OutputDirectory='Temp/QA-N1b-compile')
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$reference=(Resolve-Path -LiteralPath $ReferenceProject).Path
$null=New-Item -ItemType Directory -Force -Path $OutputDirectory
$output=(Resolve-Path -LiteralPath $OutputDirectory).Path
$bee=Get-ChildItem -LiteralPath (Join-Path $reference 'Library/Bee/artifacts') -Directory |
    Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'Fracture.Tests.EditMode.rsp') } |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (!$bee) { throw 'Faltan referencias Bee de una importación existente con EditMode' }
$sdk=(& dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw 'No se encontró SDK .NET' }
$csc=Join-Path $Matches[2] ($Matches[1]+'/Roslyn/bincore/csc.dll')
$modules=[ordered]@{
    'Fracture.Contracts'='Assets/01_Scripts/Contracts'
    'Fracture.Gameplay'='Assets/01_Scripts/Gameplay'
    'Fracture.Physics'='Assets/01_Scripts/Physics'
    'Fracture.Missions'='Assets/01_Scripts/Missions'
    'Fracture.AI'='Assets/01_Scripts/AI'
    'Fracture.Networking'='Assets/01_Scripts/Networking'
    'Fracture.UI'='Assets/01_Scripts/UI'
    'Fracture.Offline'='Assets/01_Scripts/Composition'
    'Fracture.Networking.Fusion'='Assets/01_Scripts/Networking/Fusion'
    'Assembly-CSharp'='Assets/01_Scripts/QA'
    'Fracture.Tests.EditMode'='Assets/Tests/EditMode'
}
$log=Join-Path $output 'compilacion.log'
Set-Content -LiteralPath $log -Value "Referencias: $($bee.FullName); SDK: $sdk" -Encoding UTF8
foreach ($name in $modules.Keys) {
    $lines=Get-Content -LiteralPath (Join-Path $bee.FullName "$name.rsp") -Encoding UTF8
    $rsp=New-Object 'Collections.Generic.List[string]'
    foreach ($line in $lines) {
        if ($line -match '^".*\.cs"$|^-out:|^-refout:|^-analyzer|^/additionalfile:|^-additionalfile:') { continue }
        if ($line -match '^-r:"(.+)"$') {
            $path=$Matches[1]
            $file=[IO.Path]::GetFileName($path) -replace '\.ref\.dll$','.dll'
            $dependency=[IO.Path]::GetFileNameWithoutExtension($file)
            if ($modules.Contains($dependency)) {
                $path=Join-Path $output $file
                if (!(Test-Path -LiteralPath $path)) { throw "Dependencia sin compilar: $dependency para $name" }
            } elseif (![IO.Path]::IsPathRooted($path)) {
                $root=if($path.StartsWith('Assets/')){$project}else{$reference}
                $path=Join-Path $root $path
            }
            $rsp.Add('-r:"'+$path+'"')
        } else { $rsp.Add($line) }
    }
    $rsp.Add('-out:"'+(Join-Path $output "$name.dll")+'"')
    # Cada assembly de este bloque vive en una sola carpeta; Networking/Fusion es otro assembly.
    foreach ($source in Get-ChildItem -LiteralPath (Join-Path $project $modules[$name]) -Filter '*.cs' -File) {
        $rsp.Add('"'+$source.FullName+'"')
    }
    $path=Join-Path $output "$name.rsp"
    [IO.File]::WriteAllLines($path,$rsp)
    Add-Content -LiteralPath $log -Value "Compilando $name" -Encoding UTF8
    & dotnet $csc "@$path" 2>&1 | Add-Content -LiteralPath $log -Encoding UTF8
    if ($LASTEXITCODE -ne 0) { throw "C# falló en $name; revisar $log" }
    Write-Host "$name : compilado"
}
Write-Host "11 assemblies compilados. No equivale a build, weaving ni EditMode ejecutado: $log"
