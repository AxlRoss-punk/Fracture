<# Pruebas externas puras y evidencia SINTETICA de los lectores PowerShell; no lanza el juego. #>
[CmdletBinding()]
param([string]$OutputDirectory='Temp/QA-N1b-tool-tests',
    [string]$Nunit='C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Data/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'N1b.Common.ps1')
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$null=New-Item -ItemType Directory -Force -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$checks=0
function Check([bool]$ok,[string]$name) { if(!$ok){throw "FALLA sintetica: $name"}; $script:checks++; Write-Host "PASA sintetico: $name" }
foreach($name in 'N1b.Common','Run-N1bQa','Medir-FPS-Carga-N1','Compile-N1b','Test-N1bTools') {
    $tokens=$null;$parseErrors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "$name.ps1"),[ref]$tokens,[ref]$parseErrors)
    Check (@($parseErrors).Count -eq 0) "parser $name"
}
# Protocolo de orden: IDs monotónicos y serialización real en ruta con espacios.
$d=Join-Path $out 'evidencia sintetica'
$null=New-Item -ItemType Directory -Force -Path $d
$one=Send-N1b $d Host @{action='shot';tick=100} -NoWait
$two=Send-N1b $d Host @{action='shot';tick=101} -NoWait
$command=Get-Content -LiteralPath (Join-Path $d 'Host.command.json') -Raw -Encoding UTF8 | ConvertFrom-Json
Check ($one -eq 1 -and $two -eq 2 -and $command.id -eq 2 -and $command.tick -eq 101) 'orden atomica e ID'
Check ($null -eq (Read-N1b $d Host)) 'estado ausente no es un ack'
Set-Content -LiteralPath (Join-Path $d 'Host.state.json') -Value '{truncado' -Encoding UTF8
Check ($null -eq (Read-N1b $d Host)) 'estado truncado no es un ack'
$rows=@(1..5 | ForEach-Object { [pscustomobject]@{event='body_pose';target="C$_";x='0';y='0';z='0';detail='rotation=0;0;0;1;velocity=0;0;0'} })
$rows | Export-Csv -LiteralPath (Join-Path $d 'Host.csv') -NoTypeInformation
$rows | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (Compare-N1bPose $d) 'cinco poses convergentes'
Check (Compare-N1bPose $d -RequireRest) 'cinco cajas asentadas'
$moving=@($rows | ForEach-Object { $_ | Select-Object * })
$moving[0].detail='rotation=0;0;0;1;velocity=1;0;0'
$moving | Export-Csv -LiteralPath (Join-Path $d 'Host.csv') -NoTypeInformation
Check (!(Compare-N1bPose $d -RequireRest)) 'rechaza convergencia aun en movimiento'
$rows | Export-Csv -LiteralPath (Join-Path $d 'Host.csv') -NoTypeInformation
$rows[0].detail='rotation=0;0;0;-1;velocity=0;0;0'
$rows | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (Compare-N1bPose $d) 'cuaterniones antipodales equivalentes'
$rows[0].x='0.11'
$rows | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (!(Compare-N1bPose $d)) 'rechaza divergencia de posicion'
$rows[0].x='NaN'
$rows | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (!(Compare-N1bPose $d)) 'rechaza NaN'
$rows[0].x='0'; $rows[0].detail='rotation=0;0.0871557;0;0.9961947;velocity=0;0;0'
$rows | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (!(Compare-N1bPose $d)) 'rechaza divergencia de rotacion'
$rows | Select-Object -First 4 | Export-Csv -LiteralPath (Join-Path $d 'Cliente.csv') -NoTypeInformation
Check (!(Compare-N1bPose $d)) 'rechaza catalogo incompleto'
Write-Host "PowerShell: $checks comprobaciones sinteticas"
# Ejecuta los mismos tests NUnit puros que se importan en EditMode, mediante reflexión externa.
$program=@'
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Fracture.Tests.EditMode;
class Program {
    static int Main() {
        int passed=0, failed=0;
        foreach (var method in typeof(N1bEvidenceTests).GetMethods()) {
            var cases=method.GetCustomAttributes<TestCaseAttribute>().Select(a=>a.Arguments).ToArray();
            if(cases.Length==0 && method.GetCustomAttribute<TestAttribute>()!=null) cases=new[]{Array.Empty<object>()};
            foreach(var args in cases) {
                try { method.Invoke(new N1bEvidenceTests(),args); ++passed; }
                catch(Exception e) { ++failed; Console.WriteLine("FALLA "+method.Name+": "+(e.InnerException??e)); }
            }
        }
        Console.WriteLine($"NUnit puro externo: {passed} PASA / {failed} FALLA. No ejecuta Unity.");
        return failed==0 ? 0 : 1;
    }
}
'@
[IO.File]::WriteAllText((Join-Path $out 'Program.cs'),$program)
$sources=@((Join-Path $project 'Assets/01_Scripts/Contracts/N1bEvidence.cs'),(Join-Path $project 'Assets/Tests/EditMode/N1bEvidenceTests.cs'))
$items=($sources | ForEach-Object {'<Compile Include="'+[Security.SecurityElement]::Escape($_)+'" />'}) -join "`n"
$xml='<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreSources>'+[Security.SecurityElement]::Escape($out)+'</RestoreSources></PropertyGroup><ItemGroup><Compile Include="Program.cs" />'+$items+'<Reference Include="nunit.framework"><HintPath>'+[Security.SecurityElement]::Escape($Nunit)+'</HintPath></Reference></ItemGroup></Project>'
[IO.File]::WriteAllText((Join-Path $out 'PureTests.csproj'),$xml)
$env:DOTNET_CLI_HOME=Join-Path $project 'Temp/dotnet-home'
& dotnet run --project (Join-Path $out 'PureTests.csproj') 2>&1 | Tee-Object -FilePath (Join-Path $out 'pure-tests.log')
if($LASTEXITCODE -ne 0) {throw 'Fallaron las pruebas NUnit puras externas'}
