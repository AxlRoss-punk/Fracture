# PROGRESO — FRACTURE: REALITY WARFARE

**GDD referenciado:** v1.0 (`docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx`)  
**Checklist maestro:** `docs/CHECKLIST_MVP.md` y su copia Word  
**Fecha:** 2026-11-02  
**Estado real:** fase F0 completa; F1-01 completada: el jugador camina, corre, mira y salta en la escena sandbox (probado en Unity y por el usuario).  
**Siguiente tarea:** F1-02 (interacción/raycast sobre objetos permitidos)  
**Bloqueos:** falta App ID de Photon Fusion 2 (acción del usuario, antes de F3-01). Ninguna propuesta pendiente (P-001 a P-008 resueltas: D-010 a D-018).

## Resumen de avance
- MVP (F0–F4): 7 tareas completadas (fase F0 y F1-01).
- Campaña ampliada (F5): 0 tareas completadas.
- Último commit comprobado: ver la columna Commit de la bitácora (cierre de F0 en la rama `claude/F0-05-escena-sandbox`).

## Sesión actual
- Tarea activa: ninguna (fase F0 cerrada; revisión en lote de registros F0 por Codex aplicada)
- Responsable: Claude (coordinación y Editor); Codex (revisión y propuestas)
- Archivos modificados: ver bitácora; evidencias de F0 en `docs/QA/F0/`
- Pruebas ejecutadas: ver bitácora y `docs/QA/F0/EVIDENCIAS.md`
- Riesgos: R-2 de F1-01 (yaw escrito por la presentación) debe resolverse antes de F3-04; R-1 (interpolación visual) vigilado; Fusion 2.1.3 sin probar en el proyecto (F3-01).

## Bitácora (agregar entradas con fecha y hora)
| Fecha | Tarea ID | Agente | Cambios reales | Pruebas/evidencia | Estado | Commit |
|---|---|---|---|---|---|---|
| 2026-10-29 | Inicial | Director | Preparación del paquete de planificación | Sin pruebas Unity | Pendiente | — |
| 2026-11-01 | Configuración (D-006 a D-009) | Claude | Kit copiado a `D:\RV\Fracture`; UnityMCP configurado; plugins `unity`, `context7`, `csharp-lsp` (proyecto); `AGENTS.md`, `tools/codex.sh`; repo Git con LFS y Smart Merge | `claude mcp get UnityMCP` = Connected; consulta de prueba a Codex en solo lectura respondió correctamente; Unity 6000.5.6f1, Git 2.55, .NET 10.0.401 detectados | Completado | commit inicial |
| 2026-11-01 | F0-01 | Claude (revisión: Codex) | `docs/REVISION_ALCANCE.md`: alcance MVP confirmado sin cambios, exclusiones clasificadas, coherencia entre documentos verificada; 5 ambigüedades registradas como P-001..P-005 | Codex revisó en solo lectura y reportó 5 observaciones (exclusiones demasiado absolutas, balance como opcional, estado restaurado en P-001, estado `.md`/`.docx` durante la tarea, propuestas sin registrar); todas aplicadas | Completado | rama `claude/F0-01-revision-alcance` |
| 2026-11-01 | P-001 a P-005 | Usuario / Claude | Aprobadas y registradas como D-010 a D-014; F1-01 reformulada para incluir correr (checklist `.md` y `.docx`) | Validación XSD del `.docx` actualizado: PASSED | Completado | main |
| 2026-11-01 | F0-02 | Claude | `docs/ENTORNO.md`: versiones de Unity, Hub, CLI, licencia, VS Code y extensiones, .NET, csharp-ls, Git/LFS, gh, Python/uv, UnityMCP, Codex y hardware; compatibilidad de Photon Fusion 2.1.3 con Unity 6000.5 | Comandos de versión ejecutados en terminal; `claude mcp get UnityMCP` = Connected; notas de versión oficiales de Photon (build 2159: «Fixed: SDK compilation and compatibility with Unity 6000.5») | Completado | rama `claude/F0-02-diagnostico-entorno` |
| 2026-11-01 | F0-03 | Claude | Proyecto Unity 6000.5.6f1 con plantilla Universal 3D (URP) en la raíz del repo; paquete Unity MCP v10.2.0; carpetas por área; contenido tutorial eliminado; UnityMCP pasado a `.mcp.json` | Batch: código 0, 0 errores. Editor con ventana: 0 errores, 0 advertencias. Error de `.urtshader` por ruta larga resuelto regenerando `Library` | Completado | rama `claude/F0-03-proyecto-unity` |
| 2026-11-01 | D-015 | Claude (revisión: Codex) | Colaboración activa en 4 modos: `AGENTS.md`, `CLAUDE.md`, `RESPONSABLES.md`, `DECISIONES.md`; `tools/codex.sh write` restringido al worktree `.worktrees/codex`; hallazgos de Codex sobre F0-03 anotados en `ENTORNO.md` §5 | Revisión Codex de `772fae5..843fa01` + config F0-03: 10 hallazgos (2 altos). D-015: 5 corregidos en 94d78d8 y re-revisión de `843fa01..94d78d8`: los 5 resueltos, sin hallazgos nuevos. F0-03: `runInBackground` y limpieza de paquetes pendientes (requieren Editor/aprobación); Physics Addon → F3; Smart Merge → F0-04; App ID → F3-01 | Completado | rama `claude/D-015-colaboracion` |
| 2026-11-01 | F0-04 | Claude (revisión: Codex) | `docs/GIT.md`, `tools/setup-git.sh` (LFS + UnityYAMLMerge `-h -p --force --fallback none`); `.gitignore`/`.gitattributes` ampliados; migración automática de 4 assets de URP/Package Manager versionada | `git check-ignore` de Library/Temp/Logs/obj/Build; 0 archivos de Library en el índice; primer commit de configuración 1b5c949. Mezcla real en clon temporal: ediciones contiguas en `PC_RPAsset.asset` mezcladas solas (exit 0; control sin driver exit 1); mismo valor = conflicto (exit 1) sin colgarse. Revisión Codex `ed05ca5..8a9eff9`: 7 hallazgos (1 alto); re-revisión `8a9eff9..a45105f`: todos resueltos (App ID → F3-01) | Completado | rama `claude/F0-04-git` |
| 2026-11-01 | F0-06 | Codex (propuesta) + Claude (revisión) | `docs/CONTRATOS.md`: carpetas/responsables F1–F4, assemblies sin ciclos, interfaces (`IManipulable` solo lectura, `IManipulationWorld`, `INeutralizable` por evidencia, `IInteractable`, `IPlayerMotor`…), datos, eventos y autoridad offline/Host Mode; §10 con ajustes C-1 a C-4; mapa de responsables en PROGRESO | Delegación a Codex en worktree (commit b9dca92, hecho por Claude porque el sandbox bloqueó `index.lock`). Revisión de Claude 88b1e8c; revisión de Codex a la revisión: 4 ajustes aceptados con matices, 2 hallazgos medios, Codex cambió su postura en P-006; correcciones e0188ce; re-revisión `88b1e8c..e0188ce`: todo resuelto. Primera re-revisión colgada >10 min y relanzada con límite de 5 min | Completado | ramas `codex/F0-06-contratos`, `claude/F0-06-revision` |
| 2026-11-01 | P-007, P-008 | Usuario / Claude | Aprobadas como D-016 (checkpoint por jugador) y D-017 (victoria coop con un jugador en la salida). P-006 sigue pendiente | Revisión de Codex `c32b1d1..1fb5085`: sin hallazgos | Completado | rama `claude/D-016-D-017` |
| 2026-11-01 | P-006 | Usuario / Claude | Aprobada como D-018: el Centinela neutralizado permanece neutralizado al reaparecer un jugador. Ya no quedan propuestas pendientes | Revisión de Codex de `9fbb733..5cd224b` **no completada** (se colgó 5 min); integrada sin revisión previa y cubierta por la revisión en lote de F0 (2026-11-02) | Completado | rama `claude/D-018` |
| 2026-11-01 | D-019 + configuración | Claude (revisión: Codex) | D-019 (revisión por relevancia; corregida tras 1 hallazgo alto y 1 medio de Codex); retirados 5 paquetes sin uso (54 registrados); `runInBackground: 1` vía UnityMCP; `tools/codex.sh` desactiva `unityMCP` para Codex; Unity Hub corregido (la copia temporal estaba registrada como «Fracture») | Unity con el proyecto correcto: 54 paquetes, 0 errores y 0 advertencias en consola (`read_console` por UnityMCP); Codex confirma que no ve herramientas de Unity; revisiones Codex `f55b71a`, `ca11a5d`, `0765445` sin pendientes | Completado | rama `claude/limpieza-paquetes` |
| 2026-11-02 | F0-05 | Claude (revisión: Codex) | `Assets/Scenes/Sandbox_Laboratorio.unity` con materiales de prototipo (`Assets/Materials/Prototipo`): suelo 30x30 con foso 6x6 contenido y trigger `Zona_Caida`, paredes, muro de cobertura, Plataforma_Oeste (2 m, con rampa) y Plataforma_Este (3 m), 5 cajas con Rigidbody, cámara, luz, `PuntoAparicion_Jugador_A/B` | UnityMCP: reapertura desde disco con todo el contenido, `ComputePenetration` sin superposiciones, raycast por el foso atraviesa `Zona_Caida` antes del fondo, consola 0 errores/0 advertencias, captura de vista general revisada. Codex `be7678a..b906ff6`: 3 riesgos medios; `b906ff6..f1bd4a6`: 2 resueltos, 1 condicionado. **Condición:** ningún objetivo obligatorio en Plataforma_Este hasta demostrar acceso en solitario (F1-07/F2-03). Corrección propia: la rampa estaba invertida (-19°) y se corrigió antes de la revisión | Completado | rama `claude/F0-05-escena-sandbox` |
| 2026-11-02 | Cierre F0 (D-019) | Codex (revisión en lote) + Claude | Revisión en lote de registros F0: 4 hallazgos medios y 1 bajo (F0-06 con P-006..P-008 como pendientes; encabezado de PROGRESO desactualizado; revisiones sin hashes fijos y D-018 registrada como revisada sin estarlo; evidencias no conservadas; ENTORNO con pendientes ya resueltos). Corregidos; evidencias en `docs/QA/F0/` | Codex sobre `20c1dd8`: conteos .md/.docx coinciden (43 tareas, 6 completadas), hashes y archivos citados existen, D-001..D-019 registradas | Completado | rama `claude/F0-05-escena-sandbox` |
| 2026-11-02 | F1-01 | Codex (código) + Claude (integración y pruebas) | Codex: contratos `PlayerInputFrame`, `SimulationStep`, `IPlayerMotor`; `PlayerMovementData`, `PlayerMovementModel`, `FpsMotor`, `PlayerInputReader`, `FpsCameraPresentation`, `OfflineSimulationDriver` y 14 pruebas (01e8300, commit hecho por Claude). Claude: assemblies (e56f147), jugador en escena (c693976), conexión y asset de datos (00abfe4) | 14/14 EditMode; Play con UnityMCP: caminar 4,21 m/1 s, correr 6,10 m/1 s, salto 1,20 m, sin doble salto, rampa a 2,05 m, pared respetada, 0 errores; defecto de referencia vacía encontrado en Play y corregido; prueba manual del usuario: «se siente bien». Revisión de Claude al código: R-1..R-3; revisión de Codex a la integración `76a37a5..00abfe4`: sin hallazgos medios/altos, coincide en R-1 y R-2. Evidencias: `docs/QA/F1/F1-01_EVIDENCIAS.md` | Completado | rama `claude/F1-01-base` |

## Mapa de responsables (F0-06)
Detalle completo y contratos en `docs/CONTRATOS.md` (§2 y §10). Ejecutores según D-015: Claude opera el Editor, integra y mantiene registros; Codex implementa `.cs` delegados en su worktree.

| Área (rol) | Carpeta de scripts | Assembly (se crea en) | Tareas MVP |
|---|---|---|---|
| Contratos (DIR) | `Assets/Scripts/Gameplay/Contracts/` | `Fracture.Contracts` (F1-01) | Base de F1–F4 |
| Gameplay (GMP) | `Assets/Scripts/Gameplay/` | `Fracture.Gameplay` (F1-01) | F1-01 a F1-05, F2-05 (derribo/reaparición) |
| Física (GMP) | `Assets/Scripts/Physics/` | `Fracture.Physics` (F1-01) | F1-02 a F1-05 |
| Composición offline (DIR + GMP) | `Assets/Scripts/Gameplay/Composition/` | `Fracture.Offline` (F1-01) | Conductor de simulación 1P |
| IA (AIA) | `Assets/Scripts/AI/` | `Fracture.AI` (F2-01) | F2-01, F2-02 |
| Misiones (AIA; contenido DES) | `Assets/Scripts/Missions/` | `Fracture.Missions` (F2-04) | F2-04, F2-05 (checkpoint/misión) |
| Escenas (DES; edita solo Claude) | `Assets/Scenes/` | — | F0-05, F2-03, F2-06 |
| UI y audio (UI) | `Assets/Scripts/UI/`, `Assets/UI/`, `Assets/Audio/` | `Fracture.UI` (F1-06) | F1-06, F4-01 a F4-03 |
| Red (NET) | `Assets/Scripts/Networking/` | `Fracture.Networking` (F3-01, único con Fusion) | F3-01 a F3-06 |
| QA | `Assets/Tests/`, `docs/QA/` | `Fracture.Tests.*` (F1-01 / F3-01) | F1-07, F2-07, F3-07, F4-05, F4-06 |
| Dirección (DIR = Claude) | `docs/`, `ProjectSettings/`, `Packages/` | — | F0-*, F4-04, F4-07 |

## Próximo paso operativo
F1-01: controlador FPS (caminar, correr, mirar, saltar) según `docs/CONTRATOS.md` (separación motor / entrada / conductor). Primer código del proyecto: revisión cruzada de código con Codex. No declarar avances sin evidencia.
