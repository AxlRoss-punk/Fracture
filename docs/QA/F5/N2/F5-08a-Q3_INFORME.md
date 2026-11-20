# F5-08a-Q3 — Automatización de R y frontera por ticks

2026-11-20. Rama `codex/F5-08a-Q3`, base `d47a486`.

**En revisión — No verificado en Unity.** Se implementan los casos y sus validadores; no se han ejecutado builds, Players, Editor ni conexiones Photon. Hay una incompatibilidad comprobada entre el criterio pedido y el comportamiento actual de producción: no corresponde acreditar Q3 como PASA.

## Incompatibilidad que debe resolver el coordinador

`NetLife.ResolveAfterTick` pasa `mission.Director.Snapshot.IsCompleted` a `RetryHold.Advance` (líneas 84 y 99). Un ensayo puro contra Gameplay recompilado desde estos fuentes devuelve `RestartMission` en el **primer tick mantenido con `missionCompleted=true`, con `HeldSeconds=0`**. Con `false`, el mismo contador sí espera el umbral del dato. Se ha comprobado sin leer ni modificar el fuente de `RetryHold`, mediante su API pública.

Reproducción mínima: `new RetryHold(1.5f, 4f)`, paso 1 `(tick=1, dt=.01f, time=.01)`, `Advance(false, step, true)`; paso 2 `(2, .01f, .02)`, `Advance(true, step, true)` → `RestartMission`, `Snapshot.HeldSeconds=0`.

Esto impide completar un umbral sostenido durante el aviso conforme al encargo: una pulsación corta ya solicita reinicio. Bajo `RestartsLevel`, las pasadas previstas junto al vencimiento reiniciarían en el primer tick pulsado, mucho antes. Bajo `Ignored`, tampoco existiría una petición válida condicionada al umbral. **Se conserva el criterio estricto:** el validador rechaza esa petición anticipada, con diagnóstico que remite a `RetryHold` y `missionCompleted=true`. Incluye un negativo sintético específico. No se demora artificialmente la entrega del botón ni se cambia la regla para convertirlo en PASA.

Pendiente del coordinador: resolver esta discrepancia entre regla y criterio antes de acreditar la corrida real. Una corrección de producción o una revisión del criterio requieren otro encargo; esta entrega solo modifica QA.

## Diseño de la frontera

El vencimiento `D` procede del snapshot de campaña del catálogo `CampaignData`, convertido de su reloj de simulación al tick del runner. Se comprueba que el host y el actor observan el mismo `D` y la misma política de `CampaignData.RestartDuringCountdown`.

Se obtiene `K`, número de muestras mantenidas para completar el umbral en juego, ejecutando un **contador puro separado `RetryHold`** con `CheckpointHold`, `RestartHold` del avatar y `Runner.DeltaTime`. Así no se copia su tolerancia numérica. Este contador de previsión no modifica el contador real del avatar. `CampaignQaTickPlan` fija `primerHeld = D + offset - K + 1`; la primera muestra aporta el primer delta. `Sample(SimulationStep)` usa exclusivamente `step.Tick`; las esperas de PowerShell solo coordinan arranque/fin y tienen timeout de supervisión.

Cada caso inicia cuatro parejas sucesivas, con máximo dos procesos vivos y salas distintas por pasada:

| Pasada | Entrada prevista | Exigencia |
|---|---|---|
| `short` | Mantener menos de `K` muestras y soltar antes de `D` | Ninguna petición; avanzar N2 |
| `early` | Umbral en `D-N` | Petición real antes de `D`, cerca de la frontera; N1 con RestartsLevel o N2 con Ignored |
| `edge` | Umbral en `D` | Si petición y decisión coinciden con `D`, acreditar frontera exacta; si no, acotarla con early/late |
| `late` | Umbral en `D+N` | N2 ya decidido; una petición tardía recibida durante Loading tampoco lo cancela |

`N=8` por defecto, configurable entre 2 y 24 con `-Q3MarginTicks`. La política se lee de los datos; no se altera durante QA. Los sintéticos y las pruebas de dominio cubren ambas políticas. Cada corrida con build acredita únicamente la política configurada en esa build compatible para ambos peers.

En las pasadas largas se mantiene el botón a través de `scene_start`, `scene_done` y más de `K+N` ticks tras la llegada lista. Se exige que no haya otro reinicio. Después se libera durante medio segundo **expresado en ticks**, se vuelve a mantener y se exige un único reinicio del nivel actual. La pasada tardía acredita específicamente N1→N2 sin reinicio causado por R arrastrada. La entrada nueva se identifica por las referencias del gateway/descriptor Network, incluso con las composiciones inactivas, evitando elegir el Reader de Offline.

### Petición y decisión observadas

- `q3_input`: cambio del botón y `inputTick` realmente muestreado; no equivale a petición.
- `q3_armed`: `firstHeldTick`, `thresholdTick` **previsto**, `holdTicks`, dato y delta.
- `q3_request`: solo en host, observación síncrona de la línea existente de `NetLife` al devolver `RetryAction.RestartMission`, inmediatamente antes de `RequestRestart`. Registra `requestTick`, PlayerRef y fase del flujo. El runner añade `-fracture-report`.
- `q3_decision`: suscripción de solo lectura a `CampaignFlow.SnapshotChanged`, a través del campo privado `_flow` del adaptador. Registra el tick dentro de `Step`, destino, operación y `CanRestart=false`, antes de Pump/retirada. No invoca ni sustituye métodos de producción.
- `q3_arrival`, `q3_held_checked`, `q3_fresh_armed`, `q3_done`: delimitan llegada, observación sostenida y pulsación nueva.

El validador cruza estas trazas con las cargas autoritativas, callbacks reales, épocas, partida, sala, runner y PlayerRef. Comprueba composición/estado limpio de ambos, guardado de cada llegada N2 y ausencia de cargas del cliente. El solapamiento temporal de generaciones del cliente solo se admite entre sus propios callbacks de carga, con convergencia posterior.

### Si no se alcanza el tick exacto

No se ha medido latencia en Players en esta entrega, por lo que **no se afirma que se haya alcanzado ni que sea imposible alcanzar `D`**. El resultado JSON distingue frontera exacta de acotada y conserva ticks previstos, recibidos, decisión y diferencia de recepción respecto a `D`.

La pasada early exige una petición válida real antes de `D`. La late exige el umbral previsto después y N2. Si varios ticks ocurren antes de retirar el mundo y se recibe una petición válida durante Loading, se registra y exige que N2 no cambie. Si la carga retira el contador N1 antes de completar el umbral, el registro de petición queda ausente: **solo se acredita entrada programada del lado posterior y su supresión por retirada/bloqueo de época**, junto con R mantenida en N2. No se presenta el tick previsto como una petición recibida ni como un umbral realmente completado. Las pruebas puras verifican además una petición posterior a la decisión de Loading.

Si jitter/pérdida impiden el lado anterior o la pulsación no empieza en el tick programado, el caso falla con SIN EVIDENCIA; se puede repetir con otro margen conservando las carpetas anteriores. No se acepta una espera de reloj de pared como evidencia de frontera.

## Cómo ejecutar (coordinador/QA)

Desde la raíz, con una build normal nueva con estos fuentes, N1/N2 incluidos y mismo ejecutable para ambos procesos:

```powershell
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q3-Host
./tools/Run-CampaignQ456.ps1 -Build ./Builds/Fracture.exe -Case Q3-Client -Q3MarginTicks 8
```

Q3 queda fuera de `All` por defecto. Para incluir ambos roles: `-Case All -IncludeQ3`. No requiere `NoN2Build`. Las claves de progreso son QA, independientes por rol, y cada pasada usa una sala distinta. La CLI interna es `-fracture-qa-q3 Host|Client:short|early|edge|late:2..24`, junto a la CLI de campaña/control existente; rechaza combinaciones con las ventanas artificiales, solo o quit-at.

Validación posterior sin lanzar procesos:

```powershell
./tools/Run-CampaignQ456.ps1 -ValidateOnly -OutputDirectory ./QA_Salida/CampaignQ456/<corrida>
./tools/Test-CampaignQ456.ps1
```

En Windows PowerShell con ejecución de scripts restringida se puede usar, sin cambiar políticas:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location) 'tools/Test-CampaignQ456.ps1'))))
```

## Archivos y pruebas

Modificados: `Assets/01_Scripts/Contracts/CampaignQaControl.cs`, `CampaignQaCommandLine.cs`, `Assets/01_Scripts/QA/CampaignQaRuntime.cs`, `tools/Run-CampaignQ456.ps1`, `tools/Test-CampaignQ456.ps1`.

Nuevos: `Assets/Tests/EditMode/CampaignQaQ3Tests.cs` y este informe. No se modifican fuentes de producción, escenas, prefabs, assets, metas, configuración, paquetes ni registros del coordinador.

- Desde la raíz: **23 comprobaciones puras del plan/selección y 143/143 sintéticas Q1/Q3/Q456 en verde**, en `QA_Salida/CampaignQ456-tests/d7e94720d9f24b68b697a66425e09cac/` (`pure.json`, `tests.json` y logs por caso). Incluye ambas políticas, ambos roles, frontera exacta/acotada, petición válida posterior a Loading y negativos de umbral corto/anticipado, rol/tick/decisión, callbacks, duplicados, R liberada en carga y misión sucia.
- Arnés externo .NET 10.0.401: **31/31 comprobaciones**: 8 casos de `CampaignQaQ3Tests` sobre `CampaignFlow` real, 9 planes contrastados con `RetryHold` recompilado a 30/60/100 Hz y 14 comprobaciones de CLI. Se invocan los métodos con aserciones NUnit desde un programa .NET; no es una ejecución de NUnit en Editor. Fuente/proyecto/log locales en `Temp/F5-08a-Q3-pure/`.
- Compilación Roslyn contra Unity 6000.5.6f1 / Fusion 2.1.4: Contracts, Gameplay, Assembly-CSharp y fuentes de EditMode, incluidos los nuevos tests. Respuestas y logs locales en `Temp/F5-08a-Q3-compile/`. Solo avisos de APIs obsoletas ya existentes. No acredita weaving ni ejecución nativa.
- Diagnóstico del reinicio inmediato tras victoria: `Temp/F5-08a-Q3-pure/resultado.log`.

## Pendientes y riesgos

El coordinador debe importar el nuevo test `.cs` y versionar su `.meta`, ejecutar EditMode completo, reconstruir los Players y comprobar el enlace de entrada de cada escena con Fusion real. No hay componentes nuevos que conectar en escenas o prefabs. La observación de `_flow` y de referencias de entrada por reflexión y el texto exacto de la línea de NetLife son dependencias explícitas QA; stripping/backend o renombrados deben verificarse en la build. Ausencia de observaciones nunca produce PASA.

Una carga muy breve puede no contener un tick posterior para recibir otra petición; la evidencia se limita como se explica arriba. El censo y los logs síncronos añaden coste QA, por lo que debe conservarse la distinción entre tick programado y recepción real. El comportamiento de entrada sostenida a través de callbacks/épocas sigue pendiente de prueba observada en Unity y dos procesos; dos equipos añaden jitter distinto.

Checkpoint individual y R común antes de victoria, además de QA en dos equipos, permanecen manuales. El máximo estado de esta entrega es En revisión; la incompatibilidad con el umbral solicitado permanece abierta y destacada.
