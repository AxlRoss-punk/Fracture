<# CK: precondiciones, rechazos anteriores a Enqueue y relectura S-8/S-9.
   Sinteticas y trazas guardadas; no abre Unity ni ejecuta Players. #>
[CmdletBinding()]
param([string]$OutputDirectory,[string]$EvidenceRoot='D:/RV/Fracture/QA_Salida/F5-2b')
$ErrorActionPreference='Stop'
if(!$OutputDirectory -or (Test-Path -LiteralPath $OutputDirectory)){throw 'Se requiere salida nueva'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$n2ToolRoot=if($PSScriptRoot){$PSScriptRoot}else{Join-Path (Get-Location).Path tools}
foreach($name in 'N2Qa.Common.ps1','N2Qa.Cases.ps1','N2Qa.Signals.ps1'){
    . ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot $name))))
}
$script:CkCount=0
function Assert-Ck([bool]$Passed,[string]$Message){
    if(!$Passed){throw "FALLA CK: $Message"};$script:CkCount++;Write-Output "PASA CK: $Message"
}
function Clone-Ck($Value){$Value | ConvertTo-Json -Depth 14 | ConvertFrom-Json}
function Write-Ck([string]$Path,$Rows){
    [IO.File]::WriteAllText($Path,(@($Rows | ForEach-Object {$_ | ConvertTo-Json -Compress -Depth 14}) -join "`n")+"`n")
}
$script:CkLocal=[pscustomobject]@{ready=$true;localPlayer=2;eye=[pscustomobject]@{x=0;y=1.58;z=6}}
$base=[pscustomobject]@{id=10;tick=100;ready=$true;positive=0;negative=0;capacity=2;recoveryPending=$false;
    preflight=[pscustomobject]@{ok=$true;player=2;lifeGeneration=0;action='shot';target='M1';ability='Magnetism';
        origin=$script:CkLocal.eye;aim=[pscustomobject]@{x=2;y=.5;z=10};reason='Accepted';collider='M1';distance=4;range=10};
    bodies=@([pscustomobject]@{catalog=1;sign=0;latched=$false});
    sentinels=@([pscustomobject]@{catalog=1;sign=0;ai='Patrol';adhered=$false;immuneUntil=0})}
$saved=@{}
foreach($name in 'Read-N2','Send-N2'){$saved[$name]=(Get-Item "Function:$name").ScriptBlock}
function Read-N2($Context,[string]$Role){$script:CkLocal}
function Send-N2($Context,[string]$Role,[hashtable]$Command,[switch]$NoWait){
    $script:CkSent.Add([pscustomobject]@{role=$Role;command=$Command})
    if($Command.action -eq 'probe'){return $script:CkState};42
}
try{
    foreach($role in 'Offline','Host','Cliente'){
        foreach($scenario in 'valida','bloqueo-avatar','fuera-alcance','otro-objetivo','cupo-lleno','unido','recuperacion',
            'pose-desfasada','identidad','vida-cambiada','sin-Player-CK','sentinel','sin-margen','adherido','inmune','neutralizado','cupo-esperado',
            'M4-gravedad','M4-sin-gravedad','M4-vencimiento','gravedad','empuje','cooldown'){
            $ctx=[pscustomobject]@{case='S';folder=$out;processes=$(if($role -eq 'Offline'){@{}}else{@{Host=$true;Cliente=$true}})}
            $script:CkLocal=[pscustomobject]@{ready=$true;localPlayer=2;eye=[pscustomobject]@{x=0;y=1.58;z=6}}
            $script:CkState=Clone-Ck $base;$script:CkSent=New-Object 'Collections.Generic.List[object]'
            $p=$script:CkState.preflight;$target='M1';$expected='Accepted'
            $ability='Magnetism'
            switch($scenario){
                bloqueo-avatar{$p.ok=$false;$p.reason='Blocked';$p.collider='Avatar_Red(Clone)';$p.distance=.85}
                fuera-alcance{$p.ok=$false;$p.reason='OutOfRange';$p.distance=10.5}
                otro-objetivo{$p.ok=$false;$p.reason='OtherTarget'}
                cupo-lleno{$script:CkState.positive=2}
                unido{$script:CkState.bodies[0].latched=$true}
                recuperacion{$script:CkState.recoveryPending=$true}
                pose-desfasada{$script:CkLocal.eye.x=-2}
                identidad{$p.player=1}
                vida-cambiada{$ctx | Add-Member signalLives @{};$ctx.signalLives[$role]=-1}
                sin-Player-CK{$script:CkLocal.PSObject.Properties.Remove('localPlayer')}
                cupo-esperado{$script:CkState.positive=2;$expected='ChargeLimit'}
                gravedad{$ability='Gravity';$p.ability=$ability}
                empuje{$ability='Push';$p.ability=$ability}
                cooldown{$ability='Gravity';$p.ability=$ability;$p.ok=$false;$p.reason='Cooldown'}
            }
            if($scenario -in 'sentinel','sin-margen','adherido','inmune','neutralizado'){
                $target='S1';$p.target='S1';$p.distance=6
                switch($scenario){
                    sin-margen{$p.distance=8.01}
                    adherido{$script:CkState.sentinels[0].adhered=$true}
                    inmune{$script:CkState.sentinels[0].immuneUntil=101}
                    neutralizado{$script:CkState.sentinels[0].ai='Neutralized'}
                }
            }
            if($scenario.StartsWith('M4-')){
                $target='M4';$p.target='M4';$script:CkState.bodies[0].catalog=4
                $script:CkState | Add-Member requiresGravity $true
                $script:CkState | Add-Member time 1.0
                $script:CkState.bodies[0] | Add-Member gravity ($scenario -ne 'M4-sin-gravedad')
                $script:CkState.bodies[0] | Add-Member gravityEnd $(if($scenario -eq 'M4-vencimiento'){1.5}else{3.0})
            }
            $failed=''
            try{$null=Shot-N2 $ctx $role $target $ability -NoWait -Expected $expected}catch{$failed=$_.Exception.Message}
            $shouldPass=$scenario -in 'valida','sentinel','cupo-esperado','M4-gravedad','gravedad','empuje'
            $shots=@($script:CkSent | Where-Object {$_.command.action -eq 'shot'})
            Assert-Ck (($shots.Count -eq 1 -and !$failed) -eq $shouldPass) "$role/$scenario solo emite disparo tras precondiciones verificadas"
            if($shouldPass){
                Assert-Ck ($script:CkSent.Count -eq 2 -and $script:CkSent[0].command.action -eq 'probe' -and
                    $script:CkSent[0].role -eq $(if($role -eq 'Offline'){'Offline'}else{'Host'}) -and
                    $shots[0].role -eq $role) "$role/$scenario consulta autoridad y dispara desde operador real"
            }else{Assert-Ck ($failed.StartsWith('SIN EVIDENCIA:') -or $failed.StartsWith('FALLA: identidad')) "$role/$scenario conserva causa y no acredita Accepted"}
        }
        foreach($action in 'remove','reset'){
            $ctx=[pscustomobject]@{case='S';folder=$out;processes=$(if($role -eq 'Offline'){@{}}else{@{Host=$true}})}
            $script:CkLocal=[pscustomobject]@{ready=$true;localPlayer=2;eye=[pscustomobject]@{x=0;y=1.58;z=6}}
            $script:CkState=Clone-Ck $base;$script:CkState.preflight.action=$action
            $script:CkState.bodies[0].latched=$true
            $script:CkSent=New-Object 'Collections.Generic.List[object]'
            Preflight-N2 $ctx $role M1 Magnetism $action
            Assert-Ck ($script:CkSent.Count -eq 1) "$role/$action admite retirada de pieza unida y reset por entrada normal"
        }
    }
}finally{foreach($name in $saved.Keys){Set-Item "Function:$name" $saved[$name]}}
# La ausencia de consumed nunca permite repetir si version/vida/resultado ya cambiaron.
$folder=Join-Path $out retry
foreach($role in 'Host','Cliente'){$null=New-Item -ItemType Directory -Path (Join-Path $folder $role)}
$ctx=[pscustomobject]@{case='S';folder=$folder;processes=@{Host=$true}}
$actor=[pscustomobject]@{player=2;lifeGeneration=0;magneticVersion=8;downed=$false;resultTick=0}
$arm=[pscustomobject]@{eventName='armed';id=27;start=100;end=139;actors=@($actor)}
foreach($scenario in 'no-ejecutada','Blocked','OutOfRange','Accepted','reaparicion','derribado','resultado-habilidad','sin-identidad','ventana-abierta'){
    $current=Clone-Ck $actor
    switch($scenario){
        Blocked{$current.magneticVersion=9}
        OutOfRange{$current.magneticVersion=9}
        Accepted{$current.magneticVersion=9}
        reaparicion{$current.lifeGeneration=1}
        derribado{$current.downed=$true}
        resultado-habilidad{$current.resultTick=100}
    }
    $actors=if($scenario -eq 'sin-identidad'){@()}else{@($current)}
    $tick=if($scenario -eq 'ventana-abierta'){170}else{172}
    Write-Ck (Join-Path $folder Host/state.json) @(@{ready=$true;tick=$tick;actors=$actors})
    Write-Ck (Join-Path $folder Host/events.jsonl) @()
    Write-Ck (Join-Path $folder Cliente/events.jsonl) @($arm,@{eventName='input';id=27;player=2})
    Assert-Ck ((Test-UnconsumedN2 $ctx Cliente 27) -eq ($scenario -eq 'no-ejecutada')) "Reintento/$scenario exige ausencia de ejecucion, ventana cerrada e identidad vigente"
}
# Segmentos de carga/retirada: poses de S-9 y volumen conservador de un avatar.
$geometry=@'
namespace Fracture.QA {
    public static class N2QaCkGeometry {
        public static bool Blocks(double y, double z, double peerZ) {
            double ox=-3.3359386920928957, oy=1.5799999237060547, oz=32.41907119750977;
            double dx=-ox, dy=y-oy, dz=z-oz;
            double length=System.Math.Sqrt(dx*dx+dy*dy+dz*dz), at;
            return N2QaRay.Box(ox+2.180156469345093,oy-1.08,oz-peerZ,
                dx/length,dy/length,dz/length,.4,1,.4,out at) && at < length;
        }
    }
}
'@
Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path (Split-Path -Parent $n2ToolRoot) 'Assets/01_Scripts/QA/N2QaRay.cs'))+"`n"+$geometry)
Assert-Ck ([Fracture.QA.N2QaCkGeometry]::Blocks(1.7266169786453248,33,32.3593635559082)) 'Fixture S-9 reproduce al observador entre operador y M4'
foreach($y in 1.15,1.5,1.73,2,2.5,2.8){
    Assert-Ck (![Fracture.QA.N2QaCkGeometry]::Blocks($y,33,34)) "Observador en z34 deja libre la carga con M4 en y=$y"
}
Assert-Ck (![Fracture.QA.N2QaCkGeometry]::Blocks(2.8,34.5,34)) 'Observador deja libre UNIDO y retirada en el anclaje'
# Relectura real opcional, acotada por cita: nunca modifica ni recalifica la evidencia.
$summary=New-Object 'Collections.Generic.List[object]'
if(Test-Path -LiteralPath (Join-Path $EvidenceRoot S-9)){
    foreach($case in @(@('S-9','Host',51,'M4','Blocked',0),@('S-9','Cliente',27,'S1','OutOfRange',0),@('S-8','Cliente',27,'S1','Accepted',1))){
        $ctx=[pscustomobject]@{case='S';folder=(Join-Path $EvidenceRoot "$($case[0])/S-Senales-$($case[1])");processes=@{Host=$true}}
        $role=$case[1];$id=$case[2]
        $armed=@(Rows-N2 $ctx $role armed -Id $id)[0]
        $inputRow=@(Rows-N2 $ctx $role input -Id $id)[0]
        $rows=@(Rows-N2 $ctx Host tick -FromTick $armed.start)
        $sample=@($rows | Where-Object {$_.tick -le $armed.end})[0]
        $actor=@($sample.actors | Where-Object player -eq $inputRow.player)[0]
        $before=@($armed.actors | Where-Object player -eq $inputRow.player)[0]
        $resolved=@(Resolutions-N2 $ctx $role $id)
        $consumed=@(Rows-N2 $ctx Host consumed -FromTick $armed.start | Where-Object {$_.tick -le $armed.end -and $_.detail -match ('player='+$inputRow.player+';')})
        Assert-Ck ($armed.target -eq $case[3] -and $actor.magneticReason -eq $case[4] -and $resolved.Count -eq $case[5]) "$($case[0])/$role/$id identifica objetivo, motivo real y resoluciones"
        Assert-Ck ($consumed.Count -eq 20 -and $actor.hasInput -and $actor.receivedFire -and $actor.inputMatchesContext -and
            !$actor.downed -and $actor.lifeGeneration -eq $before.lifeGeneration) "$($case[0])/$role/$id fue consumida en la misma vida; prohibido reintentar"
        Assert-Ck (!(Test-UnconsumedN2 $ctx $role $id)) "$($case[0])/$role/$id no admite duplicacion"
        $summary.Add([pscustomobject]@{run=$case[0];role=$role;id=$id;start=$armed.start;end=$armed.end;target=$armed.target;
            reason=$actor.magneticReason;consumed=$consumed.Count;resolved=$resolved.Count;actor=$actor;targetState=(Body-N2 $sample $armed.target)})
    }
}
$summary | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $out diagnostico-s9-s8.json) -Encoding UTF8
@{resultado='PASA';pruebas=$script:CkCount;tipo='CK-sintetico-y-relectura-sin-Unity'} | ConvertTo-Json |
    Set-Content -LiteralPath (Join-Path $out pruebas-ck.json) -Encoding UTF8
Write-Output "PASA CK: $script:CkCount comprobaciones. No verificado en Unity."
