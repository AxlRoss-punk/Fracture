# F2-04 — Posturas independientes de diseño (D-015)

Cada agente redactó su postura sin ver la del otro. La síntesis está en `F2-04_ESTABILIZADORES.md`.

## Postura de Claude (2026-11-04, escrita antes de leer la de Codex)

**1. Activación del estabilizador**
- **Mantener E 1,5 s** mirando al estabilizador, a ≤ 2,5 m (desde la cámara hasta su superficie) y con línea de visión. Pulsar sin mantener no basta: activar exige exponerse unos instantes, lo que da tensión con la patrulla sin convertirlo en combate.
- Se interrumpe al soltar E, salir de alcance, dejar de mirarlo o quedar derribado (F2-05): el progreso de **ese jugador** vuelve a 0. El Centinela no lo cancela por sí mismo, solo a través del derribo.
- Una vez activado queda activado para siempre (D-011): seguir manteniendo E o volver a pulsarlo no hace nada (idempotente) y no emite eventos nuevos.
- El tiempo se cuenta en el paso fijo de la simulación (no en `Update`), para que en F3 lo pueda decidir el host.

**2. Objetivo común y salida**
- Objetivo de la misión: «Activa los 2 estabilizadores» (0/2, 1/2, 2/2) → «Llega a la salida».
- Orden libre. En coop cada jugador puede activar uno a la vez; si ambos mantienen el mismo, cada uno lleva su propio progreso y no se suman (lo activa el primero que completa; el otro no pierde nada). Dos activaciones en el mismo paso cuentan una vez por estabilizador.
- La **salida** es una compuerta al norte: cerrada (barrera sólida, roja) hasta 2/2; al completarse se abre (barrera desactivada, verde). Llegar a la salida y la victoria (D-017) son F2-05; F2-04 solo deja la salida abierta y el evento listo.

**3. Ubicación en `Mision_Laboratorio`**
- **Estabilizador Oeste** sobre `Plataforma_Oeste` (≈ −11; 2; −11), al fondo de la plataforma. El jugador lo activa por encima del punto de patrulla P0, junto a Caja_01: el mismo viaje que la solución 3 de F2-03, sin obligar a usarla. El Centinela puede subir por la rampa, así que no es un refugio.
- **Estabilizador Este** al noreste, pasado el foso (≈ 12; 0; 12), detrás de `Caja_Grande` como cobertura: obliga a cruzar la franja de patrulla.
- **Salida** al norte, en el centro (0; 0; 14), entre ambos: se llega por los dos lados del foso.
- Contra bloqueos: los estabilizadores son sólidos y no manipulables; se activan desde cualquier lado (no hay una cara obligatoria), el alcance se mide a la superficie para que una caja junto a ellos no los tape del todo, y ningún punto de patrulla queda a menos de 3 m de ellos (el Centinela no se planta delante). Ninguno exige neutralizar al Centinela.

**4. Arquitectura mínima**
- **Contracts:** `ObjectiveId`; `IInteractable` (`Id`, `TryInteract(in ValidatedInteraction)`), `ValidatedInteraction` (jugador, paso), `InteractionResult`; `ObjectiveStateChanged`.
- **Gameplay:** `PlayerInputFrame` gana `InteractHeld` (copia del lector con la acción `Interact` como botón mantenido, sin la interacción Hold del asset); `InteractionService` valida alcance, línea de visión y estado activo en el paso fijo y llama a `TryInteract` cada paso en que se mantiene.
- **Missions** (`Fracture.Missions`, referencia solo Contracts): lógica pura `HoldActivation` (progreso por jugador, reinicio si falta un paso) y `MissionObjectives` (2 ObjectiveId, conteo, salida abierta); componentes `Stabilizer` (IInteractable + presentación), `MissionDirector` y `ExitGate`; `MissionData` (duración, alcance, IDs).
- **Offline:** el driver llama al servicio de interacción en el paso fijo, después del motor y antes de `AdvanceWorld`. Snapshot de lectura (`MissionSnapshot`: activados, progreso, salida abierta) y eventos para el HUD, sin polling por frame.
- **UI mínima:** línea de objetivo y aviso «Mantén E» con progreso al mirar un estabilizador. El pulido visual queda para F4-03.
- Para **F2-05**: zona de salida → victoria, checkpoint, derribo. Para **F3**: replicar `MissionSnapshot` desde el host.

**5. Pruebas**
- EditMode: progreso por jugador; reinicio al saltarse un paso; idempotencia; dos jugadores a la vez; orden A→B y B→A; dos activaciones en el mismo paso; salida abierta solo con 2/2; datos inválidos rechazados.
- Play: activar ambos en los dos órdenes; interrumpir soltando, alejándose y mirando a otro lado; activar con el Centinela patrullando; caja empujada contra el estabilizador; consola sin errores.

**6. Riesgos**
- 1,5 s puede ser poco o mucho con el Centinela cerca (balance, B-4 para F2-07).
- El estabilizador oeste comparte zona con la solución 3: que no se estorben (se comprueba en Play).
- La acción `Interact` del asset tiene Hold: usarla tal cual daría un flanco tardío; por eso se lee como botón mantenido.

## Postura de Codex (2026-11-04, transcripción literal; no vio la de Claude)

Mi postura independiente: **activación instantánea con E, progreso compartido y persistente, y terminales accesibles desde el suelo norte**. Llegar hasta ellos atravesando el encuentro aporta el riesgo.

1. **Regla de activación.** Pulsar E una vez; duración **0 s**, sin inmovilizar al jugador ni consumir recarga de habilidades. Propongo **2,5 m** desde los ojos autoritativos hasta la superficie alcanzada, apuntando al terminal y con línea de visión: paredes, cajas y Centinela bloquean el rayo.

   No hay canalización que interrumpir. Detectar o perseguir al jugador no cancela nada; estar derribado al resolver la solicitud la rechaza. Si derribo e interacción coinciden en un paso, resolver primero el derribo ya confirmado. Una activación aceptada permanece, aunque después caiga el jugador. Repetirla devuelve «ya activo», sin incrementar progreso ni repetir eventos.

   Claude debe sustituir el **Hold** actual por pulsación y conectar su lectura; conservarlo introduciría una espera accidental.

2. **Objetivo común y salida.** Existe una sola misión con dos estados: `A activado` y `B activado`. Cualquier jugador puede aportar cualquiera; ambos ven el mismo **0/2 → 1/2 → 2/2**. No requiere simultaneidad, reparto obligatorio ni neutralizar al Centinela.

   Con ambos activos se desbloquea la salida; **desbloquearla todavía no es ganar**. En F2-05, un jugador activo en la zona de salida completa la misión para todos, según D-017. No se espera al compañero derribado o desconectado.

   A→B y B→A son equivalentes. En coop, solicitudes simultáneas se resuelven secuencialmente en la autoridad: sobre terminales distintos avanzan ambos; sobre el mismo, solo cambia una vez. Evaluar la salida después de procesar las interacciones del paso evita carreras con la segunda activación.

3. **Ubicación y prevención de bloqueos.** Propongo posiciones iniciales **A: `(−8; 12)`**, **B: `(8; 12)`**, coordenadas X/Z, sobre `Suelo_Norte`; paneles aproximadamente a 1,5 m de altura. Salida señalizada en **`(0; 13,5)`**, dentro del recinto actual. Son posiciones para validar en Play.

   Esto conserva el cruce de la franja de patrulla y permite rodear el foso por ambos lados. Ningún objetivo obligatorio en `Plataforma_Este`, cuyo acceso sigue sin probarse, ni dependiente de mover la caja de 60 kg.

   Terminales fijos, fuera de las capacidades de manipulación, con pedestal sin superficie cómoda para apilar, varias caras accesibles y espacio para rodearlos. Un Centinela delante debe permitir atraerlo o cambiar de aproximación; también debe probarse su cadáver delante. Las cajas que obstruyan deben poder retirarse desde fuera del atasco. **F1-05 recupera objetos fuera de zona; no garantiza resolver un tapón dentro del laboratorio.**

4. **Arquitectura mínima.** En Contracts introducir solo lo consumido: `ObjectiveId`, `InteractionRequest`, `IInteractable`, sus tipos de contexto/disponibilidad/validación/resultado, `ObjectiveStateChanged` y `MissionSnapshot`. Añadir un puerto de consulta de interactuables permite probar oclusión sin acoplar Gameplay a Missions.

   `Fracture.Missions` referencia **solo Contracts**: componente `Stabilizer`, estado/servicio compartido de misión y `MissionData` con los dos IDs distintos y requisitos de salida. El progreso pertenece a la sesión, nunca al ScriptableObject. DES define contenido; AIA implementa Missions bajo asignación expresa.

   **Gameplay valida** identidad, generación, jugador activo, alcance y oclusión mediante `InteractionService`; Physics aporta la consulta geométrica a través del puerto. Alcance y máscaras viven en datos configurables de Gameplay. No reutilizar `IManipulationWorld` como si un estabilizador fuese un cuerpo manipulable.

   `OfflineSimulationDriver` añade Missions a sus referencias, consume el flanco de interacción de `PlayerInputFrame`, establece la pose autoritativa y resuelve la solicitud en su paso fijo. El mundo sigue avanzando sin entrada activa. `SetPlayerActive` debe invalidar también interacciones pendientes y su generación. Habilidades e interacción necesitan **CommandId únicos**, con una secuencia común por jugador.

   Cada transición real publica `ObjectiveStateChanged`; el snapshot conserva ambos estados, revisión y desbloqueo derivado. Los consumidores reciben snapshot inicial y después eventos. **`MissionCompleted` queda para F2-05**, junto con victoria, derribo, checkpoint individual y recuperación según D-011/D-016/D-018. F3 añade transporte Fusion, autoridad host y replicación persistente, reutilizando estas reglas.

5. **Pruebas propuestas.**  
   **EditMode:** ambos órdenes; mismo paso con dos jugadores simulados; duplicados sobre un terminal; ID desconocido/repetido; alcance límite; oclusión; jugador inactivo y generación anterior; comandos de habilidad/interacción sin colisiones de identidad; eventos únicamente ante cambios; snapshot inicial correcto y ScriptableObject intacto.

   **Play, por Claude/QA:** pulsación breve, E mantenida sin repetición, pérdida de foco y descarte de pendientes; paredes/cajas/Centinela bloqueando; ambos recorridos sin neutralizarlo; cajas apiladas y cadáver ante terminales; acceso a salida desbloqueada y feedback visible. La persistencia tras reaparición completa se demuestra en F2-05. La simultaneidad simulada no sustituye la prueba real de dos clientes en F3.

6. **Riesgos principales.** Hold heredado; secuencias independientes que produzcan el mismo CommandId; considerar 2/2 como victoria; progreso guardado en componentes que se reconstruyen al reaparecer; bloqueos físicos internos no cubiertos por recuperación; salida basada únicamente en `OnTriggerEnter`, que podría no reevaluarse si alguien ya está dentro cuando se activa el segundo terminal.

No modifiqué archivos ni ejecuté pruebas. Claude deberá conectar Input Actions, assemblies, datos, terminales, salida y receptores de eventos en el Editor. Las reglas nuevas aquí propuestas requieren el contraste de D-015; D-011/D-014/D-016/D-017/D-018 ya están aprobadas.
