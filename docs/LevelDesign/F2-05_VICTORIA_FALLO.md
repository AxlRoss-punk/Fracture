# F2-05 — Victoria, fallo y reinicio desde checkpoint (escena `Mision_Laboratorio`)

**Criterio del checklist:** se completa y se reintenta solo, sin callejones sin salida.
**Diseño:** síntesis de Claude (D-021) a partir de dos posturas independientes (D-015, `F2-05_POSTURAS.md`); las dos reglas nuevas visibles para el jugador las aprobó el usuario (D-025). Reglas de base ya aprobadas: D-011, D-014, D-016, D-017 y D-018.

## Derribo (D-011)
| Regla | Decisión | Origen |
|---|---|---|
| Alcanzado por el Centinela | Solo un Centinela que **persigue a ese jugador** (Chase), a ≤ **1,2 m** en horizontal entre centros, con solape vertical (diferencia de altura < 1,5 m) y línea de visión. Manipulado o neutralizado nunca derriba. Valor en `SentinelData` | Ambos; 1,2 m entre el 1,0 de Claude y el 1,3 de Codex (el Centinela se detiene a ~0,84 m, F2-01) |
| Caída al vacío | Centro del jugador dentro de `Zona_Caida` (fondo del foso), o fuera de los límites laterales de `VolumenJugable`, o por debajo de y = −1. Un salto normal no cuenta | Ambos |
| Durante el derribo | **1,5 s** (dato). Sin movimiento, habilidades ni interacción (se corta el progreso de E); deja de ser objetivo del Centinela; los efectos ya aplicados a cajas siguen su curso; aviso «Derribado — reapareciendo…». Un único `PlayerDowned` por derribo | Ambos; 1,5 s de Claude (Codex: 1 s) |

## Checkpoints (D-016)
- **Inicio** (implícito) y **Norte**: volumen que cubre todo el suelo norte pasado el foso (x = ±15, z = 9,5–15; incluye el nicho de salida, lo que no tiene efecto: al llegar a la salida con 2/2 la misión termina). Se alcanzan al entrar estando activo; cada jugador guarda el suyo (`CheckpointReached` individual). Activar un estabilizador no es checkpoint (ambos).
- Poses: **tres por checkpoint** (Codex), con orientación hacia el interior, apoyo y holgura para la cápsula. Norte en el noroeste, ≈ (−8; 0; 13), (−10; 0; 13) y (−12; 0; 13), a más de 12 m de todos los puntos de patrulla (Codex proponía el noreste, ≈ (11; 0; 10), pero queda a 10,6 m de P2, dentro del alcance de visión del Centinela).
- Pose ocupada: se prueban las demás del checkpoint y luego las del Inicio; si ninguna está libre, se reintenta cada paso mostrando «Reaparición bloqueada — mantén R 4 s para reiniciar». Nunca se superponen cuerpos (Codex).

## Reaparición (D-011, D-018)
- Se conservan estabilizadores activados y Centinelas neutralizados.
- Cajas: solo las que estén fuera de la zona, como ya hace F1-05; las válidas no se tocan.
- Centinela: si perseguía o buscaba al jugador derribado (y no está neutralizado ni persiguiendo a otro), olvida el objetivo y vuelve a patrullar.
- **Gracia de 1,5 s** frente al alcance del Centinela tras reaparecer (dato), señalizada en el HUD; no protege del vacío (Codex). **Actualizado por D-026 (2026-11-06):** la gracia dura 3 s y también impide la detección.
- Se limpian velocidades, entrada pendiente y orientación; se invalidan comandos anteriores (generación); las recargas de habilidades se mantienen; `PlayerRespawned` al quedar activo.

## Victoria (D-017)
- Se evalúa **cada paso**: un jugador Activo dentro de `Zona_Salida` con la salida abierta → `MissionCompleted`, una sola vez. Se resuelven los derribos antes que la victoria (Codex). Funciona aunque el jugador ya estuviera dentro al activarse el segundo estabilizador.
- Al ganar: se bloquean movimiento, habilidades, interacción, derribos y reapariciones pendientes; se libera el cursor; aparece «Misión completada», el tiempo empleado y «Pulsa R para jugar de nuevo» (recarga la escena: 0/2, checkpoints vacíos, cajas y Centinela iniciales).

## Reglas nuevas aprobadas por el usuario (D-025)
1. **El Centinela neutralizado deja de bloquear al jugador y a sus rayos** (interacción y habilidades): sigue visible y en su sitio, y las cajas y el entorno siguen chocando con él (Codex). Motivo: su cuerpo no se puede mover y podría tapar la rampa o un estabilizador.
2. **Tecla R de emergencia:** mantener R **1,5 s** devuelve al último checkpoint conservando el progreso (Claude); mantener R **4 s** reinicia la misión completa (Codex). Tras la victoria, pulsar R reinicia.

## Orden en el paso fijo del conductor offline
Motor y habilidades de los jugadores activos → mundo (registro físico) y Centinelas → derribos (neutralización antes que alcance) → interacción, checkpoints y victoria → reapariciones vencidas y R mantenida. El mundo y los temporizadores siguen durante el derribo; no se pausa `timeScale` (Codex).

## Arquitectura (síntesis; firmas al implementar)
- **Contracts:** `CheckpointId`, estado del jugador (Activo/Derribado), causa de derribo, eventos `PlayerDowned`, `CheckpointReached`, `PlayerRespawned`, `MissionCompleted`.
- **Gameplay:** estado de vida del jugador (derribo, gracia, generación), reglas puras de caída, lectura de R mantenida.
- **AI:** evidencia de alcance (Chase hacia ese objetivo + distancia + visión) y orden de olvidar al objetivo y volver a patrullar; ignorar objetivos derribados; capa de cuerpo neutralizado.
- **Missions:** checkpoints (volúmenes y poses), checkpoint por jugador, victoria cada paso, `MissionCompleted`.
- **Physics:** comprobación de pose libre (solape de cápsula).
- **Offline:** orden del paso fijo, reaparición, recarga de escena.
- **UI:** avisos de derribo, gracia y reaparición bloqueada; pantalla de victoria; progreso de R.
- **F3:** conductor de Fusion, autoridad del host, réplica de estado, reinicio común autorizado por el host, desconexiones (D-014).

## Verificación
- EditMode: umbrales de alcance (distancia, altura, pared), estados excluidos, caída, eventos únicos, generaciones obsoletas, poses ocupadas, checkpoint por jugador, prioridad derribo/victoria, victoria con el jugador ya dentro, gracia, R 1,5 s / 4 s.
- Play: derribo por persecución real y por el foso; reaparición en Inicio y Norte; estabilizadores conservados; Centinela que perseguía vuelve a patrullar y uno neutralizado sigue igual (y no bloquea); victoria en ambos órdenes; R desde un sitio atrapado; recarga tras ganar; regresión de `Sandbox_Laboratorio`; consola limpia.
- Usuario: prueba manual.
