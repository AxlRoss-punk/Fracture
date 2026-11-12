# Relevo a Codex (2026-11-12) — tareas largas mientras se reinician los tokens de Claude

**Reglas (D-006, D-015, D-019, D-027, D-030):** Codex trabaja solo en su worktree `.worktrees/codex`, rama `codex/F4-relevo-...`. No opera Unity, no edita escenas, prefabs ni `.meta`, no toma decisiones de diseño (las deja como pregunta en su informe), no integra a `main` ni hace push. **No cambia propiedades `[Networked]`** (el ejecutable de prueba para dos equipos debe seguir siendo compatible). Informe corto (D-030) al final de este archivo o en `docs/HANDOFF_CODEX.md`. Responde en español. Todo lo que escriba lo valida Claude en Unity antes de integrarlo.

**Estado de partida:** rama `claude/F2-07-validacion`, commit `ea5928c`. F3 funcionalmente completa (falta la prueba de dos equipos, la hace el usuario); F4-01 (menú) y F4-02 (HUD en red) en pruebas. EditMode 858/858.

## Bloque A — Hallazgos pendientes de la revisión de Codex (código de red, sin Unity)
Archivos: `Assets/01_Scripts/Networking/Fusion/` y, solo si hace falta, `Assets/01_Scripts/Missions/MissionDirector.cs`. Cambios mínimos y cada uno con su comentario de origen.
1. **Victoria vs derribo en el mismo tick (D-017):** evaluar la victoria después de resolver derribos y Centinela, sin depender del orden de los componentes (`NetAbilities`, `NetLife`, `NetMissionState.AfterTick`).
2. **Cápsula real en la pose de reaparición (D-016):** `NetLife.PoseWorld` debe validar radio 0,5 y centro a 1,1 m sobre los pies.
3. **Disponibilidad hacia el Centinela recreado (D-026):** al recrear el Centinela en un reinicio, reenviar `SetTargetAvailable` de cada jugador antes de simular.
4. **Admisión (D-029):** cerrar la sala también durante un reinicio y rechazar conexiones pendientes al ganar (`NetMissionState`, `PlayerSyncCallbacks.OnPlayerJoined`).
5. **Época de tiempo:** que la misión reiniciada no recupere el cronómetro anterior (`MissionDirector.RestartMission` y `NetMissionState`).

## Bloque B — Pruebas EditMode (código puro, en `Assets/Tests/`)
- `SessionLaunch` (consumo único, nombre inválido, rol ninguno).
- Más casos de `MissionDirector.RestartMission` (doble reinicio, reinicio tras victoria, jugadores registrados conservados, salida cerrada).
- Cualquier lógica pura nueva del Bloque A que se pueda aislar.
Sin tocar `.asmdef` existentes salvo para añadir referencias imprescindibles (anotarlo).

## Bloque C — Documentos de la fase F4 (carpeta `docs/QA/F4/`)
- `PLAN_F4-04_BUILD.md`: lista de verificación para el ejecutable de Windows (escena inicial = `Menu_Principal`, escenas en build, App ID dentro, `Player.log`, resolución, cursor, salir).
- `PLAN_F4-05_AUDITORIA.md`: auditoría de consola, FPS (método del arnés de 3 ventanas de 60 s de F1/F2) y asignaciones faltantes; incluye una lista de revisión de referencias `null` por escena.
- `PLANTILLA_ACTA_F4-06.md`: acta de la demostración completa (1 jugador y 2 jugadores) con tabla de criterios del MVP (`docs/MVP.md`), evidencias y firmas.
- `REVISION_CODEX_F4-01-02.md`: revisión del código de `MainMenuController`, `SessionLaunch`, `ReturnToMenuHotkey`, `NetHud` y `SessionDebugMenu`.

## Bloque D — Propuesta de F4-03 (solo diseño, sin implementar)
`docs/QA/F4/PROPUESTA_F4-03.md`: lista de efectos y sonidos provisionales (empuje, gravedad, activación, derribo, victoria, menú), su origen (generados por código o `AudioClip.Create`, sin assets externos), dónde se dispararían y cómo se probarían. Claude la revisa antes de implementar.

## Orden y límite de tiempo
A → B → C → D. Si se agota el tiempo, dejar en el informe qué quedó hecho y qué no. Agotar el tiempo nunca autoriza integrar sin revisión.

## Informe de Codex
*(Codex rellena aquí: archivos, pruebas, qué no está verificado, preguntas de diseño.)*
