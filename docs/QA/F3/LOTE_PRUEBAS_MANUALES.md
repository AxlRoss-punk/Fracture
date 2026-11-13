# Lote de pruebas manuales aplazadas (D-027; decisión del usuario 2026-11-11)

Las pruebas manuales se hacen juntas al cierre de F3. Cada fila nueva se añade aquí al aplazarla; el resultado se anota en el acta de su tarea.

| ID | Origen | Prueba (≈ duración) | Cómo | Estado |
|---|---|---|---|---|
| P-28 | F2-07 | Foco: Esc, Alt+Tab, volver y clic en Game; sin movimiento ni E/R fantasma (1 min) | `Mision_Laboratorio` en Play; Esc, Alt+Tab, volver, clic en Game, comprobar que el jugador no se mueve solo | Pendiente |
| F3-A | F3-03 | Crear y unirse a una partida de 2 (host y cliente entran en la misma sala) | Dos instancias (o dos equipos) | Pendiente |
| F3-B | F3-04 | Ambos ven los movimientos del otro sin desincronización grave | Dos instancias | Pendiente |
| F3-C | F3-05/06 | Mismo resultado físico final, objetivos y victoria comunes; reinicio con R 4 s por cualquiera (P-012); entrada tardía (P-013); salida del cliente y del host (D-014) | Dos instancias | Pendiente |
| F3-D | F3-07 | Latencia anotada en partida real de 2 clientes | Dos instancias/equipos | Pendiente |

Tras cada prueba: anotar fecha, build/commit, resultado y evidencia en el acta; los fallos abren una tarea de corrección.

**Actualización 2026-11-12:** F3-A a F3-D se unifican en `GUIA_PRUEBA_DOS_EQUIPOS.md` (8 pruebas + latencia), con el programa ya empaquetado. P-28 sigue aplazada.

**Actualización 2026-11-12 (noche):** el cooperativo pasa al laboratorio (D-034). La prueba vigente es `F3-08_PRUEBAS_MANUALES.md` (parte A en un PC, parte B en dos equipos = F3-07), con la build `Builds/F3-08` y `Builds/Fracture_F3-08_cliente.zip`; sustituye a la tabla de `GUIA_PRUEBA_DOS_EQUIPOS.md`. P-28 queda cubierta por A2.
