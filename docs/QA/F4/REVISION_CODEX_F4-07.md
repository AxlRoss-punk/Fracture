# Revisión de Codex del cierre F4-06/F4-07 (1.ª, 2026-11-14)

Revisión sobre el diff sin commit de `02f8517`. Veredicto: **no integrable todavía** (0 altas, 2 medias, 2 bajas). Correcciones aplicadas por Claude en el mismo commit; la 2.ª revisión se interrumpió a petición del usuario y está **pendiente**.

**Veredicto: no integrable todavía.** Revisados los 9 archivos del diff sin commit sobre `02f8517`, incluidos los nuevos con intent-to-add. Sin hallazgos de severidad alta.

- **Media — F4-05 se cierra con verificaciones pendientes.** [ACTA_F4-05.md:3](D:/RV/Fracture/docs/QA/F4/ACTA_F4-05.md:3) declara «Completado», pero siguen faltando ventanas b/c y mediciones válidas del cliente. La revalidación aporta individual y un host **inválido por falta de foco**. El [plan:60](D:/RV/Fracture/docs/QA/F4/PLAN_F4-05_AUDITORIA.md:60) exige mantener F4-05 pendiente si falta una medición; D-034 exige FPS en red con carga física. Completar esa auditoría antes de certificar el cierre 38/38.

- **Media — La evidencia enlazada no acredita la revalidación de red.** [ACTA_F4-06.md:41](D:/RV/Fracture/docs/QA/F4/ACTA_F4-06.md:41) afirma 2/2 jugadores, Direct, RTT medio 23 ms y ausencia de errores, pero enlaza únicamente un resumen FPS que no contiene esos datos. Adjuntar los registros de ambos procesos y la identificación de la ejecución, o retirar las afirmaciones no respaldadas.

- **Baja — Residuales de F3-06 sin correspondencia inequívoca.** [CHECKLIST_MVP.md:42](D:/RV/Fracture/docs/CHECKLIST_MVP.md:42) cita «1, 4b, 5 y 8» como no bloqueantes, pero el documento referenciado contiene varias numeraciones y ninguna entrada «4b». Hay correcciones identificables de orden del tick, disponibilidad y época; no detecté un bloqueo técnico nuevo por lectura. Falta registrar brevemente qué hallazgo corresponde a cada número, su resolución y la verificación pendiente.

- **Baja — Persisten pendientes contradictorios.** [ACTA_F2-07.md:37](D:/RV/Fracture/docs/QA/F2/ACTA_F2-07.md:37) aprueba P-28, mientras su sección final todavía lo exige para cerrar. El checklist también conserva «Falta P-28». El `.docx` mantiene al final la sincronización del 03/11 y F0/F1. Actualizar esos textos o identificarlos expresamente como antecedentes.

Comprobado con **`python -I`**: `.docx` íntegro y XML válido; coinciden los 47 IDs y estados con Markdown: 38 completados y 9 pendientes. El ZIP pasa CRC; sus SHA-256 y el del ejecutable coinciden con el acta.

La aceptación «Todo Sí» y sus limitaciones están registradas. El alcance del MVP es compatible con GDD v1.0 y D-003; la campaña y GDD v1.1 quedan explícitamente pendientes. No modifiqué archivos ni ejecuté Unity.

## 2.ª revisión (2026-11-14, sobre 91e82bd)

**Veredicto: no integrable.** Revisado `02f8517 → 91e82bd`: 0 altas y 3 medias.

- **Media — M1 sigue abierta.** [ACTA_F4-05.md:3](/D:/RV/Fracture/docs/QA/F4/ACTA_F4-05.md:3) declara completada la auditoría, aunque faltan las ventanas b/c y los CSV de las nuevas capturas. El [plan:60](/D:/RV/Fracture/docs/QA/F4/PLAN_F4-05_AUDITORIA.md:60) exige mantenerla pendiente si falta una medición; [D-034](/D:/RV/Fracture/docs/DECISIONES.md:37) incluye revalidar FPS en red con carga física. **Registrar la limitación no basta:** no tener umbral elimina un criterio numérico de aprobación, pero no las mediciones exigidas. F4-05 debe seguir abierta hasta completarlas o aprobar expresamente un cambio del protocolo compatible con D-034. Entretanto, corresponde retirar el cierre 38/38.

- **Media — Las capturas del host empiezan con un solo jugador.** [Measure-NetFps.ps1:14](/D:/RV/Fracture/tools/Measure-NetFps.ps1:14) espera `Playing`, que ya ocurre con 1/2. En [red_host_a_host.log:49](/D:/RV/Fracture/docs/QA/F4/evidencias/F4-06_respaldo/red_host_a_host.log:49) comienza la medición y después aparece 2/2; sucede también en [red_host_b_host.log:49](/D:/RV/Fracture/docs/QA/F4/evidencias/F4-06_respaldo/red_host_b_host.log:49). Por tanto, esos resultados no acreditan 60 segundos completos en 2P. Iniciar calentamiento y captura después de confirmar 2/2 y repetir ambas corridas.

- **Media — El script puede mostrar un resumen antiguo.** [Measure-NetFps.ps1:18](/D:/RV/Fracture/tools/Measure-NetFps.ps1:18) lee un archivo persistente identificado únicamente por `$Label`. Al repetir una etiqueta, si el proceso termina antes de exportar, puede mostrar el resultado anterior. Usar una etiqueta única por ejecución y exigir un resumen nuevo coincidente con el registro del proceso; abortar ante conexión o exportación incompletas.

**M2, B1 y B2 quedan atendidas.** Los pares de registros identifican las mismas salas y los resúmenes de red coinciden con sus logs.

Comprobado con **`python -I`**: `.docx` con CRC correcto, 17 XML/relaciones bien formados y 47 IDs/estados coincidentes con Markdown: 38 completados y 9 pendientes. Sincronización actualizada al 14/11.

No modifiqué archivos ni ejecuté Unity o nuevas mediciones.

**Resolución:** medias 2 y 3 corregidas en `tools/Measure-NetFps.ps1` y host 2P repetido (2/2 antes de medir). Media 1: el usuario aprobó D-040 (postura de Claude) frente a la postura de Codex.

## 3.ª y 4.ª revisión (2026-11-14, cambios sobre 91e82bd)
- 3.ª: 0 altas, 1 media: el script aceptaba el primer «2/2» aunque el cliente se perdiera después. D-040 recoge fielmente ambas posturas y la elección del usuario; cifras coherentes entre actas, checklist y PROGRESO (927,1 / 788,6 / 793,1 / 710,9 FPS).
- Corrección: el último estado antes de medir debe ser 2/2 y se rechaza cualquier pérdida hasta el resumen (r2_host_a/b → válidas; corrida antigua y caso sintético de pérdida → rechazados).
- 4.ª: **sin hallazgos; integrable.**
