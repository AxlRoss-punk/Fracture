# F5-08.b/c/d — Posturas independientes sobre el Guardián, el Anulador y el Recolector (2026-11-25)

**Estado:** pendiente de decisión del usuario en el control del 27-nov. **No se ha registrado nada en DECISIONES:** sin aprobación no se registra nada. Este documento es solo documentación: no se ha implementado nada ni se ha tocado Unity, C# ni escenas.

**Fuentes:** GDD v1.0 §6, §7 y §8.1; D-016–D-018, D-025, D-035, D-036 p. 9, D-039 p. 4 y 9, D-041, D-045 y D-046; `CHECKLIST_F5.md` (F5-08, F5-08.b–d y F5-2.d); `F5-2d_POSTURAS.md`; `F5-N3_DISENO.md` §0.5, §0.8 y §5; nota de resultado de F5-3.g.

**Independencia (D-015):** Claude escribió su postura (§1) en un borrador fuera del repositorio antes de leer la de Codex. Codex redactó la suya (§2) en el encargo BW: modo `review`, solo lectura, esfuerzo `xhigh`, sesión `01a21154…`, 76 720 tokens, sin acceso a la de Claude. La de Codex se transcribe con ajustes de formato mínimos.

## 1. Postura de Claude (redactada antes de leer la de Codex)

**Punto de partida.** Ninguno de los tres enemigos tiene código. Solo existen el Centinela (`Assets/01_Scripts/AI/Sentinel*`) y la adhesión magnética de D-045. Las reglas que propongo abajo son **nuevas** y necesitan la aprobación del usuario (D-015). Ninguno de los tres enemigos será necesario para terminar un nivel: todos se pueden esquivar, y recortarlos no puede impedir cerrar los tres niveles (D-039, puntos 4 y 9).

**Estado del control del 27-nov.** El criterio de D-039 (punto 8) pide N2, la transición N1→N2, la progresión y el viento en ambos modos. Técnicamente se cumple: N1, N2 y N3 se pueden jugar hasta la victoria en 1P y 2P, y la regresión automática PASA (`F5-3g`/`F5-3g3`). Falta la prueba manual del usuario de N2 y N3, y falta medir b/c en 2P con foco por rol. Si el usuario da el control por superado, D-039 y D-046 (punto 10) **mantienen los tres enemigos**. Por eso no propongo recortarlos ya, sino **retenerlos por etapas, con puertas de fecha**, para que no desplacen la congelación del 3-dic.

### 1.1 Guardián (F5-08.b): «defensor pesado, resistente al desplazamiento» (GDD §6)

- **IA.** Deriva del Centinela con una plantilla propia en `SentinelData`, sin un cerebro nuevo. La patrulla se sustituye por un **puesto**: Idle → Detect → Chase con correa corta (≈ 6 m alrededor del puesto) → Return. Es lento (≈ 60 % de la velocidad del Centinela). Derriba con las mismas reglas de captura del Centinela (D-011, D-026).
- **Sin daño directo.** El empuje directo apenas lo mueve (impulso multiplicado por ≈ 0,15, un dato). Se neutraliza de tres formas:
  - **(a) Gravedad y empuje:** si le reduces la gravedad, el empuje vuelve a desplazarlo y puedes echarlo a un foso o a una zona de caída.
  - **(b) Impacto pesado:** una pieza de ≥ 25 kg que lo golpea a ≥ 4 m/s; el umbral es más alto que el del Centinela.
  - **(c) Magnetismo:** atraer hacia él una pieza metálica pesada, lo que es otra forma de (b).
  
  **No es adherible** (D-045 sigue siendo exclusiva del Centinela): un disparo de polaridad sobre él se rechaza con un aviso. Neutralizado, permanece así (D-018) y deja de bloquear (D-025).
- **Nivel.** **N2**, en un tramo **no obligatorio** (atajo o sala lateral), para que el jugador combine gravedad y magnetismo sin que sea un segundo requisito. N1 está cerrado y aceptado (acta F5-1.h), así que no se toca. N3 ya carga con NEXUS, con S1 y S2 y con la mayor fragilidad. GDD v1.0 §7 lo situaba en el antiguo nivel 3 de la fricción, que es opcional (D-035/D-036), así que hay que reubicarlo de todos modos.
- **Red y composiciones.** Usa el mismo `NetSentinel`/`NetWorldLayout` con un tipo y datos propios, y las reglas puras compartidas (D-041). El host resuelve los impactos y la resistencia. **Riesgo bajo:** solo cambian datos, más un multiplicador de impulso y un umbral en `SentinelImpactRules`.
- **Coste.** Codex ≈ 1–1,5 jornadas (plantilla, multiplicador, puesto y pruebas EditMode). Claude ≈ 1 jornada (prefab, NavMesh, colocación, QA 1P y Host/Cliente, regresión de N2).

### 1.2 Anulador (F5-08.c): «interfiere temporalmente con ciertas alteraciones» (GDD §6)

- **IA.** Es una unidad de apoyo, sin persecución ni captura. Va casi fija o patrulla despacio entre dos puntos. Mantiene un **campo de supresión** visible (una esfera de ≈ 4 m, un dato).
- **Efecto.** Dentro del campo, la **gravedad alterada y el viento de los objetos quedan suspendidos, pero no borrados**: vuelven a funcionar en cuanto el objeto sale, si el efecto sigue vigente. Las alteraciones nuevas sobre objetos que están dentro se rechazan con un aviso.
  - No afecta a los jugadores, al empuje ni a la inercia. **Interfiere con las alteraciones, no con el impulso.**
  - No toca los hitos, las capturas ya validadas, el receptor ni las corrientes de C3. Tampoco afecta a la cámara de NEXUS.
- **Solución ambiental.** Lanzarle una pieza desde fuera del campo: el impulso se conserva, así que se lanza con el empuje y la pieza llega por inercia. También vale hacerlo caer con un mecanismo o por el foso. Neutralizado, se apaga el campo y permanece así (D-018).
- **Nivel.** **N3, Z2**, que ya era la propuesta de Claude en `F5-N3_DISENO.md` §5. Allí interfiere con el viento y con la gravedad, que son las alteraciones de N3. Nunca debe estar en la ruta de C3 (vía A) ni en la cámara de NEXUS.
- **Red y composiciones.** Una regla pura `InterferenceRules.IsSuppressed(pos, alteración)` que consultan las simulaciones de gravedad y de viento en las dos composiciones. El host decide la supresión y replica el estado y el radio activo; los proxies solo presentan. **Riesgo alto:** toca las simulaciones de las habilidades, con riesgo de regresión de N1–N3, y obliga a repetir la regresión completa con el laboratorio.
- **Coste.** Codex ≈ 2–3 jornadas (regla pura, adaptadores Offline/Fusion y pruebas). Claude ≈ 1,5 jornadas (montaje en Z2, presentación del campo, QA 1P/2P y regresión completa).

### 1.3 Recolector (F5-08.d): variante del Anulador con pulsos anunciados (D-036, punto 9)

- **IA.** Patrulla como el Centinela y no captura. Cada ≈ 8 s emite un **pulso anunciado**: aviso de 2 s visible (icono y anillo, sin depender solo del color ni del audio), ejecución y reposo. Reutiliza la cronología del secuenciador puro de N3-N3 (D-046, punto 7).
- **Efecto.** El pulso **recoge las cargas magnéticas** de las piezas dentro de su radio (≈ 4 m): la pieza vuelve a neutra y la plaza vuelve al cupo del equipo (2 por signo, D-036 p. 5). Así, el jugador puede volver a cargarla en cuanto termina el pulso: **nunca anula la solución de forma permanente**.
  - No toca piezas ya capturadas por un receptor, ni hitos, ni la adhesión de un Centinela en curso. Esto evita interacciones cruzadas con D-045.
- **Solución ambiental.** Igual que el Centinela: impacto o caída. Lo más legible es aprovechar la ventana de reposo tras el pulso para lanzarle una pieza cargada.
- **Nivel.** **N2**, el nivel del magnetismo, fuera de la zona del receptor H y del encuentro obligatorio N2-R1, para no interferir con la única combinación obligatoria.
- **Red y composiciones.** Es una variante de datos de la regla de interferencia (modo «pulso» y alteración «magnetismo»). El host ejecuta el pulso por tick y libera las plazas; la entrada tardía recibe la fase actual. **Riesgo medio:** toca el cupo de `MagnetismSimulation`, que ya está probado en F5-2.e/f.
- **Coste.** Codex ≈ 1 jornada, si el Anulador ya existe. Claude ≈ 1 jornada.

### 1.4 Coste total y riesgo frente al 3-dic

- **Total:** Codex 4–5,5 jornadas y Claude 3,5 jornadas, en la ventana del 28-nov al 3-dic (6 días).
- **Con qué compite en esa ventana:** las pruebas manuales del usuario de N2 y N3 con sus correcciones, el recorrido N1→N3 en dos laptops, b/c en 2P, la sincronización de GDD v1.1 y los `.docx`, y el riesgo de cuota de Codex (ya hubo un corte el 21-nov).
- **Riesgo global: alto.** Sin puertas de fecha, desplazaría la congelación.

### 1.5 Orden de implementación, puertas y orden de recorte (dentro del paso «enemigos nuevos» de D-039 p. 9)

- **Implementación** (de más valor por coste a menos): **Guardián → Anulador → Recolector**. El Recolector depende de la regla del Anulador (F5-08.d depende de F5-08.c).
- **Puertas:**
  - Guardián integrado y probado en 1P/2P antes del **29-nov**.
  - Anulador antes del **1-dic**, que es la misma puerta que N3-MIN (D-046, punto 11).
  - Recolector antes del **2-dic**.
  
  Lo que no pase su puerta se recorta, con aviso al usuario, sin tocar lo ya integrado. Las correcciones que salgan de las pruebas manuales de N2/N3 **siempre tienen prioridad** sobre los enemigos.
- **Recorte** (el inverso de la implementación): **Recolector → Anulador → Guardián**. Antes de los tres van la decoración, Blender y la música, y después las salas y encuentros opcionales. Después de los tres van los mecanismos nuevos y las repeticiones del jefe (D-039 p. 9; D-046 p. 11). Recortar el Anulador arrastra al Recolector, salvo que el usuario apruebe un Recolector autónomo limitado al magnetismo.
- **Pruebas por enemigo:** EditMode puro, QA 1P y QA 2P con Host y Cliente operadores, y regresión del laboratorio, N1, N2 y N3, incluidos C3/NEXUS si se toca N3. Las pruebas nunca se recortan (D-039 p. 9).

## 2. Postura de Codex (encargo BW, sesión 01a21154…, xhigh, 76 720 tokens)

Mi postura es **retener únicamente un Guardián mínimo, condicionado al margen real de integración y QA, y proponer recortar Anulador y Recolector de esta entrega**. Es una propuesta de cambio de alcance: si el control pasa, D-046 mantiene los tres salvo nueva aprobación del usuario.

He leído AGENTS.md y las fuentes indicadas, extrayendo el texto del GDD sin modificarlo. Esta postura es independiente; no he buscado la postura de Claude para BW. El estado comunicado al 25-nov muestra un avance importante, pero todavía quedan aceptación manual y mediciones b/c 2P con foco por rol.

**Reglas comunes propuestas.** Los tres reutilizarían neutralización por impacto ambiental o caída, sin vida ni acumulación de daño. Propongo extenderles la permanencia del neutralizado tras reaparecer un jugador y la exclusión de sus cuerpos de colisiones con jugadores y rayos —D-018/D-025 hablan específicamente del Centinela—. Sus restos seguirían chocando con cajas: habría que mantener libres las rutas y posiciones de recuperación.

D-041 exige reglas puras y datos compartidos, con adaptadores Offline/Fusion. En 2P el host decide percepción, estados, neutralización, efectos y física; los clientes solicitan habilidades y presentan el resultado. Ningún enemigo exigiría dos operadores, bloquearía permanentemente un objetivo ni impondría neutralizarlo para ganar. Los valores siguientes son propuestas iniciales de balance en ScriptableObjects, pendientes de aprobación.

**F5-08.b — Guardián.** Lo haría como perfil pesado del Centinela, aprovechando su cerebro, navegación, percepción y recuperación física.

- **IA mínima:** Patrulla → Persecución → Búsqueda; Manipulado y Neutralizado como estados prioritarios. Percepción por distancia, campo visual y oclusión; objetivo: alcanzar a un jugador activo y defender una zona mediante presencia física.
- **Interacciones:** mayor masa, dentro de los límites manipulables, para resistir el empuje y ascender más lentamente con gravedad. El código existente ya calcula el impulso según la masa y ajusta el ascenso; esto permite diferenciarlo sin otro sistema de combate. Se neutraliza mediante una caja con impacto válido o caída a una zona reconocida, nunca por repetir disparos.
- **Habilidades:** empuje desplaza poco al Guardián y sirve principalmente para lanzar piezas; gravedad permite preparar una caída o elevar munición ambiental. Propongo extenderle íntegramente D-045: inmovilización magnética temporal, cupo compartido, inmunidad posterior y ninguna atracción entre enemigo y piezas. Viento actuaría sobre las cajas que lo golpean, sin añadir viento directo sobre actores.
- **Encuentro:** una aparición en **N2, tras resolver N2-R1**, aprovechando el espacio y las cajas existentes. Sin sala, mecanismo ni objetivo nuevos. No aparece en N1 ni N3; no sustituye los Centinelas S1/S2 comprometidos para N3.
- **Red y coste:** reutilizar la replicación existente de estado, pose, neutralización y adhesión. El riesgo principal está en registrar correctamente la variante y recuperar su navegación tras manipularla. Estimo **1–2 días Codex + 1–2 días Claude**. Riesgo medio: exige demostrar una solución ambiental accesible con las masas configuradas.

Su valor es comprobar el uso del escenario frente a un enemigo resistente, tal como pide el GDD. Si solo resulta un Centinela más lento, no merece consumir el margen de cierre.

**F5-08.c — Anulador.** Su identidad debe ser una interferencia temporal legible, con una ventana clara para actuar.

- **IA mínima:** vigilancia con percepción de jugadores activos, Aviso → Interferencia → Reposo, más Manipulado y Neutralizado. Lo limitaría a un puesto fijo, sin persecución ni captura propias; su objetivo sería dificultar la preparación de piezas dentro de un radio local.
- **Interferencia propuesta:** aviso visible de **2 s**, supresión durante **2 s** de la alteración gravitatoria de cajas libres afectadas dentro de **6 m**, y **8 s** de reposo. El pulso selecciona sus objetivos al ejecutarse; no constituye un aura permanente. Los plazos originales siguen corriendo: al terminar solo vuelve un efecto que aún sea válido.
- **Solución ambiental:** caja empujada desde fuera del radio, pieza soltada durante el reposo o impacto preparado con magnetismo/viento. No elimina impulsos, cargas, corrientes ni hitos. Empuje y gravedad sobre el propio enemigo permiten desplazarlo; la adhesión propuesta sigue D-045. Manipularlo cancela su aviso; neutralizarlo cancela también la interferencia vigente.
- **Encuentro:** una aparición en **N3-Z2, antes de C3**, conservando S1. Sin interferir sobre piezas capturadas ni sobre mecanismos de NEXUS. No aparece en N1/N2.
- **Composición y riesgos:** secuenciador puro compartido; el host selecciona piezas y replica fase, objetivos y vencimiento. Offline aplica exactamente esas reglas. Hay que resolver expiración durante la supresión, comandos simultáneos, entrada tardía y reset sin restaurar efectos antiguos. Estimo **2,5–4 días Codex + 2–3 días Claude**. Riesgo alto por tocar el funcionamiento de gravedad en ambas composiciones.

Esta realización satisface «interfiere temporalmente con ciertas alteraciones» del GDD. Ampliarla a todas las habilidades aumentaría mucho el coste y la posibilidad de bloquear soluciones.

**F5-08.d — Recolector.** Lo conservaría exclusivamente como variante del Anulador: mismo chasis, percepción, estados, secuenciador y neutralización; cambia el perfil de interferencia.

- **Pulso propuesto:** mismo aviso y reposo, pero suspende temporalmente las fuerzas magnéticas de las parejas que incluyan una pieza libre seleccionada. Conserva signos, plazas ocupadas y capturas; no afecta anclajes, adhesiones de enemigos ni objetivos. Tampoco recoge o destruye físicamente piezas.
- **Solución ambiental:** empuje mantiene utilidad inmediata; gravedad y viento siguen disponibles para preparar impactos. Las cargas conservadas recuperan su funcionamiento al terminar el pulso. La recuperación local permanece accesible y ninguna pieza esencial desaparece. Así se cumple D-036.9 sin hacer depender el avance de una reposición nueva.
- **Encuentro:** si se retiene, una aparición en **N2, en la aproximación a N2-R1 después de enseñar ambas polaridades**, con cobertura y piezas recuperables. No altera la condición de gravedad + magnetismo ni añade otra compuerta. No aparece en N1/N3.
- **Composición y riesgos:** comparte la lógica Offline/Fusion del Anulador; el host arbitra supresión y cálculo de parejas una sola vez. Debe conservar exactamente el cupo del equipo ante cargas simultáneas y retirada ajena. No basta con cambiar datos: hace falta implementar y probar la supresión magnética. Coste **incremental sobre Anulador: 1–1,5 días Codex + 1–1,5 días Claude**. Riesgo alto por dependencia de F5-08.c y regresión del mecanismo obligatorio.

Lo recortaría primero entre los tres: añade menos variedad que el Anulador y depende de que este ya esté terminado.

**Presupuesto y congelación.** Son jornadas de ocho horas, no promesas de calendario. Incluyen implementación, pruebas de reglas, adaptadores, montaje y QA específico:

| Alcance | Codex | Claude |
|---|---:|---:|
| Guardián | 1–2 días | 1–2 días |
| Anulador | 2,5–4 días | 2–3 días |
| Recolector adicional | 1–1,5 días | 1–1,5 días |
| Regresión conjunta adicional | 0,5–1 día | 1–1,5 días |
| **Los tres** | **5–8,5 días** | **5–8 días** |

Parte del trabajo puede solaparse, pero integración y QA dependen del código. El intervalo 28-nov–3-dic ofrece seis días naturales y todavía hay verificaciones pendientes. No presupuestaría los tres como un lote seguro. El corte de cuota del 21-nov justifica reservar margen de disponibilidad; no permite cuantificar futuras interrupciones ni autoriza por sí mismo ningún recorte.

La estimación aprovecha el [cerebro existente](../../Assets/01_Scripts/AI/SentinelBrain.cs:60) y la [respuesta física según masa](../../Assets/01_Scripts/Physics/ManipulableBody.cs:45). El viento actual está reservado a piezas, lo que respalda mantenerlo como solución indirecta.

**Orden de recorte.** Aplicaría D-039.4/9: Blender, decoración y música adicional → salas y encuentros opcionales → enemigos nuevos → mecanismos nuevos → repeticiones del jefe, conservando sus dos fases. Antes de proponer retirar enemigos, Claude debe identificar qué recortes anteriores ya se han aplicado y cuánto tiempo liberan.

Dentro del grupo propongo **Recolector → Anulador → Guardián**, por dependencia y coste. D-039 no fija ese orden interno. El Guardián tampoco puede conservarse a costa de pruebas, recuperación, 1P/2P, las cuatro habilidades o los encuentros combinados obligatorios.

Para N3 aplicaría la concreción aprobada de D-046 y [§0.8](../../docs/LevelDesign/F5-N3_DISENO.md:116). Las acciones de NEXUS no sustituyen estos enemigos: sus cuatro familias siguen comprometidas y eliminar una requiere aprobación.

**Recomendación global para el 27-nov.** Si el control pasa, propondría aprobar expresamente **Guardián condicionado y recorte de Anulador/Recolector**. El Guardián tendría que llegar a candidato revisable el 30-nov y superar QA 1P/2P el 1-dic; propondría aprobar también su retirada si incumple ese límite. Si el control falla y los recortes anteriores no recuperan margen suficiente, recomendaría retirar los tres.

Retenerlos todos mantiene el alcance vigente, pero exige aceptar el presupuesto y demostrar cómo encaja junto al QA pendiente. No trasladaría contenido nuevo al periodo de correcciones del 4–9-dic.

**Decisiones cerradas para el usuario:**

1. **Resultado del control:** ¿PASA o NO PASA, con evidencia de N2, transición/progreso y viento en ambos modos?
2. **Si pasa, alcance:** A) solo Guardián condicionado —recomendado—; B) los tres; C) ningún enemigo nuevo. A y C requieren una nueva decisión de alcance.
3. **Si falla, tras los recortes anteriores:** A) aprobar retirar los tres —recomendado—; B) conservar alguno con presupuesto explícito; C) renegociar fecha o alcance.
4. **Para cualquier enemigo retenido:** A) aprobar las reglas mínimas descritas, incluidas las extensiones de D-018/D-025/D-045; B) exigir otra ronda de diseño antes de implementarlo.

**Dudas y contradicciones.** F5-2.d completado acredita la adhesión del Centinela; no acredita estos enemigos. La adhesión compleja de la postura histórica de Codex quedó descartada por D-045. D-039 sitúa mecanismos antes que repeticiones, mientras D-046 concreta otro escalado para N3: aplicaría esa precisión posterior sin extrapolarla. Además, [§0.5 cita D-016 para la ausencia de daño por contacto de K](../../docs/LevelDesign/F5-N3_DISENO.md:93), pero D-016 regula checkpoints: la referencia es incorrecta.

Archivos creados/modificados: ninguno. No ejecuté builds ni pruebas. Claude deberá configurar, montar y verificar únicamente lo que se apruebe. **No se registra nada en DECISIONES sin aprobación del usuario.**
## 3. Revisión cruzada (Claude, tras leer la postura de Codex)

**Coincidencias:**
- Ningún enemigo nuevo será necesario para ganar ni requerirá dos operadores. Todos se neutralizan con impactos o caídas, nunca con daño directo.
- Se aplican las reglas puras compartidas (D-041), con el host como autoridad y proxies que solo presentan.
- El Guardián se construye como perfil pesado del Centinela y va en N2.
- El Anulador va en N3, Z2, fuera de C3 y de NEXUS.
- El Recolector va en N2, fuera del encuentro obligatorio N2-R1, como variante del Anulador.
- Orden de recorte interno: Recolector → Anulador → Guardián, dentro del paso «enemigos nuevos» de D-039 p. 9. Las pruebas, la recuperación y 1P/2P nunca se recortan.

**Diferencias y valoración de Claude:**

| # | Tema | Claude | Codex | Valoración de Claude |
|---|---|---|---|---|
| R1 | Alcance global si el control pasa | Retener los tres por etapas, con puertas el 29-nov, el 1-dic y el 2-dic | Solo el Guardián condicionado (candidato el 30-nov, QA 1P/2P el 1-dic); recortar el Anulador y el Recolector, lo que es un cambio de alcance | **Codex tiene más razón.** El presupuesto de Claude (Codex 4–5,5 j y Claude 3,5 j) no incluía la regresión conjunta. El de Codex (5–8,5 j y 5–8 j) es más realista y no cabe en los 6 días que quedan junto a las pruebas manuales de N2 y N3, el recorrido en dos laptops y b/c 2P. Claude revisa su postura y propone la de Codex, dejando el Anulador como ampliación opcional (ver D2-B) |
| R2 | Resistencia del Guardián | Multiplicador de impulso de ≈ 0,15 (dato nuevo) | Mayor masa, con la respuesta según la masa que ya existe en `ManipulableBody` | **Codex:** reutiliza código ya probado y no necesita una regla nueva de impulso |
| R3 | Adhesión del Guardián (D-045) | No es adherible: el disparo se rechaza con aviso | Se le aplica D-045 entera | Codex aporta coherencia: el magnetismo funciona igual con todos los robots. Claude prefería no tocar la adhesión para reducir el riesgo. **Decisión del usuario (D4)**; Claude acepta la de Codex si la regresión de D-045 se repite |
| R4 | Forma de la interferencia del Anulador | Aura continua de 4 m; suspende la gravedad y el viento | Pulso: aviso de 2 s, 2 s de supresión y 8 s de reposo, radio de 6 m, solo la gravedad de cajas libres | **Codex:** el pulso se lee mejor, reutiliza la cronología del secuenciador de N3-N3 y deja ventanas claras para actuar. Limitarlo a la gravedad reduce la regresión del viento y de C3 |
| R5 | Efecto del Recolector | Retira las cargas y devuelve la plaza al cupo | Suspende las fuerzas magnéticas y conserva los signos, las plazas y las capturas | **Codex:** no modifica el cupo, ya probado en F5-2.e/f, y cumple D-036 p. 9 (sin anulación permanente) sin obligar a volver a cargar |
| R6 | Lugar del Guardián en N2 | Tramo no obligatorio (atajo o sala lateral) | Después de resolver N2-R1, con el espacio y las cajas existentes | Las dos posturas son compatibles. La de Codex no necesita una sala nueva; se precisa en el montaje |
| R7 | Extender D-018 y D-025 a los enemigos nuevos | Implícito | Explícito, como regla nueva | **Codex:** es una regla nueva y debe aprobarse |

**Hallazgo de Codex fuera de este alcance:** `F5-N3_DISENO.md` §0.5 cita D-016 para justificar que el contacto con K no hace daño, pero D-016 regula los checkpoints. La cita es errónea y debería apuntar al principio «sin daño directo» del GDD §1. Es una corrección de documentación para un seguimiento, no se aplica aquí.

## 4. Decisiones para el usuario (control del 27-nov)

| ID | Pregunta | Claude (tras la revisión cruzada) | Codex | Recomendación |
|---|---|---|---|---|
| D1 | ¿Pasa el control del 27-nov (N2, transición y progresión, viento en ambos modos)? | Técnicamente sí: los tres niveles se ganan en 1P y 2P y la regresión PASA. Falta la prueba manual de N2 y N3 y b/c 2P con foco por rol | Hay que decidirlo con esa evidencia | El usuario lo decide tras sus pruebas manuales de N2 y N3 |
| D2 | Si pasa, ¿qué alcance de enemigos? | **A**, con **B** como alternativa: A más el Anulador como ampliación solo si el Guardián está integrado el 29-nov y no hay defectos bloqueantes | **A:** solo el Guardián condicionado; recortar el Anulador y el Recolector | **A:** Guardián condicionado (candidato el 30-nov, QA 1P/2P el 1-dic, retirada aprobada de antemano si no llega). Como el control pasa, recortar el Anulador y el Recolector es una decisión de alcance nueva (D-046 p. 10) |
| D3 | Si falla, después de los recortes anteriores | Retirar los tres | Retirar los tres (A) | Retirar los tres; si ni así cabe el mínimo, renegociar fecha o alcance (D-039 p. 9) |
| D4 | Reglas del enemigo que se retenga | Las de Codex (R2–R7) | Aprobar las reglas mínimas, incluidas las extensiones de D-018, D-025 y D-045 | Aprobar las reglas de Codex para el Guardián, más D-018, D-025 y D-045 extendidas. Si se retiene el Anulador, usar el pulso de R4; el Recolector, R5 |
| D5 | Orden de recorte interno | Recolector → Anulador → Guardián | Igual | Las dos posturas coinciden |

Respuesta rápida sugerida: «D2 A, D4 sí» (o «D2 B»). Tras la aprobación, Claude registra la decisión en DECISIONES (con revisión de Codex), actualiza F5-08.b–d en el checklist y encarga a Codex el código del Guardián.
