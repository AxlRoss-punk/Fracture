# QA-ARN — arnés de campaña N1

**En revisión — No verificado en Unity.** Base `51646930dbf1b389f6751aa63c93d043c928695a`, rama `codex/F5-QA-ARN`. D-040/D-041; sin commits. No certifica recorridos ni resultados de rendimiento.

## Preparación y ejecución (Claude)

Importar los `.cs` nuevos y conservar sus `.meta`. No hay componentes que conectar, ni cambios de asmdef: QA runtime compila en `Assembly-CSharp`; argumentos, secuencia y CSV están en `Fracture.Contracts` para que EditMode use las referencias existentes. El RPC añadido a `NetMissionState` requiere recompilar/weavear Fusion; ambos procesos deben usar **la misma build**. Confirmar que el menú de esa build carga `Campana/N1_Experimento` en las dos composiciones. El arnés no redirige escenas ni modifica el laboratorio.

Desde la raíz del proyecto, PowerShell (sin cambiar ExecutionPolicy):

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools')

& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) -Build ./Builds/N1/Fracture.exe -Scenario T1 -OutputDirectory ./Temp/QA-N1/T1-preparado-r1 -Teleport
```

El segundo comando lanza Offline y luego Host+Cliente mediante `Start-CoopLab.ps1`, espera cierre del CSV o timeout, termina únicamente sus procesos y ejecuta los tres pares del comparador. Conserva CSV, logs y manifiesto con hash del `.exe`; adjuntar también commit/hash del paquete completo y XML de pruebas. Cada carpeta debe ser nueva. `-Visible` muestra ventanas; por defecto se ocultan. Una ventana visible **no garantiza foco**.

Para invertir operador y observador:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) -Build ./Builds/N1/Fracture.exe -Scenario T3 -HostScenario Quieto -ClientScenario T3 -OutputDirectory ./Temp/QA-N1/T3-cliente-r1 -Teleport
```

Repetir cambiando `Scenario` a `T2`, `T4`, `T5`, `T6`, `T10`, `T12a`, `T12b` y `T12c`; tres ejecuciones nuevas por variante/operador antes de cerrar regresión. Quitar `-Teleport` para ensayar entrada de recorrido continuo. `-Mode Offline` / `-Mode Coop` ejecutan solo esa composición; los pares sin CSV quedan SIN EVIDENCIA. Es posible usar, por ejemplo, Host `T12b` / Cliente `T12c`; ese ensayo de carga mixta no demuestra equivalencia con una referencia de carga idéntica.

Comparación posterior:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Compare-Equiv.ps1')))) -Offline ./Temp/QA-N1/T1-preparado-r1/equiv_n1_Offline.csv -HostCsv ./Temp/QA-N1/T1-preparado-r1/equiv_n1_Host.csv -ClientCsv ./Temp/QA-N1/T1-preparado-r1/equiv_n1_Cliente.csv -Output ./Temp/QA-N1/T1-preparado-r1/revision.csv
```

Editor: iniciar Unity **con argumentos explícitos**, abrir N1 y entrar en Play mediante Claude. Ejemplo de cola de argumentos, añadida al comando habitual del Editor: `-fracture-individual -fracture-qa-run T6 -fracture-qa-out D:/RV/Fracture/Temp/QA-N1/editor-T6 -fracture-qa-id editor_r1 -fracture-qa-teleport`. Para Host/Cliente usar los argumentos existentes `-fracture-host <sala>` / `-fracture-join <sala>` y añadir `-fracture-qa-peer-run <guion remoto>` a **ambos**. El host QA espera dos avatares antes de arrancar; el reloj remoto empieza al recibir su primera entrada. Al salir de Play se limpian puertos, observadores y suscripciones. Ejecutar las suites sin argumentos QA.

## Qué mide y qué automatiza

Sin `-fracture-qa-run` **y** `-fracture-qa-out` no nace ningún componente QA ni se sustituye entrada. Argumentos incompletos se rechazan. Durante QA, movimiento, giro, salto, selección, disparo, E y R pasan por `PlayerInputReader`, mapeo Fusion y conductores normales. El mapeo QA cachea el tick/generación para no volver a encolar flancos en polls repetidos; el mapeo humano mantiene su ruta. La autoridad de física sigue siendo exclusivamente Offline o host. No se invocan activación de objetivos, neutralización ni recuperación directamente.

| Guion | Intento automático y condición observable | Cobertura que falta |
|---|---|---|
| T1 (51 s) | C1/C2/C3 con empuje, A→B→salida; Impact ambiental | Afinar itinerario/tiros tras Play; confirmar las dos amenazas |
| T2 (59 s) | Rodeos oeste/este, B→A, salida sin neutralizar | Evasión real con IA y geometría |
| T3 (73,5 s) | Gravedad+empuje en C1/C3/C4/C5; gravedad y tres empujes hacia el foso sobre S1 | Contacto, Fall y viabilidad de la ruta requieren observación |
| T4 (43 s) | Expulsión y espera de recuperación de cinco cajas; gravedad previa en las pesadas | Origen ocupado y atasco interior: ensayo dedicado |
| T5 (36 s) | Caída antes de A, A, CP1, caída y captura; reapariciones naturales | Poses ocupadas/fallback y persistencia con S neutralizado |
| T6 (19,3 s) | R 1 s / 2 s / 4,3 s, con liberación; reanudación tras recarga sin arrastrar R | Solicitudes simultáneas por ambos procesos |
| T10 (34,2 s) | Salida con 0/1/2 objetivos, acciones bloqueadas tras victoria y R posterior | Derribo/R/salida en el mismo tick; activo/derribado y jugador dentro al abrir |
| T12a (60 s) | T1 y espera restante | Recorrido continuo y foco real |
| T12b (60 s) | Diez pares gravedad/empuje (un intento cada 3 s); exige diez aceptaciones de cada habilidad y efecto/restauración | Medir por rol con foco; ajustar preparación si no alcanza el objeto |
| T12c (60 s) | Cuatro ciclos de expulsión/espera/caída/reaparición; exige cuatro recuperaciones y cuatro derribos/reapariciones | Medición con foco por rol |
| Quieto | Observador sin acciones; duración del compañero +1 s para recibir eventos finales | No equivale a prueba humana |

T7 (entrada tardía), T8 (desconexión), T9 (dos impulsos y deduplicación), T11 (laboratorio original) y usuario en dos laptops permanecen **SIN EVIDENCIA**. Este arnés deliberadamente solo enlaza N1 y dos Centinelas; no presenta T11 como probado. El comparador no aprueba una T completa porque algunos de sus hitos pasen.

Las coordenadas parten del YAML de N1 en la base (A en `(-6,0,35.5)`, B en `(0,0,49)`, CP1 con poses a y=1, salida z≈54.8). El apuntado consulta los colliders reales. Los nombres C1–C5 del plan se resuelven por zona; los CSV usan **C + CatalogId** estable, cuyo orden puede ser distinto. Conservar el catálogo junto al build.

`-fracture-qa-teleport` usa `FpsMotor.Relocate` o `NetworkCharacterController.Teleport`, con velocidad/apoyo restablecidos. Solo el host coloca el avatar remoto según `peer-run`; el cliente nunca escribe física replicada. T4/T12c colocan la caja cerca del foso antes de disparar; T12b recoloca C1 antes de cada intento, sin cambiar masa, cooldown, fuerzas ni duración/restauración de gravedad. CSV y relé marcan `qa_teleport` / `qa_body_place`, incluidos los observadores. Son **preparaciones artificiales**, y la fila de recorrido continuo queda SIN EVIDENCIA. Sin esa opción, el controlador se dirige a puntos con duración acotada: no hay navegación automática que garantice salvar paredes. Claude debe ajustar ruta/tiempos con Play; un fallo de ruta no autoriza aumentar tolerancias.

## CSV, límites y validación

CSV UTF-8, números invariantes, comillas escapadas y creación exclusiva en la carpeta indicada. Cabecera/tablas incluyen versión, run, guion local/remoto, rol y escena. `seq` ordena registros; `epoch` distingue recargas/reinicios; `t` es tiempo de guion, `tick`/`dt` pertenecen al conductor. La R completa puede saltar el resto de su pulsación al reanudar. Frames contienen dt/FPS, foco y reloj de pared. Entrada enviada y consumida se separan; un intento bloqueado por vida/victoria no implica que `AbilityService` resolviera una acción.

Se registran resultados/uso, poses/rotaciones/velocidades de cajas, gravedad, estados/transiciones y causa de neutralización, A/B, checkpoint, derribo/reaparición, R, reinicio y victoria. El relé QA transmite confirmaciones autoritativas al cliente con `source_tick`, `source_seq` y `arrival_tick`; los snapshots de presentación permanecen separados. No se infiere una causa a partir de una pose. Una RPC ausente al arrancar, cerrar o cambiar época deja evidencia incompleta. La planificación remota parte del primer input recibido y puede tener desfase con el primer poll local; medirlo, no asumir sincronía exacta.

No hay logs por frame, pero serializar CSV, capturar poses y emitir RPC de QA añade coste. Comparar cargas instrumentadas equivalentes; no atribuir sus FPS al juego sin instrumentación. En un PC dos procesos no pueden mantener foco simultáneo: repetir por rol y usar dos laptops para medición completa. FPS/p95 son informativos, sin umbral nuevo; RTT/tipo de enlace quedan en las líneas `[Latencia]` del medidor de red existente, conservadas en los logs. Véase [TOLERANCIAS.md](TOLERANCIAS.md).

Validación local de Codex: 43 comprobaciones PowerShell sintéticas; lógica pura compilada en .NET con stubs mínimos de vectores/botones, determinismo a 50/60 Hz, pulsos, R y CSV; análisis sintáctico Roslyn de C# nuevo/modificado. **No es compilación Unity ni ejecución de las 1063 EditMode / 11 PlayMode.** Claude debe ejecutar las suites completas, revisar XML/consola, probar R Offline y relé Fusion, y construir el ejecutable antes de aceptar.

Origen: puertos/lector inerte y pruebas de entrada de `codex/D038-single` (`893efa2..f60bbce`); secuencia idempotente y `Crossed` corregido de `3986d85`; principios de CSV/validación/cuatro estados del comparador. Se reescribieron mundo, runner, escenarios y lanzador para campaña. Se descartaron Single, ciclos/entrada/menús Individual, argumentos Single, suelos/velocidades inyectados de microcasos, ContactProbe específico de M5, y mediciones de sockets/memoria de `Measure-SingleD038.ps1`. De ese medidor se conserva el patrón de manifiesto, procesos propios, foco y p95, sin sus límites de migración.
