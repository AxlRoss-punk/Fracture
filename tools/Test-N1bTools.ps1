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
# Rechazo esperado: solo T7-victoria/Cliente, mensajes completos en log Y CSV.
$rejections=@(
    '<color=#144078>[Fusion]</color> Photon.Realtime.OperationException: Game closed (ErrorCode: 32764)',
    'OnJoinRoomFailed(32764, "Game closed")',
    '<color=#144078>[Fusion]</color> [Client] [StartGame] StartGame Failed: [StartGameResult: Ok:False, ShutdownReason: GameClosed, ErrorMessage=Game closed (ErrorCode: 32764), StackTrace=  at Fusion.NetworkRunner.StartGameModeCloud (Fusion.StartGameArgs args) [0x005e3] in <24c122b7699c4bd5813127e9ca9f1d0b>:0 ]'
)
$unexpected=@(
    'NullReferenceException: Game closed (ErrorCode: 32764)',
    ($rejections[0] -replace '32764','32765'),
    ($rejections[2] -replace 'ShutdownReason: GameClosed','ShutdownReason: Error'),
    ($rejections[0]+' NullReferenceException'),
    ($rejections[2]+' [Error] otro fallo'),
    '[Error] Game closed (ErrorCode: 32764)'
)
foreach($message in $rejections) { Check (Test-N1bExpectedRejection $message) 'reconoce rechazo exacto' }
foreach($message in $unexpected) { Check (!(Test-N1bExpectedRejection $message)) 'conserva otros errores' }
$logRoot=Join-Path $out 'filtro logs'
foreach($scenario in 'T7-victoria','T7-reinicio-0','T8-victoria') {
    $folder=Join-Path $logRoot $scenario
    $null=New-Item -ItemType Directory -Force -Path $folder
    foreach($role in 'Cliente','Host','Offline') {
        $rejections+$unexpected | Set-Content -LiteralPath (Join-Path $folder "$role.log") -Encoding UTF8
        @($rejections+$unexpected | ForEach-Object {[pscustomobject]@{event='error';role=$role;value=$_}}) |
            Export-Csv -LiteralPath (Join-Path $folder "$role.csv") -NoTypeInformation -Encoding UTF8
    }
}
foreach($result in Get-N1bErrors $logRoot) {
    $expected=$result.archivo -match '[\\/]T7-victoria[\\/]Cliente\.'
    $isCsv=[IO.Path]::GetExtension($result.archivo) -eq '.csv'
    $count=if($isCsv){$unexpected.Count}else{@($unexpected | Where-Object {$_ -match 'Exception|\[Error'}).Count}
    if(!$expected) {$count+=if($isCsv){$rejections.Count}else{1}}
    Check ($result.errores -eq $count) "filtro acotado $($result.archivo)"
}
# Aun en Cliente.csv, una fila marcada Host no se excluye.
$wrongRole=Join-Path $logRoot 'T7-victoria/Cliente.csv'
[pscustomobject]@{event='error';role='Host';value=$rejections[0]} |
    Export-Csv -LiteralPath $wrongRole -NoTypeInformation -Encoding UTF8
Check ((Get-N1bErrors $logRoot | Where-Object archivo -eq $wrongRole).errores -eq 1) 'conserva rol distinto dentro de Cliente.csv'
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
