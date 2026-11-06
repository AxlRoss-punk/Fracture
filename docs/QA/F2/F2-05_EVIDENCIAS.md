# F2-05 — Evidencias de victoria, fallo y reinicio desde checkpoint

**Criterio del checklist:** se completa y se reintenta solo, sin callejones sin salida.
**Diseño:** `docs/LevelDesign/F2-05_VICTORIA_FALLO.md`, D-025 (aprobada por el usuario) y posturas independientes en `F2-05_POSTURAS.md`. **Código:** Codex (`cc0261e`). **Assets, escena, HUD, integración y pruebas en Unity:** Claude (`115f2fe` acción Retry, capa `CuerpoNeutralizado` y máscaras; `c76d10b` checkpoints; `797e5d7` conexiones, datos de vida y escenas del build). **Revisiones:** Claude sobre el código de Codex: sin hallazgos que corregir antes de probar. Revisión de Codex sobre lo de Claude (`e1482f3..905558f`, `F2-05_REVISION_CODEX.md`): sin bloqueantes técnicos; 3 medias (faltaba evidencia de persistencia, de R con todo ocupado, de poses alternativas y de victoria Este→Oeste; precondiciones de la guía) y 2 bajas (distancia del alcance medida después del evento; texto del volumen Norte). Atendidas en `1d31a0d` y §2 bis.

## Qué se construyó
- **Derribo:** alcance del Centinela en Chase (≤ 1,2 m en horizontal, diferencia de altura < 1,5 m, línea de visión) y caída (foso, fuera del volumen jugable o por debajo de y = −1). 1,5 s derribado; gracia de 1,5 s tras reaparecer.
- **Checkpoints:** Inicio (3 poses en el punto de aparición) y Norte (volumen del suelo norte y 3 poses al noroeste, a más de 12 m de la patrulla). Elección de pose libre con reserva en el Inicio.
- **Victoria:** cada paso, jugador activo en `Zona_Salida` con 2/2 → «Misión completada — mm:ss — Pulsa R para jugar de nuevo», cursor libre y acciones bloqueadas.
- **D-025:** cuerpo neutralizado en la capa 11, que no colisiona con el jugador y queda fuera de sus rayos; R mantenida 1,5 s = checkpoint (al soltar), 4 s = reinicio.
- Datos: `_SO/Gameplay/PlayerLifeData_Default` (1,5 / 1,5 / −1 / 1,5 / 4) y `SentinelData_Default` (1,2 m, 1,5 m, capa 11). Escenas del build: `Mision_Laboratorio` y `Sandbox_Laboratorio` (antes solo figuraba `SampleScene`, de la plantilla).

## 1. Pruebas automáticas (EditMode, UnityMCP)
**652/652** (524 anteriores + 128 de F2-05). Lista en `evidencias/23_F2-05_EditMode_652.txt` (código `0338b2f`).

## 2. Play en `Mision_Laboratorio` (HEAD `797e5d7`)
Entrada real del Input System (E, W, R) con el ajuste temporal en memoria de F2-04, restaurado al terminar. El arnés coloca al jugador por teletransporte; derribos, reapariciones, checkpoints y victoria los decide el juego.

**Sesión 1 (`evidencias/20`)**
| Caso | Observado | Resultado |
|---|---|---|
| Caída al foso | Derribado a los 0,46 s (`PlayerDowned` t = 35,46); aviso «Derribado — reapareciendo…»; reaparece en Inicio/Pose A a los 1,50 s (`PlayerRespawned` 36,96) con «Protegido»; la gracia termina a los 1,5 s | Correcto |
| Checkpoint Norte | Al entrar en el volumen: checkpoint 2 (`CheckpointReached` 39,06) | Correcto |
| Alcance del Centinela | Jugador quieto a su vista: Chase y derribo 0,96 s después (`PlayerDowned` t = 40,02). La distancia de 0,81 m se midió 0,12 s después del derribo (t = 40,14), no en el instante del evento | Correcto |
| Reaparición tras el alcance | En Norte/Pose A (−8; 0; 13) con gracia; el Centinela vuelve a Patrol y 2 s después está a 20,2 m | Correcto |
| Estabilizadores tras dos derribos | Se activan ambos (no se perdió nada) | Correcto |
| Victoria | Caminando a la salida: `MissionCompleted` (47,50) al entrar en el nicho (z = 12,76); «Misión completada — 00:47 — Pulsa R…»; cursor libre; E y W ya no actúan | Correcto |
| R tras la victoria | Recarga la escena: 0/2, compuerta cerrada, jugador en el inicio, consola 0/0 | Correcto |

**Sesión 2 (`evidencias/21`)**
| Caso | Observado | Resultado |
|---|---|---|
| Poses del Inicio ocupadas (tres cajas) | Tras caer: «Reaparición bloqueada — mantén R 4 s para reiniciar» mientras siguen ocupadas; al retirar las cajas reaparece en el Inicio con gracia | Correcto |
| Cuerpo neutralizado (neutralización **forzada** por el arnés para colocar el cuerpo) | Capa 11; el rayo con la máscara del jugador no lo golpea (con todas las capas, sí); el jugador lo atraviesa caminando (de z = −2,99 a 1,55) sin moverlo | Correcto |
| R mantenida 4,2 s | Recarga la escena (sesión nueva, 0/2) | Correcto |
| R mantenida 2 s y soltada | Primer intento **no válido**: no volvió al checkpoint. La tecla simulada tarda hasta ~0,4–0,5 s en registrarse; lo más probable es que quedara por debajo de 1,5 s (causa no demostrada). Dos repeticiones con éxito: R 2,28 s → Inicio sin derribo; R 2,7 s → Inicio, con los textos del HUD «Mantén R: volver al checkpoint» → «Suelta: volver al checkpoint / Mantén: reiniciar misión» y «Protegido» | Correcto en las repeticiones |

Consola: 0 errores y 0 advertencias en ambas sesiones. Las excepciones que aparecieron durante la depuración de R eran de un fragmento del arnés con nombres de propiedad equivocados, no del juego.

## 2 bis. Persistencia, poses y orden Este→Oeste (sesiones 3 y 5, HEAD `1d31a0d`)
Hallazgo de método: con Unity abierto desde la terminal y sin el foco de Windows, el Input System descartaba los eventos de teclado simulados (el contador de eventos no aumentaba). Los pasos con teclado de la sesión 3 no son válidos; la sesión 5 se ejecutó con la ventana de Unity enfocada por el usuario.

**Sesión 3 (`evidencias/24`, pasos sin teclado)**
| Caso | Observado | Resultado |
|---|---|---|
| Centinela neutralizado (forzado) y cuatro derribos | Sigue `Neutralized` en la capa 11 tras cada reaparición | Correcto |
| Norte A ocupada (cubo temporal del arnés) | Reaparece en Norte B | Correcto |
| Las tres poses del Norte ocupadas | Reaparece en la reserva (Inicio A) y conserva el checkpoint Norte | Correcto |
| Las seis poses ocupadas | «Reaparición bloqueada — mantén R 4 s para reiniciar» | Correcto |

**Sesión 5 (`evidencias/25`, con foco)**
| Caso | Observado | Resultado |
|---|---|---|
| Orden Este→Oeste | Este primero (1/2), Oeste después (2/2) | Correcto |
| Persistencia tras derribo | Con el Este activo y el Centinela neutralizado (forzado), caída → reaparece en Norte A: Este sigue activo y el Centinela sigue neutralizado | Correcto |
| Persistencia tras R | R ~2,7 s y soltada → vuelve a Norte A (generación 3→5) con el Este activo y el Centinela neutralizado | Correcto |
| Victoria Este→Oeste | «Misión completada — 00:42»; R recarga la escena (0/2, Centinela en patrulla) | Correcto |
| Seis poses ocupadas + R 5 s sin retirar nada | Bloqueada; tras mantener R, estado de escena nueva (generación 1, activo en el inicio, sin bloqueo). La recarga se deduce del estado: el detector del arnés falló (declarado en la evidencia) | Correcto (deducido) |

Consola: 0 errores y 0 advertencias. Dos intentos no válidos por fallos del arnés están declarados y anexados.

## 2 ter. Ajustes del HUD (Codex `5253a20`, integrado en `c424704`, 2026-11-06)
Codex trabajó solo, sin Claude, con las aprobaciones del usuario; su informe está en `docs/HANDOFF_CODEX.md`. Claude revisó el diff (solo `HudPresentation`, `PlayerStatusPresentation` y pruebas; sin escenas ni assets) e integró.
- Tras la victoria, la línea de objetivo dice «Misión completada»; los tiempos del HUD usan coma decimal con independencia del idioma del sistema.
- EditMode en Unity: **658/658** (652 + 6 nuevas), incluidas las 3 pruebas de componentes que Codex no pudo ejecutar fuera de Unity.
- Play: tras usar la gravedad, el contador de recarga mostró «1,2 → 1,1 → … → 0,2» con coma.
- La línea «Misión completada» en Play queda para la prueba manual (paso 22 de la guía); la cubren las pruebas EditMode `ObjectiveTextReflectsSnapshot` y `ObjectiveViewRefreshesOnVictoryAndMissionRestart`.

## 3. Regresión de `Sandbox_Laboratorio` (`evidencias/22`)
Conductor y lector activos sin misión (`Life` e `Interactions` nulos), HUD activo, empuje aceptado y caja desplazada 3,35 m, Centinela patrullando, consola 0/0.

## 4. Observaciones
- El tiempo de misión cuenta desde que arranca la escena.
- Resuelto en §2 ter: la línea de objetivo tras la victoria y la coma decimal del HUD.
- No se probó en Play que la gracia impida un alcance (lo cubren las pruebas EditMode de `PlayerLife`).

## 5. Pendiente
- Revisión de Codex de las correcciones (§2 bis y documentos).
- Prueba manual del usuario (pasos añadidos a la guía).
- Balance **B-5** en F2-07 (alcance 1,2 m, derribo 1,5 s, gracia 1,5 s, umbrales de R).
