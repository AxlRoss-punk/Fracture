# GDD v1.2 — textos de reemplazo (DOC-D052)

Fecha: 2026-12-02. Estado: **En revisión documental**. Base: `677dcb5`, rama `codex/D052-gdd`.

Documento de origen: [FRACTURE_Reality_Warfare_GDD_v1.1.docx](FRACTURE_Reality_Warfare_GDD_v1.1.docx), leído mediante `python -I`, `zipfile` y XML, sin modificarlo. Claude generará un **nuevo** `.docx` v1.2 tras revisar este texto. Se conserva el formato de [GDD_v1.1_CAMBIOS.md](GDD_v1.1_CAMBIOS.md): los rótulos «Destino» y «Origen» son instrucciones editoriales; el contenido bajo «Texto de reemplazo» o «Texto de inserción» es el texto exacto que se incorpora. Las secciones no enumeradas conservan su texto v1.1.

Fuentes aprobadas: [DECISIONES.md](DECISIONES.md), D-044–D-052, y el contrato del dispositivo del punto 4 de [D-051_POSTURA_CODEX.md](LevelDesign/D-051_POSTURA_CODEX.md), solo en lo adoptado o modificado por D-051. D-051 incorpora los núcleos de N2/N3 y el reinicio por nivel; prevalece sobre la propuesta inicial de dos piezas solo en N1. D-052 sustituye la fecha de congelación de D-051, mantiene su control del 3-dic y su orden de recorte, y sitúa candidato y demostración el 9-dic. D-043 es un cambio de proceso interno y no requiere texto en el GDD.

Estos textos documentan decisiones de diseño, no acreditan implementación ni QA superada. Las ambigüedades se recogen como «A confirmar» al final y no se convierten en reglas nuevas.

## Portada, versión e historial

**Destino:** conservar los títulos y los demás campos de la portada. Sustituir únicamente los valores de «Versión» y «Fecha» de su tabla. Añadir una fila 1.2 al historial existente, después de 1.1, sin modificar las filas anteriores.

**Origen:** DOC-D052; D-044–D-052.

**Texto de reemplazo de las dos filas de portada:**

| Campo | Definición |
|---|---|
| Versión | 1.2 — Dispositivo modular, encuentros y cierre de campaña actualizado |
| Fecha | 2 de diciembre de 2026 |

**Texto de inserción en el historial:**

| Versión | Fecha | Cambios | Fuentes |
|---|---|---|---|
| 1.2 | 2026-12-02 | Reglas de transición, progreso, viento y adhesión concretadas. Guardián pesado en N2; Anulador y Recolector fuera de la entrega. N3 con C3, tres hitos y NEXUS de dos fases con cuatro familias de acciones ambientales. Pase visual de zona de guerra e historia ligada a hitos. Dispositivo ensamblado con dos piezas en N1 y núcleos de magnetismo/viento en N2/N3; encuentros N1 Z2 y N2 Z2 revisados. Pulido del arma y animaciones sujetos a recorte. Backlog y orden de recorte actualizados. Congelación al cierre del 8-dic, candidato y demostración el 9-dic, entrega el 10-dic. | D-044–D-052 |

## §3 «Historia y ambientación»

**Destino:** sustituir el párrafo que empieza «En un futuro cercano…». Conservar §3.1 «Protagonistas y misión» e insertar después de su párrafo la conexión narrativa siguiente, antes de §4.

**Origen:** premisa conservada de v1.1; dispositivo y propósito, D-051, puntos 2 y 4; pase de historia, D-049. No se introduce un argumento nuevo ni se equiparan los núcleos de estabilidad narrativos con los núcleos del dispositivo.

**Texto de reemplazo:**

En un futuro cercano, un centro de investigación desarrolla tecnología para alterar las propiedades físicas de la materia. Un experimento falla y provoca fracturas dimensionales. El complejo queda dañado y los sistemas automatizados se vuelven hostiles. Un operador investiga el desastre, recupera núcleos de estabilidad y descubre que NEXUS, la IA administradora del sistema, es la amenaza principal. En la zona inicial segura de N1 reúne dos componentes y ensambla su dispositivo de manipulación física; en N2 y N3 incorpora los núcleos que habilitan magnetismo y viento, respectivamente.

**Texto de inserción al final de §3.1:**

La historia acompaña las acciones de la campaña: cada nivel comunica una frase de entrada, una respuesta tras cada hito y el motivo de avanzar por la salida. Los avisos se ligan a los hitos del juego, sin pausa ni cinemática. Al terminar un nivel debe quedar claro qué se buscaba, qué cambió y por qué se continúa al siguiente; N3 contiene el desenlace, sin depender de las ampliaciones opcionales.

## §4.3 «Dispositivo de manipulación»

**Destino:** sustituir el párrafo completo.

**Origen:** D-051, puntos 2, 7 y 8, y contrato adoptado del punto 4 de la postura de Codex; pulido y animaciones, D-052. Los núcleos de N2/N3 proceden de la decisión consolidada, no de la recomendación inicial de Codex.

**Texto de reemplazo:**

Una única herramienta futurista funciona como dispositivo principal: dispara efectos físicos sobre objetivos válidos, sin daño directo. Sus habilidades tienen alcance, duración, recuperación y restricciones ajustables dentro de las reglas aprobadas.

En N1 se recogen con E dos componentes identificados en la zona inicial segura, alcanzables caminando, sin habilidades ni combate. La recogida valida alcance y línea de visión. Al reunir ambos, el dispositivo se ensambla automáticamente y habilita empuje y gravedad. En la zona inicial de N2, un núcleo recogible habilita magnetismo; en la de N3, otro habilita viento, siempre antes de su primer uso. Se utiliza el mismo sistema de recogida y permiso. No hay inventario, recetas, azar, transporte físico de las piezas ni banco de fabricación; los componentes no pueden caer al vacío ni quedar bloqueados por una caja.

El progreso del dispositivo es común al equipo: recoger habilita a ambos operadores y a quien entre tarde. En cooperativo el cliente solicita y el host valida actividad, alcance, época e identidad de la pieza, aceptando la recogida una sola vez. Offline utiliza la misma regla pura. El permiso de cada habilidad se valida en la autoridad en todos los caminos de activación y se comunica por eventos al HUD; ocultar una tecla o un modelo no sustituye ese permiso. La falta de montaje es un estado distinto del derribo.

El derribo y el reinicio de checkpoint conservan lo recogido. R completo restaura solo las piezas del nivel actual; Continuar y las transiciones legítimas conceden las de los niveles anteriores. Al iniciar N1 se comienza el montaje. No se añade guardado dentro del nivel ni un formato nuevo de progreso. Los componentes de N1 no ocupan las dos ranuras de estabilizadores ni añaden una condición a la salida. El montaje no debe poder omitirse para llegar al primer encuentro; si requiere una compuerta o sistema adicional, se recorta. El laboratorio del MVP conserva el dispositivo disponible desde el inicio.

La vista en primera persona se construye con primitivas propias y gana piezas con el montaje y los núcleos. Se aprueba el pulido del arma y sus animaciones dentro del contenido autorizado hasta el cierre del 8-dic; son el primer elemento del orden de recorte. El pulido incorporado es solo presentación local, sin efecto en la simulación ni en la red: balanceo al caminar y correr y respiración en reposo según la velocidad del jugador, pulso solo sobre una acción confirmada por la autoridad, color del emisor según la habilidad seleccionada (apagado si está bloqueada), encaje breve de cada pieza nueva sin repetirse en entrada tardía y descenso del arma durante el derribo. No incluye disparo animado ni recarga. No se añade un arma por habilidad ni la posibilidad de lanzar el dispositivo. Un dato permite apagar el bloqueo de habilidades. Si falla el control del sistema de piezas del 3-dic, se retira el sistema y se vuelve al dispositivo montado desde el inicio, según §14.

## §4.4 «Habilidades principales»

**Destino:** conservar «Empuje cinético» y «Alteración de fricción — opcional». Sustituir el párrafo bajo «Alteración gravitacional»; bajo «Magnetismo», insertar la frase de desbloqueo después del primer párrafo y sustituir el párrafo que empieza «La presentación comunica signo…». Sustituir el párrafo de «Corrientes de viento». Los otros párrafos de magnetismo conservan v1.1.

**Origen:** desbloqueos, D-051, punto 2; N2-R1 y viento, D-044; adhesión, D-045; resaltado, D-047; retirada del Recolector, D-048.

**Texto de reemplazo de «Alteración gravitacional»:**

Modifica temporalmente la gravedad en zonas u objetos seleccionados: elevar elementos, habilitar rutas y desestabilizar enemigos. En N1 se habilita junto con empuje al ensamblar el dispositivo; sigue siendo una alternativa y ningún objetivo obligatorio de N1 la exige. En N2 al menos un encuentro obligatorio combina gravedad y magnetismo: su receptor solo captura una pieza con carga opuesta y gravedad alterada vigente en esa misma pieza.

**Texto de inserción en «Magnetismo», después del primer párrafo:**

En la campaña, el magnetismo se habilita al recoger el núcleo de la zona inicial de N2, antes de su primer uso, conforme al progreso común del dispositivo de §4.3.

**Texto de reemplazo del párrafo de presentación de magnetismo:**

La presentación comunica signo, silueta del objeto afectable, duración y relación activa, distinguiendo metal decorativo, metal manipulable e imanes fijos. Con magnetismo seleccionado, teclas 3 y 4, solo se resalta el objetivo apuntado si es una pieza magnética que admite carga, con el mismo criterio y alcance que la carga. No hay ese resaltado sobre piezas no magnéticas ni al seleccionar viento. Es presentación local, con la misma regla Offline/Fusion, sin cambiar cupos ni autoridad. Hay apoyos seguros, recuperación local y reinicio del mecanismo para evitar bloqueos. La adhesión del Centinela es temporal y no lo neutraliza por sí sola, según §6. El Anulador y el Recolector quedan fuera de esta entrega.

**Texto de reemplazo de «Corrientes de viento»:**

Habilidad sobre un objeto, habilitada al recoger el núcleo inicial de N3 y disponible también en su banco de pruebas. Se selecciona con la tecla 5 y se activa con clic izquierdo. La corriente es horizontal, con alcance de 10 m, y solo afecta a objetos habilitados de hasta 80 kg; no afecta a jugadores ni Centinelas. Los datos iniciales son 8 m/s² por corriente, duración de 3 s, recarga de 4 s y velocidad máxima de 6 m/s; se admite una corriente por jugador, dos por equipo y una aceleración sumada máxima de 16 m/s². Son datos ajustables dentro de las reglas aprobadas. El viento es la física principal de N3 y participa obligatoriamente en C3; no produce daño directo ni actúa sobre el núcleo de NEXUS.

## §4.5 «Combinación de habilidades»

**Destino:** sustituir el párrafo completo.

**Origen:** base v1.1; condición del receptor de N2, D-044; C3 de N3, D-046; montaje y encuentros, D-051.

**Texto de reemplazo:**

Empuje, gravedad, magnetismo y viento se combinan para resolver encuentros mediante el entorno. Tras el montaje inicial, N1 utiliza empuje en la ruta obligatoria y permite alternativas con gravedad. N2 exige al menos un encuentro de gravedad y magnetismo: el receptor requiere carga opuesta y gravedad alterada vigente sobre la pieza. N3 exige C3, cuya captura combina carga opuesta y viento vigente sobre la misma pieza con las condiciones de §7; no reutiliza la condición gravitatoria del receptor de N2. En N1 Z2 y N2 Z2 se rediseñan los encuentros para observar, preparar, ejecutar bajo presión y reconocer la consecuencia, con al menos dos resoluciones, una en solitario, usando actores y reglas actuales. En cooperación se pueden preparar y ejecutar acciones simultáneamente; en solitario los efectos y la secuencia permiten resolverlas sin compañero. Cada jugador dispone de ambos signos magnéticos. Se mantienen apoyos seguros, recursos recuperables y recuperación sin bloqueos. Las combinaciones de fricción quedan para las ampliaciones opcionales.

## §6 «Enemigos e IA»

**Destino:** sustituir toda la sección hasta §7. Se retiran las entradas que presentan al Anulador y al Recolector como enemigos de esta entrega y el párrafo «Se intenta integrar…».

**Origen:** Centinela de v1.1; adhesión, D-045 y extensión a N3 de D-046; Guardián y recortes, D-048; encuentros sin enemigos nuevos, D-051.

**Texto de reemplazo:**

### Centinela

Robot básico: patrulla, detecta, persigue o ataca y reacciona a caídas, empujes y choques. N1 tiene dos Centinelas, uno en Z2 y otro en Z3; el laboratorio del MVP conserva uno. N3 tiene S1 en Z2 y S2 en Z3, con las reglas del MVP; S2 se activa una sola vez, 2 s después del primer cruce de la compuerta G. Se mantienen la identidad de cada instancia y el soporte de varias plantillas en ambas composiciones.

La adhesión magnética de N2 se extiende íntegra a N3: un disparo de polaridad directo consume una plaza de ese signo del cupo común de dos por signo. Con el cupo lleno se rechaza con aviso. Inmoviliza temporalmente al Centinela, sin navegación, persecución ni captura; no lo atrae hacia piezas, no atrae otras piezas y no lo convierte en recurso válido para el receptor. El dato inicial es 4 s. Al vencer, vuelve a Search en el sitio y libera la plaza; retirada explícita, empuje o gravedad terminan antes la adhesión y también la liberan. Repetirla durante el efecto no lo prolonga; al soltarse dispone de 2 s de inmunidad como dato inicial. Nunca neutraliza por sí sola: impacto ambiental o caída mantienen las reglas de neutralización y cancelan la adhesión. El signo y la inmovilización se distinguen visualmente del estado neutralizado. El host valida carga y vencimiento por tick; los proxies presentan y Offline comparte la regla pura.

### Guardián

Perfil pesado del Centinela, con una sola aparición en N2, después de resolver N2-R1. No aparece en N1 ni N3, no sustituye a S1/S2 ni añade sala, mecanismo u objetivo. Resiste el desplazamiento por mayor masa, mediante la respuesta por masa existente, sin regla nueva de impulso; su masa permanece dentro de los límites manipulables. Debe demostrarse una solución ambiental accesible. No es necesario neutralizarlo para ganar ni requiere dos operadores; solo se neutraliza con impactos o caídas, sin daño directo.

Se le aplica íntegramente la adhesión de D-045, con su regresión completa, y las reglas de D-018 y D-025 sobre recuperación y restos. No bloquea objetivos permanentemente y sus restos dejan libres las rutas y posiciones de recuperación. Comparte reglas puras Offline/Fusion y autoridad del host. El viento actúa sobre las cajas, sin viento directo sobre actores.

La solución ambiental en Z3 utiliza Caja_06, otra caja del tipo existente de 10 kg, en (9; 0,5; 42); Caja_03 permanece en Z2 como recurso de S1 y reserva del receptor. El control del 27-nov se considera superado por D-048 D1 y se conserva el Guardián. D-048 mantiene la condición de candidato revisable el 30-nov y QA 1P/2P superada el 1-dic, con retirada previamente aprobada si se incumple cualquiera; este documento no acredita esas pruebas. D-051 no permite usar el Guardián como recorte para financiar sus adiciones.

### Enemigos excluidos de la entrega

El Anulador y el Recolector quedan recortados por D-048. D-051 no incorpora enemigos nuevos ni oleadas o emboscadas. Los encuentros se mejoran con los actores y reglas actuales, sin daño directo y con vulnerabilidades ambientales legibles.

## §7 «Estructura de campaña»

**Destino:** conservar el párrafo inicial de compromiso y el último sobre las ampliaciones 4 y 5. Sustituir la tabla de tres niveles y el párrafo «Cada nivel combina…» por la tabla y los párrafos siguientes.

**Origen:** campaña de v1.1; N2-R1, D-044; reglas N3 y C3, D-046; Guardián, D-048; dispositivo, encuentros y propósito, D-051.

**Texto de reemplazo:**

| Nivel | Escenario / identidad | Física y objetivo comprometidos |
|---|---|---|
| 1. El Experimento | Laboratorio ampliado en una escena de campaña derivada; se conserva Mision_Laboratorio del MVP. | Dos componentes iniciales seguros ensamblan el dispositivo y habilitan empuje y gravedad. Empuje en la ruta obligatoria y gravedad como alternativa. Dos Centinelas en Z2 y Z3; encuentro Z2 rediseñado con actores y reglas actuales, salida hacia N2. El montaje no añade una condición a la salida. |
| 2. Campo Magnético | Cajas, anclaje fijo y mecanismo magnético existentes. | Núcleo inicial de magnetismo; ambos signos por jugador y dos cargas por signo compartidas. Encuentro Z2 rediseñado y combinación obligatoria de gravedad + magnetismo con N2-R1. Una aparición del Guardián tras resolver el receptor, sin exigir neutralizarlo para ganar. |
| 3. Acceso al Núcleo | Acceso a NEXUS y desenlace de la campaña. | Núcleo inicial de viento; C3 obligatorio de magnetismo + viento, sus guías y recuperación. Tres hitos encadenados: «Acceso habilitado», «Refrigeración sellada» y «NEXUS detenido». NEXUS con dos fases ambientales y cuatro familias de acciones, según §8.1. |

Cada nivel combina exploración, encuentros ambientales y un objetivo de progreso, con varias soluciones y recuperación sin bloqueos. Los cambios de N1 Z2 y N2 Z2 ofrecen al menos dos resoluciones, una viable en solitario, y permiten observar, preparar, ejecutar bajo presión y ver la consecuencia. N3 conserva C3, sus guías y las reglas de D-046. La entrada, cada hito y la salida tienen una respuesta narrativa ligada al progreso, sin pausa ni cinemática.

En C3, el receptor de N3 solo captura una pieza con carga opuesta y una corriente de viento vigente sobre la misma pieza, con identidad y generación coincidentes. La resultante debe apuntar al receptor con al menos 4 m/s² proyectados y la pieza debe acercarse a al menos 1 m/s. Se comprueba antes de que la captura cancele la corriente; la condición gravitatoria N2-R1 queda apagada en N3. Son parámetros iniciales de la regla, ajustables mediante datos.

La captura válida concede «Acceso habilitado» y abre G hasta R completo. CP2 es individual, está en la antecámara de Z3 y se activa al cruzar G. Todas las piezas de N3 admiten viento y magnetismo; Backspace con magnetismo las devuelve a sus orígenes sin borrar hitos. Orígenes y rutas de recuperación quedan fuera de los volúmenes de los Centinelas, incluidos los neutralizados.

N3 usa la colección aprobada de 1–8 hitos con tres hitos encadenados y permanentes hasta R completo; N1 y N2 conservan sus dos ranuras. «NEXUS detenido» abre la salida y gana el primer jugador activo que entra; si ambos están derribados, la salida espera. El recorrido de aceptación sigue siendo menú→N1→N2→N3→final en 1P y 2P, con transiciones autoritativas, checkpoints y reanudación al inicio del último nivel alcanzado.

## §8.1 «Jefe final: NEXUS»

**Destino:** sustituir el párrafo completo, conservando la introducción general de §8.

**Origen:** D-046, especialmente puntos 5–9, 11 y 12; conservación de NEXUS por D-051, punto 8. Los números son datos iniciales sujetos a medición dentro de las reglas aprobadas.

**Texto de reemplazo:**

NEXUS es el enfrentamiento final de N3, viable en solitario y cooperativo mediante dos fases ambientales, sin daño directo. Su núcleo no es afectable por ninguna habilidad. El host valida las interacciones y los proxies solo presentan; Offline comparte las reglas puras.

### Fase 1: sellar la refrigeración

Se sellan dos rejillas con piezas de al menos 25 kg apoyadas en la placa durante 1 s, a una velocidad máxima de 0,5 m/s y conservando la misma pieza durante la comprobación. Las persianas tienen periodos de 5 s/3 s, aviso de 2 s y cierre pendiente. El escudo se mantiene hasta completar la fase. El resultado concede el hito «Refrigeración sellada».

### Fase 2: detener el núcleo mediante impactos ambientales

Se requieren dos impactos de piezas de al menos 25 kg en la banda alta, entre 2,3 y 4 m, con velocidad normal mínima de 3 m/s medida antes de resolver el choque en el paso físico del contacto. Cuenta un contacto nuevo por encuentro de contacto; las muestras se ligan a época, fase y paso. El aturdimiento de 3 s es solo presentación. Completar la fase concede «NEXUS detenido», abre la salida y permite finalizar según §7.

### Cuatro familias de acciones ambientales

Se retira el pulso de anulación. NEXUS realiza las cuatro familias previstas: altera la gravedad de un contrapeso no manipulable en F1, lo desplaza en F2, levanta barreras mediante persianas y pantalla de transición, y activa S2 una sola vez, 2 s después del primer cruce de G. Comparten una cronología de aviso de 2 s, ejecución y reposo; R completo cancela lo pendiente.

La pantalla se detiene y vuelve abajo si su volumen se ocupa antes o durante la subida, y nunca retiene la fase. El contrapeso K no se mueve si su volumen está ocupado. Ninguna de estas acciones afecta a jugadores, cargas, corrientes ni hitos. Eliminar una de las cuatro familias requiere aprobación del usuario.

### Mínimo y recortes propios de N3

El orden aprobado de N3-MIN es decoración → ensayo de Z1 y reserva VC → enemigos nuevos → vías alternativas (vía B, por encima del muro y pasarela) → repeticiones (segunda rejilla, segundo impacto y una sola ejecución de cada familia). La última barrera, una persiana, solo se recorta con aprobación del usuario. La referencia a enemigos nuevos no reintroduce los ya retirados por D-048.

Nunca se recortan las dos fases, el desenlace, C3 con viento, la recuperación, las cuatro familias, los tres hitos, las pruebas ni 1P/2P. Este mínimo de D-046 no autoriza a financiar las adiciones de D-051 eliminando vías alternativas u otros compromisos previos.

## §9 «Progresión y rejugabilidad»

**Destino:** sustituir las seis líneas y el párrafo «Pendiente de decisión (P-023…)». D-044 ya resolvió las reglas de transición y progreso que v1.1 dejaba pendientes.

**Origen:** base v1.1; A1–A9 de D-044; tres hitos y victoria de N3, D-046; dispositivo, D-051.

**Texto de reemplazo:**

- Montaje común del dispositivo en N1 para habilitar empuje y gravedad; núcleo inicial de N2 para magnetismo y núcleo inicial de N3 para viento, con los reinicios y concesiones de §4.3. La gravedad continúa siendo alternativa en N1, sin objetivo obligatorio que la exija.
- Puntos de control, recuperación y reintento cuando un personaje cae o un desafío falla, sin bloqueos permanentes.
- Encuentros con más de una solución mediante objetos, combinaciones y preparación; exploración de rutas y experiencia individual/cooperativa.
- Hitos ambientales permanentes una vez validados por el host, hasta R completo. N1 y N2 conservan dos ranuras; N3 encadena sus tres hitos mediante la colección aprobada.
- Victoria con aviso automático de 5 s; en 2P decide el host. R durante la cuenta atrás reinicia el nivel y cancela el avance, con arbitraje en un solo tick. Desde Loading se bloquea el reinicio. En N3, detener NEXUS abre la salida; para ganar debe entrar un jugador activo.
- Progreso del mayor nivel iniciado válidamente, con Nueva partida y Continuar y guardado versionado en PlayerPrefs. Continuar reanuda al principio del último nivel alcanzado, no dentro del nivel, y se informa si falta el nivel solicitado.
- Transiciones autoritativas y entrada tardía rechazada durante la transición, con el plazo aprobado de 30 s. Fuera de la transición, quien entra tarde recibe el progreso común del dispositivo conforme a §4.3.

La campaña termina en N3. No se necesita N4 para comprender o cerrar la historia. Las recogidas del dispositivo no añaden guardado dentro del nivel, inventario ni un formato nuevo de progreso.

## §10.2 «HUD»

**Destino:** conservar las cuatro líneas y el párrafo de señales visuales existentes. Insertar los párrafos siguientes al final de §10.2, antes de §11.

**Origen:** señales magnéticas, D-045/D-047; historia por hitos y permiso del dispositivo, D-051. No se encarga otro rediseño del HUD.

**Texto de inserción:**

El HUD recibe por eventos el progreso y los permisos del dispositivo y comunica la recogida y la habilitación de habilidades. El permiso real se valida en la autoridad; la presentación distingue dispositivo pendiente de jugador derribado. Los avisos narrativos responden a entrada, hitos y salida, sin detener la partida.

La silueta de apuntado del magnetismo sigue el mismo criterio y alcance que la carga y solo aparece sobre piezas magnéticas válidas con las teclas 3 o 4 seleccionadas. La señal de adhesión del Centinela muestra el signo y distingue inmovilización de neutralización.

## §11 «Arte y audio»

**Destino:** sustituir los dos párrafos completos.

**Origen:** dirección artística y categorías sonoras conservadas de v1.1; D-049, D-050 y D-051, puntos 4 y 5; cierre de contenido, D-052. D-050 aprueba la identidad de zona de guerra sin cambiar reglas, colisiones, física ni red.

**Texto de reemplazo:**

Dirección artística: ciencia ficción seria y estilizada, laboratorios y estructuras futuristas afectados por anomalías. Se mantiene la paleta conceptual de negros, grises, azul eléctrico y violeta, con colores de alerta para peligros, evitando el hiperrealismo. N1–N3 se presentan como una zona de guerra con identidad propia de la física de cada nivel. El pase visual trabaja estilo, decoración, materiales, iluminación y posprocesado, sin cambiar reglas, colisiones, física ni red. ProBuilder es opcional en un cambio aislado.

Blender se descarta y no se permiten modelos 3D de terceros. El usuario genera en Tripo Studio los modelos de Centinela, Guardián y NEXUS, con piloto en el Centinela y robots flotantes; Claude los integra como mallas visuales sin cambiar colliders ni datos. Codex prepara VFX por código de habilidades y NEXUS en entregas pequeñas, con paridad Offline/Fusion. El dispositivo en primera persona utiliza primitivas propias y gana piezas; su pulido y animaciones quedan sometidos al calendario y recorte de §14.

Sonido: activación de habilidades, choques, pasos, robots, sistemas, anomalías, avisos de peligro, música ambiental y momentos narrativos importantes. Se rescatan de ShooterVR criterios de claridad de aviso y cierre y categorías de audio disparadas por eventos; no se importan código ni assets. El usuario prepara los sonidos con IA al final y Claude los integra. La historia utiliza avisos ligados a los hitos, sin pausa ni cinemática. El calendario final es el de D-052: contenido aprobado hasta el cierre del 8-dic y candidato y demostración el 9-dic.

## §13.1 «Compromiso inicial»

**Destino:** conservar las tres primeras líneas de v1.1. Sustituir la cuarta, que empieza «Combate indirecto…», y la quinta, que empieza «Interfaz…». Insertar después la línea del dispositivo y los encuentros.

**Origen:** D-044/D-046/D-048/D-051.

**Texto de reemplazo de las dos líneas:**

- Combate indirecto, Centinelas, Guardián pesado de una sola aparición en N2 bajo las condiciones de D-048, elementos interactivos y NEXUS con dos fases ambientales y cuatro familias de acciones. Anulador y Recolector fuera de esta entrega.
- Interfaz, checkpoints, transiciones autoritativas, reanudación al inicio del último nivel alcanzado y tres hitos encadenados de N3, con varias soluciones, recuperación sin bloqueos y desenlace mediante la salida tras detener NEXUS.

**Texto de inserción:**

- Dispositivo común ensamblado con dos componentes iniciales en N1 y núcleos iniciales de magnetismo en N2 y viento en N3, con permisos reales y vista en primera persona que gana piezas; encuentros revisados de N1 Z2 y N2 Z2 e historia ligada a entrada, hitos y salida. Las adiciones se someten al control y al orden de recorte de §14, sin eliminar las cuatro habilidades ni los compromisos previos de campaña.

## §13.2 «Fuera de alcance inicial»

**Destino:** conservar las exclusiones de v1.1, incluido el párrafo de niveles 4 y 5 y fricción. Insertar al final de la sección el backlog aprobado.

**Origen:** D-048 y D-051, punto 6; D-052 mantiene el backlog fuera pese a ampliar el plazo de contenido.

**Texto de inserción:**

También quedan fuera de la entrega del 10-dic los power-ups temporales, la generación procedural (B2-02), lanzar el dispositivo o armas, las oleadas o emboscadas, las salas nuevas y los enemigos nuevos. El Anulador y el Recolector ya están recortados. Ampliar la congelación al 8-dic no incorpora este backlog. El dispositivo modular no abre inventario, recetas, numerosas armas ni guardado nuevo dentro del nivel.

## §14 «Plan de desarrollo»

**Destino:** sustituir todo el contenido de §14 hasta §15. La tabla conserva los controles iniciales como referencia del plan y actualiza el cierre; se eliminan la congelación del 3-dic, la del 5-dic ya sustituida, el piloto de Blender y la disponibilidad genérica de recortar al Guardián para financiar adiciones.

**Origen:** base v1.1; control y condiciones del Guardián, D-048; pase visual y reparto, D-049/D-050; paquete, control del dispositivo y recortes, D-051; calendario final, D-052. La secuencia propia de N3-MIN permanece en §8.1 y no se confunde con los recortes de las adiciones de D-051.

**Texto de reemplazo:**

La entrega del 10-dic conserva el MVP F0–F4 y la campaña de tres niveles en individual offline y cooperativo Fusion, con lógica pura compartida. El cierre tiene riesgo alto. Se utilizan primitivas y módulos existentes, con ProBuilder opcional; Blender queda descartado. El pase visual no cambia reglas, colisiones, física ni red. Las adiciones de dispositivo y encuentros son las aprobadas por D-051, sin abrir su backlog.

| Periodo | Trabajo y control |
|---|---|
| 14–20 noviembre | Plan de respaldo del MVP, N1 terminable y prototipo magnético; control del 20-nov. Decisión de mantener dos composiciones resuelta por D-041. |
| 21–27 noviembre | Plan de N2, transición, progreso y viento en ambos modos; control del 27-nov, declarado superado por D-048 D1. Se conserva el Guardián y se recortan Anulador y Recolector. |
| 28 noviembre–1 diciembre | Cierre previsto de producción del pase visual de D-049; Guardián con candidato revisable el 30-nov y QA 1P/2P exigida el 1-dic. Incumplir cualquiera de esos dos plazos activa la retirada ya aprobada en D-048; la tabla no acredita ejecución ni pruebas. |
| 2–8 diciembre | Integración, regresión, rendimiento y contenido ya aprobado: pase visual e historia, dispositivo y núcleos, encuentros N1 Z2 y N2 Z2, pulido del arma y animaciones. Control del sistema de piezas el 3-dic. Congelación de contenido al cierre del 8-dic por D-052. |
| 9 diciembre | Candidato y demostración F5-09; verificaciones y correcciones de cierre. |
| 10 diciembre | Entrega del MVP y los tres niveles en 1P y 2P. |

La congelación al cierre del 8-dic sustituye tanto la fecha del 3-dic de D-039/D-049 como el cierre del 5-dic de D-051. Solo entra contenido previamente aprobado; candidato y demostración quedan el 9-dic y la entrega el 10-dic. La ampliación no declara superadas las pruebas ni elimina el control del dispositivo del 3-dic.

### Control del sistema de piezas, 3-dic

Se deben observar recogida, permiso y reinicio en Offline, host y cliente, incluidas recogida simultánea y entrada tardía. Si falla, se retira el sistema de piezas y se vuelve al dispositivo montado desde el inicio. No se mantienen recogidas aparentes ni permisos solo visuales. El laboratorio del MVP conserva su disponibilidad original.

### Orden de recorte de las adiciones de D-051

1. Pulido del arma y animaciones.
2. Núcleos de N2/N3.
3. Sistema de piezas completo, conforme al control del 3-dic.
4. Uno de los dos encuentros revisados, conservando el de N2.
5. Cambios espaciales sin regresión.

Nunca se financian estas adiciones recortando recuperación, pruebas, Offline/Fusion, las cuatro habilidades, la combinación obligatoria de N2, C3, NEXUS, el desenlace ni el Guardián. Retirar recogidas no elimina las habilidades comprometidas. D-052 mantiene este orden. Los recortes propios de N3-MIN conservan sus límites de §8.1 y no son permiso para financiar el dispositivo o los encuentros con compromisos anteriores.

Se mantiene la regresión del laboratorio tras cambios de simulación y la medición en el ejecutable de N1–N3, incluidas las ventanas b/c de D-040; las cifras de FPS son informativas, sin umbral nuevo. Se conserva el respaldo del MVP, probado extraído y con SHA-256, sin sobrescribirlo. Solo se integran unidades revisadas y probadas. Si el mínimo protegido no cabe, se presenta al usuario la renegociación de fecha o alcance; este texto no la aprueba.

Claude construye escenas e integra materiales, iluminación, modelos visuales y audio; prueba, genera builds y mantiene registros. Codex prepara lógica y pruebas, textos de historia y VFX por código, con reglas compartidas Offline/Fusion. El usuario genera los modelos propios en Tripo Studio y los sonidos con IA al final. La demostración y el candidato requieren evidencia del recorrido en 1P/2P, no solo la revisión documental.

## §16 «Criterios de aceptación»

**Destino:** sustituir las diez líneas completas. Las adiciones de D-051 se aceptan con su control y recortes; los compromisos anteriores no se eliminan por retirarlas.

**Origen:** base v1.1; D-044–D-048 para las reglas concretadas; D-049/D-050 para presentación; D-051 para dispositivo, encuentros e historia; D-052 para el cierre.

**Texto de reemplazo:**

1. Control FPS funcional en un espacio 3D, con teclado y mouse.
2. Empuje, gravedad, magnetismo y viento activables sobre objetivos válidos en ambas composiciones, respetando los permisos comunes del dispositivo mientras se conserve el sistema de piezas. Dos componentes de N1 habilitan empuje/gravedad y los núcleos iniciales de N2/N3 habilitan magnetismo/viento antes de su primer uso. El control del 3-dic observa recogida, permiso y reinicio en Offline, host y cliente, incluida recogida simultánea y entrada tardía. Se comprueban conservación tras derribo/checkpoint, R completo del nivel actual, Continuar y transiciones con concesión de piezas anteriores y laboratorio sin requisito nuevo. Si se recorta la recogida, se conserva la disponibilidad de las cuatro habilidades; fricción queda fuera de esta entrega.
3. Combate indirecto sin daño directo; dos Centinelas en N1, uno en Z2 y otro en Z3. Guardián de una sola aparición en N2, con solución ambiental accesible, sin exigir neutralizarlo para ganar, sujeto a las condiciones y evidencia de D-048. Regresión completa de adhesión D-045 en Centinela y Guardián, incluida su extensión a N3, con inmovilización distinta de neutralización y autoridad coherente.
4. Múltiples soluciones y recuperación en los encuentros. Para las revisiones conservadas de N1 Z2 y N2 Z2, al menos dos resoluciones, una en solitario, con observación, preparación, ejecución bajo presión y consecuencia legible. N2 exige carga opuesta y gravedad alterada vigente en su receptor. N3 conserva C3 de carga opuesta y viento vigente sobre la misma pieza, sus condiciones, guías y recuperación.
5. Recorrido menú→N1→N2→N3→final completo por una persona y en cooperativo de dos, sin depender de las ampliaciones 4 y 5.
6. Conexión y sincronización coherentes de habilidades, dispositivo, objetos, enemigos y objetivos. El host valida y los proxies presentan; Offline comparte las reglas puras. Transición con aviso de 5 s, decisión del host en 2P, R durante la cuenta atrás que reinicia y cancela el avance, arbitraje en un tick y bloqueo desde Loading; entrada tardía rechazada durante la transición con el plazo aprobado de 30 s.
7. Checkpoints, recuperación sin bloqueos y reanudación al inicio del mayor nivel iniciado válidamente, mediante Nueva partida/Continuar y guardado versionado en PlayerPrefs. Hitos permanentes tras validación hasta R completo; N1/N2 con dos ranuras y N3 con «Acceso habilitado», «Refrigeración sellada» y «NEXUS detenido» encadenados.
8. NEXUS de dos fases ambientales y cuatro familias de acciones según §8.1, viable en 1P/2P, sin habilidad directa sobre el núcleo ni pulso de anulación. «NEXUS detenido» abre la salida; gana el primer jugador activo que entra y la salida espera si ambos están derribados. No se omiten C3, el desenlace ni las protecciones de recuperación.
9. Interfaz y señales comprensibles: permisos del dispositivo por eventos, silueta solo en piezas magnéticas válidas al apuntar con magnetismo, y adhesión distinguible de neutralización. Historia con frase de entrada, respuesta a cada hito y motivo de salida, sin pausa ni cinemática. Pase visual de zona de guerra con identidad de cada física y sin alterar reglas, colisiones, física ni red; modelos propios y sin importación de código o assets de ShooterVR. Ausencia de errores críticos que bloqueen el final.
10. Regresión del laboratorio y de campaña, recuperación y transiciones, y mediciones en el ejecutable de N1–N3, incluidas las ventanas b/c de D-040, con FPS informativos y sin umbral nuevo. Contenido aprobado congelado al cierre del 8-dic, candidato y demostración F5-09 el 9-dic y entrega el 10-dic; ninguna fecha sustituye la evidencia de pruebas.

## Pendientes para la generación e integración

Claude debe revisar estos reemplazos y generar el `.docx` v1.2 sin alterar v1.1 ni v1.0. No hay conexiones en Unity derivadas de este encargo documental. La aplicación de las decisiones de juego y la evidencia de su QA corresponden a sus tareas de implementación, no a este archivo.

- **Resuelto por Claude — pulido del arma y animaciones:** §4.3 describe lo implementado e integrado (`f834f22`, Codex APROBADO): presentación local, sin nuevas acciones de juego.
- **A confirmar — retirada parcial de núcleos:** el orden aprobado permite retirar primero los núcleos de N2/N3 y después el sistema completo. Debe explicitarse la configuración de permisos y presentación de esa retirada parcial si se aplica; no se reduce la disponibilidad comprometida de magnetismo y viento. El fallo del control del 3-dic sí tiene respaldo expreso: retirada del sistema de piezas y dispositivo montado desde el inicio.
- **A confirmar — evidencia final del Guardián:** D-048 D1 declara superado el control del 27-nov, pero las fuentes autorizadas para este encargo no acreditan el candidato del 30-nov ni la QA del 1-dic. Se conserva la decisión de alcance con su condición de retirada; no se declara superada una prueba ni se retira al Guardián por falta de evidencia en esta lectura.
- **A confirmar — textos narrativos y relación entre núcleos:** se aprueba ligar entrada, hitos y salida a la historia. No se han proporcionado aquí los textos finales ni una equivalencia entre los núcleos de estabilidad de la premisa y los de habilidad del dispositivo; no se inventa esa relación ni objetivos adicionales.

Evidencia documental: lectura del GDD v1.1 mediante extracción aislada del XML, contraste con D-044–D-052 y con el contrato adoptado del dispositivo, y revisión del documento de reemplazos. Estado: **En revisión documental — sin verificación nueva en Unity**. No se modifican código, escenas, prefabs, assets, registros ni documentos Word; no se hace commit.
