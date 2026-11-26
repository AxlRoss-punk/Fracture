# Guía de estilo y paleta por nivel — F5-10.a (D-049)

Base: GDD v1.0 §3, §9 y §11. Ciencia ficción seria y estilizada, sin hiperrealismo. Parte de `TEMATICA_NIVELES_POSTURAS.md` con las correcciones de Codex que Claude aceptó. Es dirección visual: **no cambia reglas, datos, colisiones ni física.**

## 1. Reglas comunes (prioridad sobre cualquier acento)
1. **Legibilidad primero** (§9): la decoración no tapa rutas, objetivos, Centinelas, rejillas de viento ni la banda alta de NEXUS, y no corta líneas de visión de las soluciones.
2. **Sin reglas falsas:**
   - nada de marcas de masa (kg);
   - ni signos ± ni polaridades;
   - ni rieles nuevos (solo se embellecen los `Carriles_Deslizantes` reales de N3);
   - ni flechas de corriente que sugieran que el viento mueve jugadores;
   - ni destellos rojos de «daño» sobre enemigos o jugadores;
   - el aspecto metálico no indica por sí solo qué responde al magnetismo: lo indica la señal existente (`MagnetismSignView`).
3. **Colores reservados al juego**: la decoración no los usa con la misma saturación ni emisión:

   | Uso | Color actual | Material |
   |---|---|---|
   | Objeto manipulable | azul eléctrico (0,10; 0,55; 1,00) | `M_Manipulable` |
   | Ojo del Centinela | cian emisivo (0,4; 1,6; 2,0) | `M_Centinela_Visor` |
   | Objetivo/estabilizador/baliza | naranja (1,00; 0,55; 0,10) | `M_Estabilizador_Panel`, `M_Baliza` |
   | Peligro (foso, compuerta) | rojo (0,90; 0,15; 0,10) | `M_FosoFondo`, `M_Compuerta` |
   | Alerta | ámbar (0,95; 0,65; 0,05) | `M_Alerta` |

   El acento de cada nivel es **ambiental** (luz, paredes, utilería lejana) y siempre más oscuro o menos saturado que estos colores. Esto no basta por sí solo: en la **imagen final**, con luz y posprocesado, la decoración debe distinguirse de las señales. Se revisa sobre todo el cobre frente a los objetivos, el rojo ambiental frente a los peligros y las franjas del Guardián frente a los objetivos. Si se confunden, se cambia el acento decorativo, nunca la señal.
4. **Las señales de habilidad son iguales en los tres niveles** (F5-10.e). El acento del nivel nunca identifica una habilidad.
5. **Solo lo puramente visual es local:** la decoración no lleva collider en zonas transitables ni `Rigidbody`. Todo lo decorativo se agrupa bajo `Decoracion_F5-10` en cada escena, con capa `Default` y los colliders quitados.
6. **Coste:**
   - luces en tiempo real: techo provisional de 1 direccional más 4–6 puntuales por sala, sin sombras salvo la direccional; se prefiere la iluminación horneada si no altera los objetos dinámicos;
   - emisivos en lugar de luces siempre que se pueda;
   - partículas escasas;
   - nada de transparencias grandes ni volúmenes.
   - Objetivo: FPS b/c sigue en PASA en la build (F5-10.f).
7. **Posprocesado URP:** un `Volume` global por escena con un perfil propio por nivel (`Assets/Settings/Volumes/VP_N1|N2|N3.asset`):
   - tonemapping ACES;
   - bloom moderado (umbral ≥ 1, para que solo brillen los emisivos);
   - ajustes de color;
   - viñeta suave (≤ 0,25).
   - Ni desenfoque de movimiento, ni profundidad de campo, ni grano fuerte.

## 2. Paleta común (GDD §11)
Negro grafito `#14161A`, gris acero `#3A3D44`, gris claro `#8C9099`, azul eléctrico (solo en objetos manipulables), violeta `#6B4FA0` como color de las fracturas y de NEXUS, más los colores de alerta de la tabla.

## 3. Por nivel

| | N1 «El Experimento» | N2 «Campo Magnético» | N3 «Acceso al Núcleo» |
|---|---|---|---|
| Escenario | Laboratorio de ensayo dañado | Sala industrial de bobinas, pasarelas | Conductos de ventilación y núcleo de NEXUS |
| Superficies | Paneles blancos y gris claro (`#C9CED6`); suelo gris medio con juntas | Acero oscuro y metal cepillado (metálico 0,7), placas remachadas | Grafito casi negro, metálico mate |
| Acento ambiental | Azul frío **en luz** (luz 6500–8000 K, tiras emisivas azul pálido `#7FB2E5` débiles) | Naranja cobre **desaturado** (`#9A5A2E`, sin emisión fuerte) en bobinas y franjas; luz cálida 3500 K | Rojo oscuro (`#5A1418`) y violeta (`#6B4FA0`) en tiras emisivas bajas y en el núcleo |
| Luz | Clara y uniforme; ambiente alto; 1–2 luces de emergencia ámbar tenues | Contraste medio; luces cenitales cálidas sobre las pasarelas | Baja y contrastada; el núcleo como fuente principal; niebla lineal suave |
| Utilería (primitivas) | Bancos de ensayo, columnas, paneles caídos sin collider, pantallas emisivas | Bobinas modulares (cilindros y anillos), vigas y pasarelas visuales fuera de ruta | Turbinas y aspas fijas en los muros, conductos, rejillas decorativas solo fuera de las rejillas reales |
| Posprocesado | Exposición neutra, viñeta 0,15 | Temperatura +10, contraste +10, viñeta 0,2 | Temperatura −10, saturación −10, viñeta 0,25; bloom algo mayor para el núcleo |
| Evitar | Marcas de kg y rieles en el suelo | ± y bandas de polaridad; naranja emisivo como el de los objetivos | Flechas de corriente hacia los jugadores; tapar la banda alta o las rejillas |

## 4. Modelos de Tripo (F5-10.c)
Es un **piloto, no una dependencia de la entrega**:
- primero el Centinela completo;
- el Guardián y el NEXUS solo si el piloto sale bien y el usuario lo aprueba;
- se exigen silueta compatible con el collider y escala y coste en triángulos medidos;
- si una malla requiere mucha reparación, se regenera o se usa una carcasa de primitivas.

- **Centinela:** robot flotante sin piernas, carcasa gris grafito y ojo cian. El ojo conserva `M_Centinela_Visor`.
- **Guardián:** más grande, gris oscuro con franjas naranjas. Las franjas son mate o de emisión baja, para no confundirse con los objetivos.
- **NEXUS:** carcasa decorativa con violeta y rojo según la fase que ya existe. No tapa las rejillas ni la banda alta.
- **Todos:**
  - malla visual hija sin collider;
  - los colliders, masas y datos existentes no cambian;
  - se sustituye el material de Tripo por uno propio de URP/Lit con la textura base, para controlar emisión y brillo.

## 5. Verificación por nivel
Tras **cada lote visual**:
- EditMode;
- humo 1P/2P del nivel;
- recorrido observado que compruebe lectura y colisiones en 1P y 2P;
- capturas del antes y el después desde los mismos puntos de vista (`QA_Salida/F5-10/<nivel>/`).

Al cierre (F5-10.f), FPS b/c en la build.
