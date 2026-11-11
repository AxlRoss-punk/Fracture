# CHECKLIST MAESTRO — FRACTURE: REALITY WARFARE
> Fuente de diseño: `docs/FRACTURE_Reality_Warfare_GDD_v1.0.docx` (versión 1.0).
> Estado inicial 29/10/2026. Actualización obligatoria junto con `docs/PROGRESO.md`.
> Estados válidos: Pendiente | En curso | Bloqueado | En revisión | Completado.
> No marcar una tarea como completada sin ejecutar su verificación y registrar evidencia.

## Resumen
- Total tareas: 43
- Completadas: 19
- Actuales: F2-07 (En curso: acta de validación)
- Próxima tarea: F3-01 (Photon Fusion 2; requiere el App ID del usuario) tras cerrar F2. Fase F1 completa.
- MVP: F0–F4. Campaña total: F5.

## Tabla de tareas
| ID | Tarea | Responsable | Dependencias | Estado | Evidencia |
|---|---|---|---|---|---|
| F0-01 | Leer GDD y confirmar alcance y exclusiones | DIR | — | Completado | 2026-11-01: `docs/REVISION_ALCANCE.md` (alcance confirmado sin cambios; 5 ambigüedades P-001..P-005 en DECISIONES); revisión cruzada de Codex aplicada |
| F0-02 | Diagnosticar Unity, C#, editor, Git y Photon Fusion | DIR | F0-01 | Completado | 2026-11-01: `docs/ENTORNO.md` (Unity 6000.5.6f1, .NET 10, Git/LFS, VS Code + extensiones, UnityMCP conectado; Fusion 2.1.3 compatible con Unity 6.5 según notas oficiales; falta App ID de Photon antes de F3-01) |
| F0-03 | Confirmar carpeta del proyecto y crear estructura Unity | DIR | F0-02 | Completado | 2026-11-01: proyecto URP (Universal 3D) en `D:\RV\Fracture`, Unity 6000.5.6f1; abre sin errores en batch (código 0) y en el Editor (0 errores, 0 advertencias); paquete Unity MCP v10.2.0; carpetas por área. Ver `docs/ENTORNO.md` §5 |
| F0-04 | Configurar repositorio Git e ignorar Library/Temp/Logs | DIR | F0-03 | Completado | 2026-11-01: `docs/GIT.md` + `tools/setup-git.sh`; Library/Temp/Logs/obj/Build ignorados (`git check-ignore`), 0 archivos de Library en el índice; primer commit de configuración 1b5c949; Smart Merge probado con mezcla real; revisión Codex `ed05ca5..8a9eff9` y re-revisión `8a9eff9..a45105f` sin pendientes |
| F0-05 | Crear escena sandbox con primitivas 3D | DES | F0-03 | Completado | 2026-11-02: `Assets/Scenes/Sandbox_Laboratorio.unity` reabierta desde disco por UnityMCP: suelo (4 piezas) con foso contenido y `Zona_Caida`, 5 paredes, 2 plataformas + rampa, 5 cajas con Rigidbody, cámara, luz y 2 puntos de aparición; 0 superposiciones, 0 errores; revisión Codex `be7678a..b906ff6` (3 riesgos medios) y `b906ff6..f1bd4a6` (resueltos; acceso a Plataforma_Este pendiente con condición) |
| F0-06 | Definir responsables, contratos de scripts y carpetas | DIR | F0-01 | Completado | 2026-11-01: propuesta de Codex `docs/CONTRATOS.md` (b9dca92) + revisión de Claude §10 (88b1e8c, e0188ce) + revisión de Codex a la revisión; mapa de responsables en `PROGRESO.md`; P-006 a P-008 resueltas después como D-016 a D-018 (ya no bloquean) |
| F1-01 | Implementar FPS: caminar, correr, mirar, saltar | GMP | F0-05 | Completado | 2026-11-02: código de Codex (01e8300) + integración de Claude (00abfe4); 14/14 EditMode; Play: caminar 4,21 m/s, correr 6,10 m/s, salto 1,20 m, rampa y pared correctas, 0 errores; prueba manual del usuario OK. Ver `docs/QA/F1/F1-01_EVIDENCIAS.md` (R-2 pendiente para F3-04) |
| F1-02 | Implementar interacción/raycast sobre objetos permitidos | GMP | F1-01 | Completado | 2026-11-02: código de Codex (bc56a31) + integración de Claude (f0e90a6); 39/39 EditMode; Play: válido, pared/suelo bloqueados, fuera de alcance, oclusión por muro y resaltado correctos, 0 errores; prueba manual del usuario OK. Ver `docs/QA/F1/F1-02_EVIDENCIAS.md` |
| F1-03 | Crear empuje cinético con alcance, fuerza y enfriamiento | GMP | F1-02 | Completado | 2026-11-02: código de Codex (9e002ea) + integración de Claude (36ac353); 71/71 EditMode; Play: 8,00/3,20/1,33 m/s para 10/25/60 kg, recarga, duplicados, límite 12 m/s y caja contra pared sin atravesar; prueba manual del usuario OK. Pendiente de balance B-1 (caja de 60 kg). Ver `docs/QA/F1/F1-03_EVIDENCIAS.md` |
| F1-04 | Crear gravedad alterada por objeto/zona controlada | GMP | F1-02 | Completado | 2026-11-02: código de Codex (54b5f15) + integración y balance de Claude (014a2a1); 101/101 EditMode; Play: flota y al vencer restaura useGravity, amortiguación y vuelve al suelo; caja de 60 kg con gravedad + empuje se desplaza 3,98 m (D-021); prueba manual del usuario OK. Pendientes: B-2 y contención en F1-05. Ver `docs/QA/F1/F1-04_EVIDENCIAS.md` |
| F1-05 | Controlar capas, masas, límites y reinicio de objetos | GMP | F1-03,F1-04 | Completado | 2026-11-02: código de Codex (27d785b, cb099cb) + integración de Claude (7fe3687, c597ef8); 128/128 EditMode; Play: cajas del foso y de fuera del laboratorio vuelven a su origen, la de 60 kg también; sobre 7 m se cancela la gravedad y cae; prueba manual del usuario OK. Ver `docs/QA/F1/F1-05_EVIDENCIAS.md` |
| F1-06 | Agregar efectos temporales y estado visible de habilidades | UI | F1-03,F1-04 | Completado | 2026-11-02: código de Codex (229dc98) + HUD e integración de Claude (4d81d9f, 3290808); 168/168 (196/196 tras D-022); Play: retícula, casillas, recarga, mensajes y brillo violeta correctos, capturas revisadas; prueba manual del usuario OK (dio lugar a D-022). Ver `docs/QA/F1/F1-06_EVIDENCIAS.md` |
| F1-07 | Prueba offline de física y controles | QA | F1-01..F1-06 | Completado | 2026-11-03: plan de Codex (1cab32e) ejecutado por Claude; variantes P-16/P-17/P-22/P-28/P-29 y evidencias crudas completadas tras la primera revisión en lote de Codex; P-32 (FPS en el Editor con foco estricto) repetido con serie por frame tras la segunda revisión (475,5 / 464,0 / 469,1 FPS medios en el Editor); tercera revisión de Codex sin hallazgos bloqueantes; 32/32 aprobados; 196/196 EditMode; 0 errores; prueba manual del usuario «todas las pruebas exitosas». Ver `docs/QA/F1/ACTA_F1-07.md` |
| F2-01 | Crear IA básica de Centinela: patrulla, detecta, persigue | AIA | F0-05 | Completado | 2026-11-03: diseño de Claude (D-021); código de Codex (b0d5b23, fcf68ff) revisado por Claude; escena, datos, prefab e integración de Claude revisados por Codex (sin bloqueantes); 307/307 EditMode; Play: patrulla, detección 0,32 s, persecución 3,80 m/s, búsqueda, proximidad, oclusión y sin atascos; 0 errores. Prueba manual del usuario OK 2026-11-08 (`evidencias/31`). Ver `docs/QA/F2/F2-01_EVIDENCIAS.md` |
| F2-02 | Implementar neutralización ambiental (caída/colisión) | AIA | F1-05,F2-01 | Completado | 2026-11-03: sobre la rama de F2-01 (opción A aprobada por el usuario). Diseño de Claude (D-021); código de Codex (e4aab32) y corrección de Claude del impacto con signos tras la revisión de Codex (1 alta); 381/381 EditMode; Play: empuje y gravedad sin neutralizar, caída al foso → Fall, caja flotando + empuje → Impact, Centinela contra caja quieta y roce débil sin neutralizar; 0 errores. Hallazgo de balance B-1 para F2-03. Prueba manual del usuario OK 2026-11-08 (`evidencias/31`). Ver `docs/QA/F2/F2-02_EVIDENCIAS.md` |
| F2-03 | Diseñar un encuentro con al menos dos soluciones | DES | F2-02 | Completado | 2026-11-04: escena `Mision_Laboratorio` (Claude) con diseño propio y opinión independiente de Codex (`docs/LevelDesign/F2-03_*`); D-023 aprobada (código de Codex); evasión de obstáculos del Centinela desactivada (B-3); 405/405 EditMode; Play en configuración final: foso → Fall, caja desde el suelo → Impact, caja desde la plataforma → Impact, con variaciones; regresión de F2-01/F2-02; 0 errores. 3 revisiones de Codex, la última sin bloqueantes. Prueba manual del usuario OK 2026-11-08 (`evidencias/31`). Ver `docs/QA/F2/F2-03_EVIDENCIAS.md` |
| F2-04 | Crear 2 estabilizadores interactivos y objetivo común | DES | F1-05 | Completado | 2026-11-04: diseño D-024 (`docs/LevelDesign/F2-04_ESTABILIZADORES.md`); código de Codex; escena e integración de Claude; EditMode 524/524; Play en los dos órdenes (activación en 1,00 s, interrupciones, oclusión, compuerta) y obstrucciones (caja, Centinela vivo y neutralizado, navegación de la salida) en `docs/QA/F2/F2-04_EVIDENCIAS.md`; 2 revisiones de Codex sin bloqueantes. Prueba manual del usuario OK 2026-11-08 (`evidencias/31`) |
| F2-05 | Programar victoria, fallo y reinicio desde checkpoint | GMP | F2-03,F2-04 | Completado | 2026-11-05: diseño y D-025 (`docs/LevelDesign/F2-05_VICTORIA_FALLO.md`); código de Codex; escena y assets de Claude; EditMode 652/652; Play: derribos, checkpoints, poses ocupadas, persistencia, R, victoria en los dos órdenes y regresión de Sandbox (`docs/QA/F2/F2-05_EVIDENCIAS.md`, evidencias 20–25); 2 revisiones de Codex, la segunda sin hallazgos. Prueba manual del usuario OK 2026-11-08 (`evidencias/31`) |
| F2-06 | Integrar escena vertical slice: inicio, combate, objetivo, final | DES | F2-03..F2-05 | Completado | 2026-11-06: síntesis de dos posturas (`docs/LevelDesign/F2-06_VERTICAL_SLICE.md`); aviso inicial, controles y balizas con rótulo (código de Codex, escena de Claude); EditMode 693/693; recorrido automático sin teletransportes con victoria; hallazgo B-6 (`docs/QA/F2/F2-06_EVIDENCIAS.md`); revisión de Codex atendida. Prueba del usuario OK 2026-11-08: se orientó enseguida (`evidencias/31`) |
| F2-07 | Validar recorrido individual y ausencia de softlocks | QA | F2-06 | En curso | 2026-11-06: plan de Codex (`docs/QA/F2/PLAN_F2-07.md`, 31 casos); P-01 EditMode 700/700; B-6 resuelto con D-026 (P-27: 6/6 derribos antes, 0/6 después; evidencias 29 y 30). 2026-11-11: P-31 medido (`docs/QA/F2/evidencias/32`: 435,7 / 450,7 / 456,2 FPS medios en el Editor, informativo). Falta P-28 (prueba manual de foco); validar: Checklist de pruebas offline completado |
| F3-01 | Validar e instalar Photon Fusion 2 en versión compatible | NET | F0-02 | Pendiente | Sin evidencia; validar: SDK funciona, sin errores de compilación |
| F3-02 | Elegir/documentar Host Mode y autoridad de estado | NET | F3-01 | Pendiente | 2026-11-11: propuesta adelantada de Codex en `docs/Networking/F3-02_AUTORIDAD.md` (revisada por Claude; P-012/P-013 aprobadas como D-028/D-029; falta validarla con Fusion instalado); validar: Decisión técnica documentada y justificada |
| F3-03 | Implementar crear/unirse a partida de 2 personas | NET | F3-02 | Pendiente | Sin evidencia; validar: Host y cliente entran a la misma sala |
| F3-04 | Sincronizar jugadores, posiciones y entrada | NET | F3-03 | Pendiente | Sin evidencia; validar: Ambos ven movimientos sin desincronización grave |
| F3-05 | Sincronizar empuje, gravedad y cuerpos autorizados | NET | F3-04,F1-05 | Pendiente | Sin evidencia; validar: Ambos observan mismo resultado físico final |
| F3-06 | Sincronizar IA, objetivos, victoria y reintentos | NET | F3-05,F2-05 | Pendiente | Sin evidencia; validar: Estado común en dos clientes |
| F3-07 | Probar en dos instancias/equipos y anotar latencia | QA | F3-06 | Pendiente | Sin evidencia; validar: Evidencia real de partida entre 2 clientes |
| F4-01 | Crear menú simple: individual / cooperativo / salir | UI | F3-03 | Pendiente | Sin evidencia; validar: Botones navegan correctamente |
| F4-02 | HUD: retícula, habilidad, recarga, objetivo, compañero | UI | F3-06 | Pendiente | Sin evidencia; validar: Datos correctos en 1P y 2P |
| F4-03 | Añadir materiales, feedback visual y sonidos provisionales | UI | F2-06 | Pendiente | Sin evidencia; validar: Interacciones son legibles sin assets externos obligatorios |
| F4-04 | Configurar build Windows y escena inicial | DIR | F4-01,F4-02 | Pendiente | Sin evidencia; validar: Ejecutable inicia sin depender del Editor |
| F4-05 | Auditar errores consola, FPS y asignaciones faltantes | QA | F4-04 | Pendiente | Sin evidencia; validar: Cero errores bloqueantes documentados |
| F4-06 | Realizar demostración completa 1 jugador y 2 jugadores | QA | F4-05 | Pendiente | Sin evidencia; validar: Acta con evidencias verificables |
| F4-07 | Cerrar MVP: validar criterios y actualizar 3 documentos | DIR | F4-06 | Pendiente | Sin evidencia; validar: GDD/Checklist/PROGRESO coherentes |
| F5-01 | Extender a habilidad de alteración de fricción | GMP | F4-07 | Pendiente | Sin evidencia; validar: Fricción y combinaciones probadas |
| F5-02 | Extender a habilidad de corrientes de viento | GMP | F5-01 | Pendiente | Sin evidencia; validar: Efectos sincronizados en solo/coop |
| F5-03 | Desarrollar nivel 1: El Experimento | DES | F4-07 | Pendiente | Sin evidencia; validar: Nivel completo con objetivo/cierre |
| F5-04 | Desarrollar nivel 2: Gravedad Rota | DES | F5-03 | Pendiente | Sin evidencia; validar: Nivel completo y jugable en solitario |
| F5-05 | Desarrollar nivel 3: Superficies Inestables | DES | F5-01,F5-04 | Pendiente | Sin evidencia; validar: Nivel y sus combinaciones comprobadas |
| F5-06 | Desarrollar nivel 4: Caos Dimensional | DES | F5-02,F5-05 | Pendiente | Sin evidencia; validar: Nivel con las cuatro habilidades |
| F5-07 | Desarrollar nivel 5: El Núcleo / NEXUS | DES | F5-06 | Pendiente | Sin evidencia; validar: Jefe vencible en 1P y 2P sin ataques directos |
| F5-08 | Diseñar Guardián, Anulador, progresión y checkpoints | AIA | F5-03 | Pendiente | Sin evidencia; validar: Conductas y progresión auditadas |
| F5-09 | Probar campaña final completa 1P y 2P | QA | F5-07,F5-08 | Pendiente | Sin evidencia; validar: 5 niveles completos sin bloqueo |

## Registro de cambios de diseño
| Fecha | ID GDD / decisión | Motivo | Impacto checklist | Aprobación |
|---|---|---|---|---|
| — | — | — | — | — |

## Política de sincronización
1. Antes de trabajar, leer el GDD, este checklist y `docs/PROGRESO.md`.
2. Al iniciar tarea: cambiar a `En curso`, añadir agente responsable y fecha en PROGRESO.
3. Al cerrar tarea: ejecutar prueba, anotar evidencia concreta, cambiar a `Completado` y registrar commit o archivo afectado.
4. Si el diseño cambia: proponer modificación en `docs/DECISIONES.md`, solicitar aprobación del responsable y luego actualizar GDD y checklist en la misma revisión.
5. La versión Word del checklist debe reflejar los mismos ID/estados del archivo Markdown. Si no se puede actualizar Word, registrar `DESINCRONIZADO` y no afirmar que ambos están al día.
6. No crear nuevas funciones fuera del alcance MVP salvo autorización; F5 es el compromiso posterior del GDD, no MVP.
