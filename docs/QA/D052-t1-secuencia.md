# D-052 — Secuencia de eventos de T1 continuo

Estado: **En revisión — No verificado en Unity**. Rama `codex/D052-t1seq`; base y HEAD `677dcb5b4bfad3feeebe7f81404ea040c8427b64`. Sin commit.

Diagnóstico: **(a), defecto de normalización**, al aplicar el plan de esperas de T1 preparado al recorrido continuo. También hay diferencias legítimas de tiempo de recorrido y de espera a las patrullas, como contempla (c). En estas capturas no aparece evidencia de (b): los mismos cuatro eventos, causas, habilidades y poses finales coinciden; la diferencia temporal residual cumple el margen existente de 0,05 s. Esto no demuestra equivalencia de todas las trayectorias ni igualdad de duración real.

## Evidencia y causa

Se consultaron `AGENTS.md`, `docs/QA/D051-qa-prologo.md`, los scripts del comparador y las clases `Equivalence*` pertinentes, incluida la emisión de observaciones en `EquivalenceWorld`/`EquivalenceRunner`. No se releyó el GDD. Las capturas no están copiadas al worktree: se leyeron desde `D:/RV/Fracture/QA_Salida/F5/D051/`, sin modificarlas.

Las dos capturas continuas son `T1_prologo_cont` (`d051_t1_cont`) y `T1_ref_c12_continuo` (`ref`). Se leyeron sus informes y los tres CSV de roles, con validación completa del lector `EquivCsv.cs`. En ambas, los únicos estados de `secuencia_eventos` son neutralización S1, objetivo A, objetivo B y victoria. No hay capturas, reinicios ni estados adicionales. Host y Cliente comparten los ticks de origen.

En la base, `tools/Compare-Equiv.ps1:294`, `New-EquivClock` exigía cuatro filas `stage_wait`: `C2_impacto` y `B`, cada una con `waiting/ready`. `EquivalenceInputSequence` habilita `Continuous` solo para T1 y reduce su tramo B a dos segundos (`EquivalenceSequence.cs:352`). `EquivalenceWorld.PrepareContinuous` emite once llegadas `route_wait`, una partida `route_departure`, la ventana de tiro `stage_wait/C2_impacto`, una ventana `route_window/C3` que puede reabrirse y otro `route_wait/B` con `phase=cruce_S2`. **No emite `stage_wait/B`**. El reloj del guion descuenta esos intervalos mientras la simulación continúa (`EquivalenceSequence.cs:389`).

Por ello el constructor antiguo devolvía `null` antes de reconstruir el reloj: encontraba dos filas `stage_wait`, frente a las cuatro exigidas, y además ignoraba las esperas de recorrido. El mensaje «reloj/confirmación de origen incompleto» no distinguía esta causa de una confirmación ausente. Las confirmaciones `objective_confirmed` A/B y `victory_confirmed` sí existen en los tres CSV. La neutralización autoritativa no necesita otro evento `_confirmed`: usa su tick local; el Cliente recibe su `source_tick` por el relé existente.

Ejemplos de `T1_prologo_cont`, en segundos:

| Evento | Observación Offline | Observación Host | Lógico Offline | Lógico Host/Cliente |
|---|---:|---:|---:|---:|
| neutralized/S1/1 | 32,999987 | 34,546875 | 12,419995 | 12,421875 |
| objective/A/1 | 48,219981 | 49,718750 | 19,019992 | 19,000000 |
| objective/B/1 | 81,159968 | 87,546875 | 26,019990 | 26,000000 |
| victory//1 | 82,859967 | 89,265625 | 27,019989 | 27,000000 |

El origen del guion es tick 137 a `dt=0.019999992102384567` en Offline y tick 822 a `dt=0.015625` en Host. No se comparan esos ticks absolutos entre composiciones. Las confirmaciones de A son ticks 2548/4004; las de B, 4195/6425; las de victoria, 4280/6535. En Cliente se usan esos ticks fuente, no su llegada.

La espera de partida hacia S1 dura 6,879997/8,546875 s; la ventana C3, 0/1,468750 s; la autorización de cruce S2, 12,879995/16,281250 s. Son intervalos registrados por el arnés; no offsets calculados a partir de los resultados de juego. Explican las diferencias acumuladas. La referencia anterior presenta los mismos cuatro tiempos lógicos de la tabla, aunque sus tiempos reales son distintos: S1 a 35,719986/26,281250 s y victoria a 85,579966/75,781250 s.

## Corrección y criterio

Solo se modifica el comparador y su suite pura. Se reconstruye el reloj de **T1 con `teleport=False`**, exigiendo:

- Los once `qa_clock` del catálogo, en orden, con nombre, índice, época, tiempo lógico y origen coherentes.
- Cada par `waiting/ready` esperado, incluida la distinción entre autorización de cruce B y llegada B. Ningún par puede faltar, duplicarse, solaparse ni terminar en timeout.
- Duraciones compatibles con ticks/dt fuente, y los presupuestos existentes: llegada 12 s, partida y tiro S1 16 s, cruce y ventana C3 21 s. C3 conserva el límite absoluto al reabrirse y el tiempo activo entre reaperturas, hasta el umbral de disparo de 0,3 s del guion.
- Corroboración de todos los anclajes contra el tiempo transcurrido menos las esperas. No se usa ningún evento de juego como origen ni se reajusta el reloj por resultado.
- Confirmaciones originales para objetivos/victoria y tick fuente de neutralización en Cliente. Solo se resta la parte de una espera anterior al evento; la victoria puede ocurrir durante la llegada a salida.

Se conserva **0,05 s** como umbral residual Offline-red y se conserva el criterio de observación Host-Cliente. Un desfase real que solo se explica con estas esperas se informa como **CONOCIDA**, con los tiempos brutos y el máximo residual todavía visibles; no se transforma en PASA. La duración real y el recorrido siguen requiriendo sus comprobaciones específicas. No se aplica este criterio a otros casos, a una comparación preparado/continuo ni a capturas con colocación artificial.

Una captura adicional, identidad/orden distintos, confirmación ausente, reloj incompleto o residual excesivo siguen fallando. No se cambian gameplay, fuerzas, velocidad, navegación, tolerancias de poses, esquema CSV ni generación del arnés.

## Archivos y validación

| Archivo | Cambio |
|---|---|
| `tools/Compare-Equiv.ps1` | Plan continuo completo en la reconstrucción del reloj y diagnóstico CONOCIDA específico. |
| `tools/Test-Compare-Equiv.ps1` | Fixture pura con 50/64 Hz, orígenes distintos y llegada retrasada; positivos y controles negativos. |
| `docs/QA/D052-t1-secuencia.md` | Este informe. |

La suite `tools/Test-Compare-Equiv.ps1` ejecutó **213 comprobaciones; cero fallos** (176 anteriores y 37 nuevas). Incluye reaperturas C3 con tiempo activo entre ellas, límite absoluto, pares incompletos, dt/tick contradictorios, anclajes falsos/ausentes, orden/identidad, captura adicional, origen ausente en Cliente, objetivos con residual de 0,046875/0,0625 s, victoria retrasada después de llegar y transporte Host-Cliente fuera de margen. Log: `Temp/D052-t1seq/tests.log`.

La reproducción de `secuencia_eventos` sobre los CSV reales de ambas capturas continuas da **CONOCIDA** en Offline-Host y Offline-Cliente, con máximo residual **0,019992489367723465 s**. Host-Cliente conserva PASA.

La comparación completa de informes se ejecutó mediante `Temp/D052-t1seq/Replay.ps1`, conservando originales y exportando otros CSV dentro del worktree. Se verificaron las **96 filas de cada informe** en orden, con estos resultados:

| Captura reprocesada | PASA | CONOCIDA | SIN EVIDENCIA | FALLA | Cambios respecto al original |
|---|---:|---:|---:|---:|---|
| `T1_prologo_cont` | 60 | 6 | 30 | 0 | Solo dos `secuencia_eventos`: FALLA → CONOCIDA. |
| `T1_ref_c12_continuo` | 60 | 6 | 30 | 0 | Solo dos `secuencia_eventos`: FALLA → CONOCIDA. |
| `T1_prologo_tp` | 52 | 8 | 36 | 0 | Ninguno: estados y detalles idénticos. |

Las otras 94 filas de cada captura continua también son idénticas en estado y detalle. Log: `Temp/D052-t1seq/replay.log`; informes: `Temp/D052-t1seq/<captura>_comparacion.csv`. Tras afinar la guarda de reapertura C3 se volvieron a verificar las nueve secuencias con el código final contra esos informes completos, sin diferencias. Las capturas reales no tienen reaperturas C3; esa variante se cubre con las pruebas puras.

La sintaxis de ambos scripts y `git diff --check` pasan. Estos son reprocesados de evidencia existente, no nuevas partidas observadas.

Reproducción manual de una captura desde la raíz del worktree:

```powershell
$tools = Join-Path $PWD 'tools'
$capture = 'D:/RV/Fracture/QA_Salida/F5/D051/T1_prologo_cont'
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $tools 'Test-Compare-Equiv.ps1')))) -ToolsDirectory $tools
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $tools 'Compare-Equiv.ps1')))) -ToolsDirectory $tools `
    -Offline (Join-Path $capture 'equiv_d051_t1_cont_Offline.csv') `
    -HostCsv (Join-Path $capture 'equiv_d051_t1_cont_Host.csv') `
    -ClientCsv (Join-Path $capture 'equiv_d051_t1_cont_Cliente.csv') `
    -Output (Join-Path $PWD 'Temp/D052-t1seq/comparacion_manual.csv')
```

No hay C# modificado que requiera recompilación o pruebas EditMode nuevas. No se ejecutaron Unity, una build ni nuevas partidas. Nada que conectar en el Editor ni scripts nuevos que importar. Pendiente de Claude: revisar el diff, integrar cuando corresponda y conservar la distinción entre CONOCIDA y PASA al registrar el resultado. Los registros de avance no se editaron.
