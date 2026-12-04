# D-058 B8b — Arnés de cierre

Estado: **En revisión — No verificado en Unity**. Rama `codex/D058-B8b`, base y HEAD `ee35c0352e24708da543ae038af428de56b3cdc8`. Trabajo sin commit. Continuación del borrador interrumpido; especificación consultada: §10 (QA de camuflaje) y §11 B8. Incluye el contexto de `ca3e1e9`, `49f0c18` y `12aa317`.

## Cambios tras revisión B8b — 2026-12-04

Corrección de los cinco hallazgos de `QA_Salida/Codex/D-058/revision_B8b.md`, leída en la raíz principal del proyecto. Rama **`codex/D058-B8b-fix`**, base y HEAD **`31f075b43a570e2c64194987f1bf71bfb368194d`**; el arnés revisado está integrado en `e01077a`. Cambios sin commit. El estado continúa **En revisión — No verificado en Unity**. Los apartados posteriores conservan el informe de la entrega original; la evidencia vigente de esta corrección es la de esta sección.

1. **Q3, solicitud → arbitraje → destino.** Se recupera de D-053 (`CampaignQaRuntime.cs` y `Run-CampaignQ456.ps1`, consultados sin modificarlos) la observación directa de `CampaignFlow.SnapshotChanged` dentro del paso de autoridad. `q3_countdown`, `restart_request`, `q3_decision` y `q3_arrival` relacionan deadline, tick recibido, solicitante, política, operación, época de campaña y destino. R recibida durante el aviso hasta el deadline conserva N1; si la carga ya ganó, se exige N2 y la posterior R nueva conserva N2. Early debe alcanzar el lado anterior en la autoridad; edge puede cruzar la frontera por entrega de red y se juzga por la recepción real. La carga por R puede demorarse hasta la confirmación durable de B5; el validador exige que proceda de esa solicitud y respete el orden. Offline toma el tick en el evento que acepta la recuperación; Fusion conserva el log de `NetLife` anterior a `RequestRestart`. En 2P también se cruza la pulsación del operador con la autoridad. Negativos de destino, deadline, solicitante, nivel/política/operación de solicitud, nivel de decisión y fase/época de llegada incorrectos.
2. **T1 continuo.** Desde `start` hasta `final` se exige una sola identidad `run`, sin menú, game over ni preparación sintética; épocas de mundo monótonas, época de campaña coherente con el mundo, operaciones y vidas sin retrocesos indebidos, y recorrido N1 → N2 → N3. Las épocas de campaña y operaciones también se comprueban durante cargas/recuperaciones sin mundo preparado. La restauración puede adelantar el mundo una época respecto a la llegada. `Loading` puede conservar el indicador de preparación del mundo saliente sin confundirse con otra llegada. Se permite el menú de arranque anterior al prólogo. Negativos de campañas mezcladas, incluso coincidiendo ambos peers, reinicios y épocas/operaciones incoherentes.
3. **Q2, energía por plaza.** Se comparan Host y Companion por identidad y rol entre `beforeExit` y `arrivedN2`. La autoridad captura además `q2_frozen` al comenzar el aviso, `q2_departure` al decidir la carga y `q2_entry` al disponer de la composición de llegada completa. Se admite únicamente el margen de regeneración del balance leído de la escena, respetando su techo, vencimiento y tiempo simulado; el aviso no regenera y el tiempo de carga no se usa como tiempo energético del destino. La captura de llegada espera el número de avatares de salida, evitando aceptar una composición 2P parcial. **Tras `beforeExit`, ambos jugadores deben limitarse a salir y permanecer quietos hasta `arrivedN2`, sin disparar, gastar, recoger cápsulas ni activar mecanismos/estaciones.** Hay negativos 70→100 en 1P y en cada rol 2P, incluidos peers coincidentes, además de regeneración excesiva, energía durante aviso/carga, pérdida e intercambio de plazas.
4. **Poses canónicas Q4b/Q6a.** Se verifica posición y rotación: jugadores a menos de 0,8 m y 5° de una pose firmada, conservando la separación mayor de 0,6 m; cuerpos libres a menos de 0,5 m y 5° de su posición/rotación original. Los cuerpos de mecanismos se comparan con la geometría firmada correspondiente al estado, pieza y pose capturados. La pieza persistente se resuelve mediante el binding de la composición hasta el cuerpo vivo Offline/Fusion; su ID de contenido no se confunde con el ID del registro físico. Un mecanismo sin cuerpo/pose resoluble falla. Las comprobaciones físicas de cuerpos se observan en autoridad, igual que antes.
5. **Limpieza.** `OnDisable`, `OnDestroy` y el manejo de errores comparten limpieza idempotente. Se restaura inmediatamente el `ScriptedInput` anterior, se limpia la R retenida mediante el setter del lector y se liberan eventos de recursos, campaña, flujo, recuperación, escenas y logs. Al cambiar de lector se devuelve primero el anterior; si otro consumidor ya posee la entrada, se respeta esa propiedad. Los callbacks y el muestreo de entrada usan la misma ruta de fallo.

Archivos modificados: `Assets/01_Scripts/Contracts/D058QaClosureContract.cs`, `Assets/01_Scripts/QA/D058QaClosureRuntime.cs`, `Assets/Tests/EditMode/D058QaClosureContractTests.cs`, `tools/D058Qa.Closure.ps1`, `tools/Test-D058Qa.ps1` y este informe. Todo sigue condicionado por los flags QA existentes. Perfil conservado: firma **4231714608506676760**, red **D058.1-B7.3**. El JSON añade campos obligatorios de época, destino, rol, rotación y reloj energético; reconstruir la candidata y obtener trazas nuevas para estas rutas, pues las antiguas carecen de esos campos.

**Verificación externa de la corrección, repetida al completar la continuación:** 13 assemblies compilados con Roslyn, C# 9 y referencias locales Unity 6000.5.6f1/Photon, cero errores y 129 advertencias; **132/132 pruebas puras** (103 de cierre y 29 del contrato base); **82/82 comprobaciones PowerShell 5.1.26100.9818**, incluido `Add-Type`, JSON, matrices y fachadas; `git diff --check` limpio. No se abrió Unity ni se ejecutaron Players. Las ocho pruebas nuevas de `D058QaClosureRuntimeTests` quedaron compiladas y **pendientes de ejecución en EditMode**: posición/rotación de cajas libres y mecanismos, resolución de pieza persistente a clon vivo, orientación de jugador, y limpieza por deshabilitación/error u otro dueño de entrada.

Evidencia local no versionada de esta continuación: `Temp/D058-B8b-fix/compilacion-continuacion-final.log`, `Temp/D058-B8b-fix/pruebas-puras-continuacion-final.log` y `QA_Salida/Codex/D-058/B8b-fix-continuacion-final/tests.json`. Reproducción desde esta raíz:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location).Path 'Temp/D058-B8b-fix/Compile.ps1'))))
dotnet Temp/D058-B8b-fix/PureRunner.dll Temp/D058-B8b-fix D058QaClosureContractTests D058QaContractTests
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location).Path 'tools/Test-D058Qa.ps1')))) -OutputDirectory QA_Salida/Codex/D-058/B8b-fix-repeticion
```

Pendiente de Claude/QA: revisar este diff sobre `31f075b`, ejecutar EditMode incluidas las ocho pruebas del observador, reconstruir la build y repetir Q2, Q3 early/edge/late, T1 continuo y Q4b/Q6a en sus composiciones aplicables. Para las marcas de restauración, capturar inmediatamente antes de mover o girar al jugador/cuerpos. El observador usa campos privados también del flujo y del binding magnético: cambios en esos nombres invalidan el arnés. No hace falta conectar componentes nuevos en escenas ni generar `.meta` nuevos. Escenas, SO, reglas de juego, registros de progreso/checklist y pruebas transversales permanecen sin cambios.

## Entregado

- `Assets/01_Scripts/Contracts/D058QaClosureContract.cs`: evidencia `d058-closure-v1` y validación pura de Q2, Q3 early/edge/late, Q4a/b, Q5a/b, Q6a/b, T1 continuo, regresión sintética, FPS b/c y camuflaje. El mismo código se carga con `Add-Type` en PowerShell y se prueba desde NUnit. Su sintaxis se mantiene compatible con el compilador de Windows PowerShell; el proyecto se compila con C# 9.
- `Assets/01_Scripts/QA/D058QaClosureRuntime.cs`: observador activado exclusivamente por CLI D058. Captura identidades, épocas, autoridad, inventario completo, recursos, permisos, jefes, mecanismos, cápsulas, anclas, poses, archivos durables del espacio QA, censo y delegados. No modifica reglas, balance, escenas, permisos, posiciones ni guardados. Q3 introduce únicamente entrada R secuenciada; Q5a solicita salir del Player en la fase observada.
- `D058QaRuntime.cs`: despacha el observador de cierre cuando está presente su flag; el humo conserva su contrato propio.
- `Assets/Tests/EditMode/D058QaClosureContractTests.cs`: casos positivos y rechazos por evidencia insuficiente/divergente. Incluye reinicio de frames entre procesos, inventarios de igual tamaño con contenido distinto, estado durable, ancla/energía, diez ciclos, granada, derrota, foco y carga física.
- `tools/D058Qa.Closure.ps1`, `Run-D058Scenario.ps1` y once fachadas: `Run-D058{Q2,Q3,Q4a,Q4b,Q5a,Q5b,Q6a,Q6b,T1,FPS,Camuflaje}.ps1`.
- `tools/Test-D058Qa.ps1`: conserva la regresión del humo y añade parser de todas las fachadas, carga del contrato, JSON sintético, rechazo de matrices incompletas y de evidencia ajena. Nunca lanza Players.
- `Run-D058Humo.ps1`: build predeterminada `Builds/D058-B8/Fracture.exe`.

Los recorridos son **guiados**. El operador juega y la consola pide marcas de observación; pulsar Enter no acredita una interacción. El contrato exige cambios observados. Las rupturas breves de camuflaje por salida, sprint y disparo, y la captura próxima, usan marcas automáticas armadas antes de la acción.

## Cobertura y criterio

| Ruta | Evidencia exigida |
|---|---|
| Q2 | N1 desde cero; disparo inicial del operador, cambio de trampa y jefe; estación N1 confirmada; N2 en la misma partida y época posterior, conservando equipo y revisión; estación N2 con revisión nueva. La llegada no guarda. |
| Q3 | Ensayo nuevo por combinación/rol; primera entrada R anterior, igual o posterior al deadline, solicitud real de reinicio, una sola vida perdida y observación de la entrada al destino. Si la primera pulsación cae tras la carga, se suelta antes del umbral corto y se hace una pulsación nueva. No se reutilizan vidas entre ensayos. |
| Q4a | Host sin compañero; intento de entrada durante victoria, carga, restauración y game over. Rechazo explícito y cero avatares en el cliente; el host sigue cerrado al observar el rechazo. Un timeout o una fase que ya terminó no pasan. |
| Q4b | Host guarda y restaura S1; entrada tardía con ancla y poses canónicas, inventario, lógica, salud segura y reserva energética por rol. El historial previo a la entrada pertenece al host. |
| Q5a | Guardar N1; cerrar en aviso y en carga, por separado; reabrir los mismos espacios QA mediante Continuar en otra sala. Debe restaurar N1 y su estación, recursos y equipo. |
| Q5b | Crear primero un guardado local del futuro cliente en 1P; entrar en la sesión del host, confirmar una estación, cerrar el host y volver al menú. Los hashes de ambos slots del cliente deben seguir idénticos al guardado previo. Se comprueba también la escritura durable del host. |
| Q6a | Guardar en S1; modificar partes, energía y mundo sin guardar; cerrar ambos procesos y Continuar. Comparar equipo, lógica y energía guardados, salud segura, vidas y poses canónicas. Las cajas libres vuelven al origen declarado; los mecanismos capturados conservan su estado lógico. |
| Q6b | Diez campañas nuevas y diez regresos normales al menú en los mismos procesos. Estado inicial N1, recursos, cero revisión confirmada de la campaña nueva, sin escrituras pendientes, censo y conteo de suscripciones convergentes; ningún runner/avatar/conductor Offline en menú. |
| T1 continuo | Un proceso por rol desde N1; sin semilla, teletransporte, permisos inyectados ni barrera desactivada. Prólogo real, nueve partes instaladas, granada de dos partes, vuelo, recuperación en nuevos bancos y nueva recogida, estación, derrota colectiva, jefes N2/N3 y Final. |
| T1 sintético | Importación QA declarada en N2 o N3; acción con gasto confirmado y movimiento efectivo. Certifica esa regresión de acción/efecto. No certifica jefe, búsqueda, campaña completa ni el resto del antiguo T1. Sus resultados se guardan aparte. |
| FPS b | Carga natural; gasto confirmado y movimiento de cuerpos en cada tramo de diez segundos. Tres repeticiones por nivel y rol, calentamiento y ventana de 60 s con foco. Se guardan frames, media, p95 y peor frame. |
| FPS c | Movimiento y expulsión/recuperación real de cuerpos y reaparición precedida por R corta observada. Ventana sin cambio de escena/época/vidas, derribo ni restauración. Derrota, estación y game over se observan por separado en T1/Q3/Q4a/Q6a. |
| Camuflaje | Camuflado dentro de volumen, ruptura al salir/correr/disparar, disparo aceptado, continuidad de la persecución original sobre el mismo jugador y pérdida de salud por captura mientras sigue camuflado. Repetir N1–N3 como operador host y cliente. |

En 2P se contrastan las marcas compartidas de ambos procesos: partida, época, revisión, estación, lógica, inventario, recursos y estado de camuflaje; cada proceso debe tener una autoridad de entrada local distinta. Las ventanas FPS solo exigen foco en el rol medido; la carga efectiva se valida en la autoridad.

## Comandos de ejecución

Desde la raíz del proyecto en PowerShell. Cada ruta de salida debe ser **nueva** y quedar dentro de `QA_Salida`; no se borra ni sobrescribe evidencia anterior. Todos los comandos usan por defecto `Builds/D058-B8/Fracture.exe`. **Claude debe reconstruirla con estos scripts antes de ejecutarlos**: la build anterior con humo 6/6 no contiene necesariamente el observador B8b.

Todas las composiciones Fusion reciben explícitamente `-fracture-region sa`. Las fachadas fijan esa región y registran los argumentos exactos, PID, clave, sala y SHA-256 del ejecutable en `d058-closure-run.json`.

`-Operator Host` y `-Operator Client` designan quién juega la acción bajo prueba; **cada comando 2P abre host y cliente**. Son dos procesos en el mismo equipo. No equivalen a la demostración entre dos laptops. Q4b siempre restaura primero al host solo y luego incorpora al cliente; Q5b siempre corta al host. En esas rutas cambiar Operator identifica la pasada, no invierte el dueño de la persistencia.

| Escenario | 1P | 2P, operador host | 2P, operador cliente |
|---|---|---|---|
| Q2 | `.\tools\Run-D058Q2.ps1 -Mode 1P -OutputDirectory QA_Salida/D-058/B8b/Q2-1P` | `.\tools\Run-D058Q2.ps1 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q2-H` | `.\tools\Run-D058Q2.ps1 -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/Q2-C` |
| Q3, tres cortes | `.\tools\Run-D058Q3.ps1 -Mode 1P -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-1P` | `.\tools\Run-D058Q3.ps1 -Mode 2P -Operator Host -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-H` | `.\tools\Run-D058Q3.ps1 -Mode 2P -Operator Client -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-C` |
| Q4a, cuatro fases | No aplica: es admisión de red. | `.\tools\Run-D058Q4a.ps1 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q4a` | Incluido: el comando lanza cuatro intentos del cliente. |
| Q4b | No aplica: es entrada tardía. | `.\tools\Run-D058Q4b.ps1 -Mode 2P -Operator Host -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q4b-H` | `.\tools\Run-D058Q4b.ps1 -Mode 2P -Operator Client -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q4b-C` |
| Q5a, ambos cortes | `.\tools\Run-D058Q5a.ps1 -Mode 1P -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-1P` | `.\tools\Run-D058Q5a.ps1 -Mode 2P -Operator Host -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-H` | `.\tools\Run-D058Q5a.ps1 -Mode 2P -Operator Client -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-C` |
| Q5b | La preparación 1P del guardado del cliente está incluida. | `.\tools\Run-D058Q5b.ps1 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q5b-H` | `.\tools\Run-D058Q5b.ps1 -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/Q5b-C` |
| Q6a | `.\tools\Run-D058Q6a.ps1 -Mode 1P -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-1P` | `.\tools\Run-D058Q6a.ps1 -Mode 2P -Operator Host -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-H` | `.\tools\Run-D058Q6a.ps1 -Mode 2P -Operator Client -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-C` |
| Q6b, diez ciclos | `.\tools\Run-D058Q6b.ps1 -Mode 1P -OutputDirectory QA_Salida/D-058/B8b/Q6b-1P` | `.\tools\Run-D058Q6b.ps1 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q6b-H` | `.\tools\Run-D058Q6b.ps1 -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/Q6b-C` |
| T1 continuo | `.\tools\Run-D058T1.ps1 -Preparation Continuous -Mode 1P -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-1P` | `.\tools\Run-D058T1.ps1 -Preparation Continuous -Mode 2P -Operator Host -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-H` | `.\tools\Run-D058T1.ps1 -Preparation Continuous -Mode 2P -Operator Client -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-C` |
| T1 sintético | `.\tools\Run-D058T1.ps1 -Preparation Synthetic -Levels N2,N3 -Mode 1P -OutputDirectory QA_Salida/D-058/B8b/T1-sint-1P` | `.\tools\Run-D058T1.ps1 -Preparation Synthetic -Levels N2,N3 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/T1-sint-H` | `.\tools\Run-D058T1.ps1 -Preparation Synthetic -Levels N2,N3 -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/T1-sint-C` |
| FPS b/c, N1–N3, 3× | `.\tools\Run-D058FPS.ps1 -Mode 1P -Load Both -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPS-1P` | `.\tools\Run-D058FPS.ps1 -Mode 2P -Operator Host -Load Both -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPS-H` | `.\tools\Run-D058FPS.ps1 -Mode 2P -Operator Client -Load Both -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPS-C` |
| Camuflaje, N1–N3 | `.\tools\Run-D058Camuflaje.ps1 -Mode 1P -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-1P` | `.\tools\Run-D058Camuflaje.ps1 -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-H` | `.\tools\Run-D058Camuflaje.ps1 -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-C` |

Para un ensayo aislado: Q3 admite `-Trial early`, `edge` o `late`; FPS admite `-Load b` o `c`; los recorridos por nivel admiten `-Levels N1`, `N2` o `N3`. Q2/Q3/Q5a/Q6b/T1 continuo exigen N1. Q4b/Q6a/FPS/camuflaje iniciados directamente en N2/N3 usan la importación QA existente; esa procedencia queda marcada como sintética y no acredita el avance desde N1.

Revalidar sin abrir Unity ni Players:

```powershell
.\tools\Run-D058Q2.ps1 -ValidateOnly -OutputDirectory QA_Salida/D-058/B8b/Q2-1P
.\tools\Run-D058T1.ps1 -Preparation Synthetic -ValidateOnly -OutputDirectory QA_Salida/D-058/B8b/T1-sint-1P
.\tools\Test-D058Qa.ps1 -OutputDirectory QA_Salida/Codex/D-058/B8b-regresion-final
```

El resto de las fachadas admite igualmente `-ValidateOnly` con su carpeta original. El manifiesto conserva la matriz pedida; no se aprueba una matriz reducida a los casos que casualmente tengan logs. `d058-closure-result.json` distingue prueba sintética del validador, regresión sintética del juego y recorrido guiado. Cualquier excepción, JSON truncado, marca ausente o discrepancia termina como `SIN EVIDENCIA / FALLA`.

## Ejecución y evidencia de esta sesión

No se ha abierto Unity ni ejecutado `Fracture.exe`. El humo 6/6 de la build actual es antecedente comunicado en el encargo; no se ha repetido aquí. La compilación externa usa Roslyn del SDK .NET 10.0.401, `-langversion:9.0`, referencias locales de Unity **6000.5.6f1**, netstandard 2.1 y Photon Fusion del proyecto. No ejecuta el Editor ni weaving.

Resultados externos: **13 assemblies compilados, cero errores; 86 pruebas puras pasaron / 0 fallaron** (57 nuevas de cierre y 29 del contrato base); **65 comprobaciones PowerShell pasaron**. Hay advertencias de obsolescencia preexistentes en fuentes de QA/escenas; no se presenta la compilación como libre de advertencias. `git diff --check` no encontró errores.

Evidencia local: `Temp/D058-B8b-resume/compilacion-final.log`, `Temp/D058-B8b-resume/pruebas-puras-final.log` y `QA_Salida/Codex/D-058/B8b-regresion-final4/tests.json`. Las pruebas puras se ejecutaron con un lanzador por reflexión fuera de Unity; la compilación del assembly EditMode no equivale a ejecutarlo dentro del Editor. Los logs/JSON temporales no se versionan.

Comando exacto de la regresión PowerShell ejecutada, que evalúa únicamente estos scripts locales:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location).Path 'tools/Test-D058Qa.ps1')))) -OutputDirectory QA_Salida/Codex/D-058/B8b-regresion-final4
```

Comando del lanzador puro (artefacto temporal reutilizado del arnés B8, no un Player):

```powershell
dotnet Temp/D058-B8b-resume/PureRunner.dll Temp/D058-B8b-resume D058QaClosureContractTests D058QaContractTests
```

## Pendientes de Claude/QA y riesgos

1. Importar los tres `.cs` nuevos, generar y versionar sus `.meta`; revisar el diff completo y ejecutar EditMode en Unity. No se requiere conectar un componente en escenas: el arranque existente crea el observador con sus flags.
2. Reconstruir la candidata y ejecutar la matriz anterior; observar especialmente las rutas con M3/M4, la granada y camuflaje desde ambos roles. El humo no certifica jugabilidad. Ejecutar también ZIP extraído y la demostración entre dos equipos fuera de este arnés local.
3. Q4a es una carrera real contra fases breves. Lanzar un cliente por Photon puede tardar más que carga/restauración. El arnés rechaza ese intento como evidencia insuficiente; no extiende fases ni acepta un timeout. Puede requerir repetir el recorrido. Si nunca se obtiene la ventana, hace falta instrumentación adicional de observación de conexión o un cliente previamente preparado, revisados por separado; no cambiar la duración del juego para aprobarlo.
4. Q3 registra el tick de entrada programada y el de solicitud observado por la autoridad. En Fusion la entrega de red puede desplazar el efecto de una pulsación edge; no se presentan ambos ticks como idénticos. Offline reinicia su reloj al cargar: el tick de entrada QA conserva continuidad mediante un desplazamiento por escena, mientras `tick` conserva el reloj local real. El coste y la decisión siguen en las reglas existentes.
5. Guardar y marcar debe hacerse en reposo, sin acciones entre peers. La comparación de réplica tiene tolerancia energética/de salud de 0,1; las marcas secuenciales pueden descubrir una divergencia temporal y exigir repetir la captura. El límite espacial es 0,8 m en poses de jugadores, separación mayor de 0,6 m y 0,5 m en cuerpos libres; no son umbrales del juego. En Fusion la pose de pies firmada se convierte al centro del avatar mediante `NetSpawnSelection.AvatarPosition`, igual que en el adaptador real.
6. El censo de Q6b incluye MonoBehaviours activos e inactivos; el conteo de delegados cubre los campos de esos componentes y los puertos de campaña. No es un profiler de memoria ni una enumeración recursiva de todos los eventos de objetos puros. La convergencia se compara con la primera composición/menú observados y el contrato exige además ausencia de runners, avatares y conductor Offline en menú.
7. FPS usa carga natural y no genera cápsulas ni energía infinita. Preparar una ruta con cápsulas normales suficientes antes de medir; si se agota el suministro y deja de haber gasto aceptado, la ventana falla. Se registra el número de decrementos energéticos confirmados, que puede agrupar acciones del mismo tick, y el movimiento físico observado. El helper puro de presupuesto de cápsulas queda disponible; este runner no utiliza suministro sintético.
8. FPS requiere tres repeticiones, 60 s y foco continuo del rol medido; media inferior a 60 FPS falla. Las capturas/JSON del observador tienen coste propio. Estas cifras describen esta instrumentación y la carga observada; no heredan el antiguo 85/0 ni permiten comparar directamente con una build sin observador. Derrota, carga de estación y game over tienen trazas separadas, pero sus tiempos/perfiles requieren análisis observado; no hay mediciones reales de esos costes en esta sesión.
9. El observador lee algunos campos privados existentes (entrada, ancla, recuperación y objetivos del sensor). Un cambio de nombre invalida la evidencia y exige actualizar el arnés. Los archivos leídos son exclusivamente los dos slots del espacio QA del proceso; producción y D-053 conservan sus rutas y validadores.
10. No se ha identificado ni autorizado un cambio de escena. Si una captura próxima dentro de un escondite, una S1 o un circuito natural de FPS resulta impracticable, registrar el nivel/objeto y la evidencia; Claude debe evaluar el montaje en Editor. No se declara una prueba aprobada por suponer que el montaje permite realizarla.

No se modificaron `docs/PROGRESO.md`, el checklist, escenas, prefabs, assets, paquetes ni `Assets/Tests/EditMode/D058RivalesGranadaSceneTests.cs`. Sin commit, integración ni push.
