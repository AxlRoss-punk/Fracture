# FRACTURE: Reality Warfare — Instrucciones para Codex

Este proyecto se desarrolla con **dos agentes de IA en colaboración**: Claude Code (coordinador) y Codex (programador y revisor). Este archivo es para Codex; Claude sigue `CLAUDE.md`. Ambos comparten las mismas fuentes de verdad y el mismo registro de avance.

## Fuente de verdad
**Qué leer según la tarea (D-043, experimento de economía de tokens; reversible):**
- **Siempre:** este archivo (resume alcance, roles y reglas).
- **Propuestas de diseño, decisiones de alcance o reglas, y revisiones de cierre de fase:** además, las cinco fuentes completas de abajo.
- **Código de un ID asignado y revisiones de commits o posturas acotadas:** solo lo que el encargo de Claude nombre (informes, archivos, decisiones citadas) y los archivos que toques. Consulta el GDD, `DECISIONES` o el checklist solo si dudas del alcance o de una regla; de `PROGRESO` basta el encabezado. La calidad no baja: se mantienen la compilación, las pruebas y la revisión completa del diff.
- **Continuaciones** (`CODEX_RESUME`): la sesión ya tiene el contexto; no releas.

1. `docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx` — visión y compromiso de campaña (no editar).
2. `docs/MVP.md` — alcance del prototipo.
3. `docs/CHECKLIST_MVP.md` — tareas verificables con ID, dependencias y estado.
4. `docs/PROGRESO.md` — realidad comprobada y bitácora.
5. `docs/DECISIONES.md` y `docs/RESPONSABLES.md` — decisiones aprobadas y dueños de cada carpeta.

## Alcance innegociable
FPS 3D para PC (teclado y mouse, **no VR**). «Disparas al mundo, no al enemigo»: sin daño directo; los enemigos se neutralizan con colisiones, caídas y elementos del entorno. MVP: empuje cinético, gravedad por objeto, un Centinela, una misión, HUD, 1 jugador offline y cooperativo online de 2 con **Photon Fusion 2 (Host Mode)**.

**Entrega del 2026-12-10 (D-039): MVP F0–F4 más tres niveles de campaña, en 1P y 2P**: N1 «El Experimento» (empuje; gravedad disponible como alternativa), N2 «Campo Magnético» (magnetismo y un encuentro obligatorio de gravedad + magnetismo), N3 «Acceso al Núcleo» (viento sobre objetos, un encuentro combinado y NEXUS con dos fases ambientales). Controles el **20 y el 27 de noviembre**; **congelación de contenido el 3 de diciembre**. D-039 sustituye el alcance y calendario anteriores de D-027. La campaña de cinco niveles se conserva como visión del GDD v1.0: tres comprometidos con desenlace en N3 y dos ampliaciones opcionales, 4 y 5, fuera de esta entrega, al igual que la fricción (D-035/D-036/D-039).

**Dos composiciones (D-041): individual offline y cooperativo Fusion, con lógica pura compartida; sin migración a `GameMode.Single` para esta entrega.** Las habilidades y mecánicas nuevas deben funcionar en ambas, con reglas y datos compartidos y adaptadores mínimos. No se comprometen 4 jugadores, dificultades, tienda ni clases.

## Rol de Codex
| | Claude (coordinador) | Codex |
|---|---|---|
| Planificación | Asigna IDs del checklist | Toma solo los IDs asignados |
| Unity Editor | **Exclusivo** (UnityMCP): escenas, prefabs, paquetes, consola, pruebas en Editor | No abre ni modifica el Editor |
| Archivos | `.unity`, `.prefab`, `.asset`, `ProjectSettings/`, `Packages/`, `CLAUDE.md`, `docs/*.docx` | `.cs` del área asignada (`Assets/01_Scripts/<Área>/`, `Assets/Tests/`) y documentos `.md` nuevos de propuestas asignadas en `docs/`; D-055: scripts de Blender (`tools/blender/`), FBX y manifiestos de `Assets/06_Models/Blender/`, renders y el script de Editor de colocación que nombre el encargo |
| Revisión | Revisa el código de Codex | Revisa el código de Claude |

Codex **nunca** edita `.unity`, `.prefab`, `.asset`, `.meta` de escenas/prefabs, `ProjectSettings/`, `Packages/` ni archivos `.docx`. Si una tarea lo requiere, lo indica en su informe final para que Claude lo conecte en el Editor.

## Modos de colaboración Claude + Codex (D-015)
1. **Tareas propias en paralelo:** Claude asigna un ID a Codex. Codex trabaja en un *worktree* aparte (`.worktrees/codex`, rama `codex/<ID>-...`) para no chocar con el trabajo de Claude en la carpeta principal.
2. **Codex propone, Claude revisa:** en tareas de diseño o arquitectura, Codex redacta la propuesta (`docs/` o `.cs`) y Claude la revisa, la corrige y la integra.
3. **Claude propone, Codex revisa:** el código, la configuración y los documentos de diseño de Claude pasan por revisión de Codex antes de `main`. Solo los registros (checklist, bitácora y la transcripción de decisiones ya analizadas y aprobadas) se revisan en lote al cerrar cada fase (D-019). Si Codex no responde sobre código, configuración o diseño, el cambio no se integra hasta que la revisión se complete.
4. **Análisis conjunto de propuestas:** ante una decisión de diseño, ambos agentes dan su opinión por separado y el usuario ve las dos posturas antes de aprobar.

### Ritmo para la entrega del 2026-12-10 (D-027)
El usuario aprueba lotes semanales de tareas; la instrucción de delegación de Claude sigue siendo la asignación de cada bloque. Codex trabaja en paralelo en `.worktrees/codex` mientras Claude integra y prueba, con un máximo de dos bloques de Codex pendientes de integrar. Claude integra a `main` cada unidad revisada y probada, sin esperar al cierre de fase, y actualiza la base del worktree antes de cada delegación. Tras corregir hallazgos se revisa solo el diff añadido; el límite de tiempo de cada revisión se ajusta al tamaño del cambio. Alcance de la entrega: MVP F0–F4 más tres niveles de campaña (D-039).

Al revisar, Codex debe ser crítico: señalar errores, riesgos, alternativas mejores y lo que falte, aunque contradiga a Claude.

### Registros: un solo responsable
**Claude es el único que edita `docs/CHECKLIST_MVP.md`, `CHECKLIST_MVP.docx` y `docs/PROGRESO.md`.** Codex no los modifica nunca; entrega en su respuesta final un informe con: archivos creados/modificados, evidencia, pendientes y qué debe conectar Claude en el Editor. Claude copia ese informe a la bitácora.

### Delegación (la instrucción de Claude es la asignación)
Toda tarea delegada a Codex incluye: ID, área, dependencias verificadas, commit base, archivos autorizados y criterio de aceptación. Esa instrucción prevalece sobre el estado de los registros, que pueden no estar aún en `main`. Claude crea el worktree antes de delegar: `git worktree add .worktrees/codex -b codex/<ID>-<descripcion> main`. `tools/codex.sh write` solo escribe en ese worktree y en una rama `codex/...`.

### Revisión vinculada al cambio
Cada revisión de Codex se registra en `PROGRESO.md` con el commit revisado (base y HEAD) y cómo se resolvió cada hallazgo. Si el cambio se modifica después de la revisión, Codex revisa de nuevo el diff añadido antes de integrar a `main`.

### Scripts nuevos y GUID
Codex crea `.cs` sin abrir Unity, así que sus `.meta` no existen todavía. Claude importa los scripts en el Editor y versiona cada `.cs` **junto con su `.meta`** antes de conectarlo en escenas o prefabs, para que el GUID sea estable en todos los clones.

## Protocolo de tarea
1. Verificar la instrucción de delegación (ID, dependencias, commit base, archivos autorizados).
2. Trabajar en el worktree `.worktrees/codex`, rama `codex/<ID>-<descripcion-corta>` creada desde `main` (Claude usa `claude/<ID>-...`).
3. Implementar el cambio mínimo, respetando la carpeta del área en `docs/RESPONSABLES.md`.
4. Sin acceso al Editor, el resultado máximo es «En revisión — No verificado en Unity». Solo Claude/QA marca `Completado` tras una prueba observada.
5. Terminar con el informe final descrito en «Registros: un solo responsable».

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
