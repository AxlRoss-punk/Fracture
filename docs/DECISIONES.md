# REGISTRO DE DECISIONES

- D-001 (2026-10-29): fuente de verdad del producto es GDD v1.0.
- D-002 (2026-10-29): MVP = 1 arena, 1 misión, solo + 2 jugadores online, empuje + gravedad, 1 enemigo, objetivos y HUD mínimo.
- D-003 (2026-10-29): cinco niveles, cuatro habilidades y NEXUS = campaña completa, no condición de cierre de MVP.
- D-004 (2026-10-29): soporte 3–4 jugadores, tres dificultades, armas/mapas extra = ideas internas no incluidas en compromisos del GDD inicial.
- D-005 (2026-10-29): ninguna instalación, acceso externo o modificación del sistema sin revisión del usuario.
- D-006 (2026-11-01, aprobada por el usuario): desarrollo colaborativo Claude + Codex. Claude coordina, opera en exclusiva el Unity Editor (UnityMCP), sincroniza `.docx` e integra ramas; Codex implementa `.cs` de IDs asignados y revisa el código de Claude. Reglas de Codex en `AGENTS.md`; ramas `claude/<ID>-...` y `codex/<ID>-...`.
- D-007 (2026-11-01, aprobada): plugins de Claude Code a nivel de proyecto: `unity` (skills oficiales de Unity, revisado: solo skills, sin hooks ni MCP), `context7` (documentación actualizada de Photon Fusion 2 / Unity) y `csharp-lsp` (requiere `dotnet tool install --global csharp-ls`, ejecutado por el usuario). Plugin `unity` también instalado en Codex. No se usa la skill `caveman` en ninguna versión.
- D-008 (2026-11-01, aprobada): repositorio Git con identidad `AxlRoss <axl.univa@gmail.com>`, Git LFS para binarios y UnityYAMLMerge (Smart Merge) para escenas/prefabs; remoto en la cuenta de GitHub `AxlRoss-punk`. Commits sin firmas ni menciones de IA.
- D-009 (2026-11-01, aprobada): Claude puede invocar a Codex desde la terminal (`tools/codex.sh review|write`) para revisiones cruzadas y delegación de tareas asignadas. Prueba inicial en solo lectura: correcta.
- D-010 (2026-11-01, confirmada por el usuario; resuelve P-005): el proyecto **no** requiere cascos ni lentes de RV. Basta con un juego 3D jugado con periféricos (teclado y mouse), tal como define el GDD. Sin cambios de alcance, controles ni interfaz.
- D-011 (2026-11-01, aprobada; P-001): fallo = jugador derribado (alcanzado por el Centinela o caída al vacío), sin barra de vida; reaparece en el último checkpoint. Se conservan los estabilizadores activados; el host restaura objetos de misión fuera de zona y la patrulla del Centinela. En coop cada jugador reaparece por separado; no hay reinicio global.
- D-012 (2026-11-01, aprobada; P-002): el Centinela es objetivo válido de empuje y gravedad, además de poder ser golpeado por objetos lanzados.
- D-013 (2026-11-01, aprobada; P-003): F1-01 incluye correr (redacción alineada con GDD 4.2 y MVP.md).
- D-014 (2026-11-01, aprobada; P-004): si sale el cliente, el host continúa solo; si sale el host, el cliente vuelve al menú con aviso. Implementación a confirmar en F3-02.
- Nota: D-011 a D-014 precisan el GDD v1.0 sin contradecirlo (GDD 4.4, 4.6, 9); no requieren editar el GDD.
- D-015 (2026-11-01, aprobada por el usuario; amplía D-006): colaboración activa Claude + Codex en cuatro modos: tareas propias de Codex en paralelo (worktree `.worktrees/codex`), Codex propone y Claude revisa, Claude propone y Codex revisa todo lo que entra a `main` (código, configuración y documentos), y análisis conjunto de decisiones de diseño con ambas posturas visibles para el usuario.
- D-016 (2026-11-01, aprobada por el usuario; resuelve P-007): checkpoint por jugador. Si aún no alcanzó ninguno, reaparece en la posición inicial; se usan poses seguras alternativas para no superponer cuerpos. Propuesta conjunta de Codex y Claude.
- D-017 (2026-11-01, aprobada por el usuario; resuelve P-008): en coop hay victoria cuando un jugador activo llega a la salida con ambos estabilizadores activos, sin esperar al compañero (evita bloqueos por derribo o desconexión, D-014). Propuesta conjunta de Codex y Claude.
- D-018 (2026-11-01, aprobada por el usuario; resuelve P-006): un Centinela ya neutralizado **permanece neutralizado** cuando un jugador derribado reaparece; es progreso del jugador, como un estabilizador activado. Solo vuelve a patrulla un Centinela que estaba persiguiendo al derribado (precisa D-011). Propuesta conjunta de Codex y Claude.

## Propuestas pendientes de aprobación
| ID | Fecha | Cambio propuesto | Motivo | Riesgo | Aprobado (sí/no) |
|---|---|---|---|---|---|
| P-001 | 2026-11-01 | Fallo = jugador derribado (alcanzado por el Centinela o caída al vacío), sin barra de vida; reaparece en el último checkpoint; se conservan los estabilizadores activados y se restauran objetos de misión perdidos y la patrulla del Centinela; en coop cada jugador reaparece por separado con restauración aplicada por el host | MVP pide fallo/reintento pero no define la condición (F0-01 §5) | Bloquea F2-01 y F2-05 hasta decidir | Sí — 2026-11-01 |
| P-002 | 2026-11-01 | El Centinela es objetivo válido de empuje y gravedad, además de poder ser golpeado por objetos lanzados | GDD 4.4 lo permite; da dos soluciones naturales para F2-03 | Requiere alternar NavMesh y física en el Centinela (F2-02) | Sí — 2026-11-01 |
| P-003 | 2026-11-01 | Incluir «correr» en F1-01 (redacción) | GDD 4.2 y MVP.md ya lo incluyen | Ninguno; no cambia alcance | Sí — 2026-11-01 |
| P-004 | 2026-11-01 | Si sale el cliente, el host continúa solo; si sale el host, el cliente vuelve al menú con aviso | MVP pide probar desconexión sin definir resultado | A confirmar en F3-02 según Host Mode | Sí — 2026-11-01 |
| P-005 | 2026-11-01 | Confirmar con el docente que un FPS de PC (no VR) es válido para la materia Realidad Virtual | GDD indica «Materia: Realidad Virtual» pero define teclado y mouse | Si exige VR, cambia controles, UI y red: decidir antes de F1-01 | Sí — resuelta 2026-11-01, ver D-010 |
| P-006 | 2026-11-01 | Un Centinela ya neutralizado **no** vuelve a patrullar cuando un jugador derribado reaparece; solo vuelve a patrulla si estaba persiguiendo al derribado (intención de P-001 en REVISION_ALCANCE §5). Codex y Claude de acuerdo tras análisis conjunto | D-011 no lo precisa (CONTRATOS.md §10.3) | Bloquea F2-05 | Sí — 2026-11-01, ver D-018 |
| P-007 | 2026-11-01 | Checkpoint por jugador (posición inicial si no alcanzó ninguno) con poses seguras alternativas. Codex y Claude de acuerdo | Reaparición individual de D-011 | Bloquea F2-05 | Sí — 2026-11-01, ver D-016 |
| P-008 | 2026-11-01 | Victoria en coop cuando un jugador activo llega a la salida con ambos estabilizadores activos, sin esperar al compañero. Codex y Claude de acuerdo | Evitar bloqueos por derribo o desconexión (D-014) | Bloquea F2-04 y F2-05 | Sí — 2026-11-01, ver D-017 |
