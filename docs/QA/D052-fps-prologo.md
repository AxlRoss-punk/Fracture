# D-052 — Prólogo del medidor FPS b/c

Estado: **En revisión — No verificado en Unity**. Rama `codex/D052-fps`; base y HEAD `d5a5016b11552ab01144d9751303f2dcdfe29037`. Cambios sin commit.

La evidencia recibida muestra 18 ventanas de N1 abortadas con `preparacion_sin_caida_S1`. `prepare_load` colocaba al operador y programaba el empuje contra S1 antes de obtener las piezas; el plazo de 10 s empezaba al recibir la orden. El medidor usa `N1bRunner`, por lo que el prólogo de D-051 en el arnés de equivalencia no alcanzaba este flujo.

`prepare_load` ahora reutiliza `EquivalenceWorld.PrepareDevice` y `EquivalenceDevicePrologue`. En N1 recoge Offline o el host: camina, apunta al centro transformado del `BoxCollider` de `Visual` y mantiene E. Solo una foto vigente del adaptador activo, con bloqueo, ambas piezas, montaje de N1 y permisos de Empuje/Gravedad, habilita la preparación de S1. Después comienzan la colocación original, un disparo a 32 ticks futuros y el plazo original de 10 s. El prólogo conserva su timeout separado de 45 s de simulación.

Cada orden `load` exige otra confirmación; el cliente espera su propia réplica. Hasta entonces devuelve entrada de prólogo y no ejecuta preparación de carga ni habilita `FpsProbe.QaReady`. El calentamiento espera además el comienzo del ciclo de carga. Se conserva el tick compartido Host/Cliente aunque una réplica llegue tarde, para mantener sincronizadas las fases y colocaciones existentes. No cambian las ventanas de 60 s ni los criterios de efectos por tramo.

En N2/N3 los bancos y su preparación usan exclusivamente Empuje y Gravedad. Se confirma la concesión heredada de N1 en una foto del nivel activo; no se buscan recogibles 1001/1002 en esas escenas ni se exige el montaje del núcleo local, que bloquea habilidades que estos bancos no usan. No se añaden usos de Magnetismo/Viento ni recogidas de 2001/3001.

## Archivos

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceDevicePrologue.cs` | Nivel esperado y comprobación de montaje/permisos heredados; conserva N1 como valor predeterminado. |
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Propaga el nivel del prólogo y lo conserva tras un reinicio. |
| `Assets/01_Scripts/Contracts/N1bEvidence.cs` | Estado puro `N1bDevicePreparation`: apertura, plazo separado y programación del tick. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Expone la preparación reutilizable sin ejecutar etapas ni colocaciones del guion; resuelve solo los recogibles necesarios. |
| `Assets/01_Scripts/QA/N1bRunner.cs` | Espera del dispositivo en `prepare_load`/`load`, entrada normal, programación posterior, espera FPS y eventos de evidencia. |
| `Assets/Tests/EditMode/N1bEvidenceTests.cs` | 16 casos nuevos: recogida prolongada Offline/Host, réplica Cliente en b/c y N1–N3, herencia, permisos incompletos, timeout, órdenes sucesivas y configuración fallida. |
| `docs/QA/D052-fps-prologo.md` | Este informe. |

No se modificaron scripts PowerShell, escenas, prefabs, assets, `.meta`, paquetes ni registros de avance. No se apagó el bloqueo, ampliaron tolerancias ni añadieron teletransportes al prólogo. No hay componentes nuevos ni conexiones que hacer en el Editor.

## Evidencia

Compilación externa con Roslyn del SDK .NET 10.0.401 y referencias Bee existentes del proyecto: **11 ensamblados compilados, cero errores**. Incluye QA y todas las pruebas EditMode. Persisten avisos de APIs obsoletas. La política local de PowerShell impidió ejecutar directamente `tools/Compile-N1b.ps1`; se ejecutaron sus pasos como comandos, sin modificar esa política.

Pruebas puras invocadas fuera de Unity mediante el runner de `Temp/D052-fps-compile/PureRunner.cs`:

| Fixture | Aprobadas |
|---|---:|
| `N1bEvidenceTests` | 32 |
| `EquivalenceDevicePrologueTests` | 20 |
| `EquivalenceSequenceTests` | 50 |
| `EquivalenceArgumentsTests` | 76 |
| `DeviceAssemblyRulesTests` | 35 |
| `EquivalenceImpactReplayTests` | 8 |
| `EquivalenceCsvTests` | 17 |
| `QaObservationMessageTests` | 29 |
| **Total** | **267; 0 fallos** |

Logs: `Temp/D052-fps-compile/compilacion.log` y `Temp/D052-fps-compile/pruebas-puras.log`. Se revisó el diff completo y pasó `git diff --check`. Esta evidencia no sustituye EditMode observado, weaving de Fusion ni una build ejecutada.

## Pendiente para Claude/QA

1. Revisar el diff, ejecutar EditMode en Unity y generar una build actualizada con weaving de Fusion. No hay scripts nuevos que requieran `.meta` ni componentes que conectar.
2. Repetir `tools/Medir-FPS-Carga-N1.ps1` con `-Scene N1`, `N2` y `N3`, b/c, Offline/Host/Cliente, tres repeticiones, calentamiento 30 s y región `sa`, usando una carpeta nueva por escena.
3. En los CSV por rol, comprobar `device_snapshot`, `device_prologue=ready` y `load_preparation=ready`; en N1 deben preceder a la primera colocación y al empuje de S1. En Cliente la foto debe indicar `observation=replicated` antes de habilitar calentamiento. `device_input_consumed` conserva movimiento, orientación y E del prólogo.
4. Verificar que la neutralización ambiental precede a la carga, que `window_start` ocurre después de la preparación y el calentamiento, y que siguen pasando los seis tramos con sus efectos, foco, duración, escena y logs sin errores. La ausencia de errores por sí sola no acredita las ventanas.

No se ejecutó el Editor ni el juego, y no se acredita todavía un resultado FPS corregido en build.
