<# T12b/c (D-040): acciones y efectos durante cada ventana de 60 s, con foco por rol.
   Una captura invalida o sin actividad en cualquiera de los seis tramos de 10 s no pasa. #>
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Exe,
    [ValidateSet('All','b','c')][string]$Load='All',
    [ValidateSet('All','Offline','Host','Cliente')][string]$Role='All',
    [ValidateRange(1,10)][int]$Repetitions=3,
    [ValidateRange(10,120)][int]$Warmup=30,
    [string]$Region='',
    [ValidateSet('N1','N2','N3')][string]$Scene='N1',
    [Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'N1b.Common.ps1')
$script:N1bRegion=$Region
if (Test-N1bEditorOpen) { throw 'Cierra el Editor de Unity antes de medir' }
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Usa una carpeta nueva para conservar evidencia' }
$exePath=(Resolve-Path -LiteralPath $Exe).Path
if ([IO.Path]::GetExtension($exePath) -ne '.exe') { throw 'Exe debe ser el ejecutable de Windows' }
$null=New-Item -ItemType Directory -Path $OutputDirectory
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
[ordered]@{build=$exePath;sha256=(Get-FileHash -LiteralPath $exePath).Hash;utc=[DateTime]::UtcNow.ToString('o');
    scene=$Scene;sceneName=(Get-N1bSceneName $Scene);region=$Region;
    load=$Load;role=$Role;repetitions=$Repetitions;warmup=$Warmup;window=60;
    note='Carga sintetica con colocaciones QA registradas; sin umbral FPS de aprobado. Un solo rol con foco por corrida.'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'manifest.json') -Encoding UTF8
$loads=if($Load -eq 'All'){@('b','c')}else{@($Load)}
$roles=if($Role -eq 'All'){@('Offline','Host','Cliente')}else{@($Role)}
foreach($kind in $loads) { foreach($measured in $roles) { for($run=1;$run -le $Repetitions;$run++) {
    $id="T12$kind-$measured-$run"
    $d=Join-Path $out $id
    try {
        if (Test-N1bEditorOpen) { throw 'Unity sigue abierto' }
        Write-Host "$id : 60 s con foco, calentamiento $Warmup s. No cambies de ventana."
        $fps=@('-fracture-fps','60','-fracture-fps-warmup',"$Warmup",'-fracture-fps-label',$id,
            '-fracture-fps-out',$d,'-fracture-fps-qa-wait')
        $authority=if($measured -eq 'Offline'){'Offline'}else{'Host'}
        if($measured -eq 'Offline') {
            $null=Start-N1b $exePath $d Offline -Extra $fps -Visible -Scene $Scene
            $h=Wait-N1b $d Offline {param($s) $s.ready -and $s.errors -eq 0}
        } else {
            $room='n1bc-'+[guid]::NewGuid().ToString('N').Substring(0,12)
            $hostExtra=if($measured -eq 'Host'){$fps}else{@()}
            $clientExtra=if($measured -eq 'Cliente'){$fps}else{@()}
            $null=Start-N1b $exePath $d Host $room -Extra $hostExtra -Visible:($measured -eq 'Host') -Scene $Scene
            $null=Wait-N1b $d Host {param($s) $s.ready -and $s.errors -eq 0}
            $null=Start-N1b $exePath $d Cliente $room -Extra $clientExtra -Visible:($measured -eq 'Cliente') -Scene $Scene
            $null=Wait-N1b $d Cliente {param($s) $s.ready -and $s.errors -eq 0}
            $h=Wait-N1b $d Host {param($s) $s.players -eq 2 -and $s.errors -eq 0}
        }
        $processRoles=if($measured -eq 'Offline'){@('Offline')}else{@('Host','Cliente')}
        foreach($r in $processRoles) {
            $state=Wait-N1b $d $r {param($s) $s.PSObject.Properties['scene'] -and $s.scene} # el estado puede no existir aún (Cliente, i_humo_N1_c_Cliente; Claude 25-nov)
            if($state.scene -ne (Get-N1bSceneName $Scene)) { throw "FALLA: $r arranco en otra escena: $($state.scene)" }
        }
        if($true) { # N1 incluido (Claude, 25-nov): S1 derribaba al operador del banco c
            # Entrada ordinaria de la autoridad; S1 cae por su regla ambiental antes del calentamiento.
            $h=Send-N1b $d $authority @{action='prepare_load';target='S1'}
        }
        $tick=$h.tick+128
        $target=$h.loadTarget
        if(!$target) { throw 'SIN EVIDENCIA: la build no publica el objetivo del banco por escena' }
        # Host coloca al actor que se mide; solo ese actor dispara. El host observa sus efectos.
        $hostId=Send-N1b $d $authority @{action='load';load=$kind;target=$target;tick=$tick;peer=($measured -eq 'Cliente')} -NoWait
        if($measured -eq 'Cliente') {
            $clientId=Send-N1b $d Cliente @{action='load';load=$kind;target=$target;tick=$tick;peer=$false} -NoWait
        }
        $summary=Join-Path $d "fps_${id}_resumen.txt"
        $deadline=[DateTime]::UtcNow.AddSeconds($Warmup+150)
        do {
            if(Test-N1bEditorOpen) { throw 'FALLA: se abrio Unity durante la ventana' }
            foreach($p in $script:N1bProcesses) { if($p.HasExited) {throw 'SIN EVIDENCIA: proceso termino antes del resumen'} }
            if(Test-Path -LiteralPath $summary) {break}
            Start-Sleep -Milliseconds 250
        } while([DateTime]::UtcNow -lt $deadline)
        if(!(Test-Path -LiteralPath $summary)) { throw 'SIN EVIDENCIA: no se genero un resumen nuevo' }
        $s=Wait-N1bCommand $d $authority $hostId
        $text=Get-Content -LiteralPath $summary -Raw -Encoding UTF8
        Assert-N1b "$id-foco-escena" (Test-N1bFpsSummary $text $Scene) ($text.Trim())
        Assert-N1b "$id-carga-efectiva" ($s.loadVerdict -eq 'PASA') "Host/Offline.csv window_end: $($s.loadVerdict); seis tramos con cada efecto requerido"
        $framePath=Join-Path $d "fps_${id}.csv"
        $durationMatch=[regex]::Match($text,'\bduracion_s=([0-9.]+)')
        $duration=if($durationMatch.Success){[double]::Parse($durationMatch.Groups[1].Value,[cultureinfo]::InvariantCulture)}else{0.0}
        Assert-N1b "$id-frames" ((Test-Path -LiteralPath $framePath) -and $duration -ge 60 -and $text -match '\bp95_ms=') 'CSV por frame y resumen FPS/p95/pausas; duracion >=60 s'
        foreach($r in $processRoles) {
            $state=Read-N1b $d $r
            Assert-N1b "$id-$r-errores" ($state -and $state.errors -eq 0 -and !$state.failure -and
                $state.scene -eq (Get-N1bSceneName $Scene)) "$r.csv escena y errores estructurados + $r.log"
        }
    } catch { Error-N1bVerdict $id $_.Exception.Message }
    finally { Stop-N1b; Export-N1b $out }
} } }
$errors=@(Get-N1bErrors $out)
$errors | Export-Csv -LiteralPath (Join-Path $out 'errores.csv') -NoTypeInformation -Encoding UTF8
Assert-N1b 'logs-sin-errores' (@($errors | Where-Object errores -gt 0).Count -eq 0) 'Logs y eventos error de ambos roles; errores.csv'
Export-N1b $out
if (@($script:N1bVerdicts | Where-Object resultado -ne 'PASA').Count) { throw "T12 incompleto: revisar $out\veredictos.csv" }
Write-Host "Evidencia: $out. Conservar tambien commit/hash de la build completa."
