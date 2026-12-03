# D-058 — Postura de Claude (3-dic, independiente de la de Codex)

Petición literal: [D-058_PETICION_USUARIO.md](D-058_PETICION_USUARIO.md). Calendario: congelación al cierre del 8-dic (D-052), candidato y demo el 9-dic, entrega el 10-dic. Quedan **4 días de trabajo** y D-053 todavía no está integrado. Cada cambio de simulación exige regresión Q456/Q2/T1/FPS en 1P y 2P (D-039 p. 10, D-041).

## Lo que ya existe (y responde en parte a la petición)
- **Habilidades que no están disponibles desde el inicio:** D-051/D-053 ya lo hacen. En N1 se arma el dispositivo con dos piezas (empuje y luego gravedad), en N2 se obtiene el núcleo magnético y en N3 el de viento. Cada pieza se gana con un reto vigilado por un Centinela, y en B neutralizarlo es obligatorio. Falta la *forma* de «jefe», no el desbloqueo.
- **NEXUS ya es el jefe final**, con dos fases ambientales (D-046), y el Guardián cumple el papel de enemigo pesado en N2 (D-048).
- **Esconderse:** el Centinela ya detecta por línea de visión (`SentinelSensor`, raycast), así que las coberturas sólidas ya lo ocultan.
- **Morir:** ya existen el derribo, la reanimación en 2P, R (reinicio completo) y el reinicio por nivel (D-051).

## Conflictos
1. **«Arma inicial de balas con daño leve» → choca con el pilar innegociable.** «Disparas al mundo, no al enemigo» prohíbe el daño directo, y es el rasgo que define FRACTURE en el GDD. Propongo no aceptarla tal cual y reformularla: un **disparo de impulso** que no daña. Contra el metal del Centinela solo produce un aturdimiento breve, el mismo motivo que da el usuario («son de metal»), y sirve para romper los objetos con recarga. Aun así, es un sistema nuevo de red, HUD y QA → backlog.
2. **«Un jefe por nivel que da las habilidades» → sustituye D-051/D-053.** Rehacer ahora las piezas, ya montadas en N1–N3 y aprobadas por Codex, tira trabajo validado y reabre toda la regresión. Alternativa compatible: llamar **«guardián de pieza»** al Centinela que vigila cada pieza y usar un personaje Tripo distinto, más grande y con nombre en el HUD. Es solo presentación y datos, y las reglas no cambian.
3. **Barra de vida, game over y volver al inicio del juego.** Contradice D-039 p. 5, que exige reanudar en el último nivel alcanzado y recuperar sin bloqueos. En cooperativo, volver al inicio castiga al compañero. Además, rompe todas las rutas QA de recorrido. → backlog, como un posible «modo difícil» con aprobación propia.
4. **Inventario de armas:** es un sistema nuevo (recogida, cambio de arma, red, HUD) y no cabe → backlog.
5. **Más rivales:** cada rival añadido en las rutas puede romper Q456. La c9 ya falla por una sola caja (`rodeo_Z1`). Solo cabe fuera de las rutas QA y de las zonas Z1 de D-053.

## Qué cabe antes del 8-dic (propuesta, por orden)
Condición previa: **cerrar D-053 primero** (barrera B, build c10, regresión, integración). Todo lo demás va detrás y se recorta en orden inverso.

1. **Más rivales con Tripo y dificultad creciente, solo por datos (≈0,5 día):** se reutiliza `SentinelData` con los modelos de Tripo existentes (Centinela, Guardián) y uno o dos Centinelas más en N2 y N3, fuera de las rutas QA. Velocidad y alcance de detección suben de N1 a N3 mediante tablas SO. No hay código nuevo de reglas.
2. **Energía de habilidades limitada con recarga (≈1,5 días con Codex, es el riesgo mayor):** una reserva por jugador con regla pura compartida Offline/Fusion: el host la descuenta y la replica, y el proxy solo la presenta. La recuperan la **neutralización de un Centinela** y unas **cápsulas rompibles** (pocas, fijas, que se reponen con R). Hay una **regeneración mínima garantizada** para que nunca se pueda bloquear el avance (D-039 p. 5), y se muestra una barra en el HUD. Afecta a la regresión, así que hay que medirla en Q456/T1.
3. **Zonas de camuflaje (≈0,5 día):** volúmenes de datos (vegetación, humo o rejilla) que reducen el alcance de detección de `SentinelSensor` mientras el jugador está dentro y quieto. El host decide y los proxies presentan. Encaja con el pilar porque es sigilo, no daño.

Si al llegar al 6-dic el punto 2 no tiene APROBADO de Codex y Q456 en verde, se retira y la entrega se queda con 1 y 3.

## Backlog posterior a la entrega
Arma de impulso que aturde (versión del arma de balas compatible con el pilar), inventario de armas, barra de vida con game over y retroceso mayor (modo difícil), jefes por nivel que otorgan habilidades (rediseño de D-051), más escenas y campaña ampliada.

## No tocar
El pilar sin daño directo; las piezas de D-051/D-053 y sus reglas; `Reto_D053`; las rutas QA; las dos composiciones (D-041); el calendario del 9 y el 10-dic.

## Ampliación del usuario (segundo mensaje, 3-dic)
- **(a) Puntos de guardado a los que hay que llegar:** ya existen checkpoints (`Checkpoint`, p. ej. N3-CP1) y se reanuda en el último nivel alcanzado (D-039 p. 5). Lo que cabe es **presentación**: una «estación de guardado» visible en los checkpoints actuales, con aviso en el HUD al activarla, sin cambiar la regla (≈0,5 día, solo escena y vista). Guardar en disco a mitad de nivel y elegir dónde guardar → backlog.
- **(b) Un arma distinta por física, dividida en 3 partes por nivel:** rehace D-051/D-053 (dispositivo único: 2 piezas en N1 y un núcleo en N2 y en N3). Cabe solo una **diferenciación visual** del dispositivo según la habilidad activa (el emisor ya cambia de color por habilidad, D-052). Las armas separadas con 3 partes cada una → backlog.
- **(c) Carga que se agota y obliga a buscar recargas:** es el mismo punto que la energía limitada (punto 2 de la propuesta). Al releer los argumentos de Codex de la ronda 1 (consumo repartido en `NetAbilities` y `SentinelNeutralized` sin jugador responsable), **lo retiro de antes del 8-dic y lo paso al backlog como primer prototipo después de la entrega**. Siempre con recuperación mínima garantizada, para que una combinación obligatoria no quede sin carga.
- **(d) Granada de un solo uso con 2 de 3 partes:** es un sistema nuevo (recogida parcial, uso único, efecto de área, red) → backlog. Para respetar el pilar, su función sería ambiental, por ejemplo un pulso de gravedad o de empuje en área que levante o despeje objetos, sin dañar al Centinela.
- **(e) Piezas que no se destruyen y reaparecen en otro sitio:** las posiciones aleatorias rompen el determinismo de las rutas QA y exigen sincronizar la semilla en Fusion. Cuando se haga, propongo un conjunto fijo de posiciones por pieza, elegido por época de reinicio. → backlog.

**Conclusión tras la ampliación:** la petición describe una versión 1.1 de FRACTURE con economía de recursos, armas modulares y progresión por jefes. Es buen material de diseño, pero en conjunto no cabe en 4 días sin poner en riesgo la entrega. Propongo **entregar el 10-dic con D-053 cerrado** y, antes del 8-dic, solo: (1) dificultad creciente por datos, (2) variedad visual con Tripo sobre rivales existentes, (3) estaciones de guardado visibles en los checkpoints actuales y (4) diferenciación visual del dispositivo por habilidad. Todo es presentación o datos, sin reglas nuevas. Después de la entrega: un documento de diseño D-058 completo (energía y recargas, armas en 3 partes y granada, salud y guardado, jefes) con prototipo de la energía en primer lugar.

## Preguntas para el usuario
1. ¿Se mantiene el pilar sin daño directo (con un arma de impulso o aturdimiento en el backlog) o se cambia el pilar del GDD?
2. ¿Aceptas entregar el 10-dic con solo los cambios de presentación y datos, y abrir D-058 completo (energía, armas en 3 partes, granada, guardado, jefes) justo después de la entrega? ¿O prefieres renegociar la fecha?
3. ¿Los «jefes» pueden ser, por ahora, los guardianes de pieza con aspecto de Tripo, dejando para después que el jefe entregue la habilidad?
