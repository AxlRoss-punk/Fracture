# F5-2.b CI — recorrido S y silueta local

Base de trabajo: `0cbdd05`, rama `codex/F5-2b-recorrido-S`, con CH `f382bf5` integrado. Sin commit. Estado: **En revisión — No verificado en Unity**.

## Diagnóstico con datos

Se consultaron `comprobaciones.csv`, los eventos pertinentes de los nueve `events.jsonl` y los quince `senales/base-metal.json` de `D:/RV/Fracture/QA_Salida/F5-2b/S-{5-silueta,6-silueta,7-control}`. No se modificó ni recalificó esa evidencia.

### Ruta Offline: obstáculo y plazo distintos

En las tres corridas la orden 50 intenta ir desde `(2,8)` hasta `(2,16)`. Después de Backspace, M1 está de nuevo en `(2,.5,10)`. La cápsula termina delante de esa caja, en `(1.9243,.05,9.1000)`, waypoint 1. Ampliar el plazo no elimina el obstáculo.

| Corrida | Cita de la orden 50 | Tick del corte | Causa registrada |
|---|---|---:|---|
| S-5 | 1683–4684 | 4684 | Fin del presupuesto de recorrido |
| S-6 | 1635–4636 | 4586 | `timeout de orden`, a los 70 s de pared |
| S-7 | 1493–4494 | 4494 | Fin del presupuesto de recorrido |

En S-6 el reloj de pared corta 50 ticks antes del final previsto. Los datos son compatibles con la lentitud observada, pero no identifican la causa de los tirones de la máquina.

### Red: la espera que vence es la neutralización de S2

Tras cargar S2, el guion enviaba nuevos `signals-look`, una pausa y capturas secuenciales de ambos roles antes de empujar M3. Los cuatro segundos de adhesión vencían durante esas operaciones. La orden de empuje sí se aplicaba; su objetivo ambiental ya había vuelto a patrullar. Después vencía `Wait-N2 ... Neutralized`, de seis segundos de pared. Estos cortes preceden a CH.

| Corrida / operador | Carga S2 / vencimiento, ticks Host | Cita del empuje | S2 al aplicarlo: IA / z | Tick del timeout Host |
|---|---|---:|---|---:|
| S-5 / Host | 4804 / 5060 | 5425 | Patrol / 20.35 | 5949 |
| S-5 / Cliente | 4324 / 4580 | 4890 | Patrol / 18.22 | 5402 |
| S-6 / Host | 5110 / 5366 | 5698 | Patrol / 17.81 | 6220 |
| S-7 / Host | 4618 / 4874 | 5189 | Patrol / 18.41 | 5687 |
| S-7 / Cliente | 4018 / 4274 | 4499 | Patrol / 15.02 | 4990 |

`ability-applied` registra aquí el tick previo a la cita, por el orden de instrumentación ya documentado en el lector. Por ejemplo, S-7 Host: cita 5189, evento 5188. Se usó el estado de la autoridad para la posición de esta tabla; el proxy puede mostrar una pose anterior.

### Cliente: el raycast anterior no acreditaba hacia dónde miraba

En los seis `base-metal.json` del Cliente, `Physics.Raycast` devuelve `Suelo_Z1`, pero el resaltador local informa `target=M1`, `slots=1`, `painted=true`. M1 está en `(2,.5,10)`. El código de `NetManipulableBody.Spawned` deja los cuerpos proxy con `detectCollisions=false`. Por ello, el raycast global usado por el arnés omite esas cajas: que encuentre el suelo detrás no demuestra que la cámara esté mal orientada.

Ejemplo S-6, operador Cliente:

- `base-metal`: tick 1415, pies `(.71484,.08,4.92676)`, ojo `(.71484,1.58,4.92676)`, M1 `(2,.5,10)`.
- Disparo posterior, orden 6: cita 1655–1663, `inputTick=1655`, yaw/pitch QA `14.2° / 11.7°`. Es la dirección geométrica esperada desde ese ojo a M1. El raycast diagnóstico vuelve a informar suelo, a 7.82 m, pese a que M1 está antes.
- La orden termina en tick 1688. En todo el JSONL Host de esa variante no hay `consumed` ni `resolved`; tampoco aumenta la versión del resultado magnético. El fallo es ausencia de ejecución observada por el Host, no un rechazo `InvalidTarget`.

Las trazas antiguas no incluyen posición/orientación de cámara ni yaw/pitch aplicados/recibidos en ese frame. **No permiten afirmar que la predicción pisara la orientación QA**, ni atribuir causalmente la pérdida del pulso a CH. CH añadía una espera de dos segundos por una condición que el raycast del proxy no podía satisfacer, y calculaba intención con la cámara del frame anterior. Se retiraron ambas partes.

## Cambio entregado

- Ruta final por `(-4,6) → (-4,16) → (-4,20)`, antes de retomar el acceso conocido a C1. Evita M1, M2 y la caja de impacto sin recolocarlas para abrir paso.
- S usa presupuestos de ticks en las esperas y en el observador de señales. Conserva watchdogs reales: 30 s sin progreso en el lanzador, 60 s sin ticks en la orden del Player y límites absolutos. Un timeout conserva SIN EVIDENCIA.
- Antes de cargar S2 se arma la observación en cada Player. Se guardan PNG/JSON del primer frame observado de adhesión y del neutralizado; el empuje sigue inmediatamente a la carga. El Centinela observado conserva su identidad aunque cambie el objetivo de la cámara.
- Si falta una observación del impacto, se registra SIN EVIDENCIA y se continúa hacia IMÁN FIJO, UNIDO y separación. Una orden rechazada, un Player caído o un error real siguen interrumpiendo la ejecución.
- En S, preparación de 32 ticks y pulsación Fire sostenida durante .3 s dentro de una orden de .6 s. Sigue pasando por el lector y `NetInputMapper`; el Host conserva el flanco y decide la acción.
- Una carga magnética de red sin resolución admite **un único reintento**, con cita nueva, solo después de que el Host supere la ventana original más 32 ticks y no consten consumo ni resolución de ese jugador. Nunca reintenta un rechazo ni una acción consumida. Los intentos quedan en `reintentos.jsonl`; si tampoco hay resolución del segundo, permanece SIN EVIDENCIA.
- La silueta exige un rayo de la cámara local sobre M1, magnetismo seleccionado y resaltado local realmente pintado. Para proxies se intersectan sus `BoxCollider` exactos en la pose presentada, incluyendo rotación/escala, y se conserva el obstáculo PhysX más cercano. No se habilita física ni se toma el resaltador como prueba del apuntado. Una geometría proxy no soportada no acredita la silueta.
- La lectura por momento usa su JSON propio y espera a que esté completo; evita escanear el JSONL entero para recuperar cada captura. Comprueba rol, caso, evento, momento, PNG y resolución.

El JSON nuevo incluye `cameraPosition`, `cameraForward`, `simulationEye`, `aimPosition`, geometría de la caja, `targetDetectCollisions`, `requestedOrientation`, `readerOrientation`, `networkOrientation`, `aimErrorDegrees`, ticks de entrada/simulación y los rayos físico y geométrico por separado. Cada actor registra orientación aplicada y recibida, disponibilidad de entrada, Fire, captura, correspondencia de contexto y generación de vida. Las muestras también incluyen waypoint/distancia y tiempo sin progreso de ticks. El evento `boot` identifica `arnes=F5-2b-CI`.

Así, la próxima corrida podrá distinguir un desacuerdo cámara/simulación, una orientación sustituida, ausencia de entrada en el Host y un fallo de resaltado con apuntado correcto. Los resultados antiguos no se convierten retroactivamente en PASA.

## Archivos

Modificados:

- `Assets/01_Scripts/QA/N2QaRuntime.cs`
- `Assets/01_Scripts/QA/N2QaSignals.cs`
- `Assets/01_Scripts/QA/N2QaWorld.cs`
- `tools/N2Qa.Common.ps1`
- `tools/N2Qa.Signals.ps1`
- `tools/Test-QaN2Harness.ps1`

Creados:

- `Assets/01_Scripts/QA/N2QaRay.cs`
- `Assets/01_Scripts/QA/N2QaSignalWatch.cs`
- `tools/Test-QaN2Ray.ps1`
- Este informe.

## Validación y siguiente corrida

| Comprobación ejecutada | Resultado | Evidencia en este worktree |
|---|---|---|
| `Test-QaN2Harness.ps1` | 375 PASA | `QA_Salida/F5-2b/ci-harness-r9/pruebas-puras.json` |
| `Test-QaN2Ray.ps1`: geometría y transiciones observadas | 24 PASA | `QA_Salida/F5-2b/ci-ray-r3/pruebas-ray.json` |
| `Test-Compare-Equiv.ps1`: lector | 176 PASA | Salida de ejecución en la sesión |
| Compilación C# externa de los 11 assemblies | PASA | `QA_Salida/F5-2b/ci-compile-final/compilacion.log` |

Las sintéticas cubren el carril libre, carga→empuje sin órdenes intermedias, continuación con observaciones ausentes, reloj simulado lento, identidad Cliente durante la espera Host, reintentos permitidos/prohibidos, lectura parcial, rayos paralelos/inversos/interiores/escalados y captura sin inventar una adhesión perdida. Los FALLA/SIN EVIDENCIA impresos por fixtures negativos son resultados esperados de esas pruebas.

**Hay que reconstruir el Player.** Importar los dos auxiliares C# nuevos y guardar sus `.meta`; no requieren montaje en escena. Repetir S con operador Offline, Host y Cliente sobre el mismo Player nuevo y los scripts entregados. Faltan la ejecución observada y la revisión visual de sus PNG para acreditar los criterios del juego. No se abrió Unity ni se ejecutó un Player en este encargo.

Referencia de la consulta utilizada: [Physics.Raycast, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/physics/raycast).

## CJ — cortes de S-8 (2026-11-25)

Base `ddd35b8`, rama `codex/F5-2b-red-M4`, con CI `5733f6d`. **Sin commit; En revisión — No verificado en Unity.** Se leyeron los cinco JSONL y Player logs de `D:/RV/Fracture/QA_Salida/F5-2b/S-8`, `comprobaciones.csv` y los JSON de IMÁN FIJO, antes-impacto, UNIDO y neutralizado disponibles. Los cinco logs tienen cero coincidencias de excepciones/errores del lector. Se conservan los 21 FALLA conocidos.

**Gravedad en red: entrada recibida desde el spawn, no una habilidad ausente ni una cita perdida.** En las muestras Host de los ticks **10817 / 11077**, el operador es respectivamente jugador **1 / 2**; hay entrada, Fire, captura de entrada y contexto válidos, y orientación recibida/aplicada `3.814° / .819°`. `LastResultTick` coincide con la cita y `abilityReason=Blocked`; `gravityReady=0`. M4 sigue libre (`sign=0`, `latched=false`, `kinematic=false`, `gravity=false`) en `(0,1.15,33)`. El ojo está en `(-2,1.58,3)`, a **30.07 m** del centro, frente al alcance configurado de **10 m**. El rayo diagnóstico de 12 m informa `nada`; no identifica el sólido que causó `Blocked` en la consulta completa. No atribuirlo a un rechazo magnético ni a un defecto de apuntado.

La causa previa es el impacto perdido: las consultas JSONL entre carga y empuje dejan vencer S2; después S2 derriba al operador junto a C1.

| Operador | Carga S2 / vencimiento (Host) | Empuje aplicado | Derribo / reaparición |
|---|---|---|---|
| Host | 7035 / 7291 | cita 8281, evento 8280 | 10124 / 10220 |
| Cliente | 7130 / 7386 | cita 8489, evento 8488 | 10660 / 10756 |

El empuje llega **19.47 / 21.23 s** después de cargar, frente a cuatro segundos de adhesión. S2 ya patrulla en `z≈37.16`; M3 aún está en `z=12`. En ambas reapariciones el avatar vuelve a `(-2,.1,3)`; los JSON IMÁN FIJO confirman que el operador sigue allí antes de gravedad.

**Offline, orden 53:** gravedad y carga de M4 sí se aplican en 2706 y 2826. Entre los ticks **3102–3103** el jugador pasa de `(-3.328,.05,32.414)` al spawn `(-2,0,3)` con S1 junto al puesto (`-3.230,.095,32.572`). La retirada se muestrea y consume en **3276**, pero M4 ya está unida en `(0,2.8,34.5)`, a **31.59 m** del ojo. El HUD registra «Fuera de alcance». `OfflineMagnetismComposition.Submit` retorna al fallar `TryQuery`, antes de `Enqueue`: por eso no existe `resolved`, aunque la entrada sí se consumió. Entre el fin de la carga y el siguiente `signals-look` transcurren casi ocho segundos; la certificación de C1 deserializaba toda la historia mientras S1 regresaba. No queda demostrado un defecto nuevo del juego.

**Corrección, solo tools:** S observa la adhesión actual en `state.json`, alinea M3 a dos metros de la pose detenida de S2 mediante el fixture existente y empuja por entrada normal **antes** de certificar la resolución JSONL. Si falta adhesión o pose local válida, o se observa un rechazo, interrumpe. El nuevo lector C# local recorre el texto fuera del bucle PowerShell y filtra cita/id antes de deserializar. C1 conserva su muestra previa y la convergencia sus extremos de `RemoteRenderTime`, tres snapshots y las mismas tolerancias. Se renueva el fixture de S1 antes de C1 y tras certificarlo, y se comprueba el puesto de cada rol y el del operador antes de retirar. Ningún criterio de señales se suaviza.

Archivos modificados: `tools/N2Qa.Common.ps1`, `tools/N2Qa.Cases.ps1`, `tools/N2Qa.Signals.ps1`, `tools/Test-QaN2Harness.ps1` y esta sección. Nuevos: `tools/N2QaTrace.cs` y `tools/Test-QaN2Cj.ps1`. Ningún C# del Player, asset ni registro de progreso modificado.

Validación ejecutada:

- Arnés: **402 PASA**, `QA_Salida/F5-2b/cj-harness-r4/pruebas-puras.json`.
- CJ: **75 PASA**, `QA_Salida/F5-2b/cj-regresiones-r5/pruebas-cj.json`: demora de 1300 ticks al certificar, rechazo/entrada ausente/adhesión vencida, geometría de impacto, pose local del Cliente, reapariciones, convergencia con render atrasado/cliente tardío y transporte UTF8 parcial/BOM/CRLF con escritor concurrente.
- Rayos: **24 PASA**, `QA_Salida/F5-2b/cj-ray-r1/pruebas-ray.json`; lector: **176 PASA**, `tools/cj-lector-r1.log`.
- Compilación externa: **11 assemblies PASA**, `QA_Salida/F5-2b/cj-compile-r1/compilacion.log`; no equivale a weaving, EditMode ni build.
- Relectura real, sin ejecutar Player: S2 Host pasa de **10.64 a .49 s** por consulta; Cliente, de **10.03 a .44 s**, conservando las resoluciones de los ticks 7035/7130 y sus jugadores. Offline 53 conserva cero resoluciones. `QA_Salida/F5-2b/cj-regresiones-r4/resoluciones-s8.json`.

**CJ no requiere reconstruir el Player:** CI ya está incluido en `F5-2b-sil3`; el auxiliar C# se compila con `Add-Type` en el lanzador PowerShell, fuera de Unity. Claude debe repetir S con los tools CJ y el mismo Player en los tres roles, y revisar sus PNG. No hay conexiones nuevas en el Editor ni nuevos `.meta`.

## CK — UNIDO en red y precondiciones (2026-11-25)

Base `17982d9`, rama `codex/F5-2b-unido-red`, con CJ. **Sin commit; En revisión — No verificado en Unity.** Consulta de S-9 y comparación S-8/Cliente en `D:/RV/Fracture/QA_Salida/F5-2b`: JSONL, comprobaciones, JSON próximos y Player logs. Se conservan los 20 FALLA conocidos. El CSV contiene cuatro filas SIN EVIDENCIA para **dos cortes**: `resultado-Accepted` e `interrupcion` por variante. `Accepted` es aquí el resultado **esperado**, no la respuesta del juego.

| Corrida / operador / orden | Acción y cita Host | Respuesta autoritativa | Evidencia |
|---|---|---|---|
| S-9 / Host / 51 | Cargar M4 negativa, 4801–4840 | `Blocked`, versión 10→11; cero `resolved` | `aim`: `Avatar_Red(Clone)@0.85`; ojo `(-3.336,1.58,32.419)`, observador `(-2.180,1.08,32.359)`, M4 `(0,1.727,33)` |
| S-9 / Cliente / 27 | Cargar S1 positiva, 2630–2669 | `OutOfRange`, versión 8→9; cero `resolved` | S1 `(-.406,.083,16.759)`, ojo Cliente `(.105,1.58,5.843)`; HUD «Fuera de alcance» |
| S-8 / Cliente / 27 | Cargar S1 positiva, 5595–5634 | `Accepted`, versión 8→9; un `resolved` en 5595 | S1 permanece en `(0,.083,15)` y se adhiere hasta 5851 |

Las tres ventanas contienen **20 `consumed`** del operador, entrada/Fire/contexto válidos y generación 0 sin derribo. En S-9 hay cupo libre, S1 sin adhesión/inmunidad y M4 sin carga/unión, con gravedad vigente. Se descartan pérdida de pulso, reaparición, cupo y objetivo ocupado como causa de estos cortes. `NetMagnetismWorld.AfterTick` publica el rechazo de `TryQuery` y retorna **antes de `Enqueue`**: por eso no se emite `resolved`. No se demuestra un defecto nuevo del juego.

En ambas corridas Cliente transcurren exactamente **56 ticks** desde preparar S1 hasta disparar: 5539→5595 y 2574→2630. Lo irregular es su movimiento tras `Warp`, que conserva el cerebro/ruta previos; no una demora diferente de transporte en estas ventanas. La fase interna concreta de patrulla/espera no está registrada: su explicación es una inferencia del código, mientras las poses y rechazos sí están medidos.

**Cambios:** observador en `(-2.3,34)`, pasando primero por `(-2.3,31.6)` para rodear Bandeja_Receptor; sale del segmento de carga de M4 y permite seguir observando UNIDO/retirada. S1/S2 se preparan en `z=12` y se renueva su pose después de armar ambas vistas; la IA y los cuatro segundos de adhesión siguen intactos. Antes de cada carga, empuje, gravedad, retirada o reset, QA consulta desde la autoridad y el ojo del operador: primer objetivo real, alcance, disponibilidad/vida, recarga, cupo esperado y gravedad vigente de C1. Los Centinelas requieren dos metros de margen de alcance. Se registra `preflight` y `precondiciones.jsonl`; esas consultas no encolan ni aplican acciones. El reintento de carga sigue limitado a uno, ahora también exige vida/versión estables y ausencia de resultado de habilidad; un rechazo anterior a `Enqueue` nunca permite duplicar la orden. La ausencia de `resolved` conserva SIN EVIDENCIA y añade su diagnóstico.

Archivos: `Assets/01_Scripts/QA/N2QaRuntime.cs`, `N2QaWorld.cs`; `tools/N2Qa.Common.ps1`, `N2Qa.Signals.ps1`, `Test-QaN2Harness.ps1`, `Test-QaN2Cj.ps1`; nuevo `tools/Test-QaN2Ck.ps1`; esta sección. Ningún archivo de juego, escena, asset ni registro de progreso modificado.

Validación ejecutada:

- Arnés: **438 PASA**, `QA_Salida/F5-2b/ck-harness-final/pruebas-puras.json`.
- CJ: **75 PASA**, `QA_Salida/F5-2b/ck-cj-r1/pruebas-cj.json`.
- Rayos: **24 PASA**, `QA_Salida/F5-2b/ck-ray-r1/pruebas-ray.json`.
- Lector: **176 PASA**, `tools/ck-lector-r1.log`.
- CK: **170 PASA**, `QA_Salida/F5-2b/ck-regresiones-r3/pruebas-ck.json`: precondiciones en tres roles, bloqueo por avatar, alcance, vida, cupo/rechazo esperado, gravedad, recarga, unión, geometría y relectura real de las tres ventanas. Detalle: `diagnostico-s9-s8.json` en esa carpeta. Los fixtures negativos conservan sus fallos esperados.
- Compilación externa final: **11 assemblies PASA**, `QA_Salida/F5-2b/ck-compile-final/compilacion.log`; no equivale a weaving, EditMode ni build.

**CK sí requiere reconstruir el Player**, por los dos C# de QA modificados; la traza nueva identifica `arnes=F5-2b-CK`. Sin scripts nuevos en Assets, conexiones de Editor ni `.meta` nuevos. Claude debe repetir S Offline/Host/Cliente con Player CK y estos tools, comprobar que ambas variantes de red terminan con «comprobaciones observadas» y revisar sus PNG. Los criterios y los hallazgos conocidos se mantienen; las sintéticas no acreditan UNIDO observado en red. No se abrió Unity ni se ejecutó un Player en CK.
