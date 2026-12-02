# D-051 (pedida como D-050) — Postura independiente de Codex: contenido y propósito de los niveles

Fecha de análisis: **2026-12-02**, según el escenario del encargo. Estado: **propuesta para contraste con Claude y decisión del usuario; no autoriza implementación**.

**Recomiendo mejorar dos encuentros de los niveles existentes, conectar sus acciones con la historia y, como ampliación recortable, ensamblar un único dispositivo con dos piezas al comienzo de N1. Para ese paquete propongo congelar contenido al terminar el 5-dic, conservar el candidato del 9-dic y entregar el 10-dic.** El cambio consume dos días del margen de estabilización: el riesgo es medio-alto. Si se mantiene la congelación del 3-dic, recomiendo solo la variante reducida descrita más abajo. Ninguna de las dos convierte la campaña en una experiencia larga ni satisface íntegramente las nueve peticiones.

El problema descrito merece atención: una campaña terminable puede seguir sintiéndose como tres pruebas de físicas. Una nueva paleta, más pasillos, enemigos más resistentes o una lista de objetos por recoger no garantizan decisiones interesantes. La ampliación debe dar al jugador un motivo para actuar, algo que preparar y una consecuencia que pueda reconocer.

## Base documental y límites del análisis

- Leídos AGENTS.md, GDD v1.0 completo —en particular §§1, 3, 4.3, 9 y 13—, MVP, checklist maestro, PROGRESO, DECISIONES y RESPONSABLES; además, la petición, BACKLOG_P2 y CAMPANA_F5. Las decisiones posteriores precisan el compromiso de entrega del GDD: tres niveles, empuje/gravedad/magnetismo/viento, dos composiciones y desenlace en N3.
- La petición no existe aún en este worktree: se leyó, sin modificarla, en `D:/RV/Fracture/docs/LevelDesign/D-050_PETICION_USUARIO.md`. También se contrastaron DECISIONES y BACKLOG_P2 de la carpeta principal. CAMPANA_F5 coincide entre ambas carpetas; sus estados históricos no sustituyen la situación comunicada en el encargo.
- **Colisión de ID:** DECISIONES de la carpeta principal ya llama D-050 a la decisión aprobada del 1-dic sobre desgaste visual. Este documento usa el nombre solicitado, pero trata la petición de contenido del **2-dic**. Claude debe asignarle una referencia inequívoca al consolidarla, conservando la decisión visual anterior.
- Se toma como base funcional declarada **F5-10c12**, N1–N3 terminables en 1P/2P y pase visual realizado. Eso no acredita por sí solo la demostración final ni todos los recorridos pendientes de la build. En este encargo no se ejecutó Unity ni se inspeccionó el ejecutable.
- Contexto local de escritura: rama `codex/F5-10e-vfx`, HEAD `0e163e133e62de675487c85f4610a8bef34ea87d`. Hay cambios de VFX preexistentes; no se modifican ni se consideran integrados por este informe.
- ShooterVR se analiza **a partir de la bitácora incluida en la petición**, sin inspeccionar aquel proyecto ni certificar que sus scripts o recursos se puedan portar. Se consultaron también la guía de estilo F5-10 y los servicios existentes de habilidades para acotar la propuesta; no es una auditoría de implementación.
- Orientación de oficio: skill `unity:using-unity`, `craft-game-floors` y referencias `playable-loop.md` y `game-feel.md`. Se aplica la relación entre objetivo, presión y respuesta visible. No se realiza una evaluación visual con puntuaciones sin imágenes ni se aplican sus recetas de pausa o cambios de motor.

Las horas siguientes son **estimaciones de trabajo efectivo por ejecutor**, con incertidumbre aproximadamente del 30–50 % en sistemas nuevos. Codex incluye diseño/código/pruebas de reglas y revisión; Claude incluye montaje, importación, integración y pruebas observadas. La regresión global final se presupuesta aparte. No son horas ya trabajadas ni tiempo de generación de respuestas. Las filas se solapan; solo el presupuesto del paquete es sumable.

## 1. Escenarios demasiado cortos

**Propongo:** conservar N1–N3 y revisar la secuencia de dos encuentros, uno en N1 y otro en N2, con los actores, objetos y objetivos actuales. El patrón es reconocer el problema → preparar una solución → ejecutarla bajo presión → ver qué cambió. Puede requerir pequeñas modificaciones de geometría y NavMesh, que pertenecen a Claude y **exceden el pase exclusivamente visual D-049**.

- **N1, Z2:** separar la observación segura del espacio de ejecución. Reubicar cajas/cobertura para elegir entre preparar una colisión, conducir al Centinela hacia la caída o aprovechar una ruta de evasión más expuesta. El estabilizador mantiene su regla; no se exige neutralizar ni usar gravedad. Se conservan los dos Centinelas de D-042.
- **N2, Z2:** hacer legibles desde una posición segura el receptor, el recurso y la patrulla. Dar una aproximación protegida y otra corta con más exposición, usando el espacio existente. La tarea sigue siendo preparar y transportar la pieza con gravedad + magnetismo; no se añade otro receptor, una tercera polaridad ni una sala obligatoria. El Guardián conserva su aparición de Z3.
- **N3:** preservar C3 y las guías corregidas en F5-10c12, las dos fases y las acciones hostiles de D-046. Mejorar la lectura de preparación, reacción y resultado; no reconstruir ahora su acceso ni añadir una tercera fase.

**No propongo:** duplicar tamaños, encadenar pasillos vacíos, temporizadores mínimos, tres objetivos idénticos adicionales o rehacer los tres mapas. El GDD §§1, 4.1 y 9 pide exploración, estrategia y varias soluciones, no una duración concreta. D-039 mantiene la campaña compacta y la recuperación. Cada alternativa debe poder ejecutarse por una persona; en Fusion decide el host cualquier resultado compartido.

**Coste:** revisión acotada de los dos encuentros, Codex **3–4 h**, Claude **7–9 h**, antes de la regresión global. Una ampliación real con una sala nueva por nivel sería otro alcance: aproximadamente **12–20 h / 24–40 h**, respectivamente; la aplazo.

**Riesgo: medio.** Geometría, oclusión, navegación, poses de recuperación y tiempos de persecución pueden invalidar soluciones. La ruta corta y la accesibilidad de la caja de reserva se prueban de nuevo.

**Medición propuesta:** registrar primera partida humana sin guía y una repetición conocida, separando exploración, resolución, lecturas y reintentos. Usar **12–18 min para la campaña en una primera partida** como aspiración de diseño a contrastar, nunca como duración garantizada o condición que obligue a rellenar. Dos minutos de un recorrido aprendido no miden por sí solos el interés; las pruebas humanas anteriores de N1 también justifican investigar su brevedad.

## 2. Ausencia de power-ups

**Propongo para la entrega:** hacer visible la adquisición y el dominio de las capacidades existentes mediante el dispositivo del punto 4 y el avance de campaña. **No lo presentaría como un sistema de power-ups temporales:** no lo es. El GDD §9 sí compromete progresión de habilidades, pero no prometió potenciadores coleccionables.

**Para después:** probar un solo condensador opcional que reduzca temporalmente la recarga del empuje, con valores de datos, sin apilamiento y sin que ninguna solución dependa de él. Antes habría que decidir duración, propietario del beneficio y restauración al reiniciar. El host arbitraría una recogida simultánea y su vencimiento; Offline consumiría la misma regla. Es una ampliación de diseño que requiere aprobación propia, no una consecuencia automática de B2-04.

**No propongo ahora:** munición obligatoria, salud extra —el fallo actual es derribo—, daño multiplicado, inmunidad ni mejoras de fuerza que alteren los umbrales ambientales o hagan depender la campaña de un consumible. D-041 multiplica los casos de expiración, reentrada y reinicio que hay que verificar.

**Coste:** **0 h adicionales** por power-ups en el paquete recomendado; el dispositivo se cuenta en el punto 4. Un potenciador real acotado: Codex **10–16 h**, Claude **6–10 h**. **Riesgo medio-alto** por balance y estado temporal compartido. Se aplaza más allá del 10-dic.

## 3. Historia, propósito e identidad jugable

**Propongo:** revisar los textos ya producidos bajo D-049 y ligarlos a los eventos reales del nivel. No volver a presupuestar una historia desde cero. Una frase al entrar explica el problema; una respuesta breve tras el hito explica su efecto; la salida justifica el siguiente destino. La lectura no detiene la simulación ni exige una cinemática.

| Nivel | Motivo para actuar | Acción y consecuencia que debe entenderse |
|---|---|---|
| N1 | El accidente dejó el sector de pruebas bajo control hostil. | Reconstruir el dispositivo, si se aprueba el punto 4, y activar A/B permite abandonar el sector y llegar a la planta magnética. No se finge que todos esos hechos ya tienen una mecánica nueva. |
| N2 | La instalación magnética impide alcanzar el núcleo. | Aligerar y cargar una pieza resuelve el bloqueo real; los objetivos existentes habilitan el avance hacia NEXUS. |
| N3 | NEXUS mantiene activo el desastre. | Abrir el acceso, sellar refrigeración y golpear ambientalmente la banda expuesta detiene la IA; el cierre explica qué se estabilizó y termina la historia. |

La identidad procede también de las decisiones: N1 enseña trayectoria y cobertura, N2 preparación y transporte, N3 secuencia y aprovechamiento de ventanas ambientales. Se conserva el aspecto de laboratorio/planta magnética/conductos ya trabajado. Recuperar núcleos de estabilidad pertenece al GDD §3, pero **no autoriza a inventar ahora tres misiones de transporte**: puede expresarse como contexto de los estabilizadores mientras no se simule una recogida inexistente.

**No propongo:** diálogos ramificados, NPC nuevos, doblaje, archivos obligatorios largos ni rehacer la interfaz que el usuario ya da por mejorada. La historia debe explicar lo que se hace; no añadir una pantalla que solo alarga el tiempo.

**Coste:** Codex **2–3 h**, Claude **1–2 h**, reutilizando avisos y eventos actuales. **Riesgo bajo**, con vigilancia de mensajes repetidos o desordenados al entrar tarde, reintentar o saltar directamente a un nivel mediante Continuar. Los textos son comunes; la presentación es local y los hitos siguen siendo autoritativos.

## 4. Recolectar piezas y formar un arma que activa los poderes

**Estoy a favor de un único dispositivo de manipulación**, consistente con GDD §4.3. Propongo una versión mínima que cumpla realmente recogida, montaje y habilitación: **dos componentes fijos en la zona inicial segura de N1**, alcanzables caminando e interactuando, sin habilidades ni combate. Al recoger ambos se ensambla automáticamente la herramienta; se habilitan empuje y gravedad y se sigue la campaña existente. Se conservan las disponibilidades actuales de magnetismo y viento en N2/N3.

Esto es una **excepción propuesta** a la disponibilidad inmediata de empuje/gravedad en N1: antes de ese breve montaje no se pueden usar. Debe quedar aprobada expresamente al modificar D-039/D-032, además de D-049 por abrir producción de una mecánica. No afirmo que sea solo decoración. Si no se acepta esa excepción, recomiendo conservar la herramienta montada desde el inicio y aplazar la recogida; no disfrazar una recogida cosmética de desbloqueo real.

Contrato mínimo que se debería aprobar antes de asignar código:

- Dos piezas identificadas, sin inventario, recetas, azar ni transporte físico. Se recogen con E y validación de alcance/línea de visión; no pueden caer al vacío ni bloquearse con una caja. Montaje automático, sin banco de fabricación. La vista del dispositivo puede hacerse con primitivas propias, sin depender de un modelo nuevo del usuario ni de terceros.
- Progreso **común del equipo**: recoger habilita a ambos operadores y a quien entre tarde. Un cliente solicita; el host valida actividad, alcance, época e identidad de la pieza y acepta una sola vez. La misma máquina de estados pura se usa en Offline.
- El derribo y R de checkpoint conservan las piezas. R completo de N1 restaura ambas y desmonta la herramienta para todos. Nueva partida/Continuar en N1 empieza el montaje; Continuar en N2/N3 y las transiciones legítimas llegan con dispositivo ensamblado. No se añade guardado dentro del nivel ni se cambia el formato de progreso.
- El permiso se valida en la autoridad para **todos los caminos de activación**, incluidos adaptadores separados, y se comunica por eventos al HUD. Ocultar la tecla o el modelo no basta. Tampoco debe confundirse «dispositivo pendiente» con «jugador derribado» usando el mismo estado de actividad.
- El laboratorio del MVP conserva el dispositivo disponible desde el inicio. Las piezas de N1 no ocupan sus dos ranuras de estabilizadores ni añaden una tercera condición a la salida. La geometría inicial garantiza que el montaje no se pueda omitir para llegar al primer encuentro; si eso exige una compuerta o sistema nuevo, se recorta el montaje en esta entrega.

**No propongo:** un arma por habilidad, pérdida del equipo al caer, piezas repartidas por toda la campaña, mejoras permanentes, inventario ni bloqueo de gravedad hasta N2. Eso reabre progresión, guardado y muchas combinaciones de red; GDD §13.2 excluye numerosas armas y sistemas extensos.

**Coste del mínimo:** Codex **10–13 h**, Claude **6–8 h**, incluyendo reglas, adaptadores, pruebas del nuevo estado, montaje básico y comprobación inicial en ambos modos. **Riesgo alto relativo al calendario:** una herramienta que no se habilita bloquea toda la campaña. Un sistema de piezas y módulos a través de tres niveles subiría aproximadamente a **24–40 h / 16–28 h** y queda aplazado. El mínimo también se recorta si no supera el control del 3-dic descrito en el calendario.

## 5. Código procedural

**Propongo mantener B2-02 en el backlog.** Está registrado, nunca comprometido. No es requisito del GDD ni una tarea atrasada del prototipo. La rejugabilidad del §9 puede venir de alternativas ambientales en mapas diseñados.

No generaría ahora niveles, posiciones de piezas o enemigos al azar. Un generador necesita demostrar conectividad, acceso a recursos, soluciones 1P, recuperación, navegación y coherencia del mundo entre host y cliente. Compartir una semilla por sí solo no acredita eso ni garantiza interés. Tampoco sustituiría el trabajo pendiente de diseño por variaciones decorativas presentadas como niveles procedurales.

**Coste para esta entrega: 0 h de implementación.** Como proyecto posterior: una prueba aislada con pocas salas prefabricadas, validación de ruta y respaldo a un mapa conocido podría requerir Codex **40–70 h**, Claude **24–40 h**, antes de pretender sustituir N1–N3. **Riesgo alto; estimación exploratoria, no presupuesto de un generador completo.** Si se retoma, debe seguir los nueve pasos de D-031/BACKLOG_P2 y mantener autoridad del host y lógica verificable compartida.

## 6. Botar/lanzar las armas para hacer daño

**No propongo daño directo por arma arrojada.** Si pulsar lanzar registra un blanco y le descuenta vida o lo neutraliza por una señal de impacto sin evidencia física ambiental, contradice el principio central y GDD §§1/4.3. Cambiar el aspecto del proyectil no resuelve esa contradicción.

**Sí es compatible como idea futura** soltar un utensilio prescindible que pase a ser un cuerpo físico y pueda neutralizar por las mismas reglas de masa, velocidad/contacto o caída que cualquier objeto del entorno, sin puntos de daño. Habría que evitar duplicados, munición infinita y pérdida del único instrumento necesario. Esa versión sigue siendo una mecánica nueva de posesión, soltar, lanzar y recuperar que D-041 obliga a implementar en ambos modos.

**Para el 10-dic recomiendo usar las cajas y piezas ya manipulables como proyectiles ambientales**, con respuesta visible al impacto. No permitiría tirar el dispositivo esencial. Tampoco atribuiría a empuje o gravedad una neutralización instantánea: desplazan al enemigo y el entorno determina el resultado.

**Coste:** **0 h de mecánica nueva** en el paquete; reutilizar impactos existentes no requiere inventar un sistema de daño. Lanzamiento manual de un objeto portátil prescindible: Codex **14–24 h**, Claude **8–14 h**, antes de regresión global. **Riesgo alto** por autoridad, física, recuperación y ambigüedad de identidad. No lo incluyo antes de la entrega.

## 7. Centinelas que se terminan demasiado rápido

**Propongo mejorar el encuentro antes que endurecer al enemigo:** que haya que observar la patrulla, preparar una trayectoria y elegir cuándo salir de cobertura, con al menos dos resoluciones verificables y evasión viable. Una neutralización rápida obtenida por una buena preparación es un resultado deseable de FRACTURE. Eliminarla quitaría valor a la física.

La carpeta principal ya registra persecución a **5,5** en N2/N3 desde F5-10.g, manteniendo N1; por eso no presupongo que simplemente subir velocidad sea una solución pendiente. Primero se observa la build actual. Se conserva el Guardián pesado de N2 de D-048, una aparición y sin exigir derrotarlo para ganar. No se reintroducen Anulador/Recolector ni nuevas familias de ataques de Centinela.

**No propongo:** barras de vida, exigir tres impactos arbitrarios, inmunidad general a caídas, resucitar enemigos al volver al checkpoint —D-018—, ni oleadas interminables. También mantengo D-025 y D-045: restos que no bloquean y adhesión temporal que no neutraliza por sí sola. NEXUS conserva íntegra D-046.

**Coste:** incluido en los **3–4 h de Codex / 7–9 h de Claude del punto 1**; no se suma de nuevo. Un sistema nuevo de oleadas/emboscadas con aparición y fin persistentes sería aproximadamente **16–26 h / 10–18 h**. **Riesgo medio** en el ajuste de encuentros; **alto** en oleadas nuevas. Los estados y resultados continúan siendo comunes Offline/Fusion y autoritativos en el host.

## 8. Priorizar escenarios y niveles sobre interfaz

**De acuerdo.** Propongo emplear la mayor parte del tiempo de montaje en la relación entre espacio, amenaza, recurso y destino. Antes de aceptar cada cambio, Claude debe mostrar desde el recorrido del jugador: qué se quiere conseguir, qué opciones se reconocen, qué obliga a decidir y qué evidencia que se logró.

No encargo otro rediseño de menú/HUD, más decoración general ni sustitución de modelos como respuesta principal. Solo admito los textos y señales imprescindibles para las acciones aprobadas, preservando colores reservados y claridad. Tampoco anuncio una nueva sala si el presupuesto solo permite reorganizar un encuentro.

**Coste:** priorización sin sistema adicional, **0 h sumables**; diseño/montaje contabilizados en 1, 3 y 4. **Riesgo de calendario medio-alto:** Claude es el único operador del Editor y el trabajo de montaje, importación y QA no se puede repartir entre dos agentes. D-041 impide validar únicamente el aspecto en Offline; el mismo recorrido debe funcionar para Host y Cliente.

## 9. Qué rescatar de ShooterVR

La bitácora permite recuperar criterios y patrones, no prometer una importación directa de código VR. FRACTURE ya tiene misión, guardado, HUD, avisos y sonido por eventos: se debe extender su composición actual.

| Sistema de ShooterVR | Postura para FRACTURE y esta entrega |
|---|---|
| Briefing, aviso de encuentro y cierre del nivel | Rescatar la claridad de «qué está pasando y por qué». Integrarlo en avisos actuales del punto 3, sin una nueva pantalla obligatoria ni pausa. |
| EnemyData y enemigos por composición | Mantener datos y comportamientos separados; ya hay perfiles Centinela/Guardián. No importar Normal/Tirador/Kamikaze ni su enum como nuevo alcance. |
| EncounterController y disparadores por zona | Útil para una ampliación posterior de emboscadas controladas. Antes del 10-dic, usar las patrullas y activaciones existentes. No copiar oleadas ni obligar a matar a todos para abrir salidas; eso cambiaría D-017/D-039/D-046. |
| LevelManager | Rescatar hitos y salida coherentes; ya existen. Conservar transición autoritativa y una sola autoridad de misión, sin otro manager que compita con ella. |
| Guardado JSON atómico e historial | Buena referencia para el futuro, sin migrar ahora PlayerPrefs ni añadir puntuación/estadísticas. Continuar sigue al comienzo del último nivel alcanzado; no hay inventario persistente nuevo. |
| ScoreManager, vida y pantalla de derrota | No importar puntuación por muerte, vida ni congelación de partida. Escuchar hitos/neutralización mediante eventos propios, sin `Time.timeScale = 0` en red. |
| UIHoloPulse, menús y ButtonAudio | Conservar ideas de jerarquía y respuesta al clic; aplazar otro pase cosmético de UI. El usuario ya priorizó escenarios. |
| SceneAudio y OneShotAudio | Rescatar las categorías: ambiente, habilidad, impacto, aviso y desenlace; dispararlas desde eventos existentes. Sonidos y música nuevos los genera el **usuario al final**; Claude importa y comprueba mezcla/volumen, Codex solo adapta eventos si hace falta. |
| Ataque/recarga por gesto | Descartar: FRACTURE es teclado/mouse, sin VR. |

**Coste:** los avisos ya están incluidos en el punto 3. Adaptación final acotada de audio: Codex **0–2 h**, Claude **2–3 h**, incluidas en el margen final, más el tiempo del usuario para producir los archivos. **Riesgo bajo-medio** si son sustituciones de clips; sube si se intenta portar los managers o depender de una nueva cadena de recursos. No condicionaría el candidato a música no recibida: conservaría sonidos provisionales si fuera necesario. D-049 mantiene la exclusión de modelos 3D de terceros; esta lectura del resumen no autoriza importar assets del proyecto anterior.

## Paquete recomendado y calendario

### Opción recomendada: ampliación acotada, congelación al cierre del 5-dic

Incluye los dos encuentros revisados de 1/7/8, los ajustes narrativos de 3/9 y el dispositivo de dos componentes de 4. No incluye power-ups temporales, procedural, arma arrojable, oleadas, nuevas especies de enemigo, salas nuevas ni una reconstrucción de N3. La vista de arma es básica y propia. No promete que cada nivel duplique duración.

| Bloque de trabajo incremental, 2–5 dic | Codex | Claude |
|---|---:|---:|
| Propósito y textos ligados a eventos existentes | 2–3 h | 1–2 h |
| Diseño/montaje de dos encuentros existentes | 3–4 h | 7–9 h |
| Dispositivo, dos componentes, permiso y presentación básica | 10–13 h | 6–8 h |
| Revisión cruzada, regresión incremental y correcciones de integración | 3–4 h | 5–6 h |
| Subtotal | **18–24 h** | **19–25 h** |
| Reserva para incidencias y cierre de trabajo previo | **6 h** | **7 h** |
| Capacidad que hay que reservar antes de congelar | **24–30 h** | **26–32 h** |

Después de congelar hay que reservar, además, **8–12 h de Codex y 24–32 h de Claude** para regresión completa, correcciones, rendimiento, audio acotado y paquete. Total restante estimado hasta candidato: **32–42 h de Codex / 50–64 h de Claude**, con las reservas anteriores. La demostración en dos laptops requiere además disponibilidad del usuario; prever **2–3 h**, sin contar su generación de audio.

**Viabilidad condicionada:** cuatro jornadas efectivas del 2 al 5-dic, con hasta ocho horas por ejecutor y trabajo también el fin de semana; Claude es la ruta crítica. No se suman ambas capacidades como si pudieran editar el Editor a la vez. No doy esa disponibilidad por confirmada: si el inicio deja menos de 26–32 h de Claude antes del corte, se aplica el recorte, sin compensarlo quitando QA o suponiendo jornadas extraordinarias.

| Fecha | Resultado y control |
|---|---|
| 2-dic | Claude consolida la decisión y asigna bloques concretos; preservar referencia F5-10c12. Elegir los dos cambios de encuentro y cerrar contrato del dispositivo. Primer montaje de un encuentro mientras Codex prepara lógica compartida. |
| 3-dic, cierre | **Control obligatorio del dispositivo:** recogida, permiso y reinicio observados en Offline, Host y Cliente, incluidas recogidas simultáneas y entrada tardía. Si no pasa o requiere sistemas adicionales, se retira el bloque y se conserva el dispositivo disponible desde el inicio. No se promete terminarlo el 6-dic. |
| 4-dic | Ambos encuentros montados y recorridos sin guía del cambio; probar alternativa, evasión, recuperación y R en 1P/2P. Si solo pasa uno, entra solo ese. Congelar cada unidad ya aprobada, sin esperar al lote. |
| 5-dic, cierre | Integración revisada y build de contenido cerrada. Recorrido completo menú→N1→N2→N3→final en 1P/2P; ninguna mecánica añadida sigue «a medio conectar». **Nueva congelación solicitada.** |
| 6–8 dic | Regresión de laboratorio y campaña, ambos operadores de red, robustez, FPS b/c, demostración en dos equipos y correcciones. Audio final del usuario con tiempo de verificarlo; no se abre contenido nuevo. |
| 9-dic | Candidato empaquetado, arranque desde extracción y comprobación final; reserva para un defecto bloqueante, no para completar sistemas. |
| 10-dic | Entrega. |

**Exige cambiar D-039 y D-049, no solo reinterpretarlas.** Recomiendo el 5-dic como límite máximo de esta ampliación; no movería la congelación al 7–8 dic manteniendo la entrega del 10. Si el paquete recortado tampoco puede validarse en el margen disponible, se conserva la versión estable y se presenta al usuario una renegociación explícita; este informe no aprueba otra fecha.

### Alternativa si se mantiene la congelación del 3-dic

Solo textos ligados a los hitos actuales y **un encuentro reorganizado dentro del espacio existente**, con reglas intactas, sin piezas, permisos, actores, salas o mecanismos nuevos. Arma disponible desde el inicio. Presupuesto total incremental, con revisión y comprobaciones de ese cambio: **Codex 5–8 h / Claude 10–14 h** entre el 2 y el 3-dic. Si no quedan esas horas o falla la validación, conservar únicamente la corrección narrativa y la build estable. Del 4 al 9-dic se mantiene la estabilización de D-039; el margen final de QA no desaparece por elegir esta alternativa.

Esta opción conserva la fecha, pero **no resuelve la petición de ensamblar ni añade power-ups o una expansión sustancial de duración**. Es la opción de menor riesgo y debe presentarse con esa limitación.

## Aceptación y orden de recorte

Para aceptar el paquete, el usuario debe poder explicar al terminar cada nivel qué buscaba, qué cambió y por qué va al siguiente. En cada encuentro modificado se observan al menos dos resoluciones, una con una sola persona, con recursos recuperables. Se registran tiempos humanos sin convertirlos en una cuota. No se acepta una única solución preparada mediante teletransporte o intervención de QA como prueba de interés o de recorrido.

Si entra el dispositivo, se comprueban especialmente: todos los poderes bloqueados antes del montaje; desbloqueo real para ambos; doble recogida en el mismo paso; cliente operador; unión con cero/una/dos piezas recogidas; desconexión del cliente; derribo/R local/R completo; entrada directa por Continuar en cada nivel; y laboratorio sin nuevo requisito. No puede haber una pieza inaccesible, un permiso solo visual o una desincronización que obligue a reiniciar la campaña. Las pruebas de reglas son necesarias; no sustituyen las observadas en Unity y el ejecutable.

Se repiten el recorrido completo 1P y 2P, la regresión afectada de D-045/Guardián y D-046/NEXUS, la recuperación, las transiciones y las mediciones b/c de D-040. No se declaran aprobadas ahora.

Orden de recorte propuesto **solo para el alcance añadido por esta petición**:

1. Desde la selección inicial, excluir procedural, power-ups, lanzamiento manual, oleadas, salas y enemigos nuevos; no dejarlos como extras «si sobra una tarde».
2. Retirar detalle ornamental del arma, animaciones de montaje y cualquier pulido adicional de UI; conservar la confirmación básica y legible. Música nueva no recibida a tiempo se sustituye por el audio existente.
3. Retirar **todo el sistema de piezas y bloqueo de poderes** si falla el control del 3-dic o la capacidad disponible. Volver a herramienta montada desde el inicio; no dejar recogidas falsas ni un requisito incompleto.
4. Reducir dos encuentros revisados a uno —preferencia N2 por su combinación de físicas—; después retirar cualquier modificación espacial que siga sin regresión aprobada. No quitar vías alternativas ya comprometidas para financiar esta ampliación.
5. Conservar como mínimo la conexión narrativa mediante eventos existentes y la campaña estable. Si ni siquiera una adición está probada, entregar la referencia estable y aplazarla.

**Nunca financiar D-050 recortando** recuperación, revisión, pruebas, Offline/Fusion, las cuatro habilidades, la combinación obligatoria de N2, C3, las dos fases/acciones comprometidas de NEXUS o el desenlace. El Guardián ya conservado por D-048 tampoco se usa como moneda para esta ampliación. Este orden no revoca las decisiones aprobadas anteriores.

## Informe para coordinación

Único archivo creado por este encargo: `docs/LevelDesign/D-050_POSTURA_CODEX.md`. No se editaron código, escenas, prefabs, assets, registros ni el GDD; no se abrió Unity, no se generó build y no se alteraron los cambios de VFX preexistentes. Evidencia de esta entrega: contraste documental y revisión del propio documento; **propuesta en revisión, sin implementación ni verificación nueva en Unity**.

Pendiente de Claude/usuario: resolver la colisión de ID, contrastar ambas posturas y elegir paquete/calendario; después asignar archivos y commits base de los bloques. Si se aprueba el recomendado, Claude debe montar cobertura/rutas y NavMesh de los dos encuentros, los dos componentes seguros de N1, vista del dispositivo y avisos por eventos; importar scripts con sus `.meta`, conectar ambas composiciones y ejecutar la aceptación. Ninguna de esas conexiones se afirma hecha por este informe.
