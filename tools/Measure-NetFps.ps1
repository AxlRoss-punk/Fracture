param([string]$Exe,[string]$Measured,[string]$Label,[string[]]$Extra=@(),[string]$Out)
# Uso: ./tools/Measure-NetFps.ps1 -Exe <Fracture.exe> -Measured host|client -Label <etiqueta> [-Extra @('-fracture-autowalk')] -Out <carpeta>
# Escribe fps_<etiqueta>_resumen.txt en persistentDataPath (F4-05/F4-06). Requiere que nadie cambie de ventana durante ~2 min.
# Mide FPS en red con foco estricto: el proceso medido en ventana normal, el otro oculto.
$room='f406-'+[guid]::NewGuid().ToString('N').Substring(0,10)
New-Item -ItemType Directory -Force $Out | Out-Null
$fps=@('-fracture-fps','60','-fracture-fps-warmup','15','-fracture-fps-label',$Label)
$hArgs=@('-fracture-host',$room,'-fracture-report','-logFile',"$Out\host.log",'-screen-fullscreen','0','-screen-width','1280','-screen-height','720')
$cArgs=@('-fracture-join',$room,'-fracture-join-delay','2','-fracture-report','-logFile',"$Out\client.log",'-screen-fullscreen','0','-screen-width','1280','-screen-height','720')
if ($Measured -eq 'host') { $hArgs+=$fps } else { $cArgs+=$fps }; $cArgs+=$Extra
$hStyle= if ($Measured -eq 'host') {'Normal'} else {'Hidden'}; $cStyle= if ($Measured -eq 'client') {'Normal'} else {'Hidden'}
$h=Start-Process $Exe -ArgumentList $hArgs -WindowStyle $hStyle -PassThru
$t=[DateTime]::UtcNow.AddSeconds(45)
while (-not ((Test-Path "$Out\host.log") -and (Select-String "$Out\host.log" -Pattern 'Playing' -Quiet)) -and [DateTime]::UtcNow -lt $t) { Start-Sleep -Milliseconds 300 }
$c=Start-Process $Exe -ArgumentList $cArgs -WindowStyle $cStyle -PassThru
Start-Sleep 90
foreach($p in $c,$h){ if(-not $p.HasExited){ $p.Kill(); $p.WaitForExit() } }
Get-Content "$env:USERPROFILE\AppData\LocalLow\AxlRoss\FRACTURE\fps_${Label}_resumen.txt"
foreach($f in 'host.log','client.log'){ "--$f"; (Select-String "$Out\$f" -Pattern 'Exception|\[Error|jugadores 2/2' | Select-Object -First 3).Line; (Select-String "$Out\$f" -Pattern 'RTT' | Select-Object -Last 1).Line }
