# Acta — Prueba corta de Fusion Single (D-038 p. 2–3, adelantada por D-039 p. 6)

**2026-11-14 · Claude (coordinación, Unity, mediciones, acta) · Codex (tolerancias, código del prototipo y arnés, revisión del cierre)**
**Rama:** `claude/D038-single-prueba` (desde `main` `da43918`; sin integrar en `main`, sin subir). Fusion 2.1.4 sin actualizar. Composición Offline conservada y por defecto (Single solo con `-fracture-single`). Respaldo del MVP intacto (`Builds/Fracture_MVP_Respaldo_02f8517.zip`, `Builds/MVP_Respaldo/`).
**Tolerancias fijadas antes de medir:** [`TOLERANCIAS_SINGLE.md`](TOLERANCIAS_SINGLE.md) (Codex redacta, Claude revisa).
**Builds medidas** (`Builds/D038_Single/`, Mono, misma configuración que el respaldo): (1) batería de FPS, entrada y ciclos con la build del commit `6d9c08f` (prototipo sin arnés de equivalencia); (2) equivalencia con la build reconstruida a las 10:51 sobre `6be120b` + la corrección de `Crossed` (confirmada en `3986d85`). La build (2) **sobrescribió** a la (1); sus hashes SHA-256 (prefijo): `Fracture.Networking.Fusion.dll` e5bb75a18040deab, `Fracture.Contracts.dll` cdca7f3dbbaaea95, `Fracture.Offline.dll` bd8fd861d3b0b70d, `Fracture.UI.dll` 7a4d189e7a02922e. Respaldo: `Fracture.Networking.Fusion.dll` 2009d6186160e2dd. La (1) no conserva hash; el arnés añadido es inerte sin argumento, pero eso no sustituye a medir con la misma build.
**Equipo y condiciones:** el mismo PC en todas las muestras; ventana de 1280×720, con foco y sin interacción humana.

## 1. Resultado por criterio de D-038 p. 3

| Criterio | Medición | Resultado |
|---|---|---|
| Arranque «Individual» desde el menú en Single, sin red | Editor y ejecutable: Creating→Playing 1/1, avatar local, `IsServer=True IsClient=False HasStateAuthority=True HasInputAuthority=True IsResimulation=False`. Ningún socket observado en Single ni en Offline; el control positivo (Host) abre 2 UDP y 3 TCP | **Cumple para conexiones persistentes.** El muestreo de sockets es periódico (no descarta una conexión transitoria) y la independencia del App ID **no está demostrada**: no se probó una build sin App ID (§4) |
| Sin errores | 0 `Exception`/`[Error]` en las 18 corridas de la batería y en las 2 del arnés (que se cierra solo), y en Play del Editor | **Cumple** durante la ejecución. La batería termina con `Kill()`, así que no acredita un cierre normal sin errores |
| p95 del frame ≤ 110 % del offline | Referencia (respaldo) 1,305/1,334/1,297 ms · Single 1,452/1,480/1,457 ms → **111,26 % / 110,95 % / 112,34 %** (frente al Offline de la rama: 111,26/112,29/109,80 %; control Offline/respaldo: 0/−1,2/+2,3 %) | **No cumple** en las tres parejas (margen 0,9–2,3 puntos) |
| ≥ 60 FPS (3 × 60 s) | Single 824,3 / 823,4 / 826,9 FPS medios; peor frame 15,11/14,04/15,39 ms; 0 frames > 20 ms; 9 ventanas válidas (foco, 0 pérdidas, 0 cambios de escena) | **Cumple** |
| Entrada ≤ referencia + 1 s | **Solo vía argumento**, en caliente: del proceso a la aparición de `[Entrada] jugable` en el log, Offline 4,132/4,170/4,117 s · Single 4,978/4,986/5,021 s → **+0,846/+0,816/+0,904 s**. El marcador se emite en el primer paso de simulación con entrada habilitada, no en el primer frame renderizado con HUD | **Cumple para lo medido**; faltan los 3 pares por clic (los ciclos tienen marcas de clic, pero no son pares formales) |
| 10 ciclos sin duplicados | Menú tras cada ciclo, en los dos modos: 30 GameObjects, 0 runners, 0 NetworkObjects, 1 cámara/AudioListener/EventSystem/Canvas. Una inspección durante el juego en el Editor: 1 runner, 8 NetworkObjects (1 avatar, 5 cajas, 1 Centinela, 1 estado), Offline inactivo | **Cumple en el menú**; falta el recuento durante el juego en cada ciclo y el de materiales |
| 10 ciclos sin memoria en aumento | Single ciclos 2→10: asignada de Unity +0,066 MiB (pendiente −0,007 MiB/ciclo) · heap administrado +0,402 MiB (+0,049/ciclo) · bytes privados −7,99 MiB (−0,006/ciclo) | **Cumple** los límites fijados (el heap crece poco a poco; ver §3.2) |
| Resultados de juego iguales | 239 PASA, 0 FALLA, 8 diferencias conocidas registradas antes de medir, 16 filas sin evidencia (§2) | **Cumple en lo medido; no aprobable** mientras queden filas sin evidencia |
| EditMode sin regresiones | 1040 → 1084/1084 (prototipo +31, arnés +13; ninguna eliminada ni debilitada). Ejecutado por UnityMCP; sin XML de resultados guardado | **Cumple** |
| Misión completa en Single | Cada mecánica y la victoria por partes (teletransportes del arnés), 3 veces en los dos modos; el recorrido continuo no está medido | **Parcial**: falta la partida continua del usuario (pendiente por su decisión, para después) |

## 2. Equivalencia de juego (tres repeticiones por mecánica)

Arnés de Codex (`-fracture-equiv d038_01`, build 2): entrada guionizada idéntica en los dos modos (inerte sin el arnés), recarga limpia entre ensayos, **30 subcasos × 3 repeticiones = 90 ensayos por modo**. Offline 418 s y Single 420 s; los dos terminan con `[Equiv] fin`, salida 0 y 0 errores (registro del lanzador: `evidencias/equiv/`). Comparación con `tools/Compare-Equiv.ps1`: [`evidencias/equiv/comparacion_d038_01.md`](evidencias/equiv/comparacion_d038_01.md).

**Resultado: 239 PASA · 0 FALLA · 8 CONOCIDA · 16 SIN EVIDENCIA** (son filas de comparación, no 239 escenarios independientes). Muestras (rep. 1, Offline/Single):

| Mecánica | Valores |
|---|---|
| M1 movimiento | velocidad estable 4,500/4,500 m/s; recorrido 13,206/13,197 m; altura de salto 1,1996/1,1998 m; frenado 0,160/0,156 s |
| M2 empuje | Δv 8,000/8,000 m/s (10 kg) y 1,333/1,333 m/s (60 kg); fuera de alcance 0/0 aplicaciones |
| M3 gravedad | altura a 2 s 0,917/0,910 m (10 kg) |
| M4 Centinela | detección con visión libre 1/1; detrás de muro 0/0; 0 detecciones durante la gracia en los dos |
| M5 neutralización | por debajo del umbral 0/0; por encima 1/1; zona 1/1 |
| M6 estabilizadores | 2/2 activaciones en los dos órdenes |
| M7 derribo | espera 1,4999994/1,500 s; checkpoint 2/2 (foso y captura) |
| M8 R | checkpoint 1/1; reinicio completo 1/1 |
| M9 victoria | 0 objetivos 0/0; 1 objetivo 0/0; 2 objetivos 1/1, sin movimiento posterior y con el reloj congelado |

**CONOCIDA (8):** solo las diferencias registradas antes de medir (revisión de Claude, p. 2): cápsula 1,8/0,35 frente a 2/0,5; rayo bajo del Centinela a 0,9 frente a 1,9 m sobre los pies; velocidad vertical durante el derribo en el foso (−9,2 frente a −2 m/s); altura de la pose de reaparición (0 frente a 0,1 m); 3 s de gracia tras el reinicio completo con R en Single (por eso M8_completa cuenta 1 reaparición en Single). Registrarlas **no aprueba** esos cambios de juego.
**Detalle menor:** en M4_gracia, Single no registra el campo `causa`.
**SIN EVIDENCIA (16):** el rendimiento queda cubierto por §1. La entrada (falta la vía por clic), la configuración (`01` cubre referencias, geometría, máscaras y campos serializados, no todos los valores efectivos de los consumidores) y los ciclos (falta el recuento durante el juego) están **parciales**. Sin cubrir: ratón real, rampa, pared y escalón; refresco de la gravedad y combinación con el empuje; pérdida, búsqueda, velocidades y límites de FOV/rango del Centinela; persistencia del neutralizado y paso de jugador/rayos tras neutralizar; cancelación por alcance u oclusión e idempotencia; poses ocupadas y conservación del progreso; recuperación de cajas; orden simultáneo vidas/R/misión; salida estando derribado, HUD y bloqueo de habilidades; Single frente a Host 1P; recorrido continuo; sensación de control (usuario).
**Corrección de Claude al arnés:** `EquivalenceSequence.Crossed` aplicaba el épsilon solo a un lado y duplicaba el salto con dt=0,02 (lo detectó la prueba EditMode nueva). Corregido y revisado por Codex sin hallazgos.

## 3. Hallazgos

1. **El p95 falla por poco.** Perfil del Editor en reposo (media de 401 frames por modo): PlayerLoop +0,139 ms/frame en Single, de los que **+0,098 ms son marcadores del runner de Fusion** (`NetworkRunnerUpdate` 0,072 + `NetworkRunnerRender` 0,026); el render sube +0,041 ms y los scripts `Update` +0,038 ms (compensados en parte por scripts Offline que no corren). Es una media del Editor: **orienta, pero no explica causalmente el p95 del ejecutable**, y no está demostrado que el resto sea recortable. Con ~1,3 ms de base (~900 FPS), un coste fijo de 0,1 ms supone ~8 %; a 60 FPS (16,7 ms) sería ~0,6 %. El criterio relativo se fijó antes de medir y no se cambia.
2. **Memoria:** tras la primera sesión Single, la memoria asignada de Unity en el menú es ~47 MiB mayor que en Offline (193,6 frente a 146,6 MiB) y el heap, ~2,3 MiB mayor. No crece entre ciclos en la asignada; el heap sube ~0,05 MiB/ciclo, dentro del límite. Diez ciclos no bastan para atribuirlo con certeza a una reserva fija del SDK. **El control Offline rebasa por sí mismo el límite de bytes privados** (+19,76 MiB; +2,68 MiB/ciclo): eso apunta a una métrica ruidosa o a un comportamiento del Offline que no es objeto de esta prueba, y no es un fallo de Single.
3. **Diferencias heredadas de la composición de red** (existen hoy entre el individual y el cooperativo; Single las adoptaría): cápsula, altura de los rayos del Centinela, gracia tras R completo, gravedad durante el derribo y altura de la pose. Migrar unificaría el individual con el cooperativo, pero cambiaría el individual del MVP aprobado.
4. `IsClient` es `False` en Single (Fusion 2.1.4). Ningún código del proyecto depende de él.
5. La composición de red escribe un `[HUD]` en el log cada segundo (diagnóstico de F3).
6. Limitaciones de `tools/Measure-SingleD038.ps1` (revisión de Codex, severidad media): los sockets se muestrean periódicamente y las consultas fallidas se silencian; la corrida termina con `Kill()`. Corregir antes de reutilizarlo como prueba de «sin red» o de cierre limpio.

## 4. Pendiente (no hecho en esta prueba)

- **Build sin App ID:** no se tocó ni se copió el App ID del usuario. La independencia del App ID queda sin demostrar; habría que hacer una build de prueba sin App ID (requiere al usuario) si se retoma la migración.
- **Partida continua en Single y sensación de control:** prueba manual del usuario, aplazada por él para después.
- Entrada por clic (3 pares), recuentos durante el juego por ciclo y materiales, Single frente a Host 1P y las subfilas funcionales de §2.
- Ventanas b/c de carga sintética: siguen en la regresión de la campaña (D-040); D-040 no relaja D-038.

## 5. Posturas (independientes) y recomendación

**Coinciden: mantener las dos composiciones, con la lógica pura compartida, para la entrega del 10-dic (D-039 p. 6), y no migrar ahora.**

- **Claude** ([`POSTURA_CLAUDE.md`](POSTURA_CLAUDE.md), escrita antes de leer la de Codex): el p95 no cumple y aprobar «casi» rebajaría a posteriori un criterio fijado de antemano; faltan filas de equivalencia y el recorrido continuo; migrar cambiaría el individual aprobado (cápsula, rayos, gracia) y exigiría la validación de D-038 p. 4 (A1–A15, F4, prueba del usuario), que no cabe antes del control del 20-nov sin restar a N1–N3. Mantener las dos tiene un coste acotado: la lógica es común (239 coincidencias) y el arnés sirve de regresión para cada mecánica nueva. Retomar tras el 10-dic con optimización y el mismo criterio.
- **Codex** ([`REVISION_CODEX_CIERRE.md`](REVISION_CODEX_CIERRE.md), sin leer la de Claude): Single es técnicamente viable y unificar reduciría adaptadores y divergencias con magnetismo, viento y enemigos, pero la prueba **no supera su aceptación** (p95 y puertas abiertas), y migrar ahora añadiría cambios de colisión, detección, reaparición y gracia a una campaña con calendario comprometido. Mantener ambas también cuesta: reglas y datos compartidos, adaptadores mínimos y regresión 1P/2P. Cambiaría de postura con un p95 conforme tras optimizar y repetir, o con una excepción explícita del usuario, más las evidencias pendientes (entrada por clic, build sin App ID, recorrido continuo, Single/Host 1P) y la validación de D-038 p. 4.
- **Matiz de Codex que Claude adopta:** conservar el arnés de equivalencia y ampliarlo como regresión de la campaña (incluidas las b/c de D-040), integrando sus partes reutilizables por revisión y prueba propias, sin que eso implique aprobar Single.

**Qué hacer con el prototipo (ambos):** conservar la rama, la build y las evidencias; Offline por defecto; respaldo intacto; no retirar la composición ni el selector. Nada se integra en `main` sin la decisión del usuario y la revisión de Codex.

**Decisión del usuario (2026-11-14): opción (a), mantener las dos composiciones → D-041** en `docs/DECISIONES.md`. Opciones que se descartaron: (b) optimizar y repetir la medición antes del 18-nov; (c) migrar con una excepción al p95 y el cambio de juego del individual.

## Evidencias

`evidencias/01_valores_efectivos.txt` · `02_perfil_editor.txt` · `03_control_host_sockets/` · `04_recuento_en_juego_single.txt` · `bateria/` (entrada: calentamiento + 3 pares; FPS respaldo/Offline/Single × 3 con CSV por frame (`.gz`) y resumen; ciclos ×10 por modo) · `equiv/` (CSV `.gz` por modo, registros sin muestras y comparación) · scripts `tools/Measure-SingleD038.ps1`, `tools/Compare-Equiv.ps1`, `tools/Test-Compare-Equiv.ps1`.
