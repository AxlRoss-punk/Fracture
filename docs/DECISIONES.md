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

## Propuestas pendientes de aprobación
| ID | Fecha | Cambio propuesto | Motivo | Riesgo | Aprobado (sí/no) |
|---|---|---|---|---|---|
