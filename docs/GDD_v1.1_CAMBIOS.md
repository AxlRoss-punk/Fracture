# GDD v1.1 — textos de reemplazo (DOC-D039)

Fecha: 2026-11-14. Estado: **En revisión documental**. Base: `5164693`.

Documento de origen: [FRACTURE_Reality_Warfare_GDD_v1.0.docx](FRACTURE_Reality_Warfare_GDD_v1.0.docx), leído mediante `python -I`, `zipfile` y XML, sin modificarlo. Claude generará un **nuevo** `.docx` v1.1 tras revisar este texto. Los rótulos «Destino» y «Origen» son instrucciones editoriales; el contenido bajo «Texto de reemplazo» o «Texto de inserción» es el texto exacto que se incorpora. Las secciones no enumeradas conservan su texto v1.0.

Fuentes aprobadas: [DECISIONES.md](DECISIONES.md), D-035, D-036 y D-039–D-042. D-039 adelanta la campaña y el prototipo de D-035/D-036 al 10-dic; D-041 cierra la prueba de Single y mantiene las dos composiciones. Las propuestas no se convierten en reglas por aparecer en este documento.

## Portada, versión e historial

**Destino:** conservar los títulos de portada «GAME DESIGN DOCUMENT», «FRACTURE: REALITY WARFARE» y «Shooter 3D de combate ambiental y manipulación física». Sustituir la tabla de portada (v1.0: «Versión | 1.0 — Diseño inicial»). Insertar el historial después de la tabla, antes de «Documento base de diseño…».

**Origen:** D-035/D-036/D-039/D-041/D-042; fecha y versión de DOC-D039. Los demás campos se conservan de v1.0.

**Texto de reemplazo de la tabla:**

| Campo | Definición |
|---|---|
| Versión | 1.1 — Campaña compacta y alcance de entrega actualizado |
| Fecha | 14 de noviembre de 2026 |
| Materia | Realidad Virtual |
| Motor | Unity |
| Plataforma | PC (Windows) |
| Modo | Campaña individual y cooperativa online |
| Tecnología de red | Photon Fusion 2 |
| Estado | Diseño actualizado según decisiones aprobadas |

**Texto de inserción:**

### Historial de cambios

| Versión | Fecha | Cambios | Fuentes |
|---|---|---|---|
| 1.0 | 2026-10-29 | Diseño inicial; se conserva el documento original. | GDD v1.0 |
| 1.1 | 2026-11-14 | Tres niveles comprometidos para el 10-dic, con viento y NEXUS en N3; ampliaciones 4 y 5 opcionales. Cinco físicas, fricción opcional y magnetismo principal en N2. Dos composiciones, mecánicas nuevas en ambas. Dos Centinelas en N1. Aceptación, controles, congelación y recortes de campaña actualizados. | D-035/D-036/D-039/D-041/D-042 |

## §1.2 «Ficha de juego»

**Destino:** sustituir solo la celda «Definición» de la fila «Estructura» (v1.0: «Cinco niveles principales»); conservar las demás filas.

**Origen:** D-035 y D-039.

**Texto de reemplazo:**

Tres niveles comprometidos, con desenlace en el tercero; niveles 4 y 5 como ampliaciones opcionales posteriores. La campaña de cinco niveles se conserva como visión del GDD v1.0.

## §2.1 «Seis pilares»

**Destino:** sustituir las seis líneas bajo ese encabezado.

**Origen:** D-035 mantiene los seis pilares; D-036 modifica el segundo. Los otros cinco conservan el texto v1.0.

**Texto de reemplazo:**

1. Combate indirecto: el entorno es el recurso ofensivo principal.
2. Manipulación física: cinco físicas contempladas —empuje, gravedad, magnetismo, viento y fricción—; empuje, gravedad, magnetismo y viento comprometidas, fricción opcional para las ampliaciones.
3. Libertad creativa: diferentes soluciones viables para un mismo problema.
4. Cooperación: acciones combinadas entre dos jugadores, sin obligar a jugar acompañado.
5. Enemigos y jefes estratégicos: vulnerabilidades basadas en física y escenario.
6. Progresión y rejugabilidad: desafíos y combinaciones de creciente complejidad.

## §4.4 «Habilidades principales»

**Destino:** sustituir todo el contenido bajo ese encabezado hasta «4.5 Combinación de habilidades».

**Origen:** empuje y gravedad conservan v1.0; magnetismo y fricción opcional, D-036, puntos 1–9; viento sobre objetos, D-039, punto 3. D-039, punto 2, mantiene el prototipo mínimo.

**Texto de reemplazo:**

### Empuje cinético

Aplica una fuerza dirigida a objetos o enemigos: desplazar obstáculos, provocar colisiones, activar mecanismos o hacer caer enemigos.

### Alteración gravitacional

Modifica temporalmente la gravedad en zonas u objetos seleccionados: elevar elementos, habilitar rutas y desestabilizar enemigos. Está disponible desde N1 como alternativa; ningún objetivo obligatorio de N1 la exige. En N2 al menos un encuentro obligatorio combina gravedad y magnetismo.

### Magnetismo

Disparo de polaridad +/− sobre objetos metálicos, con atracción o repulsión entre objetos. Cada jugador dispone de ambas polaridades; repartir los signos entre compañeros es voluntario y ninguna solución indispensable depende de mantener dos jugadores conectados.

El prototipo inicial se limita a cajas, un anclaje fijo y un mecanismo. Empieza con **dos cargas por signo compartidas por el equipo**, persistentes hasta su retirada explícita, con aviso al alcanzar el límite. La duración de **10–15 s** es una alternativa de balance a probar, no la caducidad obligatoria del prototipo actual. Grúa, rieles, cerraduras y placas levitantes, con guía y amortiguación, solo se consideran tras validar el prototipo.

La fuerza tiene radio, fuerza acumulada y velocidad acotados; cada pareja se calcula una vez. En red se replican poses, polaridad, vencimiento por tick y estado de mecanismos, y el host resuelve los cambios simultáneos. La representación del vencimiento no impone una duración finita a las cargas persistentes.

La presentación comunica signo, silueta del objeto afectable, duración y relación activa, distinguiendo metal decorativo, metal manipulable e imanes fijos. Hay apoyos seguros, recuperación local y reinicio del mecanismo para evitar bloqueos. Adherir un Centinela solo lo inmoviliza temporalmente. El Recolector, variante del Anulador, usa pulsos anunciados y no anula permanentemente la solución ambiental.

### Corrientes de viento

Viento sobre objetos, combinado con las habilidades anteriores. Es la física principal de N3 «Acceso al Núcleo», que incluye un encuentro combinado y NEXUS.

### Alteración de fricción — opcional

Vuelve resbaladizas superficies específicas: provocar deslizamientos y combinar la pérdida de tracción con otras fuerzas. Queda aplazada a las ampliaciones opcionales y fuera de la entrega del 10-dic. Las cuatro habilidades comprometidas son empuje, gravedad, magnetismo y viento.

## §4.5 «Combinación de habilidades»

**Destino:** sustituir el párrafo completo.

**Origen:** D-036, puntos 1–3 y 8; D-039, puntos 1–3 y 5; principio secuencial de v1.0.

**Texto de reemplazo:**

Empuje, gravedad, magnetismo y viento se combinan para resolver encuentros mediante el entorno. En N1 la ruta obligatoria utiliza empuje y la gravedad permite alternativas. N2 exige al menos un encuentro de gravedad y magnetismo; aligerar una pieza para que el imán la levante es un ejemplo, no una solución única prescrita. N3 incluye viento sobre objetos y un encuentro combinado. En cooperación un jugador puede preparar una interacción mientras el otro la ejecuta simultáneamente; en solitario los efectos y la secuencia deben permitir resolverla sin compañero. Cada jugador puede utilizar ambos signos magnéticos. Se favorecen varias soluciones viables, apoyos seguros y recuperación sin bloqueos. Las combinaciones de fricción quedan para las ampliaciones opcionales.

## §4.6 «Reglas de viabilidad»

**Destino:** sustituir las cinco líneas. Ajuste de coherencia: «Los efectos serán temporales» no debe imponer caducidad a las cargas persistentes de §4.4.

**Origen:** D-036, puntos 5–8; D-039, punto 5. Se conservan las restricciones restantes de v1.0.

**Texto de reemplazo:**

- Solo determinados objetos y superficies serán modificables; se identificarán visualmente.
- Los efectos tendrán límites claros. Las cargas magnéticas del prototipo son persistentes, con retirada explícita y límite compartido de dos por signo; 10–15 s queda como alternativa de balance a probar.
- Los elementos clave de una misión no podrán quedar bloqueados permanentemente.
- Los puzzles tendrán reinicio o recuperación ante estados imposibles; el magnetismo incluye apoyos seguros, recuperación local y reinicio del mecanismo.
- No se intentará simular todas las leyes físicas ni destruir el escenario completo.

## §5.1 «Campaña individual»

**Destino:** sustituir el párrafo completo; §§5.2 y 5.3 conservan v1.0.

**Origen:** D-035; D-039, puntos 3 y 5; D-041.

**Texto de reemplazo:**

Los tres niveles comprometidos serán completables con una persona, incluido NEXUS con sus dos fases ambientales. Combinar habilidades secuencialmente exigirá planificación, pero ningún obstáculo indispensable requerirá un segundo jugador. Para la entrega del 10-dic el individual mantiene la composición offline, con lógica pura compartida con el cooperativo Fusion. Las habilidades y mecánicas nuevas funcionan en ambas composiciones.

## §6 «Enemigos e IA»

**Destino:** sustituir todo el contenido de la sección hasta «7. ESTRUCTURA DE CAMPAÑA».

**Origen:** descripciones de Centinela/Guardián/Anulador y neutralización, v1.0; Recolector, D-036, punto 9; planificación y recortabilidad, D-039, puntos 4 y 9; N1, D-042.

**Texto de reemplazo:**

### Centinela

Robot básico: patrulla, detecta, persigue o ataca y reacciona a caídas, empujes y choques. N1 tiene dos Centinelas: uno en la zona 2 y otro en la zona 3, con las reglas del MVP. El laboratorio del MVP conserva uno. La identidad de cada instancia y el soporte de varias plantillas se mantienen en las dos composiciones. Adherir un Centinela con magnetismo solo lo inmoviliza temporalmente.

### Guardián

Defensor pesado, resistente al desplazamiento; exige aprovechar peligros, superficies o mecanismos.

### Anulador

Unidad especial que interfiere temporalmente con ciertas alteraciones; puede neutralizarse mediante elementos del escenario.

### Recolector

Variante del Anulador con pulsos anunciados que no anula permanentemente la solución ambiental.

Se intenta integrar Centinela, Guardián, Anulador y Recolector en la campaña de tres niveles. Los enemigos nuevos son un objetivo planificado y presupuestado, con IA y pruebas a cargo de Codex, pero recortable: Guardián, Anulador y Recolector solo se recortan si fallan los controles del 20 o 27-nov, después de Blender, decoración y salas opcionales. Los tres niveles terminables tienen prioridad.

Los enemigos podrán neutralizarse con colisiones, caídas, trampas y mecanismos; sus vulnerabilidades deben comunicarse visualmente. Sus comportamientos serán progresivos y técnicamente viables, sin requerir aprendizaje automático. No hay daño directo.

## §7 «Estructura de campaña»

**Destino:** sustituir la tabla de cinco niveles y el párrafo posterior.

**Origen:** D-035; D-036, puntos 1–4; D-039, puntos 1–5; D-042.

**Texto de reemplazo:**

La entrega del 2026-12-10 comprende el MVP F0–F4 y esta campaña compacta, en individual y cooperativo de dos jugadores:

| Nivel | Escenario / identidad | Física y objetivo comprometidos |
|---|---|---|
| 1. El Experimento | Laboratorio ampliado en una escena de campaña derivada; se conserva `Mision_Laboratorio` del MVP. | Empuje en la ruta obligatoria, gravedad disponible como alternativa, dos Centinelas en zonas 2 y 3, salida hacia N2 y sin mecanismos nuevos. |
| 2. Campo Magnético | Prototipo magnético mínimo: cajas, un anclaje fijo y un mecanismo. | Magnetismo principal; ambos signos por jugador y dos cargas por signo compartidas; al menos un encuentro obligatorio de gravedad + magnetismo. |
| 3. Acceso al Núcleo | Acceso a NEXUS y desenlace de la campaña. | Viento sobre objetos, un encuentro combinado y NEXUS mínimo con dos fases ambientales, viables en solitario. |

Cada nivel combina exploración, encuentros ambientales y un objetivo de progreso, con varias soluciones y recuperación sin bloqueos. El recorrido de aceptación es menú→N1→N2→N3→final en 1P y 2P, con transiciones autoritativas, checkpoints y reanudación al inicio del último nivel alcanzado.

Los niveles 4 y 5 quedan como ampliaciones opcionales fuera de esta entrega; se evalúan después de cerrar y probar los tres comprometidos y no contienen información necesaria para entender o terminar la historia. Viento y NEXUS pasan a N3. La campaña de cinco niveles permanece como visión del GDD v1.0.

## §8.1 «Jefe final: NEXUS»

**Destino:** sustituir el párrafo completo.

**Origen:** v1.0; D-035; D-039, puntos 3 y 9.

**Texto de reemplazo:**

La IA controla sistemas que alteran la gravedad, desplazan objetos, levantan barreras y activan defensas. En N3 «Acceso al Núcleo», el jugador identifica y desactiva mecanismos que protegen el núcleo. El NEXUS mínimo tiene dos fases ambientales, viables tanto en solitario como en cooperación, y se neutraliza mediante el entorno, sin daño directo. NEXUS y el desenlace no se recortan; pueden recortarse repeticiones del jefe, conservando sus dos fases.

## §9 «Progresión y rejugabilidad»

**Destino:** sustituir las cinco líneas.

**Origen:** D-035/D-036; D-039, puntos 1–5. P-023 de [F5-N1_DISENO.md §9](LevelDesign/F5-N1_DISENO.md#9-decisiones-o-reglas-nuevas-propuestas) delimita lo no decidido.

**Texto de reemplazo:**

- Empuje principal en N1, con gravedad disponible como alternativa; magnetismo principal en N2, con al menos un encuentro obligatorio de gravedad + magnetismo; viento y combinaciones en N3.
- Puntos de control para reducir repeticiones innecesarias.
- Reanudación al inicio del último nivel alcanzado y transiciones autoritativas entre los tres niveles.
- Recuperación y reintento cuando un personaje cae o un desafío falla.
- Encuentros con más de una solución mediante objetos y combinaciones.
- Exploración de rutas, variaciones de resolución y experiencia individual/cooperativa.

Pendiente de decisión (P-023, `docs/LevelDesign/F5-N1_DISENO.md` §9): aviso y tiempo de transición, comportamiento de R tras la victoria en el flujo de campaña y quién conserva el progreso. El compromiso de reanudar al inicio del último nivel alcanzado está aprobado; estos detalles no quedan fijados aquí.

## §12 «Tecnología y arquitectura»

**Destino:** sustituir las cinco líneas introductorias, antes de «12.1 Observaciones técnicas».

**Origen:** v1.0; D-039, punto 6, resuelto por D-041.

**Texto de reemplazo:**

- Unity como motor 3D; C# para los sistemas del juego.
- Photon Fusion 2, Host Mode, para sesiones y sincronización cooperativa.
- Para el 10-dic se mantienen dos composiciones: individual offline y cooperativo Fusion, con lógica pura compartida, reglas y datos compartidos y adaptadores mínimos. Las habilidades y mecánicas nuevas funcionan en ambas. No se migra a `GameMode.Single` para esta entrega (D-041).
- Módulos previstos: controlador FPS, habilidades, objetos interactivos, IA, misiones, niveles, checkpoints, interfaz, red y guardado básico.
- Herramientas de IA como apoyo a documentación, programación y pruebas, siempre con revisión funcional.

## §12.1 «Observaciones técnicas»

**Destino:** sustituir las tres líneas completas.

**Origen:** D-036, puntos 4–8; D-039, punto 10; D-040; D-041, puntos 1, 3 y 5.

**Texto de reemplazo:**

- Priorizar simulación física con autoridad definida; sincronizar y probar objetos y efectos en red desde etapas tempranas. El host resuelve los cambios simultáneos del magnetismo; cada pareja se calcula una vez, con radio, fuerza acumulada y velocidad acotados. Replicar poses, polaridad, vencimiento por tick y estado de mecanismos; mantener las cargas persistentes del prototipo sin imponerles caducidad finita.
- Aplicar gravedad local a objetos o zonas concretas antes que modificar globalmente la física de toda la escena.
- Validar primero cajas, un anclaje fijo y un mecanismo magnético; grúa, rieles, cerraduras y placas levitantes, con guía y amortiguación, solo tras esa validación. Proporcionar apoyos seguros, recuperación local y reinicio del mecanismo.
- Para superficies resbaladizas, evaluar Physics Materials y una implementación controlada compatible con el movimiento de personajes únicamente al abordar la fricción opcional.
- Mantener reglas y datos compartidos y adaptadores mínimos Offline/Fusion para las mecánicas nuevas. Las diferencias de juego heredadas entre composiciones —cápsula, altura de los rayos del Centinela, gracia tras R completo, gravedad durante el derribo y pose— se conservan; unificarlas requiere una decisión propia.
- Reutilizar por piezas el arnés de equivalencia como regresión de campaña, con revisión y prueba propias, sin integrar el prototipo de Single. Medir en el ejecutable de N1–N3 las ventanas b/c de carga sintética aplazadas por D-040: gravedad/empuje alternados y expulsión/derribo. Las cifras de FPS son informativas, sin umbral nuevo aprobado.
- Repetir la regresión del laboratorio tras cada cambio de simulación y conservar el respaldo del MVP sin sobrescribirlo.

## §13.1 «Compromiso inicial»

**Destino:** sustituir las cinco líneas completas. §13.2 conserva sus exclusiones v1.0; insertar la precisión siguiente al final de §13.2, después de «Las ampliaciones no comprometen…».

**Origen:** D-035/D-036/D-039/D-041.

**Texto de reemplazo de §13.1:**

- Entrega del 2026-12-10: MVP F0–F4 más campaña narrativa compacta de tres niveles, con desenlace en N3.
- Modo individual offline y cooperativo online para dos jugadores con Photon Fusion 2 Host Mode; dos composiciones con lógica pura compartida y mecánicas nuevas en ambas.
- Cuatro habilidades físicas comprometidas y combinables: empuje, gravedad, magnetismo y viento. Fricción como quinta física opcional.
- Combate indirecto, enemigos IA, elementos interactivos y NEXUS con dos fases ambientales. Se intenta integrar Centinela, Guardián, Anulador y Recolector; los tres últimos son recortables en las condiciones y orden de §14.
- Interfaz, checkpoints, transiciones autoritativas y reanudación al inicio del último nivel alcanzado, con varias soluciones y recuperación sin bloqueos.

**Texto de inserción al final de §13.2:**

Los niveles 4 y 5 y la fricción están fuera de la entrega del 10-dic. Son ampliaciones opcionales procedentes de la visión de cinco niveles del GDD v1.0, a evaluar después de cerrar y probar la campaña de tres niveles, sin contenido imprescindible para su desenlace.

## §14 «Plan de desarrollo»

**Destino:** sustituir la tabla de fases completa por el texto, tabla y párrafos siguientes.

**Origen:** D-039, puntos 6–11; D-041 sustituye la migración prevista por la decisión de mantener Offline/Fusion; D-040 para las cargas sintéticas.

**Texto de reemplazo:**

La campaña compacta del 10-dic tiene riesgo alto. Se construye con primitivas y módulos existentes, usando ProBuilder si está disponible. La prueba corta de Single prevista para el 16-nov, con decisión hasta el 18-nov, queda resuelta por D-041: la entrega mantiene las dos composiciones, individual offline y cooperativo Fusion.

| Periodo | Trabajo y control |
|---|---|
| 14–20 noviembre | F4-06/F4-07, .zip de respaldo del MVP, decisión de Single resuelta por D-041, N1 terminable y prototipo del magnetismo. Control el 20-nov. |
| 21–27 noviembre | N2, transición N1→N2, progreso y viento en ambos modos. Control el 27-nov; si no se cumple, N3 se reduce al mínimo. |
| 28 noviembre–3 diciembre | N3 y NEXUS; recorrido completo en 1P y en dos laptops. Congelación de contenido el 3-dic. |
| 4–9 diciembre | Defectos, regresión, rendimiento, demostración y paquete final; candidato el 9-dic. |
| 10 diciembre | Entrega del MVP y los tres niveles en 1P y 2P. |

Orden de recorte: Blender, decoración y música adicional → salas y encuentros opcionales → enemigos nuevos (Guardián, Anulador, Recolector) → mecanismos nuevos → repeticiones del jefe, conservando sus dos fases. Los enemigos nuevos solo se recortan si fallan los controles del 20 o 27-nov y después de los recortes anteriores. El piloto opcional de Blender se mantiene después de F4-06, limitado a media jornada, y se aplaza si retrasa la integración.

No se recortan pruebas, recuperación, 1P/2P, las cuatro habilidades, la combinación obligatoria de gravedad y magnetismo, NEXUS ni el desenlace. Si ese mínimo no cabe, Claude presenta al usuario la renegociación de fecha o alcance.

El .zip de respaldo del MVP se prueba extraído y se conserva con su SHA-256, sin sobrescribirlo. La campaña se desarrolla en ramas propias; solo entra a `main` lo revisado y probado, con regresión del laboratorio tras cada cambio de simulación. Las ventanas sintéticas b/c aplazadas por D-040 se miden en el ejecutable de N1–N3.

Codex escribe magnetismo, viento, NEXUS, progresión, IA y sus pruebas, y redacta el diseño N1–N3. Claude construye escenas, integra, prueba, genera builds y mantiene registros. Las pruebas manuales del usuario se agrupan al cierre de cada nivel.

## §16 «Criterios de aceptación»

**Destino:** sustituir las diez líneas completas.

**Origen:** v1.0; D-035/D-036; D-039, puntos 3–5, 9 y 10; D-040/D-041/D-042.

**Texto de reemplazo:**

1. Control FPS funcional en un espacio 3D.
2. Empuje, gravedad, magnetismo y viento activables sobre objetivos válidos en ambas composiciones; fricción fuera de la aceptación de esta entrega.
3. Combate indirecto capaz de neutralizar enemigos sin daño directo; dos Centinelas en N1, uno en zona 2 y otro en zona 3.
4. Varios encuentros con múltiples soluciones posibles; al menos un encuentro obligatorio de N2 combina gravedad y magnetismo, y N3 incluye un encuentro combinado con viento sobre objetos.
5. Recorrido menú→N1→N2→N3→final completo por una persona y en cooperativo de dos.
6. Conexión cooperativa y sincronización coherente de habilidades, objetos, enemigos y objetivos, con transiciones autoritativas.
7. Checkpoints, reanudación al inicio del último nivel alcanzado y recuperación sin bloqueos. Detalles de transición y conservación del progreso: Pendiente de decisión (P-023, `docs/LevelDesign/F5-N1_DISENO.md` §9).
8. Tres niveles terminables con progresión narrativa y NEXUS de dos fases ambientales, vencible en solitario y cooperativo. Las ampliaciones 4 y 5 no son dependencias del cierre.
9. Interfaz comprensible y ausencia de errores críticos que bloqueen el final.
10. Regresión del laboratorio tras cada cambio de simulación y mediciones en el ejecutable de N1–N3, incluidas las ventanas b/c aplazadas por D-040, con cifras de FPS informativas y sin introducir un umbral nuevo.

## Pendientes para la generación e integración

Claude debe revisar estos reemplazos, generar el `.docx` v1.1 sin alterar v1.0 y generar la copia Word de [CHECKLIST_F5.md](CHECKLIST_F5.md). Diseño vigente de N1: [F5-N1_DISENO.md](LevelDesign/F5-N1_DISENO.md), leído con la resolución posterior D-042 de su P-024. P-020 (objetivos genéricos) y P-023 (detalle de transición/progreso) siguen pendientes según §9 de ese diseño; este documento no los aprueba.
