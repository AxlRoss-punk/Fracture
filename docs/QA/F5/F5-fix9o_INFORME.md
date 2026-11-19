# F5-fix9o — observación local de gravedad e investigación de T4-10

Base: `4a8b438`, HEAD de `codex/F5-fix9-continuo` (fix9n + fix9n-b). Sin commit.
Estado: **En revisión — No verificado en Unity**. La corrección de la evidencia está implementada;
la causa última de las pausas de ejecución de T4-10 necesita una medición nativa.

## Corrección

- `gravity` vuelve a ser exclusivamente el estado observado localmente por `EquivalenceWorld.Capture`.
  Conserva su tick y su tiempo de observación en todos los modos, incluido Teleport.
- El relé escribe una sola fila `gravity_confirmed`, con tick de observación y `source_tick`,
  `source_seq` y `arrival_tick` en `detail`. No crea una fila `gravity` ni rellena snapshots ausentes.
- Se elimina `CausalGravity` y el renombrado a `gravity_snapshot`.
- Diagnóstico optativo de QA en las transiciones de gravedad: frame, delta del frame, contador
  monotónico y frecuencia, reloj de pared local, lote de ticks forward y frame del lote,
  `Runner.Tick`, `LatestServerTick`, `RemoteRenderTime` y RTT. Prefijos `host_`/`client_`/`offline_`
  permiten conservar los datos del origen y de la recepción en una confirmación.
  El contador monotónico permite contrastar los dos procesos de una misma máquina; no sincroniza
  relojes entre equipos. No se usa para cambiar el veredicto ni el tick de las filas.

Intactos: proyección del lote, apuntado, colocación de B al consumir E y revalidación de S2;
fix9n-b; red y física del juego; balance; escenas/prefabs/metas y configuración.
`tools/EquivCsv.cs`, `tools/Compare-Equiv.ps1` y las tolerancias no cambian.

## Qué demuestra el caso original

Fuentes originales de solo lectura: `D:/RV/Fracture/QA_Salida/N1/fix9m-tp/T4-10/`,
CSV Host/Cliente y `coop/host.log`, `coop/client.log`, `qa-run.json`, `coop/run.json`.
Los logs identifican Fusion **2.1.4**, conexión **Direct** y simulación a **64 Hz**.

| Evidencia | Host | Cliente |
|---|---|---|
| Activación C4 observada | seq 122796, tick 2408 | seq 128979, tick 2446 |
| Reloj tick × dt | 37,625 s | 38,21875 s |
| Frame previo al lote | seq 122620, tick 2398 | seq 128739, tick 2424 |
| Frame posterior a la pausa | seq 122936, tick 2420, dt 0,335082710 s | seq 128957, tick 2445, dt 0,333078414 s |
| Siguiente frame del Cliente | — | seq 128987, tick 2446: gravedad ya observada |
| Relé de aceptación de la habilidad | origen 2408 | llegada 2447 |
| Relé de confirmación de gravedad | origen 2408 | llegada 2449 |

No hay frames del Host entre 2398 y 2420: la aplicación de gravedad en 2408 ocurre durante
la recuperación de ese lote, 12 ticks antes de su último tick. El siguiente snapshot observado
por el Cliente queda etiquetado con su tick predictivo 2446. La resta de 38 ticks contiene el
desfase de ejecución dentro del lote y el adelanto del reloj predictivo, además de cualquier
transporte/recepción. **No equivale por sí sola a 593,75 ms de latencia de transporte.** El primer
frame posterior del Host tampoco demuestra por sí solo qué snapshot exacto salió por la red.

Antes de la habilidad ya existe adelanto del Cliente respecto al tiempo de misión replicado:
el informe del Cliente en tick 2418 tiene `time=37.78125`, `missionTime=37.359375`, diferencia
0,421875 s; en tick 2461: `time=38.453125`, `missionTime=38.046875`, diferencia 0,40625 s.
En los informes del Host la diferencia es un tick (0,015625 s). `MissionTime` es una medida de
estado recibido, no un reloj de recepción ni un sustituto autorizado de `tick`.

Hay otra pausa anterior de aproximadamente 654 ms en ambos procesos: primer frame posterior
del Host en 1752, del Cliente en 1808. El Cliente permanece en 1808 durante varias muestras del
informe mientras continúa recibiendo estado. El RTT registrado alcanza un máximo de 921 ms;
las muestras posteriores vuelven a pocos milisegundos y el adelanto persiste. El relé de etapas
y de habilidades también muestra el desfase: no es exclusivo de `NetGravityState`.

Esto concuerda con el modelo de [predicción de Fusion 2](https://doc.photonengine.com/fusion/v2/tutorials/host-mode-basics/3-prediction)
y su [bucle de simulación](https://doc.photonengine.com/fusion/v2/concepts-and-patterns/network-simulation-loop):
el tick predictivo del Cliente no representa el mismo instante de pared que el tick del Host.
API contrastada también con `Assets/Photon/Fusion/Assemblies/Fusion.Runtime.xml`, especialmente
`IBeforeAllTicks`, `LatestServerTick` y `RemoteRenderTime`.

## Qué no queda demostrado y decisión sobre la red

En el código, `ManipulableBody.ApplyGravity` emite `GravityStateChanged` al aplicar el efecto;
`NetGravityState.Publish` escribe inmediatamente las dos propiedades `[Networked]` desde ese
callback. No hay temporizador de reenvío ni espera local por cambio de estado. El sondeo QA lee
`GravityState` directamente, sin esperar a `Present`/`Render` ni interpolar ese booleano.
No se encontró un filtro de interés o prioridad específico de gravedad. La configuración
inspeccionada tiene el simulador de condiciones de red desactivado, y la caja tiene prioridad 1.

**No está probado un defecto de replicación de gravedad ni que el origen de las pausas sea QA.**
Los CSV antiguos no registran un contador monotónico en los eventos, ticks de snapshots por
objeto ni trazas de paquetes. No permiten separar exactamente adelanto predictivo, transporte,
planificación del proceso y espera del sondeo, ni determinar si se perdió algún paquete.
Tampoco permiten atribuir las pausas al GC, al CSV/log, al render o al sistema operativo.
La coincidencia de las pausas y el comportamiento de otros eventos desaconsejan aplicar una
corrección especulativa de red, cambiar intervalos/prioridades o añadir un RPC de gravedad.
Por eso no se modifica código de red de producción. El diagnóstico nuevo permite medir lo
que falta en una repetición nativa; no constituye una corrección demostrada de esas pausas.

**T4-10 sigue siendo FALLA**, con su tolerancia original. No se descuenta el lote, el adelanto
ni el RTT para aprobarlo, ni se clasifica automáticamente como CONOCIDA o SIN EVIDENCIA.

## Pruebas ejecutadas sin Editor

Evidencia auxiliar local en `Temp/F5-fix9o-verify/` (no sustituye a Unity):

- `Verify.csproj`: **155/155** casos NUnit puros; incluye siete casos que invocan el comparador
  PowerShell real sobre CSV escritos por `EquivalenceCsv`: snapshot dentro del límite, a 35 ticks
  (0,546875 s), a 36 ticks (0,5625 s), el original a 38 ticks, ausente, identidad incorrecta y
  valor incorrecto. Todos llevan una confirmación autoritativa correcta. Resultados exigidos:
  PASA/PASA/FALLA/FALLA/SIN EVIDENCIA/FALLA/FALLA. `pure-final.log`.
- En ese ejecutor: **1640** replays de planes por lotes y **1516** comprobaciones geométricas
  sobre YAML conservadas de fix9n, sin PhysX ni motor nativo.
- `Inputs.csproj`: **6/6** replays del adaptador y `NetworkButtons` reales; se conservan los tres
  casos congelados de envío/consumo de fix9l. `input.log`.
- `QaCompile.csproj`: compilación de contratos, Fusion, QA y pruebas seleccionadas contra
  ensamblados locales; **0 errores**. La primera compilación informa los 23 CS0649 existentes
  de campos serializados; la última incremental da 0 advertencias. Sin importación ni weaving.
  `compile-final.log`.
- `Test-Compare-Equiv.ps1` intacto: **176/176** comprobaciones sintéticas. `comparator.log`.
- `Evidence.csproj`: los originales de Host/Cliente y su replay de serialización con el helper
  corregido conservan integridad según `tools/EquivCsv.cs` intacto. El comparador original da
  **FALLA** tanto al original como al replay por `37.625/38.21875`, tolerancia 0,55 s.
  `evidence.log`, `replay-verdict.log`, `replay_T4_Host.csv`, `replay_T4_Cliente.csv`.
- `git diff --check`: correcto. No se ejecutó Editor, Player ni build nueva.

SHA-256 de `tools/EquivCsv.cs` intacto:
`55C8D84AE0537BEA3A5127B6E31FD6D29AC8A2725545B1542A2169B3CF413908`.

## Archivos para revisión

- Modificados: `Assets/01_Scripts/Contracts/EquivalenceCsv.cs`,
  `Assets/01_Scripts/QA/EquivalenceWorld.cs`, `EquivalenceRunner.cs`, `EquivalenceFusionProbe.cs`,
  `Assets/Tests/EditMode/EquivalenceCsvTests.cs`.
- Nuevo: este informe. Los ejecutores y replays auxiliares quedan en `Temp/`.
- Sin cambios en checklist, bitácora, decisiones ni responsables; Claude lleva esos registros.

## Casos nativos pendientes para Claude

1. Suite EditMode completa, incluidas las siete regresiones del comparador y las pruebas
   nativas conservadas de `EquivalenceInputTests`:
   `TeleportBVisitWaitsForConsumedInteractionAndCachesNonconsecutivePolls` (21/53),
   `TeleportPendingBVisitProjectsAimFromBForAllTwentyOneInputs`,
   `TeleportPollBeforePlacementAimsAtThePlannedBankAndCrateWithoutMovingThem`,
   `TeleportExpulsionDoesNotRetireBeforeTheShotFromALateBatchIsConsumed`.
2. Build Windows nueva; repetir T4 Teleport en Offline, Host operador y Cliente operador,
   tres repeticiones independientes por combinación. Conservar las filas gravity y
   gravity_confirmed, ambos logs, manifest y SHA del build. El comparador original decide.
3. En dos procesos de la misma máquina, comparar los `*_stamp / *_frequency` del Host y del
   snapshot local del Cliente para cada activación. Usar `*_runner_tick`, `*_latest_server_tick`,
   `*_forward_ticks`, `*_forward_frame`, `*_frame_dt` y RTT para descomponer la cifra de ticks.
   Los stamps de la confirmación miden el relé; no sustituyen el stamp del snapshot local.
   Conservar un perfil de las pausas si reaparecen (GC/IO/render/planificación), sin filtrar las
   muestras que fallen. Para separar pérdidas/intervalos por objeto hace falta traza de red;
   `LatestServerTick` es global, no prueba qué snapshot de C4 llegó.
4. T3 Teleport (A/B/victoria y gravedad) y T1 continuo en las dos composiciones; confirmar que
   B se coloca al consumir E, S2 se revalida y los lotes siguen apuntando correctamente.
5. Gravedad en dos equipos, incluido retraso/jitter: observación tardía sigue FALLA y ausente
   sigue SIN EVIDENCIA aunque llegue la confirmación. No cambiar tolerancias.

No hay conexiones nuevas que realizar en escenas/prefabs. El probe sigue naciendo únicamente
con argumentos QA. Cierre causal de las pausas y aceptación del juego pendientes de Claude/QA.

> Nota de revisión (Codex, 2026-11-19): los stamps de Mono restan un origen propio de cada proceso; calibrarlos antes de restar tiempos entre procesos.
