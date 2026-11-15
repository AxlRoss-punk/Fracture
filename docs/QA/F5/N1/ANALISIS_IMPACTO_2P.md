# F5-fix3 — impacto de la caja en S1 en N1

2026-11-15. Base y HEAD de partida: `ab565120d1134c3e416a61143978d8287c0f57b8`, rama `codex/F5-fix3-impacto`. Sin commit ni operación de Unity. **En revisión — No verificado en Unity.**

## Conclusión y clasificación

**(b), defecto real de pose autoritativa del Centinela en red. El empuje inicial ya es equivalente.** En `T1-fix2-r1`, S1 vuelve hacia el sur en ambas composiciones y está prácticamente en el mismo lugar al disparar. Sin embargo, el host conserva una orientación incorrecta: se mueve al sur mirando aproximadamente a 124°, mientras Offline mira a 180°. El operador queda fuera del cono de visión del host. Offline entra en Chase, se aproxima más deprisa y recibe el impacto antes; Host permanece en Patrol y recibe un contacto posterior y distinto. Cambian la neutralización y la pose final de la caja.

La causa de código es la sincronización incompleta entre navegación y presentación: `SentinelController.SynchronizeNavigationPose` restauraba `NavMeshAgent.nextPosition`, pero reutilizaba `transform.rotation`, que también escribe `NetworkTransform` al interpolar el host cinemático. Esa rotación pasa directamente a `SentinelSensor.Sense`. No es una simple diferencia visual: interviene en la percepción autoritativa.

Se implementa una corrección acotada del escritor de rotación, sin aumentar el empuje ni rebajar los umbrales de impacto. La cadena causal está sustentada por código y registros; **el éxito de T1 con la corrección sigue pendiente de una build y prueba observadas**. Los CSV no contienen las normales ni los callbacks del contacto, por lo que no permiten reconstruir su momento normal exacto.

No se clasifica como (c): D-041.5 conserva las diferencias documentadas de cápsula, alturas de rayos, gracia, derribo y altura de reaparición. El rumbo corrompido por otro escritor no es la diferencia de altura de pose registrada en esa decisión. No se unifica ninguna de aquellas diferencias. Tampoco basta clasificarlo como (a): una espera QA puede terminar correctamente aunque exista este defecto de percepción del juego.

## Evidencia y método

Se leyeron los cuatro archivos solicitados en cada carpeta de `D:/RV/Fracture/Temp/QA-N1/`: `T1-fix2-r1` y `T1-tp-r2`. Se alinearon las muestras de cada autoridad respecto al `ability_result` Accepted del segundo disparo, no respecto al tiempo absoluto de arranque ni a la llegada del relé. Las filas se identifican por `seq` y tick. Cifras de las tablas redondeadas; los originales no se modificaron.

SHA-256 de los CSV, para identificar las entradas:

| Carpeta | Archivo | SHA-256 |
|---|---|---|
| T1-fix2-r1 | equiv_n1_Offline.csv | `166D26BC7B3701787AE50A5B428AB3816E736156F386FE8A8C33B13DBE28D6A2` |
| T1-fix2-r1 | equiv_n1_Host.csv | `A599D150B5545F0DBC1EDA566BA14C9C48C184AA0637CFFC6D3343339E8DC497` |
| T1-fix2-r1 | equiv_n1_Cliente.csv | `DC9B374A1F00F0745C0A0A18424D5D7E6F9D927EF073481015A73BF51A2B912C` |
| T1-fix2-r1 | comparacion.csv | `7D9EA5E7E923A15DF16677CF4EA7F847AD5D531E6DABF7CD9B02082FD27B6A22` |
| T1-tp-r2 | equiv_n1_Offline.csv | `B2F5EA6F1863088826ED239DECE81FB1A4CC091AE21CE5243B863B71CC0246A2` |
| T1-tp-r2 | equiv_n1_Host.csv | `F21218154EA8DF6FB93FCF8C47FF46A450C40A66213B17899851FEFE05C406EA` |
| T1-tp-r2 | equiv_n1_Cliente.csv | `C56FAD262AD94144A8B28F0DCA239BF8A641906A7509B3D7D9A71F9E992DF997` |
| T1-tp-r2 | comparacion.csv | `CBBCAA1E63F06B95C25C2C0C82A720D1EF6468A76B3F737799D12B4E19360626` |

Los `qa-run.json` nombran builds F5-fix2/F5-N1 y conservan el mismo hash de `Fracture.exe`. Eso no identifica por sí solo los assemblies administrados: no se atribuye a esas builds un commit exacto no conservado en su manifiesto. El análisis de código corresponde a la base indicada arriba.

### Identidad y aplicación del empuje

El catálogo no sigue el orden de las zonas. `EquivalenceWorld.Bind` distingue el ID de catálogo (`target`, `body_pose`) y el nombre lógico (`logical_target`, `impactor_logical`):

| Caja en CSV / catálogo | Caja lógica del guion | Pose inicial |
|---|---|---|
| C1 | C3 | (0; 0,5; 44,5) |
| C2 | C1 | (0; 0,5; 12) |
| **C3** | **C2, encuentro de S1** | **(−1; 0,5; 24)** |
| C4 | C4 | (−5; 0,75; 25) |
| C5 | C5 | (5,5; 1; 27) |

En fix2-r1, Offline acepta el disparo a C3 en `seq=168788`, tick 1190, `t=23,77999061`; Host en `seq=58739`, tick 1548, `t=12,75`. Ambos dicen `ability=Push;logical_target=C2;command=2;generation=1`. No se dispara sobre S1 ni sobre otra caja.

| Magnitud al disparar | Offline | Host |
|---|---|---|
| C3: posición / masa / velocidad previa | (−1; 0,5; 24) / 10 kg / (0; 0; 0) | Iguales |
| C3: velocidad inmediatamente aplicada | (3,57770920; 0; 7,15541697) | (3,57770896; 0; 7,15541792) |
| Dirección efectiva, normalizada | (0,4472136; 0; 0,8944272) | Igual dentro del redondeo |
| Rapidez resultante / impulso | ≈8 m/s / 80 N·s | Iguales |
| Entrada consumida: yaw / pitch | 26,565052° / 45,807476° | 26,565052° / 46,544598° |
| Pies del operador | (−1,5; 0,05; 23) | (−1,5; 0,08; 23) |

La muestra anterior de C3 está en reposo en ambos (`seq=168649`/`58663`). La muestra del disparo es `seq=168792`/`58742`. Las rotaciones iniciales de la caja son identidad salvo errores de orden 10⁻⁸. El distinto pitch corresponde a las alturas de composición; D-023 elimina la componente descendente y renormaliza. En este disparo no cambia el impulso horizontal.

C2 de catálogo, empujada antes en Z1, está ya asentada en ambos en (0,01263; 0,50000; 15,34704), velocidad cero, y conserva esa pose durante este encuentro. No intercambia identidad con C3 ni transmite un impulso adicional.

Lectura de ambos caminos:

- `OfflineSimulationDriver` crea `AbilityService` y llama `Abilities.Simulate` desde la cámara en su FixedUpdate (`:76`, `:138`).
- `NetAbilities` crea **el mismo servicio** y llama `_service.Simulate` en la autoridad desde la pose del avatar (`:110`, `:214`).
- Los dos usan `RaycastManipulationWorld.Apply` → `ManipulableBody.ApplyPush` (`:66`, `:47`). No hay dos implementaciones distintas de la fuerza.
- `ApplyPush` suma `direction * (Impulse / mass)` a `Rigidbody.linearVelocity`, limita a MaxSpeed y despierta el cuerpo. Es el equivalente instantáneo de ForceMode.Impulse; **no usa AddForceAtPosition ni aplica par en el punto del raycast**. `selection.Point` se transporta, pero no altera este cálculo.
- `NetManipulableBody` aplica datos/masa/escala de catálogo y registra el cuerpo. Solo el proxy cliente se hace cinemático y pierde colisiones; la caja del host es dinámica. No aplica otra fuerza.

Los ticks son distintos: Offline ≈0,02 s, Fusion 0,015625 s. No se igualan relojes ni se deduce una fuerza distinta de ellos. Las velocidades iniciales coinciden; durante el deslizamiento reaparecen también velocidades prácticamente idénticas tras pasos físicos equivalentes. Por ejemplo, alrededor de +0,20 s, `(2,24176; 0,12082; 5,02393)` m/s. `body_pose` registra **Transform** y velocidad de Rigidbody: en el host la posición puede estar interpolada aunque la velocidad sea física. No debe calcularse un Δv a partir de dos posiciones presentadas.

### S1 y el contacto: fix2-r1

| Momento respecto al disparo | Offline: S1 (x; z), estado | Host: S1 (x; z), estado |
|---|---|---|
| `stage_wait ready` | t=23,47999073; (0; 28,11079), Patrol | t=12,421875; (0; 28,12009), Patrol |
| Disparo | (0; 27,36071), **Chase** | (0; 27,33916), **Patrol** |
| ≈+0,20 s | (−0,15556; 26,71885), Chase | (0; 26,83252), Patrol |
| ≈+0,28 s | (−0,25894; 26,43291), Chase | (0; 26,65481), Patrol |
| ≈+0,30 s | (−0,28464; 26,36182), **Neutralized** | (0; 26,62192), Patrol |

La altura inicial de S1 es 0,083334 en ambos. La separación longitudinal al disparar difiere solo ≈0,02155 m: fix2 sí eliminó el gran desfase de patrulla anterior. Pero no igualó la orientación.

Offline emite Patrol→Chase en tick 1190 (`seq=168789`) y `neutralized_cause=Impact`, `impactor=C3;impactor_logical=C2` en tick 1205 (`seq=170642`), 0,30 s después. Antes de frenarse, la caja llega a `(−0,27503; 0,52796; 25,55060)` con velocidad `(1,68293; 0,26352; 4,05339)` en tick 1204. Tras el contacto cambia bruscamente su velocidad. El evento confirma la causa; no se infiere del frenado.

En Host no hay Chase ni causa de neutralización para S1. La caja conserva velocidad `(1,55543; 0,34722; 3,74264)` entre ticks 1567–1568 (+0,296875/+0,3125 s). El frenado brusco aparece en tick 1569 (+0,328125 s), con C3 cerca de `(−0,23495; 0,52361; 25,64067)` y S1 en `(0; 0,08333; 26,55900)`. Esto es compatible con un contacto posterior y diferente contra el Centinela que sigue patrullando. Para 10 kg el umbral de momento 40 kg·m/s exige **4 m/s normales**. La componente longitudinal ya cayó de 4,053 a 3,743 m/s. No se presenta ese componente como una medición de la normal real: faltan normal, velocidad relativa del callback y Rigidbody.position del contacto para cuantificarlo exactamente.

Poses finales asentadas de C3:

| Rol | Posición | Rotación (x; y; z; w), aproximada |
|---|---|---|
| Offline | (−0,25370; 0,50000; 25,47388) | (0; −0,028906; 0; 0,999582) |
| Host | (−0,25015; 0,50000; 25,13956) | (0; 0,022645; 0; 0,999744) |
| Cliente | (−0,25000; 0,50000; 25,13965) | (−0,001381; 0,022097; 0; 0,999755) |

La diferencia Offline/Host de ≈0,33432 m en Z rebasa legítimamente la tolerancia de 0,1 m. Host/Cliente coinciden dentro de la cuantización. El proxy registra velocidad cero y `authority=False`: no demuestra que la caja autoritativa estuviese parada. El Accepted reenviado conserva `source_tick=1548` y llega en tick 1552; esa llegada no es otra aplicación del empuje.

### Qué observa la espera y qué percibe el Centinela

`EquivalenceWorld.Prepare:222` usa `agent.velocity.normalized` para la dirección de la espera. Por eso `ready` registra `(0; 0; −1)` aunque el Transform esté girado. La ventana confirma movimiento/posición/estado, no percepción ni neutralización.

En el disparo del host, `sentinel_pose seq=58745` contiene `q=(0; 0,8838686943; 0; 0,4677352011)`. El frente derivado es `(0,826833; 0; −0,562448)`. El operador está al suroeste, con dirección horizontal normalizada ≈`(−0,3267; 0; −0,9451)`. Su producto escalar es **0,26144**, ángulo **74,844°**: queda fuera de los 55° de semicono del FOV de 110°. La distancia ≈4,59 m también excede ProximityRadius=2,5 m. `SentinelSensor` rechaza ese objetivo **antes de consultar los rayos de oclusión**.

Offline tiene orientación casi sur (`seq=168796`, q≈(0; 0,99999946; 0; −0,00105039)); el operador cae dentro del cono y se observa Chase. Por tanto, las alturas heredadas de los rayos no son necesarias para explicar el rechazo del host en esta muestra. Pueden seguir produciendo diferencias en otros encuentros y no se cambian. Tampoco se cambia la cápsula del operador.

Hallazgo de severidad **alta** en la base: `SentinelController.cs:242` leía `Quaternion rotation = transform.rotation` al restaurar la pose de navegación; `SentinelController.cs:113` usaba después ese frente para percepción. `NetSentinel.cs:54` activa esta composición con presentación externa. La lectura de IL del Fusion.Runtime.dll instalado confirma que NetworkTransform.Render escribe el Transform del host cinemático; su opción DisableSharedModeInterpolation no desactiva ese caso Host. No se modifica el SDK ni se desactiva su sincronización.

### Contraste con T1-tp-r2

El mismo empuje inicial aparece sobre C3: Offline tick 617/t=12,31999514 y Host tick 1443/t=12,328125, con las mismas velocidades de la tabla. Offline neutraliza en tick 631, +0,28 s. Sin embargo, **esa corrida todavía no contiene stage_wait**: al disparar, S1 está en z=27,31079 Offline y **z=30,96491 Host**, ambos en Chase. El host llegó tarde al contacto; su caja terminó en (0,18097; 0,5; 26,17354), replicado al cliente ≈(0,18066; 0,5; 26,17383), sin neutralización.

Comparte el síntoma final, pero no se le atribuye retrospectivamente el rechazo de FOV de fix2-r1: allí había un desfase de fase de patrulla, tratado por fix2. Su cliente carece de ability_result autoritativo reenviado, por lo que no se inventa un tick de disparo a partir de su velocidad cero. La nueva evidencia fix2 permite aislar el defecto de orientación que la espera no solucionó.

## Cambio implementado y límites

`SentinelController` mantiene `_navigationRotation` cuando la presentación es externa, desactiva solamente el escritor nativo de giro de ese agente y avanza su rumbo una vez por paso con `SentinelNavigationRotation.Advance`. Usa la **desiredVelocity** del agente, incluida su evitación, y su **angularSpeed existente**; no introduce otra velocidad de giro. Restaura posición y rotación antes de percibir. La cesión a PhysX restaura sin consumir otro paso; tras recuperar navegación se conserva la rotación recuperada del cuerpo. En manipulación/neutralización sigue mandando PhysX; los proxies siguen sin simular IA.

La composición Offline conserva el giro nativo del agente. El adaptador de red gira en el plano horizontal con un límite de angularSpeed × deltaTime y no depende del número de renders. No se promete que su curva numérica sea idéntica al giro interno de NavMesh: hay que observar esquinas, frenadas y adquisición/pérdida de objetivos en Unity. Se conserva el FOV, proximidad, velocidades 2,5/3,8, retraso de detección, patrulla, contacto y balance; no se apunta instantáneamente al jugador ni se usa la dirección de desplazamiento como sustituto del FOV.

Archivos de producción: `Assets/01_Scripts/AI/SentinelController.cs` y nuevo `SentinelNavigationRotation.cs`. Pruebas: nuevo `Assets/Tests/EditMode/SentinelNavigationRotationTests.cs` (5 casos: reproducción del FOV, giro limitado en ambos pasos, parada y cesión sin doble avance), y `Assets/Tests/PlayMode/SentinelNavigationSpawnTests.cs` (nuevo caso de sobrescritura de presentación/cesión/recuperación, y comprobación de updateRotation en apariciones existentes). Este documento completa la entrega.

**Mision_Laboratorio:** no cambian escena, NavMesh, prefabs ni assets. Su `_sentinelPrefab` usa el mismo GUID de `Centinela_Red` (`38d2a07d9533e4849a742d2d1a257d7f`) y el mismo InitializeNavigation externo: el conflicto de escritores también existe estructuralmente allí. Por eso la corrección del adaptador se aplica a su host, como permite la excepción (b) del encargo. No se afirma haber reproducido este impacto en el laboratorio. Offline del laboratorio conserva su camino actual; su regresión 2P es obligatoria antes de integrar.

## Verificación realizada y aceptación pendiente

- Compilación C# externa contra Unity 6000.5.6f1/Fusion instalados: nueve assemblies de juego, EditMode completo y PlayMode completo, **sin errores**. Solo avisos de campos serializados/APIs obsoletas. No es una build Unity ni ejecuta el weaver.
- `git diff --check`: sin errores. Sin commit, escenas, assets, metas, paquetes, ajustes ni registros de avance modificados.
- Evidencia temporal local, ignorada por Git: `Temp/F5-fix3-check/compile.log`, `compile-playmode.log`, `ImpactSamples.cs`, `samples-authority.log` y archivos de respuesta del compilador. El extractor auxiliar solo resume las filas de telemetría seleccionadas; el comparador y los CSV originales permanecen intactos.
- **No se ejecutaron EditMode/PlayMode, PhysX ni partidas de la corrección**, por la prohibición de operar Unity. Las pruebas están escritas y compiladas; no se presentan como aprobadas.

Claude debe importar los dos `.cs` nuevos y conservar sus `.meta`; no hay nuevos componentes ni referencias que conectar en escenas. Ejecutar EditMode y PlayMode completos y conservar XML. Reconstruir ambos procesos con el mismo paquete y manifiesto de hashes de assemblies, sin sobrescribir las evidencias anteriores.

Repetir T1 tres veces Offline/Host/Cliente y con el cliente como operador. Verificar giro simulado al volver al sur, transición de S1, Accepted de C3/C2 lógico, neutralized_cause=Impact con identidad/tick de origen y poses asentadas dentro de las tolerancias existentes. Confirmar normal/velocidad relativa del callback si persiste una divergencia: los CSV actuales no las incluyen. No ampliar tolerancias ni marcar una victoria como sustituto de la neutralización.

Repetir T2/T3/T5/T12a, entrada tardía y reinicio/cesión-recuperación del Centinela; observar detección en esquinas y frenadas. Regresión obligatoria del laboratorio 1P/2P y N1 **sin argumentos QA**, incluyendo movimiento, captura y neutralización ambiental. La temporización del operador cliente y los dos relojes del arnés siguen siendo un riesgo conocido; los recorridos preparados no certifican el recorrido continuo ni dos laptops.

Si después de corregir el giro queda una divergencia atribuible exclusivamente a D-041.5, conservarla y presentar una decisión separada. Opciones para Claude: diseñar en N1 una ventana de impacto robusta en ambos modos sin depender del inicio de Chase (primero medir, sin rebajar umbrales); o proponer al usuario la unificación concreta de la diferencia heredada, con su regresión del MVP. Este cambio no autoriza ninguna de esas decisiones de diseño ni cambia N1 en el Editor.
