# F5-05 — N3 «Acceso al Núcleo»: propuesta de diseño

Estado: **Versión corregida (2026-11-24) con las decisiones del usuario sobre las cinco discrepancias de [F5-N3_POSTURAS.md](F5-N3_POSTURAS.md). D-046 está registrada y la aprobó Codex en las revisiones C–E; la geometría de la escena la aprobó en las revisiones F–G. No verificado en juego.** El §0 tiene prioridad: donde contradice a los §1–§11 (la propuesta original del 2026-11-22), manda el §0.

## 0. Decisión del usuario y correcciones (D-046)

**Decisiones del usuario (2026-11-24, en el chat: «1. claude 2. codex, q tenga varios tipos de ataque 3. codex 4. claude 5. claude»).**

| Punto | Elegido | Qué queda |
|---|---|---|
| 1. Fases de NEXUS (N3-N1/N3-N2) | Claude | F1: dos rejillas con persiana. F2: dos impactos en la banda alta. Con las correcciones 0.3 y 0.4 |
| 2. Acciones hostiles (N3-N3) | Codex | **Se retira el pulso de anulación.** Hay una realización mínima y anunciada de las cuatro familias del GDD §8.1 (§0.5) |
| 3. Objetivos (N3-O1) | Codex | Colección de A8 con **tres hitos**: «Acceso habilitado», «Refrigeración sellada» y «NEXUS detenido» (§0.6) |
| 4. Victoria (N3-V1) | Claude | Salida de evacuación, que abre el hito «NEXUS detenido»; gana el primer jugador **activo** que entra (§0.7) |
| 5. N3-MIN | Claude | Se recortan primero las **vías alternativas**, y después las repeticiones y los mecanismos (§0.8) |

Las filas en las que coincidían las dos posturas se incluyen en D-046 tal como se presentaron en el resumen de POSTURAS (punto 6): N3-R1 con el criterio de contribución de Codex, N3-R2, N3-CP1, N3-M1 con los orígenes corregidos, N3-E1, N3-E2 y N3-E3 con la corrección sobre el Guardián. Los 17 hallazgos del encargo B se aplican como sigue; el número entre corchetes es el del hallazgo.

### 0.1 C3 y compuerta (N3-R1, N3-R2) [1, 2, 3]

- **N3-R1.** El receptor H solo captura una pieza si en ese paso se cumplen todas estas condiciones:
  - tiene la carga opuesta;
  - tiene una corriente de viento vigente en **la misma pieza**, con la misma identidad y generación;
  - la proyección de la resultante del viento sobre la dirección pieza→H es de **≥ 4 m/s²**;
  - se acerca a H a **≥ 1 m/s**;
  - cumple la distancia (≤ 0,65 m), la velocidad (≤ 6 m/s) y la pose libre.

  Las corrientes canceladas o contrarias no valen. Los dos umbrales son valores iniciales que se miden en el banco. El criterio se consulta **antes** de que la captura cancele la corriente.
- **H y bandeja [2].** La bandeja queda **enrasada con el suelo** (y=0, zona pintada de 3×3 m) y H baja a (0;1,05;35), que es la pose de captura de la pieza de 60 kg, con 5 cm de holgura sobre el suelo. Las de 25 y 10 kg quedan suspendidas por encima. Desde el carril se llega sin escalón.
- **Vía B [3; C2].** La repisa se sustituye por un **apoyo lateral** de 2,4×3 m en x 2,8..5,2, z 28,5..31,5, con la cara superior a **y=0,4** y un reborde norte de 0,25 m (hasta y=0,65), a ≈ 6,4 m de H. La caja de 60 kg empieza con el centro en y=1,4: **0,35 m por encima de H**, dentro del radio de captura de 0,65 m. La ventana vertical de captura es un centro entre y=0,4 y y=1,7. Secuencia:
  1. Gravedad 2 + clic: la pieza supera el reborde en ≈ 1,2 s.
  2. Carga − (4).
  3. Viento 5 hacia H **cerca del final de los 5 s de gravedad**.
  4. Al vencer la gravedad, la pieza baja dentro de la ventana mientras la corriente sigue vigente (3 s) y se captura.

  Hay que medir la secuencia completa (salida del apoyo, fin de la gravedad y descenso) con un operador en las dos composiciones. Si no cabe, la vía B es la primera que se recorta (§0.8).
- **VA [H2].** Sale de (-3;0,75;22) en lugar de (-5;0,75;22): desde x=-5, la línea recta hasta H cruzaba la `Pantalla_Puesto` (x -6..-2, z 30,4..31), heredada de N2. Desde x=-3 la caja pasa a ≥ 0,2 m de la pantalla y a ≥ 0,75 m del `Muro_Cobertura`, y sigue a 13,3 m de H (> 8 m).
- **N3-R2.** La apertura de G es el hito «Acceso habilitado» (§0.6), con un único escritor y con origen en la captura válida de N3-R1. El estado visual `IsOpen` no acredita el hito. G sigue abierta hasta el R completo.

### 0.2 Recuperación y orígenes (N3-M1) [10]

La patrulla de S2 va por el **pasillo este**, detrás de la bahía RE (D8, §0.10): P0 (10,75;40) → P1 (10,75;51), con inicio en (10,75;0;40). Las coordenadas son de los **centros**; el radio del agente es r = 0,45 m, así que el volumen de S2 ocupa x 10,3..11,2 y z 39,55..51,45, a 3,3 m del carril de RE (x ≤ 7). Los orígenes de Z3 dejan **≥ 2,5 m** frente a ese volumen, contando el volumen completo de cada pieza [C4]:
- P1, de 25 kg, en (-4;0,75;40,5).
- P2, de 25 kg, en (5,5;0,75;40); su cara este queda en x 6,25, a 4,05 m del volumen de S2 y a 0,25 m de la esquina de la bahía RE (x 6,5), de modo que un empuje recto al norte no choca con ella (§0.10).
- P3, de 60 kg, en (1,5;1;40,5): su esquina este (2,5) queda a 7,8 m del volumen de S2 [D2].
- P4, de 10 kg, en (-2,5;0,5;42).

Entre P4 y P3 queda un paso de 2,5 m (x -2..0,5) desde G.

Los orígenes y las rutas necesarias quedan fuera de los volúmenes de los Centinelas, también de los neutralizados, que conservan su colisión (D-025). Hay una reserva **P5 de 25 kg** en la pasarela (§0.4). Se prueba un bloqueo por cada Centinela neutralizado (E8/F6).

### 0.3 Fase 1: rejillas con persiana (N3-N1) [4, 6]

- **Sellado [6].** Una rejilla se sella cuando una pieza registrada de **≥ 25 kg** cumple a la vez, durante **1 s continuo** y con la misma identidad y generación:
  - está **apoyada** sobre la placa: hay contacto con el collider de la placa y la base de la pieza queda a ≤ 0,1 m de su cara;
  - tiene el centro dentro del volumen vertical de la placa, de 2×2 m y 2,5 m de alto;
  - su velocidad horizontal es de ≤ 0,5 m/s.

  El temporizador se **reinicia** si se pierde cualquier condición o si cambia la pieza: sustituirla no conserva el tiempo acumulado. Con 10 kg aparece el aviso «Demasiado ligera para sellar».
- **Persianas.** Se mantienen como en el §4.1: 5 s abiertas y 3 s cerradas, desfasadas medio ciclo y con cierre pendiente, de modo que nunca se cierran sobre una pieza o un jugador. El aviso pasa de 1,5 s a **2 s** antes de cada cierre, para usar la misma cronología que las demás acciones hostiles [C7]. Son la realización de la familia «levanta barreras» en F1 (§0.5).
- **Geometría montada.** Bahías de 3×3 m:
  - RO, en x -9,5..-6,5.
  - RE, en x 6,5..9,5.

  Las dos van en z 46,5..49,5 y tienen:
  - un muro de 1,2 m;
  - una abertura de 2,2 m hacia el centro (z 46,9..49,1) con la persiana;
  - una placa de 2×2 m y 2 cm.
- **Por encima del muro [4].** Esta solución vale **solo para piezas de 25 kg**: P1 y P2. La pieza de 60 kg sube ≈ 1,05 m en 5 s, y no supera el muro de 1,2 m. Para 25 kg, el máximo teórico de 2,5 m tiene que dejar tiempo para cruzar, así que hay que medirlo. Ya no se presenta como una alternativa válida para cualquier pieza.

### 0.4 Fase 2: dos impactos en la banda alta (N3-N2) [5, 7, 8]

- **Impacto válido [7].** Cuenta un **contacto nuevo** de una pieza registrada de ≥ 25 kg con el collider de la banda (y = 2,3–4 m), si se cumple todo lo siguiente:
  - el **punto de contacto** está dentro de la banda; manda el contacto, no la altura del centro;
  - la **velocidad relativa normal** de aproximación es de ≥ 3 m/s, previa a resolver el choque **en el mismo paso físico k** en que se produce el contacto (ver la frontera temporal más abajo);
  - es el primero de su **encuentro de contacto** (pieza, núcleo) mientras no haya separación: los contactos persistentes y los demás colliders de ese mismo encuentro no cuentan.

  **Frontera temporal [C1]:** la muestra se **produce en el paso físico k**, en el callback de contacto de ese paso. Su velocidad normal es la velocidad relativa que entrega el motor con ese contacto (`Collision.relativeVelocity` proyectada sobre la normal), previa a resolver ese mismo choque. No se reconstruye a partir del estado del paso anterior. La muestra se guarda con su contacto, época, generación, fase y paso, y se consume en la etapa NEXUS del paso k+1. Se descartan las anteriores a F2. Offline y Fusion usan la misma frontera. El aturdimiento de 3 s queda **solo como presentación y ritmo**; no deduplica. Pruebas mínimas: contacto mantenido más de 3 s, separación y nuevo impacto, roce tangencial, varios colliders y transición F1→F2.
- **Pasarela [5; C3].** Tablero de 3×3 m en x -7..-4, z 50..53, con la cara superior a y=2,0. La rampa fija mide 1,5 m de ancho (x -5,5..-4), va de z 44,5 a z 50 y tiene una pendiente de 20°. La **reserva P5 de 25 kg** empieza en (-4,9;2,75;52) (x -5,65..-4,15, z 51,25..52,75), así que no hay que subir piezas. Historial: (-5,25;2,75;51) en el diseño original; z 52 por D4; x -4,9 por F5-3.f (2026-11-24, aprobado por el usuario, postura BP de Codex a favor). Con x -5,25 el hueco del operador era de 1,0 m, y el avatar de red (radio 0,5) no cabía.
  - **Corredor de lanzamiento:** lanzamiento en diagonal hacia (0;50), con rumbo ≈ 112°: gravedad y, cuando la base de P5 llega a ≈ 2,6 m, viento. Al este de P5 no hay collider hasta x=-4. `Barandilla_Este_Norte` (x -4..-3,9, z 52,8..53,1) queda fuera del volumen barrido, porque la trayectoria se aleja hacia z menor. Comprobado en Play 1P el 2026-11-24: 2 impactos de 2, con Retroceso entre ambos.
  - **Espacio del operador:** x -7..-5,65 (1,35 m) al oeste de P5. El operador se coloca en ≈ (-6,25; 52,4).
  - **Retorno:** el origen de P5 queda libre, y si P5 cae vuelve a él.

  La pieza de 60 kg no se usa desde la pasarela. La salida pasa a x=-8, al norte de la pasarela: la raíz `Salida` está en (-8;0;54,5) y el volumen de victoria está centrado en (-8;1,5;54,8), con el nicho en x -10..-6 y z ≥ 53,5. Las barandillas van por fuera del tablero (x -7,1..-7, z 53..53,1 y x -4..-3,9), de modo que no invaden el corredor ni el espacio del operador.
- **Orden del paso [8; C1].** Comandos → gravedad y recuperación → cancelaciones y vencimientos → viento → magnetismo y captura (N3-R1 antes de cancelar) → **acciones hostiles de NEXUS** (§0.5) → consumo de las muestras de rejillas e impactos producidas en el paso **k-1** → fases e hitos → publicar → **integración física del paso k**, que produce las muestras nuevas en los callbacks de contacto. Es igual en Offline y en Fusion, con reglas compartidas. El R completo tiene prioridad sobre un sub-hito en el mismo tick.

### 0.5 Acciones hostiles: cuatro familias (N3-N3, sustituye al pulso) [13]

**Cronología única [C7]:** cada acción tiene un **aviso de 2 s** (icono, rótulo y franja marcada; no depende solo del color ni del audio), después la ejecución y después el reposo. Un R completo durante el aviso lo cancela. Nunca afectan a los jugadores, las cargas, las corrientes ni los hitos, y nunca cierran el acceso ganado. Las decide un secuenciador puro compartido (aviso → ejecución → reposo), y las aplica la autoridad (Offline o el host) a través del conductor existente, sin otro `FixedUpdate`.

| Familia | Realización mínima | Protección |
|---|---|---|
| Altera la gravedad | En **F1**, cada 15 s, NEXUS eleva 3 s el **contrapeso K** y lo deja caer en su franja. K es una caja de 1,2 m y 40 kg, con la pose de reposo en (-1,8;0,6;44,5). Su raíl va en x -2,6..2,6, z 44,2..44,8 [C5]. **Volumen barrido** completo: x -2,4..2,4, z 43,9..45,1, y 0..2,2 (ascenso de ≤ 1 m) | Franja marcada fuera de las bahías, la pasarela y las rutas de las piezas. K no es una pieza: no lo afecta ninguna habilidad, no sella, no impacta y no cuenta para ningún hito. No hay daño por contacto (D-016) |
| Desplaza objetos | En **F2**, cada 15 s, empuja K a lo largo de su raíl entre x -1,8 y x 1,8 (≤ 2 m/s), lo que cambia la cobertura frente a S2 | Si hay un jugador o una pieza dentro del volumen barrido, **K no se mueve** y la acción se salta ese ciclo. Pasos alternativos: x -12..-2,4 y x 2,4..12, los dos de ≥ 2,5 m. Distancias de K a los orígenes: P1 a 2,6 m, P3 a 2,4 m y P4 a 1,4 m |
| Levanta barreras | Las **persianas** de F1 (§0.3) y, en la transición F1→F2, una **pantalla interior** de 0,3×2,5×2,5 m en x 2,85..3,15, z 53,5..56, que sube desde el suelo en 1 s y corta el pasillo norte del núcleo [C6] | La pantalla no intercepta ninguna ruta necesaria: la solución principal de F2 se hace desde el sur y el oeste, también sin pasarela. Si su volumen está ocupado, espera **como mucho 2 s** y después se queda abajo («cancelada»). **Durante la subida** se comprueba en cada paso el volumen que falta por barrer. Si entra un jugador o una pieza, la pantalla se detiene en el acto, sin empujar, vuelve abajo y queda «cancelada» [D3]. **Nunca retiene la fase ni el desenlace.** Estados replicados: abajo, aviso, subiendo, arriba, cancelada. El R completo la baja |
| Activa defensas | Cuando la autoridad registra el **primer cruce de G**, empieza un aviso de 2 s y después NEXUS **activa a S2**, que hasta entonces está inactivo en su inicio (10,75;0;40). Solo lo hace una vez [C7] | Con una señal visible. Si S2 ya está neutralizado, la activación no hace nada (D-018). Un R completo durante el aviso lo cancela. Sin oleadas ni resurrección |

Eliminar una familia entera requiere la aprobación del usuario. Se pueden recortar las repeticiones (§0.8). El R completo devuelve K a su raíl, baja la pantalla y vuelve a dejar inactivo a S2.

### 0.6 Objetivos: colección de A8 con tres hitos (N3-O1) [9]

Se implementa la **colección de 1–8 hitos aprobada en A8** (P-020), y N1 y N2 conservan su configuración actual de dos ranuras. Los tres hitos de N3 son:
1. **Acceso habilitado**: viene de la captura válida de N3-R1.
2. **Refrigeración sellada**: se completa con las dos rejillas selladas y depende del anterior.
3. **NEXUS detenido**: se completa con los dos impactos válidos y depende del anterior.

Son permanentes durante la misión y solo el R completo los borra. Los contadores (0/2 rejillas, 0/2 impactos) son estado de NEXUS. No hay estabilizadores con E ni hay que neutralizar Centinelas.

### 0.7 Victoria por la salida (N3-V1) [16]

El hito «NEXUS detenido» abre la salida, y gana el **primer jugador activo** que entra en ella (D-017). Si F2 se completa con los dos jugadores derribados, el hito se conserva y la salida espera a que uno de ellos esté activo; no hay victoria inmediata. Se aplican A1/A2/A9 sin cambios. Casos que hay que probar:
- impacto final con los dos jugadores derribados;
- un jugador ya dentro del volumen de la salida cuando se abre: cuenta en el primer tick en que es válido;
- R completo en el tick exacto en que vence el aviso de victoria: gana el R, como en el orden de D-028.

### 0.8 N3-MIN y orden de recorte (postura de Claude) [17]

Orden de recorte si falla el control del 27-nov (o si el calendario no da) (D-039, p. 9):
1. Decoración, Blender y música.
2. Ensayo de Z1 y reserva VC.
3. Guardián, Anulador y Recolector, con la aprobación del usuario (N3-E3).
4. **Vías alternativas:** vía B, la solución por encima del muro y la pasarela con P5. Cada fase se queda con una solución principal demostrada y la cooperación como ayuda.
5. Repeticiones: segunda rejilla (con su persiana), segundo impacto y repetición de las acciones hostiles. Cada familia queda en **una sola ejecución**, y la pantalla de transición se recorta antes que la persiana que queda.
6. Mecanismos: nada más sin aprobación [C8]. La **última barrera** (la persiana de la rejilla que se mantiene) solo se puede recortar con la aprobación del usuario, porque eliminaría la familia «levanta barreras».

**N3-MIN** se queda en el paso 4 o el 5: C3 solo por la vía A, F1 con una rejilla con persiana y F2 con un impacto, las cuatro familias una vez, S1 y S2, la colección con tres hitos, G enclavada, CP2, la salida y todas las pruebas. **Nunca se recortan** las dos fases, el desenlace, C3 con viento, la recuperación, las pruebas ni 1P/2P.

Coste estimado de Codex (B, punto 17): versión completa corregida con colección, 6,5–9 jornadas de Codex y 5,5–7,5 de Claude; mínimo, 4–5,5 y 4,5–6. **Riesgo alto** frente a la congelación del 3-dic. Mitigaciones:
- Claude ya adelantó la geometría base en `Assets/00_Scenes/Campana/N3_AccesoNucleo.unity`, copia de N2 con GUID propio: bandeja enrasada, H en y=1,05, apoyo de la vía B, núcleo con sus tres tramos, escudo, bahías, persianas y pantalla (inactivas), pasarela, K, salida, borde del foso NE y patrulla de S2. Todavía faltan: recolocar las piezas en el catálogo de `NetWorldLayout`, el NavMesh propio y el cableado de la misión.
- Codex empieza por la colección (P-020) y N3-R1/R2.
- Si el primer recorrido completo no está el 1-dic, se aplica N3-MIN.

### 0.9 Ajustes menores [11, 12, 13, 14, 15, 16]

- **[11]** El estado de NEXUS y las muestras de contacto se asocian a la **época autoritativa de reinicio** que ya existe. El R completo vacía las muestras pendientes, y los temporizadores se inicializan al entrar en cada fase. Los proxies reconstruyen la presentación vigente sin reproducir acciones, contactos ni sonidos históricos.
- **[12]** En Z1 se enseña que el viento tiene **dirección fija, duración y combinación**. No se promete que la pieza pesada avance menos: V-R4 aplica 8 m/s² por corriente sea cual sea la masa. La lentitud por masa se enseña con la gravedad.
- **[13]** N3-E3 queda así:
  - Si falla el control del 27-nov, se propone recortar a los tres enemigos nuevos (con la aprobación del usuario).
  - Si el control pasa, D-039 mantiene a los tres. Se presupuestan los tres o se plantea otra decisión de alcance. El Guardián no se retira de forma automática.
- **[14]** F4 se divide en instantáneas alcanzables:
  - F1 a medias con una persiana en cierre pendiente.
  - La transición F1→F2, incluida la pantalla.
  - F2 con el núcleo aturdido y K en desplazamiento.

  F5 comprueba que la corriente del cliente vence en el tick final **original**, y no 3 s después de la desconexión. El caso E7 del pulso se sustituye por **E7 acciones hostiles**: cada familia con aviso, ejecución y reposo; K sin efecto en los hitos; pantalla con el destino ocupado; S2 activado una sola vez.
- **[15]** E11 pasa a ser la **regresión completa de D-045 en N3**: cupo compartido junto a la pieza capturada, sin prolongación, inmunidad de 2 s, liberación por retirada, empuje o gravedad, neutralización que libera la plaza, exclusión del receptor y estado vigente al entrar tarde. Se hace en las dos composiciones.
- **[16]** E1 y E2 se ejecutan con **cada rol** como operador (Offline, Host y Cliente), con los checkpoints ocupados y la persistencia individual. También se añade una aceptación humana en 1P, además de F9 en dos laptops.

Fecha de la propuesta original: 2026-11-22.
Redacta: **Claude**, sin Codex. Codex no tiene cuota hasta el 25-nov a las 20:48 y el usuario pidió avanzar sin él. Codex dará su postura por separado (D-015, modo 4) antes de cualquier implementación.
Base: rama `claude/zealous-curran-0eeaa9`, rebasada sobre `claude/F5-N1` `3104d71`, donde están D-045, CHECKLIST_F5 y los diseños más recientes. Es solo un documento: no toca C#, escenas ni el Editor.
Fuentes: CLAUDE.md, AGENTS.md, GDD v1.0 (§§2.1, 4.4–4.6, 6, 7, 8.1 y 9; texto extraído localmente), GDD_v1.1_CAMBIOS, MVP.md, DECISIONES (D-035, D-036, D-039, D-041, D-044 con A1–A9 y V-R1..V-R5, D-045), CHECKLIST_F5 (F5-05, F5-08 y F5-3.a–g), CAMPANA_F5, F5-N1_DISENO, F5-N2_DISENO, F5-02_VIENTO_PROPUESTA, P-023_P-020_POSTURAS, F5-2d_POSTURAS y TEMATICA_NIVELES_POSTURAS (esta última sin aprobar). Para el estado del código se consultaron solo nombres y campos: `MissionDirector`, `MissionSnapshot`, `MagnetismSceneConfig`, `MagnetismMechanism`, `WindData`, `Checkpoint` y `SentinelImpactRules`.

**Convención.** Cada regla nueva lleva un identificador `N3-…` y aparece en la tabla del §9 con la marca «pendiente de postura de Codex y de aprobación del usuario». El resto del texto la cita por ese identificador. Todo lo que no lleva identificador procede de una decisión ya aprobada, que se cita.

### 0.10 Correcciones tras el recorrido 1P (2026-11-24, aprobadas por el usuario)

Recorrido en `QA_Salida/F5-3c/recorrido_1P_parcial.md`. Postura de Codex: encargos BI y BJ. Solo hay cambios de escena y datos; no hay reglas nuevas.

- **CP2** (`Checkpoint_Z3`, ID 3): las poses están en (-11;1;40,5), (-9,5;1;40,5) y (-8;1;40,5), sobre `Refugio_CP1`. El volumen está en G (0;1,5;39,6), de 3,2×3×2,4.
- **D2. Abertura de RO al sur.** La bahía RO gira 90° alrededor de (-8;0;48), con su persiana y su barrido. La abertura queda en x -9,1..-6,9, z 46,5..46,7, con la persiana en (-8;0,6;46,6). La rampa ya no tapa la entrada; la pieza llega desde el sur (z 42..46,5).
- **D3. Placas casi enrasadas.** La cara superior queda a y=0,002, y la de los carriles también. Así desaparece el escalón de 2 cm. **Pendiente de validar en juego** (BK): la placa queda 2 mm sobre el suelo continuo y el sello necesita callbacks de contacto de la placa; con `contactOffset` 0,01 no se puede dar por hecho el apoyo exclusivo sobre ella. Se prueban aproximaciones lentas y el sellado continuo de las dos placas; si falla, se recorta el suelo bajo la placa. **Validado en juego el 2026-11-24:** RE se selló 5 veces y RO 3, con entradas lentas (≈1 m/s) y rápidas (≈5 m/s); no hace falta recortar.
- **D4. Acceso al tablero.** P5 pasa a (-5,25;2,75;52), con 1,25 m libres al final de la rampa. `Barandilla_Este_Norte` se acorta a z 52,8..53,1 para que el lanzamiento en diagonal hacia (0;50) quede libre.
- **D5. Solución (b) de F2.** Es gravedad y luego viento, con el rozamiento normal del tablero (§4.2).
- **D6. Piezas en F2.** No se añaden cajas. Las 10 piezas son magnéticas: tras sellar en F1, Retroceso devuelve P1, P2, P3 y P5 a sus orígenes, y los sellos, G y el progreso se conservan. P4 (10 kg) no cuenta como impacto.
- **D7. Foso NE real.** Hueco en x 5..11, z 52..55, con fondo a y -9..-8, paredes y bordes naranjas al sur y al oeste. `Zona_Caida_NE` (6×5×3 en (8;-5;53,5)) está en las zonas de neutralización de S2 y de `NetWorldLayout`. El NavMesh se rehace.
- **Rozamiento local (sustituye al μ 0,12 en los seis suelos).** Los suelos vuelven al material por defecto. Solo los carriles visibles de `Carriles_Deslizantes` (color cian, material `Suelo_N3_Deslizante`, μ 0,12, Minimum) y las dos placas son deslizantes:
  - ensayo de Z1 (x -11..11, z 7,5..10,5);
  - VA→H (2,4 m de ancho, de ≈(-3,25;20,90) a ≈(0,09;35,42));
  - RO: origen de P1, carril oeste en z 42,6..44,4 y entrada en x -9,1..-6,9;
  - RE: x 4,2..7, z 39,2..49,1;
  - las placas de RE y RO (`Placa_Rejilla`): también usan `Suelo_N3_Deslizante` (fricción estática y dinámica 0,12; Minimum); la pieza llega al fondo y sella con margen. Con el material por defecto se inclinaba en el borde y quedaba con el centro en x 7,0 (recorrido 1P, Codex BN).
- **D8. Patrulla de S2 fuera del carril de RE** (postura de Codex BL: A). La patrulla anterior (x 4,05..5,95, z 43,55..51,45) cubría el carril obligatorio de RE, contra §0.2. Pasa al pasillo este (§0.2): dos puntos, (10,75;40) y (10,75;51). S2 sigue detectando el carril (≈ 5 m) y puede perseguir; su extremo norte queda a 0,55 m (desde su volumen) del foso NE. Pruebas: patrulla y retorno sin atasco, tres sellados de RE seguidos con S2 activo, caída al foso NE con habilidades y bloqueo con S2 neutralizado. En Fusion, la plantilla de `Centinela_Z3` toma la pose y la patrulla de la escena.
- **P2 a x 5,5** (antes 6). Desde x 6, P2 ocupa hasta x 6,75 y, empujada al norte, choca con la esquina sur de la bahía RE (x 6,5..6,7, z 46,5) y se para. Con x 5,5 pasa con 0,25 m de holgura y gana 0,5 m de carrerilla para el viento hacia la placa.

  La rampa, el tablero, el refugio y la franja de K conservan el rozamiento normal. N1 y N2 no cambian. Motivo: con el material por defecto, PhysX frena unos 25 m/s², y el viento (8 m/s²) no mueve una pieza apoyada.

## 1. Base y relación con N1/N2

**Objetivo narrativo.** Atravesar la ventilación del complejo, abrir el acceso a la cámara del núcleo y neutralizar a NEXUS con el entorno, sin daño directo (GDD §3 y §8.1; v1.1 §8.1). Es el desenlace de la campaña, sin N4 (D-044, A9). Recorrido: admisión de ventilación → sala de turbinas → cámara del núcleo. Duración de referencia: 10–14 min, por medir.

**Física principal.** El viento sobre objetos. Empuje, gravedad y magnetismo (ambos signos) siguen disponibles, porque una física principal por nivel no retira las anteriores (CAMPANA_F5). El viento solo se habilita en N3 y en su banco (V-R2). Hay un encuentro combinado obligatorio (C3, §3) y NEXUS con dos fases ambientales (§4) (D-039, p. 3).

**Escena.** `Assets/00_Scenes/Campana/N3_AccesoNucleo.unity`, copiada de `N2_CampoMagnetico`, con GUID y NavMesh propios. Se reutiliza la huella de 24×56 m y las salas z=0–18, 18–38 y 38–56. No se modifican N1, N2, el laboratorio ni los bancos. En Z3 el techo sube a 8 m para la presencia visual del núcleo; la jugabilidad sigue por debajo de y=6.

**Identidad.** Blanco frío y cian, con rojo de alerta en las fases de NEXUS. Rejillas y turbinas decorativas muestran hacia dónde va el aire, pero no empujan nada (la propuesta de temática no está aprobada; solo se usa como guía). La decoración no lleva componentes de habilidad. La narrativa va en el aviso inicial, los rótulos y la pantalla final, sin terminales obligatorias.

| Elemento | Módulo existente reutilizado | Uso en N3 / diferencia |
|---|---|---|
| Geometría, CP0/CP1, pasos | N2: suelos y paredes de Z1–Z3, `Refugio_CP1`, techo continuo y pasos de ≥ 2,5 m | Se recolocan las primitivas sin escalar las raíces de simulación; se añaden CP2 y la cámara del núcleo |
| Dos Centinelas | N2: `Centinela` y `Centinela_Z3`, con plantillas e identidad por instancia (D-042) | S1 en Z2 y S2 en Z3, con las reglas del MVP (N3-E1) |
| Cajas | Variante de red de viento (`Caja_Red_Viento_Sandbox`: `WindBody` y `NetWindBody`) más el prefab magnético de N2 | Todas las piezas de N3 llevan `WindBody` y `MagnetismBody` (N3-M1); masas de 10, 25 y 60 kg, todas ≤ 80 kg |
| Viento | `WindData`/`WindRules`/`WindSimulation`/`WindSceneConfig`, `OfflineWindComposition`, prefab `NetWindWorld`, `WindHudView` | Nuevo `Wind_N3.asset` con los valores de V-R4 tal como están, sin balance propio |
| Magnetismo y mecanismo | `MagnetismSceneConfig` (un anclaje y un mecanismo), `Compuerta_MAG` + `MagnetismMechanism`, `NavMeshObstacle` en el panel (lección de N2) | Nuevo `Magnetism_N3.asset` con N2-R1 apagada y el criterio N3-R1 encendido; compuerta G enclavada (N3-R2) |
| Recuperación | `BodyRecovery`, Backspace magnético, `RecoveryPending`, `MagnetismPoseSafety` | Sin tecla nueva; Backspace también recupera las piezas de NEXUS (N3-M1) |
| Misión y salida | `MissionDirector`, `ExitGate`, `Checkpoint`, campaña F5-08.a (`CampaignData`, `CampaignFlow`) | Dos hitos ambientales (N3-O1) en lugar de los estabilizadores con E; salida de evacuación (N3-V1) |
| Nuevo (NEXUS) | Ninguno; se sigue el patrón `Rules`/`Data`/adaptador Offline/`Net…World` | Núcleo, escudo, dos rejillas con persiana, banda de impacto, pulso de anulación y presentación (§4, §6) |

## 2. Plano de montaje

Medidas en metros `(x;y;z)`, con +z hacia el norte. Suelo en y=0; las cajas se miden por el centro y los jugadores por los pies. Los lados de las cajas son 1 m (10 kg), 1,5 m (25 kg) y 2 m (60 kg), como en N1 y N2. Paredes exteriores en x=±12, z=0 y z=56, con techo sólido. Áreas de operación de ≥ 4×4 m. Hay que comprobar las dos cápsulas heredadas (D-041).

```text
                              N / +z
  +--- SALIDA (-8;54)  ·  FOSO NE x5..11 z52..55 ----+
  | Z3 cámara: RO(-8;48) [NÚCLEO (0;50)] RE(8;48)     |
  |    pasarela y=2 (-6..-4; 49..52)  S2 este         |
  |    CP2 (-8;41) · P1 P2 P3 P4 · escudo F1          |
  +============ G z38 enclavada / SIN RODEO =========+
  | Z2 turbinas: H+ (0;1,2;35) bandeja · puesto (-4;31)|
  |   VA 25 kg carril bajo   VB 60 kg repisa este    |
  |   CP1 (-9;24) · S1 este · foso Z2 x8..10 z28..32  |
  +----------- conexiones abiertas z18 -------------+
  | Z1 admisión: W1 10 kg · W2 25 kg · canal pintado |
  |   repisa baja 0,6 m (ensayo)  CP0 / Inicio A B C |
  +-------------------------------------------------+
```

| Zona / pieza | Montaje de referencia | Función / condición |
|---|---|---|
| **Z1, admisión** (z0–18) | Diáfana, sin amenaza; canal de ensayo solo pintado | Se enseña el viento (5 + clic): dirección horizontal fija, 3 s, recarga 4 s; salida a Z2 siempre libre; sin hito |
| CP0, inicial (ID 1) | Poses (-2;0;3), (2;0;3) y (0;0;5) | Aparición y entrada tardía (D-029); pantalla opaca hacia Z2 |
| W1 10 kg / W2 25 kg | (-3;0,5;9) / (3;0,75;9) | Se compara la misma corriente sobre dos masas. Repisa baja fija de 0,6 m en (6;0;13): gravedad y viento la superan (ensayo opcional, sin recompensa) |
| **Z2, turbinas** (z18–38) | Como N2, con suelo principal continuo | Encuentro combinado C3 (§3); todo el ensayo queda a > 8 m de H |
| CP1 (ID 2) | Poses (-9;0;24), (-7;0;24) y (-8;0;26), detrás de dos pantallas | Refugio sin NavMesh enemigo; fuera de las trayectorias de las cajas |
| S1 | Inicio (3;0;24); patrulla (1;0;22)→(5;0;22)→(5;0;28)→(1;0;28) | Se puede evadir con coberturas; se neutraliza con impacto o con el foso de Z2; no es obligatorio neutralizarlo |
| VA 25 kg, carril bajo | (-5;0,75;22), a ≈ 14 m de H | Vía A de C3 |
| VB 60 kg, repisa | Repisa fija de 2,4×3 m con cara superior a y=1,0 y reborde de 0,5 m al norte; caja en (6;2,0;24), a ≈ 12,5 m de H | Vía B de C3: la gravedad la hace superar el reborde. Rampa de servicio fija; nunca una plataforma móvil |
| VC 10 kg, reserva | (-2;0,5;27) | Pieza alternativa (ninguna caja es única) |
| H+, anclaje único | (0;1,2;35), sobre una bandeja fija con cara superior a y=0,4 y ≥ 3 m de fondo | Receptor de C3 con N3-R1; hueco libre para una caja de 2 m y su rotación; la bandeja sostiene cualquier pieza que se suelte |
| Puesto seguro | Plataforma firme de 4×4 m en (-4;0;31), con pantalla hacia el sur | VA, VB y H a < 10 m de alcance de disparo desde algún punto del recorrido; se pueden cambiar las teclas 3/4/5 sin exponerse a S1 |
| Foso de Z2 | x8–10, z28–32, como en N2 | Peligro optativo; borde naranja; paso firme al oeste de ≥ 3 m |
| **G, compuerta** | Paso centrado en x=0, z=38, de ≥ 3 m de ancho; tabique de lado a lado y techo fijo | Se abre con la captura válida de C3 y queda enclavada (N3-R2); `NavMeshObstacle` en el panel; sin rodeo |
| **Z3, cámara del núcleo** (z38–56) | Techo visual a 8 m | NEXUS (§4) |
| CP2 (ID 3) | Poses (-9;0;41), (-7;0;41) y (-8;0;43), detrás de una pantalla opaca; se activa al cruzar G | Retorno tras un derribo en NEXUS sin repetir C3 (N3-CP1); queda fuera de la patrulla de S2 |
| P1 / P2 de 25 kg | (-4;0,75;43) / (4;0,75;43) | Para las rejillas y los impactos |
| P3 de 60 kg | (0;1;45) | Rejilla o impacto; más lenta de elevar (≈ 0,21 m/s) |
| P4 de 10 kg | (-1;0,5;42) | Demasiado ligera para sellar o sobrecargar (se rechaza con aviso); sirve contra S2 |
| RO / RE, rejillas | Bahías de 3×3 m en (-8;0;48) y (8;0;48), con muro bajo de 1,2 m y una abertura de 2,2 m hacia el centro con persiana | Fase 1 (§4.1); se puede sellar desde el suelo, por la abertura, o elevando la pieza por encima del muro |
| Núcleo NEXUS | Columna de Ø 2,4 m y 5 m de alto en (0;0;50); blindaje hasta y=2,3 y banda vulnerable entre 2,3 y 4 m | No es afectable por ninguna habilidad. Durante F1 lo rodea un escudo sólido de radio 3,5 m que bloquea piezas y jugadores |
| Pasarela de servicio | Cara superior a y=2,0, en x -6..-4, z 49..52, a 2,5 m del núcleo; rampa fija desde el sur | Vía de F2 sin gravedad: lanzar una pieza desde la altura. Barandilla baja en tres lados; el lado del núcleo queda abierto para las piezas y cerrado a la altura del jugador |
| S2 | Inicio (4;0;45); patrulla (2;0;44)→(6;0;44)→(6;0;47)→(2;0;47) | Presión durante NEXUS; se neutraliza con impacto o con el foso NE; el NavMesh excluye las bahías, el escudo y la pasarela |
| Foso NE | x5–11, z52–55, borde naranja, fondo por debajo del límite de recuperación | Peligro para jugadores, piezas y S2; nada necesario cae dentro sin poder recuperarse (`BodyRecovery`) |
| Salida de evacuación | `ExitGate` en (-8;1;54), volumen de ~4×2×2 | Se abre al completar F2 (N3-V1); sin paso lateral |

Volumen común propuesto: x=-12..12, z=0..56, y=-3..9. Volumen, caída, catálogo y poses deben coincidir en Offline y en `NetWorldLayout`. NavMesh propio. Antes de tocar datos comunes se ajustan alturas y apoyos: la gravedad dura 5 s con un ascenso máximo de 0,5 m/s a 25 kg y de ≈ 0,21 m/s a 60 kg (F5-N2_DISENO §2).

## 3. Viento y encuentro combinado C3

### 3.1 Papel del viento (reglas aprobadas, sin cambios)

Corriente sobre **un objeto**: tecla 5 + clic izquierdo, alcance de 10 m, dirección horizontal fija al disparar y solo piezas opt-in de ≤ 80 kg. No afecta a jugadores ni a Centinelas (V-R1..V-R3). Cada corriente da **8 m/s²** durante **3 s**, con **recarga de 4 s** y velocidad horizontal de **≤ 6 m/s**. Hay 1 corriente por jugador y 2 por equipo, con una suma de **≤ 16 m/s²** sobre la misma pieza (V-R4 revisada). La captura y el retorno cancelan la corriente; el derribo y el R corto no la cancelan. Si un jugador se desconecta, su corriente sigue hasta vencer. El R completo limpia corrientes y recargas (V-R5).

En N3 hacen falta además dos exclusiones, que se configuran como datos: **el núcleo, el escudo y las persianas no son afectables**, igual que ya ocurre con el decorado, los anclajes y los paneles (V-R3). En N3 el viento hace tres cosas: transportar piezas fuera del radio magnético (C3), meterlas en las rejillas a tiempo (F1) y darles velocidad horizontal para el impacto (F2). Nunca apunta al núcleo como blanco.

### 3.2 C3 obligatorio: alimentar la turbina con una pieza cargada y en corriente

**Limitación (igual que en N2).** El receptor de magnetismo captura cualquier pieza con la carga opuesta, aunque no tenga viento. Por eso la combinación se garantiza con **N3-R1**: el receptor de N3 solo inicia la captura si **la misma pieza** tiene la carga opuesta y una **corriente de viento vigente en ese paso**, además de cumplir la distancia (≤ 0,65 m), la velocidad (≤ 6 m/s) y la pose libre. El criterio se consulta antes de que la captura cancele la corriente: la vigencia incluye el paso de aceptación y excluye el de fin (F5-02 §3). Es una opción del `MagnetismSceneConfig` análoga a `_captureRequiresAlteredGravity`, apagada en N2 y en los bancos. Sin viento, el receptor avisa «Impulsa la pieza con Viento». Ninguna regla cuenta qué teclas se han usado.

Las piezas empiezan a más de 8 m de H, fuera del radio magnético, así que el viento también sirve para acercarlas. Si una corriente se agota antes de llegar, la atracción puede acercar la pieza sin capturarla. Si la pieza sigue aproximándose, otra corriente tras la recarga puede completar la captura, siempre que cumpla N3-R1. Si queda posada junto al anclaje sin aproximación suficiente, Retroceso con magnetismo devuelve las piezas magnéticas a sus orígenes y vacía las cargas; después se repite la secuencia. Se conservan los hitos y G sigue abierta si ya se abrió (corrección del 2026-11-24, §0.10).

| Obstáculo | Solución 1P principal | Otra solución 1P / cooperación opcional |
|---|---|---|
| Aprender el viento en Z1 | 5 + clic sobre W1 y luego sobre W2: misma corriente, recorridos distintos por el rozamiento | Gravedad sobre W2 y luego viento: supera la repisa baja. Sin recompensa ni bloqueo |
| **C3, vía A (suelo)** | 4 + clic: carga − en VA. Después, desde detrás de VA y alineado con H, 5 + clic sobre VA (la dirección es la del apuntado): la pieza recorre el carril, entra en el radio y se captura mientras dura la corriente | Si se queda corta y sigue acercándose: otra corriente tras la recarga. Si queda posada junto a H: Retroceso y repetir. También vale empujar (1) para acercarla y terminar con viento |
| **C3, vía B (repisa)** | 2 + clic: gravedad en VB para superar el reborde. Carga − y viento hacia H, dentro de los 5 s de gravedad | Usa las cuatro habilidades en secuencia, por un solo operador. Si la gravedad vence, se repite; VB cae a la rampa o al suelo, que son firmes |
| C3 en 2P | Uno carga y el otro lanza el viento; con dos corrientes sobre VB la suma es ≤ 16 m/s² | Los papeles se intercambian y no hace falta sincronía exacta. VC es una reserva para cualquiera de las dos vías |
| Centinela S1 | Evasión con coberturas y puesto seguro | Lanzar VC o VA contra S1, o llevarlo al foso de Z2; adherirlo si se aprueba N3-E2 |

Las dos vías son **diseño por validar**, no resultados observados. Hay que medir en el banco (`Sandbox_Viento`, caso W4 ampliado) el recorrido real de 25 y 60 kg con rozamiento y el margen humano de cambio 2→4→5 dentro de los 5 s de gravedad. Si falta margen, se acercan la repisa o H; no se cambian los datos de V-R4.

**Tras abrir G.** La compuerta queda enclavada (N3-R2): si después se retira la carga, se cambia el signo, se pulsa Backspace o se suelta la pieza, G no se cierra. Solo el R completo la cierra. Así no puede quedar encerrado nadie al norte o al sur, CP2 es seguro (N3-CP1) y la entrada tardía en CP0 puede llegar a Z3. La pieza capturada sigue ocupando una plaza de su signo hasta que se retira (D-036, p. 5), y el HUD lo indica.

### 3.3 Recuperación sin bloqueos en C3

- **Pieza fuera del volumen:** `BodyRecovery` la devuelve a su origen; el retorno cancela su corriente (V-R5).
- **Atasco interior o cupo malgastado:** Backspace con magnetismo restaura todas las piezas magnéticas de N3 a sus orígenes y vacía las cargas. Con G enclavada no cierra la compuerta (N3-R2). No borra hitos, checkpoints ni neutralizados.
- **Origen ocupado:** queda en `RecoveryPending` con aviso, y se desbloquea al dejarlo libre. Los orígenes están separados de las poses de checkpoint, del receptor, de las patrullas y del panel.
- **R corto:** devuelve solo al jugador. **R completo:** es el último recurso y reinicia N3 (A2/A7).

## 4. NEXUS: dos fases ambientales y desenlace

El núcleo nunca recibe daño directo: ninguna habilidad lo acepta como objetivo, y un jugador que choca con él no tiene efecto. NEXUS se neutraliza **solo con piezas del entorno** que sellan sus rejillas o golpean su banda vulnerable, con un criterio de masa y velocidad análogo a `SentinelImpactRules` (N3-N2). Cada logro es un **sub-hito** que valida el host. Es permanente y solo el R completo lo borra (D-044, A7). Las acciones hostiles de NEXUS se anuncian por adelantado, son temporales y nunca deshacen un sub-hito, una carga ni una corriente (GDD §4.6). Todo cabe en 1P de forma secuencial, y en 2P cooperar facilita sin ser necesario (GDD §5.1).

### 4.1 Fase 1 «Sellar la refrigeración» — NEXUS levanta barreras (N3-N1)

- **Estado inicial:** el escudo rodea el núcleo; los impactos no cuentan. Rótulo: «Fase 1: sella las rejillas de refrigeración (0/2)».
- **Sub-hito de rejilla:** una pieza registrada de **≥ 25 kg** con el centro dentro de la placa de 2×2 m, a una velocidad horizontal de **≤ 0,5 m/s** durante **1 s** continuo. Con 10 kg se rechaza con el aviso «Demasiado ligera para sellar». La rejilla sellada se apaga; si después se saca la pieza, sigue sellada (A7).
- **Persianas:** cada abertura tiene una persiana que se abre 5 s y se cierra 3 s. Avisa 1,5 s antes de cerrar con luz roja, y las dos persianas van desfasadas medio ciclo. **Nunca se cierra sobre una pieza ni sobre un jugador**: si detecta algo en su barrido, queda en cierre pendiente, con el mismo patrón que `GateClosePending`. Al sellarse la rejilla, su persiana se queda abierta y quieta.
- **Soluciones:** (a) por el suelo, a tiempo, con viento (la corriente dura 3 s y la ventana 5) o con empuje; (b) elevando la pieza con gravedad por encima del muro de 1,2 m (una caja de 25 kg sube 2,5 m en 5 s) y llevándola con viento o empuje, sin depender de la persiana; (c) en 2P, uno prepara la pieza y el otro la impulsa cuando se abre la ventana.
- **Fin de F1:** con las dos rejillas selladas, aviso de 2 s y el escudo cae. Si el escudo tuviera una pieza dentro, desaparece sin empujarla.

### 4.2 Fase 2 «Sobrecargar el núcleo» — NEXUS altera la gravedad (N3-N2, N3-N3)

- **Sub-hito de impacto:** una pieza registrada de **≥ 25 kg** golpea la **banda vulnerable** del núcleo (y = 2,3–4 m) con una velocidad normal relativa de **≥ 3 m/s**. Cada **encuentro de contacto** (pieza, núcleo) cuenta como mucho una vez hasta que haya separación (§0.4); el aturdimiento de 3 s es solo presentación y ritmo, no deduplica. Un impacto en el blindaje inferior no cuenta y avisa «Blindaje: golpea la banda superior». Rótulo: «Fase 2: sobrecarga el núcleo (0/2)». Los valores son iniciales y se miden en el banco.
- **Soluciones:** (a) gravedad sobre la pieza; cuando supera los 2,3 m, viento o empuje horizontal hacia el núcleo; (b) desde la pasarela a y=2: gravedad sobre P5 y, cuando su base llega a ≈ 2,6 m, viento hacia el centro del núcleo antes de que venza la gravedad (corrección del 2026-11-24, §0.10); (c) en 2P, uno eleva y el otro impulsa. Las piezas que rebotan caen al suelo firme o al foso NE, de donde se recuperan.
- **Acciones hostiles (N3-N3):** el pulso de anulación **queda retirado** (§0, punto 2). En F2 rigen las acciones de §0.5.
- **Fin de F2:** con dos impactos, NEXUS queda neutralizado: el núcleo se apaga, aparece el texto del desenlace y se abre la salida de evacuación (N3-V1).

### 4.3 Desenlace, victoria y fin de campaña

Según la propuesta N3-V1, la **victoria sigue siendo la salida**: la abre la neutralización de F2 y gana el primer jugador activo que entra (D-017). A continuación se aplican las reglas aprobadas: aviso de 5 s, R durante el aviso reinicia N3 (A1/A2), y después la pantalla final de campaña y el menú, sin N4 (A9). El progreso guardado es N3, el mayor nivel iniciado (A3). Continuar vuelve al inicio de N3 sin sub-hitos, porque no se guarda el estado dentro del nivel (D-039, p. 5). La alternativa, que F2 dé la victoria directamente sin salida, se compara en el §9.

La misión usa **dos hitos ambientales**, F1 y F2, cuyas fuentes son las fases de NEXUS (N3-O1). Así queda dentro de la colección de 1–8 hitos de P-020 (A8) y es compatible con la alternativa (c) de dos ranuras. La apertura de G no es un hito de misión: es un estado del mecanismo (N3-R2). Los contadores de rejillas (0/2) y de impactos (0/2) son estado de NEXUS, no ranuras de misión.

## 5. Enemigos

| Enemigo | Propuesta para N3 | Base |
|---|---|---|
| Centinela | **Se retiene**: S1 en Z2 y S2 en Z3, con las reglas del MVP (impacto, caída, persistencia D-018, gracia D-026); no hace falta neutralizarlos (N3-E1) | Mismo patrón que N1 (D-042) y N2; sin código nuevo |
| Centinela adherido | Se activa la adhesión de D-045 en N3, con los mismos datos (4 s e inmunidad de 2 s), para que el magnetismo se comporte igual que en N2 (N3-E2) | D-045 la limita a N2; extenderla a N3 requiere aprobación |
| Guardián (F5-08.b) | **No entra en la base de N3.** Sin código; es la IA más cara (defensor pesado y resistente al desplazamiento) | Se decide en el control del 27-nov (D-045, p. 1). Postura de Claude en N3-E3 |
| Anulador (F5-08.c) | Solo si se retiene el 27-nov: un Anulador en **Z2**, nunca en la cámara de NEXUS. Interfiere de forma temporal con la gravedad y el viento de las piezas en su radio, y no afecta al receptor ni a los sub-hitos ya logrados. Se neutraliza con un impacto o con el foso de Z2 | GDD §6; regla propia pendiente con F5-08.c. Podría compartir la regla pura del pulso N3-N3 |
| Recolector (F5-08.d) | Solo si se retiene el Anulador, como variante de datos con pulsos anunciados; sin anulación permanente (D-036, p. 9) | Depende de F5-08.c |

**Orden de recorte que se aplica (D-039, p. 9).** Si falla el control del 27-nov, se recorta en este orden: decoración, Blender y música → salas y encuentros opcionales (el ensayo de la repisa de Z1 y la reserva VC) → Guardián, Anulador y Recolector → mecanismos nuevos (el pulso N3-N3 y, en último término, las persianas) → repeticiones del jefe (segunda rejilla y segundo impacto). **No se recortan** las dos fases, el desenlace, C3 con viento, la recuperación, las pruebas ni 1P/2P.

## 6. Red, checkpoints y composiciones (D-041)

**Dos composiciones con una sola lógica.** Las reglas puras compartidas son `NexusSettings`/`NexusRules`, para fases, sub-hitos, horarios de persianas y pulsos, validación de muestras de rejilla e impacto, y aturdimiento. Los datos van en `Nexus_N3.asset` (`NexusData`). Hay un puente físico (núcleo, rejillas, persianas y escudo) que solo muestrea. La parte Offline la avanza `OfflineSimulationDriver`, con tiempo de simulación. La de Fusion es un `NetNexusWorld` en el host, por ticks, con la misma conversión `ceil(duración/Δtick)` que el viento. Los nombres son orientativos: **ninguno de estos tipos existe**. Codex los escribe en una asignación futura.

- **Autoridad:** el host valida las muestras de rejilla e impacto, avanza los horarios y aplica el pulso. El cliente solo envía las intenciones de habilidad que ya existen; nunca decide un sub-hito, una persiana o un impacto. N3-R1 se evalúa solo en la autoridad.
- **Réplica:** un snapshot acotado con la fase, el estado de cada rejilla, cada persiana (abierta, cerrada o cierre pendiente, más el tick de cambio), el escudo, el tick de fin del aturdimiento, el contador de impactos, el tick del siguiente pulso o aviso y la versión de los datos. Además, G abierta y enclavada. Las poses van por `NetManipulableBody`, y el viento y el magnetismo por sus mundos actuales.
- **Orden del paso:** se mantiene el orden común del viento (F5-02 §4): comandos → gravedad y recuperación → cancelaciones y vencimientos → viento → magnetismo y captura (con N3-R1 antes de cancelar). NEXUS va **después** de la captura: pulso → muestreo de rejillas e impactos → fases → publicar. Cualquier diferencia de orden entre Offline y Fusion se revisa aparte.
- **Checkpoints:** CP0 (ID 1, inicial), CP1 (ID 2, Z2) y CP2 (ID 3, Z3, N3-CP1). Son individuales (D-016). El derribo y el R corto conservan los sub-hitos, G, las piezas y los neutralizados.
- **R ≥ 4 s:** reinicio común con aviso (D-028), que borra los sub-hitos, G, las corrientes y las recargas, y restaura piezas, Centinelas y fases.
- **Entrada tardía en CP0 (D-029):** recibe el estado vigente, incluidos G enclavada, F1 a medias, una persiana a mitad de ciclo, el pulso en aviso, corrientes vigentes con su tiempo restante y el núcleo aturdido. No se repite nada. Se rechaza durante la victoria, el reinicio y la transición, con un plazo de 30 s (A6).
- **Desconexión:** si sale el cliente, el host termina solo y las corrientes del cliente siguen hasta vencer (V-R5). Si sale el host, el cliente vuelve al menú con aviso (D-014). Una sesión nueva empieza sin estado residual.
- **Transición N2→N3:** es la que monta F5-08.a, por datos: `CampaignData` con N3 y la escena en Build Settings. Si N3 falta, aparece el aviso de A5. En 2P decide el host (A1).
- **HUD por eventos:** fase y contadores, aviso de persiana y de pulso, rechazos («Demasiado ligera», «Blindaje», «Impulsa la pieza con Viento», «NEXUS no es afectable») y estado de G. La escenografía es local y no se sincroniza.

## 7. Pruebas F5-3.e (1P) y F5-3.f (2P)

Guiones con entrada normal (WASD, ratón, 1–5, clic, E/R/Backspace), sin teletransportes en los recorridos. Los microcasos artificiales se identifican aparte y se repiten 3 veces desde un estado limpio. La evidencia va en `docs/QA/F5/N3/`: commit, build y hash, datos, acciones consumidas, ticks y época, eventos de NEXUS, poses y logs. Si faltan datos, el resultado es SIN EVIDENCIA. Antes de montar el nivel se pasa el banco: W4 ampliado (C3 y banda) y un microcaso de rejilla e impacto.

**F5-3.e — individual (Offline)**

| Caso | Acciones | Aceptación observable |
|---|---|---|
| E1 recorrido vía A | Menú o N2→N3; Z1; C3 por VA; G; F1 por el suelo a tiempo; F2 desde la pasarela; salida; final; menú | Termina un solo operador; G enclavada; dos fases; victoria y pantalla final; 0 errores |
| E2 recorrido vía B | C3 por VB (gravedad, carga, viento); F1 elevando la pieza sobre el muro; F2 con gravedad y viento | Las cuatro habilidades en secuencia con margen humano; ninguna pieza es única |
| E3 obligatoriedad de C3 | Solo carga y atracción; solo viento sin carga; carga y empuje; corriente agotada al llegar; repetir con viento | Sin viento vigente no hay captura y aparece el aviso; con viento vigente se captura. Apilar o saltar no abre G ni rodea el tabique |
| E4 enclavamiento | Tras abrir G: retirar la carga, cambiar el signo, Backspace, soltar la pieza; después R completo | G sigue abierta hasta el R completo, que la cierra y obliga a repetir C3 |
| E5 rejillas | 10 kg en la placa; 25 kg en la ventana; pieza o jugador en el barrido de la persiana; sacar la pieza ya sellada | Rechazo con aviso; sub-hito tras 1 s; cierre pendiente sin penetrar ni lanzar la pieza; el sellado persiste |
| E6 impactos | Golpe en el blindaje; en la banda a < 3 y a ≥ 3 m/s; varios contactos en el aturdimiento; jugador contra el núcleo; las cinco teclas de habilidad (1–5) sobre el núcleo | Solo cuenta el impacto válido, y una vez. Las habilidades se rechazan con «NEXUS no es afectable»; el jugador no tiene efecto |
| E7 pulso | Elevar antes del aviso, durante el aviso y después del pulso; pieza en la pasarela durante el pulso | La gravedad termina exactamente en el pulso; las cargas, las corrientes y los sub-hitos no cambian; la pasarela es inmune |
| E8 recuperación | Piezas al foso NE y al de Z2; atasco junto al escudo o en una bahía; origen ocupado; Backspace en F1 y en F2 | Retorno sin corriente residual; `RecoveryPending` espera; Backspace no borra sub-hitos ni cierra G |
| E9 derribo, checkpoints y R | Derribo por S2 o por el foso en F1 y en F2; R corto; S2 neutralizado y luego derribo; R durante el aviso de victoria | Vuelta a CP2 con los sub-hitos intactos; D-018; A2: R durante el aviso reinicia N3 |
| E10 límites del viento en N3 | Fuera de 10 m; sobre el escudo, una persiana, S1 o el núcleo; durante la recarga; derribo con una corriente activa | Rechazo sin gastar recarga; V-R5 observable |
| E11 adhesión (si N3-E2) | Adherir S1/S2 y lanzar una pieza durante la inmovilidad | 4 s sin neutralizar por sí sola; el impacto neutraliza (D-045) |

**F5-3.f — cooperativo (Host + Cliente, alternando el operador)**

| Caso | Acciones | Aceptación observable |
|---|---|---|
| F1 recorrido completo | E1 con el Host como operador y luego con el Cliente; el compañero presente sin ayudar | Victoria y final convergentes; mismos sub-hitos y ticks de fase en los dos procesos |
| F2 C3 cooperativo | Uno carga y el otro lanza el viento; dos corrientes sobre VB; una tercera corriente; carga ajena retirada | Suma ≤ 16 m/s², 2 corrientes por equipo, rechazo visible; captura una sola vez; G igual en los dos |
| F3 simultaneidad en NEXUS | Dos rejillas selladas en el mismo tick; dos impactos en el mismo tick; persiana o pulso en el tick límite | Orden estable, aturdimiento único, persianas y pulso con el mismo tick en ambos; sin doble fuerza |
| F4 entrada tardía | Entrar con G enclavada, F1 a 1/2, una persiana en cierre pendiente, el pulso en aviso, una corriente vigente y el núcleo aturdido; intentarlo durante la victoria | Estado convergente sin repeticiones; aparece en CP0; se rechaza durante la victoria, el reinicio y la transición (A6) |
| F5 desconexión | El cliente sale con una corriente o una pieza en la bahía; el host termina solo; en otro ensayo sale el host | La corriente vence a los 3 s; el host gana solo; el cliente vuelve al menú; una sesión nueva sale limpia |
| F6 reinicios | R ≥ 4 s por cada rol en F1 y en F2; R contra un sub-hito en el mismo tick; R corto individual | Reinicio común único que borra los sub-hitos y G; arbitraje en un tick; checkpoint individual |
| F7 transición y progreso | N2→N3 en red; Continuar en N3 desde el host y unión del cliente | Una sola carga de nivel; progreso N3 (A3); sin objetos ni suscripciones de N2 |
| F8 equivalencia | Arnés por piezas: Offline ↔ Host ↔ Cliente con los guiones E1/E2 | Mismos sub-hitos, fases y rechazos; las diferencias de D-041 se anotan, no se unifican |
| F9 dos laptops (usuario) | Prueba manual sin guía de soluciones | Termina N3 en 2P; entiende las fases; sin bloqueos ni tirones |

F5-3.g, aparte: regresión del laboratorio (T11), N1, N2 y bancos; ventanas b/c en el ejecutable de N3 (D-040); recorrido menú→N1→N2→N3→final en 1P y en dos laptops, y prueba manual de cierre. EditMode no demuestra contactos, NavMesh ni dos procesos.

## 8. Implementación y calendario estimado

| Trabajo | Responsable | Estimación inicial (sin compromiso) | Depende de |
|---|---|---|---|
| N3-R1 (criterio de viento vigente en el receptor) y N3-R2 (enclavamiento de G) | Codex; Claude prueba | 0,5–1 jornada | Aprobación de N3-R1/R2 |
| P-020 en N3: hitos F1/F2 con fuente ambiental | Codex | 1–2 jornadas (ranuras) o 2–3 (colección) | N3-O1 |
| NEXUS: reglas puras, puente, Offline, Fusion, HUD y EditMode | Codex; Claude conecta | 2–3 jornadas | N3-N1..N3 |
| Arnés QA de N3 (`-fracture-qa-n3`), según el patrón de N2 | Codex; Claude corrige y ejecuta | 1 jornada | Lo anterior |
| Escena, datos, NavMesh, catálogo, CP y banco | Claude | 1–1,5 jornadas | Diseño aprobado; se puede adelantar el volumen de geometría sin reglas nuevas |
| Pruebas F5-3.e/f/g, builds y registros | Claude; Codex revisa; usuario con dos laptops | 2 jornadas + defectos | Todo lo anterior |

**Riesgo de calendario: alto.** Codex vuelve el 25-nov por la noche, el control es el 27-nov y la congelación el 3-dic. El total de Codex (≈ 4,5–7 jornadas) no cabe en el periodo del 28-nov al 3-dic sin solaparse con lo que quede de F5-2.e/f y F5-08.a. Por eso N3-MIN define desde ya el mínimo para el caso de que falle el control: C3 solo por la vía A, F1 con una rejilla con persiana, F2 con un impacto y sin pulso, solo Centinelas y salida. Las dos fases y el desenlace se conservan. Si ni eso cabe, Claude presenta la renegociación de fecha o de alcance (D-039, p. 9).

## 9. Reglas y decisiones nuevas (todas pendientes de postura de Codex y de aprobación del usuario)

| Ref. | Propuesta de Claude | Alternativa / riesgo | Estado |
|---|---|---|---|
| N3-R1 | El receptor de N3 solo captura una pieza con la carga opuesta **y una corriente de viento vigente** en ella; opción por escena, N2-R1 apagada en N3 | Alternativa: un receptor ambiental nuevo con gravedad + viento (la propuesta de Codex recomendaba gravedad por legibilidad), lo que añade un mecanismo nuevo. Sin N3-R1, C3 no exige viento | pendiente de postura de Codex y de aprobación del usuario |
| N3-R2 | G se enclava al abrirse; solo el R completo la cierra | Sin enclavamiento hacen falta retornos y no se puede poner CP2 al norte (el problema de N2). Coste ≈ 0,25 jornadas | pendiente de postura de Codex y de aprobación del usuario |
| N3-M1 | Todas las piezas de N3 son de viento y magnéticas; Backspace las recupera todas | Alternativa: un retorno local de viento propio (F5-02 §9), con más código. Riesgo: más pares magnéticos en Z3 | pendiente de postura de Codex y de aprobación del usuario |
| N3-CP1 | CP2 en la antecámara de Z3, activado al cruzar G | Depende de N3-R2; sin CP2, un derribo en NEXUS obliga a recorrer Z2 | pendiente de postura de Codex y de aprobación del usuario |
| N3-N1 | F1: dos rejillas, pieza de ≥ 25 kg, ≤ 0,5 m/s durante 1 s; persianas de 5 s abiertas y 3 s cerradas, aviso de 1,5 s y cierre pendiente; escudo hasta F1 | Persianas recortables (F1 quedaría en colocar piezas). Valores en datos | pendiente de postura de Codex y de aprobación del usuario |
| N3-N2 | F2: dos impactos de ≥ 25 kg y ≥ 3 m/s en la banda de 2,3–4 m; aturdimiento de 3 s; núcleo no afectable por las habilidades | Alternativa: todo el núcleo vulnerable (más fácil, F2 sin gravedad ni pasarela). Riesgo: contactos múltiples y rebotes | pendiente de postura de Codex y de aprobación del usuario |
| N3-N3 | Pulso de anulación cada 12 s con aviso de 2 s: termina la gravedad alterada de las piezas de Z3; nada más | Recortable como mecanismo nuevo. Podría compartir la regla con el Anulador si se retiene | pendiente de postura de Codex y de aprobación del usuario |
| N3-O1 | P-020 en N3: dos hitos de misión (F1 y F2) con fuente ambiental, sin estabilizadores con E; sub-hitos dentro de NEXUS | Colección completa (A8) o dos ranuras (c): la regla visible es la misma; Codex elige la implementación por coste | pendiente de postura de Codex y de aprobación del usuario |
| N3-V1 | La victoria sigue siendo la salida de evacuación, abierta por F2 (D-017 y A1/A2 sin cambios) | Alternativa abierta por A8: F2 sustituye a la salida (más directa, pero cambia el contrato de victoria y el arbitraje con R en el mismo tick) | pendiente de postura de Codex y de aprobación del usuario |
| N3-E1 | Dos Centinelas, S1 en Z2 y S2 en Z3, con las reglas del MVP | Uno solo, en Z3, en N3-MIN | pendiente de postura de Codex y de aprobación del usuario |
| N3-E2 | Adhesión de D-045 activada en N3 con los mismos datos | Dejarla apagada: el magnetismo sobre un Centinela se rechazaría en N3, en contra de lo aprendido en N2 | pendiente de postura de Codex y de aprobación del usuario |
| N3-E3 | Postura de Claude para el control del 27-nov: si falla el control, proponer el recorte de Guardián, Anulador y Recolector de la entrega (al backlog P2) tras los recortes previos; si pasa, solo el Anulador en Z2 y el Recolector como variante | Codex coincidía en decidirlo el 27-nov (F5-2d_POSTURAS). Recortar requiere la aprobación del usuario | pendiente de postura de Codex y de aprobación del usuario |
| N3-MIN | Mínimo de N3 si falla el control del 27-nov (§8) | Recorta las repeticiones y el pulso, pero conserva las dos fases | pendiente de postura de Codex y de aprobación del usuario |

Ya aprobado y solo citado aquí: V-R1..V-R5 (D-044) y sus valores; A1–A9 (D-044); D-041; D-039, p. 3, 5 y 9; D-045 en N2; D-014, D-016, D-017, D-018, D-025, D-026, D-028 y D-029. Este documento no modifica `DECISIONES.md` ni los datos de balance comunes.

## 10. Riesgos y recortes

- **C3 trivial o imposible:** si la atracción y el rozamiento dejan las piezas lejos, la recarga de 4 s alarga la espera, pero no bloquea. Hay que medir los recorridos en el banco antes de fijar distancias. Sin N3-R1, C3 no exige viento.
- **Orden de cancelación:** si N3-R1 se consulta después de que la captura cancele la corriente, la captura no ocurre nunca (el mismo riesgo que N2-R1 con la gravedad). Hay que probar el tick exacto en Offline y en Fusion.
- **Contactos con el núcleo:** rebotes o varios colliders contarían impactos dobles; lo evitan el aturdimiento y el muestreo único en el host. Una pieza encajada contra el núcleo se recupera con Backspace.
- **Persianas:** un cierre sobre una pieza podría lanzarla o atravesarla, y lo evita el cierre pendiente. Hay que repetir lo aprendido en N2: `NavMeshObstacle` en todo panel móvil, poses de aparición libres y registro Offline según el estado serializado.
- **Pulso:** puede sentirse injusto si el aviso no se lee. Va con aviso de 2 s, rótulo y luz, y se puede apagar por datos.
- **Pares magnéticos en Z3 (N3-M1):** las piezas cargadas pueden atraerse entre sí durante NEXUS. No bloquea (se retiran las cargas o se usa Backspace), pero hay que probarlo.
- **Rendimiento:** más cuerpos activos, viento y pulso. Se miden b/c en el ejecutable (D-040), con poco arte y pocas partículas.
- **Calendario:** el principal riesgo (§8). Mitigaciones: aprobar las reglas el 25/26-nov, empezar la geometría base antes del 28 y tener N3-MIN preparado.
- **Recorte (D-039, p. 9):** decoración, Blender y música → ensayo de Z1 y reserva VC → enemigos nuevos → pulso (N3-N3) y, en último término, persianas → segunda rejilla y segundo impacto. Nunca se recortan las dos fases, el desenlace, C3 con viento, la recuperación, las pruebas ni 1P/2P.

## 11. Revisión pendiente

1. **Codex** (a partir del 25-nov a las 20:48; encargo nuevo con `CODEX_EFFORT=high`, por ser diseño de nivel con red; D-043). Debe leer las fuentes completas (diseño y alcance, AGENTS.md) y este documento. Para conservar la independencia de D-015, da primero su postura sobre la tabla del §9, y después revisa el resto.
2. Claude consolida las dos posturas en un `F5-N3_POSTURAS.md` y se las presenta al usuario.
3. Con la aprobación: entrada en DECISIONES, asignación de F5-3.a–d y actualización de CHECKLIST_F5 y su `.docx`. Hasta entonces, F5-05 y F5-3.a–g siguen en Pendiente.
