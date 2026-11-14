# D-038 · Postura de Claude (escrita antes de leer la de Codex)

**Recomendación: mantener las dos composiciones para la entrega del 10-dic (D-039 p. 6, rama «si falla») y no migrar ahora. Conservar el prototipo en su rama y repetir la decisión tras el 10-dic, como preveía D-038 originalmente.**

## Motivos

1. **El criterio de rendimiento acordado no se cumple.** El p95 de Single es el 110,9–112,3 % del individual offline en las tres muestras. El margen es pequeño y la causa está identificada: +0,098 ms/frame del runner de Fusion, intrínsecos, y unos +0,04 ms recortables. Aun así, el criterio se fijó antes de medir, y aprobar «casi» sería rebajarlo a posteriori.
2. **No hay evidencia completa de equivalencia.** Todo lo medido coincide (239 PASA, 0 FALLA), pero quedan 12 subfilas sin evidencia y falta el recorrido continuo de la misión. Según las propias tolerancias, una fila sin evidencia impide aprobar.
3. **Migrar cambia el individual del MVP aprobado.** Las 8 diferencias conocidas (cápsula 2/0,5 en vez de 1,8/0,35, altura de los rayos del Centinela, 3 s de gracia tras R completo, gravedad durante el derribo, altura de la pose) pasarían al individual. Unificar es deseable, pero eso es un cambio de juego que exige su propia validación (A1–A15, F4, prueba del usuario: D-038 p. 4). Esa validación no cabe en el calendario de D-039 sin quitar tiempo a N1–N3 (control del 20-nov).
4. **El coste de mantener dos composiciones está acotado.** La lógica pura ya es común (por eso coinciden 239 magnitudes). D-039 p. 6 ya obliga a que las habilidades nuevas funcionen en las dos. El riesgo de divergencia futura se cubre reutilizando este arnés de equivalencia como regresión de cada mecánica nueva (magnetismo, viento).

## Lo que sí demuestra la prueba (a favor de migrar más adelante)

Single arranca sin red (0 sockets; el Host abre 5), sin errores, con entrada +0,85 s, ≥ 820 FPS, ciclos limpios (0 objetos, memoria estable) y comportamiento idéntico en todo lo medido. Es técnicamente viable. Tras el 10-dic se puede retomar con:
(a) los recortes de ~0,04 ms (registro `[HUD]` por segundo, `OnGUI` del panel, `Update` por objeto) y una nueva medición con el mismo criterio;
(b) las 12 filas restantes y la comparación Single frente a Host 1P;
(c) la decisión de diseño sobre unificar cápsula, rayos y gracia en una dirección u otra.

## Pregunta al usuario

¿Mantener las dos composiciones (recomendado) o migrar a Single, aceptando el p95 del 111–112 % y el cambio de juego del individual?
