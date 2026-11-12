# F3-03 — Sala de 2 jugadores (evidencias)

**2026-11-12 · Claude (Editor) · estado: En pruebas (Codex revisó; falta prueba entre dos equipos, lote F3-A).**
Adaptador `FusionSessionGateway` (implementa `ISessionGateway`, Host Mode, 2 plazas) y menú de prueba IMGUI `SessionDebugMenu` en la escena `Sala_Prueba_Red`. Argumentos de QA: `-fracture-host <sala>` y `-fracture-join <sala>`.

| Prueba | Resultado |
|---|---|
| Host en el Editor (Photon Cloud, región `sa`, SDK 2.1.4) | `Creating` → `Playing`, 1/2 jugadores |
| Cliente (build Windows de desarrollo) se une por nombre | Mismo nombre de sala; cliente `Playing · Client · 2/2`; host `2/2`; conexión directa |
| Cierre del cliente | Host vuelve a 1/2 y sigue en `Playing` (D-014) |
| Revisión de Codex (D-019): 4 hallazgos aplicados | Runner en GameObject propio (Shutdown ya no destruye el gateway), cierre único e idempotente, cancelación desde el evento inicial, motivos de fin ajustados |
| Salir y volver a crear sala | Gateway sobrevive; `Inactive` (motivo Cancelled) y nueva sala hasta `Playing` |
| Host sale con el cliente conectado | Cliente: `Closing` → `Inactive` y puede reintentar (D-014). Motivo registrado `ConnectionLost` (se esperaba `HostLeft`): se añadió un registro de la causa de Fusion para afinarlo; `evidencias/02_...log` |
| Compilación, EditMode | Sin errores; 856/856 (con el adaptador y las correcciones) |

Evidencia: `evidencias/01_F3-03_cliente.log` (registro del cliente). Instancias en el mismo equipo; la prueba entre dos equipos queda para el lote manual (F3-A).
**No verificado:** sala llena (3.º jugador), sala inexistente, motivo exacto `HostLeft` al salir el host, reconexión, `RequestLeave` desde el menú (probado solo por código/Fusion); sin pruebas EditMode del adaptador (depende de Fusion).

## F3-04 — Jugadores y entrada sincronizados (2026-11-12, Claude; En pruebas)
`PlayerSyncCallbacks` (spawn/despawn por jugador, captura de entrada con el Input System), `NetPlayerInput` (INetworkInput) y `NetPlayer` (avatar con NetworkCharacterController; el host aplica la entrada y replica la pose), prefab `Avatar_Red`. El ensamblado `Fracture.Networking.Fusion` quedó registrado en `AssembliesToWeave` de `NetworkProjectConfig`. Es una prueba de sincronización con el controlador de Fusion: integrar `FpsMotor` y las habilidades es F3-05/F3-06.
| Prueba | Resultado |
|---|---|
| Host (Editor) + cliente (build, `-fracture-autowalk`) en la sala `fracture-qa-f304d` | Cada lado crea su avatar local y ve el remoto (`evidencias/03_F3-04_cliente.log`) |
| Movimiento del cliente visto en el host | Avatar del jugador 2: z 57,01 → 70,37 en ~2 s; sigue hasta salirse del suelo de 40 m y cae (esperado); el avatar del host quieto en (-1,5; 1,08; 0) |
| Cliente llega antes de que el host cree la sala | `SessionNotFound` correcto (sala inexistente probada) |
| EditMode | 856/856, consola sin errores |
**No verificado:** que el cliente vea moverse al host (el host no se movió), entrada real con teclado y ratón (solo `-fracture-autowalk`), desincronización bajo latencia, salto, dos equipos distintos.

**Revisión de Codex de F3-04 (D-019): 6 hallazgos aplicados** — el host sigue simulando con intención neutra si falta o es inválida la entrada (la gravedad no se detiene); el yaw se aplica después de `Move` y se acota a 0–360°; el salto usa flanco (`WasPressed`) y no estado mantenido; el ratón se acumula en cada actualización del Input System; el nacimiento elige una plaza libre (cápsula sin solapar). Reprobado con host (Editor) y cliente (build, `-fracture-autowalk`): avatar del cliente z 36,7 en el host con orientación 0°; avatar del host quieto en (-1,5; 1,08; 0); EditMode 856/856 (`evidencias/04_F3-04_cliente_corregido.log`). Sin verificar aún: el cliente viendo moverse al host y entrada real de teclado/ratón.

## F3-05 — Empuje y gravedad sobre cuerpos autorizados (2026-11-12, Claude; En pruebas)
Diseño: el cliente solo envía **intención** (botón de uso, habilidad seleccionada, yaw y pitch); el host fija origen y dirección del rayo con la pose replicada, valida con el `AbilityService` del MVP (secuencia, recarga, alcance) y aplica con `RaycastManipulationWorld`/`ManipulationRegistry` del MVP (`NetPhysicsWorld`, `NetAbilities`). Las cajas (`Caja_Red`: `NetworkObject` + `NetworkTransform` + `ManipulableBody`) las simula solo el host; los clientes las ven cinemáticas. El SDK no trae el complemento de física de Fusion (`NetworkRigidbody3D`), por eso `NetworkTransform`.
| Prueba | Resultado |
|---|---|
| Empuje: cliente (build, `-fracture-autofire`) dispara contra la caja a 4 m | Caja del cliente z 4,00 → 7,35 en su vista; el host: (1,51; 0,50; 7,35). **Idéntico**; las otras 2 cajas sin cambio (`evidencias/05_...log`) |
| Gravedad: cliente (`-fracture-autofire-gravity`) | Vista del cliente: la caja sube 0,50 → 3,80 m, cae al expirar (1,55 → 0,78) y vuelve a subir al re-aplicar; el host confirma el efecto activo (`evidencias/06_...log`) |
| Prefab de caja desconocido en el cliente (`Unknown prefab id`) | Resuelto con *Tools → Fusion → Rebuild Prefab Table* y recompilar la build |
| Cierre y nueva sala en la misma partida | Gateway sobrevive; cajas regeneradas en su sitio |
| EditMode | 856/856 |
**No verificado:** comparación simultánea host/cliente de la trayectoria de gravedad (solo el cliente la registró), uso con teclado real (F, 1/2), brillo visual del efecto (`GravityGlowPresenter` omitido), latencia, dos jugadores usando habilidades a la vez, dos equipos, cuerpo del Centinela.

## F3-06a — Centinela de red (2026-11-12, Claude; En pruebas)
`NetSentinel` + prefab `Centinela_Red` (derivado del Centinela del MVP, con 4 puntos de patrulla propios y NavMesh en `Sala_Prueba_Red`). El host ejecuta el `SentinelController` del MVP (patrulla, percepción, persecución, neutralización) con los avatares como objetivos (`SentinelController.SetTargets`, método aditivo nuevo); los clientes reciben pose (`NetworkTransform`) y estado (`[Networked]`) con la navegación desactivada.
| Prueba | Resultado |
|---|---|
| Host (Editor): patrulla y persecución | Pasa de `Patrol` a `Chase` al ver al avatar del host; sin errores en consola |
| Cliente (build) | Recibe estado `Chase` y pose; **idéntico al host**: (-2,02; 0,08; 0,98) (`evidencias/07_...log`) |
| EditMode | 856/856 |
**No verificado / pendiente de F3-06:** alcance y derribo del jugador, reaparición y reintento (R), objetivos (estabilizadores con E), salida y victoria comunes, neutralización del Centinela por caída o impacto con cajas, color del visor en los clientes, el cliente viendo el recorrido de patrulla (se unió ya en persecución).

**Revisión de Codex de F3-05 (D-019): 4 hallazgos.** Aplicados (compila, EditMode 856/856): (1) `NetPhysicsWorld.RestartForNewSession` recrea el registro y los relojes al crear una sala, porque los ticks de un runner nuevo empiezan por debajo de los del anterior; (4) el tiempo de simulación se calcula en doble precisión a partir del tick (el tick de Fusion es `int`; el tick extendido por época de F3-02 queda para F3-06). **Pendientes para F3-06** (dependen del derribo/reaparición): (2) la entrada no transporta secuencia ni generación y el host nunca llama a `AbilityService.SetActive`, por lo que no hay bloqueo durante el derribo; (3) el efecto de gravedad no se replica como estado (los clientes y quien entra tarde ven la pose, no el brillo ni la duración). Sin reprobar en Unity tras los cambios (solo compilación y EditMode).

## F3-06b — Objetivos, salida y victoria comunes (2026-11-12, Claude; En pruebas)
`NetMissionWorld` (misión del MVP copiada a `Sala_Prueba_Red`: `MissionDirector`, 2 `Stabilizer`, `ExitGate`, checkpoints), `NetMissionState` (estado replicado: revisión, progreso y activación de cada objetivo, victoria) y la interacción de cada jugador dentro de `NetAbilities` (`InteractionService` del MVP alimentado con la E mantenida y la pose del host). El host mide el tiempo de mantener E (1 s, D-024) y es la única autoridad; los clientes presentan el estado en los mismos objetos de escena.
| Prueba | Resultado |
|---|---|
| Cliente mantiene E junto al estabilizador A (avatar colocado por el host) | Progreso 0,9 → 1,0 → **activado**, visto por el cliente; el host confirma (`evidencias/08_...log`) |
| Estabilizador B | **Activado**; **salida abierta** en el host y en el cliente |
| Cliente en la zona de salida con ambos activados | **Victoria** en el host y en el cliente (D-017: basta un jugador activo en la salida) |
| Error corregido durante la prueba | La altura de los ojos estaba 1 m demasiado alta (origen del avatar en el centro de la cápsula): el rayo pasaba sobre el estabilizador. Ahora 0,6 m sobre el centro |
| EditMode | 856/856 |
**No verificado / pendiente de F3-06:** activación por dos jugadores a la vez (progresos separados, D-024), E real con teclado (solo `-fracture-autointeract`), derribo y reaparición, reintento con R, neutralización del Centinela, reinicio y entrada tardía con la misión avanzada (P-012/P-013), estado de gravedad replicado, hallazgos 2 y 3 de la revisión de F3-05. La prueba usó el teletransporte del host para colocar el avatar (el host es autoritativo); el Centinela se desactivó solo en esta prueba. `NetworkMissionReconciler` (Codex) no se usó: la proyección en el cliente es directa.

## F3-06c — Derribo, reaparición y reintento (2026-11-12, Claude; En pruebas)
`NetLife` (en el avatar): `PlayerLife` y `RetryHold` del MVP ejecutados solo por el host (D-011/D-016/D-026); derribo por **Centinela** (`CanCatchTarget`) o **caída** (`PlayerFallRules` con el volumen jugable), reaparición en el checkpoint con poses libres distintas por jugador, **R** mantenida (checkpoint a 1,5 s; reinicio a 4 s, solo avisa), habilidades e interacción bloqueadas al derribar (`SetActive`, nueva generación), el derribado no se mueve y se atenúa en todas las instancias.
| Prueba | Resultado |
|---|---|
| Caída (jugador 2 enviado fuera del volumen) | Host: «derribado por Fall»; cliente: DERRIBADO; a los ~2 s reaparece en el checkpoint (1,5; 1,1; 0). Sin esto el derribo no terminaba: la comprobación de pose libre chocaba con los triggers de los checkpoints (ahora los ignora) (`evidencias/09_...log`) |
| R mantenida | El host registra «reaparece en el checkpoint» (1,5 s) y «reinicio de misión solicitado» (4 s) (`evidencias/10_...log`). Parcial: la recolocación desde lejos no se observó (el cliente ya mantenía R al entrar y R actúa una vez por pulsación) |
| Sala llena | El cliente 2 fue rechazado con `RoomFull` mientras el host aún tenía al anterior; después entró como jugador 3 (ids no reutilizados) |
| Centinela atrapa a un jugador | Host: «derribado por Sentinel»; el jugador reaparece en el checkpoint; el cliente ve el derribo y la reaparición de ambos, con poses distintas (`evidencias/11_...log`). Requirió poner el avatar en la capa `Jugador` (en la capa por defecto el Centinela lo tomaba como obstáculo y no podía atraparlo) |
| EditMode | 856/856 |
**Revisión de Codex de F3-06a/b (D-019): 7 hallazgos.** Aplicados: (3) el Centinela descarta avatares destruidos antes de comparar; (7) tiempo del Centinela en doble precisión. **Pendientes (F3-06d/F3-07):** (1) el `MissionDirector` no se puede reiniciar entre sesiones (hay que recrear la escena), (2) el cierre del paso de misión debe ejecutarse después de todas las interacciones (`IAfterTick`) para evitar que E se bloquee con dos jugadores, (4) entrada tardía con la misión avanzada (snapshot completo, `Stabilizer.GetState`, tiempo), (5) bloquear acciones al ganar, (6) retirar jugadores que salen.
**No verificado:** reinicio de misión con R 4 s (P-012), entrada tardía (P-013), dos jugadores activando a la vez, neutralización del Centinela, derribo con el jugador manteniendo E, teclado real, latencia, dos equipos. El avatar nace a gran altura y cae al suelo al empezar (cosmético, pendiente).

## F3-06d — Reinicio común, entrada tardía y cierre de F3-06 (2026-11-12, Claude; En pruebas)
**Código:** `MissionDirector.RestartMission` (aditivo en el MVP: objetivos a cero, salida cerrada, sesión y checkpoints nuevos, jugadores conservados; 2 pruebas EditMode nuevas); `NetMissionWorld.RestartMission` (host, una vez por tick) reinicia la misión, devuelve a **ambos** jugadores al checkpoint inicial (`NetLife.ResetForRestart`) y recrea las cajas y el Centinela (`PlayerSyncCallbacks.RestartWorld`); `RetryAction.RestartMission` (R 4 s) lo dispara; `NetLife.RetryHeldSeconds` replica cuánto lleva mantenida R (aviso al compañero, D-028); `NetMissionState` cierra el paso de misión en `AfterTick` (después de todas las interacciones) y cierra la sala (`SessionInfo.IsOpen`) durante la victoria (D-029); `NetAbilities` bloquea habilidades e interacción tras ganar.
| Prueba | Resultado |
|---|---|
| Cierre del paso en `AfterTick` (hallazgo 2 de Codex) | Con la misión en red: A y B se activan igual que antes; la salida se abre (`evidencias/12_...log`) |
| **Entrada tardía (D-029)** | El cliente 1 activa A y B y sale; entra el cliente 2 (jugador 3, id nuevo) y recibe al instante «A activado, B activado, salida abierta» (`evidencias/13_...log`) |
| **Reinicio común (D-028)** | Host: A y B → desactivados, salida cerrada, reinicios 1. Cliente: «A 0,0 \| B 0,0 \| salida cerrada \| reinicios 1». Jugadores en los puntos de inicio (poses distintas); 3 cajas recreadas |
| EditMode | 858/858 |
**Revisión de Codex de F3-06a/b (7 hallazgos):** resueltos 1 (reinicio de misión entre sesiones), 2 (`AfterTick`), 3, 5 (bloqueo al ganar) y 7; parciales/pendientes: 4 (la entrada tardía ya presenta objetivos y salida, pero `Stabilizer.GetState` en el cliente, el tiempo de misión y `Completed` completos no se replican), 6 (retirar jugadores que salen de `MissionSession`/`HoldActivation`; el MVP no tiene esa API).
**Límites y sin verificar:** el reinicio se disparó con la misma función que usa R 4 s pero desde el host (no se mantuvo R 4 s en un cliente, por el mismo motivo que en 6c); el cierre de la sala durante la victoria (`IsOpen`) está implementado pero no probado; dos jugadores activando a la vez; no se rejugó la misión tras el reinicio en red (sí en EditMode); teclado real; latencia; dos equipos distintos; el aviso visible de reinicio es de F4 (HUD).

## F3-07 — Latencia y prueba en dos equipos (2026-11-12, Claude; **pendiente de tu prueba en dos equipos**)
**Medición añadida:** `NetLatencyReport` registra cada 5 s el RTT (actual, mínimo, medio, máximo, muestras) y el tipo de conexión de cada jugador, y lo muestra en el panel de la sala.
**Medido en este PC** (host en el Editor, cliente en el build, ambos por Photon Cloud, región `sa`; el cliente caminando para generar tráfico): RTT host→cliente **28 ms de media (23–34 ms; un mínimo aislado de 4 ms), 48 muestras, conexión Direct** (`evidencias/15_...log` host; `14_...log` cliente). Es una cifra de referencia, **no** la latencia entre dos equipos: ambas instancias están en la misma máquina. El cliente solo ve su propio valor (8 ms) y 0 ms hacia el host (el RTT del servidor no se expone a los clientes).
**Preparado para tu prueba:** `Builds/Fracture_F3-07_cliente.zip` (69 MB, el App ID va dentro; la carpeta `Builds/` no se sube al repositorio) y `docs/QA/F3/GUIA_PRUEBA_DOS_EQUIPOS.md` (pasos, tabla de 8 pruebas y qué devolver). F3-07 solo se marca completada con esa evidencia real.

**Revisión de Codex de F3-06c/d (D-019): 8 hallazgos.** Aplicados (solo código del host, sin cambios en propiedades de red, así que el programa del cliente ya empaquetado sigue siendo compatible; compila y EditMode 858/858, **sin reprobar en red**): (2) `NetMissionWorld.PrepareNewSession` reinicia la misión al empezar una sala nueva en la misma escena; (3) tras un reinicio común R debe soltarse antes de volver a contar (evita doble reinicio si los dos la mantienen); (7) la reaparición restablece la velocidad. **Pendientes (F4/F3-07, con prueba en red):** (1) evaluar victoria después de resolver derribos y Centinela en el mismo tick (D-017: hoy depende del orden de los componentes), (4) validar la cápsula real (radio 0,5, centro a 1,1 m) en la pose de reaparición, (5) reenviar la disponibilidad del jugador al Centinela recreado, (6) cerrar la admisión también durante un reinicio y rechazar conexiones pendientes al ganar, (8) época de tiempo para la misión nueva (cronómetro). Dos de ellos (1 y 6) pueden afectar a partidas reales; se vigilarán en la prueba de dos equipos.

## Relevo de Codex (A1–A5, B, C, D) — integración y prueba en red (2026-11-12, Claude)
Código de Codex importado (`083d5b3`): cierre explícito del tick (Centinela → todas las vidas → fin de paso → evaluación de jugadores → publicación), cápsula de reaparición real, disponibilidad reenviada al Centinela recreado, admisión cerrada durante victoria y reinicio, época propia de la misión; 25 pruebas EditMode nuevas. **EditMode 883/883, consola limpia, sin cambios `[Networked]`** (el ejecutable ya empaquetado para dos equipos sigue siendo compatible).
| Prueba en red (host en el Editor, cliente en el build antiguo) | Resultado |
|---|---|
| Centinela derriba a los dos jugadores y reaparecen en sus puntos | Cliente: «DERRIBADO» → «activo en (0,0; 1,1; -3,0)» y «DERRIBADO» → «activo en (1,5; 1,1; 0,0)»; nadie queda bloqueado (`evidencias/16_...log`) |
| Reinicio común | A y B a cero, salida cerrada, jugadores en sus puntos de inicio, reinicios = 1 |
| Mundo tras el reinicio | 3 cajas (en su sitio), 1 Centinela, listas estáticas sin duplicados; la sala sigue abierta |
**Sin verificar:** rechazo real de una conexión pendiente al ganar o reiniciar (A4), victoria y derribo en el mismo tick (A1) con dos jugadores humanos, R simultánea, época del cronómetro, y el hallazgo alto **R-01 (si el host sale, el cliente debe volver al menú, D-014)**, que sigue abierto.

## R-01 (hallazgo alto de Codex): el cliente vuelve al menú si el host se va (D-014) — 2026-11-12, Claude
`SessionDebugMenu` detecta `Inactive` con `HostLeft` o `ConnectionLost`, deja un aviso en `SessionLaunch.Notice` y carga `Menu_Principal`, donde `MainMenuController` lo muestra una vez. El argumento de QA `-fracture-join` ahora solo se aplica la primera vez.
**Prueba (host en el Editor, cliente en el build):** el host sale de la sala; el cliente registra «volviendo al menú: Se perdió la conexión con la sala. Has vuelto al menú.» (`evidencias/17_...log`). EditMode 883/883.
**Notas:** Fusion informa la salida del host como `ConnectionLost` (no `HostLeft`); el aviso es correcto en ambos casos. El aviso en pantalla del menú no se capturó (solo el registro); no se probó la pérdida abrupta del host (cierre forzado), solo la salida ordenada.
