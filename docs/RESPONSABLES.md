# ÁREAS Y RESPONSABLES

| Agente | Rol | Archivos principal/es | Entrega | No puede hacer |
|---|---|---|---|---|
| Coordinador (sesión principal) | Alcance, arquitectura, merges, Git, doc | `CLAUDE.md`, `docs/*`, `ProjectSettings/` | Informe, integración y cambios aprobados | Reescribir GDD unilateralmente |
| game-design | Campaña, pruebas de creatividad, niveles | `Assets/00_Scenes/`, `docs/LevelDesign/` | Layout y variantes solo/combinado | Cambiar contrato de red |
| gameplay-physics | FPS, input, habilidades, Rigidbodies | `Assets/01_Scripts/Gameplay/`, `Assets/01_Scripts/Physics/` | Código autónomo verificable | Implementar bypass para red |
| multiplayer-fusion | Photon, lobby, autoridad, sincronización | `Assets/01_Scripts/Networking/` | 2 jugadores y pruebas | Cambiar física global arbitrariamente |
| enemy-ai | Centinela, daño ambiental, objetivos | `Assets/01_Scripts/AI/`, `Assets/01_Scripts/Missions/` | Comportamientos y condiciones de misión | Modificar permisos sistema |
| interface-audio | Menú, HUD, VFX/SFX simples | `Assets/01_Scripts/UI/`, `Assets/02_Prefabs/UI/`, `Assets/07_Sprites/`, `Assets/05_Audio/` | Interfaz accesible y feedback | Añadir dependencias de pago |
| qa-integration | Test plan, pruebas, defectos y evidencias | `Assets/Tests/`, `docs/QA/` | Matriz de pruebas/evidencia | Autocertificar tareas no probadas |

Los agentes documentan propuestas de cambio fuera de su área para que el Coordinador haga el merge. Nunca dos agentes editan el mismo archivo a la vez.

## Ejecutores de IA (D-006)
Los roles anteriores son áreas de trabajo; cada tarea la ejecuta **Claude** (con el subagente del área) o **Codex**, y se registra en la columna Agente de `PROGRESO.md` (p. ej. `Claude/gameplay-physics`, `Codex`).

| Ejecutor | Puede editar | No puede editar | Ramas |
|---|---|---|---|
| Claude (coordinador) | Todo el proyecto; exclusivo: Unity Editor, `.unity`, `.prefab`, `.asset`, `.meta`, `ProjectSettings/`, `Packages/`, `CLAUDE.md`, `docs/*.docx`, `docs/CHECKLIST_MVP.md`, `docs/PROGRESO.md` | GDD sin aprobación | `claude/<ID>-...` |
| Codex | `.cs` del área del ID asignado, `Assets/Tests/`, documentos `.md` nuevos de propuestas asignadas en `docs/` (desde `.worktrees/codex`) | Escenas, prefabs, assets, `.meta`, `ProjectSettings/`, `Packages/`, `.docx`, `CLAUDE.md`, `CHECKLIST_MVP` y `PROGRESO` (los actualiza Claude con el informe de Codex) | `codex/<ID>-...` |

Revisión cruzada (D-015): todo lo de Claude que entra a `main` (código, configuración y documentos) lo revisa Codex (`tools/codex.sh review`), registrando el commit revisado; el trabajo de Codex lo revisa Claude y, si es código, lo importa y prueba en Unity antes de integrarlo.
