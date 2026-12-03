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

---
# D-057 — Enmienda a D-056: N3 robótico y dos ambientes por nivel: posturas

**Petición del usuario (2026-12-03, tras aprobar D-056):** «N3 NEXUS: quiero que el tema de este escenario sea un mundo caótico, robótico, con paredes, adornos y estructuras robóticas, ya que es el nivel final y el jefe final se encuentra ahí. Además me parece buena idea que por cada nivel haya dos escenarios». No contestó a la aclaración; Claude asume «dos ambientes por nivel en el mismo mapa».

## Postura de Claude
1. **N3 robótico: de acuerdo.** Da contraste narrativo: N1 y N2 son mundos naturales fracturados y N3 es el mundo de NEXUS, una máquina que se ha comido el paisaje (muros de placas y cables, estructuras mecánicas desordenadas, brazos y engranajes fijos, luz fría con violeta del núcleo). Sustituye el cañón de D-056 para N3. Se reutiliza la producción industrial de N2 de Codex (cerchas, pilastras, chapas, grúa) como base, inclinada y «rota» para que se vea caótica. Las rejillas reales, la banda alta y NEXUS siguen legibles; nada de flechas de corriente ni naranja de objetivos.
2. **Dos escenarios por nivel = dos ambientes en el mismo mapa:** Z2 y Z3 de cada nivel con identidad distinta, unidos por una fractura visible en el paso entre zonas. Sin salas nuevas (D-051 p. 6). Propuesta: N1 Z2 desfiladero de roca / Z3 estratos suspendidos; N2 Z2 caverna de magnetita / Z3 geoda de mineral oscuro; N3 Z2 ruinas mecánicas invadidas / Z3 núcleo robótico de NEXUS. Z1 sigue tecnológica (D-053).
3. **Coste:** duplica la variedad de piezas; se compensa con kits pequeños por ambiente y materiales compartidos. El calendario de D-056 no cambia; si no llega, cada nivel se queda con un solo ambiente (primer recorte).

## Postura de Codex (`QA_Salida/Codex/D-056/postura_codex_d057.md`; 18 271 tokens, esfuerzo medium)
**De acuerdo con N3 robótico**, condicionado a conservar geometría jugable, mecánicas y aspecto de NEXUS; el caos debe estar en la composición visual y permitir leer las soluciones.
Acepto «dos ambientes en el mismo mapa» como propuesta de alcance, pero sigue siendo una interpretación pendiente de confirmar por el usuario.
Z2 y Z3 pueden distinguirse mediante siluetas, densidad y materiales del mismo kit; no exige duplicar piezas. Z1 de los tres niveles queda bajo D-053.

- **N1 Z2:** desfiladero de roca fracturada, estratos bajos y masas compactas.
- **N1 Z3:** estratos suspendidos estáticos fuera del recorrido, con fondo más abierto; sin sugerir fuerzas inexistentes.
- **N2 Z2:** caverna de magnetita, crestas oscuras y superficies mates.
- **N2 Z3:** cámara mineral de grandes facetas y composición radial; evitar cristales brillantes que parezcan interactivos.
- **N3 Z2:** infraestructura mecánica colapsada, con cerchas quebradas y placas desplazadas fuera del espacio jugable.
- **N3 Z3:** núcleo de control de NEXUS, estructuras radiales y mayor orden alrededor del jefe; ese contraste refuerza su dominio.

**Del N2 industrial reutilizaría**, según las piezas descritas en el documento, cerchas, pilastras y chapas; la grúa solo como silueta secundaria si encaja.
Reutilizaría también el procedimiento de generación y colocación, previa comprobación de sus anclajes para N3. No he inspeccionado `n2_nave.py`, respetando la lectura limitada solicitada.
No inclinaría todo indiscriminadamente: puede producir obstáculos visuales, contactos incoherentes y apariencia de escenario transitable donde no lo es.

**Legibilidad:** despejar rejillas reales, trayectorias, banda alta y líneas de visión hacia NEXUS; ninguna rejilla decorativa debe parecer una fuente activa.
Azul eléctrico, cian, naranja, rojo y ámbar conservan sus funciones; el violeta ambiental debe quedar subordinado a NEXUS y a los portales.
**Rendimiento:** pocas mallas y materiales compartidos, fondos estáticos; evitar cables modelados en exceso, transparencias extensas, luces adicionales y mecanismos animados.

**Calendario:** N2 integrado el 4; N3 el 5–6; N1 el 6–7. Producción cerrada el 7; el 8 queda para regresión, rendimiento y build, con recorridos 1P/2P.
**Recorte:** animación y adornos → segundo ambiente de cada nivel → pase de N1 → detalle de N3 → ampliación de N2; preservar la identidad robótica mínima de N3 ya validada.
Si falla el piloto de N2, frenar la expansión. Nunca recortar pruebas ni mecánicas.
Sin archivos modificados ni verificación en Unity; Claude deberá montar y validar cada lote.

## Decisión del usuario
2026-12-03: «Sí, apruebo» (dos ambientes por nivel en el mismo mapa + N3 robótico, versión de Codex).
