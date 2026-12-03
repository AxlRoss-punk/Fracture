# D-053 (propuesta v2) — Conseguir las piezas del arma: un pequeño reto por pieza

**Petición del usuario (3-dic, chat), dos mensajes:**
1. «los objetos para recolectar y formar el arma son demasiado fáciles de recolectar». Ante las opciones eligió «Combinar esconder + habilidades».
2. «lejos de que este escondido o no, quiero q conseguirlas sea un poco mas complicado… en los escenarios solo aumentaste mas murallas y nada mas… busca como hacerlo mas entretenido y no sea tan plano».

La v1 (solo esconder y tapar con una caja) queda **descartada**.

**Modifica:** D-051 p. 2 («alcanzables caminando, E, sin habilidades ni combate»). Congelación al cierre del 8-dic (D-052).

## Referencias consultadas (web, 3-dic)
- **Half-Life 2 (pistola de gravedad):** el espacio enseña la herramienta sin texto; la primera zona es segura y llena de objetos para probarla; un mismo mecanismo sirve para moverse y para resolver.
- **Nintendo, «enseñar → poner a prueba → giro»** (kishōtenketsu): cada idea se presenta sola, luego se exige y al final se le da una vuelta.
- **Portal 2:** la altura y el recorrido en tres dimensiones hacen la sala interesante; el escenario señala qué importa y el jugador deduce cómo se relaciona.
- **Control (Remedy):** sin recados («fetch quests»); los puzles nacen del poder y del lugar donde están.

## Diagnóstico
Hoy las cuatro piezas están en el suelo, a 4–5 m de la aparición. Las zonas iniciales son llanas: suelo a y=0 y paredes. Recoger es un recado, no un reto.

## Postura de Claude: cada pieza en altura, ganada con lo que ya tienes
Principio: **la pieza nueva se consigue usando la habilidad anterior, y se sube de altura.** Así cada zona inicial gana verticalidad (plataformas, repisas y pasarelas estáticas) y no solo paredes. Datos del jugador: salto 1,2 m; caja estándar ~1 m.

| Pieza | Reto (≈1–2 min) | Qué enseña o exige |
|---|---|---|
| **N1 · Componente A → Empuje** | En una pasarela a ~1,8 m. Se sube con 3–4 saltos sobre plataformas y cajas fijas (parkour corto). | Verticalidad sin habilidades: aún no hay arma |
| **N1 · Componente B → Gravedad** | En una repisa a ~2,1 m, fuera del alcance del salto. Hay que **empujar una caja** hasta debajo, subirse y saltar. Giro: la caja empieza en un sitio del que hay que sacarla primero. | Primer uso real del empuje |
| **N2 · Núcleo magnético** | En lo alto (~2,2 m). La caja que sirve de escalón está **arriba, en un estante** a ~2,5 m. Hay que bajarla (empuje desde abajo o gravedad), llevarla bajo la repisa y subir. | Empuje + gravedad en orden |
| **N3 · Núcleo de viento** | Repisa a ~3 m: hacen falta **dos cajas apiladas**. Una se coloca empujando; la segunda, con carga magnética, se **atrae encima de la primera con magnetismo**. Gravedad como ayuda. En cooperativo, uno sostiene y el otro sube. | Combinación de las tres (giro final) |

**Cambio de reglas mínimo, solo de datos:** en N1, A deja de ser «requerida» y concede Empuje al recogerla; B sigue «requerida» y completa el ensamblaje con Gravedad. Así el reto de B puede pedir empuje. No hace falta código nuevo: `IsPieceGranted` ya concede las piezas no requeridas (`DeviceAssemblyState.cs:156`). Se ajustan los textos.

**Lo que no cambia:** sin daño directo, sin enemigos en las zonas iniciales, sin salas nuevas (se modifican las Z1 existentes), mismo contrato Offline/Fusion de recogida, mismos reinicio y herencia. Siempre resoluble en solitario.

**Seguridad del recorrido:**
- Las cajas-escalón usan `BodyRecovery` y vuelven a su origen si se atascan o caen.
- Ningún escalón deja al jugador atrapado arriba.
- Si cae desde la altura, cae en suelo de Z1, sin foso.

## Riesgos
- **Fusion:** estar de pie sobre una caja simulada por el host desde el cliente puede dar tirones. La caja-escalón se queda quieta y se sube cuando ya está apoyada; hay que probarlo en cliente.
- **N3, apilar con magnetismo:** es el más arriesgado (física). **Alternativa más segura para N3:** dos cajas que se empujan a escalones fijos de alturas distintas (1 m y 2 m), con gravedad para subir la segunda.
- **QA:** el prólogo de equivalencia recoge las piezas de N1 caminando por una ruta fija. Hay que adaptarlo (puntos de paso o teletransporte de prueba) y añadir un recorrido real por pieza.

## Calendario y recorte
- 4–5 dic: N1 (A y B) y N2.
- 6 dic: N3.
- 7 dic: correcciones y pruebas.
- 8 dic: regresión y build c9.

Orden de recorte si no da tiempo: N3 pasa a la versión segura → N3 vuelve al núcleo actual → N2 vuelve al actual. N1 es lo mínimo que se entrega.

## Consolidado tras la postura de Codex (3-dic)
Claude acepta las correcciones de Codex:
- **Pies siempre sobre apoyos estáticos:** las cajas son herramientas, nunca suelo. Así se evitan los tirones del cliente en Fusion y el apilamiento.
- **Regla nueva en lugar de «A no requerida»:** ambas piezas siguen requeridas. Se añade un dato por pieza, «concede su habilidad al recogerla», separado de «necesaria para ensamblar». Es un cambio de código pequeño que escribe Codex, con pruebas de HUD, R completo, herencia y entrada tardía.
- **Una acción distinta por pieza** (las propuestas de Codex):
  - **N1/A:** puesto elevado con escalones, un cruce en diagonal y la elección de ruta.
  - **N1/B:** una caja tapa el acceso a una escalera fija. Se aparta empujándola desde dos ángulos.
  - **N2:** una caja está retenida por un reborde. Gravedad para superarlo y empuje para sacarla; eso abre la pasarela al núcleo.
  - **N3:** un cuerpo cargado obstruye una rampa. Se atrae con magnetismo hacia una cuna lateral, y elevarlo con gravedad ayuda.
- **Sin posiciones interiores irrecuperables:** cada caja tapón se puede alcanzar y disparar desde varias caras.

## v3 (3-dic) — el usuario pide «más difícil, más acción y otros retos»
El usuario no aprobó el consolidado. Pidió **más dificultad, más acción (presión del Centinela o tiempo) y otros retos**.

Propuesta v3 de Claude:
- **Sin mecánicas nuevas de código.** La presión viene del **Centinela existente** (D-042 ya permite varios por escena, en Offline y Fusion). No hay contrarreloj nueva: un temporizador sería código y red nuevos a 5 días de la congelación.
- **Fantasía central desde el primer minuto:** la primera pieza con habilidad se gana **neutralizando a un Centinela con el entorno**.

| Pieza | Reto v3 | Acción y dificultad |
|---|---|---|
| **N1/A → Empuje** | Un Centinela patrulla la zona baja. A está en un puesto elevado al que se llega por una ruta de escalones y pasarelas estáticas, cruzando su campo de visión en dos puntos. | Sigilo y elección de momento, sin arma. Si te derriba, vuelves al checkpoint (R corto) y conservas lo recogido. |
| **N1/B → Gravedad** | B está en una jaula elevada. El mismo Centinela la vigila desde un paso estrecho. Hay que **derribarlo con una caja empujada** (o tirarlo a un foso poco profundo) y después apartar esa caja de la escalera fija para subir. | Primer «disparas al mundo»: neutralizar y despejar. Exige puntería y posición. |
| **N2 · Núcleo magnético** | El núcleo está en una pasarela. El acceso lo tapa una caja retenida por un reborde (gravedad para elevarla, empuje para sacarla). Un Centinela patrulla y te persigue si te ve. Se puede neutralizar antes con la misma caja o con otra (gravedad + empuje). | Dos tareas bajo presión, en el orden que elijas. |
| **N3 · Núcleo de viento** | Un bloque cargado tapa la rampa al núcleo. Se atrae con magnetismo hacia una cuna lateral. **Giro:** dos Centinelas (uno patrulla y otro se activa al acercarse a la rampa) obligan a usar el bloque o la caja cercana para derribar a uno, y gravedad + empuje para el otro. | Combinación de las tres habilidades con presión real. |

**Se mantiene del consolidado:**
- Los pies siempre van sobre geometría estática y las cajas son herramientas.
- El dato nuevo «concede su habilidad al recogerla» se añade sin quitar «requerida».
- Ninguna caja queda en una posición interior irrecuperable.
- Todo es resoluble en solitario.

**Riesgos nuevos:**
- Hay Centinelas en zonas que eran seguras: hay que revisar las apariciones, la entrada tardía (aparecer lejos de su patrulla) y el NavMesh de las Z1.
- La activación por proximidad de N3 reutiliza la de S2 en NEXUS (D-046). Si no se puede reutilizar tal cual, N3 se queda con un solo Centinela.
- Plazo: N1 el 4-dic, N2 el 5, N3 el 6, correcciones el 7, regresión y build c9 el 8.
- Recorte: N3 → N2 → solo N1.

### v3 consolidada tras la postura de Codex
Claude acepta las correcciones de Codex:
- **N3 sin segundo Centinela activado por proximidad.** S2 sigue siendo de NEXUS. En su lugar se usa la **adhesión magnética** para inmovilizar al guardia, lo que da una ventana de tiempo dentro de la mecánica existente.
- **La pieza no se consigue con una carrera suicida.** El acceso siempre exige manipular una caja o un bloque, de modo que morir no deja ningún atajo.
- **Dos rutas en A:** una corta y expuesta, y otra larga con buenas coberturas. Retirada posible en todo momento.
- **B nunca depende de un único tiro irrecuperable:** la caja se puede recuperar y hay varias posiciones de tiro.
- **Protección espacial** en la aparición, el checkpoint y la entrada tardía.
- **Sin temporizador** en esta entrega; queda como propuesta posterior.
- **Plazo:** N1 completo el 4-dic, N2 y N3 hasta el 6, correcciones y regresión el 7 y 8.
