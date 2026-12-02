# D-051 — Prólogo del arnés QA con dispositivo bloqueado

Estado: **En revisión — No verificado en Unity**. Rama `codex/D051-qa`; base y HEAD `7908a229456ae39f9c705f1b763c5fd09904b4c5`. Cambios sin commit. Se revisó y completó el parcial de la sesión anterior, sin rebase.

El arnés de N1 identifica las piezas 1001/1002, camina hasta su aproximación por el sur, apunta al centro transformado del `BoxCollider` del hijo `Visual` y mantiene E. Solo continúa cuando el snapshot del adaptador activo confirma época válida, ambas piezas, ensamblaje y permisos de Empuje/Gravedad con el bloqueo activo. No llama directamente a la recogida ni altera permisos, piezas o física del juego.

En Offline recoge el operador. En cooperativo recoge el host si tiene guion; si el host está `Quieto`, recoge el cliente. El otro rol espera su snapshot vigente; el cliente espera la réplica. `-Teleport` usa el mismo prólogo caminando: las colocaciones QA comienzan después del ensamblaje. Una partida ya ensamblada por la autoridad también puede continuar, manteniendo el bloqueo.

Durante la preparación no se emiten disparos, saltos ni R. El reloj del caso y el de observación permanecen detenidos, y no se registran frames de rendimiento. La preparación tiene un timeout separado de 45 s de simulación. Las ventanas originales de T1, el catálogo de 60 s de T12a y las esperas existentes de Centinela permanecen intactos; no se ampliaron tolerancias. Un reinicio completo exige otro prólogo y excluye también ese tiempo de preparación. Mantener E no confirma por sí solo ninguna recogida.

## Archivos

| Estado | Archivo | Cambio |
|---|---|---|
| Nuevo | `Assets/01_Scripts/Contracts/EquivalenceDevicePrologue.cs` | Estado puro de preparación, confirmación, timeout, aproximación y llegada. La observación repetida del primer tick no duplica `waiting` ni revoca la llegada. |
| Modificado | `Assets/01_Scripts/Contracts/EquivalenceCsv.cs` | El reloj observado puede excluir preparación sin dejar de observar los ticks. |
| Modificado | `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Entrada y reloj suspendidos hasta el montaje; preparación renovada tras R completo. |
| Modificado | `Assets/01_Scripts/QA/EquivalenceRunner.cs` | Activación por rol, exclusión de preparación de tiempo/frames y aborto si falla. |
| Modificado | `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Resolución de piezas por ID, navegación y apuntado al collider; observación de snapshots y transiciones. Impide colocaciones del peer antes del montaje. |
| Nuevo | `Assets/Tests/EditMode/EquivalenceDevicePrologueTests.cs` | 20 casos puros: T1/T12a, reloj proyectado, réplica retrasada, arranque parcial, timeout, reinicio, geometría de aproximación e idempotencia. |
| Modificado | `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs` | 3 casos de escena: barrido con cápsulas Offline/Fusion, rayo a ambas piezas y salida de la segunda pieza hacia C1. Usa el puerto y alcance serializados de N1. |
| Nuevo | `docs/QA/D051-qa-prologo.md` | Este informe. |

No se editaron escenas, prefabs, assets, `.meta`, paquetes ni registros de avance.

## Evidencia externa

Compilación mediante `tools/Compile-N1b.ps1`, con las referencias Bee del proyecto y Roslyn del SDK .NET 10.0.401: **11 ensamblados compilados, cero errores**. Incluye producción, QA y todas las pruebas EditMode. Persisten avisos de APIs obsoletas; no sustituyen el weaving ni una build de Unity.

| Fixture ejecutada fuera de Unity | Casos aprobados |
|---|---:|
| `EquivalenceDevicePrologueTests` | 20 |
| `EquivalenceSequenceTests` | 50 |
| `EquivalenceArgumentsTests` | 76 |
| `DeviceAssemblyRulesTests` | 35 |
| `EquivalenceImpactReplayTests` | 8 |
| `EquivalenceCsvTests` | 17 |
| `QaObservationMessageTests` | 29 |
| **Total de la ejecución final** | **235; 0 fallos** |

Logs reproducidos en este worktree:

- `Temp/D051-qa-compile/compilacion-reanudacion-final.log`
- `Temp/D051-qa-compile/pruebas-puras-reanudacion-final.log`

Una ampliación diagnóstica previa también ejecutó `EquivalenceContinuousRouteTests`: pasaron 90 casos; `SweepIncludesCrateVolumeAndRejectsStepAheadWhileAllowingQuantizedFloorSupport` no pudo ejecutarse porque `Bounds.Internal_Contains` requiere el motor nativo (`SecurityException: ECall methods must be packaged into a system module`). Ese caso queda pendiente en Unity y no está contado como aprobado en el total final. El intento está conservado en `Temp/D051-qa-compile/pruebas-puras-reanudacion.log`.

Los tres casos nuevos de escena solo se compilaron. `git diff --check` pasó. No se ejecutó el Editor ni una build del juego.

## Salida de Run-N1Qa

`tools/Run-N1Qa.ps1`, el esquema CSV v1 y `tools/Compare-Equiv.ps1` no cambian.

En cada `equiv_<run>_<rol>.csv` aparecen estos eventos de preparación:

- `run_start.detail` incorpora `device_prologue=required;clock=after_device`; conserva la duración declarada original.
- `device_snapshot`: cambios de snapshot observado, con época, presencia de 1001/1002 y ensamblaje en `value`; `detail` indica bloqueo, permisos y procedencia `authority` o `replicated`.
- `device_prologue`: `waiting` al comenzar/seleccionar una pieza, `ready` al confirmar el ensamblaje, o `timeout`. Incluye objetivo, rol recolector, época y `preparation_s`.
- Las filas habituales `input_submitted`/`input_consumed` conservan movimiento, orientación y E del prólogo, sin usos de habilidad. El tiempo `t` sigue en cero durante el primer prólogo; los ticks y `source_tick` conservan su valor real. Tras un reinicio, `t` conserva el acumulado anterior durante la nueva preparación.

No hay filas `frame` durante la preparación. Tras `ready` empiezan las etapas originales del caso y la medición. **No se añaden métricas del dispositivo a `comparacion.csv`**: las filas nuevas son eventos en los CSV de cada rol. El comparador conserva sus criterios; este cambio no convierte una ausencia de evidencia en un aprobado. Si falta configuración, el bloqueo está apagado, los recogibles son ambiguos/faltan o vence el plazo, la corrida aborta y queda sin evidencia.

## Qué debe ejecutar Claude

1. Importar los dos scripts nuevos y conservar sus `.meta`. No hay componentes nuevos que conectar a escenas o prefabs. Revisar el diff, ejecutar EditMode completo —incluidos `EquivalenceDevicePrologueTests`, los tres casos nuevos de `EquivalenceRouteSceneTests` y el barrido pendiente— y generar una build actualizada con weaving de Fusion.
2. Con el dispositivo bloqueado y las dos piezas actuales, ejecutar las tres corridas siguientes en carpetas nuevas. `$build` debe apuntar a esa build; los comandos se ejecutan desde la raíz donde Claude la integra:

```powershell
./tools/Run-N1Qa.ps1 -Build $build -Scenario T1 -Teleport -Mode All -RunId d051_t1_tp -OutputDirectory QA_Salida/F5/D051/T1_prologo_tp
./tools/Run-N1Qa.ps1 -Build $build -Scenario T1 -Mode All -RunId d051_t1_cont -OutputDirectory QA_Salida/F5/D051/T1_prologo_cont
./tools/Run-N1Qa.ps1 -Build $build -Scenario T12a -Teleport -Mode All -RunId d051_t12a -OutputDirectory QA_Salida/F5/D051/T12a_prologo
```

3. Repetir T1 preparado y continuo con `-Mode Coop -HostScenario Quieto -ClientScenario T1`, usando otra carpeta y RunId por corrida, para observar que recoge el cliente y el host espera. T12a también admite esa inversión con `-ClientScenario T12a`.
4. Comprobar los CSV/logs de cada rol: bloqueo activo, recogida 1001/1002, snapshot final ensamblado y `device_prologue=ready` antes del primer disparo; cliente confirmado por réplica; ausencia de `qa_teleport`/`qa_body_place` durante el prólogo; ausencia de `frame` durante preparación y ventana medida de T12a posterior al montaje. Mantener el foco durante la medición de rendimiento.
5. Revisar `comparacion.csv`: hitos, usos/resultados, causas y poses con las reglas existentes, además de `errores.csv`. La corrida preparada seguirá señalando `recorrido_continuo_*` como `SIN EVIDENCIA`; solo T1 sin `-Teleport` acredita recorrido continuo si completa sus comprobaciones. Conservar las diferencias o carencias reales que informe el comparador, sin ampliar márgenes.

Quedan pendientes la revisión de Claude, el importado/weaving, EditMode en Unity y las corridas observadas Offline/Host/Cliente. No se acredita todavía que T1 o T12a pasen en build.
