# D-038 · Revisión del cierre y postura de Codex (2026-11-14, `review` high; texto íntegro de Codex)

## (A) REVISIÓN DE CÓDIGO

Revisados `f60bbce..3986d85 -- Assets tools` y `da43918..6d9c08f -- tools/codex.sh Assets/01_Scripts/UI/ReturnToMenuHotkey.cs`. Sin modificaciones ni ejecuciones en Unity.

- **Media — [tools/Measure-SingleD038.ps1:31](/D:/RV/Fracture/tools/Measure-SingleD038.ps1:31): sockets con cobertura insuficiente.** Las consultas silencian cualquier error; FPS muestrea cada 20 s, entrada una vez después del marcador y ciclos únicamente al regresar al menú. Una conexión transitoria puede pasar inadvertida. Registrar consultas fallidas y observar también arranque y sesión activa. **Esto invalida interpretar `sockets=` como demostración de ausencia total de red; no invalida FPS, entrada ni memoria.** El control Host acredita detección de conexiones persistentes.

- **Media — [tools/Measure-SingleD038.ps1:87](/D:/RV/Fracture/tools/Measure-SingleD038.ps1:87): cierre forzado.** `Kill()` impide comprobar errores del cierre normal del ejecutable. Incorporar una salida ordenada y conservar el resultado. **No invalida las muestras anteriores al cierre**, pero estas corridas no acreditan “cero errores desde arranque hasta cierre normal”.

- **Sin hallazgos en `EquivalenceSequence.cs:73`:** aplicar el mismo épsilon en ambos extremos evita repetir el flanco del salto. La corrección respeta el guion y no encuentro motivos para invalidar la equivalencia registrada.
- **Sin hallazgos en `ReturnToMenuHotkey.cs:15–22`:** registra y retira su delegado con comprobación de propietario; conserva el retorno Offline. La composición Network mantiene su ruta de cierre.
- **Sin hallazgos en `tools/codex.sh:57`:** el argumento opcional conserva las comillas y el sandbox. `bash -n tools/codex.sh` pasa.

**No encuentro una adición de Claude que invalide los valores numéricos publicados de p95, FPS o memoria. La entrada requiere la precisión metodológica indicada abajo.**

## (B) REVISIÓN DEL ACTA

Recalculé los nueve CSV de FPS y, para memoria, `M10−M2` y la regresión lineal de los ciclos 2–10.

| Magnitud | Contraste con evidencias |
|---|---|
| p95 respaldo / Offline de rama / Single, ms | `1,305/1,334/1,297` · `1,305/1,318/1,327` · `1,452/1,480/1,457`: correcto |
| Ratios Single/respaldo | `111,264/110,945/112,336 %`: correcto; **fallan las tres parejas** |
| Ratios Single/Offline de rama | `111,264/112,291/109,797 %`: correcto; fallan dos |
| Control Offline frente al respaldo | `0/−1,199/+2,313 %`; ninguna desviación alcanza el 10 % |
| FPS Single | `824,3/823,4/826,9`; máximos `15,106/14,038/15,394 ms`; cero frames >20 ms: correcto |
| Calidad de las nueve ventanas | Aproximadamente 60 s, 1280×720, foco inicial, cero pérdidas y cambios de escena: respaldado |
| Entrada directa | Diferencias exactas `+0,846/+0,816/+0,904 s`: cumple para el marcador observado |
| Memoria Single: Unity | `+0,065643 MiB`; pendiente `−0,007058 MiB/ciclo`: correcto |
| Memoria Single: heap | `+0,402344 MiB`; pendiente `+0,049479 MiB/ciclo`: correcto |
| Memoria Single: privados | `−7,988281 MiB`; pendiente `−0,006315 MiB/ciclo`: correcto |

- **Alta — [acta:43](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:43): no están completamente cubiertas cuatro filas adicionales.** Rendimiento sí; entrada, configuración y ciclos siguen parciales. Por tanto, “quedan 12” subestima las obligaciones pendientes, aunque el comparador tenga exactamente 16 filas `SIN EVIDENCIA`.

- **Media — [acta:16](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:16): entrada incompleta.** Faltan los tres pares por clic. Los ciclos no los sustituyen. Además, se mide aparición del log: los productores llaman `MarkPlayable` durante simulación (`OfflineSimulationDriver.cs:119`, `NetPlayer.cs:113`), antes de acreditar el primer frame renderizado con HUD/cámara. Los tiempos son válidos como **latencia hasta detectar ese marcador**, no como comprobación literal de toda la puerta de entrada.

- **Media — [acta:17](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:17): recuentos correctos, cobertura parcial.** Los diez menús de ambos modos muestran 30 GameObjects, cero runners/NetworkObjects y una cámara, AudioListener, EventSystem y Canvas. `04` acredita **una inspección del Editor** con 1 runner, 8 NetworkObjects y Offline inactivo; no el estado jugable de cada ciclo. Faltan esos recuentos repetidos y los materiales.

- **Media — [acta:49](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:49): memoria sobreinterpretada.** Los ~47 MiB adicionales y ~2,3 MiB de heap son compatibles con los datos. Single pasa los límites prefijados, pero el heap aumenta y diez ciclos no demuestran una “reserva fija del SDK”. El control Offline tiene privados **+19,758 MiB y +2,676 MiB/ciclo**: rebasa ambos límites aplicables; debe informarse, sin convertirlo en un fallo de Single.

- **Media — [acta:43](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:43): auditoría de configuración parcial.** `01` registra referencias, geometría, máscaras y campos serializados; no acredita todas las propiedades efectivas de los datos, constantes y consumidores exigidos por el protocolo.

- **Media — [acta:12](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:12): “App ID no se usó” no está demostrado.** Las autoridades Single están registradas y Host muestra 2 UDP/3 TCP; la ausencia de sockets observados no demuestra independencia del App ID. La build sin App ID sigue pendiente de la prueba corta, aunque se haya trasladado a §4.

- **Media — [acta:48](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:48): atribución del rendimiento excesiva.** El perfil acredita `+0,1386 ms` en PlayerLoop y `0,0976 ms` en los marcadores del runner. No prueba que todo el resto sea scripts/IMGUI recortables: renderizado también aumenta `0,0405 ms`. Una media del Editor no explica causalmente el p95 del ejecutable. Además, `0,1/16,7 ms` es **0,60 %**, no 0,9 %.

- **Baja — [acta:13](/D:/RV/Fracture/docs/QA/D-038/ACTA_D-038_SINGLE.md:13): hay 18 corridas en `bateria/`, no 22:** siete de entrada incluido calentamiento, nueve de FPS y dos de ciclos. Sus búsquedas de errores dan cero.
- **Trazabilidad — acta:20,25:** `1040+31+13=1084` es coherente y el diff de pruebas no elimina cobertura. Faltan XML/resultado de ejecución para verificar independientemente `1084/1084`, y registros del lanzador para confirmar `418/420 s` y salidas 0. `[Equiv] fin` sí aparece. También faltan hashes que identifiquen inequívocamente las builds medidas.

**Equivalencia:** confirmé **239 PASA / 0 FALLA / 8 CONOCIDA / 16 SIN EVIDENCIA**, y 90 ensayos por modo: 180 en total. Son filas de comparación, no 239 escenarios independientes. Las muestras mecánicas coinciden; la espera Offline es `1,4999994 s`, que redondea a `1,5000`, no `1,4999`. Las ocho diferencias corresponden a las excepciones documentadas; registrarlas no equivale a aprobar sus cambios de jugabilidad. Los pendientes funcionales enumerados son reales; faltan también velocidades del Centinela, paso/rayos tras neutralización, conservación de progreso, idempotencia y comprobaciones de HUD/bloqueo. D-040 mantiene b/c pendientes para campaña y **no relaja D-038**.

## (C) POSTURA DE CODEX INDEPENDIENTE

**Recomiendo mantener las dos composiciones con lógica pura compartida para el 10-dic, conforme a D-039 p. 6.** No he leído `POSTURA_CLAUDE.md`.

Single muestra viabilidad técnica y rendimiento absoluto holgado. Unificar reduciría adaptadores y divergencias al incorporar magnetismo, viento y enemigos. Sin embargo, la prueba corta **no supera su aceptación**: falla el p95 y quedan puertas funcionales y operativas abiertas. Migrar ahora añadiría cambios de colisión, detección, reaparición y gracia a una campaña de tres niveles con calendario ya comprometido.

Mantener ambas composiciones también cuesta: las habilidades nuevas deben compartir reglas y datos, con adaptadores mínimos y regresión en 1P/2P para evitar que diverjan.

Cambiaría mi recomendación con p95 conforme tras optimización y repetición, o con una excepción explícita del usuario; además, completar las evidencias pendientes, entrada por ambas vías, arranque sin App ID, recorrido continuo y comparación Single/Host 1P. La migración seguiría exigiendo suite EditMode verificable, regresión F4, A1–A15 en dos equipos con ~100 ms y jitter, y prueba manual.

**Prototipo:** conservar rama, build y evidencias identificadas por commit/hash; mantener Offline por defecto y el respaldo intacto. No retirar todavía composición ni selector.

**Arnés:** conservarlo y ampliarlo para regresión de campaña, incluidos b/c de D-040, corrigiendo cobertura y trazabilidad. Integrar sus partes reutilizables mediante revisión y prueba propia, sin que ello implique aprobar la migración a Single.
## Revisión de Codex del registro de D-041 (medium): 2 hallazgos (media y baja), aplicados tal cual.
- **Media — [DECISIONES.md:44](/D:/RV/Fracture/docs/DECISIONES.md:44):** «Todo lo demás cumplió» presenta como completas comprobaciones que el acta y la revisión de Codex califican como parciales. Sustituir esa oración por:

  > Resultados medidos, con las limitaciones del acta: 0 errores durante la ejecución, sin conexiones persistentes observadas, ≥820 FPS, entrada por argumento hasta el marcador +0,82–0,90 s, 10 ciclos con recuentos correctos en menú y memoria dentro de límites, EditMode 1084/1084 informado sin XML conservado, y equivalencia 239 PASA/0 FALLA/8 CONOCIDA/16 SIN EVIDENCIA.

- **Baja — [PROGRESO.md:111](/D:/RV/Fracture/docs/PROGRESO.md:111):** «prueba manual continua no necesaria» puede interpretarse como eliminación de un requisito para retomar Single. Sustituir el estado por:

  > Decisión cerrada: el usuario elige (a), **D-041** (se mantienen las dos composiciones); recorrido continuo no realizado, pendiente si se retoma la migración.

El resto refleja la opción (a), ambas recomendaciones y D-038/D-039 p. 6/D-040, sin ampliar alcance ni aprobar Single o cambios de jugabilidad. Las cifras coinciden dentro del redondeo utilizado. No modifiqué archivos.