# QA-N1b — continuación y entrega técnica

**Estado: En revisión — No verificado en Unity.** Este informe no cierra F5-1.f/g. No se ejecutó una build con estos cambios, ni el Editor, ni el weaving de Fusion. Los resultados de juego y FPS siguen pendientes de Claude/QA.

Rama: `codex/F5-QA-N1b`. Base funcional: `260d43d`; WIP recuperado: `f0bc0f6`. Se continuó ese trabajo, sin reemplazarlo ni crear commits. Asignación: T7/T8/T9/T11/T12b-c del lote 21–27 nov. No se modificaron Networking/Fusion, escenas, prefabs, assets, paquetes ni registros de avance.

## Archivos y comportamiento

| Archivo | Entrega |
|---|---|
| `Assets/01_Scripts/QA/N1bRunner.cs` | Arnés persistente optativo, órdenes/acks por proceso, entrada normal por tick, colocaciones QA registradas, observación de aplicaciones, resultados, estado replicado local, vida, admisión y limpieza. |
| `Assets/01_Scripts/QA/N1bNetworkCallbacks.cs` | Observación de negociaciones y altas reales; sobrevive a la recreación del mundo por R. No admite/rechaza conexiones. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Puertos de preparación y lectura QA; reinicia los caches del plan al comenzar otra orden. Mantiene el arnés existente. Puede enlazar el laboratorio para inspección, pero sus rutas N1 no son rutas del laboratorio. |
| `Assets/01_Scripts/Contracts/N1bEvidence.cs` | Contabilidad pura: cada tramo de 10 s de la ventana exige entradas consumidas y cada tipo de efecto requerido; detecta repetición de identidad actor/comando/generación. Reloj de disparos idempotente. |
| `Assets/01_Scripts/UI/FpsProbe.cs` | Opciones `-fracture-fps-out DIR`, `-fracture-fps-qa-wait`; espera composición/carga y dos avatares antes del calentamiento; conserva la validación de foco/escena y el CSV por frame. |
| `Assets/Tests/EditMode/N1bEvidenceTests.cs` | 16 casos puros sobre ventanas, efectos, duplicados, identidades y emisión por tick. |
| `tools/N1b.Common.ps1`, `tools/Run-N1bQa.ps1` | Lanzamiento de máximo dos procesos, sala única por ensayo, órdenes atómicas, espera de ack del ID correcto y veredictos T7–T9. |
| `tools/Medir-FPS-Carga-N1.ps1` | T12b/c: 60 s, un rol con foco por corrida, tres repeticiones por defecto, rechazo de Editor abierto, ventanas inválidas, procesos perdidos o carga incompleta. |
| `tools/Compile-N1b.ps1`, `tools/Test-N1bTools.ps1` | Compilación externa reproducible y pruebas puras/lectores con datos sintéticos; no abren Unity. |

El arnés solo se crea con `-fracture-n1b DIR -fracture-n1b-role Offline|Host|Cliente`. Rechaza combinarlo con `-fracture-qa-run`. Sin estos argumentos no instala observadores ni entrada. Cada lanzamiento selecciona explícitamente `N1_Experimento` mediante el selector QA existente; no crea progreso ni transiciones de campaña.

Las fuerzas, cooldowns, recuperación, IA, interacción, checkpoints y admisión conservan sus reglas. El host/Offline coloca los montajes de prueba y los registra como `qa_teleport`/`qa_body_place`; las habilidades se solicitan por `PlayerInputReader` y se aplican por el conductor habitual. El cliente no escribe física ni estados replicados. Estas colocaciones no acreditan un recorrido humano continuo.

## Verificación externa realizada

Desde la raíz de este worktree:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Compile-N1b.ps1 -ReferenceProject D:\RV\Fracture -OutputDirectory .\Temp\QA-N1b-compile
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-N1bTools.ps1 -OutputDirectory .\Temp\QA-N1b-tool-tests
git diff --check
```

`Compile-N1b.ps1` usa el SDK .NET instalado y referencias Bee de la importación existente de Unity 6000.5.6f1. Recompila fuentes actuales del worktree para Contracts, Gameplay, Physics, Missions, AI, Networking, UI, Offline, Networking.Fusion, Assembly-CSharp y EditMode. Las DLL externas no se copian al juego ni se importan en Unity.

Evidencia local: `Temp/QA-N1b-compile/compilacion.log`, sus `.rsp`/DLL, `Temp/QA-N1b-tool-tests/pure-tests.log` y `Temp/QA-N1b-verificacion.log`. Los CSV bajo `evidencia sintetica` son fixtures de los lectores, **no evidencia de una partida**. La ejecución externa de NUnit solo invoca los 16 casos puros de este bloque; no es la suite EditMode de Unity. Las advertencias obsoletas de búsqueda de objetos corresponden a APIs ya usadas por el proyecto.

Resultado: **11 assemblies compilados, 16/16 casos NUnit puros y 16/16 comprobaciones PowerShell sintéticas**, sin errores C# ni errores de sintaxis PowerShell. `git diff --check` sin errores de espacio.

## Importación y build — Claude

1. Revisar el diff completo `260d43d` → árbol de trabajo, que incluye el WIP y su continuación. No integrar únicamente el commit WIP.
2. Importar los cuatro scripts nuevos y versionar sus `.meta`: `N1bEvidence.cs`, `N1bRunner.cs`, `N1bNetworkCallbacks.cs`, `N1bEvidenceTests.cs`. No requieren componentes nuevos en escenas/prefabs: el arranque QA es por argumento.
3. Ejecutar la suite EditMode completa en Unity, conservar XML y verificar la consola; construir Windows con el weaving normal de Fusion. Incluir `Menu_Principal`, `N1_Experimento` y `Mision_Laboratorio` como en la build de campaña existente. Probar también un arranque normal sin argumentos QA.
4. Guardar commit/origen y hash del paquete completo de build. Los lanzadores registran hash del `.exe`, argumentos, PID, rol y sala; ese hash por sí solo no identifica todos los datos del paquete.
5. Cerrar el Editor antes de medir FPS y no compilar ni ejecutar otras tandas en paralelo. Usar carpetas nuevas en `QA_Salida`, fuera de `Temp`.

## T7–T9: comandos y criterios

Ejemplo desde el proyecto que contiene la build nueva:

```powershell
$build = (Resolve-Path .\Builds\QA-N1b\Fracture.exe).Path
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Run-N1bQa.ps1 -Build $build -Scenario All -RestartAttempts 6 -OutputDirectory .\QA_Salida\N1\QA-N1b-r1
```

Para repetir una fila, usar `-Scenario T7`, `T8` o `T9`, siempre con otra carpeta. Un resultado distinto de `PASA` deja salida de error; revisar `veredictos.csv`, no solo el código de salida. No convertir `SIN EVIDENCIA` en aprobado.

| Ensayo | Evidencia exigida |
|---|---|
| T7 A / A+B | Host solo avanza con el plan existente T1 y se detiene en el hito antes de la salida; el cliente entra después. Coinciden objetivos, victoria y neutralización, convergen las cinco cajas; primera pose del cliente libre y en el inicio. |
| T7 S1/gravedad | Host solo neutraliza S1 con T3; mantiene gravedad sobre una caja mediante acciones reales de carga b. El cliente debe observar simultáneamente neutralización/gravedad y los mismos objetivos. No se reproducen eventos históricos para inventar su estado inicial. |
| T7 reentrada | Se lleva al cliente a CP1 mediante colocación QA; se confirma su checkpoint en el director del host, sale y vuelve como proceso nuevo. El checkpoint autoritativo vuelve al inicial y la pose inicial está libre. |
| T7 victoria | El host gana solo antes del intento de conexión. El cliente acaba inactivo sin avatar y el host conserva victoria/un jugador. |
| T7 reinicio | R real, barrido de tiempos de arranque del cliente y observación de `connect_request`/`joined` con `restarting=True`; el cliente queda rechazado sin avatar. |
| T8 sale cliente | T3 en curso: S1 manipulado y gravedad activa, aún sin neutralizar. El cliente sale, el mismo plan del host continúa hasta victoria con un jugador. |
| T8 sale host | Otro ensayo interrumpe ese encuentro: cliente vuelve al menú real y hay texto activo de pérdida de host/conexión. |
| T8 cierre | Dos solicitudes consecutivas de salida por la API pública, una transición Closing/Inactive y cero runners, avatares, cuerpos de red, Centinelas, mundos físicos de red y estados de misión vivos. La terminación posterior del proceso solo limpia el ensayo y no acredita esta condición. |
| T9 | C2 en banco común, disparos programados por ambos roles: mismo tick, un tick de separación y sentidos opuestos. Se comprueba la separación **consumida**, dos identidades válidas de actores distintos, exactamente dos aplicaciones al mismo cuerpo y el impulso inmediato `clamp(v + dirección * J/masa, MaxSpeed)` con error numérico ≤0,001 m/s. |
| T9 convergencia | Velocidad tras cada aplicación dentro del límite leído de AbilityData; cajas asentadas ≤0,05 m/s y poses locales host/cliente a ≤0,10 m / 3°. Para opuestos se exige producto escalar horizontal <−0,9 de las direcciones consumidas. No se exige la misma trayectoria. |

**Límite explícito de T7/R:** el cierre real dura un tick. Sin prolongarlo ni alterar admisión no se puede garantizar que una negociación Photon coincida con él. Si ningún intento coincide, el hito queda `SIN EVIDENCIA`, aunque se registre `admission_restart` cerrado. Repetir con `-RestartAttempts 30`; si persiste, Claude debe registrar el pendiente y ejecutar una prueba específica de admisión. El script no presenta el cierre de `IsOpen` ni una conexión anterior/posterior como rechazo durante R.

Los CSV por rol contienen estado local, tick, comando del orquestador, actor, identidad de comando de juego, aplicaciones y poses. `launch.json` conserva argumentos exactos. `errores.csv` y los eventos `error` requieren revisar también los logs completos y advertencias de Fusion. Los relojes `wall` de dos procesos no se comparan directamente; para disparos se usan ticks Fusion y para FPS el marcador UTC de la ventana del proceso medido, en el mismo equipo.

## T12b/c: comandos y evidencia

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Medir-FPS-Carga-N1.ps1 -Exe $build -Load All -Role All -Repetitions 3 -Warmup 30 -OutputDirectory .\QA_Salida\N1\QA-N1b-carga-r1
```

Para probar primero una ventana:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Medir-FPS-Carga-N1.ps1 -Exe $build -Load b -Role Offline -Repetitions 1 -OutputDirectory .\QA_Salida\N1\QA-N1b-carga-humo
```

Cada corrida tiene 60 s medidos después del calentamiento; solo el rol medido tiene ventana visible. No tocar teclado/ratón ni cambiar foco. En 2P solo ese jugador actúa; el host prepara el banco y cuenta la entrada realmente consumida y los efectos. La ventana FPS se comparte por `window.json`; no se cuentan efectos del calentamiento o del reposo posterior.

- **b:** ciclo de 10 s con gravedad y empuje separados 5 s; recoloca caja/operador para repetir acciones efectivas. Cada uno de los seis tramos exige ambos efectos y entrada consumida. Gravedad se acredita con aplicación + estado activo; empuje con aplicación + cambio de velocidad.
- **c:** cada 10 s, empuje en el borde, recuperación natural de la misma caja, caída del jugador en el foso y reaparición natural. Cada tramo exige los cuatro efectos y entrada consumida; el derribo debe tener causa `Fall`. No llama recuperación, neutralización ni reaparición directamente.
- En red la contabilidad del host invalida la ventana si pierde los dos avatares durante su simulación. `valida=no`, cambio de escena, pérdida de foco, ventana incompleta, errores o falta de efectos impiden aprobar la corrida. FPS/p95 son informativos: no se introduce el umbral de D-038.

Conservar `fps_*_resumen.txt`, `fps_*.csv`, CSV/log por rol, `window.json`, manifest y veredictos. El resumen incluye FPS medio, p95/p99, peor frame y frames >20 ms. Los logs `-fracture-report` contienen RTT. No usar los antiguos `Medir-FPS-N1.ps1` / `Measure-NetFps.ps1` de reposo como sustituto de b/c.

## T11 — lista ejecutable de regresión del laboratorio

Las rutas de `EquivalenceSequence` y `Run-N1Qa.ps1` son específicas de N1. **La regresión funcional del laboratorio de este bloque es manual**, con estos lanzamientos reutilizables; un enlace del arnés al laboratorio no acredita esos recorridos. La suite EditMode completa/XML sigue siendo obligatoria.

Menú → laboratorio Offline, conservando teclado real:

```powershell
$lab = Join-Path $PWD 'QA_Salida\N1\QA-N1b-T11-r1'
New-Item -ItemType Directory -Path $lab
Start-Process -FilePath $build -ArgumentList @('-fracture-scene','Mision_Laboratorio','-fracture-report','-logFile',"$lab\offline.log") -PassThru
```

Pulsar Individual en el menú. Para 2P y entrada tardía, después de cerrar Offline:

Abrir una consola PowerShell con ejecución de scripts habilitada solo para ese proceso y ejecutar la orden con arrays nativos (no pasarlos a `powershell.exe -File`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass
# Dentro de la nueva consola, desde la misma raíz:
$build = (Resolve-Path .\Builds\QA-N1b\Fracture.exe).Path
$lab = Join-Path $PWD 'QA_Salida\N1\QA-N1b-T11-r1'
& .\tools\Start-CoopLab.ps1 -Build $build -JoinDelay 20 -Seconds 0 -Visible -HostArguments @('-fracture-scene','Mision_Laboratorio') -ClientArguments @('-fracture-scene','Mision_Laboratorio') -OutputDirectory "$lab\coop"
```

Alternar el foco para operar cada proceso. La entrada tardía solo pasa si el host logra un hito observable antes de que entren los 20 s; aumentar JoinDelay si hace falta.

| Paso | Repetir Offline y 2P; registrar hora/rol/observación |
|---|---|
| Menú | Individual entra al laboratorio; en otra apertura probar Crear/Unirse con igual nombre desde los botones. El autoarranque del lanzador no prueba esos clics. |
| Habilidades | Selección real empuje/gravedad, un uso efectivo de cada una sobre caja, recarga y restauración de gravedad; en 2P repetir con ambos operadores y observar el mismo cuerpo. |
| Centinela | Uno solo, patrulla/detección/captura; neutralización ambiental por caja o caída. No usar daño directo. |
| E/objetivos | Mantener E sobre A/B; comprobar progreso, activación y salida cerrada antes de ambos, abierta después. En 2P observar el estado desde el compañero. |
| Caída | Caer antes y después de CP1; reaparición y objetivos conservados, recuperación de caja perdida y Centinela neutralizado sin revivir. |
| R | Pulsación corta, mantener ≥1,5 s y soltar antes de 4 s (checkpoint), mantener 4 s (misión). En 2P probar desde cualquiera y aviso compartido. |
| Entrada tardía | Host activa A antes de que entre cliente; cliente recibe estado actual y aparece libre en el inicio. Probar salida/reentrada tras CP1. |
| Victoria/cierre | Un operador activo llega a la salida con A+B, victoria en ambos; R tras victoria reinicia. Sale cliente y host sigue; sale host y cliente vuelve al menú con aviso; revisar limpieza del reporte y logs. |

Guardar acta por fila y rol, logs y XML. Buscar excepciones en los logs no sustituye estas observaciones. Cerrar únicamente los procesos creados por la prueba. La prueba humana en dos laptops y las diferencias de equivalencia ya abiertas conservan su estado; dos procesos locales no las sustituyen.

## Pendientes de cierre

Claude debe revisar, importar, ejecutar EditMode completo, construir y correr T7–T9, T12 y T11; copiar resultados/limitaciones a los registros que administra. Si un plan no llega al hito, una negociación no coincide con R o una ventana no tiene foco/carga, conservar el fallo o la falta de evidencia y corregir/repetir; no cerrar F5-1.f/g con esta entrega de código.
