# GDD v1.4 — textos de reemplazo (DOC-D060)

Fecha: 2026-12-05. Estado: **Borrador de Codex (solo lectura) revisado por Claude (proximidad 3,5 m, no alcance); integrado en `FRACTURE_Reality_Warfare_GDD_v1.4.docx` mediante `tools/gdd_v14.py`; revisión de Codex: CAMBIOS (alcance visual 12–13 m) → APROBADO — sin verificación nueva en Unity.**

Documento de origen: `docs/FRACTURE_Reality_Warfare_GDD_v1.3.docx`, leído mediante `python -I`, `zipfile` y XML, sin modificarlo. Modelo editorial: `docs/GDD_v1.3_CAMBIOS.md`.

Los rótulos **Destino** y **Origen** son instrucciones editoriales. Solo los bloques **Texto de reemplazo** y **Texto de inserción** se incorporan al GDD. Cada Destino cita los encabezados exactos de v1.3; las secciones no enumeradas conservan su contenido.

Fuentes aprobadas: `docs/DECISIONES.md`, D-059, D-060 —incluidas su ampliación y zona segura— y D-061. Referencia del juego actual: `docs/ENTREGA/LEEME.txt`.

Los valores nuevos son datos iniciales de balance, no resultados de pruebas. D-060 sustituye la exclusión del rayo y el escudo del alcance de entrega indicada inicialmente en D-059.

## Portada, versión e historial

**Destino:** en la portada «GAME DESIGN DOCUMENT» / «FRACTURE: REALITY WARFARE», sustituir únicamente los valores de «Versión» y «Fecha». Bajo «Historial de cambios», añadir la fila 1.4 después de 1.3.

**Origen:** DOC-D060; D-059–D-061.

**Texto de reemplazo de las dos filas de portada:**

| Campo | Definición |
|---|---|
| Versión | 1.4 — Alerta de Centinelas, rayo de los jefes y escudo |
| Fecha | 5 de diciembre de 2026 |

**Texto de inserción en el historial:**

| Versión | Fecha | Cambios | Fuentes |
|---|---|---|---|
| 1.4 | 2026-12-05 | Alerta junto a estabilizadores y balance C1 de detección y persecución. Rayo pulsado de los jefes de N1–N3, cobertura y zona segura de aparición. Escudo holográfico desde N1, control Q, reparación con cápsulas y HUD de tres segmentos. Respaldo de colaboración ante agotamiento de cuota de Codex. | D-059–D-061 |

## Pilar de combate indirecto

**Destino:** bajo «2. CONCEPTO E IDENTIDAD», insertar después del párrafo que comienza «Principio de diseño».

**Origen:** D-060; distinción entre ofensiva del jugador y daño recibido.

**Texto de inserción:**

«Sin daño directo» se refiere a que el jugador no daña directamente a los enemigos: los neutraliza mediante el entorno. No impide que los enemigos reduzcan la salud del jugador mediante capturas o el rayo pulsado autorizado para los jefes.

## Centinelas: alerta junto a estabilizadores

**Destino:** bajo «6. ENEMIGOS E IA» → «Centinela», insertar después de los párrafos existentes, antes de «Adhesión magnética».

**Origen:** D-059.

**Texto de inserción:**

Un Centinela asignado a un estabilizador pendiente entra en alerta a una distancia horizontal de hasta 6 m y sale al superar 7 m. La transición efectiva de pendiente a activado produce un pulso de alerta de 6 s en los Centinelas asignados a hasta 10 m, que acuden a buscar al punto del estabilizador. Empezar, cancelar o repetir la interacción no genera otro pulso.

La alerta multiplica el alcance visual por 1,15 y la velocidad de persecución por 1,10, sin cambiar campo de visión, proximidad, demora de detección ni patrulla. No se acumula; un nuevo pulso renueva su vencimiento. Con camuflaje se aplica primero la alerta y después la reducción de alcance.

No produce detección automática, refuerzos ni bloqueo de rutas, y no cancela aturdimiento, adhesión o neutralización. `Centinela_Z1` queda excluido por configuración. La función está desactivada por defecto y se habilita por perfil, con reglas compartidas Offline/Fusion y autoridad del host en cooperativo.

## Balance de detección y persecución

**Destino:** bajo «6. ENEMIGOS E IA» → «Dificultad y autoridad», sustituir el primer párrafo; conservar el segundo.

**Origen:** ajuste C1 aprobado en D-059; parámetros no sustituidos de v1.3.

**Texto de reemplazo:**

Los perfiles regulares de campaña D058 utilizan un radio de proximidad de 3,5 m (detección inmediata de cerca) y campo de visión de 130°; persecución de 5 / 5,2 / 5,5 m/s para N1 / N2 / N3, pérdida del objetivo tras 3,5 s y búsqueda durante 5 s. Se conservan los parámetros no sustituidos: patrulla de 2,5 a 2,8 m/s, alcance visual de 12 a 13 m y demora de detección de 0,3 a 0,25 s entre N1 y N3, umbral ambiental de neutralización de 40 N·s y perfil pesado del Guardián. Son datos iniciales sujetos a balance.

## Rayo pulsado de los jefes

**Destino:** bajo «6. ENEMIGOS E IA» → «Guardián», insertar después del contenido existente, antes de «Rivales y variantes visuales».

**Origen:** D-060, ampliación a N1–N3 y zona segura del rayo.

**Texto de inserción:**

El rayo pulsado se habilita en los perfiles de los jefes que conceden físicas: `Centinela_Z1` de N1, Guardián de N2 y Centinela jefe de Z1 de N3 —actor 1002 de `BossUnlockData_D058`—. Los Centinelas normales mantienen la captura sin rayo.

El ataque comienza solo durante persecución (`Chase`), con objetivo visible a un máximo de 10 m. Una línea fina avisa durante 1,2 s y fija la dirección desde el inicio, sin seguir después al jugador. El jefe permanece inmóvil durante aviso y descarga, sin capturar, y emite dos pulsos instantáneos separados por 1 s; después recarga durante 3,5 s.

Cada pulso que alcanza al jugador resta 15 de salud, respetando gracia e invulnerabilidad. No empuja ni daña el entorno. La geometría y las piezas físicas bloquean el rayo: desplazarse lateralmente o cubrirse permite evitarlo. La captura conserva sus valores de 25 de salud cada 1,25 s.

Perder el objetivo, sufrir aturdimiento, adhesión o neutralización, desactivarse el encuentro o terminar la misión cancela el ataque y exige nueva recarga y aviso.

La aparición dispone de una zona segura del rayo: no se inicia un aviso contra un objetivo dentro y cualquier pulso que alcance allí a un jugador se consume sin daño ni gasto de escudo. Los límites iniciales de `BeamSafeZone`, en coordenadas mundiales, son x de −12 a 12 en los tres niveles; z de 0 a 11,7 en N1 y de 0 a 5,6 en N2 y N3.

## Control y escudo holográfico

**Destino:** en la tabla de «4.2 Movimiento e interacción», insertar la fila de Q. Bajo «4.4 Habilidades principales», insertar los párrafos del escudo antes de «Empuje cinético».

**Origen:** D-060 y su ampliación; control contrastado con LEEME.txt.

**Texto de inserción en controles:**

| Entrada | Acción |
|---|---|
| Q mantenida | Alzar el escudo holográfico frontal contra el rayo de los jefes, disponible desde N1. |

**Texto de inserción en habilidades:**

El escudo holográfico está disponible desde N1 y se mantiene alzado mientras se sostiene Q. Protege un arco frontal de 100° exclusivamente contra el rayo: no bloquea capturas, contacto, vacío ni fosos. Permite moverse, pero mientras está alzado impide disparar, lanzar granadas y usar habilidades físicas.

Cada jugador dispone de tres cargas. Un pulso bloqueado consume una carga, sin daño residual, y aplica la misma invulnerabilidad que un impacto; al llegar a cero el escudo se rompe. No tiene regeneración pasiva: cada cápsula de energía repara una carga además de aportar energía.

Las reglas y los datos se comparten entre Offline y Fusion, con autoridad del host en cooperativo. El escudo no se persiste: al cargar, reaparecer o reconstruir al jugador queda lleno e inactivo; el rayo comienza en recarga inicial.

## Cápsulas y reparación

**Destino:** bajo «4.6 Reglas de viabilidad» → «Energía personal», sustituir el párrafo que empieza «Las cápsulas se recogen con E».

**Origen:** D-060; conservación de las reglas compatibles de v1.3.

**Texto de reemplazo:**

Las cápsulas se recogen con E si la energía o el escudo admiten recarga. Cada una aporta su energía y repara una carga de escudo, consumiéndose una sola vez; no se recoge si ambos están completos. No cura salud. Los objetos frágiles habilitados liberan una cápsula una sola vez al romperse. La bonificación por neutralización no depende del último golpe y no se repite al entrar tarde.

## HUD del escudo

**Destino:** bajo «10. INTERFAZ Y EXPERIENCIA» → «10.2 HUD», añadir una viñeta a la lista existente.

**Origen:** D-060.

**Texto de inserción:**

- Escudo personal representado por tres segmentos de carga y el rótulo «Mantén Q: escudo contra el rayo».

## Respaldo del trabajo Claude/Codex

**Destino:** bajo «11. ARTE Y AUDIO», insertar una frase después del párrafo que comienza «Codex produce scripts, modelos y renders», donde v1.3 describe el reparto de trabajo con Claude.

**Origen:** D-061.

**Texto de inserción:**

Solo ante un error real de cuota de Codex registrado en el encargo, Claude principal inicia una sesión aparte de Claude con contexto limpio como respaldo, mantiene la revisión cruzada sin autoaprobación y las pruebas antes de integrar, registra la sustitución y somete lo integrado a revisión posterior de Codex cuando se restablezca su cuota.