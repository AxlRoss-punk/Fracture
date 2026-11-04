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

## Postura de Codex

Pendiente.
