# F5-fix9k — C3 despejada y evasión observada de S2

Base de código: `13414f8` (fix9j, commit por Claude). Rama: `codex/F5-fix9-continuo`.
Base de integración indicada: `claude/F5-N1`, `3b339c7cb34fdfc06bccb41e364dca76d9fe0ebf`.
La escena N1 y los datos de empuje, movimiento e IA del worktree coinciden con esa base.
**En revisión — No verificado en Unity. Sin commit.** Los informes anteriores se conservan como histórico.

## Causa y criterio corregido

El arnés añadía a T1 una condición que el diseño no contiene: neutralizar S2 por `Impact` de C3. De ella dependían el segundo empuje, el monitor de impacto y los prerrequisitos de `rodeo_Z3`/B. El diseño aprobado dice **«C1/C3 despejadas, C2 neutraliza por Impact, cero usos de gravedad, victoria»**; O3 dice **«Empujar C3 al ensanche, acercarse a B y mantener E»**.

Evidencia anterior, leída sin modificar: `QA_Salida/N1/fix9f-tp/T1/equiv_n1_Offline.csv`. Solo aparece `neutralized_cause/S1/Impact` en 1209, con `impactor_logical=C2`. C3 recibe Push aceptado en 1747; B se confirma en 2041; victoria en 3041. No hay causa de neutralización de S2. El diagnóstico PhysX de fix9j indicado en la delegación añade que el tiro norte pierde velocidad y se detiene alrededor de z=45,5, antes de la superficie de S2 (46,55); el segundo rayo puede quedar tapado por `Z3_Paso_B`. No se ha vuelto a ejecutar ese diagnóstico aquí.

## Cambio limitado al arnés continuo

- **Un Push de C3**, al centro y por el circuito normal de habilidades. Se retiran la fase de preparación, el segundo pulso y su predicción de contacto. C3 no espera una fase de tiro contra S2.
- El resultado de C3 exige **aceptación autoritativa y despeje observado del volumen completo**: `box.min.z > 44,8`, extremo norte de los muros del paso. La caja debe quedar en el ensanche antes del pedestal B, dentro del nivel y sin caer bajo el suelo; una neutralización de S2 no acredita el despeje. Se registra `route_clearance/C3` con min/max de la caja. Sin despeje en 1,5 s más la gracia de transporte, falla `despeje_fallido:C3`.
- Tras despejar, el operador camina por el **rodeo este**, evitando caminar contra la caja detenida en el ensanche. Desde `(0;0;41)` pasa por `(8,25;0;41)` y espera en `(8,25;0;43)`, al sur de la línea de patrulla z=47. No se recoloca ningún cuerpo.
- **Espera antes de cruzar**, con `route_wait`, fase `cruce_S2`, pose/dirección/estado observados, tiempo y tick. Solo sale con S2 en Patrol, en la fila norte z=51,2..51,8, x=5..5,5 y avanzando al oeste. Si llega tarde espera la siguiente vuelta, con límite de 21 s. Estas coordenadas son una ventana del guion QA, no cambios de detección, captura o movimiento del juego. No se introduce un retardo de snapshot fijo en producción.
- El cruce sube por x=8,25 hasta z=52,8, pasa a x=0 y se acerca a B por el norte, z=50,8. Evita el pedestal y las paredes del nicho de salida, que empiezan en z=53,5. B dura **2 s de E tras la llegada** solo en continuo; la espera de hasta 21 s se realiza antes de caminar, no inmóvil delante de B con S2 activo. Después camina a la salida habitual.
- Si S2 entra en **Chase o Search**, falla `detectado_en_ruta:S2:<etapa>`. El derribo conserva `derribado_en_ruta:<etapa>`, también por el relé del cliente. Se conserva el primer fallo y se invalida entrada cacheada; no hay recuperación, neutralización ni victoria forzada.
- Se conserva **fix9i**: gracia de transporte de **250 ms**, reinicio del reloj por la primera aceptación válida del último tiro y rechazo de aceptaciones antiguas/duplicadas. C2/S1 conserva su monitor de Impact con causa/caja correctas en el cliente. El botón mantenido 0,25 s sigue siendo un único flanco normal de Fusion.

S1/C2, A y victoria siguen usando los sistemas existentes. El catálogo de planes de `-Teleport`, sus pulsos, duraciones y colocaciones no cambia. No se modifican reglas, umbrales del juego, escenas, prefabs, assets, metadatos, comparador, registros de avance ni builds.

## Pruebas sustituidas y cobertura nueva

Se **retiran** los replays C3 que exigían preparación, segundo empuje o Impact de S2, tanto puros como los dos métodos de escena `C3TwoNormalPushesReachImpactMomentumWithSerializedFloorAndMovingCapsule` y `C3CenteredPreparationReachesRealImpactInOfflineHostAndClient`. Su criterio desaparece por esta delegación; mantenerlos activos obligaría a resolver un encuentro que T1 no exige. Se conservan los replays congelados de C2/S1, el apuntado y las pruebas de entrada Fusion. El rebote congelado usado en la regresión de fix9i se conserva como estímulo del monitor de Impact C2/S1, expresamente identificado como tal: no se presenta como una captura de S1.

Pruebas puras nuevas:

- Un solo Push de C3 a 50/64 Hz, cero gravedad y B con E; el plan Teleport sigue con B de 21 s.
- Despeje por AABB completo y aceptación válida, sin acreditar S2 Impact; aceptación vieja/duplicada, gracia del cliente, timeout y derribo incluso después del despeje.
- Cruce por pose observada: esperar si S2 está cerca, parado, regresando o en la fila sur aunque esté lejos; rechazo de datos inválidos y Chase/Search; espera separada del reloj de llegada y aborto sin reactivar entrada.
- Recorrido expuesto completo desde la espera hasta B, 2,25 s de asentamiento/E y salida, con patrulla rectangular de referencia independiente, velocidad/aceleración actuales del operador y percepción de referencia. Recorre la banda de salida x=5..5,5 en los tres casos **Offline 0,02**, **Host 1/64** y **Cliente 1/64 + 0,103 s de observación y consumo**. Comprueba proximidad y exposición acumulada. Es una comprobación cinemática de referencia: no simula NavMesh, oclusión ni paquetes reales.

Prueba EditMode nueva **`C3OneNormalPushClearsSerializedDoorwayWithPhysX`**, tres casos: `(0,02;0)`, `(1/64;0)` y `(1/64;0,103)`. Carga la escena, deja C3 en su pose natural, usa `AbilityService`/raycast/Push de producción con suelo, fricción, masa y colliders serializados y simula PhysX. En cliente retrasa consumo, snapshots y aceptación; solo la autoridad aplica el impulso. Exige un único tiro, despeje de todo el volumen, persistencia al asentarse y barrido de las dos cápsulas por el rodeo/B, incluida la compuerta todavía cerrada. No exige contacto con S2 ni calcula un Impact sintético.

## Evidencia ejecutada fuera del Editor

- **121/121 casos gestionados correctos**: recorrido, secuencia, mensajes y replay de Impact; se excluye únicamente el caso de barrido que necesita `Bounds` nativo, igual que en el arnés anterior.
- **2/2 replays de entrada Fusion correctos**: `NetworkButtons` y adaptador real, incluidos el hueco de entrada del cliente y la invalidación de caché.
- **1.516 comprobaciones geométricas** del YAML para LOS, barridos y segmentos de ruta con radios conservadores 0,43/0,58 m: cero bloqueos. Incluye la compuerta cerrada durante B; solo se excluye al atravesar la salida tras activarla. Es análisis estático, no una corrida de juego.
- `git diff --check`: sin errores.
- Compilación externa Contracts/Fusion/QA y clases de pruebas con referencias existentes de Unity 6000.5.6f1: sin errores. No reemplaza importación, weaving ni compilación en Unity; aparecen advertencias externas de campos serializados de Fusion no asignados por C#.

Arnés temporal y registros: `Temp/F5-fix9k-verify/` (ignorado). No se ha abierto Unity, ejecutado PhysX ni generado una build en esta tarea.

## Pendiente para Claude/QA

Ejecutar EditMode, en particular los tres casos PhysX anteriores; compilar y repetir T1 continuo Offline, Host operador y Cliente operador **sin `-Teleport`**, guardando CSV nuevos. Exigir Push aceptado C1/C2/C3, S1 por `Impact` con `impactor_logical=C2`, `route_clearance/C3`, espera/cruce observados, A+B, victoria y cero usos de gravedad. No exigir neutralización de S2. Cualquier detección de S2, derribo, rechazo o timeout es un fallo real y debe conservarse en el informe.

La ventana comprobada matemáticamente no certifica la navegación real: curvas/aceleración de S2, oclusión, sincronización y frenado del motor deben verificarse con esas corridas. Si falla, conservar pose, estado, etapa y causa; no ampliar umbrales del juego ni ocultar el aborto. Ejecutar también la regresión anterior de Teleport para demostrar continuidad del modo existente.

Archivos modificados: `Contracts/EquivalenceContinuousRoute.cs`, `Contracts/EquivalenceContinuousOutcome.cs`, `Contracts/EquivalenceSequence.cs`, `QA/EquivalenceWorld.cs`, `QA/EquivalenceRunner.cs` (bajo `Assets/01_Scripts/`); `EquivalenceContinuousRouteTests.cs`, `EquivalenceImpactReplayTests.cs`, `EquivalenceRouteSceneTests.cs` (bajo `Assets/Tests/EditMode/`); este análisis. **Sin scripts/componentes nuevos ni conexiones que realizar en el Editor.**

Referencias API consultadas para las pruebas: [Physics.Simulate, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/physics/simulate) y [Physics.CapsuleCastAll, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/physics/capsulecastall). Guías leídas: `using-unity/SKILL.md` y `references/fix-3d-physics-collisions/fix-3d-physics-collisions.md`.

---

## Histórico anterior a fix9k

# F5-fix9c — T1 continuo: cruce del carril observado

Base: `89f214d151db028d453aee808cc969398e334797`, rama `codex/F5-fix9-continuo`. Fix9b probado por Claude en Unity (1287/1287 EditMode, build `Builds/F5-fix9b`, según delegación). **Este diff: En revisión — No verificado en Unity.** Sin commit.

## Causa comprobada

Se leyeron los CSV de `D:/RV/Fracture/QA_Salida/N1/fix9b-T1-cont-r1/` y `fix9b-T1-cont-cli-r1/`. Offline: salida autorizada en 1435; espera de tiro en 1615 desde `(-1,0883; 0,05; 22,8973)`; Chase en 1708 desde `(0; 0,0833; 31,0107)` y aborto por derribo en 1810. La caja C3 de catálogo, lógica C2, permanece en `(-1; 0,5; 24)`. Host y Cliente operador presentan la misma persecución por x=0. La corrección del proxy y el aborto de fix9b funcionan; no resuelven la geometría del tiro.

Fix9b extrapolaba el rodeo oeste de una corrida anterior: apuntaba a la cara oeste y esperaba una intercepción que ya no sucede con S1 bajando por x=0. No se emite el disparo. Un lanzamiento recto por x≈−1 tampoco alcanza ese carril: separación 1 m frente a 0,95 m de radio combinado. La prueba anterior que hacía a S1 perseguir diagonalmente hacia el operador no cubría el carril realmente observado.

## Corrección limitada al arnés continuo

- Aproximación a pie desde `(-9,75; 0; 19)` por `(-1,7; 0; 19)` hasta `(-1,7; 0; 22,7)`. La retirada vuelve por esa misma esquina. Se elimina el último desplazamiento hacia x≈−1,05. No se mueve la caja.
- Puntería al **centro** de la caja desde la cámara real. `ManipulableBody.ApplyPush` usa `PushRules.ImpulseDirection(manipulation.Query.Direction)`: el impulso sigue la mirada; D-023 elimina la componente descendente y renormaliza. Con ambos ojos (1,65/1,68 m), resulta dirección horizontal aproximada `(0,4741; 0; 0,8805)`. La línea central cruza x=0 en **z≈25,86**.
- Velocidad inicial de datos: `min(Impulse / masa, MaxSpeed) = min(80 / 10, 12) = 8 m/s`. Se conserva el horizonte corto de 0,25 s, el retardo de 0,3 s y la comprobación a velocidad inicial y mitad. En C2 se exige separación de centros **≤0,65 m**, es decir, **0,30 m dentro del corredor de 0,95 m**. No se amplía ninguna tolerancia ni se cambia la condición de C3/S2.
- El barrido conserva colliders estáticos, otras cajas, alcance y visibilidad de proxies sin física. La habilidad y su raycast siguen ejecutándose por el circuito normal y la autoridad habitual.
- Antes del tiro, también durante la aproximación, se predice el acercamiento al alcance real de captura (dato 1,2 m) durante el retardo y dos pasos de consumo. Si ya no hay tiempo, se aborta con `impacto_no_disponible:C2_impacto`; se anula la entrada incluso si estaba cacheada en ese tick. Tras enviar el tiro sigue vigente el monitor de resultado de fix9b.

## Pruebas y evidencia de este diff

**Ejecutado sin Editor:**

- Compilación externa Roslyn de Contracts, QA y las cuatro clases de pruebas utilizadas por el arnés local, con referencias existentes de Unity 6000.5.6f1: sin errores; advertencias de búsquedas obsoletas ya utilizadas en estos archivos. No sustituye importación, compilación ni weaving en Unity.
- **95/95 comprobaciones puras correctas**, con Mono: `EquivalenceContinuousRouteTests` salvo su prueba de `Bounds` nativo, `EquivalenceSequenceTests` y `QaObservationMessageTests`. Incluyen carril x=0 a 3,8 m/s, persecución diagonal, reloj real y flanco único a 50/64 Hz, errores de llegada dentro del disco original de 8 cm y aborto antes de captura.
- Reproducción matemática sobre los snapshots de fix9b, usando la pose y dirección propuestas y velocidad de 3,8 m/s derivada de la orientación: candidatos Offline **1764–1769** (6), Host **3023–3029** (7), Cliente operador **3009–3015** (7). Primeros centros proyectados aproximadamente `(-0,366; 0,5; 25,177)`, `(-0,379; 0,5; 25,153)` y `(-0,368; 0,5; 25,174)`. Estos son candidatos de predicción, antes del retardo normal. **No son corridas nuevas**: cambiar la pose del operador puede cambiar la navegación de S1.

**Pruebas EditMode entregadas, compiladas pero pendientes de ejecutar por Claude:**

- La escena serializada aporta caja sin recolocar, masa, tamaño, radio de S1, ChaseSpeed y AbilityData. La prueba de intercepción usa S1 en x=0, z=26,7 y 3,8 m/s; comprueba margen de 0,30 m a velocidades de caja 4/5/6/7/8 m/s y retardos de 0,30/0,32 s. Comprueba el barrido de volumen completo sin estáticos, visibilidad con ambos ojos, cliente proxy y acceso con ambas cápsulas. El muro al sur sigue siendo control negativo.
- Dos casos adicionales, a 50/64 Hz, aplican el **Push de producción** mediante `AbilityService` a la caja serializada y simulan su movimiento con suelo y fricción en PhysX. Buscan el corredor con margen dentro de 0,25 s y exigen momento proyectado suficiente según `SentinelData.ImpactMinMomentum`. S1 se representa solo mediante su posición prevista para esta medición; no se altera su IA. Esta prueba detecta si la ventana cinemática resulta insuficiente al incluir la pérdida de velocidad. No demuestra por sí sola una neutralización real ni reemplaza la corrida continua.

Arneses y respuestas de compilación: `Temp/F5-fix9c-verify/` (ignorado). No se ha ejecutado Unity, ninguna build ni una partida nueva.

## Fiabilidad del encuentro y propuesta concreta

Existe una ventana **cinemática** con movimiento y puntería normales; ya no depende de que S1 rodee la caja por el oeste. La ventana calculada con margen es estrecha: aproximadamente **0,10 s** de snapshots elegibles por rol. No permite certificar todavía una ventana fiable para una persona. El contacto requiere llegar antes de perder momento sobre el suelo; el tiro diagonal y los cambios de rumbo de la persecución mantienen este encuentro como **marginal para diseño**, incluso si el arnés consigue un éxito.

Si la prueba física no mantiene el momento o las corridas reales no reproducen una ventana estable, la propuesta concreta para Claude es mover **solo la caja C3 de catálogo 0,75 m hacia el carril de S1**, de `(-1; 0,5; 24)` a **`(-0,25; 0,5; 24)`**, sin cambiar tamaño, impulso, masa ni umbrales. Un tiro al norte quedaría a 0,25 m del carril, dejando 0,70 m de solape geométrico nominal, superior al margen pedido de 0,30 m. Revisar en Editor la pose de tiro y la ruta cooperativa con la caja desplazada y repetir ambas soluciones, empuje y gravedad. **Es una propuesta, no un cambio aplicado ni una garantía física.**

## Entrega a Claude

Archivos modificados: `Assets/01_Scripts/Contracts/EquivalenceContinuousRoute.cs`, `Assets/01_Scripts/QA/EquivalenceWorld.cs`, `Assets/Tests/EditMode/EquivalenceContinuousRouteTests.cs`, `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs` y este análisis. No hay scripts nuevos, GUID nuevos ni componentes que conectar.

Ejecutar EditMode, en particular `ContinuousS1ObservedChaseInterceptSweepsSerializedStaticsAndSeesProxyBox` y `SerializedCrateNormalPushReachesObservedChaseBeforeLosingImpactMomentum`. Después repetir T1 continuo Offline, Host y Cliente operador; exigir disparo aceptado de C3 de catálogo, `neutralized_cause=Impact` de S1, ningún derribo y victoria. Forzar ausencia de ventana para observar `impacto_no_disponible` antes de captura. Si falla momento/estabilidad, registrar encuentro marginal y valorar la propuesta anterior. No se han tocado escenas, assets, `.meta`, balance, `-Teleport`, tolerancias del comparador ni `Builds/`.

---

## Histórico: F5-fix9b — T1 continuo: lanzamiento, cliente y abortos

Base: `e52f871`, rama `codex/F5-fix9-continuo`. Estado: **En revisión — No verificado en Unity**. Sin cambios de escena, balance, tolerancias del comparador, `-Teleport` ni `Builds/`. Sin commit.

## Evidencia y causa

Se leyeron los CSV de `D:/RV/Fracture/QA_Salida/N1/fix9-T1-cont-r1/` (Offline y Host) y `fix9-T1-cont-cli-r1/` (Cliente operador y Host observador), además de la escena serializada y los scripts/datos de impacto.

En Offline, el tiro de la caja de catálogo C3, lógica C2, sale en 1723 con velocidad `(0,987; 0; 7,939)` y S1 en `(-0,307; 0,083; 29,984)`. En 1733 la caja ya ha caído a unos **4,23 m/s** hacia el norte; en 1750 está en `(-0,837; 0,617; 26,394)` con unos **3,44 m/s** en Z. S1 está entonces en `(-0,649; 0,083; 27,963)`. En 1755–1756 la caja rebota mientras S1 sigue acercándose. No se registra neutralización.

La hipótesis de un muro delante no coincide con el YAML: `Muro_Cobertura` ocupa X `[-1; 5]`, Y `[0,05; 2,55]`, Z `[21,7; 22,3]`; está **al sur de la caja**, cuyo centro inicial es `(-1; 0,5; 24)`. El pedestal A está en `(-6; 0,55; 35,5)`. No aparece un sólido estático que explique un muro frontal en Z≈26,5. Las poses y el vuelco apuntan a pérdida de velocidad sobre el suelo y contacto con S1. Es una inferencia de las poses, no una captura de contactos de PhysX. El umbral vigente exige masa × velocidad normal ≥40; una caja de 10 kg necesita al menos 4 m/s normales. Aceptar una intercepción cinemática de hasta 1,25 s no garantizaba ese momento.

El Cliente añade dos problemas observables:

- `NetManipulableBody.Spawned` configura los proxies con `isKinematic=true` y `detectCollisions=false`. `ContinuousImpactReady` exigía que el raycast global encontrase físicamente la caja. Ese predicado no corresponde al mundo de presentación del cliente. La nueva prueba de escena reproduce expresamente esa configuración; queda pendiente ejecutarla en Unity.
- Al no haber disparo, la caja permanece quieta y S1 la rodea por el oeste. En el snapshot 3014 está aproximadamente en `(-1,358; 0,083; 26,912)`, con dirección de avance equivalente a `(-1,212; 0; -3,602)` m/s. Disparar tarde al centro desde el punto antiguo tampoco cubría ese rodeo. El derribo autoritativo llega en 3107, pero el arnés seguía esperando hasta el timeout 3790.

## Corrección del guion continuo

La aproximación nueva pasa por `(-1,75; 0; 19)` y `(-1,75; 0; 22,9)` hasta `(-1,05; 0; 22,9)`. Rodea el extremo oeste del muro antes de girar. La retirada deshace esa esquina antes de volver al corredor oeste. El operador llega caminando con su motor habitual.

La puntería de C2 se desplaza dentro de la cara oeste de la caja, a X≈−1,4, sin moverla. El empuje sale aproximadamente en dirección horizontal `(-0,303; 0; 0,953)`, hacia el rodeo de S1. La espera conserva `Chase` y el retardo original de 0,3 s, pero exige intercepción cercana: como máximo 0,25 s en las dos estimaciones de velocidad. Se elimina la separación mínima artificial de 2 m respecto a la caja para admitir este punto cercano, exterior a su collider; se conserva la separación mínima a S1. No cambia ningún parámetro de habilidades, IA ni aceptación del comparador.

La geometría compartida lee el OBB de las cajas desde tamaño, centro y Transform, incluso con detección física desactivada. Comprueba alcance, otras cajas proxy y oclusores físicos. Después barre el volumen de la caja hasta la intercepción contra AABB conservadoras de todos los colliders estáticos activos. Reconoce el suelo de apoyo también con el pequeño giro cuantizado de los proxies. El host sigue resolviendo el disparo mediante la habilidad y el raycast de producción; no se habilita física del cliente.

Un monitor independiente del reloj de navegación aborta por `derribado_en_ruta:<etapa>` o `impacto_fallido:<etapa>[:rechazo]`. Detecta rechazo autoritativo, ausencia de movimiento a los 0,5 s, retroceso sostenido 0,08 s y ausencia de neutralización a los 1,5 s. El margen de retroceso permite publicar la neutralización posterior al contacto. El derribo y los rechazos del cliente se reciben también por el relé existente. El primer motivo se conserva y se invalida cualquier entrada activa cacheada del mismo tick.

## Verificación y límites

- Compilación externa con Roslyn, referencias de Unity 6000.5.6f1 y assemblies existentes: Contracts, QA y las dos clases de pruebas. No sustituye compilación/importación/weaving de Unity. Las advertencias observadas son de APIs de búsqueda obsoletas.
- **18 comprobaciones puras ejecutadas, 18 correctas**, mediante Mono sin Editor ni PhysX: relojes, llegada, flancos, ruta a 50/64 Hz, ventana corta, snapshot del rodeo oeste, fallo y supresión de entrada incluso en el mismo tick. No se ejecutó aquí la prueba que necesita `Bounds` nativo.
- Regresión ampliada final: **89/89 comprobaciones puras correctas** de `EquivalenceContinuousRouteTests` (salvo el caso de barrido que requiere motor nativo), `EquivalenceSequenceTests` y `QaObservationMessageTests`. Incluye determinismo y flancos de los planes anteriores. No equivale a repetir las diez corridas `-Teleport` en build.
- Reproducción matemática de las poses registradas, usando caja inicial, punto de tiro y puntería nuevos: aparecen candidatos en Offline 1763, Host 3021 y Cliente 3014; centros de intercepción aproximadamente `(-1,386; 0,5; 25,214)`, `(-1,384; 0,5; 25,206)` y `(-1,408; 0,5; 25,282)`. Es un cálculo sobre datos anteriores; cambiar el punto del operador puede cambiar la trayectoria de la IA. **No es una ejecución nueva ni demuestra neutralización.**
- Pruebas EditMode añadidas: barrido caja→intercepción sobre la escena serializada, control negativo contra el muro real, acceso con ambas cápsulas y cajas inmóviles, observación de proxy sin física y rechazo de muros/otra caja/fuera de alcance. Pendientes de ejecución por Claude.

## Fiabilidad para el jugador y propuesta

El fallo probado corresponde a un tiro largo que pierde momento; no demuestra que N1 sea imposible. La corrección propone una solución con movimiento y disparo normales, pero todavía no certifica su fiabilidad para una persona. La aproximación entre esquina y caja y la espera de la persecución son estrechas; un éxito aislado del arnés no cerraría esa cuestión de diseño.

Si la repetición real sigue fallando o exige puntería/tiempo poco legibles, proponer a Claude separar la caja del muro, acercarla al tramo de patrulla y abrir una posición de lanzamiento con holgura para la cápsula cooperativa. Debe quedar un corredor corto y visible para que la caja golpee antes de volcar, sin depender de que S1 cambie de lado al tallar el NavMesh. Conservar gravedad como alternativa. Esta propuesta requiere diseño/revisión y prueba humana; **no se ha modificado la escena ni el balance**.

Claude debe importar los dos scripts nuevos de Contracts y versionar sus `.meta`, ejecutar EditMode y repetir T1 continuo en Offline, Host y Cliente operador, confirmando `neutralized_cause=Impact` y victoria. Añadir pruebas negativas de derribo, rechazo y tiro fallido para observar el aborto inmediato; repetir la regresión de los diez guiones con `-Teleport`. No hay componentes que conectar en escenas o prefabs.

Archivos de fix9b: nuevos `Contracts/EquivalenceShotGeometry.cs` y `Contracts/EquivalenceContinuousOutcome.cs`; modificados `Contracts/EquivalenceContinuousRoute.cs`, `Contracts/EquivalenceSequence.cs`, `QA/EquivalenceWorld.cs`, `QA/EquivalenceRunner.cs` (todos bajo `Assets/01_Scripts/`), `Assets/Tests/EditMode/EquivalenceContinuousRouteTests.cs`, `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs` y este documento. Los arneses temporales de comprobación quedan en `Temp/F5-fix9b-verify/`, ignorado por Git. `git diff --check` sin errores.

Referencias de API consultadas: [Bounds.IntersectRay (6000.5)](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/bounds/intersectray), [Rigidbody.detectCollisions (6000.5)](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/rigidbody/detectcollisions), [Collider.Raycast (6000.5)](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/collider/raycast).

---

## Histórico conservado: informe de fix9 anterior a la prueba en Unity

Las comprobaciones y pendientes siguientes pertenecen a fix9 y a su base anterior. El informe vigente de fix9b está arriba.

# F5-fix9: T1 continuo de N1

Estado: **En revisión — No verificado en Unity**. Base: `22e9129c0af9c1f10559efc0fc172e4e7e9ccb45`, rama `codex/F5-fix9-continuo`. No se ejecutó el Editor, una build ni una partida nueva. No hay commit.

## Evidencia leída

`D:/RV/Fracture/QA_Salida/N1/fix7-T1-cont-r1/`: CSV de Offline, Host y Cliente, `comparacion.csv`, `errores.csv`, logs; resumen hermano `fix7-T1-cont-r1.txt`. Es evidencia de **fix7**, anterior a fix8 y a este cambio. Sus tres logs registran cero errores/abortos; el comparador registra 41 PASA, 15 FALLA, 4 CONOCIDA y 36 SIN EVIDENCIA.

Se filtraron eventos sin `input_*`, `qa_clock` ni `frame`; para pies se leyó el CSV en streaming con `tools/EquivCsv.cs`. No se modificó esa evidencia. En esta corrida el Host opera T1 y el Cliente observa: todavía no prueba al Cliente como operador.

## Causas

1. **El impacto usaba una condición imposible sin preparación.** `C2_impacto` exigía `ImpactGeometry`: caja en `(-1,8; 0,5; 26,75)`, operador en `(-6; 0; 26,75)`, tiro lateral y S1 de regreso por x=0. Solo la rama `teleport` coloca la caja allí. En el continuo la caja sigue en `(-1; 0,5; 24)` y `geometry_ready=0` durante los 16 s. Al bloquear la etapa también se suprimía el movimiento, antes de alcanzar el punto de tiro. Al agotar la ventana se seguía con la siguiente etapa.
2. **Los destinos eran poses de microcaso, no una ruta por puertas.** El avance recto hacia B atraviesa paredes; de A a CP1 se intenta subir diagonalmente un bloque de 1 m. No se resolvían ni llegada ni esquinas. La etapa termina por reloj aunque el operador siga lejos. El salto de CP1 ocurre a los 0,4 s, todavía lejos del frente del bloque, y no garantiza llegar a su altura al cruzarlo.
3. **El paso Z1→Z2 se buscaba en su borde.** `Z1Z2_A` termina en x=-11 y `Z1Z2_B` empieza en x=-8,5; el hueco tiene 2,5 m. El destino antiguo x=-8,5 coincide con la pared. La mayor cápsula de red agrava ese recorrido marginal: al comenzar el impacto, Host está en z=17,120 frente a Offline z=22,072. Esto no demuestra por sí solo un hueco impasable para red.
4. **C3 se dispara antes de llegar a la pose que despeja el muro.** El tiro produce `Blocked / entity:0`. El operador sigue al sur de `Refugio_CP1`, cerca de z=38,4–38,6, en lugar de sobre el bloque a y=1. La caja lógica C3 está en `(0; 0,5; 44,5)`.

Identidades: el guion llama **C2** a `Caja_03`, **catálogo C3**, la caja destinada a golpear S1. La caja lógica **C3** es `Caja_01`, **catálogo C1**, situada en la puerta de Z3. Los eventos conservan catálogo y `logical_target`/`impactor_logical`; no se renombra la escena.

## Guion continuo nuevo

Solo se selecciona para **T1 sin `-Teleport`**. Los diez planes anteriores y sus duraciones nominales siguen disponibles para `-Teleport`; T1 conserva 51 s nominales. Los demás guiones continuos quedan fuera de este arreglo.

| Tramo | Ruta o acción |
|---|---|
| C1 | Caminar a `(0;0;9)` y empujar normalmente. |
| Rodeo Z1 | `(-8,25;0;9)` → `(-8,25;0;15)` → `(-9,75;0;16)`: centrar ambas puertas. |
| Z2 | `(-9,75;0;19)`, detrás de Pantalla_Z2. Sus cuatro segundos nominales se pasan aquí, protegido. |
| Aproximación al impacto | Esperar hasta que S1 patrulle hacia el norte por x≈4, z=28..29. Rodear el extremo sur de la pantalla por `(-1,5;0;19)` → `(-1,5;0;20)`. |
| Impacto de Caja_03 en S1 | Apuntar a la caja real `(-1;0,5;24)`. Esperar una intercepción durante la persecución normal de S1; empujar la caja, nunca aplicar la habilidad directamente al Centinela. La línea de lanzamiento pasa al oeste de Muro_Cobertura. |
| Rodeo Z2 y A | Tras observar S1 neutralizado: volver por z=19 hacia x=-9,75, subir hasta z=34 y aproximarse a A desde `(-6;0;34)`. |
| CP1 | Rodear el pedestal de A por `(-7,5;0;34)` → `(-7,5;0;36,5)` → `(0;0;36,5)` → `(0;0;41)`. El volumen de checkpoint cruza el nivel; no hace falta subir al refugio. No se emite el salto antiguo. |
| C3 y S2 | Desde `(0;0;41)`, esperar el cruce de S2 por el sur, z≈47. Empujar la caja de la puerta hacia él y observar su neutralización antes de cruzar. Se usa una acción ambiental normal adicional para que la aproximación larga a B no dependa de una visita instantánea desde CP1. |
| B | `(0;0;46)` → `(-2;0;46)` → `(-2;0;50,8)` → `(0;0;50,8)`. Rodear pedestal y caja desplazada; apuntar a B y mantener E. |
| Salida | Exigir B activado y caminar hacia `(0;0;54,8)`. Si el trigger confirma victoria antes del destino exacto, aceptar esa llegada: el juego ya bloquea la entrada. |

Cada llegada exige todos sus waypoints, distancia horizontal ≤0,08 m, diferencia de altura ≤0,18 m y 0,25 s dentro de ese margen. La entrada reduce su magnitud al acercarse. Estos son umbrales de **conducción del guion**, no tolerancias del comparador.

Se pausa únicamente el reloj nominal del guion mientras se navega o espera, manteniendo el tiempo transcurrido y la simulación. Durante la navegación solo se permite movimiento; el apuntado al objetivo y los flancos de acción empiezan después de llegar. Cada etapa tiene un máximo de 12 s de navegación; la salida del refugio y el tiro de S1 conservan límites separados de 16 s; S2 tiene 21 s. Un timeout aborta con motivo concreto. No se continúan acciones después de fallar una llegada.

La intercepción usa pose, velocidad observada, tamaño y masa reales; comprueba dos velocidades de cruce y un raycast que debe encontrar primero la caja dentro del alcance normal. La aproximación espera que S1 se aleje; el tiro posterior admite su persecución natural y evita extrapolar un giro de patrulla. Esto es una guarda del guion, **no una garantía de PhysX**: fricción, NavMesh, detección, colisión y causa deben observarse en build.

El cliente operador calcula su propia entrada con sus snapshots. El Host consume esa entrada y registra sus resultados autoritativos; no ejecuta un segundo reloj de navegación del cliente. Los observadores reciben `route_wait`, `route_departure` y `route_window` del Host cuando este opera. El observador Quieto dispone del presupuesto máximo y puede cerrar ocho segundos después de observar victoria, conservando al menos la duración nominal declarada.

No se escriben poses, velocidades ni fuerzas en esta rama; no se recolocan cajas, no se alteran cápsulas, IA, cooldowns ni gravedad. Los impulsos pasan por la entrada y los servicios de juego existentes. `PrepareConsumedShot` mantiene su guarda `teleport`; el código de colocación anterior queda tras la bifurcación continua.

## `pose_pies`: no atribuir el fallo completo a D-041.5

Últimas poses reales del operador en la evidencia fix7:

| Observación | X | Y de pies | Z |
|---|---:|---:|---:|
| Offline local | -8,647983 | 0,050000 | 38,636002 |
| Host local | -9,060401 | 0,080000 | 38,438614 |
| Cliente, réplica del Host | -9,060547 | 0,080078 | 38,438477 |

Offline→Host difiere ≈0,4124 m en X y ≈0,1974 m en Z. Ambos superan 0,1 m. La diferencia de Y ≈0,03 m sí cabe en los 0,05 m ordinarios. Host→Cliente coincide dentro de los márgenes, como informa el comparador.

La diferencia heredada de cápsulas (Offline 1,8/0,35 frente a red 2/0,5) está reconocida por D-041.5 y afecta contactos, pero **no justifica clasificar este `pose_pies` como CONOCIDA**. El comparador limita la excepción conocida a Y; X/Z siguen fallando correctamente. Tampoco equivale altura del centro de avatar a altura real de pies: `Feet` calcula el extremo inferior del CharacterController. Se conserva fix8 y no se amplían tolerancias ni se cambia `tools/EquivCsv.cs` o `tools/Compare-Equiv.ps1`.

El comparador temporal existente normaliza las esperas antiguas `stage_wait`, no las nuevas llegadas ni la aproximación. Los tiempos reales de un recorrido que espera a la IA pueden seguir dando FALLA entre Offline y red. Este arreglo no declara equivalencia temporal ni cambia esa clasificación para ocultarla: hay que conservar y revisar los CSV de la nueva build junto con hitos, poses y causas.

## Geometría del nivel y propuesta para Claude

Lectura del YAML actual: `Pantalla_Z2` ocupa x=-7,3..-6,7 y z=20,5..33; `Muro_Cobertura`, x=-1..5 y z=21,7..22,3; `Refugio_CP1`, x=-12..-7, z=39..42, techo y=1. La pared de transición en z=38 ofrece el portal central x=-2..2; la puerta central de Z3 en z=44,5 mide 1,6 m entre x=-0,8 y 0,8. La nueva ruta usa pasos de 2,5 m, 4 m y 1,6 m para una cápsula de diámetro 1 m.

**No se ha confirmado un defecto de escena que impida completar N1 con la cápsula de red.** El barrido geométrico conservador del YAML no encuentra paredes en la ruta propuesta, pero no sustituye al controlador real. La plataforma CP1 es un obstáculo para la aproximación antigua, no un escalón de acceso obligatorio al checkpoint.

Propuesta, sin aplicar cambios: Claude debe ejecutar los barridos EditMode y el recorrido en ambos tamaños. Si se desea exigir acceso a la parte superior de `Refugio_CP1`, probar por separado un salto iniciado a distancia apropiada del borde; si ese acceso no es viable con ambas cápsulas y debe ser obligatorio, proponer escalones/rampa en escena. Si algún portal falla en la prueba real, registrar collider, punto de contacto y tamaño antes de proponer su ampliación. No unificar cápsulas ni parámetros de juego sin la decisión propia que exige D-041.5.

Referencia consultada: [Character Controller, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/manual/physics-section/physics-overview/character-control-section/class-character-controller). Se leyeron `using-unity/SKILL.md` y `references/fix-3d-physics-collisions/fix-3d-physics-collisions.md`; se respeta la prohibición del proyecto de abrir/operar el Editor.

## Validación realizada y pendiente

- **83/83 casos NUnit ejecutados fuera del Editor**, con .NET 10 y `UnityEngine.CoreModule.dll`/NUnit reales de Unity 6000.5.6f1. Incluye los casos existentes de secuencia y mensajes, 12 casos de lógica continua y los tres nuevos casos del relé. Prueba pausas encadenadas, timeout, llegada por altura/distancia, estabilidad, flanco único, presupuesto de navegación y barrido matemático de la caja antes de captura a 50 y 64 Hz. No se ejecutan MonoBehaviours, NavMesh ni PhysX.
- **1.144 comprobaciones de segmentos contra AABB del YAML: 0 bloqueos**, con radio conservador 0,43/0,58 m. Incluye transformaciones de padres; excluye cajas dinámicas y compuerta prevista abierta tras A+B. Es análisis estático, no evidencia de juego.
- **176/176 comprobaciones sintéticas** de `tools/Test-Compare-Equiv.ps1`; comparador sin modificaciones.
- Compilación C# externa de todos los contratos, arnés y pruebas de secuencia/recorrido: **0 errores** con referencias reales de Unity/Fusion y assemblies del proyecto. Hay avisos de APIs de búsqueda obsoletas ya usadas por el arnés. No es compilación del Editor, weaving ni build.
- `git diff --check` sin errores.

Los arneses temporales de esas comprobaciones están en `Temp/F5-fix9-verify/`, ignorado por Git; los tests entregables están en `Assets/Tests/EditMode/`.

**Pendiente de Claude/QA:** importar los dos `.cs` nuevos y versionar sus `.meta`; ejecutar EditMode (incluidos los cuatro nuevos casos de escena: dos barridos de cápsula y dos rayos a cajas sin recolocarlas), compilar y correr:

```powershell
# Nueva carpeta por corrida; usar una build que incluya fix9. Comandos no ejecutados aquí.
./tools/Run-N1Qa.ps1 -Build <build-fix9.exe> -Scenario T1 -OutputDirectory <salida-cont-host> -TimeoutSeconds 360
./tools/Run-N1Qa.ps1 -Build <build-fix9.exe> -Scenario T1 -HostScenario Quieto -ClientScenario T1 -OutputDirectory <salida-cont-cliente> -TimeoutSeconds 360
# Regresión de los diez guiones, cada uno con carpeta nueva:
./tools/Run-N1Qa.ps1 -Build <build-fix9.exe> -Scenario T1 -OutputDirectory <salida-teleport-T1> -Teleport
```

Exigir A, `neutralized_cause/S1/Impact` con `impactor_logical=C2` (catálogo C3), los tres empujes aceptados, B y victoria; ninguna fila `qa_teleport`/`qa_body_place`, ningún timeout/abort, cero errores. Corrección F5-fix9k: T1 exige despejar C3; no exige impacto ni neutralización de S2. El continuo espera una ventana observada para cruzar su patrulla y aborta si detecta o derriba. Repetir T1 con Host y Cliente operadores y revisar poses finales sin modificar márgenes. Ejecutar además los otros nueve escenarios con `-Teleport` para demostrar que no se rompe su resultado previo. No hace falta conectar componentes nuevos en escenas o prefabs.

## Archivos entregados

- Nuevos: `Assets/01_Scripts/Contracts/EquivalenceContinuousRoute.cs`, `Assets/Tests/EditMode/EquivalenceContinuousRouteTests.cs` y este análisis.
- Modificados: `Assets/01_Scripts/Contracts/EquivalenceSequence.cs`, `Assets/01_Scripts/Contracts/QaObservationMessage.cs`, `Assets/01_Scripts/QA/EquivalenceRunner.cs`, `Assets/01_Scripts/QA/EquivalenceWorld.cs`, `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs`, `Assets/Tests/EditMode/QaObservationMessageTests.cs`.
- Sin editar: escena, assets, prefabs, metadatos, configuración, comparador, registros de avance y `Builds/`.
