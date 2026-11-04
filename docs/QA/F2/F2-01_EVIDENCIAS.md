# F2-01 — Evidencias del Centinela (patrulla, detección y persecución)

**Criterio del checklist:** el Centinela realiza sus estados en escena.
**Diseño:** Claude (D-021). **Código:** Codex (`b0d5b23`, correcciones `fcf68ff`). **Escena, datos, prefab, integración y pruebas en Unity:** Claude (`bcdb3f3`, `611cd29` y siguientes). **Revisiones:** Claude sobre el código de Codex (2 medias y 1 baja, corregidas por Codex); Codex sobre la integración (`main..3b6fd3e`): sin hallazgos bloqueantes en la configuración, 1 media y 1 baja sobre esta evidencia (falta la salida de EditMode; espera de 1 s y causa del pico de velocidad no medidas), corregidas.

## Diseño (Claude, por delegación D-021)
| Estado | Comportamiento | Visor |
|---|---|---|
| Patrol | Recorre 4 puntos en ciclo a 2,5 m/s, espera 1 s en cada uno | Cian |
| Chase | Va a 3,8 m/s a la última posición vista del jugador | Rojo |
| Search | Va a la última posición conocida, espera 3 s y vuelve al punto de patrulla más cercano | Ámbar |

- Visión: 12 m, cono de 110°, 0,3 s de visión continua; a ≤ 2,5 m en cualquier dirección, inmediata. Siempre exige línea de visión: paredes, plataformas y cajas tapan (`SentinelData_Default`, máscara oclusora = todo salvo Ignore Raycast, Jugador y Centinela).
- Pierde al jugador tras 2,5 s sin verlo. El jugador camina a 4,21 m/s y corre a 6,10 m/s: puede escapar.
- Coop: con varios objetivos visibles persigue al más cercano.
- Nunca se atasca: da por llegado un destino si el NavMesh no le permite acercarse más (plataforma inaccesible, caja quieta sobre un punto) o, como red de seguridad, tras 15 s de viaje.
- Fuera de alcance: manipulación y neutralización (F2-02); derribo del jugador (F2-05); red (F3).

## Escena
- Capa `Centinela` (10). `NavMeshSurface` en `Entorno` (solo hijos, colliders físicos) con `NavMesh-Entorno.asset`. Rutas completas entre los 4 puntos de patrulla, el punto de aparición y la plataforma oeste (por la rampa); el fondo del foso es una isla aparte.
- `Caja_Manipulable.prefab` con `NavMeshObstacle` (carving solo si está quieta), para que el Centinela rodee las cajas en vez de arrastrarlas.
- `02_Prefabs/Enemigos/Centinela.prefab`: cápsula de 1,9 m, `Rigidbody` cinemático (preparado para F2-02), `NavMeshAgent`, `SentinelController` (`EntityId` 1000, fuera del rango de las cajas, que el registro numera desde 1) y `SentinelStatePresenter`. Puntos de patrulla y objetivo como overrides de la escena. Conectado al `OfflineSimulationDriver` (`_sentinels`), que lo avanza en el paso fijo después del mundo.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-03)
**307/307** (196 anteriores + 111 nuevas de `SentinelBrainTests`, `SentinelSensorTests` y `SentinelDataTests`): resumen de UnityMCP y lista completa de pruebas en `evidencias/02_F2-01_EditMode_307.txt` (HEAD `3b6fd3e`). Codex compiló y ejecutó 131 casos puros fuera de Unity antes de entregar.

## 2. Prueba en la escena real (modo Play, evidencia cruda en `evidencias/01_F2-01_play_estados.txt`)
| Caso | Esperado | Observado | Resultado |
|---|---|---|---|
| Patrulla | Ciclo P0→P1→P2→P3→P0, espera 1 s | 5 llegadas a distancia 0,00; P0→P1 9,74 s (8,8 s de recorrido + 1 s) | Correcto |
| Detección a 8 m dentro del cono | 0,3 s | 16 ticks = **0,32 s** | Correcto |
| Persecución | 3,8 m/s | Máximo **3,80 m/s**; se detiene a 0,84 m (centro a centro) | Correcto (ver nota) |
| Pérdida de vista | Search tras 2,5 s; espera 3 s; punto más cercano | **2,52 s**; Patrol 3,28 s después hacia P0 (el más cercano) | Correcto |
| Proximidad a 2 m por detrás | Inmediata | **1 tick (0,02 s)** | Correcto |
| Jugador tras `Muro_Cobertura` | No detecta | 40 s: 1551 frames en rango y cono, 0 con línea libre; siempre Patrol | Correcto |
| Jugador sobre `Plataforma_Este` (inaccesible) | No se atasca | Persigue, pierde la vista al pie de la plataforma, Search hasta el extremo navegable (6; −9) y Patrol a los 4,28 s | Correcto |
| `Caja_Grande` quieta sobre P2 | No se atasca ni empuja la caja | Da P2 por alcanzado a 1,50 m (borde de la caja + radio) y sigue hacia P3; tramo hacia P2 de 7,18 s; caja inmóvil (v = 0). El registro no marca el inicio de la parada, así que la espera de 1 s en este caso no queda medida (la espera sí está cubierta por las pruebas EditMode y por la patrulla normal) | Correcto (no se atasca) |

Consola: 0 errores y 0 advertencias. Arranque con el prefab: controlador activo, Patrol, sobre el NavMesh.

**Notas:**
- Se detiene a 0,84 m del jugador y no a 1,2 m (frenado del `NavMeshAgent`): llega al contacto sin atravesarlo (0,45 + 0,35 = 0,80 m). Encaja con F2-05, donde el contacto derribará al jugador.
- Velocidad máxima medida en patrulla: 2,68 m/s frente a 2,5 configurados. Solo se registró el máximo; la causa (hipótesis: corrección de dirección del `NavMeshAgent`) y su efecto en el balance no están medidos. Se revisa con muestras completas en F2-03/F2-07 junto con B-1/B-2.
- Dos avisos «sin completar» del registro crudo son falsos avisos del guion de Claude (explicados en la cabecera del archivo).

## 3. Prueba manual del usuario
Pendiente.

## Cambio posterior (F2-03)
En F2-03 (`ee1e7fd`) se desactivó la evasión de obstáculos del `NavMeshAgent` del Centinela. La regresión de este comportamiento (rodeo de cajas quietas, detección, persecución, búsqueda y recuperación) está en `docs/QA/F2/F2-03_EVIDENCIAS.md` §3 ter y `evidencias/12`. Riesgo conocido B-3: arrastra una caja suelta que le queda justo delante.
