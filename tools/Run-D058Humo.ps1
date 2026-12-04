<# Humo B8 del perfil completo B7.2. N2/N3 usan importación sintética aislada, nunca acreditan recorrido.
   .\tools\Run-D058Humo.ps1 -Build .\Builds\D058\Fracture.exe -OutputDirectory .\QA_Salida\D-058\B8-humo
   .\tools\Run-D058Humo.ps1 -ValidateOnly -OutputDirectory .\QA_Salida\D-058\B8-humo #>
[CmdletBinding()]
param([string]$Build='Builds/D058-B8/Fracture.exe',[Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('N1','N2','N3')][string[]]$Levels=@('N1','N2','N3'),
    [ValidateRange(10,300)][int]$Seconds=25,
    [ValidateScript({$_ -cmatch '^([a-z]{2,6})?$'})][string]$Region='sa',
    [switch]$ValidateOnly)
$ErrorActionPreference='Stop'
$toolsDir=if ($PSScriptRoot) {$PSScriptRoot} else {Join-Path (Get-Location).Path 'tools'}
$repo=Split-Path -Parent $toolsDir
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'CampaignQa.Common.ps1'))))
. ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $toolsDir 'D058Qa.Common.ps1'))))
$out=Resolve-QaOutput $repo $OutputDirectory
$manifestPath=Join-Path $out 'd058-smoke-run.json'
if ($ValidateOnly) {
    $manifest=Get-Content -LiteralPath $manifestPath -Encoding UTF8 -Raw | ConvertFrom-Json
} else {
    Require ($Build -and !(Test-Path -LiteralPath $out)) 'Build requerida y carpeta de evidencia nueva'
    Require (@($Levels | Select-Object -Unique).Count -eq $Levels.Count) 'Niveles repetidos'
    $buildPath=(Resolve-Path -LiteralPath $Build).Path
    Require ([IO.Path]::GetExtension($buildPath) -eq '.exe') 'Build debe ser ejecutable Windows'
    $null=New-Item -ItemType Directory -Path $out
    $uid=[guid]::NewGuid().ToString('N')
    $manifest=[ordered]@{profile='D058';contract='d058-smoke-v1';evidenceKind='player';build=$buildPath;sha256=(Get-FileHash -LiteralPath $buildPath).Hash;
        utc=[DateTime]::UtcNow.ToString('o');seconds=$Seconds;cases=@();scope='Humo; preparación N2/N3 sintética; dos procesos en un PC; no acredita jugabilidad'}
    foreach ($level in $Levels) { foreach ($mode in @('1P','2P')) {
        $name="$level-$mode"; $dir=Join-Path $out $name; $null=New-Item -ItemType Directory -Path $dir
        $case=[pscustomobject]@{name=$name;level=$level;mode=$mode;room="b8-$($uid.Substring(0,12))-$name";launches=@();failure=$null;observationEndUtcTicks=0L}
        $manifest.cases+=,$case
        $processes=@(); $Visible=$false
        try {
            $roles=if ($mode -eq '1P') { @('Offline') } else { @('Host','Client') }
            foreach ($role in $roles) {
                $key="fracture.qa.campaign.D058.B8.$uid.$name.$role"; $log=Join-Path $dir ($role.ToLowerInvariant()+'.log')
                $action=if ($role -eq 'Client') {'join'} elseif ($level -eq 'N1') {'new'} else {'continue'}
                $arguments=@('-fracture-qa-profile','D058','-fracture-qa-campaign',$action,$case.room,
                    '-fracture-qa-progress-key',$key,'-fracture-report','-logFile',$log)
                if ($role -eq 'Offline') { $arguments+='-fracture-qa-offline' }
                if ($role -ne 'Client' -and $level -ne 'N1') { $arguments+=@('-fracture-qa-seed-level',$level) }
                if ($role -ne 'Offline' -and $Region) { $arguments+=@('-fracture-region',$Region) }
                $p=Launch $arguments; $processes+=,$p
                $case.launches+=,[pscustomobject]@{role=$role;key=$key;pid=$p.Id;arguments=$arguments}
                Wait-For { @(Get-D058Events (Read-Log $log) | Where-Object ready).Count -gt 0 } $processes ([DateTime]::UtcNow.AddSeconds(60)) "$name $role listo (perfil completo y B7net requeridos)"
            }
            $deadline=[DateTime]::UtcNow.AddSeconds($Seconds)
            while ([DateTime]::UtcNow -lt $deadline) {
                foreach ($p in $processes) { Require (!$p.HasExited) 'Proceso terminó durante humo' }
                Start-Sleep -Milliseconds 250
            }
        } catch { $case.failure=$_.Exception.Message }
        finally {
            # El corte precede a ambos Kill: la desconexión causada por cerrar uno primero no pertenece al humo.
            $case.observationEndUtcTicks=[DateTime]::UtcNow.Ticks
            foreach ($p in $processes) { if (!$p.HasExited) { $p.Kill(); $null=$p.WaitForExit(10000) } }
            $manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
        }
    } }
}
Require ($manifest.profile -ceq 'D058' -and $manifest.contract -ceq 'd058-smoke-v1') 'Manifiesto de otro perfil/contrato'
Require ($manifest.evidenceKind -cin @('player','synthetic-validator-test')) 'Procedencia de evidencia ausente'
Require (@($manifest.cases).Count -gt 0 -and @($manifest.cases.name | Select-Object -Unique).Count -eq @($manifest.cases).Count) 'Casos vacíos/duplicados'
$results=@(foreach ($case in $manifest.cases) {
    try {
        Require (!$case.failure) "SIN EVIDENCIA: $($case.failure)"
        Require ($case.observationEndUtcTicks -gt 0) 'Corte de observación ausente'
        Require ($case.level -cin @('N1','N2','N3') -and $case.mode -cin @('1P','2P') -and $case.name -ceq "$($case.level)-$($case.mode)") 'Caso inválido'
        $roles=if ($case.mode -eq '1P') {@('Offline')} else {@('Host','Client')}
        Require ((@($case.launches.role) -join ',') -ceq ($roles -join ',')) 'Roles ausentes/duplicados'
        $peers=@{}
        foreach ($launch in $case.launches) {
            Require ($launch.key -cmatch '^fracture\.qa\.campaign\.D058\.[A-Za-z0-9._-]+$') 'Clave D058 fuera del espacio QA'
            $log=Read-Log (Join-Path (Join-Path $out $case.name) ($launch.role.ToLowerInvariant()+'.log'))
            $events=@(Assert-D058Log $log | Where-Object { $_.utcTicks -le [long]$case.observationEndUtcTicks })
            if ($case.level -ne 'N1' -and $launch.role -ne 'Client') {
                Require ([regex]::Matches($log,"(?m)^\[QA-D058-Seed\] importacion_sintetica=$($case.level);no_acredita_recorrido;key=$([regex]::Escape($launch.key))\r?$").Count -eq 1) 'Semilla sintética sin declaración única'
            }
            $peers[$launch.role]=@(Assert-D058Peer $events $launch.role $case.level $launch.key $case.room $(if ($case.mode -eq '1P') {1} else {2}))
        }
        if ($case.mode -eq '2P') {
            Require ($case.launches[0].key -cne $case.launches[1].key) 'Claves locales compartidas entre peers'
            Assert-D058Pair $peers.Host $peers.Client
        }
        [pscustomobject]@{case=$case.name;result='PASA';scope='Humo B8; no certifica recorrido ni dos equipos'}
    } catch { [pscustomobject]@{case=$case.name;result='FALLA';reason=$_.Exception.Message} }
})
$complete=@($manifest.cases).Count -eq 6
$ok=@($results | Where-Object result -cne 'PASA').Count -eq 0
[ordered]@{profile='D058';evidenceKind=$manifest.evidenceKind;result=$(if ($ok) {'PASA'} else {'FALLA'});fullMatrix=$complete;cases=$results} |
    ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'd058-smoke-result.json') -Encoding UTF8
$results | Format-Table -AutoSize
if (!$ok) { throw "Humo D058 FALLA; revisar $out/d058-smoke-result.json" }
Write-Output "Humo D058 PASA (matriz completa=$complete; procedencia=$($manifest.evidenceKind)). Evidencia: $out"
