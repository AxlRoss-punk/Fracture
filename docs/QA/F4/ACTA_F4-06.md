# F4-06 — Acta de demostración del MVP

**2026-11-12, actualizada el 2026-11-14 · Preparada por Claude · estado: Aprobado (10/10), demostración humana del usuario el 2026-11-14 con el paquete de respaldo.** Basada en `PLANTILLA_ACTA_F4-06.md` (Codex). Regla de la plantilla: los criterios de jugabilidad se demuestran **con teclado y ratón humanos** y el cooperativo **en dos equipos**; las pruebas automáticas de F2–F4 cuentan como **antecedente**, no como resultado de esta demostración. Cada criterio se cerró con la demostración del usuario del 2026-11-14 (ver «Resultado»).

## Identificación

| Campo | Valor |
|---|---|
| Commit del paquete | `02f8517` (rama `claude/F2-07-validacion`; último cambio de código `915f6f0`, F3-08d; sin integrar a `main`) |
| Paquete Windows (respaldo D-039 p.10, no se sobrescribe) | `Builds/Fracture_MVP_Respaldo_02f8517.zip` (39,9 MB, sin la carpeta `DoNotShip`; incluye el App ID, no compartir) · SHA-256 `2756218C15D306D0B6CD5024528374D91EEE5D161625D276384946EA13AD25C4` · build del 2026-11-14 (0 errores) |
| Ejecutable | `Fracture.exe` (build final, no de desarrollo) · SHA-256 `E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596` |
| Motor / red | Unity 6000.5.6f1 · URP · Photon Fusion 2.1.4 (Host Mode, Photon Cloud) |
| Equipo 1 (host) | Windows 11 Home · i7-14700HX · RTX 5060 Laptop · 32 GB · 1280×720 ventana |
| Equipo 2 (cliente) | Segunda laptop del usuario (la misma de F3-07); especificaciones no anotadas |
| Red y RTT | Demostración: latencia no anotada por el usuario. Referencias: dos laptops F3-07 (14-nov) RTT medio 24 ms, máx 46, Direct; dos procesos con este .zip, RTT medio 23 ms, Direct |
| Actas previas | F4-04 (`F4-04_EVIDENCIAS.md`), F4-05 (`ACTA_F4-05.md`), F2-07 (`../F2/ACTA_F2-07.md`), F3 (`../F3/F3-03_EVIDENCIAS.md`) |

## Criterios del MVP

| # | Criterio | Antecedente ya verificado (automático o del usuario) | Demostración humana (esta acta) |
|---|---|---|---|
| 1 | Partida individual completa desde el menú hasta la pantalla final | F2-07 P-04: victoria sin teletransportes (`../F2/evidencias/26`) y M global del usuario; F4-01: menú → Individual carga la misión | **Aprobado** (1P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 2 | Caminar, mirar, saltar e interactuar sin errores bloqueantes | F1-07 y F2-07 P-06 (controles); F4-05: consola sin errores | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 3 | Empuje y gravedad en ≥ 3 objetos | F2-07 P-08; en red: empuje idéntico en host y cliente (caja z 4→7,35) y gravedad (F3-05) | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 4 | Enemigo neutralizable sin daño directo | F2-07 P-11 (caída e impacto); en red el Centinela se simula en el host (F3-06a) | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 5 | Mismo obstáculo con ≥ 2 soluciones | F2-07 P-11 (Fall e Impact) | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 6 | Dos clientes conectados, cada uno con su avatar y misión común | F3-03/F3-04 (dos procesos en un PC); F4-04 con el ejecutable final como host | **Aprobado** (2P, dos laptops) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 7 | Empuje/gravedad, IA y objetivos coinciden en ambos clientes | F3-05 (caja idéntica), F3-06a (Centinela idéntico), F3-06b (A, B, salida y victoria en ambos) | **Aprobado** (2P, dos laptops) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 8 | Reiniciar no produce estados imposibles ni bloqueo | F2-07 P-05; F3-06c/d (derribo, reaparición, R, reinicio común, entrada tardía); relevo de Codex (sin duplicados tras reiniciar) | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 9 | Build de Windows arranca y completa el flujo con una guía breve | F4-04: arranca sin Editor; cooperativo 2/2 con el ejecutable final como host | **Aprobado** (1P y 2P) — usuario, 2026-11-14, `Fracture_MVP_Respaldo_02f8517.zip` |
| 10 | Cada criterio con fecha, prueba, evidencia y commit | Esta tabla y las actas enlazadas | **Aprobado** — filas 1–9 con fecha, prueba humana, paquete y commit `02f8517` |

## Revalidación automática del paquete de respaldo (2026-11-14, Claude)
| Prueba | Resultado | Evidencia |
|---|---|---|
| EditMode (UnityMCP) | 1040/1040 | — |
| Build final de Windows | Correcta, 0 errores, 14 advertencias; 105 MB | `Builds/MVP_Respaldo/` |
| Consola del Editor tras la build | 0 errores | — |
| .zip extraído fuera del proyecto: arranque | Proceso vivo 25 s, sin excepciones ni errores | `F4-06_zip_respaldo_arranque.log` |
| .zip extraído: individual (FPS, 60 s) | 927,1 FPS medios, peor 14,9 ms, 0 frames > 20 ms, válida | `fps/fps_respaldo_individual_resumen.txt` |
| .zip extraído: dos procesos (`tools/Start-CoopLab.ps1`, ventanas ocultas) | Sala `f308d-ef66af973ac3`: host y cliente `jugadores 2/2`, Direct, RTT del host medio 23 ms (14 muestras), 0 errores; FPS del host **no válido** (ventana oculta, sin foco) | `evidencias/F4-06_respaldo/coop_run_host.log`, `coop_run_client.log`, `fps/fps_respaldo_host_resumen.txt` |
| .zip extraído: FPS en red con foco estricto (`tools/Measure-NetFps.ps1`, corregido tras la 2.ª revisión de Codex: etiqueta única, resumen nuevo obligatorio y comprobación de 2/2 antes de medir; proceso medido en ventana normal y el otro oculto; 60 s tras 30 s de calentamiento) | Host 2P, cliente caminando (a): **788,6** FPS, peor 12,7 ms, p99 8,0 ms, 0 frames > 20 ms, válida, 2/2 antes de medir · Host 2P, cliente caminando y empujando: **793,1**, peor 15,8 ms, 0 > 20 ms, válida (solo 2 empujes aceptados y 68 bloqueados por geometría: **carga física mínima**, no equivale a la ventana b) · Cliente 2P caminando (a, versión anterior del script; el cliente solo empieza tras unirse): **710,9**, peor 20,4 ms, 1 > 20 ms, válida; 0 errores en todos los registros | `fps/fps_respaldo_host_a_20261114_092212_resumen.txt`, `fps/fps_respaldo_host_b_20261114_092019_resumen.txt`, `fps/fps_respaldo_cliente_a_resumen.txt`; `evidencias/F4-06_respaldo/r2_*`, `red_cli_a_*` |
| Ventanas b/c de carga sintética del plan F4-05 | **No ejecutadas** (el ejecutable no tiene el arnés). Por **D-040** (aprobada por el usuario) pasan a la regresión de la campaña; F4-05 se cierra con la ventana a en los tres roles y la carga real de las partidas humanas | `../../DECISIONES.md` (D-040) |
| Antecedente humano en dos laptops (mismo código `915f6f0`) | A1–A15 Sí (14-nov), RTT medio 24 ms | `../F3/F3-08_PRUEBAS_MANUALES.md` |

## Guion de demostración para el usuario (≈ 20 min; teclado y ratón)
**Preparación:** copia `Builds/Fracture_MVP_Respaldo_02f8517.zip` a cada laptop y descomprímelo **fuera** de la carpeta del proyecto. Si puedes, graba la pantalla (Win+Alt+R). Antes de reabrir el juego, copia `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log`.
1. **Individual (laptop 1, ≈ 10 min):** Menú → Individual. Camina, corre (Shift), salta y mira. Empuja (1 + clic) y eleva (2 + clic) **tres cajas distintas**. Neutraliza el Centinela de una forma (al foso o con una caja empujada contra él); mantén R 4 s y neutralízalo **de la otra forma**. Deja que te atrape una vez (reapareces en el checkpoint). Activa los dos estabilizadores (E) y llega a la salida: victoria. F10 → menú → Individual otra vez (arranca limpia).
2. **Cooperativo (dos laptops, ≈ 7 min):** la laptop 1 elige Cooperativo → Crear sala y la 2, Cooperativo → mismo nombre → Unirse. Uno eleva una caja y el otro la empuja; neutralizad el Centinela; cada uno activa un estabilizador; uno llega a la salida: victoria en ambas. R 4 s: reinicio para los dos. El host pulsa F10: el cliente vuelve al menú con aviso. Anota la latencia del panel (F1).
3. **Robustez (≈ 3 min):** Esc y Alt+Tab, y vuelve (sin movimientos fantasma); Esc → «Volver al menú»; «Salir» cierra el juego.

**Qué devolverme:** para cada criterio 1–9 de la tabla, **Sí/No** y lo raro que veas; la latencia; y, si puedes, los dos `Player.log`.

## Resultado de la demostración (2026-11-14)
El usuario hizo el guion completo (individual, cooperativo en dos laptops y robustez) con el paquete de respaldo extraído y respondió **«Todo Sí»** en el chat para los criterios 1–9. **Resultado global: Aprobado, 10/10; fallidos 0; incidencias 0.**

**Limitaciones registradas:** la aceptación es el informe global del usuario en el chat (sin notas por fila ni vídeo); no anotó la latencia ni entregó los `Player.log` de esta partida (la latencia en dos laptops con el mismo código está medida en F3-07 y la conexión del .zip en dos procesos, arriba); no se anotaron las especificaciones de la segunda laptop; el audio queda a cargo del usuario.

| Responsabilidad | Nombre | Fecha | Aceptación |
|---|---|---|---|
| Ejecución e integración | Claude | 2026-11-14 | Revalidación automática y registro |
| Prueba manual y aceptación | Usuario | 2026-11-14 | «Todo Sí» en el chat |
| Revisión del cambio y evidencias | Codex | 2026-11-14 | Ver PROGRESO (F4-07) |
