# GDD v1.3 — textos de reemplazo (DOC-D058)

Fecha: 2026-12-04. Estado: **Integrado en `FRACTURE_Reality_Warfare_GDD_v1.3.docx` mediante `tools/gdd_v13.py` — sin verificación nueva en Unity**. Borrador de Codex (solo lectura); revisión e integración de Claude.

Documento de origen: [FRACTURE_Reality_Warfare_GDD_v1.2.docx](FRACTURE_Reality_Warfare_GDD_v1.2.docx), leído mediante `python -I`, `zipfile` y XML, sin modificarlo. Modelo editorial: [GDD_v1.2_CAMBIOS.md](GDD_v1.2_CAMBIOS.md). Claude generará un nuevo `.docx` v1.3 después de revisar estos textos, conservando las versiones anteriores.

Los rótulos **Destino** y **Origen** son instrucciones editoriales. Solo los bloques **Texto de reemplazo** y **Texto de inserción** se incorporan al GDD. Cada Destino cita los encabezados exactos de v1.2; las secciones no enumeradas conservan su contenido. El generador de v1.3 deberá aplicar estas operaciones sobre v1.2; `tools/gdd_v12.py` sirve como modelo de aplicación, sin ejecutarlo ni modificarlo en este encargo.

Fuentes aprobadas: [DECISIONES.md](DECISIONES.md), D-053–D-058; [D-058_MARCO.md](LevelDesign/D-058_MARCO.md) y [D-058_ESPECIFICACION.md](LevelDesign/D-058_ESPECIFICACION.md). Referencia del funcionamiento actual: [ENTREGA/LEEME.txt](ENTREGA/LEEME.txt), indicado por el encargo como revisado contra el código.

D-058 sustituye, para su perfil de campaña, las reglas incompatibles de desbloqueo por piezas, Guardián posterior al receptor, ausencia de salud, reinicio sin coste y Continuar al inicio del último nivel. D-053 conserva sus retos compatibles y la barrera obligatoria de N1/B. D-054–D-057 actualizan la dirección y producción visual; no acreditan por sí mismas integración.

Los textos describen el diseño aprobado. Los valores numéricos nuevos de la especificación son datos iniciales de balance, no resultados de pruebas. LEEME.txt permite contrastar las instrucciones de juego, pero no certifica QA, rendimiento, integración visual ni un recorrido completo.

## Portada, versión e historial

**Destino:** conservar los títulos y los demás campos de la portada. Sustituir únicamente los valores de «Versión» y «Fecha» de su tabla. Bajo el encabezado exacto «Historial de cambios», añadir una fila 1.3 después de 1.2, conservando las filas anteriores.

**Origen:** DOC-D058; D-053–D-058.

**Texto de reemplazo de las dos filas de portada:**

| Campo | Definición |
|---|---|
| Versión | 1.3 — Progresión por jefes, armas modulares y supervivencia |
| Fecha | 4 de diciembre de 2026 |

**Texto de inserción en el historial:**

| Versión | Fecha | Cambios | Fuentes |
|---|---|---|---|
| 1.3 | 2026-12-04 | Retos de recogida y barrera obligatoria de N1/B. Dispositivo inicial aturdidor sin daño; jefes que conceden las físicas antes de sus encuentros obligatorios. Tres armas de tres partes, granada ambiental, inventario y energía personal. Salud, tres vidas compartidas, game over y reinicios diferenciados. Estaciones manuales persistentes y guardado cooperativo del anfitrión. Camuflaje, variantes de rivales y dificultad creciente por datos. Dirección visual con Blender y dos ambientes por nivel; pase visual de N3 en pausa y sin integrar. Alcance, controles, aceptación y recortes actualizados, manteniendo congelación el 8-dic y entrega el 10-dic. | D-053–D-058 |

## §3 «Historia y ambientación»

**Destino:** bajo «3. HISTORIA Y AMBIENTACIÓN», sustituir el párrafo que empieza «En un futuro cercano». Conservar íntegramente «3.1 Protagonistas y misión» y sus dos párrafos.

**Origen:** premisa de v1.2; mundos conectados por fracturas, D-056/D-057; progresión del dispositivo, D-058.

**Texto de reemplazo:**

En un futuro cercano, un centro de investigación desarrolla tecnología para alterar las propiedades físicas de la materia. Un experimento falla y provoca fracturas dimensionales. El complejo queda dañado y los sistemas automatizados se vuelven hostiles. Un operador investiga el desastre, recupera núcleos de estabilidad y descubre que NEXUS, la IA administradora del sistema, es la amenaza principal.

Las fracturas de NEXUS conectan los enclaves tecnológicos del complejo con otros mundos. La dirección ambiental combina roca fracturada en N1, magnetita en N2 e infraestructura robótica alterada en N3. Estos ambientes se presentan dentro de los mapas existentes, sin introducir niveles adicionales. Las compuertas de salida pueden adoptar la apariencia de portales, conservando sus condiciones de apertura y transición.

El operador comienza con un dispositivo aturdidor sin daño. Al neutralizar ambientalmente al jefe de cada nivel, el equipo obtiene nuevas físicas; las partes encontradas en los retos permiten construir armas especializadas. Esta progresión acompaña la investigación y culmina con las dos fases ambientales de NEXUS en N3. Los núcleos de estabilidad de la premisa no se equiparan automáticamente con partes de armas ni con permisos de habilidades.

## §4.1 «Ciclo principal de juego»

**Destino:** sustituir las seis líneas bajo «4.1 Ciclo principal de juego», hasta «4.2 Movimiento e interacción».

**Origen:** ciclo de v1.2; retos, D-053; progresión, recursos y guardado, D-058.

**Texto de reemplazo:**

1. Explorar el escenario, reconocer amenazas, coberturas, herramientas y objetivos.
2. Preparar una solución ambiental con las capacidades disponibles; neutralizar al jefe antes de necesitar la física que concede.
3. Seleccionar el disparo inicial, una física o un arma especializada y actuar sobre objetivos válidos.
4. Combinar objetos, fuerzas y mecanismos para superar el encuentro, administrando energía y salud.
5. Resolver retos opcionales para reunir partes, construir armas o preparar una granada ambiental.
6. Activar manualmente una estación para conservar progreso entre sesiones y completar los objetivos que permiten avanzar al siguiente nivel.

## §4.2 «Movimiento e interacción»

**Destino:** conservar las cuatro líneas actuales de «4.2 Movimiento e interacción». Insertar después la tabla y los párrafos siguientes, antes de «4.3 Dispositivo de manipulación».

**Origen:** controles de [ENTREGA/LEEME.txt](ENTREGA/LEEME.txt); D-058, especificación §§6–10. Las duraciones de interacción y reinicio son datos de diseño.

**Texto de inserción:**

| Entrada | Acción |
|---|---|
| W, A, S, D | Moverse. |
| Ratón | Orientar la vista. |
| Shift | Correr. |
| Espacio | Saltar. |
| Clic izquierdo | Disparar el modo o arma seleccionados sobre el objetivo apuntado. |
| 0 | Seleccionar el disparo inicial aturdidor. |
| 1 | Seleccionar Empuje. |
| 2 | Seleccionar Gravedad. |
| 3 / 4 | Seleccionar Magnetismo positivo / negativo. |
| Clic derecho con Magnetismo | Retirar la carga apuntada. |
| 5 | Seleccionar Viento. |
| V | Alternar entre dispositivo base y especializada de la física seleccionada, si está instalada. |
| Tab | Mostrar el inventario, sin pausar la partida. |
| F | Preparar una granada con dos partes libres del nivel; pulsar otra vez para desmontarla. |
| G | Lanzar la granada común preparada. |
| Backspace | Restablecer los cuerpos magnéticos del nivel. |
| E | Recoger partes y cápsulas; accionar o rearmar trampas según el contexto. |
| E mantenida | Activar estaciones de guardado, estabilizadores y paneles. |
| R, soltar tras 1,5 s y antes de 4 s | Volver al checkpoint individual, conservando progreso, salud y energía, sin consumir vida. |
| R mantenida 4 s | Reiniciar el nivel actual y consumir una vida del equipo. |
| R durante el aviso de victoria | Solicitar el reinicio prioritario, con el mismo coste de una vida. |
| Esc | Liberar el ratón; un clic permite volver al control del juego. |

Las teclas 1–5 seleccionan físicas utilizables solo después de su concesión por el jefe correspondiente. La selección no concede permisos. En N1, 1 y 2 permiten elegir la carga de Empuje o Gravedad para la granada; en N2 corresponde Magnetismo y en N3 Viento.

Las interacciones requieren objetivo válido, alcance y línea de visión. El diseño inicial de estación exige mantener E durante 1 s a un máximo de 2,5 m. Abrir el inventario o liberar el ratón no detiene la simulación.

## §4.3 «Dispositivo de manipulación»

**Destino:** sustituir todo el contenido de «4.3 Dispositivo de manipulación», hasta «4.4 Habilidades principales».

**Origen:** D-053, retos compatibles; D-058, marco y especificación §§1, 4, 6 y 9; funcionamiento descrito en LEEME.txt. Sustituye el montaje inicial de dos componentes y los núcleos que concedían físicas en v1.2.

**Texto de reemplazo:**

El equipo dispone desde el inicio de un dispositivo base funcional. Su disparo inicial aturde temporalmente al Centinela, desplaza cuerpos ligeros y rompe objetos frágiles habilitados. No resta salud, no neutraliza enemigos y no sustituye las soluciones ambientales. Se mantiene el pilar «Disparas al mundo, no al enemigo».

### Disparo inicial

Se selecciona con 0 y se dispara con clic izquierdo. El diseño utiliza un impacto instantáneo con presentación de bala, sin munición recargable y sin coste energético. Los datos iniciales son alcance de 12 m e intervalo de 0,4 s; aturdimiento de 1,5 s para el Centinela y 0,75 s para el Guardián, con inmunidad posterior de 2 s y 3 s, respectivamente.

Los disparos repetidos no prolongan un aturdimiento vigente. Durante este estado el actor no navega ni captura; no se cancela por ello una manipulación física o adhesión existente. La neutralización ambiental tiene prioridad sobre los controles temporales. NEXUS no admite este aturdimiento.

El desplazamiento inicial se limita a cuerpos ligeros: como datos de partida, hasta 15 kg, impulso de 3 N·s y velocidad máxima resultante de 1,5 m/s. Romper un objeto frágil tampoco neutraliza por sí mismo a un enemigo.

### Permisos concedidos por jefes

Los permisos son comunes al equipo y se separan de las partes y del inventario:

| Nivel | Jefe y resolución previa | Concesión |
|---|---|---|
| N1 | Centinela_Z1, neutralizado mediante una trampa de impacto ambiental accionada con E, sin físicas previas. | Empuje y Gravedad. |
| N2 | Guardián situado antes de N2-R1, resoluble con Empuje y Gravedad heredados. | Magnetismo. |
| N3 | Centinela de Z1 situado antes de C3, resoluble con las físicas anteriores. | Viento. |

Solo la neutralización ambiental válida del jefe configurado concede la recompensa. Su desaparición, desactivación o aturdimiento no cuentan. La concesión se aplica una sola vez y llega también al compañero y a quien entre tarde. Recoger, reservar o gastar partes no concede ni revoca una física.

NEXUS conserva su función de jefe final; no concede una física necesaria para terminar N3.

### Tres armas de tres partes

Hay tres armas especializadas y nueve partes en total:

| Nivel | Partes | Arma |
|---|---|---|
| N1 | 1001, 1002 y 1003 | Proyector cinético-gravitatorio, con modos Empuje y Gravedad. |
| N2 | 2001, 2002 y 2003 | Proyector magnético, con ambos signos. |
| N3 | 3001, 3002 y 3003 | Proyector de viento. |

Con las tres partes libres y el permiso del jefe, el arma se instala automáticamente para todo el equipo. La mejora inicial reduce el consumo de energía un 20 %; mantiene alcance, fuerza, duración, velocidades y cupos de la física base. No se desmontan armas terminadas para obtener partes de granada.

Las partes conservan los retos compatibles de D-053: altura sobre apoyos estáticos, rutas con distinta exposición, coberturas, despejes mediante cuerpos y presión de enemigos. Las cajas son herramientas, nunca suelo obligatorio. N1 conserva las dos rutas de A y la barrera y escalera de B; N2 conserva la elevación y extracción del cuerpo retenido; N3 conserva el despeje de la rampa, con alternativa sin adhesión. La tercera parte y los retos adicionales se distribuyen según las capacidades ya disponibles.

Las partes son recompensas opcionales: ninguna es necesaria para terminar la campaña. La física concedida por el jefe debe bastar para todos los encuentros obligatorios. No se incorpora temporizador a estos retos.

### Inventario y selección

Armas, partes y granada son comunes al equipo. La selección de arma y la energía son personales. El inventario distingue partes disponibles en el mundo, recogidas, reservadas para granada e instaladas.

Seleccionar una física equipa su especializada si está instalada; en caso contrario utiliza el dispositivo base. V permite alternar entre ambas opciones. Tab muestra el inventario sin pausar la simulación.

Las transiciones transportan lo realmente obtenido, incluidas partes incompletas de niveles anteriores. Entrar en N2 o N3 no concede automáticamente armas completas.

### Granada ambiental

Con exactamente dos partes libres del nivel actual y su permiso concedido, F prepara una granada común y reserva esas partes. F de nuevo la desmonta y devuelve las partes al inventario. G lanza la unidad preparada. No consume energía.

La tercera parte puede recogerse mientras existe una granada preparada, pero las partes reservadas no cuentan para ensamblar el arma. Hay que desmontar la granada o utilizarla y recuperar las otras dos. Una granada preparada se desmonta automáticamente al cambiar de nivel.

Su efecto es ambiental y excluye jugadores y actores enemigos: Empuje desplaza cuerpos, Gravedad los suspende, Magnetismo aplica el signo seleccionado respetando cupos y Viento aplica una corriente a un cuerpo admisible. Puede producir una neutralización por colisión de objetos del entorno; no causa daño ni neutralización directa. Tampoco concede objetivos por explotar cerca de un receptor.

Los datos iniciales de lanzamiento son 8 m/s más 2 m/s verticales, mecha de 1 s y radio de 4 m. Un lanzamiento aceptado consume el uso aunque no alcance objetivos válidos.

Después de su resolución, pérdida fuera del mapa o cancelación terminal válida, las dos partes vuelven al mundo en posiciones alternativas predefinidas y accesibles. Cada parte conserva una única identidad y recibe una nueva generación. La autoridad elige una ubicación válida distinta de la anterior; guardar y restaurar conserva esa elección, sin volver a sortearla. Si una posición está ocupada, se espera o se utiliza una alternativa segura. La recuperación no puede exigir otra granada ni gasto energético obligatorio.

### Validación y presentación

En cooperativo el cliente solicita y el host valida permisos, inventario, alcance, objetivo, generación, recursos y disponibilidad. Dos solicitudes simultáneas no duplican recogidas, fabricación, lanzamiento ni recompensas. Offline comparte las mismas reglas.

El HUD recibe los cambios por eventos y distingue física bloqueada, arma instalada, partes reservadas, energía insuficiente y derribo. La presentación del dispositivo y sus animaciones no conceden permisos ni alteran la simulación.

El laboratorio del MVP conserva su perfil anterior; no recibe automáticamente las reglas de progresión de la campaña D-058.

## §4.4 «Habilidades principales»

**Destino:** dentro de «4.4 Habilidades principales», sustituir el único párrafo bajo «Empuje cinético», el único bajo «Alteración gravitacional», el párrafo de «Magnetismo» que empieza «En la campaña, el magnetismo se habilita» y el único bajo «Corrientes de viento». Conservar los demás párrafos de «Magnetismo» y «Alteración de fricción — opcional».

**Origen:** mecánicas conservadas de v1.2; desbloqueos sustituidos por D-058. Los parámetros existentes de viento permanecen como datos iniciales.

**Texto de reemplazo de «Empuje cinético»:**

Aplica una fuerza dirigida a objetos o enemigos para desplazar obstáculos, provocar colisiones, activar mecanismos o hacer caer amenazas. En la campaña se concede a todo el equipo al neutralizar ambientalmente al jefe de N1. El arma especializada reduce su consumo, sin aumentar inicialmente fuerza, alcance ni velocidad.

**Texto de reemplazo de «Alteración gravitacional»:**

Modifica temporalmente la gravedad de objetos habilitados para elevar elementos, preparar rutas y desestabilizar enemigos, sin alterar la gravedad global. Se concede junto con Empuje al neutralizar al jefe de N1. Continúa siendo alternativa para la ruta obligatoria de N1, aunque puede intervenir en retos opcionales de partes. N2 mantiene un encuentro obligatorio de Gravedad y Magnetismo: el receptor solo captura una pieza con carga opuesta y gravedad alterada vigente sobre esa misma pieza.

**Texto de reemplazo del párrafo de desbloqueo de «Magnetismo»:**

En la campaña, Magnetismo se concede al neutralizar ambientalmente al Guardián de N2, situado antes de N2-R1. Las partes del arma magnética no conceden el permiso. Cada jugador conserva ambos signos y el cupo común de dos cargas por signo.

**Texto de reemplazo de «Corrientes de viento»:**

Habilidad sobre un objeto, concedida al neutralizar al jefe de Z1 de N3, antes de C3. Se selecciona con 5 y se activa con clic izquierdo. La corriente es horizontal, con alcance de 10 m, y solo afecta a objetos habilitados de hasta 80 kg; no afecta a jugadores ni Centinelas. Los datos iniciales son 8 m/s² por corriente, duración de 3 s, recarga de 4 s y velocidad máxima de 6 m/s; se admite una corriente por jugador, dos por equipo y aceleración sumada máxima de 16 m/s². El arma especializada reduce el consumo energético, sin cambiar estos límites. Viento participa obligatoriamente en C3, no produce daño directo y no actúa sobre el núcleo de NEXUS. Los bancos de pruebas conservan su configuración propia.

## §4.5 «Combinación de habilidades»

**Destino:** sustituir el párrafo completo de «4.5 Combinación de habilidades», hasta «4.6 Reglas de viabilidad».

**Origen:** combinaciones de v1.2; retos de D-053; permisos, especializadas y presupuesto energético de D-058.

**Texto de reemplazo:**

Empuje, Gravedad, Magnetismo y Viento se combinan para resolver encuentros mediante el entorno. N1 comienza sin estas físicas: su jefe se resuelve con una trampa ambiental y concede Empuje y Gravedad. Después utiliza Empuje en la ruta obligatoria y permite alternativas y retos opcionales con Gravedad.

N2 concede Magnetismo antes del encuentro que exige carga opuesta y gravedad alterada vigente sobre la misma pieza. N3 concede Viento antes de C3, cuya captura exige carga opuesta y viento vigente sobre una misma pieza; no reutiliza la condición gravitatoria de N2.

Los encuentros deben admitir soluciones en solitario, con secuencias y apoyos seguros. Cooperar permite preparar y ejecutar acciones simultáneas, sin convertir al segundo jugador en requisito. Las armas especializadas y la granada amplían las opciones, pero no son necesarias para completar la campaña. Las combinaciones obligatorias deben poder resolverse con el dispositivo base y la energía recuperable garantizada. Las combinaciones de Fricción quedan fuera de esta entrega.

## §4.6 «Reglas de viabilidad»

**Destino:** sustituir todo el contenido de «4.6 Reglas de viabilidad», hasta «5. MODOS DE JUEGO».

**Origen:** límites y recuperación de v1.2; reglas de acceso de D-053; energía y economía de acciones, D-058, especificación §5.

**Texto de reemplazo:**

- Solo los objetos y superficies habilitados admiten manipulación; su lectura visual debe distinguirlos de la decoración.
- Las fuerzas, velocidades, duraciones y cupos tienen límites por datos. Magnetismo conserva dos cargas persistentes por signo compartidas, con retirada explícita.
- Ningún recurso u objeto imprescindible puede quedar bloqueado permanentemente. Hay recuperación local y reinicio de mecanismos.
- Los recorridos obligatorios utilizan apoyos estáticos. Las cajas sirven para resolver encuentros, sin convertirse en suelo indispensable.
- El acceso a partes conserva retos físicos y rutas de retirada; morir o reaparecer no debe permitir omitir sus barreras.
- No se simulan todas las leyes físicas ni se destruye universalmente el escenario.

### Energía personal

Cada jugador tiene una única reserva para todas las físicas. El disparo inicial, la retirada de cargas y la recuperación magnética local no consumen energía.

| Acción o recurso | Dato inicial |
|---|---:|
| Capacidad y energía inicial | 100 |
| Empuje con dispositivo base | 10 |
| Gravedad con dispositivo base | 20 |
| Carga magnética o adhesión aceptada | 15 |
| Viento con dispositivo base | 25 |
| Empuje / Gravedad con especializada | 8 / 16 |
| Magnetismo / Viento con especializada | 12 / 20 |
| Cápsula recogida | +25 |
| Neutralización ambiental | +20 por jugador presente |
| Demora desde el último gasto para regenerar | 3 s |
| Regeneración mínima | 5 por segundo, hasta 40 |

La regeneración funciona mientras el jugador está activo y se suspende durante derribo, recuperación colectiva, carga y victoria. El umbral de 40 permite presupuestar Magnetismo y Viento básicos; la viabilidad de todas las secuencias obligatorias debe comprobarse en juego.

Las cápsulas se recogen con E y no se consumen a energía completa. Los objetos frágiles habilitados liberan una cápsula una sola vez al romperse. La bonificación por neutralización no depende del último golpe y no se repite al entrar tarde.

Solo se cobra una acción aceptada. Los rechazos, duplicados o repeticiones sin efecto no gastan energía; los efectos activos no consumen por cada paso de simulación. Las cápsulas y recompensas consumidas no reaparecen por usar Backspace.

La distribución debe ofrecer recargas accesibles sin gasto previo y recuperación suficiente antes de combinaciones obligatorias. La energía limita la frecuencia de acción, sin producir bloqueos permanentes.

## §5.2 «Campaña cooperativa»

**Destino:** sustituir el párrafo completo de «5.2 Campaña cooperativa», hasta «5.3 Balance».

**Origen:** dos jugadores y dos composiciones de v1.2; D-058, especificación §§2, 7–10; instrucciones actuales de LEEME.txt.

**Texto de reemplazo:**

Dos operadores comparten campaña, permisos de físicas, armas instaladas, partes, granada, objetivos y vidas. Salud, energía y selección de arma son personales. Se utiliza Photon Fusion 2 en Host Mode: el cliente envía solicitudes y el anfitrión valida y aplica los cambios. La física y las recompensas tienen una única autoridad; los clientes presentan el estado recibido.

Ambos jugadores utilizan el mismo nombre de sala. El anfitrión elige crear una campaña nueva o «Continuar campaña del anfitrión»; el compañero se une a esa sala. La campaña comienza sin exigir que estén conectados ambos.

Un jugador activo puede activar una estación para guardar el progreso común, aunque el compañero esté lejos. El archivo persistente pertenece al anfitrión. Unirse a otra persona no sobrescribe la campaña local del cliente. Los recursos persistentes corresponden a los roles de anfitrión y compañero, sin depender del identificador temporal de conexión.

Quien entra tarde recibe el progreso común y los recursos correspondientes a su rol. Reconectar no rellena gratuitamente la energía ni recupera el checkpoint individual anterior. Se utiliza una aparición protegida del estado de sesión vigente. No se admiten incorporaciones durante victoria, recuperación colectiva, game over o carga.

Si sale el compañero, el anfitrión puede continuar solo. Si sale el anfitrión, se cierra la sala y el cliente vuelve al menú con aviso; no se incorpora migración de host. La recuperación de partida conserva el guardado del anfitrión.

Offline comparte las reglas de progresión, recursos, recetas y recuperación, mediante su propia composición y adaptadores.

## §5.3 «Balance»

**Destino:** sustituir el párrafo completo de «5.3 Balance», hasta «6. ENEMIGOS E IA».

**Origen:** balance individual/cooperativo de v1.2; dificultad creciente y recursos de D-058.

**Texto de reemplazo:**

La campaña aumenta gradualmente la presión mediante encuentros, posiciones, coberturas y perfiles de enemigos definidos por datos. La cooperación facilita las acciones simultáneas, manteniendo soluciones completas para una persona.

La dificultad creciente entre niveles no incorpora tres dificultades seleccionables ni modos adicionales. Los ajustes de velocidad, detección, salud del jugador, energía y resistencias son datos de balance; no permiten introducir daño directo ni exigir armas especializadas para avanzar. El endurecimiento y los actores adicionales quedan sujetos a recuperación, rendimiento y pruebas de ambas composiciones.

## §6 «Enemigos e IA»

**Destino:** sustituir todo el contenido de «6. ENEMIGOS E IA», hasta «7. ESTRUCTURA DE CAMPAÑA».

**Origen:** Centinela y adhesión conservados de v1.2; barrera de D-053; jefes, aturdimiento, variantes y camuflaje de D-058. El número de actores adicionales procede del montaje propuesto en la especificación, no de un censo acreditado en Unity.

**Texto de reemplazo:**

### Centinela

Robot que patrulla, detecta, persigue y captura. Se neutraliza mediante impactos ambientales o caídas; el disparo inicial solo lo aturde. Empuje, Gravedad y adhesión siguen siendo controles temporales distintos de la neutralización.

N1 incorpora el Centinela de Z1 como jefe, además de los actores de Z2 y Z3. Se neutraliza antes de disponer de físicas, mediante una trampa de caída accionada con E. La barrera de la sala B solo se abre con este Centinela neutralizado y vuelve a cerrarse si una restauración lo devuelve a su estado anterior.

El diseño de la trampa permite liberar un peso sobre su recorrido y rearmarlo si falla, desde una posición protegida. Puede resolverse por sincronización o aturdiendo al jefe bajo el peso. La neutralización procede de una colisión física real; accionar E no neutraliza por script.

En N3, el Centinela de Z1 concede Viento antes de C3. Se mantienen S1 en Z2 y S2 asociado a NEXUS; S2 se activa una sola vez, 2 s después del primer cruce de G. No se añade otro guardia activado por proximidad para sustituir esta función.

### Adhesión magnética

El disparo directo de polaridad sobre un Centinela consume una plaza del signo dentro del cupo común de dos por signo. Con cupo lleno se rechaza con aviso.

La adhesión inmoviliza temporalmente, sin navegación, persecución ni captura. No atrae al actor hacia piezas, no atrae piezas hacia él y no lo convierte en recurso válido de un receptor. El dato inicial es 4 s. Al vencer vuelve a búsqueda en el sitio y libera la plaza. Retirada explícita, Empuje o Gravedad terminan antes el efecto y también liberan la plaza.

Repetir la adhesión no prolonga el efecto; al soltarse hay 2 s de inmunidad como dato inicial. Nunca neutraliza por sí sola. Una neutralización ambiental cancela la adhesión. Su signo y estado deben distinguirse del aturdimiento inicial y del estado neutralizado.

### Guardián

Perfil pesado del Centinela, con una aparición como jefe de N2. D-058 lo adelanta a Z1, antes de N2-R1: su neutralización ambiental es obligatoria para obtener Magnetismo. Se resuelve con Empuje y Gravedad heredados de N1, sin exigir la física que todavía debe conceder.

Conserva su resistencia por masa, dentro de los límites manipulables, y las reglas de adhesión. Su mayor resistencia inicial al disparo aturdidor se configura por datos. No requiere dos operadores y no admite daño directo.

Los restos neutralizados no bloquean permanentemente rutas, rayos de interacción ni puntos de recuperación. La conservación de una neutralización depende del tipo de recuperación: la individual conserva progreso; una restauración completa aplica la foto de entrada o estación correspondiente.

### Rivales y variantes visuales

D-058 autoriza más rivales y variantes con modelos Tripo, reutilizando comportamientos existentes. Una malla distinta no introduce automáticamente un arquetipo ni una mecánica nueva.

El montaje inicial propuesto prevé tres actores en N1, cinco en N2 —incluido el Guardián adelantado y una variante adicional en Z2— y cuatro en N3 —jefe, S1, S2 y una variante adicional en Z2—. Estos recuentos son objetivos de montaje sujetos a integración y validación. Se busca limitar la presión a dos amenazas simultáneas por zona y mantener retirada posible.

Anulador y Recolector continúan excluidos como arquetipos con mecánicas propias. Sus posibles apariencias no autorizan pulsos de anulación, robo de recursos ni otros comportamientos retirados.

### Camuflaje

Las zonas de camuflaje reducen la detección visual al permanecer quieto o caminar despacio dentro de su volumen durante 1 s. Correr, disparar o salir rompe el efecto.

Los datos iniciales son velocidad máxima de 2 m/s, alcance visual multiplicado por 0,5, tiempo de detección multiplicado por 2 y bloqueo de 1 s después de disparar. El alcance reducido nunca baja del radio de proximidad.

Camuflarse no concede invisibilidad, no anula la captura cercana ni cancela una persecución ya establecida. Las coberturas físicas y las rutas de salida siguen siendo necesarias. El HUD comunica «Camuflado» o «Expuesto».

### Dificultad y autoridad

Los perfiles regulares iniciales aumentan de N1 a N3: patrulla de 2,5 a 2,8 m/s, persecución de 3,8 a 4,2 m/s, alcance de 12 a 13 m y detección de 0,3 a 0,25 s. Se conserva inicialmente el umbral ambiental de neutralización de 40 N·s; el Guardián mantiene su perfil pesado. Son valores de diseño sujetos a balance.

La autoridad calcula detección, camuflaje, aturdimiento, adhesión y neutralización. Fusion replica los estados y vencimientos; los clientes no modifican sensores ni ejecutan recuperaciones. Offline comparte las reglas y los datos.

## §7 «Estructura de campaña»

**Destino:** sustituir todo el contenido de «7. ESTRUCTURA DE CAMPAÑA», hasta «8. JEFES Y ENFRENTAMIENTOS ESPECIALES».

**Origen:** estructura y mecanismos conservados de v1.2; D-053–D-058. Las identidades ambientales son dirección artística aprobada, no declaración de integración.

**Texto de reemplazo:**

La entrega del 10 de diciembre comprende el MVP F0–F4 y una campaña compacta de tres niveles, en individual offline y cooperativo de dos jugadores:

| Nivel | Identidad ambiental prevista | Progresión y encuentros |
|---|---|---|
| 1. El Experimento | Enclave tecnológico en Z1; desfiladero de roca fracturada en Z2 y estratos suspendidos estáticos fuera del recorrido en Z3. | Disparo inicial disponible. Centinela_Z1 obligatorio, trampa ambiental y barrera de B; concede Empuje y Gravedad. Tres partes opcionales del proyector cinético-gravitatorio y encuentros ambientales hasta la salida. |
| 2. Campo Magnético | Enclave tecnológico en Z1; caverna de magnetita en Z2 y cámara mineral facetada en Z3. | Guardián antes del receptor, resoluble con las físicas de N1; concede Magnetismo. N2-R1 exige Gravedad y Magnetismo. Tres partes opcionales del proyector magnético. |
| 3. Acceso al Núcleo | Enclave tecnológico en Z1; infraestructura mecánica colapsada en Z2 y núcleo de control de NEXUS en Z3. El nuevo pase visual está en pausa. | Jefe de Z1 antes de C3; concede Viento. C3 obligatorio de Magnetismo y Viento, tres partes opcionales del proyector de viento y NEXUS con dos fases ambientales. Desenlace en este nivel. |

Cada nivel conserva exploración, preparación, ejecución bajo presión y consecuencia legible. Los retos de partes amplían las opciones sin convertirse en requisitos de salida. Los encuentros revisados de N1 Z2 y N2 Z2 mantienen varias resoluciones, incluida una viable en solitario. La historia comunica entrada, hitos y motivo de salida mediante avisos, sin pausa ni cinemática.

En N2-R1, el receptor exige carga opuesta y gravedad alterada vigente sobre el mismo cuerpo. En C3, el receptor exige carga opuesta y corriente de Viento vigente sobre el mismo cuerpo, con identidad y generación coincidentes. La resultante debe apuntar al receptor con al menos 4 m/s² proyectados y el cuerpo debe acercarse a al menos 1 m/s. Se comprueba antes de cancelar la corriente por captura. La condición gravitatoria de N2 queda apagada en N3.

La captura válida de C3 concede «Acceso habilitado» y abre G. El checkpoint individual CP2 está en la antecámara de Z3 y se activa al cruzarla. Los cuerpos del mecanismo admiten Viento y Magnetismo; Backspace con Magnetismo los devuelve a sus orígenes sin conceder partes de arma, reponer energía ni alterar por sí mismo los hitos.

N3 conserva tres hitos encadenados: «Acceso habilitado», «Refrigeración sellada» y «NEXUS detenido». N1 y N2 mantienen sus dos ranuras de objetivos. La recuperación individual conserva los hitos; una restauración completa aplica los de la foto correspondiente, con cuerpos, compuertas y mecanismos coherentes.

«NEXUS detenido» abre la salida. Gana el primer jugador activo que entra; si no queda ninguno activo, la recuperación tiene prioridad y la salida espera. El recorrido de aceptación sigue siendo menú→N1→N2→N3→final en 1P y 2P.

Las transiciones llevan el progreso realmente obtenido. Avanzar de nivel no sustituye la activación manual de una estación. Continuar y la derrota colectiva utilizan el último guardado válido, que puede pertenecer a un nivel anterior.

Los niveles 4 y 5 quedan como ampliaciones opcionales fuera de esta entrega. No contienen información necesaria para comprender o terminar la historia. La campaña de cinco niveles permanece como visión del GDD v1.0.

## §8.1 «Jefe final: NEXUS»

**Destino:** en «8.1 Jefe final: NEXUS», insertar después del primer párrafo y antes de «Fase 1: sellar la refrigeración». Conservar el resto de la sección, incluidas las dos fases, cuatro familias y límites propios de N3.

**Origen:** NEXUS conservado de v1.2; D-058, especificación §§4, 7 y 8.

**Texto de inserción:**

Viento se obtiene del jefe previo de Z1, antes de C3. NEXUS no concede una física necesaria para resolver su enfrentamiento. El disparo inicial no lo aturde y las armas especializadas y granadas no permiten afectar directamente a su núcleo.

D-058 no convierte sus acciones ambientales existentes en fuentes nuevas de daño al jugador. Los peligros adicionales deben estar montados explícitamente, ser legibles y respetar las reglas de salud. No se permite guardar durante el enfrentamiento. La restauración colectiva desde la estación anterior a C3 repite C3 y NEXUS; el checkpoint de la antecámara conserva su función de recuperación individual en cooperativo.

## §9 «Progresión y rejugabilidad»

**Destino:** sustituir todo el contenido de «9. PROGRESIÓN Y REJUGABILIDAD», hasta «10. INTERFAZ Y EXPERIENCIA».

**Origen:** D-058, especificación §§7 y 8; instrucciones actuales de LEEME.txt. Sustituye la ausencia de salud, la recuperación siempre individual y el progreso basado únicamente en el mayor nivel iniciado.

**Texto de reemplazo:**

La progresión distingue permisos de físicas, inventario común, recursos personales, checkpoints individuales y estaciones persistentes. Los permisos proceden de jefes; las partes construyen armas o preparan granadas. La campaña termina en N3.

### Salud y derribo

Cada jugador tiene salud personal, inicialmente 100. Las capturas válidas de Centinelas y los peligros explícitos la reducen; llegar a cero provoca derribo. El vacío o salir del volumen jugable es letal. No hay regeneración pasiva de salud y las cápsulas de energía no curan.

Los datos iniciales son 25 de pérdida por captura, intervalo de captura de 1,25 s e invulnerabilidad posterior de 1 s. Los peligros de contacto parten de 25 cada 1 s. El aturdimiento impide capturar. Los contactos simultáneos no multiplican el daño fuera de la ventana admitida.

### Tres vidas compartidas

La campaña comienza con tres vidas del equipo, tanto en individual como en cooperativo.

| Situación | Recuperación |
|---|---|
| El jugador de 1P llega a cero de salud | Se pierde una vida y se restaura la última estación guardada. |
| Un jugador de 2P queda derribado y el compañero sigue activo | Reaparece individualmente tras 1,5 s, en su checkpoint, con 50 de salud y la misma energía. No consume vida común. |
| No queda ningún jugador activo | Se pierde una sola vida y se restaura el último guardado para el equipo. |
| Se desconecta el único compañero activo | La autoridad reevalúa la situación y ejecuta, si corresponde, una sola recuperación colectiva. |
| Se agotan las vidas | Game over común y nueva campaña desde N1. |

La recuperación completa devuelve la salud a 100 y aplica los recursos y el progreso del estado restaurado. La gracia inicial de reaparición es 3 s. Las poses deben estar libres y protegidas.

La pérdida de una vida se registra de forma persistente separada de la foto de estación. Cargar un guardado anterior no repone vidas gastadas. Una caída simultánea o una notificación repetida no descuenta dos vidas.

### Checkpoints y tecla R

Los checkpoints son puntos de recuperación individual de la sesión; no sustituyen las estaciones persistentes.

Soltar R después de 1,5 s y antes de 4 s recoloca al jugador en su checkpoint sin curar, recargar, consumir vida ni borrar progreso. Con salud cero no reactiva al jugador ni adelanta su recuperación.

Mantener R durante 4 s reinicia el nivel actual, afecta a todo el equipo y consume una vida común. Se restaura la foto de entrada al nivel: se pierde lo obtenido después de esa entrada, incluidos permisos, partes y armas, y se conserva lo realmente heredado. El guardado manual sigue disponible, con el contador de vidas reducido. Si se gasta la última vida, se ejecuta game over.

Cualquiera de los dos jugadores puede solicitar este reinicio; el host lo mide, valida y ejecuta, con aviso al compañero. Durante la cuenta atrás de victoria, R conserva prioridad de reinicio y el mismo coste. Desde el estado de carga no se acepta otro reinicio. Hay que soltar la tecla antes de una nueva solicitud.

### Estaciones manuales y persistentes

Una estación se activa manteniendo E durante 1 s, a un máximo inicial de 2,5 m y con línea de visión. Basta un jugador activo. Llegar al lugar, cruzar un checkpoint o entrar en un nivel no equivale a guardar.

Activarla registra el progreso; no teletransporta a los jugadores ni restaura inmediatamente el mundo. El guardado persiste entre sesiones y contiene nivel, estación, permisos, jefes vencidos, armas, partes, granada preparada, energía por rol y el progreso lógico admitido por su perfil seguro. Incluye neutralizaciones y recursos consumidos necesarios para impedir duplicaciones.

La restauración utiliza posiciones canónicas seguras para cuerpos, enemigos y mecanismos. No conserva posiciones arbitrarias de cajas, velocidades, persecuciones, efectos temporales ni proyectiles. Una pieza capturada por un receptor se reconstruye con su estado lógico y físico coherente.

El diseño inicial contempla estaciones en el refugio de entrada y un puesto avanzado de cada nivel:

| Nivel | Estación inicial | Estación avanzada |
|---|---|---|
| N1 | Refugio de aparición. | Junto al checkpoint avanzado, antes de Z3. |
| N2 | Refugio de aparición. | Puesto protegido de Z2, antes de cruzar G. |
| N3 | Refugio de aparición. | Puesto de observación anterior a C3. |

Las estaciones tienen poses alternativas fuera de patrullas y recuperaciones de objetos. No se guarda con una granada en vuelo ni durante el enfrentamiento de NEXUS.

«Guardado» solo se muestra tras confirmar persistencia y lectura válida. Si falla, se conserva el registro anterior y se informa. Un registro dañado o incompatible no se convierte silenciosamente en una campaña nueva.

### Continuar y cooperativo

Continuar recupera la última estación válida y el contador vigente de vidas. En cooperativo se utiliza el guardado del anfitrión; el compañero recibe el estado común y sus recursos de rol sin sobrescribir su campaña local. Continuar en individual utiliza los recursos del rol anfitrión.

La migración diseñada para progreso antiguo comienza al inicio del nivel registrado, con tres vidas y energía inicial. N2 hereda Empuje y Gravedad; N3 hereda además Magnetismo. No se inventan armas especializadas ni partes, y se conserva el registro original.

### Game over

Al agotarse las vidas se publica un aviso común, inicialmente de 5 s, y se vuelve al inicio de N1 como campaña nueva: tres vidas, disparo inicial y ningún permiso de física, arma especializada o parte.

Antes de permitir reanudar, el destino persistente debe quedar actualizado a esa nueva N1. Cerrar durante el aviso no permite recuperar mediante Continuar la campaña avanzada agotada.

### Transiciones

Se conserva el aviso de victoria de 5 s y la decisión autoritativa del host en 2P. El reinicio prioritario cancela el avance con su coste de vida; desde la carga se bloquean nuevas recuperaciones. La entrada tardía se rechaza durante transición, recuperación colectiva y game over. El plazo aprobado de transición continúa siendo 30 s.

## §10.1 «Menú»

**Destino:** sustituir la línea bajo «10.1 Menú», hasta «10.2 HUD».

**Origen:** opciones actuales de LEEME.txt; D-058, guardado y campaña cooperativa. Se elimina la promesa genérica de configuración sin respaldo en la referencia actual.

**Texto de reemplazo:**

- Nueva partida: campaña individual desde N1, con tres vidas.
- Continuar: campaña individual desde la última estación guardada válida.
- Descartar guardado: opción presentada cuando el guardado está dañado, para apartarlo y poder comenzar de nuevo.
- Cooperativo, dos jugadores: nombre de sala común y opciones «Crear sala — Nueva campaña», «Continuar campaña del anfitrión» y «Unirse a la sala».
- Salir.

El menú debe informar de un guardado dañado, incompatible o no disponible. No promete continuidad desde una estación que no se haya activado.

## §10.2 «HUD»

**Destino:** sustituir todo el contenido de «10.2 HUD», hasta «11. ARTE Y AUDIO».

**Origen:** señales de v1.2; D-058, especificación §§4–10; instrucciones actuales de LEEME.txt.

**Texto de reemplazo:**

El HUD presenta por eventos:

- Física, signo y arma seleccionados; permiso bloqueado, recuperación y coste energético.
- Energía y salud personales; salud o derribo del compañero y vidas compartidas.
- Tres armas especializadas y progreso de sus partes, diferenciando partes reservadas e instaladas.
- Disponibilidad de la granada común, carga elegida y recuperación de sus partes.
- Retícula, objetivos válidos e interacciones contextuales.
- Siguiente objetivo, concesión del jefe, hitos y condición de salida.
- Progreso de interacción con estaciones y confirmación o fallo de guardado.
- Estado «Camuflado» o «Expuesto».
- Destino de recuperación y aviso explícito de que R completo consume una vida del equipo.
- Game over y reinicios colectivos.

Las señales distinguen aturdimiento, adhesión y neutralización. La silueta magnética conserva el criterio y alcance de la carga: aparece únicamente sobre piezas magnéticas válidas al seleccionar 3 o 4.

El inventario no pausa la partida. La presentación no concede permisos ni decide recursos. Los avisos narrativos responden a entrada, hitos y salida sin detener la simulación.

## §11 «Arte y audio»

**Destino:** sustituir todo el contenido de «11. ARTE Y AUDIO», hasta «12. TECNOLOGÍA Y ARQUITECTURA».

**Origen:** D-054–D-057 para producción y dirección visual; D-058 para prioridad jugable y pausa de N3. Audio conservado de v1.2. Sustituye la exclusión de Blender y las identidades industriales anteriores donde corresponda.

**Texto de reemplazo:**

La dirección artística mantiene ciencia ficción seria y estilizada, con enclaves tecnológicos y mundos afectados por fracturas. Los colores reservados de habilidades, objetivos y peligros conservan su función; la decoración no simula señales interactivas.

Cada nivel tiene dos ambientes dentro del mismo mapa, sin añadir salas ni niveles:

| Nivel | Z2 | Z3 |
|---|---|---|
| N1 | Desfiladero de roca fracturada. | Estratos suspendidos estáticos fuera del recorrido. |
| N2 | Caverna de magnetita, con crestas oscuras y vetas mates. | Cámara mineral facetada de composición radial. |
| N3 | Infraestructura mecánica colapsada. | Núcleo de control de NEXUS, más ordenado alrededor del jefe. |

Z1 conserva su función de enclave tecnológico y queda reservada al montaje jugable de progresión. N3 robótico sustituye el cañón natural propuesto anteriormente. Su pase visual está en pausa y sin integrar, pendiente de compatibilizar jefe previo a C3, estaciones y camuflaje. No se considera una mejora presente en la entrega hasta su integración y validación.

Las envolventes respetan los límites físicos existentes: no crean roca atravesable próxima al jugador, cielos que revelen techos invisibles ni obstáculos decorativos sobre rutas. En N2, el imán real conserva su silueta y la señal magnética sigue siendo la única que comunica polaridad; se evitan cristales brillantes que parezcan interactivos. En N3 quedan despejadas rejillas, trayectorias, banda alta y visión de NEXUS.

Las salidas pueden presentarse como portales violetas conservando bloqueo, apertura y transición. No requieren vistas a otra escena ni renderizado recursivo, y no ocultan la señal roja ni compiten con NEXUS. Solo se incluyen donde estén probadas.

Blender está autorizado para modelos propios generados mediante scripts reproducibles. Se conservan fuentes de autoría, exportaciones FBX, especificaciones de materiales y manifiestos de colocación. Se utiliza una versión fijada y un piloto de exportación validado. No se descargan modelos de terceros ni se utiliza MCP de Blender sin una aprobación adicional.

Codex produce scripts, modelos y renders; Claude integra materiales, aplica colocaciones y opera Unity en exclusiva. Las mallas del pase visual son hijas de presentación, sin colliders ni Rigidbody nuevos y sin modificar reglas, NavMesh, física o red. Los cambios jugables de D-058 se autorizan y verifican por separado.

Los modelos Tripo de robots y variantes requieren su integración visual sobre actores con comportamiento definido. Su apariencia no añade capacidades. El dispositivo y las especializadas comunican modo y disponibilidad; el pulido y las animaciones son recortables.

Estos ambientes son objetivos de dirección artística. Donde falte integración o validación se conserva el aspecto anterior. LEEME.txt no acredita qué lotes visuales están integrados.

El audio contempla habilidades, choques, pasos, robots, sistemas, peligro, ambiente y momentos narrativos, activados por eventos. Se mantienen los criterios de claridad de aviso y cierre, sin importar código ni assets de ShooterVR. Los sonidos preparados por el usuario requieren integración de Claude. El catálogo previsto no equivale a una declaración de implementación completa.

## §12.1 «Observaciones técnicas»

**Destino:** conservar el contenido de «12.1 Observaciones técnicas». Insertar al final, antes de «13. ALCANCE».

**Origen:** D-058, especificación §§1–10; D-041 conservada por v1.2.

**Texto de inserción:**

El perfil D-058 separa permisos de físicas, inventario común, recursos personales, vidas y estado persistente. Las reglas y datos se comparten entre Offline y Fusion; los adaptadores coordinan simulación, presentación, persistencia y cambios de escena.

El host valida y aplica disparos, recogidas, recetas, gasto energético, salud, neutralizaciones, recompensas y recuperaciones. Las solicitudes incluyen contexto suficiente para rechazar duplicados o acciones de una generación o mundo anterior. La entrada tardía recibe el estado vigente, sin depender de reproducir avisos antiguos.

Las restauraciones completas cancelan acciones, efectos y proyectiles anteriores y reconstruyen una configuración coherente antes de admitir entradas. El estado de los mecanismos se restaura explícitamente; no se simulan interacciones falsas ni neutralizaciones para reconstruir progreso.

El guardado es versionado, comprueba integridad y conserva el último registro válido. Las vidas vigentes se mantienen separadas de la foto de estación. La escritura persistente se realiza fuera de la simulación de red y se confirma antes de anunciar éxito. Una versión futura se protege contra sobrescritura.

Los datos de balance permanecen en ScriptableObjects. El camuflaje se calcula por objetivo, sin modificar globalmente los sensores compartidos. La salud del jugador no introduce interfaces de daño directo para enemigos.

Ambos jugadores necesitan la misma versión compatible de contenido y reglas. El laboratorio y el respaldo D-053 conservan sus perfiles; no se mezclan parcialmente con D-058 ni se migra a GameMode.Single.

## §13.1 «Compromiso inicial»

**Destino:** sustituir todo el contenido de «13.1 Compromiso inicial», hasta «13.2 Fuera de alcance inicial».

**Origen:** compromiso de campaña conservado de v1.2; D-053–D-058.

**Texto de reemplazo:**

- Entrega del 10 de diciembre de 2026: MVP F0–F4 y campaña narrativa de tres niveles, con desenlace en N3.
- Individual offline y cooperativo online de dos con Photon Fusion 2 Host Mode; reglas puras compartidas y mecánicas nuevas en ambas composiciones.
- Cuatro físicas: Empuje y Gravedad concedidos por el jefe de N1, Magnetismo por el Guardián de N2 y Viento por el jefe previo a C3 de N3.
- Dispositivo inicial aturdidor sin daño directo; neutralización de enemigos mediante el entorno.
- Retos compatibles de D-053 y barrera obligatoria de N1/B; tres armas especializadas de tres partes, granada ambiental e inventario común.
- Energía y salud personales, tres vidas compartidas, recuperación individual o colectiva según el estado del equipo y game over.
- Estaciones manuales persistentes, restauración segura y guardado cooperativo propiedad del anfitrión.
- Camuflaje y dificultad creciente por datos; variantes de rivales con comportamientos existentes, sujetas a integración y recorte.
- N2-R1 de Gravedad y Magnetismo; C3 de Magnetismo y Viento; NEXUS de dos fases y cuatro familias ambientales.
- Interfaz, transiciones autoritativas, historia ligada a hitos y recuperación sin bloqueos.
- Dirección visual de D-054–D-057 según lotes integrados y validados; pase visual de N3 en pausa. La producción visual no sustituye funcionalidad ni evidencia.
- Congelación al cierre del 8-dic, candidato y demostración el 9-dic y entrega el 10-dic. D-058 tiene el orden de recorte y respaldo descritos en «14. PLAN DE DESARROLLO».

## §13.2 «Fuera de alcance inicial»

**Destino:** sustituir todo el contenido de «13.2 Fuera de alcance inicial», hasta «14. PLAN DE DESARROLLO». Eliminar expresamente la exclusión anterior de inventario, recetas y guardado dentro del nivel, ya sustituida por D-058.

**Origen:** exclusiones compatibles de v1.2; ampliaciones expresas de D-058.

**Texto de reemplazo:**

- Mundo abierto, PvP y soporte para más de dos jugadores.
- Destrucción universal del escenario o construcción libre.
- Sistemas RPG extensos, tienda, clases y personalización amplia.
- Catálogo de armas o recetas más allá del dispositivo base, tres especializadas y granada definidos.
- Dificultades seleccionables adicionales; la progresión de dificultad se realiza por datos de campaña.
- Generación procedural, power-ups temporales, oleadas y emboscadas.
- Lanzar el dispositivo o las armas.
- Nuevas salas o niveles para alojar las adiciones.
- Anulador y Recolector con mecánicas propias.
- Migración de host y migración del individual a GameMode.Single.
- Temporizadores para los retos de partes en esta entrega.
- Niveles 4 y 5 y Fricción, conservados como ampliaciones opcionales posteriores.

D-058 incorpora inventario, recetas acotadas, granada, recursos, vidas y guardado por estación. Esta autorización no abre el resto del backlog. Las variantes visuales de enemigos reutilizan comportamientos existentes y no incorporan automáticamente arquetipos retirados.

## §14 «Plan de desarrollo»

**Destino:** sustituir todo el contenido de «14. PLAN DE DESARROLLO», hasta «15. RIESGOS Y MITIGACIÓN». Retirar las instrucciones incompatibles del control antiguo de piezas y su orden de recorte; conservar el historial de decisiones en sus fuentes, sin aplicarlo como regla vigente de D-058.

**Origen:** D-052 conserva las fechas finales; D-053, retos y respaldo; D-054–D-057, producción visual; D-058, especificación §§12–14.

**Texto de reemplazo:**

La entrega mantiene MVP y tres niveles en 1P y 2P. D-058 amplía el contenido autorizado con progresión por jefes, armas, recursos y supervivencia. El usuario acepta el riesgo de llegar al 10-dic con fallos o pruebas pendientes; esa aceptación no convierte una prueba no ejecutada en superada.

| Fecha | Objetivo de planificación |
|---|---|
| 3-dic | Preservar el respaldo D-053 y fijar contratos y perfil D-058. |
| 4–7 dic | Integrar secuencialmente permisos, jefes, energía, inventario, persistencia, salud, granada y camuflaje, con montaje y comprobaciones de ambas composiciones. |
| 7-dic, cierre | Control propuesto de recorrido completo con guardado, derrota y restauración en ambas composiciones. |
| 8-dic | Correcciones, regresión, recuperación, rendimiento y selección de una configuración coherente. Congelación de contenido al cierre del día. |
| 9-dic | Candidato, demostración, comprobación del ZIP extraído y relación exacta de pruebas y defectos pendientes. |
| 10-dic | Entrega de la configuración identificada. |

Las fechas son objetivos, no evidencia de cumplimiento. La secuencia de integración respeta dependencias: permisos antes que recursos y recetas; persistencia antes de activar pérdidas de vidas con retroceso; inventario y restauración antes de granada. Los cambios a conductores compartidos, entrada y réplicas se integran secuencialmente.

El pase visual se limita a lotes revisados e integrados. D-054/D-055 sitúan producción e integración hasta el 7-dic y regresión el 8-dic. El nuevo pase visual de N3 permanece en pausa hasta fijar su montaje jugable; no se promete su reanudación o integración por el solo calendario.

### Orden de recorte de D-058

Cada recorte exige un perfil coherente, revisión de sus cambios y una declaración del comportamiento final:

1. Detalle visual, animaciones y producción adicional de Blender.
2. Actores adicionales y endurecimiento de dificultad; conservar actores y coberturas anteriores. Retirar después camuflaje si tampoco está probado.
3. Granada y recuperación de partes, retirando sus reservas pendientes; conservar las armas de tres partes.
4. Salud, vidas y game over como conjunto, restaurando el contrato anterior de derribo y reinicio.
5. Inventario y recetas de armas si siguen fallando; los permisos por jefe permanecen independientes.
6. Guardado por estación, únicamente después de retirar lo que dependa de su recuperación; volver de forma explícita a Continuar al inicio del nivel.
7. Presupuesto energético, si bloquea encuentros o cobra de forma inconsistente.
8. Retirada completa de D-058 y entrega del respaldo D-053.

No se entrega salud y vidas con restauración incompleta, granada con partes duplicables ni una física concedida después del encuentro que la exige. Si la configuración recortada no supera su recorrido y recuperación, se utiliza el respaldo D-053.

Los lotes visuales son los primeros candidatos a recorte. La retirada visual conserva el aspecto anterior y no reduce pruebas o funcionalidad para financiar decoración.

El respaldo D-053 se conserva por separado, sin sobrescribirlo, identificado con build, commit, paquete y hash. Su cierre debe acreditarse mediante sus evidencias. Se mantiene también la regresión del laboratorio y la medición de rendimiento del ejecutable; los FPS son informativos, sin inventar un umbral de aceptación.

La evidencia distingue lectura estática, pruebas de reglas, humo, recorrido real y pruebas en dos equipos. Una preparación sintética no certifica la progresión; dos procesos en un equipo no se presentan como dos equipos. Toda prueba pendiente se declara sin evidencia.

## §15 «Riesgos y mitigación»

**Destino:** bajo «15. RIESGOS Y MITIGACIÓN», sustituir la tabla completa, antes de «16. CRITERIOS DE ACEPTACIÓN».

**Origen:** riesgos de v1.2; dependencias, recuperación y calendario de D-058; límites visuales de D-054–D-057.

**Texto de reemplazo:**

| Riesgo | Mitigación |
|---|---|
| Complejidad y bloqueos físicos | Limitar cuerpos y efectos, conservar apoyos estáticos y proporcionar recuperación local. |
| Desincronización o acciones duplicadas | Una autoridad de simulación, validación de contexto y estado compartido actualizado para entrada tardía. |
| Jefe que exige la física que concede | Situarlo antes del primer uso obligatorio y resolverlo con trampa o capacidades anteriores. |
| Agotamiento energético | Regeneración garantizada, recargas accesibles y comprobación de combinaciones obligatorias con dispositivo base. |
| Duplicación de partes o recetas | Identidades y generaciones únicas, reservas explícitas y recuperación autoritativa. |
| Restauración incoherente o vidas recuperables por carga | Reconstruir estado lógico y físico conjuntamente; mantener las vidas vigentes fuera de la foto de estación. |
| Desbalance individual/cooperativo | Soluciones completas en solitario y comprobaciones desde ambos roles. |
| Pase visual que altera lectura o recorrido | Mallas de presentación sobre geometría conservada, lotes validados y retirada al aspecto anterior. |
| Alcance y calendario de D-058 | Integración por dependencias, recortes coherentes y respaldo D-053 separado; declarar defectos y pruebas pendientes. |

## §16 «Criterios de aceptación»

**Destino:** sustituir todo el contenido de «16. CRITERIOS DE ACEPTACIÓN», hasta «17. VISIÓN FINAL». Son criterios que deben verificarse, no una declaración de que ya se han superado.

**Origen:** compromisos compatibles de v1.2; D-053–D-058; matriz de aceptación de la especificación D-058 §11.

**Texto de reemplazo:**

1. Control FPS funcional en PC con teclado y mouse, sin requerir dispositivos VR.
2. Disparo inicial disponible desde N1: aturde, aparta cuerpos ligeros y rompe objetos frágiles habilitados, sin daño ni neutralización directa. Se verifican límites, inmunidad y ausencia de prolongación por repetición.
3. Progresión real por jefes en Offline, host y cliente: N1 se resuelve sin físicas mediante trampa ambiental y concede Empuje y Gravedad; el Guardián concede Magnetismo antes de N2-R1; el jefe de N3 concede Viento antes de C3. Las partes no conceden permisos.
4. Barrera de N1/B vinculada a la neutralización del jefe y coherente tras restaurarlo. Retos conservados con rutas estáticas, retirada, recuperación y resolución en solitario, sin usar muerte o reaparición como atajo.
5. Tres armas y nueve partes con inventario común, montaje automático al reunir tres partes libres y permiso válido, consumo especializado del 80 % y selección personal validada. Las transiciones conservan lo realmente obtenido, sin regalar armas.
6. Granada común de dos partes: preparación, desmontaje, lanzamiento único y recuperación de ambas partes sin duplicación ni posiciones inaccesibles. Sus efectos son ambientales, respetan cupos y no conceden hitos automáticamente.
7. Energía personal con cobro solo por acciones aceptadas, recargas y regeneración hasta el umbral definido. Se demuestra recuperación desde energía agotada antes de los encuentros obligatorios, sin exigir especializadas ni granadas.
8. Salud y tres vidas comunes con recuperación individual cuando queda un compañero activo, una sola pérdida en derrota colectiva y persistencia correcta del contador. R corto no cura ni recarga; R completo consume una vida y restaura la entrada al nivel.
9. Game over al agotar vidas, reinicio de campaña desde N1 y persistencia que impide recuperar el guardado avanzado al cerrar durante el aviso.
10. Estaciones manuales comprobadas mediante guardado, cierre, Continuar y restauración segura. Se verifican permisos, inventario, energía, neutralizaciones, recursos consumidos y coherencia de mecanismos, incluida captura del receptor. Un fallo de escritura no anuncia éxito ni destruye el registro válido anterior.
11. Cooperativo con autoridad del host, guardado del anfitrión, entrada tardía coherente y reconexión sin recargas gratuitas. Se comprueba salida del cliente, cierre de sala por salida del host y protección de la campaña local del invitado.
12. Camuflaje que reduce detección sin invisibilidad, sin anular proximidad ni borrar persecuciones. Actores adicionales y dificultad conservados solo con recorrido y rendimiento evaluados; una variante visual no introduce un arquetipo nuevo.
13. N2-R1 exige carga opuesta y Gravedad vigente. C3 exige carga opuesta y Viento vigente sobre el mismo cuerpo, con sus condiciones y recuperación. NEXUS conserva dos fases ambientales, cuatro familias de acciones y tres hitos encadenados; el núcleo no admite habilidades directas.
14. Recorrido continuo menú→N1→N2→N3→final en 1P y 2P, sin permisos inyectados, barreras desactivadas ni teletransporte de preparación. La aceptación D-058 añade recogida de las nueve partes, una granada con recuperación, guardado y al menos una derrota colectiva.
15. HUD e instrucciones coherentes con permisos, inventario, recursos, estaciones y coste de reinicio. Las señales distinguen aturdimiento, adhesión y neutralización; los avisos narrativos no pausan la partida.
16. Regresión del laboratorio, transiciones, recuperación, humo, rendimiento y ejecución del ZIP extraído sobre una build identificada. Cada resultado indica modo y entorno de prueba. El aspecto visual declarado corresponde a lotes integrados; N3 visual en pausa no se presenta como terminado.
17. Congelación al cierre del 8-dic, candidato y demostración el 9-dic y entrega el 10-dic, con perfil final, recortes, defectos y pruebas pendientes identificados. Ninguna fecha, revisión documental o aceptación de riesgo sustituye la evidencia de QA.

## Pendientes para la generación e integración

Claude debe revisar estos reemplazos y generar `FRACTURE_Reality_Warfare_GDD_v1.3.docx` desde v1.2, conservando v1.2 y versiones anteriores. Las instrucciones editoriales y los apartados finales de este archivo no se incorporan como reglas del juego.

Generación: `python -I tools/gdd_v13.py` crea v1.3 desde v1.2; v1.2 y anteriores no se modifican. Codex redactó el borrador en solo lectura; Claude lo integró.

Evidencia documental: lectura aislada del XML del GDD v1.2; contraste con el modelo DOC-D052, D-053–D-058, marco, especificación y LEEME.txt; comprobación de los encabezados utilizados como anclas. HEAD consultado: `19638a95a9642a54893574ab4d8bf1ec8fef02ce`.

Este encargo no requiere conexiones nuevas en Unity. El montaje y la comprobación de jefes, trampas, partes, estaciones, bancos alternativos, peligros, camuflaje, variantes y presentación corresponden a las tareas de implementación de Claude. No se ejecutaron Unity, builds ni pruebas de juego.

## A confirmar

- **Primera derrota sin estación activada:** las fuentes establecen retorno al último guardado, pero no concretan completamente el destino de recuperación de una campaña nueva antes de activar su primera estación. Debe declararse el respaldo inicial sin presentar como manual un guardado automático.
- **Configuración final de estaciones:** ubicaciones, poses y perfiles seguros de la especificación son diseño. Falta acreditar aquí su montaje y restauración observada, especialmente el retroceso de N3 antes de C3 y los retornos hacia estaciones de niveles anteriores.
- **Rivales y dificultad efectivamente incluidos:** confirmar el censo final, las variantes Tripo integradas y los valores de balance de la build. Los recuentos y parámetros de la especificación no se presentan como resultados de Unity.
- **Lotes visuales incluidos:** identificar qué lotes de N1 y N2 y qué portales están integrados y validados. El nuevo pase de N3 permanece en pausa y sin integrar según el marco; su futura reanudación requiere compatibilidad con la geometría de D-058.
- **Narrativa final:** confirmar textos de entrada, concesiones, hitos y salida. No se inventa una equivalencia entre núcleos de estabilidad, partes de armas y permisos.
- **Perfil y evidencia de entrega:** confirmar si la candidata conserva D-058 completo, aplica recortes o utiliza el respaldo D-053, y vincularla a build, commit, hash y pruebas observadas. LEEME.txt describe funcionamiento, pero no acredita por sí mismo QA completa.

**Contraste con el código (2026-12-04):** ver [QA/D-058/GDD_v1.3_A_CONFIRMAR.md](QA/D-058/GDD_v1.3_A_CONFIRMAR.md). Los puntos 1, 3, 4 y 6 están confirmados y el 2 está montado (falta observarlo jugando). En el 5, los textos de entrada de `CampaignStoryTable` contradicen D-058.
