# D-056 — Mundos naturales por física y compuertas como portales (modifica GDD §3/§11, guía F5-10 y D-055 p. 3): posturas

**Petición del usuario (2026-12-03):** «quiero que los escenarios no sean muy robotizados; quiero cambios de naturaleza con temática según las físicas de cada nivel; para justificarlo, que las compuertas que nos llevan a otros niveles sean portales a otros mundos». Aún no hay imágenes de referencia.

Contexto:
- GDD v1.2: complejo científico (N1 laboratorio, N2 sala de bobinas, N3 conductos y núcleo de NEXUS); historia ligada a hitos (D-051 p. 4); fracturas violetas ya forman parte de la paleta (§11).
- D-055: Codex produce el aspecto visual con Blender por scripts; Claude monta y prueba. Entrega N2 «nave industrial» lista en `codex/D055-n2-visual` (`0cb6792`), sin montar.
- Congelación de contenido al cierre del 8-dic; entrega el 10-dic. D-053 trabaja en Z1 de N1–N3 y el dispositivo.
- El docente no permite modelos de terceros: todo se modela desde cero.

## Postura de Claude
1. **De acuerdo, como reinterpretación visual y narrativa, sin tocar la jugabilidad.** El nombre del juego ya da la justificación: las fracturas de realidad abiertas por NEXUS conectan el complejo con mundos donde domina una física. Cada compuerta de salida se presenta como un **portal** (marco con superficie violeta animada por material, sin partículas caras) y cada nivel es un mundo distinto.
2. **Se conserva la geometría jugable** (suelos, muros, tabiques, foso, plataformas, objetivos, imán, rejillas, NEXUS, Centinelas): solo cambia su revestimiento. Muros → paredes de roca/acantilado; suelos → piedra/tierra; techo → cielo con skybox propio. Sin colliders nuevos, sin cambiar rutas ni NavMesh.
3. **Temática por física (propuesta):**
   - **N1 «El Experimento» (empuje/gravedad):** el laboratorio empieza a romperse hacia un mundo de **rocas flotantes**: islas de piedra suspendidas, escombros que orbitan lento, cielo abierto pálido. Z1 se queda como laboratorio (lo toca D-053) y la transición natural se nota desde Z2.
   - **N2 «Campo Magnético»:** **caverna de mineral magnético**: cristales metálicos y vetas de hierro oscuro, rocas de magnetita, auroras verdosas en el techo. Se reutiliza la idea de bobinas como «monolitos» naturales.
   - **N3 «Acceso al Núcleo» (viento):** **cañón azotado por el viento**: acantilados erosionados, arcos de roca, árboles torcidos sin hojas, arena que corre; NEXUS como cristal o semilla violeta en el centro. Las rejillas de viento se ven como grietas por las que sopla el aire.
4. **Historia:** Codex ajusta los textos de D-051 p. 4 (entrada, hitos, salida) para hablar de portales y mundos fracturados; mismos disparadores, sin código nuevo de flujo. GDD v1.3 solo con el resumen.
5. **Legibilidad y colores reservados intactos** (guía F5-10): la naturaleza no usa azul eléctrico, cian, naranja de objetivos, rojo de peligro ni ámbar; el cobre/magnético no indica qué responde al magnetismo.
6. **Riesgo de calendario: alto.** Son tres mundos en 5 días. Plan: N2 primero (piloto completo para el 4-dic, sobre lo que ya hay del encargo industrial), N3 el 5–6, N1 (fuera de Z1) el 6–7; 8-dic regresión. Si un mundo no llega, queda el aspecto actual de ese nivel y solo se mantiene el portal. Orden de recorte: N1 → N3 → N2; nunca se recortan pruebas.
7. **Coste:** vegetación y rocas como instancias de pocas mallas, sin transparencias grandes; FPS b/c en PASA.

## Postura de Codex (`QA_Salida/Codex/D-056/postura_codex.md`; 27 507 tokens, esfuerzo medium)
**Estoy de acuerdo con D-056, condicionado a conservar la jugabilidad y limitar la producción al 7-dic; el 8 queda para regresión, rendimiento y build.** La naturaleza puede distinguir mejor los niveles, pero revestir las mismas cajas con piedra no basta: hacen falta siluetas y fondos propios, compatibles con la geometría física existente.

- **N1, empuje/gravedad:** desfiladero de roca fracturada, con bloques desprendidos y estratos suspendidos fuera del recorrido. Las piezas manipulables conservan su señal azul; las caídas y superficies de impacto deben verse claramente. Evitaría escombros orbitando: añaden trabajo y pueden sugerir fuerzas ambientales inexistentes.
- **N2, magnetismo:** caverna de magnetita, con grandes crestas minerales oscuras y vetas mates. El imán real conserva una silueta inequívoca y `MagnetismSignView` identifica los objetos compatibles; ningún cristal decorativo promete interacción. Debe seguir leyéndose la solución combinada de gravedad y magnetismo.
- **N3, viento:** cañón erosionado con arcos y vegetación seca escasa. Las salidas reales de viento conservan su contorno y señal; las grietas decorativas no parecen fuentes activas. La composición muestra las trayectorias de objetos, sin insinuar que el viento desplaza jugadores.

**Del N2 industrial reutilizaría el sistema de producción y colocación, las dimensiones y los puntos de anclaje**, sujetos a comprobar sus fuentes. El render muestra una identidad dominada por cerchas, paneles y bobinas: conservar ese conjunto impediría el cambio solicitado. Rescataría piezas puntuales como restos tecnológicos, subordinadas a la caverna; las envolventes y siluetas minerales requieren trabajo nuevo. El render no acredita integración ni rendimiento en Unity.

Los portales justifican el tránsito entre mundos si mantienen las condiciones actuales de salida, bloqueo y transición, sin vistas a otra escena ni renderizado recursivo. Su violeta no debe borrar la señal roja de peligro/cierre ni competir con NEXUS.

En historia, propondría mundos conectados por las fracturas de NEXUS, manteniendo el experimento inicial y el desenlace existente. No convertiría ahora NEXUS en una semilla: cambia su identidad y D-055 mantiene su aspecto fuera del pase. Tras aprobar D-056, Claude debe registrar la modificación del escenario y la paleta del GDD; los textos de entrada, hitos y salida deben explicar el recorrido sin añadir sistemas.

Veo estas condiciones críticas:

- **D-053 excluye Z1 de los tres niveles**, también del colocador; la excepción no se limita a N1 como podría interpretarse en la postura de Claude. Usaría esas zonas como enclaves tecnológicos, sin intervenirlas.
- Un cielo abierto no puede revelar techos invisibles ni roca atravesable junto al jugador. La envolvente debe corresponder con los límites físicos y respetar rutas, NavMesh, objetivos y visibilidad.
- Azul eléctrico, cian, naranja, rojo y ámbar conservan sus funciones; comprobaría la imagen final con iluminación y posprocesado. Omitiría auroras y brillos minerales que compitan con las señales.
- Todo se modela desde cero mediante scripts reproducibles; el piloto Tripo de la guía no habilita modelos de terceros.
- Pocas mallas reutilizadas, materiales compartidos y fondos estáticos; sin grandes transparencias, vegetación densa ni nuevas luces costosas.

**Plan:** N2 integrado y evaluado el 4; N3 el 5–6; N1 fuera de Z1 el 6–7. Cada lote exige revisión de Claude, EditMode, humo y recorrido 1P/2P, FPS b/c en PASA y aceptación visual del usuario. Si N2 no pasa el piloto, frenaría la expansión.

Recortaría primero animaciones ambientales y detalle secundario; después el pase de N1, luego N3 y finalmente N2. Se conserva el aspecto anterior donde falte validación; los portales solo permanecen si también están probados. Nunca se recortan pruebas ni mecánicas.

## Decisión del usuario
2026-12-03: «Consolidada (Codex)»: temas de Codex (N1 desfiladero de roca fracturada, N2 caverna de magnetita, N3 cañón erosionado), NEXUS sin cambios, sin auroras ni rocas orbitando, Z1 de los tres niveles tecnológica.
