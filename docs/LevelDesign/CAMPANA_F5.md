# Campaña F5 — tres niveles comprometidos (DOC-D039)

Actualización: 2026-11-14. Fuentes: [DECISIONES.md](../DECISIONES.md), D-035/D-036/D-039/D-040/D-041/D-042. Tareas y estados: [CHECKLIST_F5.md](../CHECKLIST_F5.md); realidad comprobada: [PROGRESO.md](../PROGRESO.md). Diseño de montaje y pruebas de N1: [F5-N1_DISENO.md](F5-N1_DISENO.md); asignaciones aprobadas: [F5-N1_LOTE_PROPUESTO.md](F5-N1_LOTE_PROPUESTO.md).

**Entrega del 2026-12-10: MVP F0–F4 más campaña compacta de tres niveles en individual y cooperativo de dos** (D-039). La historia termina en N3 con NEXUS. La campaña de cinco niveles se conserva como visión del GDD v1.0; los niveles 4 y 5 son ampliaciones opcionales posteriores, sin contenido necesario para entender o terminar la historia (D-035). Fricción fuera de esta entrega (D-036/D-039).

## Reglas y aceptación comunes

Se conservan los seis pilares: combate indirecto, manipulación física, varias soluciones, cooperación sin exigir compañero, enemigos estratégicos y progresión. Una física principal por nivel; las habilidades previas siguen disponibles. Empuje, gravedad, magnetismo y viento son las cuatro comprometidas; fricción es la quinta física, opcional (D-035/D-036). No hay daño directo.

Cada nivel tiene identidad visual, ambiental y jugable propia, reutiliza el sistema físico y se puede terminar en solitario y cooperativo de dos, con varias soluciones y recuperación sin bloqueos (D-035/D-039). Se conserva la paleta de ciencia ficción del GDD v1.0: negros/grises, azul eléctrico y violeta, alerta naranja/rojo. Se construye con primitivas y módulos existentes; ProBuilder solo si está disponible (D-039, punto 7).

La aceptación común es **menú→N1→N2→N3→final en 1P y 2P**, con transiciones autoritativas, checkpoints y **reanudar al inicio del último nivel alcanzado** (D-039, punto 5). Los detalles de aviso/tiempo de transición, R tras victoria y quién conserva progreso son **Pendiente de decisión (P-023)**, [F5-N1_DISENO.md §9](F5-N1_DISENO.md#9-decisiones-o-reglas-nuevas-propuestas). El cierre provisional de N1 no acredita una transición real a N2.

Se mantienen **dos composiciones: individual offline y cooperativo Photon Fusion 2 Host Mode**, con lógica pura compartida. Toda habilidad y mecánica nueva funciona en ambas, con reglas y datos compartidos y adaptadores mínimos. No se migra a `GameMode.Single` para la entrega ni se unifican las diferencias heredadas entre composiciones sin decisión propia (D-041).

El respaldo del MVP se conserva sin sobrescribirlo; la campaña se desarrolla en ramas propias y solo se integra lo revisado y probado. **Regresión de `Mision_Laboratorio` en cada cambio de simulación** (D-039, punto 10). El arnés de equivalencia se reutiliza por piezas, con revisión y prueba propias, sin integrar Single (D-041, punto 3). Las ventanas b/c de carga sintética —gravedad/empuje alternados y expulsión/derribo— se miden en el ejecutable de N1–N3; FPS informativos, sin umbral nuevo aprobado (D-040).

## Mapa e IDs conservados

| Nivel | Nombre | Física / contenido principal | ID de campaña |
|---|---|---|---|
| N1 | El Experimento | Empuje; gravedad como alternativa; dos Centinelas en Z2/Z3 | F5-03 |
| N2 | Campo Magnético | Magnetismo; encuentro obligatorio de gravedad + magnetismo | F5-04; depende de F5-MAG |
| N3 | Acceso al Núcleo | Viento sobre objetos, encuentro combinado y NEXUS con dos fases ambientales | F5-05; depende de F5-02 y F5-04 |
| Ampliación 4 | Opcional, fuera de la entrega; contenido a evaluar después de cerrar y probar N1–N3 | El viento ya se incorpora a N3; sin contenido necesario para el desenlace | F5-06 |
| Ampliación 5 | Opcional, fuera de la entrega; contenido a evaluar después de cerrar y probar N1–N3 | NEXUS y el desenlace ya están en N3 | F5-07 |

Origen del mapa: D-035/D-036/D-039; dos Centinelas N1: D-042. F5-01 conserva la trazabilidad de fricción aplazada. F5-02 (viento) deja de depender de F5-01. F5-08 conserva progresión, checkpoints y enemigos; F5-09 valida los tres niveles y no depende de ampliaciones ni fricción (D-035).

## Subtareas comunes

Se conservan F5-N.a–g de D-035. F5-1.h es la prueba manual separada aprobada en el lote de N1. Las pruebas manuales del usuario se agrupan al cierre de cada nivel (D-039, punto 11).

| ID | Contenido | Ejecución |
|---|---|---|
| F5-N.a | Escenario y ambientación | Claude; diseño Codex |
| F5-N.b | Física predominante | Codex código/pruebas asignados; Claude configuración/integración |
| F5-N.c | Objetivos y obstáculos | Codex lógica asignada; Claude montaje/pruebas |
| F5-N.d | Enemigos e interacciones | Codex IA/pruebas; Claude montaje/pruebas Unity |
| F5-N.e | Pruebas individuales | Claude ejecuta; Codex revisa |
| F5-N.f | Pruebas cooperativas | Claude ejecuta; Codex revisa; usuario dos laptops |
| F5-N.g | Validación, regresión y build | Claude; revisión Codex |

## N1 — El Experimento (F5-03; F5-1.a–h)

Fuente: D-039, punto 1; D-042; diseño y lote enlazados arriba. Laboratorio ampliado en **escena derivada** `Campana/N1_Experimento`, con GUID y NavMesh propios; se conserva el laboratorio original del MVP. Tres zonas: llegada, contención y núcleo de pruebas. La ruta obligatoria se resuelve con empuje, movimiento, salto e interacción; gravedad disponible como alternativa, sin exigirla. No se añaden mecanismos, placas de presión, paneles de impacto ni terminales obligatorias a esta base (D-039, punto 1; resolución del diseño de N1).

El diseño de N1 conserva menciones históricas a uno/cinco Centinelas y P-024: **prevalece D-042**, que resuelve esa propuesta con **dos**, uno en Z2 y otro en Z3. No se modifica aquel documento dentro de DOC-D039.

| ID | Contenido vigente / aceptación |
|---|---|
| F5-1.a | Tres zonas conectadas con rodeos, montadas con primitivas y módulos existentes; escena y NavMesh propios, sin modificar los del laboratorio. |
| F5-1.b | Cinco cajas y empuje/gravedad con los datos del MVP en ambas composiciones; catálogo coincidente. Ruta obligatoria solo con empuje, gravedad para alternativas. |
| F5-1.c | Dos estabilizadores A/B, checkpoints y recuperación del MVP; salida con A+B, sin exigir neutralización. Cierre provisional hasta implementar la transición real N1→N2 (P-023). |
| F5-1.d | Dos Centinelas Z2/Z3, identidad estable por instancia, soporte de varias plantillas Offline/Fusion y pruebas. Reglas de neutralización y recuperación del MVP; el laboratorio conserva uno (D-042). |
| F5-1.e | Recorridos individuales del diseño: ruta solo empuje, evasión, alternativas con gravedad, recuperación de objetos, derribo/checkpoints, R y bordes de victoria. |
| F5-1.f | Recorridos 2P: ambos roles, acciones simultáneas, persistencia de neutralización, entrada tardía, desconexión, reinicio y victoria; T1–T10 del diseño. |
| F5-1.g | Regresión del laboratorio T11 tras cada cambio de simulación; carga en ejecutable T12, ventanas b/c incluidas; EditMode completo, logs sin errores bloqueantes y build de N1. |
| F5-1.h | Prueba manual del usuario sin guía en 1P y dos laptops; acta de orientación, duración y bloqueos. |

Estados a fecha de esta transcripción: F5-1.a/b/c/d **En pruebas**, integradas en `main` según PROGRESO/base `5164693`; no se declara completado el recorrido del nivel. F5-1.e–h **Pendiente**. QA-ARN y F5-MAG **En pruebas** por la asignación actual; Claude ejecuta sus pruebas. No hay evidencia nueva de Unity producida por DOC-D039.

## N2 — Campo Magnético (F5-04; F5-2.a–g)

Sustituye «Gravedad Rota». **Magnetismo como física principal**, sin retirar la gravedad disponible desde N1; al menos un encuentro obligatorio combina gravedad y magnetismo (D-036, puntos 1–3; D-039, punto 2). F5-04 depende de la tarea técnica propia **F5-MAG**, de N1 y de la transición/progreso comprometidos. La forma genérica de objetivos es **Pendiente de decisión (P-020)**, [F5-N1_DISENO.md §9](F5-N1_DISENO.md#9-decisiones-o-reglas-nuevas-propuestas); no se hereda como requisito el transporte de un núcleo del borrador gravitacional anterior.

| ID | Contenido comprometido / aceptación |
|---|---|
| F5-2.a | Montaje del prototipo acotado de D-036: cajas, un anclaje fijo y un mecanismo, con apoyos seguros. Grúa, rieles, cerraduras y placas levitantes solo tras validar el prototipo; no son requisitos añadidos a la entrega. |
| F5-2.b | Polaridad +/− sobre metal, atracción/repulsión entre objetos; cada jugador usa ambos signos. Dos cargas por signo compartidas por el equipo, persistentes hasta retirada explícita, con aviso al límite. 10–15 s solo como alternativa de balance a probar. Radio/fuerza acumulada/velocidad acotados, cada pareja una vez; host resuelve simultaneidad y replica poses, polaridad, vencimiento por tick y estado del mecanismo (D-036, puntos 5–6). |
| F5-2.c | Encuentro obligatorio de gravedad + magnetismo, viable en 1P. Varias soluciones, recuperación local y reinicio del mecanismo. Señales de signo, silueta, duración y relación activa; distinguir metal decorativo, manipulable e imán fijo (D-036, puntos 2, 7–8). |
| F5-2.d | Integración de enemigos conforme a F5-08 y al objetivo recortable D-039, punto 4; adherir un Centinela solo lo inmoviliza temporalmente. Recolector como variante del Anulador, con pulsos anunciados que no anulan permanentemente la solución (D-036, punto 9). No se conserva la exclusión antigua de Guardián/Anulador de la campaña comprometida. |
| F5-2.e | Recorrido completo 1P y encuentro obligatorio combinado; ambas polaridades por el mismo jugador, límite compartido y retirada explícita. Pruebas de caducidad: persistencia sin vencimiento en el prototipo actual, vencimiento de efectos temporales y, si se ensaya la alternativa de duración, su expiración/recuperación sin convertirla en regla aprobada. Objetos perdidos/atascados, recuperación local y reinicio. |
| F5-2.f | Cargas simultáneas y límite compartido resueltos por host; desconexión durante interacción, entrada tardía con cargas/mecanismo activos y recuperación. Estado convergente de poses, polaridad, vencimiento por tick y mecanismo; quien queda solo puede terminar con ambos signos disponibles (D-036, puntos 1 y 5–8). |
| F5-2.g | Validación conjunta de encuentro combinado, legibilidad, recuperación y estados magnéticos; regresión N1/laboratorio, ventanas b/c en ejecutable N2, pruebas 1P/2P y prueba manual del usuario al cierre. |

## N3 — Acceso al Núcleo (F5-05; F5-3.a–g)

Concentra el viento y NEXUS antes situados en niveles 4 y 5. **Viento sobre objetos, un encuentro combinado y NEXUS mínimo de dos fases ambientales**, todo viable para una persona, sin daño directo (D-035; D-039, punto 3). No se conservan las tres fases del borrador anterior ni se exige fricción.

| ID | Contenido comprometido / aceptación |
|---|---|
| F5-3.a | Acceso al núcleo y desenlace en N3, con primitivas y módulos existentes; sin depender de las ampliaciones 4/5. |
| F5-3.b | Viento sobre objetos con reglas/datos compartidos y adaptadores mínimos Offline/Fusion (F5-02; D-039/D-041). |
| F5-3.c | Viento sobre objetos y un encuentro combinado; varias soluciones, checkpoints y recuperación sin bloqueos. Objetivos genéricos: Pendiente de decisión (P-020). |
| F5-3.d | NEXUS con dos fases de neutralización ambiental viables en 1P y 2P, conservando el desenlace; enemigos nuevos conforme al objetivo y recortes de F5-08. |
| F5-3.e | Recorrido individual hasta el final, encuentro combinado y ambas fases ambientales; recuperación y reintento sin bloqueo. |
| F5-3.f | Recorrido cooperativo y estado compartido del viento, mecanismos y fases; final verificable en 2P sin exigir un compañero para soluciones indispensables. |
| F5-3.g | Regresión del laboratorio tras cambios de simulación, ventanas b/c en ejecutable N3, recorrido completo de campaña 1P/dos laptops y prueba manual al cierre; congelación el 3-dic. |

## Enemigos de campaña (F5-08)

Se intenta integrar **Centinela, Guardián, Anulador y Recolector** dentro de los tres niveles comprometidos, con IA y pruebas de Codex (D-039, punto 4). Guardián y Anulador dejan de estar reservados a los antiguos niveles que ya no forman parte de la entrega. Se conserva su identidad del GDD: Guardián pesado y resistente al desplazamiento; Anulador con interferencia temporal. Recolector es una variante del Anulador, con pulsos anunciados y sin anular permanentemente la solución ambiental (D-036, punto 9).

Guardián, Anulador y Recolector son objetivos planificados y presupuestados, **recortables solo si fallan los controles del 20 o 27-nov y después de Blender/decoración/salas opcionales**. Los tres niveles terminables tienen prioridad. NEXUS conserva sus dos fases y el desenlace (D-039, puntos 4 y 9). La única cantidad y ubicación de enemigos fijada aquí es la de N1, dos Centinelas en Z2/Z3 (D-042).

## Calendario y recorte

Fuente: D-039, puntos 7–11; decisión final de composiciones D-041.

| Periodo | Resultado / control |
|---|---|
| 14–20 nov | Cierre F4-06/F4-07 y respaldo; decisión Single resuelta por D-041; N1 terminable y prototipo magnético. Control 20-nov. |
| 21–27 nov | N2, transición N1→N2, progreso y viento en ambos modos. Control 27-nov; si falla, N3 se reduce al mínimo. |
| 28 nov–3 dic | N3 y NEXUS; recorrido completo 1P/dos laptops; congelación de contenido 3-dic. |
| 4–9 dic | Defectos, regresión, rendimiento, demostración y paquete final; candidato 9-dic. |
| 10 dic | Entrega del MVP más tres niveles, 1P/2P. |

Orden: **Blender, decoración y música adicional → salas y encuentros opcionales → enemigos nuevos (Guardián, Anulador, Recolector) → mecanismos nuevos → repeticiones del jefe**, manteniendo dos fases. Piloto Blender opcional después de F4-06, media jornada y aplazable si retrasa integración. No se recortan pruebas, recuperación, 1P/2P, cuatro habilidades, combinación obligatoria gravedad+magnetismo, NEXUS ni desenlace. Si no cabe el mínimo, Claude presenta al usuario la renegociación de fecha o alcance; este documento no la aprueba.

## Decisiones pendientes que no se transcriben como reglas

| Referencia existente | Estado / límite |
|---|---|
| P-020 — F5-N1_DISENO.md §9 | **Pendiente de decisión (P-020)**: objetivos genéricos de N2/N3; se decide con el diseño de N2. N1 mantiene dos estabilizadores. |
| P-023 — F5-N1_DISENO.md §9 | **Pendiente de decisión (P-023)**: detalles de transición, aviso/tiempo, R tras victoria y quién conserva progreso; transición autoritativa y reanudar al inicio del último nivel ya comprometidos por D-039, punto 5. |

P-024 está resuelta por D-042 con dos Centinelas. P-021/P-022 no se incorporan a N1; el diseño revisado y D-039, punto 1, mantienen la base sin mecanismos nuevos. Esta actualización no autoriza reglas, valores de balance ni alcance adicionales.
