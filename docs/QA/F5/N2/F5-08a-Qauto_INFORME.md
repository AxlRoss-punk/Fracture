# F5-08a-Qauto — runner de Q4/Q5/Q6

Base: `0fce13a`. Rama: `codex/F5-08a-Qauto`. Estado: **En revisión — No verificado en Unity**.

Implementación para un PC con un máximo de dos Players simultáneos. No se abrió el Editor, no se generó una build ni se ejecutaron estos casos en un Player real. Las pruebas sintéticas y la compilación externa descritas abajo no acreditan aceptación de campaña/Fusion.

## Archivos

| Archivo | Cambio |
|---|---|
| `tools/Run-CampaignQ456.ps1` | Runner por caso, manifiesto con build/hash/PID/argumentos, claves independientes, cierre exclusivo de procesos propios, validación posterior y `-ValidateOnly`. |
| `tools/CampaignQa.Common.ps1` | Lectura/parsing de logs, lanzamiento, espera, argumentos Windows y confinamiento de salidas; rechaza enlaces/junctions en la ruta QA. |
| `tools/Run-CampaignQ2.ps1` | Usa las funciones comunes; conserva sus criterios de aceptación. |
| `tools/Test-CampaignQ456.ps1` | Regresión positiva y negativa del validador con logs explícitamente sintéticos. |
| `Assets/01_Scripts/Contracts/CampaignQaCommandLine.cs` | Opciones QA de control, arranque diferido, ejecución T1 sin compañero, cierre por fase y ventana artificial; rearme explícito del arranque del menú. |
| `Assets/01_Scripts/Contracts/CampaignQaControl.cs` | Protocolo puro secuenciado e idempotente; distingue despacho de carga, inicio real y fin, incluidos ambos órdenes de callbacks/snapshot. |
| `Assets/01_Scripts/QA/CampaignQaLogMonitor.cs` | Arranca el controlador y le entrega las trazas existentes; mantiene el monitor de errores. |
| `Assets/01_Scripts/QA/CampaignQaRuntime.cs` | Controlador persistente, censo también de objetos inactivos, callbacks de solo observación, menú mediante cierre público asíncrono, preparación artificial y muestras explícitas. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | T1 puede arrancar solo con `-fracture-qa-solo`; un cierre QA solicitado deja de clasificarse como aborto del guion. |
| `Assets/01_Scripts/QA/N1bNetworkCallbacks.cs` | Observación opcional de inicio/fin de carga, desactivada por defecto para conservar N1b. |
| `Assets/Tests/EditMode/CampaignQaCommandLineTests.cs` | CLI incompleta/duplicada, claves aisladas, rearme, defer/solo y límites de la ventana. |
| `Assets/Tests/EditMode/CampaignQaControlTests.cs` | Consumo único, órdenes inválidas, cierre único y fronteras reales de carga. |
| Este informe | Ejecución, evidencia y límites. |

No se modifican escenas, prefabs, assets, metas, ajustes, paquetes, lógica de producción de juego/red ni registros de avance.

## Ejecución

Desde la raíz del worktree, con una build Windows que incluya estos scripts:

```powershell
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case All -Cycles 10
```

Para cada caso, sustituir `All` por el valor de esta tabla:

| `-Case` | Acción y aceptación exigida |
|---|---|
| `Q5a-Countdown` | T1 host + cliente Quieto. El cliente solicita y confirma cierre durante aviso; el host llega y guarda N2 solo, sin errores. |
| `Q5a-Loading` | Misma pareja. El cliente cierra después de inicio real de carga, antes de terminarla; el host llega y guarda N2 solo. No basta el log del despacho `LoadScene`. |
| `Q5b` | Ambos llegan a N2; sale la aplicación host. El cliente muestra aviso y menú estable, sin runner, avatar, misión, mundo ni composición Offline residual. |
| `Q4a-Countdown` | Host T1 solo y cliente prearrancado en menú. Se libera Join durante aviso; exige rechazo verificable en esa fase, ningún avatar nuevo y host solo en N2. |
| `Q4a-Loading` | Igual durante carga. Por defecto se añade una parada artificial de 3000 ms del hilo principal del host en `OnSceneLoadStart`, **después** del cierre de admisión de producción. Se registra `window_begin/window_end`. |
| `Q4b` | Host T1 solo llega y guarda N2; el cliente entra entonces. Exige mismo RunId/época/operación y pareja, sin nueva carga del host y checkpoint Inicio observado por la autoridad. |
| `Q6a` | Pareja en N2 guardado; se colocan artificialmente ambos avatares en un trigger de checkpoint y se espera el avance real de ambos. Se desplaza una caja cuatro metros hacia arriba y se cierran ambos procesos. Host arranca `continue` con su misma clave y cliente entra con la suya: N2 nuevo, checkpoints iniciales, objetivos limpios y poses de cajas iniciales, también observadas por el cliente. |
| `Q6b` | N ciclos completos N1→menú por ambos roles en los mismos dos procesos. Cierre por API pública del gateway y siguiente arranque del menú. Exige censos limpios por ciclo, un Closing/Inactive por ciclo, registro único de observador por runner y ausencia de OnPlayerJoined duplicado para un jugador/runner. No simula la tecla F10. |

Ejemplos adicionales:

```powershell
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q5a-Loading
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q4a-Loading -AdmissionWindowMilliseconds 0
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q6a -Visible
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q6b -Cycles 10
./tools/Run-CampaignQ456.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ456/<corrida>
./tools/Test-CampaignQ456.ps1
```

La salida por defecto es `QA_Salida/CampaignQ456/<fecha-id>/`. `-OutputDirectory` debe quedar dentro de `QA_Salida` y ser nueva al lanzar. No se usa `Temp/`. Cada caso conserva `seed-host.log`, `seed-client.log`, los archivos de control y los CSV T1 cuando corresponda. Q6a añade `resume-host.log` y `resume-client.log`. `q456-run.json` conserva argumentos, PID, claves, sala, hash del ejecutable y errores de orquestación; `q456-result.json` conserva resultado y motivos. Se cierran exclusivamente los procesos que devolvió `Start-Process` para esa corrida. Una build anterior falla por ausencia del marcador `q456-v1`, sin aprobar silenciosamente.

Las órdenes del buzón son `id comando`, reemplazadas de forma atómica dentro de la salida QA; cada id se consume una sola vez. El runtime solo lee ese buzón con `-fracture-qa-control` y campaña QA válida. Sin los argumentos nuevos no crea el controlador ni modifica la ruta de Q2/partida normal.

En Windows con ejecución de archivos `.ps1` deshabilitada se pueden ejecutar los scripts propios desde esta raíz sin cambiar la configuración del equipo:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-CampaignQ456.ps1')))) -Build ./Builds/Fracture.exe -Case All
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-CampaignQ456.ps1'))))
```

## Evidencia obtenida

- Compilación Roslyn externa de ocho assemblies contra las referencias instaladas de Unity 6000.5.6f1/Fusion: **0 errores**. Incluye Contracts, QA y EditMode. Persisten advertencias del código existente; el nuevo controlador no aporta advertencias. Evidencia: `QA_Salida/F5-08a-Q456-check/compile-summary.log` y logs `.log/.rsp` por assembly. No ejecuta weaving ni importación Unity.
- **78/78 pruebas NUnit puras**, incluidos `CampaignQaCommandLineTests`, `CampaignQaControlTests` y la regresión `EquivalenceArgumentsTests`, ejecutadas fuera de Unity. **5/5 comprobaciones adicionales en procesos .NET** de aislamiento de claves y consumo único. Evidencia: `QA_Salida/F5-08a-Q456-check/pure-tests.log`, `pure-and-processes.log` y `PureRunner.cs`.
- **44/44 pruebas sintéticas del validador Q456**: ocho casos positivos, entrada inicial legítima del host, callbacks iniciales de carga legítimos y regresiones de fase incorrecta, carga aún no iniciada, cierre tardío, identidad cambiada/ausente, guardado de otra llegada, errores, residuos incluso de avatar inválido, ventana perdida, avatar admitido, progreso concedido al rechazado, llegada perdida, recarga indebida, checkpoints/cajas sin alterar o restaurados, objetivo restaurado y callbacks/órdenes duplicados. Evidencia: `QA_Salida/CampaignQ456-tests/b061cdffd741416bb9f51052685731a9/tests.json`. Reproducibles con `tools/Test-CampaignQ456.ps1`.
- **28/28 regresiones sintéticas de Q2** tras extraer las funciones comunes. Evidencia: `QA_Salida/F5-08a-Q456-check/q2-regression/` y `Test-Q2-Validator.ps1`.
- Parsing de los scripts PowerShell y revisión del diff; ninguna prueba en el Editor ni observación real de los ocho casos.

## Pendiente de Claude y riesgos

1. Importar los tres `.cs` nuevos (`CampaignQaControl`, `CampaignQaRuntime` y `CampaignQaControlTests`) y versionar sus `.meta` junto al código. **No hay componentes que conectar manualmente en escenas/prefabs:** el monitor inicializa el controlador solo por CLI QA.
2. Ejecutar EditMode en Unity, comprobar importación/weaving y generar una build con N1/N2 y el montaje vigente de campaña. La build anterior de Q2 no contiene los ganchos nuevos.
3. Ejecutar los ocho casos, conservar los logs reales y revisar los censos. Solo después Claude/QA puede acreditar aceptación. Repetir Q2/Q4/Q5 esenciales en dos equipos con latencia observada.
4. Q4a valida la fase de la solicitud del host o, si Photon rechaza antes del callback, encierra temporalmente el rechazo entre dos observaciones del host en la misma fase. Una ventana perdida **falla con SIN EVIDENCIA**; no equivale a rechazo probado. La ventana artificial de carga es opcional, acotada a 0–5000 ms y puede provocar timeouts si la red es lenta; no mide rendimiento ni reemplaza una carga natural. Si un rechazo esperado se imprime como Error/Exception, el validador es deliberadamente estricto y exige revisar el log real antes de clasificarlo.
5. Q6a localiza un componente con «Checkpoint» en el nombre de tipo y collider trigger, priorizando mayor z. Si el montaje N2 no lo expone o ese trigger no avanza ambos checkpoints, la preparación falla; no se inventa progreso. Verificar en la primera corrida el nombre del trigger registrado. Las posiciones iniciales de cajas se comparan con tolerancia de 0,25 m en host y 0,5 m entre peers; si una caja se mueve espontáneamente al inicio, revisar ese montaje antes de atribuirlo a persistencia.
6. Q6b cubre propietarios y callbacks observables en el log; no demuestra ausencia de suscriptores internos que nunca se manifiestan. Los casos usan conexiones Photon reales cuando se ejecutan con una build; errores de nube son fallos de corrida, no evidencia funcional.

## No automatizados

- **Q1:** hace falta otra variante de build con N2 ausente/deshabilitado, compatible para ambos procesos, y conservar la configuración de producción. No puede producirse esa variante con este ejecutable ni desde QA sin tocar catálogo/build settings; corresponde a Claude en el Editor.
- **Q3:** la pulsación R y el umbral válido deben alinearse con el tick de vencimiento y registrar el tick de recepción/decisión del host. Un buzón de pared y logs de fase no garantizan esa frontera. Haría falta un plan de entrada QA coordinado con ticks Fusion, instrumentación de petición válida/decisión y variantes RestartsLevel/Ignored; sin cambiar las reglas de producción.
- Se mantienen manuales los demás subcasos amplios de Q4–Q6 del guion original: incompatibilidad de builds, conexión ya en vuelo al cerrar, reinicio, snapshots/cargas lentas, fallos de catálogo/carga/plazo, datos inválidos/futuros/escritura, alternancia Offline, reentrada con checkpoint antiguo y laboratorio posterior. Este encargo automatiza los esenciales enumerados, no todo Q1–Q6.
