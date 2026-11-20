# F5-08a-Q3 — Ajuste a D-028

2026-11-20. Rama `codex/F5-08a-Q3`; ajuste sobre `1530cc2` (base original `d47a486`). **En revisión — No verificado en Unity.**

Se retira la incompatibilidad del informe anterior: D-028 y P-012 autorizan pulsar R tras la victoria. Producción cumple esa regla y permanece intacta.

- Q3 programa la **primera pulsación** en `D-N`, `D` y `D+N` (`early/edge/late`), con `N=8` por defecto, configurable de 2 a 24 ticks. El umbral de juego solo dimensiona la observación sostenida y el reinicio nuevo en destino; no adelanta la pulsación del aviso.
- La política A2 procede de `CampaignData` y se cruza con los snapshots de ambos peers. En este checkout, `Assets/_SO/Campana/Campana_Fracture.asset` declara `_restartDuringCountdown: 0`; `LevelId.cs` lo define como **RestartsLevel**. Antes de D repite N1; después no cancela N2. En D, si R llega antes de la decisión, gana R según el orden de `CampaignFlow.Step`. Con **Ignored** ninguna pulsación cancela el avance.
- Se mantienen la decisión irreversible desde Loading, la observación de R sin soltar a través de la carga y durante más de un umbral en destino, y un único reinicio posterior tras soltar y mantener de nuevo. La pasada tardía exige N2 sin reinicio por R procedente de N1.
- Trazas: `pressTick` programado; `q3_input.inputTick` muestreado; `q3_request.requestTick` observado en el host al salir `NetLife.RestartMission`; `q3_decision.decisionTick` dentro de `CampaignFlow.Step`. El JSON conserva los cuatro y distingue frontera exacta/acotada. La capacidad `q3-v2;D028-first-press` rechaza evidencia del guion anterior.
- Se elimina `short` durante el aviso. El caso sustituto «durante juego, pulso <1,5 s no reinicia ni vuelve al checkpoint» queda **fuera de Q3**: el arnés se arma al recibir VictoryCountdown y no instrumenta el retorno individual al checkpoint. Ya existe cobertura pura de esa regla en `RetryHoldTests.ReleaseConfirmsCheckpointOnlyBetweenThresholds` (0,5 y 1,49 s); no equivale a acreditarla en Players.

Archivos modificados: `Assets/01_Scripts/Contracts/CampaignQaControl.cs`, `CampaignQaCommandLine.cs`, `Assets/01_Scripts/QA/CampaignQaRuntime.cs`, `Assets/Tests/EditMode/CampaignQaQ3Tests.cs`, `tools/Run-CampaignQ456.ps1`, `tools/Test-CampaignQ456.ps1` y este informe. Los tests Q3 ahora conectan el primer flanco de `RetryHold` con ambas políticas y prueban la petición posterior a Loading. Sin cambios en reglas, escenas, prefabs, assets, metas ni registros del coordinador.

Desde la raíz, sintéticas sin iniciar Players (también funciona con políticas de scripts restringidas, sin cambiarlas):

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location) 'tools/Test-CampaignQ456.ps1'))))
```

Evidencia del ajuste: desde la raíz, **23 comprobaciones puras y 146/146 sintéticas Q1/Q3/Q456 PASA**, en `QA_Salida/CampaignQ456-tests/f20899cd64c54aee824c036a9bea6c2c/` (`pure.json`, `tests.json`, logs y JSON por caso). Ambas políticas y roles, frontera exacta/acotada, petición durante Loading y negativos de política, guion antiguo, petición previa al flanco, umbral sostenido obsoleto, tick, callbacks y R liberada en carga. `git diff --check` sin errores. Las compilaciones y resultados .NET del informe sustituido pertenecen al wip anterior y no acreditan este ajuste. No se ejecutaron builds, Players, Editor ni EditMode en esta entrega.

Para el coordinador, posteriormente con un Player compatible que incluya N1/N2 y estos ganchos:

```powershell
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q3-Host
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q3-Client -Q3MarginTicks 8
./tools/Run-CampaignQ456.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ456/<corrida>
```

Q3 sigue fuera de `All`; `-Case All -IncludeQ3` incluye ambos roles. Máximo dos procesos simultáneos, tres parejas sucesivas y salas distintas. La CLI interna admite `Host|Client:early|edge|late:2..24`.

Riesgos/pendientes: validar en Unity/Fusion el enlace del input por escena y las observaciones por reflexión/texto de log; ejecutar EditMode y QA con dos procesos/equipos. Si la carga retira N1 antes de recibir la pulsación tardía, se acredita la pulsación muestreada posterior y su supresión por retirada/bloqueo de época, **no una petición recibida durante Loading**. La sintética correspondiente verifica el validador; el test de dominio conserva ese caso, pendiente de ejecución. Si se salta el tick programado o early no llega antes de D, falla SIN EVIDENCIA; se puede repetir con otro margen. No hay componentes que conectar en escenas/prefabs. Claude debe importar/versionar el `.meta` pendiente del test nuevo del wip antes de integrarlo.
