# F5-10 — Zona de guerra: desgaste e identidad por nivel (propuesta de Claude, 2026-12-01)

**Pedido del usuario (2026-12-01):** «los escenarios, aunque sus colores son diferentes, me dan la sensación de que son el mismo; además no se ven tan caóticos: se supone que es una zona de guerra y las áreas y espacios se ven muy limpios, prolijos. Tenía una idea de que las escenas estén ambientadas en referencias a los niveles y físicas según tipo de juego, y que haya desgastes y perforaciones en las paredes por las armas y explosiones, cosas así».

**Marco:** D-049 (pase visual hasta el 3-dic; producción cerrada el 1-dic) y `GUIA_ESTILO_F5-10.md`. Solo cambia la imagen: **sin tocar colisiones, física, datos ni reglas**. Sin modelos de terceros: todo se hace con primitivas o ProBuilder, texturas generadas por código y, si el usuario quiere, piezas de Tripo.

## 1. Diagnóstico
- Los tres niveles comparten la misma caja: suelo, paredes y techo lisos con la misma iluminación plana, y solo cambia el tono. La silueta y la utilería no cuentan qué pasó en cada sitio.
- No hay rastro de violencia: ni suciedad, ni grietas, ni quemaduras, ni escombros, ni humo, ni luces averiadas.

## 2. Kit común «zona de guerra» (sirve a los tres niveles)
1. **Suciedad en todos los materiales de pared y suelo:** textura de detalle generada por código (manchas, chorreones, polvo en las esquinas), usando el mapa de detalle de URP/Lit. Es lo que más reduce el aspecto «limpio».
2. **Perforaciones y marcas** como quads opacos con recorte alfa, pegados a la pared y sin collider: ráfagas de impactos de bala, cráteres de explosión con hollín radial, grietas y quemaduras. Las texturas se generan por código. Son marcas **de antes**: los disparos del jugador no dejan agujeros, así que no prometen daño directo.
3. **Brechas falsas:** placas con borde dentado y varillas o cables a la vista, montadas sobre la pared sin abrirla, así que la colisión no cambia.
4. **Escombros y destrozo** solo en esquinas y bordes fuera de las rutas: cascotes, paneles de techo caídos, mobiliario volcado y barricadas improvisadas. Sin collider y nunca en zonas transitables ni tapando soluciones. Los colores de las cajas manipulables, de los objetivos y del peligro siguen reservados.
5. **Atmósfera:** niebla URP ligera, algunas luces que parpadean (un script barato que solo cambia la intensidad, máximo 1–2 por sala), columnas de humo y brasas con pocas partículas.

## 3. Identidad por nivel (ligada a su física)
| Nivel | Qué pasó aquí | Rasgos propios |
|---|---|---|
| **N1 «El Experimento»** (empuje) | Laboratorio de pruebas cinéticas arrasado por el experimento fallido | Vitrinas y mamparas de prueba reventadas **hacia fuera**, cráteres de impacto con grietas radiales (la huella del empuje), maniquíes de prueba y mesas volcadas, papeles por el suelo, cinta de cuarentena, luz fluorescente fría que parpadea |
| **N2 «Campo Magnético»** (magnetismo) | Planta de electroimanes en fallo | Chatarra retorcida pegada en lo alto de las paredes y en las bobinas, siempre lejos del alcance (decorativa y sin aspecto de pieza usable), cables arrancados colgando con chispas, quemaduras eléctricas negras, paneles doblados hacia las bobinas, luz violeta inestable |
| **N3 «Acceso al Núcleo»** (viento) | Conductos de ventilación reventados camino del núcleo | Aspas de turbina partidas incrustadas en las paredes, chapas arrancadas y dobladas en el sentido del flujo, tuberías con fugas de vapor, polvo en suspensión, grietas que dejan ver el resplandor de NEXUS al final |

**Silueta distinta sin tocar la colisión:** estructura decorativa solo en altura o detrás de los límites: techo bajo con conductos y cristal en N1, nave alta con bobinas colgando en N2 y costillas de conducto cilíndrico en N3.

## 4. Riesgos y controles
- **Legibilidad (guía §1):** nada tapa rutas, objetivos, Centinelas, rejillas de viento ni NEXUS. Se revisa con capturas fijas por sala.
- **Reglas falsas:** las marcas no siguen al jugador, la chatarra de N2 está fuera de alcance y no se parece a las piezas magnéticas, y el polvo de N3 no traza flechas sobre la ruta del jugador.
- **Coste:** quads opacos con recorte (no transparencias grandes), partículas escasas y luces dentro del techo de la guía. FPS b/c debe seguir en PASA el 2-dic.
- **Red:** todo es local y estático en la escena; no hay nada en red.

## 5. Orden y recorte (hoy, 1-dic; regresión el 2-dic)
1. Kit común: texturas generadas, prefabs de marcas, brechas, escombros, luz parpadeante y humo.
2. N1 → humo 1P/2P. 3. N2 → humo. 4. N3 → humo.
5. 2-dic: F5-10.f (regresión, FPS b/c y capturas) y revisión final de Codex.

**Si falta tiempo:** primero los puntos 1, 2 y 4 del kit (suciedad, marcas y escombros) en los tres niveles; después los rasgos propios de cada nivel y la silueta.

**Reparto:** Codex escribe el generador de texturas (Editor) y el script de parpadeo, con pruebas EditMode. Claude compone las escenas en Unity, prueba y hace las capturas. El usuario puede aportar piezas de Tripo (turbina rota, bobina dañada) si le da tiempo; si no, se usan primitivas.

## 6. Postura de Codex (20 785 tokens; texto completo en `QA_Salida/Codex/visual/F5-10_desgaste_postura.md`) y versión conjunta
Codex coincide en el diagnóstico y en las formas de cada nivel, y recomienda «un pase acotado de identidad por nivel y desgaste localizado, sin atmósfera animada ni herramientas nuevas». Diferencias que Claude **acepta**:
- **Orden inverso:** primero una composición reconocible por nivel (silueta y destrucción propia de su física); después, un desgaste mínimo compartido.
- **Desgaste localizado,** no suciedad uniforme en todos los materiales (si no, los niveles vuelven a parecer iguales).
- **N2 con cobre desaturado y luz cálida,** no violeta (el violeta es el acento de NEXUS).
- **N3:** resplandor sobre superficies cerradas, sin grietas luminosas que parezcan objetivos o pasos.
- **Marcas y brechas** con una separación mínima de la pared (sin parpadeo) y cavidades visualmente cerradas, que no parezcan atravesables.
- **Atmósfera recortada:** fuera el humo, las brasas y el parpadeo; como mucho, niebla suave en N3. Fuera ProBuilder y los generadores reutilizables: las texturas se preparan una vez y Tripo no condiciona el cierre.
- **Validación:** además de capturas, recorrido observado 1P/2P por nivel y humo 1P/2P por lote; FPS b/c el 2-dic.
