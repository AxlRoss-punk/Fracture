# F2-05 — Revisión de Codex sobre la parte de Claude (rango `e1482f3..905558f`, 2026-11-04)

Transcripción literal del informe de Codex (solo lectura, sin ejecutar Unity).

Revisado `e1482f3..905558f`. **No detecté bloqueantes técnicos en assets o conexiones**, pero falta evidencia para dar F2-05 por verificada.

- **Media — [F2-05_EVIDENCIAS.md:26](D:/RV/Fracture/docs/QA/F2/F2-05_EVIDENCIAS.md:26):** «no se perdió nada» no demuestra persistencia: ambos estabilizadores se activaron **después** de los derribos. Tampoco hay reaparición posterior a la neutralización forzada. Repetir caída y R con un estabilizador activado y el Centinela neutralizado.

- **Media — [F2-05_EVIDENCIAS.md:33](D:/RV/Fracture/docs/QA/F2/F2-05_EVIDENCIAS.md:33):** la recuperación bloqueada se resuelve retirando cajas mediante el arnés; R se prueba posteriormente estando activo. Falta demostrar R 4 s **manteniendo todas las poses ocupadas**, sin intervención externa. También faltan Play de poses alternativas/reserva en Inicio y victoria en orden Este→Oeste, exigidos por la verificación del diseño. Ejecutarlos o declararlos pendientes.

- **Media — [GUIA_PRUEBA_MANUAL_F2.md:34](D:/RV/Fracture/docs/QA/F2/GUIA_PRUEBA_MANUAL_F2.md:34):** siguiendo las secciones anteriores, ya se alcanzó Norte y probablemente se neutralizó al Centinela: el paso 19 no devolverá al Inicio y el 20 no podrá comprobar persecución. Indicar reinicio completo antes de E y sus precondiciones.

- **Baja — [F2-05_EVIDENCIAS.md:24](D:/RV/Fracture/docs/QA/F2/F2-05_EVIDENCIAS.md:24):** los 0,81 m se midieron en t=40,14, después del derribo registrado en t=40,02. No acreditan la distancia exacta al derribar. Corregir la descripción o medirla dentro del evento.

- **Baja — [F2-05_VICTORIA_FALLO.md:14](D:/RV/Fracture/docs/LevelDesign/F2-05_VICTORIA_FALLO.md:14):** dice que Norte excluye el nicho, pero su volumen cubre x=±15 y z=9,5–15, incluyendo `Zona_Salida`. Ajustar texto o geometría.

La síntesis y D-025/P-010 reflejan sustancialmente ambas posturas y la aprobación registrada. Retry, matriz 9↔11, máscaras, build settings, datos y referencias son coherentes; Sandbox solo tiene `_solidLayers`, pues carece de interacción. Los intentos inválidos y la neutralización forzada están declarados.

Sin modificaciones ni ejecución de Unity; el C# permanece idéntico a `cc0261e`.

## Segunda revisión (rango `905558f..0eab1b5`, 2026-11-05)

Revisado `905558f..0eab1b5`. **Sin hallazgos altos, medios ni bajos; no hay bloqueantes en este rango.**

Los cinco hallazgos previos quedan atendidos:

- Evidencia **25/B1–B6**: Este activo y Centinela neutralizado persisten tras caída y R; se completa la victoria Este→Oeste.
- Evidencia **24/6–8**: Norte B, reserva Inicio A conservando el checkpoint Norte y bloqueo con seis poses ocupadas.
- Corregidas las precondiciones de la sección E, la descripción temporal de los **0,81 m** y la inclusión del nicho en el volumen Norte.

Las afirmaciones de §2 bis concuerdan con las evidencias 24 y 25. Están declarados los pasos inválidos sin foco, la neutralización forzada, el intento sin preparación y el fallo del detector.

La **«recarga deducida» de A4 es razonable**: pasa de derribado/bloqueado, generación 2, a activo en Inicio, generación 1. Una reaparición normal incrementaría la generación; retirar obstáculos tampoco explicaría ese reinicio. Esto respalda la recuperación con R manteniendo las poses ocupadas, aunque no mide el instante exacto del umbral.

Sin modificaciones ni ejecución de Unity. Sigue pendiente la prueba manual del usuario.
