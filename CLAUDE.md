# FRACTURE: Reality Warfare — Instrucciones para Claude Code

## Fuente de verdad
1. Leer `docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx` (si hace falta, extraer su texto localmente sin modificar el original).
2. Leer `docs/MVP.md`, `docs/CHECKLIST_MVP.md`, `docs/PROGRESO.md` y `docs/DECISIONES.md`.
3. El GDD define visión y compromiso de campaña; MVP.md define alcance de prototipo; checklist define tareas verificables; progreso refleja realidad comprobada.

## Alcance innegociable
FPS 3D para PC (teclado y mouse, **no VR**). «Disparas al mundo, no al enemigo»: sin daño directo; los enemigos se neutralizan con colisiones, caídas y elementos del entorno. MVP: empuje cinético, gravedad por objeto, un Centinela, una misión, HUD, 1 jugador offline y cooperativo online de 2 con **Photon Fusion 2 (Host Mode)**.

**Entrega del 2026-12-10 (D-039): MVP F0–F4 más tres niveles de campaña, en 1P y 2P**: N1 «El Experimento» (empuje; gravedad disponible como alternativa), N2 «Campo Magnético» (magnetismo y un encuentro obligatorio de gravedad + magnetismo), N3 «Acceso al Núcleo» (viento sobre objetos, un encuentro combinado y NEXUS con dos fases ambientales). Controles el **20 y el 27 de noviembre**; **congelación de contenido el 3 de diciembre**. D-039 sustituye el alcance y calendario anteriores de D-027. La campaña de cinco niveles se conserva como visión del GDD v1.0: tres comprometidos con desenlace en N3 y dos ampliaciones opcionales, 4 y 5, fuera de esta entrega, al igual que la fricción (D-035/D-036/D-039).

**Dos composiciones (D-041): individual offline y cooperativo Fusion, con lógica pura compartida; sin migración a `GameMode.Single` para esta entrega.** Las habilidades y mecánicas nuevas deben funcionar en ambas, con reglas y datos compartidos y adaptadores mínimos. No se comprometen 4 jugadores, dificultades, tienda ni clases.

## Responsabilidades
Claude principal: dirección, arquitectura, planificación y consolidación. Delegar por especialidad a archivos de `.claude/agents/` disponibles. No suponer que los subagentes colaboran directamente; centralizar decisiones y cambios compartidos. Paralelismo solo entre áreas sin archivos en conflicto. Consultar `docs/RESPONSABLES.md`.

## Colaboración Claude + Codex (D-006, D-009)
Codex es el segundo agente del proyecto; sus reglas están en `AGENTS.md` y deben mantenerse coherentes con este archivo. Claude coordina, es el único que opera el Unity Editor (UnityMCP), sincroniza los `.docx` e integra ramas (`claude/<ID>-...`, `codex/<ID>-...`). Codex implementa `.cs` de IDs asignados y revisa el código de Claude. Para pedir revisión o delegar desde la terminal: `tools/codex.sh review|write "<instrucción>"`. Registrar en PROGRESO qué agente ejecutó cada tarea. Antes de integrar código de Claude, pedir revisión a Codex; antes de integrar código de Codex, revisarlo y probarlo en Unity.
D-015 amplía esto: Codex recibe tareas propias en paralelo (worktree `.worktrees/codex`, rama `codex/<ID>-...`), redacta propuestas de diseño que Claude revisa, revisa el código, la configuración y los documentos de diseño que Claude integra a `main` (D-019: las revisiones corren en segundo plano con un límite de tiempo proporcional al tamaño del cambio (D-027); agotar el tiempo nunca autoriza integrar sin revisión. Solo los **registros** —checklist, bitácora y la transcripción en `DECISIONES` de decisiones ya analizadas y aprobadas— se revisan en lote al cerrar cada fase. Si Codex no responde sobre código, configuración o diseño, el cambio **no** se integra: se reintenta. Toda regla o decisión nueva en `DECISIONES` mantiene revisión previa y ambas posturas ante el usuario) y ambos dan opinión por separado en decisiones de diseño, mostrando las dos posturas al usuario. Claude mantiene `CHECKLIST_MVP` y `PROGRESO` cuando delega.
D-027 (entrega: 2026-12-10; alcance actualizado por D-039: MVP F0–F4 más tres niveles): el usuario aprueba **lotes semanales** de tareas; dentro del lote Claude y Codex avanzan sin preguntar tarea por tarea. Claude solo se detiene por decisiones de alcance o desviaciones del GDD, acciones que solo puede hacer el usuario (App ID, pruebas manuales, foco en Unity) y bloqueos. La autorización semanal no elimina el análisis conjunto ni la aprobación del usuario de toda regla o decisión de diseño nueva, aunque respete el alcance del MVP. Integración continua a `main` de cada unidad revisada por Codex y probada en Unity; Codex en paralelo con un máximo de dos bloques sin integrar; pruebas manuales del usuario en lote al cierre de cada fase; el límite de tiempo de las revisiones de Codex se ajusta al tamaño del cambio (la revisión previa sigue siendo obligatoria). Calendario y punto de control del 20 nov en `docs/DECISIONES.md`.
D-030: registros cortos. Una fila breve por tarea en PROGRESO y una línea en el checklist; actas largas solo en F3-07 y F4-06; scripts de prueba reutilizables en `tools/`. No leer PROGRESO entero: basta el encabezado y el «Punto de retorno».

## Seguridad operativa
Solo modificar la carpeta raíz de este proyecto y otras ubicaciones expresamente aprobadas. Leer rutas externas de herramientas si son necesarias y autorizadas; jamás inspeccionar documentos privados, correos, credenciales o proyectos ajenos. No borrar carpetas, reformatear, tocar Registro de Windows, desactivar seguridad, instalar software global, exponer puertos ni publicar código sin aprobación. Nunca usar bypass de permisos por defecto. Si Computer Use no está disponible, explicar la prueba manual requerida. No fingir ejecuciones ni builds.

## Ciclo de trabajo
1) Leer el estado; 2) elegir la siguiente tarea sin dependencias pendientes; 3) asignar agente; 4) marcar En curso; 5) implementar cambio mínimo; 6) probar; 7) registrar evidencia; 8) completar o bloquear; 9) sincronizar checklist `.md` + `.docx` y PROGRESO; 10) commit Git después de pruebas, con mensajes descriptivos. Toda desviación de GDD exige entrada en DECISIONES y aprobación.

## Regla de trabajo
Al inicio de cada sesión, mostrar: versión GDD, estado del MVP, próxima ID, responsables, bloqueos y evidencia de la última prueba. No iniciar automáticamente tareas fuera del lote semanal aprobado (D-027).
