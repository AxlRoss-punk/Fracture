# F5-fix5 — comparación temporal y preparación de N1

2026-11-15. Filas 7–8 del lote aprobado. Rama `codex/F5-fix5`, base/HEAD `f70365902943d9158e68f0016af5768681a83761`. Sin commit, Editor, ejecución del juego ni cambios fuera del worktree. **En revisión — No verificado en Unity.**

Se leyeron AGENTS, GDD v1.0 (solo lectura), MVP, checklist, PROGRESO, DECISIONES/RESPONSABLES, F5_FIX4 y ARNES_CAMPANA. La instrucción de este bloque autoriza los guiones QA, el relé, comparador, pruebas y este informe. Los registros de avance los actualiza Claude.

## Archivos

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Preparación de S1, restauración previa al empuje de C1/C3 en T3, orilla de T4, ciclos seguros T12c y décima restauración T12b. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Esperar gravedad normal en las expulsiones; colocar solo al operador para apuntar S1 hacia el foso; reloj observable y confirmaciones de estados. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | Confirmación del reinicio; época y dt de origen en el relé. |
| `Assets/01_Scripts/Contracts/QaObservationMessage.cs` | Permitir etapas, reloj y confirmaciones nuevas en el relé QA existente. |
| `Assets/Tests/EditMode/EquivalenceSequenceTests.cs` | Regresión de geometría del tiro, restauración/orden de acciones, ventanas y presupuestos. |
| `Assets/Tests/EditMode/QaObservationMessageTests.cs` | Round-trip de los cinco nombres nuevos conservando tick de origen. |
| `tools/Compare-Equiv.ps1` | Comparación temporal general con esperas/arranque medidos; hitos T3/T12 más precisos. |
| `tools/Test-Compare-Equiv.ps1` | Casos sintéticos de las guardas temporales, épocas, confirmaciones y cargas T12. |
| Este informe | Causas, clasificación, evidencia y validación pendiente. |

No se cambian IA, fuerzas por acción, cooldowns, gravedad, recuperación, tolerancias físicas/temporales ni reglas de misión/vida. No se tocan escenas, prefabs, assets, `.meta`, paquetes ni ajustes. Los cambios de comportamiento pertenecen al arnés que nace exclusivamente con los argumentos QA completos; MVP/N1 sin argumentos mantienen su ruta. No hay scripts nuevos ni referencias que conectar.

## Evidencia de entrada

Se leyeron los CSV/manifiestos/comparaciones de `D:/RV/Fracture/Temp/QA-N1/fix4-<T>-r1`, build de Claude `Builds/F5-fix4`, teletransporte QA, tres roles. T12b estaba disponible al empezar; T12c terminó durante este análisis y se volvieron a leer sus tres CSV hasta `run_end=1`. No se sobrescribió ningún archivo de esa evidencia. El cierre y los 0 errores originales pertenecen a Claude, no a una ejecución nueva de Codex.

SHA-256 del CSV Offline; hashes de los demás CSV en `Temp/F5-fix5-check/input-hashes.csv`:

| Caso | SHA-256 |
|---|---|
| T1 | `BFACD2C49F4F3695B4DD344BF701DC62432BC4298886FADE50DA2439B84BCA38` |
| T2 | `252D84293D7C6EF7BCEAF6AF961BE6D48CC43600007D27C2ECB213E7BAD4E7AE` |
| T3 | `B79A30DA89DC85F2998A4DB703C07DFE520DC626C2FC93323271960F026AAC32` |
| T4 | `2E53BB75A0E7EEEC3AEF30F922A68AB901C68F4213B98C3D34FD6A7BD65A531E` |
| T5 | `78BE93E886558D40B6C84D33C90E938EC882871315D8A1D3B4F254A1F7C1EF6E` |
| T6 | `890B3C6FF3C52F7964C62014ED32A0160DF1C9393BCF878FAC1C40C869DCFCDA` |
| T10 | `65F43CE0CE6FC9FEAC95467A14AAF6FCC125DEC756E3F241676D22DAF74B5FD0` |
| T12a | `1255E0E43491A1787D06884453B59527C390BF0FF29F8B61C031FC744F0AD79E` |
| T12b | `D3A89ADD9D9562081A258C568F69A68E3BAF786D2AA7D0164E766B958CC8F7ED` |
| T12c | `36E1AF6980195599C25869112C5CE9A7FB52B78515128EBB0FFC91BDFD497780` |

Identidades: C1/C2/C3 **lógicos del guion** corresponden respectivamente a C2/C3/C1 **del catálogo CSV**. C4 y C5 coinciden. No confundir el fallo `pose_C1` con la primera caja del recorrido.

## 1. Secuencia: descontar únicamente tiempo observable

Se conserva la comparación original de identidad, orden, época, recuentos y tiempos reales. Si esta pasa, permanece PASA. Una discrepancia temporal solo puede pasar a **CONOCIDA** entre Offline y red si todo el orden/identidad/época coincide y todos los eventos pueden fecharse con evidencia de origen, con **residual ≤0,05 s**. No se ajusta una recta a los eventos ni se toma un evento de juego como origen. El margen de observación Host↔Cliente existente queda intacto y no se usa para conceder CONOCIDA.

Para cada época se construye un anclaje de guion `(tick0, logical0, dt)`. La build nueva emite `qa_clock` al cambiar de etapa, para operador local y compañero, con `logical_t`, `elapsed_s`, `source_tick`, `source_dt`; el relé añade `source_epoch`. Se corroboran los anclajes sucesivos contra el mismo reloj y sus esperas, sin recalibrarlo en cada evento. Tras R se exige un anclaje de la época nueva. Los campos de origen repetidos deben coincidir.

Cada espera debe ser exactamente `waiting → ready`, para el actor, etapa y época esperados; se rechazan ausencia, duplicado, timeout, orden/etapa ajenos y duraciones incoherentes. Se comprueban `wait_s` contra la diferencia de ticks, `logical_t` contra el comienzo nominal de la etapa y su continuidad con las otras ventanas. Los límites siguen siendo 16/21 s; el margen de dos pasos valida esas marcas instrumentales, **no amplía los 0,05 s del residual de eventos**.

El tiempo lógico de un evento se obtiene así:

```text
logical_event = logical0 + (source_tick - tick0) * dt
                - tiempo de esperas observado entre el anclaje y el evento
```

Solo se resta el prefijo de una espera si el evento ocurre dentro de ella; nunca su final futuro. Una restauración de gravedad durante una espera puede producir un residual auténtico y seguirá FALLA.

Objetivos/victoria requieren su confirmación de origen. Gravedad/derribo/reinicio nuevos tienen `gravity_confirmed`, `downed_confirmed`, `restart_confirmed`; las repeticiones se emparejan por orden, identidad, actor y época de origen, sin escoger una confirmación arbitraria. El cliente conserva la llegada separada. Sus snapshots sin confirmación no se retrofechan como si fueran ticks autoritativos.

Compatibilidad con fix2–fix4: se admite como anclaje una pareja de espera completa, o una etapa autoritativa inicial/de reanudación de R conocida. No se inventan confirmaciones faltantes del cliente antiguo. La normalización incompleta mantiene FALLA cuando ya había discrepancia temporal. La integridad general, los hitos y las poses siguen evaluándose aparte.

Reanálisis **de secuencia**, usando extracciones de eventos de los originales, sin presentar estos extractos como CSV íntegros aprobables:

| Caso | Offline↔Host | Offline↔Cliente | Residual máximo cuando es CONOCIDA |
|---|---|---|---|
| T1 | CONOCIDA | CONOCIDA | 0,019993 s |
| T2 | CONOCIDA | CONOCIDA | 0,024357 s |
| T3 | CONOCIDA | FALLA: gravedad sin origen autoritativo en cliente antiguo | 0,021248 s (Host) |
| T4 | FALLA: restauración durante espera | FALLA: además falta origen de gravedad | — |
| T5 | FALLA: residual de caídas | FALLA: además falta origen de derribo | — |
| T6 | PASA | FALLA: reinicio sin confirmación de origen | — |
| T10 | CONOCIDA | FALLA: reinicio sin confirmación de origen | 0,019999 s (Host) |
| T12a | CONOCIDA | CONOCIDA | 0,019993 s |
| T12b | PASA | FALLA: gravedad sin confirmación de origen | — |
| T12c | FALLA: identidades/recuentos de eventos distintos | FALLA | — |

T4 Offline↔Host conserva residuales de ~3,83999 s en las restauraciones C4/C5, porque Host consume parte del efecto mientras espera. T5 conserva ~0,10875 s en la primera caída/reaparición y ~0,07313 s en la segunda. Estas diferencias no se explican por el desfase inicial ni por las esperas; no se silencian con una exención D-041.5. Las confirmaciones nuevas permiten evaluar la siguiente tanda de clientes, sin garantizar que su residual vaya a pasar.

## 2. T3: S1 no alcanza el foso

En Offline la ventana de S_gravedad libera a 23,59999 s, pero el disparo anterior llega a 24,39999 s (`seq=170922`): S1 sigue patrullando durante los 0,8 s previos. A 25,02 s está aproximadamente en `(0;0,179;26,284)`. Desde los pies fijos `(-4,5;0;28)` los tres empujes apuntan al sureste. A 29,52 s S1 está en `(9,115;1,055;22,807)`; termina sobre suelo en x≈10,23/z≈22,38. Host repite esa trayectoria y termina x≈10,18/z≈22,36. Todos los disparos pueden ser Accepted sin que exista Fall. **Defecto de preparación/apuntado del guion; hito SIN EVIDENCIA, no CONOCIDA.**

Corrección: liberar S_gravedad en el tramo sur de la patrulla, z=29,9..30,05, x≈0 y rumbo sur; disparar a +0,3 s. Al empezar S_empuje_vacio se recoloca **solo al operador**, 4,5 m detrás de S1 en la línea horizontal al centro `(8;0;30)` del foso. S1 no se teletransporta ni se altera su estado. Dos pulsos normales, espaciados 0,8 s, sustituyen los tres anteriores para no atravesar flotando toda la abertura antes de vencer la gravedad. La magnitud de cada impulso, masa, duración y control IA permanecen iguales.

El comparador exige explícitamente **S1** neutralizado por **Fall**. La geometría del tiro está cubierta por pruebas puras; su contacto/caída reales y el margen hasta el borde este requieren build nueva.

## 3. T4: C4 flotaba hasta la orilla opuesta

Offline prepara C4 a 30,99999 s aún con gravedad activa. Su empuje Accepted ocurre a 31,27999 s (`seq=220139`, tick 1565). A 33,52 s está en `(3,285;2,191;30)` y a 34,52 s en `(0,854;2,690;30)`: **ha cruzado al oeste del foso antes de caer**. Se asienta en `(-1,60549;0,75000;30,00318)`; nunca sale por debajo del volumen y no corresponde emitir BelowVolume.

Host espera 9,625 s antes de ese empuje. La gravedad vence a 29,34375 s, recupera C4 a 31,546875 s y vuelve a prepararla/empujarla sin efecto a 35,46875 s; la recupera otra vez a 37,015625 s. También duplica la recuperación de C5. De ahí 4 recuperaciones Offline frente a 7 en Host, aunque los hitos anteriores de red solo exigían cinco identidades distintas.

**Defecto del guion dependiente de la espera, no divergencia probada de reglas de recuperación.** `ManipulationRegistry`/`BodyRecovery` son compartidos; los datos muestran que C4 Offline permaneció dentro del volumen. No se modifica ni se propone modificar su regla para forzar el retorno.

Corrección: aplicar gravedad desde suelo firme al este, caja x=11,7 y operador x=13,4. Antes del empuje, la ventana de expulsión exige a la vez S1 seguro y gravedad restaurada naturalmente; solo entonces prepara la caja en x=9,7 y al operador x=11,4. Disparo a +0,3 s y retirada a +0,6 s. La preparación no llama RestoreGravity/recuperación ni inyecta fuerzas. Siguen siete ventanas de máximo 16 s y 43 s nominales (máximo preparado 155 s). Queda por observar BelowVolume para las cinco cajas distintas.

## 4. T3: poses C1/C2 del catálogo

| Caja CSV (lógica) | Pose final Offline | Pose final Host | Diferencia |
|---|---|---|---|
| C1 (C3) | `(0,78859;0,50000;46,89656)` | `(-0,53585;0,54914;48,13693)` | ΔX≈1,32444 m; ΔZ≈1,24037 m |
| C2 (C1) | `(-0,26502;0,50000;20,57068)` | `(-0,23851;0,50000;20,68428)` | ΔZ≈0,11360 m |

Estas poses asentadas son **FALLA**, no la pose de pies heredada de D-041.5. La lista previa de diferencias conocidas de D-038 no incluye trayectorias finales de cajas con gravedad+empuje; expresamente dejaba esa combinación sin evidencia.

El efecto dura ~5,019998 s Offline y 5,000000 s Host: cuantización de un paso, dentro de la tolerancia temporal original, no una duración de balance diferente. Los disparos ocurrían con las cajas aún flotando. C3 sale lateralmente hacia el borde del hueco de Z3 y revierte su desplazamiento X mientras sigue activa la gravedad; las poses registran las trayectorias resultantes. No hay callbacks de contacto en estos CSV para atribuir cada rebote a un collider concreto. No se demuestra un defecto de la lógica compartida ni se autoriza una exención física por esas diferencias.

Corrección del montaje: C1_gravedad y C3_gravedad duran seis segundos de guion y disparan a +0,3 s; sus empujes se ejecutan respectivamente ~7,9 y ~6,9 s después de aplicar el efecto, dejando restauración y descenso natural antes del tiro. Se mantienen los refugios/puntos de apuntado. Se trasladan tres segundos desde cada rodeo anterior, conservando T3=73,5 s, S_gravedad a t lógico 17 y B a 47,5. **C1/C3 ya no ensayan empuje durante flotación**; esa combinación sigue en S1/C4/C5. No se recolocan ni restauran directamente esas dos cajas para obtener igualdad. Las poses deben repetirse: si siguen fuera de tolerancia, permanecen FALLA y requieren investigación de contactos/configuración, no elevar tolerancias.

## 5. T10: etapas del compañero ausentes

`EquivalenceWorld` emitía `stage`, pero `QaObservationMessage.IsAuthorityEvent` no lo transmitía. El cliente Quieto solo tenía sus etapas locales. Se añade `stage` al relé fiable existente; conserva inversión local/peer, secuencia, tick y metadatos de origen. `salida_0`, `salida_1`, `acciones_tras_victoria`, `R_tras_victoria` pasan a ser observables por el compañero. **Defecto de instrumentación; el SIN EVIDENCIA antiguo no se transforma en PASA.** No se fabrican etapas desde teletransportes ni se cambia la victoria/R.

## 6. T12b/T12c terminados

| Caso/rol | Push/Gravity Accepted | Recuperaciones | Fall / Sentinel | Reapariciones | Restauraciones de gravedad |
|---|---:|---:|---:|---:|---:|
| T12b, cada rol | 10 / 10 | 0 | 0 / 0 | 0 | **9** |
| T12c Offline | 4 / 0 | **4** | **3 / 4** | 7 | — |
| T12c Host/Cliente | **1 / 0** | **1** | **4 / 4** | 8 | — |

T12b acredita los diez pares aceptados. Sin embargo, el último efecto empieza a 56,22 s y no vence hasta después del cierre de 60 s. Se adelanta cada disparo Gravity a +0,8 s de su etapa de tres segundos: el último empieza a 54,8 s y puede restaurarse a 59,8 s; los Push conservan su tiempo y las fuerzas. El comparador exige veinte aceptaciones alternadas Gravity/Push sobre C1 lógico y diez activaciones/restauraciones ordenadas del mismo cuerpo. El CSV antiguo queda SIN EVIDENCIA para esa última restauración.

T12c conserva el puesto antiguo junto a S1 y las etapas recuperar conservaban la pose, por lo que aparecen capturas accidentales. En Host se consumen/registran solo dos resultados: el primero Accepted a 3,21875 s y otro Blocked a 33,21875 s; el resto de las acciones no acredita una expulsión. Offline llega derribado por Sentinel a la última etapa de caída y no completa el cuarto Fall.

Corrección: cuatro expulsiones desde la orilla este, tiro temprano/retirada y refugio explícito como T4; cada ciclo espera una ventana segura observada de S1. Las cuatro caídas y reapariciones siguen por el sistema normal. Duración lógica=60 s; presupuesto máximo de esperas=64 s, observador=125 s. La pared de tiempo puede superar 60 s; la fila de FPS/foco se sigue midiendo por separado.

Los hitos exigen cuatro BelowVolume del cuerpo empujado, cuatro Push Accepted sobre C2 lógico, cuatro causas **Fall** y cuatro reapariciones; una captura extra es FALLA. La tanda antigua ya no puede aprobar por agregar capturas al recuento. Son defectos de guion/instrumentación corregidos en código, pendientes de repetición física.

## Validación y entrega

- Compilación C# externa de nueve assemblies de juego, `Assembly-CSharp` QA y EditMode completo contra Unity/Fusion instalados: **0 errores**; advertencias existentes de campos serializados/obsolescencia. Sin Editor, weaving, PhysX ni build.
- **268/268 pruebas puras .NET**, incluidas secuencias, relé y red pura. No equivalen a ejecutar EditMode completo en Unity.
- **120/120 comprobaciones sintéticas PowerShell**: T1 conservado, T2 general, reloj de cliente independiente, esperas incompletas/duplicadas/falsas/timeout, época equivocada, confirmación faltante, metadatos de origen contradictorios/no finitos, residual 0,06 s rechazado, R, gravedad y criterios T12.
- `git diff --check` sin errores. No se hizo commit.
- Evidencia local ignorada: `Temp/F5-fix5-check/{compile.log,qa.log,pure-results.log,powershell-results.log,sequence-review.csv,poses.csv,load-counts.csv,input-hashes.csv}`, extractos de eventos y utilidades temporales. Las extracciones se usan para diagnóstico, no para aprobar integridad ni una T completa. No se regeneró una comparación completa de todos los CSV originales.

Claude debe revisar el diff, ejecutar EditMode completo/PlayMode sin regresión y construir **el mismo paquete nuevo en ambos procesos**, conservando XML, consola y hashes de assemblies/paquete. No hay nuevas conexiones en el Editor. Repetir tres tandas por variante, incluyendo cliente operador:

1. T1/T2/T12a: identidad/orden y residual ≤0,05 s; conocidos temporales delimitados, sin timeouts.
2. T3: S1 por Fall, rayos/Accepted normales, dos impulsos hacia el foso, C1/C3 restauradas/apoyadas antes de sus empujes, poses asentadas con tolerancias originales.
3. T4: cinco cajas distintas BelowVolume, gravedad normal al preparar cada Push, sin recuperaciones causadas por la preparación previa de gravedad ni capturas.
4. T5: conservar los FALLA residuales de caída si persisten; cualquier delimitación D-041 requiere evidencia propia y aprobación, no esta normalización.
5. T6/T10: reloj por época y confirmación del reinicio; cliente recibe las cuatro etapas T10 y cierra `run_end` sin huecos.
6. T12b/c: diez pares y diez restauraciones; cuatro recuperaciones/cuatro Fall/reapariciones sin Sentinel; revisar foco y duración aparte.
7. N1 y laboratorio sin argumentos QA en 1P/2P; no se afirma esa ejecución aquí.

Ejemplo, desde la raíz que reciba el diff, con salida nueva:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools')
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) -Build ./Builds/F5-fix5/Fracture.exe -Scenario T3 -Teleport -TimeoutSeconds 360 -OutputDirectory ./Temp/QA-N1/fix5-T3-host-r1
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) -Build ./Builds/F5-fix5/Fracture.exe -Scenario T3 -HostScenario Quieto -ClientScenario T3 -Teleport -TimeoutSeconds 360 -OutputDirectory ./Temp/QA-N1/fix5-T3-cliente-r1
```

Riesgos: caída real de S1 con dos pulsos, asentamiento natural C1/C3, latencia del cliente operador y ventanas de expulsión hasta timeout; recepción de confirmaciones alrededor de R y cierre; coste del relé adicional, aunque solo emite cambios. Los relojes de entrada cliente y plan remoto siguen siendo independientes: el reloj autoritativo los mide, no los sincroniza. Este montaje preparado no certifica recorrido continuo, foco simultáneo, dos laptops ni FPS humanos. Los fallos antiguos que conservan residual o carecen de origen siguen abiertos; solo Claude/QA podrá cerrar los resultados tras observar la build nueva.
