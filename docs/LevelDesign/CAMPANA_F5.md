# Campaña F5 — estructura por nivel (P1, D-031)

Plantilla común y mapa de niveles. Las tareas por nivel viven aquí (D-030: el checklist conserva una fila por nivel). Cada nivel se desglosa en detalle **al llegar a él**; los niveles 1 y 2 ya están detallados abajo (2026-11-11, D-032); los niveles 3 a 5 tienen un borrador breve (abajo) que se afina al llegar a ellos. P1 es progresivo: el MVP (F0–F4) se entrega primero.

## Reglas de campaña (instrucción de niveles, 2026-11-11)
1. Identidad visual, ambiental y jugable propia por nivel.
2. Una mecánica física principal por nivel; las habilidades previas siguen disponibles.
3. Desafíos con combinaciones de habilidades y varias soluciones.
4. Todos los niveles se completan en solitario y en cooperativo de 2, y su física se sincroniza online.
5. Reutilizar el sistema físico principal; sin sistemas independientes por nivel.
6. Sin bloqueos permanentes ni rutas imposibles.
7. Escenarios, biomas, físicas o habilidades fuera del GDD son P2 (`docs/BACKLOG_P2.md`).

## Mapa
| Nivel | Nombre | Física principal | Fila del checklist |
|---|---|---|---|
| 1 | El Experimento (escenario Laboratorio; distinto de `Mision_Laboratorio` del MVP) | Empuje cinético | F5-03 |
| 2 | Gravedad Rota | Manipulación gravitacional | F5-04 |
| 3 | Superficies Inestables | Alteración de fricción (F5-01) | F5-05 |
| 4 | Caos Dimensional | Viento (F5-02) y combinación | F5-06 |
| 5 | El Núcleo | Las cuatro físicas y NEXUS | F5-07 |

## Subtareas por nivel (N = número de nivel; estado y evidencia en PROGRESO)
| ID | Contenido | Responsable típico |
|---|---|---|
| F5-N.a | Escenario y ambientación | DES |
| F5-N.b | Física predominante | GMP |
| F5-N.c | Objetivos y obstáculos | DES |
| F5-N.d | Enemigos e interacciones | AIA |
| F5-N.e | Pruebas individuales | QA |
| F5-N.f | Pruebas cooperativas (2 participantes) | QA / NET |
| F5-N.g | Validación de funcionamiento | QA |

## Detalle activo
Criterios comunes (aplican a ambos niveles): 1 escena por nivel con ruta principal en solitario; todo objeto necesario tiene recuperación (D-011, GDD 4.6); objetivos, derribo y reinicio según D-011, D-016 y P-010 a P-013; **la victoria se define por nivel** (D-017 vale solo para el MVP: aquí basta que un jugador activo llegue a la salida con las condiciones del nivel cumplidas, sin esperar al compañero). `MissionDirector` y `MissionSnapshot` hoy solo modelan 2 estabilizadores: **Requiere** extenderlos a objetivos genéricos al abrir cada nivel; los aciertos de física los aplica el host una vez (F3-02). Piezas nuevas solo con el sistema físico y de misión del MVP; lo que exija código nuevo se lista como «Requiere» y se asigna al abrir el nivel. Dimensiones, tiempos y cifras son referencias a medir, no requisitos.

### Nivel 1 — El Experimento (F5-03; F5-1.a–g)
Escenario nuevo (no `Mision_Laboratorio`, que sigue siendo el MVP). Física principal: **empuje**. **P-014 → D-032: la gravedad está disponible desde el nivel 1; ningún objetivo obligatorio la exige.**
| ID | Detalle |
|---|---|
| F5-1.a Escenario | Laboratorio parcialmente destruido, 3 zonas en línea con atajos: (1) vestíbulo de llegada con paneles caídos, (2) sala de contención con jaulas y consola, (3) núcleo de pruebas con la puerta de salida. Paleta GDD (negros/grises, azul eléctrico, violeta; alerta naranja/rojo). Trama: investigar el accidente mediante 3 terminales de registro (texto corto, opcionales salvo la última). Primitivas Unity, sin assets comprados |
| F5-1.b Física | Empuje cinético con las reglas del MVP. Enseñanza escalonada en cada zona: mover un objeto, golpear un mecanismo, derribar al Centinela por impacto. La gravedad se ve y funciona en objetos marcados como modificables, solo para atajos u otras soluciones |
| F5-1.c Objetivos y obstáculos | Objetivo: llegar a la sala del núcleo, activar la consola final y salir (la consola solo exige la terminal final; las otras 2 son opcionales y omitirlas permite terminar). Obstáculos: (1) cajas que bloquean un pasillo, resuelto con empuje (alternativa: gravedad para subirlas y saltarlas); (2) placa de presión pulsada empujando una caja encima (alternativa: lanzar una caja con empuje desde lejos); (3) puerta con panel de impacto que se activa al golpearlo con un objeto empujado. Sin objeto obligatorio sin solución en solitario. **Requiere:** placa de presión y panel de impacto como mecanismos nuevos, con estado autoritativo del host persistente (una puerta abierta sigue abierta para quien entra tarde y se restablece al reiniciar); pruebas de entrada tardía y reinicio con mecanismos activados |
| F5-1.d Enemigos | Solo Centinelas (2 en zona 2, 3 en zona 3), con las reglas D-011/D-012/D-026. Solución esperada: empujar un objeto contra él, empujarlo al vacío o encerrarlo. Requiere: nada nuevo; patrullas y zonas seguras para que cada encuentro tenga ≥2 soluciones |
| F5-1.e Pruebas individuales | Recorrido automático completo con arnés (como F2-06), uno esquivando y otro neutralizando; ruta solo con empuje (sin usar la gravedad); caja expulsada o atascada y recuperación; derribo y reaparición; prueba manual sin guía (orientarse ≈30 s, completar ≈8–15 min, a medir) |
| F5-1.f Pruebas cooperativas | 2 jugadores: ambos completan zonas 1–3; uno activa la placa mientras el otro avanza; ambos empujan el mismo objeto a la vez (autoridad única); reaparición y reinicio por cualquiera (P-012); entrada tardía (P-013); salida de un jugador (D-014); victoria con D-017 |
| F5-1.g Validación | Consola limpia, EditMode completo, FPS según el criterio que fije F4-05, matriz de bloqueos sin estados imposibles, ambos modos terminados; evidencia en `docs/QA/F5/` |

### Nivel 2 — Gravedad Rota (F5-04; F5-2.a–g; depende de F5-03)
Física principal: **manipulación gravitacional** (primera enseñanza guiada y primer obstáculo obligatorio; GDD §7: elevar objetos, abrir rutas, recuperar un núcleo). Se mantiene el empuje y se combina con la gravedad.
| ID | Detalle |
|---|---|
| F5-2.a Escenario | Instalaciones gravitacionales: 3 zonas: (1) sala de anillos con piezas flotando y plataformas inclinadas, (2) torre de contrapesos vertical con vacíos, (3) cámara del núcleo gravitacional. Misma paleta; el violeta marca lo manipulable y los anillos giran para dar identidad. Trama: recuperar el núcleo para estabilizar la instalación |
| F5-2.b Física | Gravedad local en objetos o zonas pequeñas (nunca global; GDD 4.6 y la guía técnica de gravedad local), efecto temporal con recuperación. Enseñanza en 3 pasos: elevar una caja para formar un puente o escalón; bajar un objeto para crear una rampa o aplastar un mecanismo; combinar con empuje (elevar y empujar para cruzar un vacío). Reutiliza el sistema de MVP; sin gravedad por jugador |
| F5-2.c Objetivos y obstáculos | Objetivo: recuperar el núcleo (objeto de misión con reaparición si cae) y llevarlo a la salida; el núcleo se manipula con gravedad y empuje. Obstáculos: (1) ruta bloqueada que exige elevar un contrapeso (obligatorio, con ≥2 soluciones: elevar la caja o elevar la plataforma); (2) vacío que exige elevar una pieza, con alternativa por la ruta lateral; (3) paso con duración limitada de un efecto: en solitario el efecto dura lo suficiente para la secuencia (GDD 4.5). Sin bloqueos permanentes |
| F5-2.d Enemigos | Centinelas con vulnerabilidades por gravedad: elevarlos y soltarlos sobre un contrapeso, derribarlos al vacío; 2–3 por zona. Sin Guardián ni Anulador (el Guardián es del nivel 3 y el Anulador se decide en F5-08). Requiere: confirmar que el Centinela admite gravedad elevada (D-012 ya lo permite) |
| F5-2.e Pruebas individuales | Recorrido automático completo (solo gravedad+empuje); ruta por cada solución de los 3 obstáculos; núcleo caído y reaparición; efecto de gravedad que expira en pleno uso; límites de alcance y recuperación; prueba manual sin guía |
| F5-2.f Pruebas cooperativas | Uno eleva y el otro empuja a la vez; dos gravedades sobre el mismo objeto (resolución del host); núcleo transportado y soltado por distinto jugador; entrada tardía con efectos activos; desconexión a mitad de efecto; resincronización de objetos elevados |
| F5-2.g Validación | Como F5-1.g, más matriz de estados de gravedad (activa/expirada/superpuesta) y comprobación de que el nivel 1 sigue pasando con la gravedad disponible |

## Borrador niveles 3–5 (a afinar al llegar a ellos; D-031: P1 progresivo)
Mismas reglas de campaña y criterios comunes de arriba. Cada fila resume F5-N.a–g; lo que exija código nuevo se marca «Requiere».
| Nivel | Escenario y física | Objetivos y obstáculos | Enemigos | Pruebas (1P / 2P / validación) |
|---|---|---|---|---|
| 3 · Superficies Inestables (F5-05; depende de F5-01 y F5-04) | Complejo industrial: cintas, rampas y charcos de aceite; **fricción** (superficies marcadas) combinada con empuje | Activar 2 sistemas (válvulas o generadores) y salir; deslizar cajas por rampas para pulsar mecanismos; ≥2 soluciones por obstáculo; sin superficie resbaladiza permanente (efecto temporal) | Centinelas y primer **Guardián** (pesado, resistente al empuje): se vence deslizándolo hacia un foso o contra un mecanismo con fricción + empuje. Requiere: Guardián (F5-08) | 1P: ruta solo con fricción+empuje, deslizamiento sin salida y recuperación; 2P: uno prepara la superficie y el otro empuja, dos efectos de fricción sobre el mismo objeto (host decide); validación como F5-1.g |
| 4 · Caos Dimensional (F5-06; depende de F5-02 y F5-05) | Instalación fragmentada: islas en pasillos con **viento** y combinación de las cuatro físicas | Cruzar islas con corrientes (viento + salto/gravedad), llevar un objeto de misión por 3 sectores; rutas alternativas para cada sector | Centinelas, Guardianes y primer **Anulador** (interfiere temporalmente con una alteración; se neutraliza con elementos del escenario). Requiere: Anulador (F5-08) | 1P: cada sector con 2 soluciones; 2P: viento sincronizado, objeto llevado por distinto jugador, entrada tardía con viento activo; el Anulador no deja el nivel imposible (siempre queda una física disponible) |
| 5 · El Núcleo (F5-07; depende de F5-06) | Centro de NEXUS; las cuatro físicas; jefe con fases | Desactivar los mecanismos que protegen el núcleo (gravedad, barreras, defensas), 3 fases; nada de ataques directos, ni vida de jefe: se vence con el entorno | NEXUS (jefe por fases) con Centinelas, Guardianes y Anuladores como apoyo. Requiere: máquina de fases de NEXUS | 1P: fase por fase y reinicio de fase sin bloqueos; 2P: mecanismos simultáneos (jugador A prepara, B ejecuta) pero viables en solitario por duración del efecto; resincronización de fase; validación final de campaña (checklist F5-07: jefe vencible en 1P y 2P sin ataques directos) |
