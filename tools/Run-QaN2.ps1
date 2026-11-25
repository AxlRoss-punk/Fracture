<# F5-2.e/f. Windows Player, sin Editor. Salida nueva obligatoria; stdin cerrado, esperas acotadas. #>
[CmdletBinding()]
param([string]$Build='',
    [ValidateSet('All','S','G','E1','E2','E3','E4','E5','E6','E7','E8','F1','F2','F3','F4','F5')][string]$Case='All',
    [string]$OutputDirectory='',
    # Región Photon fija para Host y Cliente (-fracture-region); vacía = mejor región por ping, como en el juego (Claude, 23-nov).
    [ValidateScript({$_ -cmatch '^([a-z]{2,6})?$'})][string]$Region='sa')
$ErrorActionPreference='Stop'
$Case=$Case.ToUpperInvariant()
if(!$Build -or !$OutputDirectory){throw 'Uso: Run-QaN2.ps1 -Build <Fracture.exe> -OutputDirectory <QA_Salida/... NUEVA> [-Case G|S|E1|...|F5|All]. G se ejecuta aparte de All.'}
$out=[IO.Path]::GetFullPath($OutputDirectory)
if(($out -split '[\\/]') -icontains 'Temp'){throw 'La evidencia N2 no puede estar en Temp'}
if(Test-Path -LiteralPath $out){throw 'OutputDirectory debe ser nueva: se conserva toda evidencia anterior'}
$exe=(Resolve-Path -LiteralPath $Build).Path
if([IO.Path]::GetExtension($exe) -ine '.exe'){throw 'Build debe ser un ejecutable Windows'}
$n2ToolRoot=$PSScriptRoot
if(!$n2ToolRoot){$n2ToolRoot=Join-Path (Get-Location).Path 'tools'}
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Common.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Cases.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $n2ToolRoot 'N2Qa.Signals.ps1'))))
$null=New-Item -ItemType Directory -Path $out
$cases=if($Case -eq 'All'){@('E1','E2','E3','E4','E5','E6','E7','E8','F1','F2','F3','F4','F5','S')}else{@($Case)}
@{schema='qa-n2-v1';base='4516eab';extensionBase='1e5eda1';extension='F5-08b-CO';build=$exe;sha256=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash;
    cases=$cases;region=$Region;utc=[DateTime]::UtcNow.ToString('o');
    note='Preparaciones artificiales identificadas; disparos por PlayerInputReader. Host Mode sin migracion. Dos procesos locales no sustituyen dos laptops ni arma humana.'} |
    ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $out 'manifest.json') -Encoding UTF8

function Run-VariantN2([string]$Name,[string]$Variant,[string]$Operator,[scriptblock]$Test,[switch]$Late) {
    $ctx=[pscustomobject]@{case=$Name;variant=$Variant;folder=(Join-Path $out "$Name-$Variant");exe=$exe;
        room=('n2-'+[guid]::NewGuid().ToString('N').Substring(0,16));processes=@{};ids=@{};peerLeft=$false;region=$Region}
    $null=New-Item -ItemType Directory -Path $ctx.folder
    $first=$script:N2Checks.Count;$verdict='PASA';$reason='comprobaciones observadas'
    try {
        if($Operator -eq 'Offline'){Start-N2 $ctx Offline;$null=Ready-N2 $ctx Offline}
        else {
            Start-N2 $ctx Host;$null=Ready-N2 $ctx Host
            if(!$Late){
                # Photon puede responder GameNotFound (32758) si el cliente busca la sala antes de que la nube la publique
                # (3 de 18 variantes en q_F1/q_F5). Espera de 3 s y un único reintento; el intento fallido se conserva
                # como evidencia en Cliente-GameNotFound (Claude, 23-nov).
                Start-Sleep -Seconds 3
                Start-N2 $ctx Cliente
                try {$null=Ready-N2 $ctx Cliente}
                catch {
                    $log=Join-Path (Join-Path $ctx.folder Cliente) 'Player.log'
                    if(!(Test-Path -LiteralPath $log) -or !(Select-String -LiteralPath $log -Pattern 'Game does not exist' -Quiet)){throw}
                    # Solo se reintenta si TODAS las líneas de error del intento son el rechazo GameNotFound de Photon;
                    # cualquier otra excepción se mantiene como FALLA (revisión 2 de Codex) (Claude, 23-nov).
                    $other=@(Select-String -LiteralPath $log -Pattern '\b\w*Exception\b|^\[Error\]|^\[Assert\]' | Where-Object {$_.Line -notmatch 'Game does not exist'})
                    if($other.Count){throw "FALLA: excepciones ajenas a GameNotFound en el primer intento del cliente ($($other.Count)): $($other[0].Line)"}
                    $p=$ctx.processes['Cliente'];if(!$p.HasExited){$p.Kill();$null=$p.WaitForExit(5000)};$p.Dispose();$null=$ctx.processes.Remove('Cliente')
                    Move-Item -LiteralPath (Join-Path $ctx.folder Cliente) -Destination (Join-Path $ctx.folder 'Cliente-GameNotFound')
                    Start-Sleep -Seconds 3
                    Start-N2 $ctx Cliente;$null=Ready-N2 $ctx Cliente
                }
                $null=Wait-N2 $ctx Host {param($s) $s.players -eq 2} 30
            }
        }
        $a=if($Operator -eq 'Offline'){'Offline'}else{'Host'}
        $s=Ready-N2 $ctx $a
        Check-N2 $ctx 'configuracion' $s.ready ($s.capacity -eq 2 -and $s.requiresGravity -and $s.adhesionEnabled -and
            @($s.sentinels | Where-Object {$_.duration -ne 4 -or $_.immunity -ne 2}).Count -eq 0) "cupo=$($s.capacity);N2R1=$($s.requiresGravity);adhesion=$($s.adhesionEnabled);duracion=4/inmunidad=2"
        if($Name -ne 'G'){Park-GuardianN2 $ctx}
        $caseFirst=$script:N2Checks.Count
        &$Test $ctx $Operator
        if($script:N2Checks.Count -le $caseFirst){throw 'SIN EVIDENCIA: variante sin comprobaciones de caso'}
    } catch {
        $reason=$_.Exception.Message
        $verdict=if($reason.StartsWith('FALLA:')){'FALLA'}else{'SIN EVIDENCIA'}
        $script:N2Checks.Add([pscustomobject]@{caso=$Name;variante=$Variant;prueba='interrupcion';resultado=$verdict;evidencia=$reason})
    } finally {
        $aggregate=Verdict-N2 $first $verdict $reason
        $verdict=$aggregate.result;$reason=$aggregate.reason
        # Cliente primero, para que el último cierre del host no se interprete como error en el observador.
        $expectedRoles=if($Operator -eq 'Offline'){@('Offline')}else{@('Cliente','Host')}
        foreach($role in $expectedRoles){
            $roleVerdict=$verdict;$roleReason=$reason
            try {
                if(!$ctx.processes.ContainsKey($role)){throw 'SIN EVIDENCIA: proceso requerido no arrancó'}
                $s=Read-N2 $ctx $role
                if($s -and $s.errors -gt 0){$roleVerdict='FALLA';$roleReason+='; errores Player'}
                $null=Send-N2 $ctx $role @{action='finish';result=$roleVerdict;reason=$roleReason;checks=($script:N2Checks.Count-$first)} -NoWait
                $deadline=[DateTime]::UtcNow.AddSeconds(8)
                do {
                    $terminal=@(Rows-N2 $ctx $role result) | Select-Object -Last 1
                    if($terminal){break};Start-Sleep -Milliseconds 50
                }while([DateTime]::UtcNow -lt $deadline -and !$ctx.processes[$role].HasExited)
                if(!$terminal){throw 'SIN EVIDENCIA: falta resultado terminal del runtime'}
                $roleVerdict=$terminal.result
                $null=$ctx.processes[$role].WaitForExit(5000)
                if(!$ctx.processes[$role].HasExited -and $roleVerdict -eq 'PASA'){throw 'SIN EVIDENCIA: Player no cerró al terminar'}
                if($ctx.processes[$role].HasExited -and $roleVerdict -eq 'PASA' -and $ctx.processes[$role].ExitCode -ne 0){
                    $roleVerdict='FALLA';$roleReason+='; salida de proceso inesperada: '+$ctx.processes[$role].ExitCode
                }
                $log=Join-Path (Join-Path $ctx.folder $role) 'Player.log'
                if(!(Test-Path -LiteralPath $log)){throw 'SIN EVIDENCIA: Player.log ausente'}
                $errors=@(Select-String -LiteralPath $log -Pattern '\b\w*Exception\b|^\[Error\]|^\[Assert\]')
                if($errors.Count){$roleVerdict='FALLA';$roleReason+="; excepciones/errores de log=$($errors.Count)"}
            } catch {
                if($roleVerdict -ne 'FALLA'){$roleVerdict='SIN EVIDENCIA'}
                $roleReason+='; '+$_.Exception.Message
            }
            $script:N2Results.Add([pscustomobject]@{caso=$Name;variante=$Variant;rol=$role;resultado=$roleVerdict;motivo=$roleReason;evidencia=(Join-Path $ctx.folder $role)})
            "[QA-N2] caso=$Name resultado=$roleVerdict motivo=$roleReason rol=$role variante=$Variant" |
                Add-Content -LiteralPath (Join-Path $ctx.folder 'harness-result.log') -Encoding UTF8
        }
        Stop-N2 $ctx
        $script:N2Checks | Export-Csv -LiteralPath (Join-Path $out 'comprobaciones.csv') -NoTypeInformation -Encoding UTF8
        $script:N2Results | Export-Csv -LiteralPath (Join-Path $out 'variantes.csv') -NoTypeInformation -Encoding UTF8
    }
}
foreach($name in $cases){
    switch($name){
        'G'{foreach($operator in 'Offline','Host','Cliente'){
            foreach($part in 'G1','G2-empuje','G2-gravedad','G3-directo','G3-impacto-G5','G4-tiempo','G4-empuje','G4-inmunidad','G4-cupo','G4-impacto'){
                Run-VariantN2 G "$operator-$part" $operator {param($c,$r) Test-GuardianN2 $c $r $part}
            }
        }}
        'S'{foreach($operator in 'Offline','Host','Cliente'){
            Run-VariantN2 S "Senales-$operator" $operator {param($c,$r) Test-SignalsN2 $c $r}
        }}
        'E1'{
            Run-VariantN2 E1 inferior-negativo Offline {param($c,$r) Test-E1N2 $c $r}
            Run-VariantN2 E1 lateral Offline {param($c,$r) Test-E1N2 $c $r -Lateral}
        }
        'E2'{Run-VariantN2 E2 signos Offline {param($c,$r) Test-E2N2 $c $r}}
        'E3'{foreach($sign in 1,-1){Run-VariantN2 E3 "signo$sign" Offline {param($c,$r) Test-E3N2 $c $r $sign}}}
        'E4'{foreach($sign in 1,-1){Run-VariantN2 E4 "signo$sign" Offline {param($c,$r) Test-E4N2 $c $r $sign}}}
        'E5'{Run-VariantN2 E5 persistencia Offline {param($c,$r) Test-E5N2 $c $r}}
        'E6'{Run-VariantN2 E6 recuperacion Offline {param($c,$r) Test-E6N2 $c $r}}
        'E7'{foreach($part in 'empuje','inmunidad-gravedad','impacto'){
            Run-VariantN2 E7 $part Offline {param($c,$r) Test-E7N2 $c $r $part}
        }}
        'E8'{foreach($part in 'borde-Chase','sin-soporte','aire-tras-empuje'){
            Run-VariantN2 E8 $part Offline {param($c,$r) Test-E8N2 $c $part}
        }}
        'F1'{foreach($sign in 1,-1){foreach($kind in 'cajas','Centinela'){
            Run-VariantN2 F1 "$kind-signo$sign" Host {param($c,$r) Test-F1N2 $c $sign -Sentinel:($kind -eq 'Centinela')}
        }}}
        'F2'{Run-VariantN2 F2 desconexion Cliente {param($c,$r) Test-F2N2 $c}}
        'F3'{Run-VariantN2 F3 entrada-tardia Host {param($c,$r) Test-F3N2 $c} -Late}
        'F4'{Run-VariantN2 F4 restante Host {param($c,$r) Test-F2N2 $c -FinishC1}}
        'F5'{foreach($operator in 'Host','Cliente'){
            foreach($sign in 1,-1){
                Run-VariantN2 F5 "$operator-cupo$sign" $operator {param($c,$r) Test-E3N2 $c $r $sign}
                Run-VariantN2 F5 "$operator-retirada$sign" $operator {param($c,$r) Test-E4N2 $c $r $sign}
            }
            foreach($part in 'empuje','inmunidad-gravedad','impacto'){
                Run-VariantN2 F5 "$operator-$part" $operator {param($c,$r) Test-E7N2 $c $r $part}
            }
        }}
    }
}
$summary=foreach($name in $cases){
    $roles=if($name -in 'S','G'){@('Offline','Host','Cliente')}elseif($name.StartsWith('E')){@('Offline')}else{@('Host','Cliente')}
    foreach($role in $roles){
        $rows=@($script:N2Results | Where-Object {$_.caso -eq $name -and $_.rol -eq $role})
        $v=if(@($rows | Where-Object resultado -eq 'FALLA').Count){'FALLA'}elseif(!$rows.Count -or @($rows | Where-Object resultado -ne 'PASA').Count){'SIN EVIDENCIA'}else{'PASA'}
        [pscustomobject]@{caso=$name;rol=$role;resultado=$v;variantes=$rows.Count}
    }
}
$summary | Export-Csv -LiteralPath (Join-Path $out 'resumen.csv') -NoTypeInformation -Encoding UTF8
$summary | Format-Table -AutoSize
Write-Host "Evidencia: $out"
if(@($summary | Where-Object resultado -ne 'PASA').Count){exit 2}
exit 0
