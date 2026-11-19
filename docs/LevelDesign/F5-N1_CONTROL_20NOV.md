# Control del 20-nov (D-039 p. 8): estado del lote 14–20 nov

Preparado por Claude el 2026-11-19, para que el usuario lo revise. Lote: `F5-N1_LOTE_PROPUESTO.md`, aprobado el 14-nov con D-042. Base: `main` = `d97d5df` (en local, sin subir) más los registros de F5-1.h.

## Estado por fila
| # | ID | Estado | Evidencia breve |
|---|---|---|---|
| 1 | DOC-D039 | En revisión | GDD v1.1, CAMPANA_F5, checklist F5 `.md`/`.docx` y AGENTS/CLAUDE generados. Falta la revisión de Codex de los registros. |
| 2 | F5-1.a | Completado | Escena `Campana/N1_Experimento`, NavMesh propio, laboratorio intacto. |
| 3 | F5-1.b | Completado | 5 cajas; el usuario termina N1 con empuje y gravedad. |
| 4 | F5-1.c | Completado | A/B, checkpoints y salida. T4/T6 dan 0 FALLA. |
| 5 | F5-1.d | Completado | 2 Centinelas. T1 continuo gana en 1P, Host y Cliente; para el usuario ninguno es injusto. |
| 6 | QA-ARN | Completado | Arnés, CSV y comparador; EditMode 1376/1376. |
| 7 | F5-1.e/f | e Completado · f **En pruebas** (revisión de Codex, 19-nov: faltan T7 completo, T8 salida del host y T9) | `-Teleport` 14 corridas con 0 FALLA. T1 continuo en 3 roles. La reentrada en 2P la probó el usuario. |
| 8 | F5-1.g | **En pruebas** (revisión de Codex, 19-nov: FPS en reposo, faltan T12b/c bajo carga y T11 completo) | T11 laboratorio; FPS con el Editor cerrado: 981 / 847 / 870, 0 frames > 20 ms. |
| 9 | F5-MAG | Completado | Banco en 1P y en red (automag); teclado real del usuario U11–U15 PASA. No entra en N1. |
| 10 | F5-1.h | Completado | `docs/QA/F5/N1/ACTA_F5-1.h.md`: sin guía, sin bloqueos, 1P y dos laptops. |

**Resultado (corregido tras la revisión de Codex del 19-nov):** 7 de 10 filas cerradas; F5-1.f y F5-1.g vuelven a En pruebas por falta de evidencia automática (T7–T9, T11 completo y T12b/c bajo carga), y DOC-D039 recibe correcciones menores. Se completan en el lote 21–27 nov. N1 (F5-03) sigue En pruebas hasta cerrar F5-1.f/g; la transición N1→N2 y el progreso son de F5-08.a (P-023).

## Abierto, sin bloquear
- FALLA de equivalencia Offline↔red en T1 continuo (`secuencia_eventos`, `pose_C1`). El usuario la clasificó con la postura de Codex: no hay defecto de jugabilidad demostrado, y la prueba manual no detectó diferencias.
- Duración de N1 en 1P: ≈2 min 18 s. Es corta para un nivel, pero queda como dato de balance para la campaña y no exige cambios ahora. Cualquier ajuste de duración o contenido requiere decisión del usuario.
- Instrumentación: el log del cliente imprime `RTT 0 · conexión None`. Solo afecta al contador QA, no al juego; se propone una revisión menor por parte de Codex.
- Registros de F5-1.h, checklist y PROGRESO: pendientes de la revisión en lote de Codex (D-019).
- `main` está en local y sin subir. Subirlo requiere aprobación del usuario.

## Lote 21–27 nov — **aprobado por el usuario el 2026-11-19** (D-027; control el 27-nov)
1. P-023: transición N1→N2 y progreso, en 1P y 2P.
2. N2 «Campo Magnético»: diseño (Codex) → escena; integrar el magnetismo en N2 con un encuentro obligatorio de gravedad + magnetismo (D-036). Antes, P-020: objetivos genéricos.
3. F5-02: viento sobre objetos, con lógica compartida y adaptadores Offline/Fusion (para N3).
4. Revisión de Codex de DOC-D039 y de los registros del lote.
5. Fin de semana 21–22 nov: preparar el plan B (OpenCode + Kimi K3).
