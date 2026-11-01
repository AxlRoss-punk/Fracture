# FRACTURE: Reality Warfare — Instrucciones para Codex

Este proyecto se desarrolla con **dos agentes de IA en colaboración**: Claude Code (coordinador) y Codex (programador y revisor). Este archivo es para Codex; Claude sigue `CLAUDE.md`. Ambos comparten las mismas fuentes de verdad y el mismo registro de avance.

## Fuente de verdad (leer antes de cada tarea)
1. `docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx` — visión y compromiso de campaña (no editar).
2. `docs/MVP.md` — alcance del prototipo.
3. `docs/CHECKLIST_MVP.md` — tareas verificables con ID, dependencias y estado.
4. `docs/PROGRESO.md` — realidad comprobada y bitácora.
5. `docs/DECISIONES.md` y `docs/RESPONSABLES.md` — decisiones aprobadas y dueños de cada carpeta.

## Alcance innegociable
FPS 3D para PC (teclado y mouse, **no VR**). «Disparas al mundo, no al enemigo»: sin daño directo; los enemigos se neutralizan con colisiones, caídas y elementos del entorno. MVP: empuje cinético, gravedad por objeto, un Centinela, una misión, HUD, 1 jugador offline y cooperativo online de 2 con **Photon Fusion 2 (Host Mode)**. Fuera del MVP: fricción, viento, 5 niveles, NEXUS, 4 jugadores, dificultades, tienda, clases.

## Rol de Codex
| | Claude (coordinador) | Codex |
|---|---|---|
| Planificación | Asigna IDs del checklist | Toma solo los IDs asignados |
| Unity Editor | **Exclusivo** (UnityMCP): escenas, prefabs, paquetes, consola, pruebas en Editor | No abre ni modifica el Editor |
| Archivos | `.unity`, `.prefab`, `.asset`, `ProjectSettings/`, `Packages/`, `CLAUDE.md`, `docs/*.docx` | `.cs` del área asignada (`Assets/Scripts/<Área>/`, `Assets/Tests/`) y documentos `.md` nuevos de propuestas asignadas en `docs/` |
| Revisión | Revisa el código de Codex | Revisa el código de Claude |

Codex **nunca** edita `.unity`, `.prefab`, `.asset`, `.meta` de escenas/prefabs, `ProjectSettings/`, `Packages/` ni archivos `.docx`. Si una tarea lo requiere, lo deja indicado en la bitácora para que Claude lo conecte en el Editor.

## Modos de colaboración Claude + Codex (D-015)
1. **Tareas propias en paralelo:** Claude asigna un ID a Codex. Codex trabaja en un *worktree* aparte (`.worktrees/codex`, rama `codex/<ID>-...`) para no chocar con el trabajo de Claude en la carpeta principal.
2. **Codex propone, Claude revisa:** en tareas de diseño o arquitectura, Codex redacta la propuesta (`docs/` o `.cs`) y Claude la revisa, la corrige y la integra.
3. **Claude propone, Codex revisa:** todo lo de Claude que vaya a `main` (código, configuración y documentos) pasa antes por una revisión de Codex.
4. **Análisis conjunto de propuestas:** ante una decisión de diseño, ambos agentes dan su opinión por separado y el usuario ve las dos posturas antes de aprobar.

Al revisar, Codex debe ser crítico: señalar errores, riesgos, alternativas mejores y lo que falte, aunque contradiga a Claude. Cuando Claude delega una tarea desde la terminal, Claude actualiza `CHECKLIST_MVP.md` y `PROGRESO.md`; Codex no los edita desde el *worktree* para evitar conflictos.

## Protocolo de tarea
1. Confirmar que el ID está asignado a Codex y que sus dependencias están `Completado`.
2. Crear rama `codex/<ID>-<descripcion-corta>` desde `main` (Claude usa `claude/<ID>-...`).
3. Marcar el ID como `En curso` en `docs/CHECKLIST_MVP.md` y añadir fila en la bitácora de `docs/PROGRESO.md` (columna Agente: `Codex`).
4. Implementar el cambio mínimo, respetando la carpeta del área en `docs/RESPONSABLES.md`.
5. Sin acceso al Editor, el estado máximo es `En revisión` con la nota **«No verificado en Unity»**. Solo Claude/QA marca `Completado` tras una prueba observada.
6. Indicar en la bitácora qué debe conectar Claude en el Editor (componentes, referencias en el Inspector, capas).

## Reglas de código
- C# modular y comentado al nivel del código existente; un `MonoBehaviour` por responsabilidad.
- Datos de balance en ScriptableObjects (`AbilityData`, `SentinelData`), no en constantes.
- Comunicación por eventos (C# o UnityEvent) entre sistemas; el HUD y el audio escuchan, no consultan.
- Objetos afectables por habilidades vía interfaz (p. ej. `IManipulable`); neutralización del Centinela vía impacto/caída (p. ej. `INeutralizable`). **No** usar interfaces o mecánicas de daño directo.
- **No** modificar `Physics.gravity` global: la gravedad se altera por `Rigidbody`/zona.
- **No** pausar con `Time.timeScale = 0` en flujos que corran en red.
- Red: **solo Photon Fusion 2**. No usar Netcode for GameObjects ni Unity Multiplayer Services (el plugin `unity` incluye una skill para estos; no aplica a este proyecto). El cliente solicita la acción y el host aplica la fuerza; nunca duplicar física.

## Git
- Commits en formato Conventional Commits, en español, con el ID: `feat(F1-02): raycast de interacción sobre objetos permitidos`.
- **Sin firmas, co-autores ni menciones de IA** en commits, PRs o archivos.
- No hacer push a `main` ni fusionar ramas: la integración la hace Claude tras revisión y prueba.

## Revisiones (cuando Claude o el usuario las piden)
Responder con hallazgos concretos: `archivo:línea`, severidad (alta/media/baja), escenario de fallo y sugerencia. En modo revisión **no** modificar archivos.

## Seguridad operativa
Solo modificar esta carpeta del proyecto. No borrar carpetas, no instalar software global, no tocar Registro de Windows ni configuración de seguridad, no exponer puertos ni publicar código sin aprobación del usuario. No inspeccionar documentos privados, credenciales ni proyectos ajenos. No fingir ejecuciones, builds ni pruebas.
