# ACTA F2-07 — Recorrido individual y ausencia de bloqueos

**Plan:** `docs/QA/F2/PLAN_F2-07.md` (Codex, 31 casos). **Ejecución y acta:** Claude (UnityMCP), con la prueba manual del usuario. **Fecha:** 2026-11-08. **HEAD de referencia:** rama `claude/F2-07-validacion` en `9658d55` (incluye D-026).

## Criterio del plan y cómo se aplica
Cada caso se cierra con evidencia enlazada. Se aceptan las evidencias de F2-01..F2-06 cuando prueban exactamente el comportamiento del caso **en el código vigente** o en uno anterior sin cambios en esa parte; se indica en cada fila. La parte manual (M) la cubre la prueba del usuario del 2026-11-08 (`evidencias/31`), respondida de forma global («bien con todo») más cuatro respuestas concretas; donde el plan pedía una respuesta por caso, se anota como **M global**.

## Resultados
| Caso | Qué valida | Evidencia | Veredicto |
|---|---|---|---|
| P-01 | Suite EditMode completa | 700/700 tras D-026 (2026-11-06, job f67bbbe9…); listado de 693 en `evidencias/27` | Aprobado |
| P-02 | Jugador nuevo se orienta y gana | `evidencias/31`: «Sí, enseguida» (sin participante sin exposición previa) | Aprobado con observación |
| P-03 | Recorrido completo neutralizando | M global (`evidencias/31`, secciones C y F); el arnés no lo completó (`evidencias/26`, ruta 2) | Aprobado (solo manual) |
| P-04 | Recorrido completo sin neutralizar | `evidencias/26` ruta 1 (victoria sin teletransportes) + M global | Aprobado |
| P-05 | Persistencia tras derribo/R | `evidencias/25` (B3–B4: Este y neutralización se conservan) + M global | Aprobado |
| P-06 | Controles | F1-07 (`ACTA_F1-07.md`) + M global | Aprobado |
| P-07 | Patrulla, detección, persecución | F2-01 (`evidencias/01`) + regresión F2-03 (`evidencias/12`) + M global | Aprobado |
| P-08 | Empuje y gravedad en 3 objetos, D-023 | F1-07 + D-023 (`evidencias/08`) + M global | Aprobado |
| P-09 | Alcance, oclusión, recarga | F1-07 (P-07..P-13 de F1) | Aprobado |
| P-10 | Manipular sin neutralizar | F2-02 (`evidencias/03`, `06`) + M global (sección B) | Aprobado |
| P-11 | Dos soluciones (Fall e Impact) | F2-03 (`evidencias/07`, `09`, `11`, `12`) + M global (sección C) | Aprobado |
| P-12 | Negativos de neutralización | F2-02 (`evidencias/04`, `06`) y EditMode de `SentinelImpactRules` | Aprobado |
| P-13 | Estabilizadores: mantener E, interrupciones, alcance | F2-04 (`evidencias/13`, `14`) + «Equilibrada» | Aprobado |
| P-14 | HUD y orientación | F2-06 (`capturas/28a`, `28b`), F2-05 §2 ter + «Sí, enseguida» | Aprobado |
| P-15 | Caídas | F2-05 (`evidencias/20`, `25`) | Aprobado |
| P-16, P-17 | Cajas fuera de zona, origen ocupado | F1-07 (P-16..P-21 de F1); sin cambios en `BodyRecovery` desde F1 | Aprobado |
| P-18 | Cajas atascadas dentro | F2-04 (`evidencias/17`: caja contra el panel, activación desde otro lado) | Aprobado |
| P-19 | Cuerpo del Centinela (D-025) | F2-05 (`evidencias/21` C2/C3) + F2-04 (`evidencias/18`) | Aprobado |
| P-20 | Poses parcialmente ocupadas | F2-05 (`evidencias/24` pasos 6–7) | Aprobado |
| P-21 | Todas las poses ocupadas + R | F2-05 (`evidencias/24` paso 8, `25` A1–A4) | Aprobado (recarga deducida, declarada) |
| P-22 | Compuerta y nicho | F2-04 (`evidencias/13`, `14`, `17` A/E) | Aprobado |
| P-23 | Plataforma y rampa | F2-04 (`evidencias/18`), F2-06 (`evidencias/26` ruta 1) + M global | Aprobado |
| P-24 | Victoria | F2-05 (`evidencias/20`, `25`) + EditMode | Aprobado |
| P-25 | R de emergencia | F2-05 (`evidencias/21` repeticiones, `25` B4) + M global | Aprobado |
| P-26 | Recarga de escena | F2-05 (`evidencias/20` F, `25` B7) | Aprobado |
| P-27 | B-6, reaparición junto al Centinela | `evidencias/29` (antes: 6/6 derribos) y `30` (después de D-026: 0/6) + «Sí, justo» | Aprobado |
| P-28 | Foco, Esc y Alt-Tab | Sin prueba específica; el usuario no informó problemas (M global) | **Aprobado** (2026-11-14: A2 de F3-08 y robustez de F4-06, usuario) |
| P-29 | Regresión de `Sandbox_Laboratorio` | F2-06 (`F2-06_EVIDENCIAS.md` §2) | Aprobado |
| P-30 | Consola | 0 errores y 0 advertencias en todas las sesiones de F2 | Aprobado |
| P-31 | Rendimiento (FPS) | 2026-11-11, HEAD `1b9e18b`, `evidencias/32` (resumen + serie por frame): Editor, `Mision_Laboratorio`, vista Game 1280×609 enfocada, 0 pérdidas de foco, 0 saltos de numeración, 3 ventanas de 60,002 s. (a) quieto con Centinela patrullando: N 26 144, **435,7 FPS medios**, peor frame 13,42 ms (74,5 FPS), p99 5,06 ms. (b) carga sintética, gravedad/empuje cada 1,5 s (40 aplicaciones aceptadas): N 27 045, **450,7**, peor 13,17 ms (75,9), p99 5,52 ms. (c) carga sintética, expulsión de caja y derribo alternos cada 2,5 s (12 + 12): N 27 370, **456,2**, peor 13,47 ms (74,2), p99 5,63 ms. Agregado: N 80 559 en 180,005 s, 447,5 FPS medios; ningún frame > 20 ms; consola 0/0. Recalculado desde el CSV con cifras idénticas. Desviación del plan aceptada por el usuario: (b) no es un recorrido andando sino carga sintética con el jugador quieto. Un intento previo se perdió sin datos (Editor cerrado antes de exportar) | Ejecutado (informativo: sin umbral aprobado; Editor ≠ build, repetir en F4-05) |

## Balance (B-2..B-6)
| Punto | Conclusión |
|---|---|
| B-2 (gravedad) | Mantener: el usuario la encontró equilibrada |
| B-3 (arrastre de cajas) | Mantener: no apareció en la partida del usuario; se vigila |
| B-4 (E 1 s, 2,5 m) | Mantener: «Equilibrada» |
| B-5 (derribo, R) | Mantener |
| B-6 (reaparición) | Resuelto con D-026 (gracia de 3 s que también impide la detección): «Sí, justo» |

## Pendiente para cerrar F2-07 (cerrado el 2026-11-14)
- ~~P-28~~: aprobado el 2026-11-14 (A2 de `../F3/F3-08_PRUEBAS_MANUALES.md` y robustez de `../F4/ACTA_F4-06.md`, usuario).
- ~~P-31~~: ejecutado el 2026-11-11 (`evidencias/32`).
