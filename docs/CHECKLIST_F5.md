# CHECKLIST F5 — FRACTURE: REALITY WARFARE

> Fuente: GDD v1.0 conservado, [GDD_v1.1_CAMBIOS.md](GDD_v1.1_CAMBIOS.md) y [DECISIONES.md](DECISIONES.md), D-035/D-036/D-039/D-040/D-041/D-042.
> Fecha de transcripción: 2026-11-14; base `5164693`. Diseño: [CAMPANA_F5.md](LevelDesign/CAMPANA_F5.md), [F5-N1_DISENO.md](LevelDesign/F5-N1_DISENO.md) y [lote aprobado](LevelDesign/F5-N1_LOTE_PROPUESTO.md).
> Estados válidos, como CHECKLIST_MVP: Pendiente / En curso (= En desarrollo) / Bloqueado / En pruebas / En revisión / Completado.
> No marcar Completado sin verificación y evidencia. Integrado no equivale a nivel completado. Los resultados Unity citados abajo proceden de PROGRESO; DOC-D039 no ejecuta Unity.

## Resumen

- Entrega 2026-12-10: MVP F0–F4 más N1 «El Experimento», N2 «Campo Magnético» y N3 «Acceso al Núcleo», con NEXUS de dos fases ambientales, en 1P y 2P (D-035/D-039).
- Dos composiciones: individual offline y cooperativo Fusion Host Mode, lógica pura/reglas/datos compartidos y adaptadores mínimos; mecánicas nuevas en ambas (D-041).
- MVP cerrado 38/38 según PROGRESO; tres niveles de campaña aún sin cierre. F5-1.a–h **Completado** el 2026-11-19 (prueba del usuario aprobada, `docs/QA/F5/N1/ACTA_F5-1.h.md`); F5-03 (N1) sigue En pruebas hasta la transición N1→N2 (P-023, 21–27 nov). QA-ARN y F5-MAG **Completado**.
- Controles 20 y 27-nov; congelación 3-dic; candidato 9-dic (D-039, punto 8).
- Fricción y ampliaciones 4/5 fuera del cierre de esta entrega (D-035/D-036/D-039). Copia Word generada por Claude el 2026-11-14 (`CHECKLIST_F5.docx`).

## Tabla de tareas de campaña

Se conservan F5-01…09, F5-1.a…h, QA-ARN, F5-MAG y DOC-D039. Las subtareas F5-N.a–g conservan el desglose de CAMPANA_F5. F5-08.a–d desglosan progresión y los enemigos ya aprobados en F5-08; no añaden alcance. Los agregados no se suman a sus subtareas como tareas completadas adicionales.

| ID | Tarea | Responsable | Dependencias | Estado | Evidencia |
|---|---|---|---|---|---|
| DOC-D039 | Transcribir GDD v1.1, campaña, checklist y alcance en AGENTS/CLAUDE; Claude genera `.docx` | Codex redacción; Claude revisión/Word | Decisiones aprobadas; fila 1 del lote | En revisión | Codex redactó; Claude revisó y generó `FRACTURE_Reality_Warfare_GDD_v1.1.docx` y `CHECKLIST_F5.docx` (`tools/gdd_v11.py`), 2026-11-14. Falta revisión de Codex antes de `main`. |
| QA-ARN | Reutilizar por piezas el arnés de equivalencia e instrumentación, CSV y comparador Offline↔Host↔Cliente; guion N1 | Codex código/pruebas; Claude Unity | D-041, punto 3; fila 6 del lote | Completado | 2026-11-16 (Claude): integrado en `main` tras 7 bloques de Codex revisados y probados; EditMode 1252/1252; inerte sin argumentos QA (laboratorio 2P limpio); sin Single; relé sin RPC; comparador en streaming (37 s con CSV de 120 MB). `docs/QA/F5/N1/EVIDENCIAS_F5-1.md`. |
| F5-MAG | Tarea técnica propia: prototipo mínimo del magnetismo compartido y adaptadores Offline/Fusion | Codex código/pruebas; Claude Sandbox/Unity | D-036, puntos 1–8; D-039, punto 2; D-041; fila 9 del lote | Completado | 2026-11-15 (Claude): EditMode 1230/1230; 1P en Play y red en build (`-fracture-automag`): carga, captura y compuerta, cupo 2/2 compartido, `ChargeLimit`, retirada, reinicio, entrada tardía, desconexión, pendientes y sesión nueva, 0 errores. Falta solo teclado real (usuario). No entra en N1. 2026-11-19: teclado real del usuario en el banco U11–U15 PASA (polaridad, carga, captura y compuerta, cupo 2/signo con aviso, «No es metal manipulable», retirada, reinicio). |
| F5-01 | Fricción aplazada: conservar trazabilidad de la quinta física opcional | GMP | Evaluación de ampliaciones después de F5-09 | Pendiente | Fuera de entrega, D-036, punto 3, y D-039. No bloquea viento, N2, N3 ni cierre. Sin evidencia de implementación. |
| F5-02 | Viento sobre objetos, reglas/datos compartidos, adaptadores Offline/Fusion y pruebas | Codex; Claude integra/prueba | F4-07; D-039, punto 3; D-041 | Pendiente | Sin evidencia. Validar viento y encuentro combinado en ambos modos; no depende de F5-01 (D-035). Objetivo del bloque 21–27-nov, D-039, punto 8. |
| F5-03 | N1 «El Experimento», agregado de F5-1.a–h | Claude; Codex diseño/código/revisión; usuario | F4-07; diseño revisado; D-042 | En pruebas | PROGRESO en base `5164693`: montaje/soporte integrados hasta `fe84083`, no recorrido final ni aceptación manual completa. 2026-11-19: F5-1.a–h Completado (acta `docs/QA/F5/N1/ACTA_F5-1.h.md`); falta la transición N1→N2 y el progreso (P-023, bloque 21–27 nov). |
| F5-04 | N2 «Campo Magnético», agregado de F5-2.a–g | Claude; Codex diseño/código/revisión; usuario | F5-03, F5-MAG, F5-08.a; P-020 | Pendiente | Sin evidencia. N2 depende explícitamente de F5-MAG y exige un encuentro de gravedad + magnetismo, D-036, punto 2 / D-039, punto 2. Objetivos genéricos: Pendiente de decisión (P-020). |
| F5-05 | N3 «Acceso al Núcleo», agregado de F5-3.a–g, viento y NEXUS | Claude; Codex diseño/código/revisión; usuario | F5-04, F5-02, F5-08.a | Pendiente | Sin evidencia. D-035/D-039, punto 3: encuentro combinado y NEXUS con dos fases ambientales, viable en 1P/2P. No exige fricción ni ampliaciones. |
| F5-06 | Ampliación opcional 4, redefinida fuera de la entrega | DIR/DES | Cierre y prueba F5-09; evaluación posterior D-035 | Pendiente | No bloquea el cierre; el viento se entrega en F5-05, sin contenido imprescindible para el desenlace reservado a esta ampliación. Sin contenido nuevo aprobado aquí. |
| F5-07 | Ampliación opcional 5, redefinida fuera de la entrega | DIR/DES | Cierre y prueba F5-09; evaluación posterior D-035 | Pendiente | No bloquea el cierre; NEXUS y desenlace pasan a F5-05. Sin contenido nuevo aprobado aquí. |
| F5-08 | Progresión, checkpoints y enemigos de campaña, agregado F5-08.a–d | Codex lógica/IA/pruebas; Claude integra/prueba | F5-03; D-039, puntos 4–5 | Pendiente | Objetivo planificado y presupuestado. Guardián/Anulador/Recolector recortables solo en controles 20/27-nov y tras recortes anteriores; no impiden cerrar los tres niveles si se recortan según D-039, puntos 4 y 9. |
| F5-08.a | Transición N1→N2, progresión entre niveles, checkpoints y reanudar al inicio del último nivel alcanzado | Codex lógica/pruebas; Claude montaje/pruebas | F5-03; reglas detalladas P-023 | Pendiente | Compromiso D-039, punto 5; bloque 21–27-nov. Pendiente de decisión (P-023): aviso/tiempo de transición, R tras victoria y quién conserva progreso, F5-N1_DISENO §9. No decidir guardado/reentrada por transcripción. |
| F5-08.b | Guardián: IA e interacciones ambientales, pruebas e integración | Codex IA/pruebas; Claude Unity | F5-03; D-039, punto 4 | Pendiente | Sin evidencia. Defensor pesado del GDD; objetivo recortable en las condiciones D-039, puntos 4 y 9. |
| F5-08.c | Anulador: interferencia temporal, solución ambiental, pruebas e integración | Codex IA/pruebas; Claude Unity | F5-03; D-039, punto 4 | Pendiente | Sin evidencia. Unidad del GDD reubicada en la campaña de tres niveles; recortable en las condiciones D-039. |
| F5-08.d | Recolector como variante del Anulador, pulsos anunciados y solución ambiental recuperable | Codex IA/pruebas; Claude Unity | F5-08.c; D-036, punto 9 | Pendiente | Sin evidencia. No anula permanentemente la solución ambiental; recortable en las condiciones D-039, puntos 4 y 9. |
| F5-09 | Aceptación final de los tres niveles 1P/2P, regresión, rendimiento, demostración y paquete | Claude QA/build/registros; Codex revisión/arnés; usuario | F5-03, F5-04, F5-05, F5-08.a; validación del alcance de enemigos retenido tras controles | Pendiente | Sin evidencia. Menú→N1→N2→N3→final, transiciones autoritativas, checkpoints/reanudación y recuperación; NEXUS dos fases. Laboratorio en cada cambio de simulación; b/c medidas en ejecutable N1–N3. No depende de F5-01/F5-06/F5-07, D-035/D-039/D-040. |

## Desglose de N1 — filas 2–5 y 7–10 del lote

| ID | Tarea | Responsable | Dependencias | Estado | Evidencia |
|---|---|---|---|---|---|
| F5-1.a | Escena derivada, tres zonas y NavMesh propio | Claude; Codex revisa | Diseño N1; F4-07 | Completado | PROGRESO/base `5164693`: integrada en `main` hasta `fe84083`; escena `Campana/N1_Experimento`. Criterio de lote: GUID/NavMesh propios, original intacto, consola limpia. Falta cierre del recorrido. 2026-11-19: recorridos T1–T10 cerrados (fix9o) y prueba del usuario aprobada (`docs/QA/F5/N1/ACTA_F5-1.h.md`). |
| F5-1.b | Cinco cajas, empuje/gravedad con datos del MVP en ambas composiciones | Claude; Codex revisa | F5-1.a | Completado | PROGRESO: montaje integrado. Verificar catálogo coincidente y ruta solo empuje en recorridos pendientes; gravedad alternativa (D-039, punto 1). 2026-11-19: el usuario termina N1 con impactos de caja y gravedad→foso; catálogo Offline/Fusion sin diferencias visibles (F5-1.h). |
| F5-1.c | A/B, checkpoints, recuperación y salida provisional; menú→N1 | Claude; Codex revisa | F5-1.b | Completado | PROGRESO: integrado; menú `ef62b80`. No acredita transición N1→N2 ni progreso persistente (P-023). Verificación completa T4/T6 pendiente. 2026-11-19: T4/T6 en `-Teleport` 14 corridas 0 FALLA (fix9o); salida con A+B en la prueba del usuario 1P y 2P. |
| F5-1.d | Dos Centinelas Z2/Z3, plantillas/identidad por instancia en ambas composiciones | Codex soporte/pruebas; Claude montaje/pruebas | F5-1.c; D-042 | Completado | PROGRESO: integrado hasta `fe84083`, EditMode 1063/1063, PlayMode 11/11 y dos procesos N1/laboratorio sin errores; también corrección de pose/patrulla en red `8a694b1`. T1/T2/T3 y aceptación del nivel pendientes. 2026-11-19: T1 continuo con victoria en 3 roles; el usuario neutraliza los dos Centinelas con el entorno, «ninguno injusto» (F5-1.h). |
| F5-1.e | Recorrido automático individual T1–T6/T10 y variantes pertinentes | Claude ejecuta; Codex arnés/revisión | F5-1.d, QA-ARN | Completado | 2026-11-16: T1–T6, T10 y T12a–c en 1P con hitos PASA (teletransporte QA). 2026-11-19 (fix9m): T1 continuo sin teletransporte con victoria en 1P, 0 errores. fix9o: `-Teleport` 14 corridas 0 FALLA. Falta la prueba del usuario (F5-1.h). 2026-11-19: prueba del usuario aprobada (F5-1.h). |
| F5-1.f | Recorridos automáticos 2P T1–T10 | Claude ejecuta; Codex arnés/revisión | F5-1.d, QA-ARN; fila 7 del lote | Completado | 2026-11-16: los mismos guiones en Host y Cliente con hitos PASA; T1/T12a en 2 corridas; magnetismo aparte. T7 entrada tardía, T8 desconexión y T9 en N1: SIN EVIDENCIA (dos procesos/usuario). 2026-11-19 (fix9m): T1 continuo con victoria con Host y con Cliente operador; Host↔Cliente PASA. 2026-11-19: reentrada de B a mitad de partida en dos laptops, con estado actual visible (F5-1.h, U9), cubre T8/T9 de forma manual; T7 cubierto por la misma reentrada. FALLA de equivalencia Offline↔red de T1 abierta, sin defecto de jugabilidad (decisión del usuario). |
| F5-1.g | Regresión laboratorio T11, carga b/c en ejecutable T12 y build N1 | Claude; Codex revisión/arnés | F5-1.e, F5-1.f | Completado | 2026-11-16: T11 laboratorio 1P/2P humo 0 errores; T12 b/c ejecutadas, pero FPS no válidos (Editor abierto: tirones también en el respaldo del MVP); repetir con el Editor cerrado. Build `Builds/F5-fix7`. 2026-11-19: FPS con el Editor cerrado (`tools/Medir-FPS-N1.ps1`, build fix9o): 1P 981,1 · Host 846,8 · Cliente 870,3; 0 frames > 20 ms; 0 errores. |
| F5-1.h | Prueba manual sin guía en 1P y dos laptops | Usuario; Claude acta | F5-1.g | Completado | Sin acta; orientación, duración y bloqueos, fila 10 del lote. 2026-11-19 (usuario; acta de Claude): `docs/QA/F5/N1/ACTA_F5-1.h.md`. 1P sin guía en ≈2 min 18 s, «es intuitivo», sin bloqueos; 2P en dos laptops con reentrada OK, sin diferencias ni tirones; magnetismo U11–U15 PASA; FPS válidos. |

## Desglose de N2 — Campo Magnético

| ID | Tarea | Responsable | Dependencias | Estado | Evidencia |
|---|---|---|---|---|---|
| F5-2.a | Escenario con cajas, anclaje fijo, un mecanismo y apoyos seguros | Claude; Codex diseño | F5-MAG; diseño N2 | Pendiente | Sin evidencia. Prototipo acotado D-036, punto 4 / D-039, punto 2; no añadir grúa/rieles/cerraduras como requisitos. |
| F5-2.b | Integrar magnetismo y señales de metal/polaridad/duración/relación activa en ambas composiciones | Codex; Claude Unity | F5-MAG, F5-2.a | Pendiente | Sin evidencia. Dos cargas por signo compartidas y persistentes, retirada explícita; límites y replicación D-036, puntos 5–7; D-041. |
| F5-2.c | Encuentro obligatorio gravedad + magnetismo, recuperación local y reinicio del mecanismo | Codex lógica/pruebas; Claude montaje | F5-2.b; P-020 para objetivos genéricos | Pendiente | Sin evidencia. Varias soluciones viables 1P; no sustituir la combinación obligatoria por una alternativa opcional. Pendiente de decisión (P-020), diseño N1 §9. |
| F5-2.d | Interacciones con enemigos retenidos según controles y F5-08 | Codex IA/pruebas; Claude Unity | F5-2.b; alcance retenido F5-08 | Pendiente | Sin evidencia. Centinela adherido solo temporalmente inmóvil; Recolector variante del Anulador, D-036, punto 9. Enemigos nuevos recortables según D-039, puntos 4 y 9. |
| F5-2.e | Pruebas 1P: combinación obligatoria, ambos signos, límite, retirada, caducidad y recuperación | Claude ejecuta; Codex pruebas/revisión | F5-2.c, F5-2.d; alcance retenido | Pendiente | Sin evidencia. Caducidad: verificar persistencia actual, expiración de efectos temporales y alternativa 10–15 s solo si se ensaya; nunca dar por aprobada esa duración (D-036). |
| F5-2.f | Pruebas 2P: cargas simultáneas, desconexión, entrada tardía y recuperación | Claude ejecuta; Codex pruebas/revisión | F5-2.c, F5-2.d; alcance retenido | Pendiente | Sin evidencia. Host resuelve cargas/límites y convergen poses, polaridad, vencimiento por tick y mecanismo; jugador restante puede terminar, D-036. |
| F5-2.g | Validación N2, transición/progreso, regresión laboratorio/N1, b/c en ejecutable y prueba manual de cierre | Claude QA/build; Codex revisión; usuario | F5-2.e, F5-2.f, F5-08.a | Pendiente | Sin evidencia. D-039, puntos 5, 10–11; D-040. Confirmar sin bloqueos y ambos modos; no acreditar P-023 sin resolución. |

## Desglose de N3 — Acceso al Núcleo

| ID | Tarea | Responsable | Dependencias | Estado | Evidencia |
|---|---|---|---|---|---|
| F5-3.a | Escenario de acceso al núcleo y desenlace, con módulos existentes | Claude; Codex diseño | F5-04; diseño N3 | Pendiente | Sin evidencia. D-035/D-039: desenlace en el tercer nivel. |
| F5-3.b | Integrar viento sobre objetos en ambas composiciones | Codex; Claude Unity | F5-02, F5-3.a | Pendiente | Sin evidencia. Reglas/datos compartidos y adaptadores mínimos, D-039/D-041. |
| F5-3.c | Encuentro combinado, varias soluciones y recuperación sin bloqueos | Codex lógica/pruebas; Claude montaje | F5-3.b; P-020 para objetivos genéricos | Pendiente | Sin evidencia. D-039, puntos 3 y 5. Pendiente de decisión (P-020), diseño N1 §9. |
| F5-3.d | NEXUS: lógica/progresión de dos fases ambientales y desenlace; integración de enemigos retenidos | Codex código/pruebas; Claude Unity | F5-3.c; alcance retenido F5-08 | Pendiente | Sin evidencia. Viable 1P/2P, neutralización ambiental sin daño directo; fases/desenlace no recortables, D-039, puntos 3 y 9. |
| F5-3.e | Recorrido individual, encuentro combinado y dos fases hasta el final | Claude ejecuta; Codex arnés/revisión | F5-3.d | Pendiente | Sin evidencia. Recuperación y reintento sin bloqueo, D-039, punto 5. |
| F5-3.f | Recorrido 2P, sincronización de viento/mecanismos/fases y final | Claude ejecuta; Codex arnés/revisión | F5-3.d | Pendiente | Sin evidencia. Soluciones indispensables viables también en 1P; estado común verificable, D-039/D-041. |
| F5-3.g | Regresión laboratorio, b/c en ejecutable, validación N3 y prueba manual de cierre | Claude QA/build; Codex revisión; usuario | F5-3.e, F5-3.f, F5-08.a | Pendiente | Sin evidencia. D-039, puntos 8, 10–11; D-040. Alimenta F5-09 y la congelación del 3-dic. |

## Controles, recorte y evidencia de cierre

Controles del **20 y 27-nov**, congelación **3-dic**; defectos/regresión/rendimiento/demostración del 4 al 9-dic, candidato el 9-dic (D-039, punto 8). El control del 20-nov corresponde al lote de N1/prototipo magnético; el del 27-nov a N2, transición N1→N2, progreso y viento en ambos modos. Si falla el segundo, N3 se reduce al mínimo aprobado.

Orden de recorte D-039, punto 9: Blender, decoración y música adicional → salas y encuentros opcionales → Guardián/Anulador/Recolector → mecanismos nuevos → repeticiones del jefe, conservando sus dos fases. Los enemigos nuevos solo se recortan tras fallar un control y después de los recortes anteriores (punto 4). No se recortan pruebas, recuperación, 1P/2P, cuatro habilidades, combinación obligatoria gravedad+magnetismo, NEXUS ni desenlace. Si ese mínimo no cabe, Claude presenta al usuario renegociación de fecha o alcance.

F5-09 requiere recorrido menú→N1→N2→N3→final en 1P y dos laptops, transiciones autoritativas, checkpoints/reanudación al inicio del último nivel, varias soluciones y recuperación; evidencias de cada nivel, regresión del laboratorio tras cada cambio de simulación y mediciones b/c en ejecutable N1–N3 (D-039/D-040). El respaldo del MVP, probado extraído y con SHA-256, se conserva sin sobrescribirlo (D-039, punto 10). No se aplica el 110 % de la prueba de Single como umbral de campaña (D-040/D-041).

## Registro de transcripción y pendientes

| Fecha | ID GDD / decisión | Motivo | Impacto checklist | Aprobación |
|---|---|---|---|---|
| 2026-11-14 | D-035/D-036 | Tres niveles, magnetismo principal N2, fricción opcional | IDs F5 conservados; F5-MAG propia y dependencia N2; viento sin fricción | Usuario, DECISIONES |
| 2026-11-14 | D-039 | MVP + tres niveles para el 10-dic | Progreso/transiciones, viento, NEXUS dos fases, enemigos recortables, controles y regresión | Usuario, DECISIONES |
| 2026-11-14 | D-040/D-041 | b/c en campaña; dos composiciones | QA-ARN por piezas, nuevas mecánicas Offline/Fusion, medición N1–N3 | Usuario, DECISIONES |
| 2026-11-14 | D-042 y lote aprobado | Dos Centinelas N1 y filas 1–10 autorizadas | F5-1.d y QA-ARN/F5-MAG/F5-1.h trazables al lote | Usuario, DECISIONES/lote |

**Pendiente de decisión (P-020):** objetivos genéricos N2/N3. **Pendiente de decisión (P-023):** aviso/tiempo de transición, R tras victoria y quién conserva progreso. Referencia existente de ambos: [F5-N1_DISENO.md §9](LevelDesign/F5-N1_DISENO.md#9-decisiones-o-reglas-nuevas-propuestas). Su presencia en dependencias no aprueba las propuestas.

Claude revisa esta transcripción, genera `CHECKLIST_F5.docx` y registra el resultado en PROGRESO. `CHECKLIST_MVP.md`, su Word y PROGRESO no se modifican en DOC-D039. Los cierres de Unity siguen a cargo de Claude/QA, con evidencia; este archivo no declara pruebas nuevas.
