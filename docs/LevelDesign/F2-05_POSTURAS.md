# F2-05 — Posturas independientes de diseño (D-015)

Reglas ya aprobadas que no se reabren: D-011 (derribo sin vida, reaparición en checkpoint, se conservan estabilizadores, se restauran objetos y patrulla), D-014, D-016 (checkpoint por jugador, poses seguras), D-017 (victoria con un jugador activo en la salida y 2/2) y D-018 (el neutralizado sigue neutralizado). Cada agente redactó su postura sin ver la del otro. La síntesis está en `F2-05_VICTORIA_FALLO.md`.

## Postura de Claude (2026-11-04, escrita antes de leer la de Codex)

**1. Derribo**
- **Alcanzado por el Centinela:** solo en estado Chase, con distancia horizontal ≤ 1,0 m entre centros, diferencia de altura < 1,5 m y línea de visión. En F2-01 el Centinela se detiene a 0,84 m al alcanzar al jugador, así que 1,0 m captura el contacto real sin derribar a distancia. Manipulado o neutralizado nunca derriba; en Patrol o Search tampoco (a ≤ 2,5 m ya pasa a Chase por proximidad, F2-01).
- **Caída al vacío:** el centro del jugador entra en `Zona_Caida` (foso) o sale del volumen jugable. El foso es un callejón sin salida (paredes de 7 m), así que caer en él debe derribar.
- **Durante el derribo:** 1,5 s; el jugador deja de recibir entrada, habilidades e interacción (`SetPlayerActive(false)`, que ya corta el progreso de los estabilizadores); los efectos ya aplicados a cajas siguen su curso; la cámara se queda; el HUD muestra «Derribado — reapareciendo…».

**2. Checkpoints**
- Dos: **Inicio** (el punto de aparición) y **Norte**, un volumen que cubre el suelo norte pasado el foso (z > 10). Se alcanzan al entrar en el volumen; cada jugador guarda el último suyo (D-016). Activar un estabilizador no es checkpoint (el Oeste está junto a P0: reaparecer allí sería injusto).
- Cada checkpoint tiene dos poses (A/B) para el coop; se elige la primera libre (prueba de solape con la cápsula del jugador) y, si ninguna lo está, se espera un paso y se reintenta.
- Ambos a más de 12 m de todos los puntos de patrulla (el Inicio ya lo cumple, F2-03; el Norte se coloca en (−8; 0; 13), a 12,8 m de P1).

**3. Restauración al reaparecer**
- Cajas: las fuera del volumen ya las recupera F1-05; no se teletransportan las cajas válidas.
- Centinela: si estaba en Chase o Search hacia el jugador derribado, olvida el objetivo y vuelve a Patrol hacia el punto más cercano (D-018). Neutralizado o manipulado: no se toca.
- Sin invulnerabilidad: con el olvido del objetivo y los checkpoints a más de 12 m de la patrulla basta, y es más simple de entender.

**4. Victoria**
- Se evalúa **cada paso**: un jugador Activo dentro del volumen `Zona_Salida` con la salida abierta → `MissionCompleted` una sola vez (Codex ya advirtió en F2-04 que `OnTriggerEnter` no basta).
- Al ganar: se desactivan las acciones del jugador, se libera el cursor y aparece «Misión completada» con el tiempo empleado y «Pulsa R para jugar de nuevo» (recarga la escena). El mundo puede seguir simulando debajo.

**5. Anticallejones**
- **Mantener R 1,5 s: volver al último checkpoint** (cuenta como reaparición, sin otra penalización). Es la red de seguridad si el jugador queda atrapado entre cajas o en un sitio que no previmos. Tras la victoria, R reinicia la misión.

**6. Arquitectura**
- **Contracts:** `CheckpointId`, estado del jugador (Activo/Derribado), causas de derribo, eventos `PlayerDowned`, `CheckpointReached`, `PlayerRespawned`, `MissionCompleted`.
- **Gameplay:** estado de vida del jugador (temporizador de derribo y generación) y reglas puras de derribo; entrada de R mantenida.
- **AI:** consulta «¿alcanza a este objetivo?» (Chase + distancia) y orden de olvidar objetivo/volver a patrulla.
- **Missions:** checkpoints (volúmenes y poses), checkpoint por jugador, evaluación de victoria.
- **Offline:** el conductor, en el paso fijo y tras avanzar el mundo, evalúa derribos, temporizador, reaparición y victoria; `SetPlayerActive` ya existe.
- **UI:** capas de derribo y de victoria. **F3:** replicar todo desde el host.

**7. Pruebas**
- EditMode: reglas de contacto (estados, distancias, alturas), caída, temporizador, elección de pose, checkpoint por jugador, victoria una sola vez y solo con jugador activo, R mantenida.
- Play: derribo por contacto y por foso; reaparición en Inicio y Norte; estabilizadores conservados; Centinela que perseguía vuelve a patrullar y uno neutralizado sigue neutralizado; victoria en ambos órdenes; R desde un sitio atrapado; recarga tras la victoria; consola limpia.

**8. Riesgos**
- Que el Centinela vuelva a ver al jugador nada más reaparecer en el Norte si su patrulla se acerca (medirlo).
- Derribos repetidos en bucle (contacto al reaparecer): la elección de pose libre y el olvido del objetivo lo evitan; se prueba.
- Reaparecer con efectos de gravedad activos en cajas cercanas.

## Postura de Codex (2026-11-04, transcripción literal)

Independencia: un primer intento (agotó los 15 min) llegó a leer la postura de Claude, que ya estaba en la rama, y se descartó. Esta es la de una sesión nueva a la que se prohibió abrir este archivo; su registro confirma que no lo abrió.

Postura independiente para F2-05 sobre `e1482f3`. Leí AGENTS.md y las fuentes indicadas; no consulté `F2-05_POSTURAS.md`. Mantengo las decisiones aprobadas.

1. **Derribo.** Propongo alcance del Centinela operativo, persiguiendo a ese jugador: distancia horizontal entre bases ≤1,3 m, solapamiento vertical y línea libre. Umbral en `SentinelData`, probado contra la parada observada de ~0,84 m; depender exclusivamente del contacto físico podría impedir el derribo. Un neutralizado o manipulado no derriba. Vacío: pies dentro de `Zona_Caida`, por debajo del volumen jugable —y < −1— o fuera de sus límites laterales. Un salto normal no cuenta. `PlayerDowned` ocurre una vez: bloquea movimiento, habilidades e interacción, cancela el mantenimiento de E y excluye al jugador de detección y colisiones. Aviso «Derribado. Reapareciendo…» durante 1 s de simulación.

2. **Checkpoints.** Inicio implícito y **un checkpoint adicional** en suelo noreste, aproximadamente `(11,0,10)`, fuera del foso y del nicho de salida. Es una ubicación candidata: Claude debe comprobar suelo, holgura y acceso. Se alcanza atravesando su volumen estando activo; emite `CheckpointReached` individual, sin depender de quién activó un estabilizador. Cada ancla tendría al menos tres poses separadas, con orientación útil, apoyo firme, espacio para la cápsula y separación del Centinela. Si están ocupadas, probar alternativas iniciales; si tampoco sirven, ofrecer reinicio completo. Nunca superponer cuerpos ni esperar indefinidamente.

3. **Reaparición.** Conservar estabilizadores y neutralización. Recuperar únicamente cajas fuera de zona mediante Physics; mantener poses y efectos de las cajas válidas. Capturar qué Centinela perseguía al derribado y restaurar solo ese caso, revalidando que no haya sido neutralizado ni esté persiguiendo al compañero. Su retorno requiere un punto de patrulla libre y seguro. Restauración compartida una vez por entidad y lote. Después, limpiar velocidades del motor, entrada y orientación pendiente; invalidar comandos anteriores y emitir `PlayerRespawned` al quedar activo. Mantener recargas. Propongo 1,5 s de gracia frente al alcance, señalizada, sin protección frente al vacío; tiempos en datos.

4. **Victoria.** Comprobar cada paso si cualquier jugador activo está dentro de `Zona_Salida` con 2/2 estabilizadores; también funciona si ya estaba dentro al activarse el segundo. Resolver derribo antes de victoria. `MissionCompleted` es terminal e idempotente: bloquea locomoción, habilidades, interacción, nuevos derribos y reapariciones pendientes. Mostrar «Misión completada» y «Reiniciar misión». Offline, reiniciar recarga la escena y crea una sesión limpia: objetivos 0/2, checkpoints vacíos, cajas y Centinela iniciales. Ese reinicio completo estaría disponible también como recuperación de emergencia durante la misión; el derribo conserva progreso.

5. **Arquitectura mínima.** Gameplay controla estado y reaparición del jugador; Missions registra checkpoints, agenda `RecoveryRequested` y decide victoria; AI aporta evidencia de alcance y restaura patrulla; Physics comprueba ocupación y recupera cuerpos. Contracts mantiene eventos y puertos; UI consume snapshots/eventos. Composición coordina implementaciones. En paso fijo: motor/habilidades de activos → registro físico e IA → derribos → interacción, checkpoints y victoria → recuperaciones vencidas. Neutralización antes de alcance; el mundo y los temporizadores continúan durante derribo, sin pausar `timeScale` ni duplicar simulación física. F3 incorpora conductor Fusion Host Mode, autoridad, replicación, reinicio común autorizado por host y desconexiones D-014.

6. **Pruebas.** EditMode: umbrales, pared/desnivel, estados excluidos, eventos únicos, generaciones obsoletas, persistencia, poses ocupadas, restauraciones agrupadas y prioridades neutralización/derribo/victoria. Play: persecución real, foso y salida lateral, ambos órdenes de objetivos, muerte antes/después del checkpoint, reapariciones repetidas, salida previamente ocupada, reinicio completo y regresión de Sandbox. Cooperación real queda para F3.

7. **Riesgos de esta escena.** El cuerpo inmóvil puede cerrar rampa, nicho o panel. **Propongo que, neutralizado, deje de bloquear jugadores y rayos de interacción**, conservando estado y posición. Si permanece sólido, exigir rutas alternativas demostradas. F1-05 tampoco resuelve tapones interiores; comprobar cajas apiladas, orígenes de recuperación ocupados y que recuperar una caja no deje la reaparición esperando indefinidamente.

Archivos modificados: ninguno. Sin pruebas ejecutadas; Claude debe conectar componentes, poses y UI y verificarlos en Unity.
