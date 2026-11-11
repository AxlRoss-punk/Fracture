# F3-02 — Propuesta de autoridad online

**2026-11-11 · NET · Base/HEAD `46ddd26` · `codex/F3-02-autoridad`.**
**En revisión — No verificado en Unity.** F3-01 sigue pendiente: Fusion 2.1.3 no está instalado. Esta entrega anticipa diseño, no satisface esa dependencia ni implementa red.

## 1. Evidencia y topología

**Comprobado por lectura:** [CONTRATOS](../CONTRATOS.md) completo, [DECISIONES](../DECISIONES.md), MVP, GDD, responsables, checklist, progreso y scripts de Composition, Contracts, Gameplay, Physics, AI y Missions. Prevalecen D-011/D-014/D-016–018/D-023–026 y CONTRATOS §10 sobre propuestas anteriores.

**Propuesta:** confirmar Host Mode: un participante ejecuta toda autoridad de estado y ambos aportan entrada únicamente para su avatar. Centraliza física, IA y misión para dos jugadores, sin servidor dedicado. Descartar Shared Mode: repartir autoridad complica acciones simultáneas y recuperación común. Servidor dedicado añade operación innecesaria. Es coherente con la [topología documentada por Photon](https://doc.photonengine.com/fusion/v2/fusion-choose).

**Solo comprobación documental de Fusion:** [autoridades](https://doc.photonengine.com/fusion/v2/manual/network-object), [callbacks](https://doc.photonengine.com/fusion/v2/manual/network-behaviour), [RPC](https://doc.photonengine.com/fusion/v2/manual/data-transfer/rpcs) y [física](https://doc.photonengine.com/fusion/v2/manual/physics/physics-overview), consultados el 2026-11-11. **Sin comprobar con SDK:** firmas/serialización, weaving/assemblies, `Runner.Tick`/`DeltaTime`/`SimulationTime`, carga/spawn, orden físico, Forecast desactivado, addon y compatibilidad real con Unity 6000.5.6f1. Ninguna referencia documental equivale a compilación o prueba local.

## 2. Matriz de autoridad

H = host; propietario = origen de entrada, nunca permiso de escritura compartida. Todos los nombres `Fusion*`/`Online*` siguientes son **adaptadores nuevos propuestos** en `Assets/01_Scripts/Networking/`; los restantes existen.

| Entidad | Autoridad | Estado replicado | Dominio existente → adaptador |
|---|---|---|---|
| Jugadores/movimiento | H; propietario aporta intención | PlayerId, pose, yaw/pitch, velocidades, grounded | `FpsMotor`, `PlayerMovementModel` → `FusionPlayerMotor` |
| Entrada | Captura local; H valida identidad/valores | Frames al H: `PlayerInputFrame`, secuencias, generaciones, foco/tick; sin redistribuir dispositivos | `PlayerInputReader` → `FusionInput` |
| Habilidades | Cliente solicita; H valida y aplica una vez | `ActionResult`, `AbilityState`, recargas por jugador | `AbilityService`, `RaycastManipulationWorld`, `PushRules` → `FusionAbilityGateway` |
| Cuerpos/recuperación | H exclusivamente | EntityId, pose, velocidades, efecto/vencimiento, versión de recuperación | `ManipulableBody`, `ManipulationRegistry`, `BodyRecovery` → `FusionManipulableBody`, `FusionEntityRegistry` |
| Centinela/IA | H: navegación, percepción e impactos | Pose, `SentinelState`, jugador perseguido, neutralización/causa, capa resultante | `SentinelController`, `SentinelBrain` → `FusionSentinel` |
| Estabilizadores | H; E se valida cada tick por jugador | Activados comunes; progreso individual, foco/resultado | `InteractionService`, `HoldActivation`, `Stabilizer` → `FusionMissionState` |
| Misión/compuerta/victoria | H | `MissionSnapshot`, revisión, salida abierta, victoria y tiempo | `MissionDirector`, `MissionObjectives`, `MissionSession`, `ExitGate` → `FusionMissionState` |
| Vida/derribo/checkpoints | H por jugador; sin barra de vida | `PlayerLifeSnapshot`, checkpoint, pose segura, gracia y generaciones | `PlayerLife`, `Checkpoint`, `CapsulePoseWorld` → `FusionPlayerLife` |
| R | H mide; checkpoint individual; reinicio común pendiente §7 | `RetrySnapshot`, confirmación y época de misión | `RetryHold` → `FusionRetry` |
| HUD | Presentación local del estado confirmado | Snapshots anteriores y estado del compañero; selección/retícula locales | `HudPresenter`, `LocalTargetSelector` → `OnlineHudComposition` |

D-024: mantener E 1 s, ≤2,5 m y visión; progresos separados, activación común/idempotente. D-017: basta un jugador activo en salida, después de resolver derribos. D-018 conserva neutralizados; `ForgetTarget` no interrumpe persecución del compañero. D-025 replica exclusión del cuerpo neutralizado para jugador/rayos, conservando entorno/cajas. D-026 excluye de detección y alcance durante gracia individual, nunca del vacío. Balance en los ScriptableObjects existentes; conservar D-023 y gravedad sin acumulación.

## 3. Paso, reloj y comandos

`FusionSimulationDriver` construye `SimulationStep` desde tick extendido y delta de Fusion, relativos a una época de misión publicada por H: tiempo = ticks desde inicio × delta, fijo por misión. `FusionSimulationClock : ISimulationClock` usa ese mismo tiempo para vencimientos; el cliente interpola presentación sobre tiempo confirmado. No usar reloj de pared ni reiniciar tiempo al reaparecer. F3-01 fijará tick rate y correspondencia física; no asumir delta offline de 0,02 s.

El sobre NET añade sesión, época de misión y versión del objetivo a `CommandId(PlayerId, Sequence, Generation)`. Conservar secuencias del lector y generaciones recibidas: `AbilityService`, `InteractionService` y `PlayerLife` tienen generaciones propias; no asumir igualdad ni sustituir una obsoleta por la actual. Registrar `PlayerRef↔PlayerId` y `NetworkId↔EntityId`; no reutilizar identidades tras despawn.

Proponer RPC fiable InputAuthority→StateAuthority para habilidades, encolado hasta simulación; comparar con entrada por tick en F3-04/05 según CONTRATOS C-3. Verificar remitente, incluida identidad del jugador host. Asociar solicitud al frame de apuntado validado: `AbilityService` exige dot ≥0,9999. Origen desde pose host; raycast actual, alcance/oclusión, actividad, recarga y parámetros locales. Sin compensación histórica de cuerpos.

Ordenar comandos por tick de ejecución/jugador/secuencia. Cachear resultados aceptados **y rechazados** en ventana acotada por sesión/jugador/generación; duplicados devuelven resultado, anteriores a ventana se rechazan. Mantener la protección secuencial de `AbilityService`. Revalidar versión tras recuperación; limpiar colas al derribar, reiniciar o salir. Entrada ausente/foco perdido cancela E/R sin repetir flancos ni convertir cancelación en checkpoint. Cliente nunca aplica impulso/gravedad; sin replay del dominio compartido.

## 4. Sesión

Menú → creando/uniéndose → cargando → jugando → victoria → reinicio/salida. `FusionSessionGateway` crea Host o une Client por nombre de sesión; límite **dos incluyendo host**, con rechazo de tercero y validación de versión de contenido. H carga misión, registra avatares y publica época/estado inicial antes de aceptar acciones. Inicio/admisión según propuesta §7.

Victoria bloquea acciones, conserva simulación del mundo y no pausa con `Time.timeScale`. Reinicio coordinado por H recarga mediante gestión de escenas de Fusion, renueva época y servicios; nunca `SceneManager.LoadScene` unilateral.

D-014: sale cliente → retirar avatar, entrada, interacción y objetivo de IA; H continúa con progreso intacto. Sale H/pérdida de sesión → bloquear solicitudes, cerrar y volver al menú con aviso; sin migración. Fallos al crear/unirse y sala llena también limpian composición/listeners. Nueva conexión crea runner nuevo: [ciclo documentado](https://doc.photonengine.com/fusion/v2/manual/network-runner), pendiente de prueba.

## 5. Composición y adaptación mínima

`OnlineComposition` sustituye conjuntamente `OfflineSimulationDriver`, `OfflineTargetComposition` y `OfflineHudComposition`; nunca están activos con sus equivalentes online. Reutiliza sus enlaces a datos, servicios, registro, selector y presentadores; Networking no referencia `Fracture.Offline`, ni el dominio importa Fusion.

Orden global: consumir entradas/mover ambos; resolver solicitudes/interacciones; avanzar mundo y Centinela **una vez**; resolver derribos; `MissionDirector.EndStep` tras ambos; evaluar checkpoints/victoria; reaparecer con poses libres secuenciales. Conservar recargas y cajas válidas; recuperar fuera de zona mediante `BodyRecovery`, sin alterar `Physics.gravity`. Proxies solo proyectan snapshots/eventos, sin motor/IA/misión autoritativos. Estado persistente en propiedades replicadas; RPC solo no basta. Snapshot inicial sin sonidos históricos; deduplicar eventos por época/revisión/comando.

Puertos futuros, sujetos a delegación: yaw simulado y recolocación sin lector local obligatorio en `FpsMotor`; cámara solo visual; configuración runtime de jugador en `CapsulePoseWorld`; registro explícito de IDs en `ManipulationRegistry`; objetivos dinámicos/identidad del Centinela; cancelación de `RetryHold`; fuentes replicadas para `GravityGlowPresenter`/`SentinelStatePresenter`. Estos últimos hoy escuchan componentes concretos: no basta agregarles Fusion. Reutilizar reglas sin prometer integración sin cambios.

## 6. Riesgos y control del 20 nov

| Prioridad | Riesgo → mitigación |
|---|---|
| 1 | SDK ausente → F3-01 valida compilación, APIs y un único conductor físico antes de integrar. |
| 2 | Física con latencia/avatares sobre cajas → medir inicialmente autoridad única, Forecast desactivado y proxies cinemáticos; no declararlo suficiente. Evaluar addon/otra predicción separadamente, sin duplicar habilidades ni mezclar física automática/manual. |
| 3 | **R-2 de F1-01:** `FpsCameraPresentation.LateUpdate` escribe yaw del cuerpo → trasladarlo a simulación antes de F3-04. Predicción de avatar requeriría capturar/restaurar estado del motor, hoy no disponible. |
| 4 | Apuntado desfasado, IDs locales, comandos tardíos y doble restauración → correlación, versiones, dedupe y un paso global. |
| 5 | Reinicio unilateral, desconexión/foco y HUD obsoleto → épocas, limpieza y snapshots. |

**Prueba mínima propuesta, no ejecutada:** dos procesos/equipos, ambos caminan/corren/miran/saltan; alternan empuje y gravedad sobre una caja y combinan acciones. Registrar commit, configuración, RTT/pérdida, ticks/CommandId, aplicaciones host y capturas de ambos. Duplicar solicitud: exactamente una aplicación; comprobar vencimiento, recuperación y coincidencia de pose final con tolerancia fijada antes de medir. Repetir con latencia/pérdida inducidas y desconexiones D-014; cero errores bloqueantes. Si falla el 20 nov, Claude presenta recortes según D-027.

## 7. Aprobaciones de juego pendientes

1. **R común:** proponer que cualquiera reinicie a los 4 s o pulsando tras victoria, con aviso a ambos; confirmar efecto sobre compañero. Checkpoint al soltar tras ≥1,5 s y <4 s sigue individual, como `RetryHold`. Restringir reinicio al host cambiaría una regla visible.
2. **Inicio/entrada posterior:** proponer inicio al cargar H sin esperar; admitir segundo mientras juega, con snapshot y checkpoint inicial. Quien vuelve recibe identidad nueva, sin recuperar checkpoint anterior; rechazar entradas durante victoria/reinicio. Requiere confirmar experiencia.

**Técnicas para revisión/validación:** topología, transporte definitivo, tick rate, serialización, interpolación/predicción y addon. No reabrir D-014/D-016–018/D-023–026.

## 8. Orden de implementación

Todos los archivos nuevos siguientes van en `Assets/01_Scripts/Networking/`, con extensión `.cs`.

| Orden | ID y archivos propuestos | Salida verificable |
|---|---|---|
| 1 | F3-03: `FusionSessionGateway`, `OnlineComposition`, `FusionEntityRegistry`, `FusionState` | Crear/unirse, dos plazas, limpieza. |
| 2 | F3-04: `FusionInput`, `FusionPlayerMotor`, `FusionSimulationDriver`, `FusionSimulationClock`; GMP adapta `Gameplay/FpsMotor.cs` y `FpsCameraPresentation.cs` | Dos avatares; R-2 resuelto. |
| 3 | F3-05: `FusionAbilityGateway`, `FusionManipulableBody`; GMP adapta `Physics/ManipulationRegistry.cs` | Control del 20 nov; impulso único y recuperación. |
| 4 | F3-06: `FusionSentinel`, `FusionMissionState`, `FusionPlayerLife`, `FusionRetry`, `OnlineHudComposition`; AIA adapta `AI/SentinelController.cs`, GMP `Gameplay/RetryHold.cs`, `Physics/CapsulePoseWorld.cs` y fuentes de presentación | IA/misión, derribo, R y victoria comunes. |

Después de F3-01 y revisión: Claude crea assemblies, importa `.meta`, conecta escenas/prefabs y ejecuta pruebas. Esta propuesta no autoriza esos cambios ni altera registros.
