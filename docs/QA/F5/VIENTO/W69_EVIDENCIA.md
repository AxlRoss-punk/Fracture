# F5-02 — viento en red: montaje y QA W6–W9 / N2R1-2P (2026-11-21)

**Estado: W6–W9 y N2R1-2P PASA (salvo los SIN EVIDENCIA declarados de W6 y W7).** Dos procesos en un PC; no sustituye la prueba en dos laptops.

## Montaje (Claude, `2a4ab57` y `6663ec8`)
- Prefab `Assets/02_Prefabs/NetWindWorld.prefab` (tabla de prefabs Fusion reconstruida) y variante `Caja_Red_Viento_Sandbox` (WindBody + NetWindBody).
- En `Sandbox_Viento`:
  - gateway con `_windWorldPrefab` y `_boxPrefab`;
  - `Composicion_Red/Presentacion_Viento` con NetWindPresentation;
  - escena añadida a Build Settings.
- Orden de ejecución: NetWindWorld −100, NetMagnetismWorld 0.
- Hallazgo: `Repisa_Viento` ocupaba las apariciones A (3; 0; −14) y C (1; 0; −14), y el avatar del cliente no aparecía nunca. El humo `z_red_humo_r1` daba «2/2, 0 errores» igualmente. Corrección: A = (7; 0; −14) y C = (9; 0; −14). Humo `QA_Salida/Viento/z_red_humo_r3`: Host en A y Cliente en B, 0 errores.
- Detalle del montaje: `QA_Salida/codex/montaje_viento_red.md`.

## Arnés (Codex `4f77901`, merge `ba81995`; correcciones de Claude `46a26f8` y `6663ec8`, revisadas por Codex)
- Lanzador: `tools/Run-WindQa.ps1`.
- Banderas `-fracture-windqa` y `-fracture-windqa-role`, reconocidas en EquivalenceArguments.
- El observador QA ya no captura mundos retirados: es la carrera del Q3-Client edge.
- EditMode 1830/1830.

## Ejecución con la build `F5-02-Wd` (`QA_Salida/Viento/z_w69_r4`)

**W6 suma — PASA:**
- simultaneidad, con el mismo StartTick sobre CatalogId 4;
- direcciones;
- cupos: 1 por jugador, 2 por equipo y rechazo del tercer intento;
- snapshots de los dos roles: 96 ticks, 0 diferencias;
- integración Y/tope: 192 muestras, 0 fallos.

**FALLA:** velocidad estimada del cliente frente al host, con 21 de 96 divergencias (las poses tienen 0). Queda pendiente de análisis: puede ser ruido de la estimación.

**SIN EVIDENCIA:**
- W6-oposición, W7, W9 y N2R1-Host: trayectos bloqueados por geometría (el arnés camina en línea recta).
- W8-Cliente: «orden recibida tarde».
- N2R1-Cliente: error del lanzador por la propiedad `bodies`.
- `N2R1/Host-configuracion` PASA: `CaptureRequiresAlteredGravity` está activo en N2.

Iteración 2 encargada a Codex (`QA_Salida/codex/lote2127/pW69b.txt`): puntos intermedios, diagnóstico de atascos y lector tolerante.

## Iteración 2 (Codex `44c12d0`, merge `f70e2c0`; Claude `b6f1177`). EditMode 1837/1837. Build `F5-02-We`

Ejecución completa en `QA_Salida/Viento/z_w69_r5`; W7 y W8 repetidos en `z_w69_W7_r6` y `z_w69_W8_r6` tras corregir el lanzador.

**W6 suma y oposición — PASA:**
- simultaneidad con el mismo StartTick;
- direcciones (producto escalar > 0,9 en suma y < −0,9 en oposición);
- cupos y rechazo del tercer intento;
- selección None sin efectos;
- snapshots: 96 ticks, 0 diferencias;
- velocidad media del cliente en ventanas iguales de 125–250 ms: 96/96, máximo 0,46 m/s;
- integración Y/tope: 192 muestras, 0 fallos.

**W6 — SIN EVIDENCIA (declarado):** el paquete forjado o duplicado en red real. El lector normal no puede producirlo; está cubierto por las pruebas puras.

**W7 — PASA:**
- entrada durante una corriente, sin recomenzar su duración;
- snapshots de los dos roles: 18 ticks, 0 diferencias;
- sin mensaje histórico;
- sin simulación en el cliente;
- salir no libera plaza.

**W7 — SIN EVIDENCIA:** el rechazo de una tercera corriente tras la reentrada. La corriente dura 3 s y la reconexión tarda ≈ 3,04 s, así que no se observa el solapamiento. Para verlo habría que cambiar la duración (V-R), y eso no se toca.

**W8 — PASA:** pérdida y recuperación de captura con una corriente vigente, reset magnético y tiro en el mismo tick, R con época nueva y sin corrientes resucitadas, y dos sesiones.

**W9 — PASA con los dos operadores:**
- masas 10/25/60 kg con igual delta-v (0,125 m/s, diferencia ≤ 0,001);
- gravedad + viento en ambos órdenes;
- Y y tope: 960 muestras, 0 fallos;
- snapshots: 480 ticks, 0 diferencias;
- velocidad media del cliente: 480/480.

**N2R1-2P (Host y Cliente operadores) — PASA:**
- configuración;
- carga opuesta sin gravedad durante ≥ 27 s, sin captura ni compuerta, en los dos procesos.

**N2R1-2P — captura con gravedad: SIN EVIDENCIA del clasificador.** En el host, la gravedad está vigente en el tick 3409 (tiro consumido) y la captura ocurre en el 3410 (`latched=1028`, compuerta abierta). Desde la captura la pieza figura con `gravity=false`, y el clasificador exige ambas cosas en la misma muestra.

**Pendiente de análisis (D-041):** en Offline (`N2R1_EVIDENCIA.md`) la gravedad seguía vigente tras la captura hasta vencer. Hay que confirmar si en red la captura retira la gravedad (diferencia de paridad) o si solo cambia el campo que lee el arnés.

## Causa y cierre de N2R1-2P con gravedad (Claude, 2026-11-21; corrección Codex `f31cc22`, merge `5f0ed08`)
- **No es un defecto de paridad (D-041).** Al capturar, `MagnetismBody` deja la pieza cinemática y `ManipulableBody.Simulate` retira la gravedad de todo cuerpo cinemático. Es código compartido por los dos adaptadores; las pruebas puras `BothAdaptersKeepValidLatchAfterKinematicGravityCleanup` y `BothAdaptersExpireGravityAtExactSimulationTime` exigen `gravity=false` tras la captura en Offline y en Host. `WindQaRuntime` lee `NetGravityState`, el espejo de ese mismo estado.
- La nota Offline del 20-nov («la gravedad vence y la captura sigue») solo prueba que la captura persiste. No muestra la gravedad activa después de la captura.
- **Defecto del clasificador:** pedía `gravity` y `attached` en la misma muestra, lo que es imposible. Ahora se usa la última muestra de la pieza anterior a T (gravedad activa, carga −1, ≤ 0,25 s) con el tiro ya consumido (≤ T), más una comprobación informativa de que la gravedad se retira al quedar acoplada. Arnés 99/99 PowerShell; EditMode 1837/1837.
- **`QA_Salida/Viento/z_n2r1_r1` (build `F5-02-We`): N2R1 PASA 11/11.** Host operador: T=3435, gravedad en 3434. Cliente operador: T=3466, gravedad en 3465. Misma identidad y compuerta abierta en los dos procesos; 0 errores en los logs.
