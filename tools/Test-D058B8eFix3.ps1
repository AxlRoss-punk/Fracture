<# Regresión aislada: espera T1 real y AutoInput extraído con dobles de Unity.
   No inicia Player/Editor ni certifica interacción física o guardado. #>
[CmdletBinding()]
param([string]$EvidenceRoot)
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'D058Qa.Common.ps1'))))
$script:checks=0
function Check([bool]$Ok,[string]$Message) {
    if (!$Ok) {throw $Message}
    $script:checks++
}
function Row([int]$Charged,[int]$Motion,[int]$Epoch=2,[int]$CompanionCharged=0,[int]$LocalId=1) {
    [pscustomobject]@{ready=$true;run=42;epoch=$Epoch;charged=($Charged+$CompanionCharged);movingBodies=$Motion;players=@(
        [pscustomobject]@{id=1;generation=3;local=($LocalId -eq 1);charged=$Charged},
        [pscustomobject]@{id=2;generation=3;local=($LocalId -eq 2);charged=$CompanionCharged})}
}
function Peers([int]$HostCharged,[int]$ClientCharged,[int]$HostMotion=16,[int]$ClientMotion=15) {
    @{Host=(Row $HostCharged $HostMotion 2 $ClientCharged 1);Client=(Row $HostCharged $ClientMotion 2 $ClientCharged 2)}
}
$before=Peers 0 0 1 0
$after=Peers 1 0
Check (Test-D058SyntheticEffect $before $after Host Host) 'Host: gasto del mismo jugador y movimiento nuevo'
Check (!(Test-D058SyntheticEffect $before (Peers 0 0) Host Host)) 'No aceptar movimiento sin gasto autoritativo'
Check (!(Test-D058SyntheticEffect $before (Peers 1 0 16 0) Host Host)) 'No aceptar movimiento ausente en cliente'
Check (!(Test-D058SyntheticEffect $before (Peers 1 0 1 15) Host Host)) 'No aceptar movimiento previo al comando'
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 1 16);Client=(Row 1 15 3 0 2)} Host Host)) 'No mezclar épocas'
$otherRun=Row 1 15 2 0 2;$otherRun.run=43
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 1 16);Client=$otherRun} Host Host)) 'No mezclar partidas'
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 1 16)} Host Host)) 'No aceptar peer ausente'
$notReady=Row 1 15 2 0 2;$notReady.ready=$false
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 1 16);Client=$notReady} Host Host)) 'No aceptar peer sin preparar'
Check (!(Test-D058SyntheticEffect $before $null Host Host)) 'No aceptar observación ausente'
Check (!(Test-D058SyntheticEffect $before (Peers 0 1) Host Host)) 'Host: gasto exclusivo del acompañante debe FALLAR aunque charged agregado suba en ambos peers'
Check (!(Test-D058SyntheticEffect $before $after Client Host)) 'Client: gasto exclusivo del acompañante debe FALLAR aunque charged agregado suba en ambos peers'
$clientAfter=Peers 0 1
Check (Test-D058SyntheticEffect $before $clientAfter Client Host) 'Client: mismo jugador actor en actor y host'
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 1 16);Client=(Row 0 15 2 1 2)} Client Host)) 'Client: no sumar jugadores distintos entre procesos'
Check (!(Test-D058SyntheticEffect $before @{Host=(Row 0 16);Client=(Row 0 15 2 1 2)} Client Host)) 'Client: no basta el contador del cliente'
$missingCounter=Peers 0 1;$missingCounter.Host.players[1].PSObject.Properties.Remove('charged')
Check (!(Test-D058SyntheticEffect $before $missingCounter Client Host)) 'Falla cerrada sin contador personal'
$wrongGeneration=Peers 0 1;$wrongGeneration.Host.players[1].generation=4
Check (!(Test-D058SyntheticEffect $before $wrongGeneration Client Host)) 'No aceptar gasto de otra generación'
Check (!(Test-D058SyntheticEffect (Peers 1 0 1 0) $after Host Host)) 'Gasto del actor anterior al comando no basta'
Check (Test-D058SyntheticEffect (Peers 1 0 1 0) (Peers 2 0) Host Host) 'Contador personal exige incremento, no valor absoluto'
Check (Test-D058SyntheticEffect @{Offline=(Row 0 0)} @{Offline=(Row 1 1)} Offline Offline) 'Offline: gasto y movimiento'

# Ejecutar la rama del lanzador, no una copia de su condición.
$tokens=$null;$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsDir 'Run-D058Scenario.ps1'),[ref]$tokens,[ref]$errors)
Check ($errors.Count -eq 0) 'Sintaxis del lanzador'
$hashExpression=$null
foreach ($table in $ast.FindAll({param($n) $n -is [Management.Automation.Language.HashtableAst]},$true)) {
    foreach ($entry in $table.KeyValuePairs) {if ($entry.Item1.Value -ceq 'contractSha256') {$hashExpression=$entry.Item2.Extent.Text}}
}
Check ($null -ne $hashExpression -and (& ([scriptblock]::Create($hashExpression))) -ceq
    (Get-FileHash (Join-Path $repo 'Assets/01_Scripts/Contracts/D058QaClosureContract.cs')).Hash) 'contractSha256 del manifiesto deriva del contrato actualizado'
foreach ($helper in 'CampaignQa.Common.ps1','D058Qa.Closure.ps1') {
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $helper))))
}
Import-D058ClosureContract $repo
$personal=[Fracture.Contracts.D058QaActor]::new();$personal.id=1;$personal.charged=2
$personalJson=$personal|ConvertTo-Json|ConvertFrom-Json
Check ((ConvertTo-D058Typed $personalJson ([Fracture.Contracts.D058QaActor])).charged -eq 2) 'Conversión tipada conserva gasto personal'
$personalJson.PSObject.Properties.Remove('charged')
Check ((ConvertTo-D058Typed $personalJson ([Fracture.Contracts.D058QaActor])).charged -eq -1) 'Contrato v1 legado sin contador personal permanece desconocido'
$branch=$null
foreach ($node in $ast.FindAll({param($n) $n -is [Management.Automation.Language.SwitchStatementAst]},$true)) {
    foreach ($clause in $node.Clauses) {if ($clause.Item1.Value -ceq 'T1Synthetic') {$branch=$clause.Item2}}
}
Check ($null -ne $branch) 'Rama T1Synthetic encontrada'
$code=$branch.Extent.Text
$body=[scriptblock]::Create($code.Substring(1,$code.Length-2))
function Last([string]$Role) {if ($script:sent) {$script:fixtureAfter[$Role]} else {$script:fixtureBefore[$Role]}}
function Send([string]$Role,[string]$Label) {
    Check ($Role -ceq $actor -and $Label -ceq 'auto-push') 'Orden al actor designado'
    $script:sent=$true
}
function Label-Count {return 1}
function Wait-Step([scriptblock]$Condition,[string]$Message,[int]$Seconds) {
    if (!(& $Condition)) {throw "Condición no satisfecha: $Message"}
}
function Mark([string]$Label) {$script:marked=$Label}
$Auto=$true
foreach ($actor in 'Host','Client','Offline') {
    $authority=if ($actor -eq 'Offline') {'Offline'} else {'Host'}
    $script:fixtureBefore=if ($actor -eq 'Offline') {@{Offline=(Row 0 0)}} else {$before}
    $script:fixtureAfter=if ($actor -eq 'Offline') {@{Offline=(Row 1 1)}} elseif ($actor -eq 'Client') {$clientAfter} else {$after}
    $script:live=@{};foreach ($r in $script:fixtureBefore.Keys) {$script:live[$r]=$null}
    $script:sent=$false;$script:marked=$null
    & $body
    Check ($script:marked -ceq 'regression') "Lanzador completa $actor con evidencia nueva"
    if ($actor -eq 'Offline') {continue}
    $script:fixtureAfter=if ($actor -eq 'Host') {$clientAfter} else {$after}
    $script:sent=$false;$script:marked=$null;$rejected=$false
    try {& $body} catch {
        if ($_.Exception.Message -notlike 'Condición no satisfecha:*') {throw}
        $rejected=$true
    }
    Check ($rejected -and !$script:marked) "Lanzador ${actor}: gasto exclusivo del acompañante FALLA sin marca regression"
}

# Compilar el método de producción con dobles mínimos. Se comprueba la entrada emitida,
# incluida la posición bloqueada donde la distancia 3D nunca alcanza stop.
$runtime=[IO.File]::ReadAllText((Join-Path $repo 'Assets/01_Scripts/QA/D058QaClosureRuntime.cs'))
$start=$runtime.IndexOf('        private PlayerInputFrame AutoInput()')
$end=$runtime.IndexOf('        public PlayerInputFrame Sample(', $start)
$method=$runtime.Substring($start,$end-$start)
$start=$runtime.IndexOf('        private void Resource(PlayerResourceSnapshot r)')
$end=$runtime.IndexOf('        private void ObserveRecovery()', $start)
$resourceMethod=$runtime.Substring($start,$end-$start)
# Add-Type de PowerShell 5.1 usa C# 5: solo expandir la declaración out, sin cambiar la condición.
$resourceMethod=$resourceMethod.Replace('out var old','out old').Replace('            if (',"            PlayerResourceSnapshot old;`n            if (")
$stub=@'
using System;
using System.Collections.Generic;
namespace D058Fix3Input {
public struct Vector2 {
    public float x,y; public Vector2(float a,float b){x=a;y=b;}
    public float magnitude {get{return (float)Math.Sqrt(x*x+y*y);}}
    public static Vector2 zero {get{return new Vector2(0,0);}}
    public static Vector2 up {get{return new Vector2(0,1);}}
}
public struct Vector3 {
    public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;}
    public float magnitude {get{return (float)Math.Sqrt(x*x+y*y+z*z);}}
    public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
}
public static class Mathf {
    public const float Rad2Deg=57.29578f;
    public static float Atan2(float a,float b){return (float)Math.Atan2(a,b);}
    public static float Min(float a,float b){return Math.Min(a,b);}
}
public static class Time {public static double realtimeSinceStartupAsDouble=10;}
public enum AbilityKind {Push,BaseShot}
public struct PlayerId {public ulong Value;}
public struct PlayerResourceSnapshot {public PlayerId Player;public ulong Generation;public float Energy;}
public class Flag {public static implicit operator bool(Flag f){return f!=null;}}
public class Input:Flag {public Vector2 Orientation;}
public class Transform:Flag {public Vector3 eulerAngles;}
public class Scope {public bool AdmissionOpen=true;public ulong WorldEpoch;}
public class Bounds {public Vector3 center;}
public class Target:Flag {public Bounds bounds=new Bounds();}
public class Data {public float Range=2.4f;}
public class Station:Flag {public Data Data=new Data();}
public struct PlayerInputFrame {
    public Vector2 move; public float yaw,pitch; public bool fire,held; public ulong sequence;
    public PlayerInputFrame(Vector2 m,float y,float p,bool a,bool b,int c,bool abilityPressed=false,
        ulong abilitySequence=0,AbilityKind selectedAbility=AbilityKind.Push,bool interactHeld=false) {
        move=m;yaw=y;pitch=p;fire=abilityPressed;held=interactHeld;sequence=abilitySequence;
    }
}
public class Harness {
    private Input _input=new Input(); private string _autoAction; private string _scenario="T1Synthetic";
    private Scope _scope=new Scope(); private ulong _autoEpoch=0;
    private Target _autoTarget=new Target(); private Station _autoStation;
    private ulong _autoSequence; private double _autoShotAt;
    private Dictionary<ulong,PlayerResourceSnapshot> _resources=new Dictionary<ulong,PlayerResourceSnapshot>();
    private Dictionary<ulong,int> _playerCharges=new Dictionary<ulong,int>();
    private int _charged;
    public int Charged {get{return _charged;}}
    public int PlayerCharged(ulong id) {return Charges(id);}
    public void Observe(ulong id,ulong generation,float energy) {
        Resource(new PlayerResourceSnapshot {Player=new PlayerId {Value=id},Generation=generation,Energy=energy});
    }
    private Transform LocalTransform(){return new Transform();}
    private Vector3 AutoEye(Transform player){return new Vector3(0,0,0);}
    public Harness(string action,float x,float y,float z) {
        _autoAction=string.IsNullOrEmpty(action)?null:action;_autoStation=action=="save"?new Station():null;
        _autoTarget.bounds.center=new Vector3(x,y,z);
    }
    public PlayerInputFrame Read(){return AutoInput();}
'@
Add-Type -TypeDefinition ($stub+$method+$resourceMethod+"`n}}")
$save=[D058Fix3Input.Harness]::new('save',-1.13,-2,.19)
$input=$save.Read()
Check ($input.held -and $input.move.y -eq 1 -and !$input.fire) 'Save bloqueado fuera de stop: mantener E sin disparar'
Check ($input.pitch -gt 0 -and $input.yaw -lt 0) 'Save conserva puntería hacia el collider'
Check (([D058Fix3Input.Harness]::new('save',-4,-2,0)).Read().held) 'E durante aproximación, la estación decide el rango real'
$near=([D058Fix3Input.Harness]::new('save',-1,0,0)).Read()
Check ($near.held -and $near.move.y -eq 0) 'Save cerca: frena y mantiene E'
$push=[D058Fix3Input.Harness]::new('push',0,0,7)
$shot=$push.Read();$next=$push.Read()
Check ($shot.fire -and $shot.sequence -eq 1 -and !$shot.held -and $shot.move.y -eq 1) 'Push conserva disparo durante aproximación'
Check (!$next.fire -and $next.sequence -eq 1) 'Push conserva límite de frecuencia'
$idle=([D058Fix3Input.Harness]::new($null,0,0,7)).Read()
Check (!$idle.held -and !$idle.fire -and $idle.move.y -eq 0) 'Sin acción: entrada neutra'
$resources=[D058Fix3Input.Harness]::new($null,0,0,0)
$resources.Observe(1,3,100);$resources.Observe(2,3,100)
Check ($resources.Charged -eq 0) 'Primera foto no acredita gasto'
$resources.Observe(1,3,90);$resources.Observe(1,3,90)
Check ($resources.Charged -eq 1) 'Gasto remoto confirmado sin duplicar evento y foto'
$resources.Observe(2,4,80)
Check ($resources.Charged -eq 1) 'Nueva generación no acredita gasto'
$resources.Observe(1,3,95);$resources.Observe(1,3,85)
Check ($resources.Charged -eq 2) 'Regeneración no cuenta y nuevo gasto sí'
Check ($resources.PlayerCharged(1) -eq 2 -and $resources.PlayerCharged(2) -eq 0) 'Gastos personales aislados por jugador'
$resources.Observe(2,4,70);$resources.Observe(2,4,70)
Check ($resources.PlayerCharged(1) -eq 2 -and $resources.PlayerCharged(2) -eq 1 -and $resources.Charged -eq 3) 'Gasto del acompañante sin contaminar actor ni duplicar fotos'

if ($EvidenceRoot) {
    foreach ($level in 'N2','N3') {
        $observedBefore=@{};$observedAfter=@{};$observedRows=@{}
        foreach ($role in 'Host','Client') {
            $observedRows[$role]=[Collections.Generic.List[string]]::new()
            $path=Join-Path $EvidenceRoot ("T1-sint-auto-05/T1Synthetic-2P-Host-$level-r1-none/initial-"+$role.ToLowerInvariant()+'.log')
            $reader=[IO.File]::OpenText($path)
            try {
                while ($null -ne ($line=$reader.ReadLine())) {
                    if (!$line.StartsWith('[QA-D058-Closure] ')) {continue}
                    $observedRows[$role].Add($line)
                    $s=$line.Substring(18)|ConvertFrom-Json
                    if ($s.label -ceq 'start') {$observedBefore[$role]=$s}
                    if ($observedBefore.ContainsKey($role) -and $s.ready -and $s.movingBodies -gt $observedBefore[$role].movingBodies -and
                        @($s.players|Where-Object {$_.id -eq 1 -and $_.energy -eq 90}).Count -eq 1) {$observedAfter[$role]=$s;break}
                }
            } finally {$reader.Dispose()}
        }
        Check ($observedAfter.Count -eq 2) "${level}: gasto replicado 90 y movimiento en ambos logs"
        Check ($observedAfter.Client.charged -eq 0) "${level}: reproducido contador remoto sin evento"
        Check (!(Test-D058SyntheticEffect $observedBefore $observedAfter Host Host)) "${level}: logs antiguos sin contador personal no acreditan gasto del actor"
        # El contrato final se ejecuta sobre fixtures en memoria con el contador que producirá
        # Resource al observar estas energías reales. Nunca se reescribe la evidencia histórica.
        foreach ($helper in 'CampaignQa.Common.ps1','D058Qa.Closure.ps1') {
            . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir $helper))))
        }
        Import-D058ClosureContract $repo
        $personalBefore=@{};$personalAfter=@{}
        foreach ($role in 'Host','Client') {
            $counter=[D058Fix3Input.Harness]::new($null,0,0,0)
            foreach ($s in @($observedBefore[$role],$observedAfter[$role])) {
                foreach ($p in $s.players) {$counter.Observe($p.id,$p.generation,$p.energy)}
                $personal=ConvertTo-D058Typed $s ([Fracture.Contracts.D058QaClosureSample])
                foreach ($p in $personal.players) {$p.charged=$counter.PlayerCharged($p.id)}
                if (!$personalBefore.ContainsKey($role)) {$personalBefore[$role]=$personal} else {$personalAfter[$role]=$personal}
            }
            Check ($counter.Charged -eq 1) "${level}/${role}: foto replicada acredita un gasto"
            $fixture=@(Get-D058ClosureEvents (($observedRows[$role].ToArray() -join "`n")+"`n"+$observedRows[$role][$observedRows[$role].Count-1]))
            $counter=[D058Fix3Input.Harness]::new($null,0,0,0)
            foreach ($s in $fixture) {
                foreach ($p in $s.players) {if ($p.generation -ne 0) {$counter.Observe($p.id,$p.generation,$p.energy)}}
                $s.charged=$counter.Charged
                foreach ($p in $s.players) {$p.charged=$counter.PlayerCharged($p.id)}
            }
            $fixture[-1].label='regression'
            [Fracture.Contracts.D058QaClosureContract]::Validate('T1Synthetic',$role,$fixture)
            Check $true "${level}/${role}: contrato final acepta fixture con nueva observación"
        }
        Check (Test-D058SyntheticEffect $personalBefore $personalAfter Host Host) "${level}: gasto del mismo actor deducido de fotos reales satisface nueva espera"
    }
}
Write-Output "$script:checks/$script:checks regresiones B8e-fix3 PASA (sin Unity)"
