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
# Selector público y resumen: una escena distinta (también la inicial) nunca acredita la pedida.
$fpsScript=Join-Path $PSScriptRoot 'Medir-FPS-Carga-N1.ps1'
$metadata=Get-Command $fpsScript
$sceneValidation=@($metadata.Parameters['Scene'].Attributes | Where-Object {$_ -is [Management.Automation.ValidateSetAttribute]})
Check (($sceneValidation.ValidValues -join ',') -eq 'N1,N2,N3') '-Scene admite solo N1/N2/N3'
$ast=[Management.Automation.Language.Parser]::ParseFile($fpsScript,[ref]$null,[ref]$null)
$sceneParameter=$ast.ParamBlock.Parameters | Where-Object {$_.Name.VariablePath.UserPath -eq 'Scene'}
Check ($sceneParameter.DefaultValue.Value -eq 'N1') '-Scene conserva N1 por defecto'
function Get-Process { param($Name,$ErrorAction) $script:syntheticProcesses }
try {
    $script:syntheticProcesses=@()
    Check (!(Test-N1bEditorOpen)) 'sin Editor no bloquea FPS'
    $script:syntheticProcesses=@([pscustomobject]@{Path='C:\Unity Hub\resources\unity.exe'})
    Check (!(Test-N1bEditorOpen)) 'Unity Hub no bloquea FPS'
    $script:syntheticProcesses+=@([pscustomobject]@{Path='C:\Unity\6000.5.6f1\Editor\Unity.exe'})
    Check (Test-N1bEditorOpen) 'Editor real bloquea aun con Hub abierto'
    $script:syntheticProcesses=@([pscustomobject]@{Path='C:\Unity\6000.5.6f1\Editor\Unity.exe'})
    Check (Test-N1bEditorOpen) 'Editor solo bloquea FPS'
} finally { Remove-Item Function:\Get-Process }
foreach($sceneKey in 'N1','N2','N3') {
    $sceneName=Get-N1bSceneName $sceneKey
    Check (Test-N1bFpsSummary "escena=$sceneName valida=si" $sceneKey) "resumen acepta $sceneKey"
    Check (!(Test-N1bFpsSummary "escena=$sceneName valida=no" $sceneKey)) "rechaza foco invalido $sceneKey"
    Check (!(Test-N1bFpsSummary "escena_inicial=$sceneName escena=Menu_Principal valida=si" $sceneKey)) "rechaza escena final incorrecta $sceneKey"
    Check (!(Test-N1bFpsSummary "escena=${sceneName}_otra valida=si" $sceneKey)) "rechaza sufijo de escena $sceneKey"
}
# Sustituye únicamente el arranque del SO. El generador de argumentos y launch.json son reales.
function Start-Process {
    param($FilePath,$WorkingDirectory,$WindowStyle,[switch]$PassThru,$ArgumentList)
    $script:syntheticLaunch=[pscustomobject]@{style=$WindowStyle;arguments=$ArgumentList}
    [Diagnostics.Process]::GetCurrentProcess()
}
try {
    $script:N1bRegion='qa-region'
    foreach($sceneKey in 'N1','N2','N3') { foreach($role in 'Offline','Host','Cliente') {
        $launchFolder=Join-Path $out "launch-$sceneKey-$role"
        $null=Start-N1b (Join-Path $out 'fake player.exe') $launchFolder $role 'synthetic-room' -Scene $sceneKey -Visible:($role -eq 'Cliente')
        $launch=Get-Content -LiteralPath (Join-Path $launchFolder "$role.launch.json") -Raw -Encoding UTF8 | ConvertFrom-Json
        $argsList=@($launch.arguments)
        Check ($argsList[[array]::IndexOf($argsList,'-fracture-scene')+1] -eq (Get-N1bSceneName $sceneKey)) "Start-N1b propaga $sceneKey $role"
        Check (($script:syntheticLaunch.style -eq 'Normal') -eq ($role -eq 'Cliente')) "visibilidad por rol $sceneKey $role"
        Check (($argsList -contains '-fracture-region') -eq ($role -ne 'Offline')) "Region conservada $sceneKey $role"
        if($role -ne 'Offline') { Check ($argsList[[array]::IndexOf($argsList,'-fracture-region')+1] -eq 'qa-region') "valor Region $sceneKey $role" }
    } }
    $defaultFolder=Join-Path $out 'launch-default'
    $null=Start-N1b (Join-Path $out 'fake player.exe') $defaultFolder Offline
    $defaultLaunch=Get-Content -LiteralPath (Join-Path $defaultFolder 'Offline.launch.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    Check ($defaultLaunch.arguments -contains 'N1_Experimento') 'Start-N1b por defecto sigue en N1'
    $rejected=$false
    try { $null=Get-N1bSceneName 'N4' } catch { $rejected=$true }
    Check $rejected 'rechaza selector desconocido antes de lanzar'
} finally {
    # La lista contiene el proceso de esta prueba; jamás llamar Stop-N1b aquí.
    $script:N1bProcesses.Clear(); $script:N1bRegion=''
    Remove-Item Function:\Start-Process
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
using Fracture.QA;
using Fracture.Tests.EditMode;
class Program {
    static int Main(string[] launchArgs) {
        int passed=0, failed=0;
        try {
            Assert.That(N1bSceneBank.ForScene("Menu_Principal"), Is.Null);
            Assert.That(N1bSceneBank.ForScene("N4"), Is.Null);
            var n1=N1bSceneBank.ForScene("N1_Experimento");
            Assert.That(n1.Key, Is.EqualTo("N1"));
            Assert.That(n1.PrepareSentinel, Is.True);
            Assert.That((n1.BoxB.X,n1.BoxB.Y,n1.BoxB.Z), Is.EqualTo((0f,.55f,8f)));
            Assert.That((n1.OperatorB.X,n1.OperatorB.Y,n1.OperatorB.Z), Is.EqualTo((-3f,0f,8f)));
            foreach(var scene in new[]{"N1_Experimento","N2_CampoMagnetico","N3_AccesoNucleo"}) {
                var b=N1bSceneBank.ForScene(scene);
                Assert.That(b.Scene, Is.EqualTo(scene));
                Assert.That(b.Target, Is.EqualTo("C1"));
                Assert.That(b.TargetCatalog, Is.InRange(1,b.BodyCount));
                Assert.That((b.BoxC.X,b.BoxC.Y,b.BoxC.Z), Is.EqualTo((8f,.55f,33.75f)));
                Assert.That((b.OperatorC.X,b.OperatorC.Y,b.OperatorC.Z), Is.EqualTo((8f,0f,35.2f)));
                Assert.That((b.PlayerFall.X,b.PlayerFall.Y,b.PlayerFall.Z), Is.EqualTo((8f,0f,30f)));
            }
            var n2=N1bSceneBank.ForScene("N2_CampoMagnetico");
            var n3=N1bSceneBank.ForScene("N3_AccesoNucleo");
            Assert.That(n2.BodyCount, Is.EqualTo(6)); Assert.That(n2.SentinelCount, Is.EqualTo(3)); Assert.That(n3.BodyCount, Is.EqualTo(10));
            Assert.That(n2.TemplateName, Is.EqualTo("Caja_01"));
            Assert.That(n3.TemplateName, Is.EqualTo("Caja_W1_10"));
            Assert.That(n2.PrepareSentinel && n3.PrepareSentinel, Is.True);
            foreach(var b in new[]{n2,n3}) {
                Assert.That(b.BoxB.X, Is.EqualTo(b.TemplatePosition.X));
                Assert.That(b.BoxB.Z, Is.EqualTo(b.TemplatePosition.Z));
                Assert.That(b.OperatorB.Z, Is.EqualTo(b.BoxB.Z+3));
                Assert.That(b.SentinelFall.Y, Is.InRange(-7.5f,-3.5f));
            }
            System.IO.File.WriteAllText(launchArgs[0], System.Text.Json.JsonSerializer.Serialize(
                new[]{n1,n2,n3}.Select(b=>new{key=b.Key,scene=b.Scene,count=b.BodyCount,target=b.Target,
                    template=b.TemplateName,x=b.TemplatePosition.X,y=b.TemplatePosition.Y,z=b.TemplatePosition.Z})));
            ++passed; Console.WriteLine("PASA sintetico C#: tabla por escena, identidad, poses y preparacion");
        } catch(Exception e) { ++failed; Console.WriteLine("FALLA tabla por escena: "+e); }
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
$sources=@((Join-Path $project 'Assets/01_Scripts/Contracts/N1bEvidence.cs'),(Join-Path $project 'Assets/Tests/EditMode/N1bEvidenceTests.cs'),
    (Join-Path $project 'Assets/01_Scripts/QA/N1bSceneBanks.cs'))
$items=($sources | ForEach-Object {'<Compile Include="'+[Security.SecurityElement]::Escape($_)+'" />'}) -join "`n"
$xml='<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreSources>'+[Security.SecurityElement]::Escape($out)+'</RestoreSources></PropertyGroup><ItemGroup><Compile Include="Program.cs" />'+$items+'<Reference Include="nunit.framework"><HintPath>'+[Security.SecurityElement]::Escape($Nunit)+'</HintPath></Reference></ItemGroup></Project>'
[IO.File]::WriteAllText((Join-Path $out 'PureTests.csproj'),$xml)
$env:DOTNET_CLI_HOME=Join-Path $project 'Temp/dotnet-home'
& dotnet run --project (Join-Path $out 'PureTests.csproj') -- (Join-Path $out 'scene-banks.synthetic.json') 2>&1 | Tee-Object -FilePath (Join-Path $out 'pure-tests.log')
if($LASTEXITCODE -ne 0) {throw 'Fallaron las pruebas NUnit puras externas'}
$banks=Get-Content -LiteralPath (Join-Path $out 'scene-banks.synthetic.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($bank in $banks) {
    Check ($bank.scene -eq (Get-N1bSceneName $bank.key)) "tabla C# coincide con selector PowerShell $($bank.key)"
    if($bank.key -eq 'N1') {continue}
    # Lectura de YAML en disco: comprueba que el índice enlaza ESA plantilla, no una caja por zona/nombre aproximado.
    $sceneText=Get-Content -LiteralPath (Join-Path $project "Assets/00_Scenes/Campana/$($bank.scene).unity") -Raw -Encoding UTF8
    $catalog=[regex]::Match($sceneText,'(?m)^  _bodyTemplates:\r?\n((?:  - \{fileID: \d+\}\r?\n)+)')
    $references=[regex]::Matches($catalog.Groups[1].Value,'fileID: (\d+)')
    Check ($references.Count -eq $bank.count) "catalogo real $($bank.key): $($bank.count) cajas"
    $bodyId=$references[0].Groups[1].Value
    $bodyDoc=[regex]::Match($sceneText,"(?ms)^--- !u!114 &$bodyId[^\n]*\n(.*?)(?=^--- !u!|\z)").Groups[1].Value
    $instance=[regex]::Match($bodyDoc,'m_PrefabInstance: \{fileID: (\d+)\}').Groups[1].Value
    $prefab=[regex]::Match($sceneText,"(?ms)^--- !u!1001 &$instance\r?\n(.*?)(?=^--- !u!|\z)").Groups[1].Value
    $name=[regex]::Match($prefab,'propertyPath: m_Name\r?\n      value: ([^\r\n]+)').Groups[1].Value
    Check ($name -ceq $bank.template) "identidad C1 real $($bank.key): $name"
    foreach($axis in 'x','y','z') {
        $position=[regex]::Match($prefab,"propertyPath: m_LocalPosition\.$axis\r?\n      value: ([^\r\n]+)").Groups[1].Value
        Check ([double]::Parse($position,[cultureinfo]::InvariantCulture) -eq $bank.$axis) "pose inicial $($bank.key) $axis"
    }
}
Write-Host "PowerShell: $checks comprobaciones sinteticas finales"
