# F5-02 — viento en red: montaje y QA W6–W9 / N2R1-2P (2026-11-21)

**Estado: en curso.** Dos procesos en un PC; no sustituye la prueba en dos laptops.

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
