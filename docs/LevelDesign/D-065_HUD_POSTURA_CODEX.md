# D-065 — HUD de líneas finas: postura del respaldo D-061 (Codex de respaldo)

Escrita el 2026-12-07 sin leer la postura de Claude. Base: `HudPresenter`, `*View.cs`, `OfflineHudComposition`, `NetHud` y las escenas.

## Lo que hay hoy
- El HUD no es un prefab: está **copiado en 10 escenas** (N1–N3 y N1–N3_D058, Mision_Laboratorio, Sandbox_Laboratorio, Sandbox_Magnetismo y Sandbox_Viento), todas en Build Settings. `NetHud` está en 9 de ellas (todas salvo Sandbox_Laboratorio).
- `HudPresenter` y las vistas (`AbilitySlotView`, `EnergyHudView`, `PlayerStatusView`, `InventoryView`, `BossProgressionView`, `NexusHudView`, `ActionMessageView`, `NextStepView`…) reciben datos ya resueltos; no deciden reglas. Offline y Fusion usan **el mismo** `HudPresenter`: solo cambia quién lo alimenta.
- Hay piezas que se crean en ejecución, fuera de las escenas: `StaminaHudView` (su propio Canvas bajo la retícula) y el panel `Companero` de `NetHud` (arriba a la derecha, 330×74), que **ocupa la zona aprobada para los avisos de evento**.
- `ActionMessageView` es un solo canal para los resultados de acción, la historia, el dispositivo y «¡Emboscada!». Si se pone junto a la mira, los textos largos de historia taparían la puntería.

## 1. ¿Solo presentación? Sí, con una excepción acotada
Sin cambios en contratos, reglas, `[Networked]` ni la versión de red (sigue B7.15), y sin campos nuevos en los snapshots. La única lógica que se permite es de **enrutado visual** dentro de `HudPresenter`: mandar `ShowStory` y `ShowNotice` a una vista de avisos de evento (arriba a la derecha) y dejar en `_message` solo los avisos de acción (junto a la mira). Es presentación, pero cambia el código del presentador y necesita prueba EditMode.
**El minimapa triangular no es presentación**: necesita la geometría del nivel y las posiciones de los jugadores, más una cámara o un trazado 2D. Propongo dejarlo fuera de D-065. Como máximo, un cono decorativo que apunte al objetivo usando `ObjectiveMarkerView` y los datos que ya existen.

## 2. Referencias serializadas en 10 escenas
- **No editar las 10 escenas a mano ni el YAML con scripts de texto.** No borrar, renombrar ni cambiar de padre ningún GameObject con componentes referenciados por `HudPresenter`, `NetHud`, `OfflineHudComposition`, `NetCamouflageAdapter` o `NetGrenadeWorld` (estos dos últimos los buscan por `GetComponentsInChildren` bajo la raíz).
- Propuesta: **un tema (`HudTheme`, ScriptableObject) y un aplicador en ejecución (`HudLayoutApplier`)** que, en `Awake` del Canvas del HUD, busca las vistas **por tipo** y les fija anclas, posición, tamaño, colores, sprite de línea fina y tipografía. Así la disposición vive en un solo sitio y las 10 escenas quedan iguales salvo por un componente añadido (o ninguno, si lo invoca `HudPresenter.Awake`).
- Los elementos nuevos que solo decoran (marcos, segmentos, etiquetas de tecla) los crea el aplicador como hijos y no los referencia nadie más.
- Alternativa, si Claude prefiere que se vea en el Editor: una herramienta de Editor idempotente que aplique el mismo tema a las 10 escenas, con un informe de referencias antes y después.

## 3. 1P y 2P
Al compartir el presentador y las vistas, el tema se aplica igual en las dos composiciones. Lo propio de 2P: (a) recolocar `Companero` debajo de los avisos de evento, o dentro de la columna de abajo a la izquierda como «COMPAÑERO», nunca encima; (b) el cliente construye el HUD al aparecer, así que el aplicador debe correr también allí (en `Awake`, no ligado a la autoridad); (c) probar host y cliente a la vez.

## 4. Orden de capas (de más a menos valor) y qué recortar primero
1. Tema: paleta teal/rojo, línea de 1–2 px, tipografía y fondos translúcidos. Respetar los colores reservados: **naranja** para objetivos, **violeta** para la fractura y **rojo** para compuertas. El rojo del HUD solo indica alerta o agotamiento; la retícula válida deja el cian puro y pasa al teal del tema.
2. Reubicación por zonas (tabla aprobada) a 16:9, comprobada también a 16:10.
3. Columna de abajo a la izquierda: VIDA, ENERGÍA segmentada (una máscara de segmentos sobre el relleno actual de `EnergyHudView`) y RESISTENCIA (`StaminaHudView` puede quedarse bajo la mira y repetirse aquí).
4. Fila de poderes con tecla (1 Empuje, 2 Gravedad, 3 Magnetismo, 4 Viento, Q Escudo, G Granada), usando `AbilitySlotView` y `_additionalAbilities`, con Q y G en `PlayerShieldView` y `GrenadeView`.
5. Abajo a la derecha: arma, CARGA y 3 PARTES (`InventoryView`).
6. Arriba al centro: barra del jefe (`BossProgressionView` y `NexusHudView`).
7. Avisos de evento y de acción por separado (el enrutado del punto 1).
8. Minimapa: fuera, o el cono decorativo.
**Recortar en este orden:** 8 → 7 (todo sigue por `_message`, centrado bajo la mira) → 6 → 5 → la segmentación de 3. Las capas 1 y 2 son el mínimo que justifica D-065.

## 5. Pruebas
- EditMode completo y una prueba nueva que, para **cada escena de Build Settings con `HudPresenter`**, cargue la escena, aplique el tema y compruebe que ninguna referencia serializada del HUD es nula, que las zonas no se solapan a 1920×1080, 1280×720 y 1680×1050, y que ningún elemento nuevo tiene `raycastTarget`.
- Player: N1–N3 en 1P y 2P (host + cliente), con capturas por zona; NEXUS con la barra del jefe; emboscada (el aviso aparece donde toca); cápsula llena; partes 0–3.
- `FpsProbe` sin caída frente a la build anterior (vigilar los TMP nuevos y la reconstrucción del Canvas en cada fotograma: los segmentos deben ser estáticos y solo cambiar `fillAmount` o colores).
- Revisión cruzada D-061 del diff y prueba manual del usuario: legibilidad.

## 6. Salida segura si no llega al 8-dic
Trabajo en una rama propia, integrando una unidad por capa ya revisada. El tema lleva un interruptor (`HudTheme` nulo o `Legacy` = no tocar nada) y, como el aplicador no modifica las escenas, desactivarlo devuelve el HUD actual intacto. **Corte: 8-dic a las 12:00.** Si las capas 1 y 2 no están en verde en 1P y 2P, D-065 no entra y se entrega el HUD actual; nada a medias en `main`.

## 7. Riesgos
- Romper referencias o la búsqueda por tipo en `NetCamouflageAdapter` o `NetGrenadeWorld`, con fallos que solo se ven en 2P: es el mayor riesgo y es lo que el aplicador en ejecución evita.
- Las líneas finas se leen mal a 720p o sobre escenas claras (N3): mínimo 2 px de grosor y un fondo oscuro con un 35–45 % de opacidad.
- Textos largos en español (`NextStepView`, historia) que no caben en la zona de arriba a la izquierda: limitar el ancho y activar el ajuste de línea.
- Confusión de colores con los reservados, sobre todo el rojo de alerta frente al rojo de compuertas.
- El tiempo: dos días con regresión 1P/2P. La congelación de contenido del 8-dic aplica; D-065 necesita una entrada en `DECISIONES` aprobada por el usuario.
- Identidad: se toma solo la técnica de la referencia; nada de nombres, iconos ni logos del juego original.

## Coincidencias y discrepancias (tras leer la postura de Claude)
**Coincidimos en:** que sea solo presentación, sin versión de red nueva; una sola fuente de estilo en un ScriptableObject; no borrar ni recrear componentes enlazados; capas probadas en 1P y 2P con el minimapa como primer recorte; que `NetHud` aplique el estilo al panel `Companero`; la revisión D-061 por capa; que la salida segura sea el HUD actual; y respetar los colores reservados.
**Discrepancias:**
- **Dónde se aplica.** Claude: herramienta de Editor solo en las 3 escenas D058. Yo: un aplicador en ejecución, sin cambios de escena, para que las 10 escenas de Build Settings queden coherentes (N1–N3 antiguas y sandboxes incluidas) y para que la salida sea un interruptor y no una reversión. Si gana la herramienta de Editor, al menos debe correr la misma prueba de referencias en las 10 escenas. Además, `Sala_Prueba_Red` **no** contiene `HudPresenter` según el grep, así que no hace falta tratarla.
- **Avisos.** Claude no separa los avisos de acción de los de evento. Hoy los dos salen por `_message` (`ActionMessageView`), así que la tabla aprobada exige un pequeño enrutado en `HudPresenter` (historia y emboscada arriba a la derecha). Si no se hace, los textos de historia acabarían junto a la mira.
- **Rojo para «activo».** Claude usa el rojo `#E63946` para alerta, activo y daño. Propongo que el poder activo se marque con teal brillante o con el marco, y dejar el rojo solo para alerta, daño o agotamiento, para no diluir el rojo de compuertas.
- **Minimapa.** Claude lo deja opcional al final; yo lo saco de D-065 (como mucho, un cono decorativo), porque necesita datos de nivel y de posición que hoy no llegan al HUD.
- **Hora de corte.** Claude: 8-dic a las 20:00, y lo integrado y coherente puede quedarse. Yo: 8-dic a las 12:00, con las capas 1 y 2 (tema y reubicación) como mínimo indivisible. Un HUD mitad nuevo y mitad viejo es peor que el actual, y la tarde del 8 hace falta para la regresión 1P/2P.
- **Pruebas.** Añado a las de Claude la comprobación de solapes entre zonas a 16:10, la de que ningún elemento nuevo tenga `raycastTarget`, y `FpsProbe` frente a la build anterior.
- **Escudo.** Claude pone una barra ESCUDO en la columna. Yo solo pondría la ranura Q, salvo que `PlayerShieldView` ya publique una carga que mostrar. Es un detalle menor y se decide al implementar.
