# P-015 / D-034 — Postura de Codex (2026-11-12, solo lectura)

Revisé `AGENTS.md`, las fuentes de verdad, scripts, prefabs y ambas escenas en `claude/F2-07-validacion`, HEAD `a7fcda9`. **Análisis estático; ningún archivo modificado ni prueba ejecutada en Unity.**

**(1) Apoyo sustituir D-033 por D-034 y llevar el cooperativo a `Assets/00_Scenes/Mision_Laboratorio.unity`.** La exigencia docente convierte la unificación en criterio de aceptación del MVP. Mantener dos mapas ya no resuelve la entrega. Es viable porque la red reutiliza `MissionDirector`, `SentinelController`, `AbilityService` y `PlayerLife`; falta integrar y alcanzar paridad.
Además, **P-014 ya fue resuelta por D-032** para la progresión de gravedad: esta propuesta necesita otro ID libre.

**(2) Diferencias concretas que deben cubrirse:**

- **Mapa:** `Mision_Laboratorio.unity` tiene laboratorio de 30×30, foso, plataformas, rampa, cobertura y paredes; `Sala_Prueba_Red.unity` tiene suelo continuo de 40×40 y tres bloques de referencia. Hay que conservar geometría, iluminación, navegación y soluciones del laboratorio.
- **Cuerpos — alta:** laboratorio: cinco cajas de 10/25/60 kg y tamaños diferentes; red: tres cajas iguales de 10 kg. [PlayerSyncCallbacks.cs:129](D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/PlayerSyncCallbacks.cs:129) instancia un único prefab. Hace falta representar pose, rotación, tamaño y masa por objeto; `Caja_Red.prefab:195` tiene `SyncScale: 0`, por lo que ampliar solo las posiciones sería insuficiente.
- **Centinela — alta:** el laboratorio usa tres puntos de patrulla y `Zona_Caida`; `Assets/02_Prefabs/Enemigos/Centinela_Red.prefab:439` usa cuatro puntos propios y `:446` deja vacías las zonas de neutralización. Además, la sala permite habilidades en capa 8 (`256`), excluyendo al Centinela en capa 10; el laboratorio permite ambas (`1280`). Recuperar empuje/gravedad sobre él y neutralización por foso/impacto.
- **Estabilizadores/salida:** ambos reutilizan `Missions/MissionDirector.cs`, `Stabilizer.cs` y `ExitGate.cs`. En laboratorio están en `(-11,5;2;-10,5)` y `(8;0;12)`, salida z=13,5; en red, ambos al suelo en `(±8;0;-8)`, salida z=17. Mantener ubicaciones, IDs, E mantenida, oclusión y progreso individual con activación común.
- **Caídas/checkpoints — alta:** [NetLife.cs:127](D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/NetLife.cs:127) pasa una lista vacía de fosos; `NetPhysicsWorld.cs:24` busca el volumen por jerarquía. Conectar explícitamente los límites y `Zona_Caida`, y conservar Inicio/Norte, poses alternativas y gracia por jugador.
- **Aparición:** laboratorio ya tiene puntos A/B en `(3;0;-14)` y `(5;0;-14)`; `Networking/Fusion/PlayerSyncCallbacks.cs:94` busca alrededor del origen y finalmente puede devolver una pose ocupada. Usar las poses del laboratorio, compensando el origen central de `Avatar_Red` y comprobando ocupación.
- **Controles/movimiento — alta para la paridad:** [PlayerSyncCallbacks.cs:78](D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/PlayerSyncCallbacks.cs:78) exige botón derecho para mirar y `:170` dispara con F; offline usa sus acciones y captura de cursor. `NetPlayer` también usa otro motor y parámetros. Compartir entrada y datos; verificar salto, rampa, sensibilidad, foco y comportamiento tras victoria.
- **HUD/visuales — media:** `Networking/Fusion/NetHud.cs` alimenta `HudPresenter`, pero omite aviso inicial, controles y balizas conectados por `Composition/OfflineHudComposition.cs:93`. También faltan resaltado y brillo gravitacional equivalentes; `AI/SentinelStatePresenter.cs:31` lee el controlador local desactivado del cliente, sin presentar `NetSentinel.State`. Usar una misma composición visual y presentar estado replicado.
- **Sonidos:** `Composition/OfflineFeedbackAudio.cs` y `Networking/Fusion/NetFeedbackAudio.cs` ya cubren las mismas señales principales. Conservarlas, conectarlas al nuevo arranque y comprobar entrada tardía/reinicio sin reproducir sonidos históricos.
- **Menú/sesión:** [MainMenuController.cs:19](D:/RV/Fracture/Assets/01_Scripts/UI/MainMenuController.cs:19) dirige Coop a la sala; `SessionDebugMenu` consume `SessionLaunch`. Centralizar el arranque por modo y cerrar el runner antes de volver al menú; el F10 de `UI/ReturnToMenuHotkey.cs` actualmente solo carga escena.
- **D-029:** conservar inicio inmediato del host, entrada tardía en Inicio y bloqueo durante victoria/reinicio. El recién llegado debe recibir cajas actuales, gravedad activa, Centinela, objetivos y salida, sin reinicializar el mundo.
- **D-028:** conservar R común desde cualquiera, aviso durante la pulsación y retorno individual al checkpoint. Adaptar `NetMissionWorld.RestartMission`/`PlayerSyncCallbacks.RestartWorld` para restaurar **todo** el laboratorio; evitar una recarga local que separe a los jugadores.

**(3) Recomiendo una escena compartida con composición offline o Fusion mutuamente excluyente.**

- **A. Fusion para ambos modos:** `Single` para individual y `Host/Client` para Coop elimina divergencias futuras. `Single` funciona sin conexión a Photon; un Host de una plaza sigue siendo una sesión online. Exige migrar ahora el offline probado y validar nuevamente movimiento, foco y reinicio. [Documentación oficial](https://doc.photonengine.com/fusion/v2/manual/network-runner).
- **B. Recomendada para esta entrega:** conservar el conductor offline y añadir composición Fusion al laboratorio; compartir geometría, configuración de objetos, reglas, entrada/datos y Canvas. Seleccionar la composición **antes de `Awake`/`OnEnable`**, con un solo escritor de física y HUD. Un catálogo común debe evitar duplicar manualmente poses/masas.
- **C. Copiar el laboratorio a otra escena de red:** reduce el primer cambio, pero mantiene dos mapas editables y permite nuevas divergencias; no la elegiría para satisfacer esta exigencia.

**(4) Bloques sugeridos, sujetos a asignación formal de Claude:**

| ID propuesto | Alcance y dependencia | Codex | Claude | Jornadas |
|---|---|---|---|---|
| F3-08a | Contrato de paridad y arranque | Composición `.cs`, selección de modo y EditMode | Aprobar contrato, preparar jerarquía y referencias | 0,5–1 |
| F3-08b | Mundo compartido; depende de 08a | Catálogo, cuerpos, límites, reinicio y pruebas | Escena/prefabs, cinco cajas, Centinela, NavMesh, capas y spawns | 2–3 |
| F3-08c | Paridad funcional; tras contrato | Entrada/datos, HUD, presentación replicada y pruebas | Canvas, balizas, cámaras, materiales y audio | 2–3 |
| F3-08d | Ciclo completo; depende de 08b/c | D-028/D-029, cierre/reentrada y pruebas | Integrar, importar `.meta`, ejecutar EditMode y Play | 1–2 |
| F3-07 + F4 | Aceptación del laboratorio integrado | Revisión y matriz de regresión | Builds, mediciones y pruebas con usuario/dos equipos | 2–3 |

Estimación: **8–12 jornadas efectivas**, con solapamiento parcial y reserva adicional para defectos; apuntaría a integrar antes del 27-nov. Claude opera exclusivamente Unity y ejecuta las pruebas; Codex escribe los `.cs`/EditMode asignados y revisa.

Riesgos principales: doble simulación al activar ambas composiciones; colisiones/recuperación con cinco cuerpos heterogéneos; regresiones offline y diferencias del motor FPS. Los FPS medidos en la sala **no acreditan** el laboratorio: repetir host y cliente con carga física.
Para `[Networked]`, ampliar solo estado necesario —por ejemplo gravedad y referencia de objetivo para presentación— y consumir el estado del Centinela ya existente. Acceder después de `Spawned`, verificar prefabs y usar la misma build en ambos equipos. [Reglas oficiales](https://doc.photonengine.com/fusion/v2/manual/network-behaviour).

**(5) `Sala_Prueba_Red` queda como banco de pruebas**, conservado en el repositorio y excluido del menú/build de entrega cuando el laboratorio pase aceptación.
**F3-07 sigue pendiente**: repetir la partida real en dos equipos sobre el laboratorio, incluyendo latencia, fuerzas simultáneas, entrada tardía, desconexión y reinicio.
**F4-06 sigue pendiente**: demostrar 1P y 2P en el mismo laboratorio con interfaz y funcionalidades equivalentes. Revalidar las partes afectadas de F4-01..05; conservar las evidencias anteriores como antecedentes. Claude registra la decisión, conexiones y resultados.