# D-065 — HUD de líneas finas (postura de Claude, 07-dic)

## Petición del usuario
Tras aprobar los 3 bocetos de disposición, el usuario pide hacer el HUD «de este estilo» (capturas de referencia: HUD técnico de líneas finas, barras segmentadas teal/rojo en las esquinas, fila de poderes con tecla, avisos junto a la mira, minimapa triangular). Acepta el riesgo de empezar antes de la entrega del 10-dic («voy a arriesgar»). Se toma la **técnica**, no el HUD, los nombres ni los logos del juego de referencia.

## Estado actual
- HUD uGUI dentro de cada escena (`HudPresenter` + vistas `EnergyHudView`, `AbilitySlotView`, `PlayerHealthView`, `PlayerShieldView`, `StaminaHudView`, `InventoryView`, `ActionMessageView`, `BossProgressionView`, `NexusHudView`, `ObjectiveMarkerView`…), compuesto por `OfflineHudComposition` (1P) y `NetHud` (2P, que además construye el panel del compañero por código).
- El HUD está repetido en 10 escenas; las de entrega son las 3 `D058` (N1–N3), además del menú.

## Propuesta
1. **Solo presentación.** No cambian reglas, datos, eventos, contratos ni estado de red (sin versión de red nueva). Las vistas siguen recibiendo los mismos snapshots.
2. **Una sola fuente de estilo:** `HudStyle` (ScriptableObject con colores, grosores, tipografía y anclajes por zona) y una herramienta de editor idempotente `HudLayoutD065` que recoloca y reviste los objetos existentes del Canvas. Se aplica a las 3 escenas D058 (y a `Sala_Prueba_Red` si la usa 2P). Las demás escenas no se tocan. Si una vista necesita un elemento nuevo (p. ej. segmentos de barra), se añade como componente de presentación aparte (`SegmentedBarView`) que lee el mismo `Image.fillAmount`/valor.
3. **Disposición** (bocetos aprobados):
   | Zona | Contenido |
   |---|---|
   | Arriba izquierda | Nivel, objetivo (naranja reservado) y, al final y opcional, minimapa triangular |
   | Arriba centro | Barra del jefe (solo en la pelea) |
   | Arriba derecha | Avisos de evento y panel del compañero (2P) |
   | Junto a la mira | Avisos de acción y resistencia (ya existe bajo la mira) |
   | Abajo izquierda | VIDA (rojo < 40), ENERGÍA segmentada, ESCUDO, fila de poderes 1–4, Q, G con la tecla; activo en rojo, bloqueado atenuado |
   | Abajo derecha | Arma activa, CARGA y las 3 PARTES |
4. **Paleta:** teal `#2EC4B6` para el trazo y los valores normales, rojo `#E63946` para alerta, activo y daño, blanco roto para el texto y fondos grafito translúcidos. Se mantienen los colores reservados: naranja = objetivos, violeta = fractura, rojo de compuertas. Una tipografía técnica con licencia libre (OFL), o la actual si no da tiempo.
5. **Capas, cada una probada en 1P y 2P antes de la siguiente:** a) vida, energía, escudo y resistencia; b) poderes, arma y partes; c) objetivo, avisos y compañero; d) jefe/NEXUS; e) minimapa (opcional, se recorta primero).
6. **Pruebas por capa:** EditMode completo; capturas de N1–N3 a 1920×1080 y 1280×720; recorrido 1P y 2P (host + cliente) comprobando que cada valor cambia igual que antes.
7. **Revisión:** D-061 (Codex ausente hasta el 10-dic); cada capa se integra en `main` solo con APROBADO. Codex revisará en lote al volver.
8. **Salida segura:** si el 8-dic a las 20:00 el HUD nuevo no está completo y en verde en 1P y 2P, la entrega sale con el HUD actual (se revierten las capas integradas o se dejan en la rama) y el trabajo sigue tras el 10-dic. Lo ya integrado y en verde puede quedarse si es coherente por sí solo.

## Riesgos
- Las vistas tienen referencias serializadas en cada escena, y mover objetos puede romper enlaces. Mitigación: la herramienta solo cambia `RectTransform`, colores, sprites y fuentes, y nunca borra ni recrea componentes enlazados; tras aplicarla, una prueba EditMode comprueba que todas las referencias de `HudPresenter` y de las vistas siguen asignadas.
- `NetHud` construye el panel del compañero por código, así que su estilo se aplica allí leyendo `HudStyle`.
- Tiempo: la prioridad sigue siendo la prueba manual del usuario de D-063/D-064 y los enemigos Tripo. El HUD no bloquea la entrega.
