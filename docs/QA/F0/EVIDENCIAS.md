# Evidencias de la fase F0

Archivos conservados para que cada afirmación de los registros pueda comprobarse. Generados por Claude; revisados en lote por Codex (D-019).

| Tarea | Evidencia | Archivo | Qué demuestra |
|---|---|---|---|
| F0-03 | Logs de Unity en modo batch (extracto) | `f0-03_logs_batch_extracto.txt` | `-batchmode` explícito. Ejecuciones 1 y 2 (Library copiada desde la ruta larga): salida 0 pero 2 líneas de error «Host type is not matching». Ejecución 3 (Library regenerada en `D:\RV\Fracture`): 59 paquetes, salida 0, **0 errores** |
| F0-03 | Editor con ventana | `Logs/Editor.log` del proyecto (no versionado) | `BatchMode: 0`; 0 errores y 0 advertencias al abrir (comprobado el 2026-11-01 y de nuevo por `read_console` de UnityMCP el 2026-11-02) |
| F0-04 | Prueba de Smart Merge | `docs/GIT.md` («Probado el 2026-11-01») | Ediciones contiguas en `PC_RPAsset.asset` mezcladas solas (exit 0; control sin driver exit 1); mismo valor = conflicto (exit 1) sin colgarse |
| F0-05 | Verificación de la escena por UnityMCP (2026-11-02 09:58) | Este documento, sección siguiente | Contenido, ausencia de superposiciones, foso y rampa |
| F0-05 | Captura de vista general | `f0-05_vista_general.png` | Disposición de suelo, foso, paredes, plataformas y cajas (anterior a la contención del foso, que queda bajo el suelo y no se ve desde arriba) |
| Registros | Validación XSD de `CHECKLIST_MVP.docx` frente a la versión de `4331d3e` | `xsd_checklist_docx.txt` | `All validations PASSED!` (301 → 306 párrafos) |

## Verificación de `Sandbox_Laboratorio.unity` (UnityMCP, `execute_code`, 2026-11-02 09:58)
```
escena=Assets/Scenes/Sandbox_Laboratorio.unity cargada=True
suelos=4 paredes=5 plataformas=3 foso=8 manipulables=5 conRigidbody=5 spawns=2 camara=True luz=True
superposiciones=ninguna
raycast_foso_primer_solido=Foso_Fondo@-8,00 trigger_Zona_Caida_antes_del_fondo=True
rampa_extremo_alto=(-10.00, 2.05, -5.47) (Plataforma_Oeste tope 2.00)
```
Consola de Unity (`read_console`, errores y advertencias): 0 entradas.

## Pendiente que no se puede probar en F0
- Acceso en solitario a `Plataforma_Este` (3 m): se demuestra en F1-07/F2-03 con el jugador real. Hasta entonces no se coloca ahí ningún objetivo obligatorio.
- Pérdida de foco con `runInBackground: 1`: se prueba en una build de host y cliente (F3-07).
