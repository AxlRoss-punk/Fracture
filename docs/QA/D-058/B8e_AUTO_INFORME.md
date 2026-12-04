# D-058 B8e — Automatización del arnés B8b

Estado: **En revisión — No verificado en Unity**. Rama `codex/D058-B8e-auto`, base y HEAD `59ab75330e8d23383e67c1b6ce0fcde034a202c5`. Cambios sin commit. No se abrió Unity ni se ejecutaron Players.

Perfil conservado: firma **4231714608506676760**, red **D058.1-B7.3**, región **sa**. El contrato sigue siendo `d058-closure-v1`; la capacidad adicional se anuncia como `[QA-D058-Closure-Auto-Capabilities] b8e-v1`. Claude debe reconstruir `Builds/D058-B8/Fracture.exe` con este código antes de ejecutar los comandos.

## Matriz

«Automático» describe la conducción implementada, pendiente de comprobar en la candidata. Ningún resultado de las pruebas sintéticas de esta sesión acredita un recorrido en la build.

| Escenario | Conducción | Evidencia y motivo |
|---|---|---|
| Q5b | **Automático, `-Auto`, 2P** | Primero abre el futuro cliente en Offline, anda hasta S0, apunta y mantiene E hasta confirmación durable. Después host/cliente entran en una campaña nueva; el host guarda mediante la misma entrada, se comprueba la réplica y se corta su proceso. Se exige vuelta limpia del cliente al menú, hashes de sus dos slots iguales al guardado previo y escritura durable del host. `Operator` identifica la pasada; el escritor/corte siempre es el host. |
| Q6b | **Automático, `-Auto`, 1P y 2P** | Diez campañas N1 y diez salidas normales en los mismos procesos. Offline usa la ruta de F10; Fusion usa `SessionDebugMenu.ReturnToMenu`, primero cliente y después host. Los reingresos llaman a los mismos métodos públicos de Nueva campaña/Unirse que los botones. Se observan censo/suscripciones estables y se exige el contrato original de recursos, inventario, revisión cero, diez identidades de campaña y desmontaje limpio. |
| T1 sintético | **Automático, `-Auto -Preparation Synthetic`, N2/N3, 1P y 2P** | Mantiene la importación QA ya existente y declarada; el operador anda/apunta a una caja viva próxima y solicita Empuje por `ScriptedInput`. Se exige gasto y movimiento efectivo en los peers, con el contrato original. Solo acredita esta regresión de acción/efecto; no acredita campaña, búsqueda, jefes ni T1 continuo. |
| Q3 early/edge/late | **Guiado** | La R ya se programa por ticks, pero el contrato exige antes prólogo N1 desde cero, disparo inicial, cambio real de trampa, jefe y salida. No existe en este arnés una conducción de todo ese recorrido con entrada normal. Se conservan el arbitraje y los destinos autoritativos de B8b. |
| Q4a | **Guiado** | Los cuatro intentos del cliente ya son automáticos. Provocar las cuatro fases reales del host sigue requiriendo jugar; los antiguos controles de ventana/preparación artificial no acreditan este criterio sin alterar las condiciones. Un rechazo fuera de fase o un timeout siguen fallando. |
| Q5a, corte en aviso y carga | **Guiado** | El corte y la reapertura ya son automáticos; faltan la conducción del prólogo/jefe/salida y el guardado intermedio de una campaña N1 real. No se sustituye esa historia por una semilla. |
| FPS c | **Guiado** | Secuenciar R corta solo cubriría parte del criterio. Falta un circuito natural conducido que expulse y recupere cuerpos y mantenga movimiento en los seis tramos de diez segundos, sin cambiar época/vidas/escena y con foco en el rol medido. |
| Q2 | **Guiado** | Requiere el recorrido N1→N2, las dos estaciones y la disciplina energética documentada en B8b. |
| Q4b / Q6a | **Guiado** | Estación S1, alteraciones previas y captura inmediata de las poses de restauración aún requieren conducción del recorrido. |
| T1 continuo | **Guiado** | Prólogo, nueve partes, granada, derrota colectiva y resolución ambiental de los jefes hasta Final; no se reemplaza por la regresión sintética. |
| FPS b / Camuflaje | **Guiado** | Carga física/energética sostenida y foco, o recorrido por escondites/persecución/captura; siguen los criterios de B8b. |

Las fachadas candidatas aceptan el parámetro `-Auto`. En las rutas aún guiadas lo rechazan con el motivo **antes de resolver la build o lanzar procesos**. Sin `-Auto` conservan los pasos guiados. No hay reconversión silenciosa de una corrida automática a guiada ni preguntas `Read-Host` dentro de un recorrido automático.

## Comandos para Claude

Desde la raíz del proyecto, en **Windows PowerShell 5.1**, tras importar/compilar y reconstruir la candidata. Las carpetas de salida deben ser nuevas; si ya existen, elige otro sufijo. Estos tres comandos cubren **11 casos**: dos Q5b, tres Q6b y seis T1 sintéticos. Se ejecutan secuencialmente y abren como máximo dos Players a la vez; no necesitan intervención ni foco del operador.

```powershell
.\tools\Run-D058Q5b.ps1 -Auto -Build Builds/D058-B8/Fracture.exe -Mode 2P -Operator Both -Levels N1 -OutputDirectory QA_Salida/D-058/B8e/Q5b-auto-01
.\tools\Run-D058Q6b.ps1 -Auto -Build Builds/D058-B8/Fracture.exe -Mode All -Operator Both -Levels N1 -OutputDirectory QA_Salida/D-058/B8e/Q6b-auto-01
.\tools\Run-D058T1.ps1 -Auto -Build Builds/D058-B8/Fracture.exe -Preparation Synthetic -Levels N2,N3 -Mode All -Operator Both -OutputDirectory QA_Salida/D-058/B8e/T1-sint-auto-01
```

Cada fachada termina validando y escribiendo `d058-closure-result.json`. Ante una falta de efecto, una marca ausente, un perfil incompatible o cualquier discrepancia, el resultado es `SIN EVIDENCIA / FALLA`; conserva la carpeta para revisar. La selección de objetivos es deliberadamente acotada: máximo 15 m iniciales, aproximación andando y 30 s para obtener el efecto real. Un obstáculo o una caja inaccesible produce fallo; no hay recolocación ni ampliación de alcance.

Revalidación de esas mismas carpetas, sin abrir Unity ni Players:

```powershell
.\tools\Run-D058Q5b.ps1 -Auto -ValidateOnly -OutputDirectory QA_Salida/D-058/B8e/Q5b-auto-01
.\tools\Run-D058Q6b.ps1 -Auto -ValidateOnly -OutputDirectory QA_Salida/D-058/B8e/Q6b-auto-01
.\tools\Run-D058T1.ps1 -Auto -Preparation Synthetic -ValidateOnly -OutputDirectory QA_Salida/D-058/B8e/T1-sint-auto-01
```

Las rutas guiadas conservan los comandos de [B8b_INFORME.md](B8b_INFORME.md), sin `-Auto`. La admisión Q4a no se alarga para facilitar los intentos.

## Procedencia y contrato

El manifiesto y cada caso nuevos incluyen `provenance: auto-script|guiado`; la petición conserva `auto: true|false`. Cada muestra del Player declara la misma procedencia, y el resultado la incluye por caso. Las corridas reales automáticas usan `evidenceKind: player-auto-script`; las guiadas mantienen `player-guided`. `synthetic-validator-test` sigue indicando exclusivamente datos fabricados del validador, incluso cuando ejercita la procedencia automática.

La validación cruza procedencia, petición, capacidad B8e y flag CLI de cada lanzamiento. También comprueba los procesos auxiliares de Q5b. Exige las órdenes de entrada `auto-save`/`auto-push` y las diez órdenes de salida/nueve de reingreso por proceso en Q6b, dentro de sus ciclos. Cada orden repetida espera una observación nueva. Conserva íntegramente la validación de estados, escrituras, réplicas y efectos de B8b. La ausencia del campo nuevo en evidencia B8b anterior solo se interpreta como `guiado`; nunca se convierte en automática.

En T1 sintético 2P el cliente declara el origen compartido sin importar ni escribir un guardado local. Para acreditarlo se exige en el host el flag de semilla del nivel pedido y la traza única `[QA-D058-Seed]`, además de la coincidencia de partida/época y estado entre ambos peers. La sola declaración del cliente no basta.

El flag nuevo solo funciona con perfil QA D058 válido, escenario admitido, clave QA y archivo de control dentro de `QA_Salida`. La entrada automática bloquea los controles humanos de los peers durante la corrida. Solo produce movimiento/orientación/E/Empuje por `PlayerInputReader`; la autoridad aplica física, coste e interacción. La limpieza devuelve la entrada y cancela la acción pendiente al deshabilitar, destruir o fallar, respetando otro dueño de entrada.

## Archivos y verificación

- Modificados: `Assets/01_Scripts/Contracts/D058QaClosureContract.cs`, `Assets/01_Scripts/QA/D058QaClosureRuntime.cs`, `Assets/Tests/EditMode/D058QaClosureContractTests.cs`.
- Modificados: `tools/D058Qa.Closure.ps1`, `tools/Run-D058Scenario.ps1`, `tools/Test-D058Qa.ps1` y fachadas `Run-D058Q3.ps1`, `Run-D058Q4a.ps1`, `Run-D058Q5a.ps1`, `Run-D058Q5b.ps1`, `Run-D058Q6b.ps1`, `Run-D058T1.ps1`, `Run-D058FPS.ps1`.
- Creado: este informe. No se modificaron escenas, SO, reglas, paquetes, registros de progreso/checklist ni `Assets/Tests/EditMode/D058N1SceneTests.cs`.

Verificación externa de esta sesión: **13 assemblies compilados** con Roslyn, C# 9 y referencias locales Unity 6000.5.6f1/Photon, cero errores y 129 advertencias; **161/161 pruebas puras** (132 de cierre, incluidas 29 nuevas, y 29 del contrato base); **114/114 comprobaciones PowerShell 5.1**, con `Add-Type`, JSON, matrices, fachadas, compatibilidad guiada anterior, prueba de importación sintética del host y rechazos tempranos de Auto. `git diff --check` limpio. No es ejecución EditMode ni evidencia de Player.

Evidencia local no versionada: `Temp/D058-B8e/compilacion-final.log`, `Temp/D058-B8e/pruebas-puras-final.log` y `QA_Salida/Codex/D-058/B8e-tests-final/tests.json`. Reproducción de las comprobaciones puras desde este workspace:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location).Path 'Temp/D058-B8e/Compile.ps1'))))
dotnet Temp/D058-B8e/PureRunner.dll Temp/D058-B8e D058QaClosureContractTests D058QaContractTests
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location).Path 'tools/Test-D058Qa.ps1')))) -OutputDirectory QA_Salida/Codex/D-058/B8e-repeticion-01
```

Pendiente de Claude/QA: revisar el diff sobre `59ab753`, ejecutar EditMode (`D058QaClosureContractTests` y `D058QaClosureRuntimeTests`, con dos casos nuevos de rechazo de comandos y limpieza de acción pendiente), reconstruir y ejecutar los tres comandos automáticos anteriores. Validar especialmente el acceso a S0 y a una caja próxima en ambas composiciones: no se observaron en Players en esta sesión. No hace falta conectar componentes nuevos en el Editor ni generar `.meta` nuevos. Los casos que continúan guiados permanecen pendientes de QA según B8b; dos procesos locales no acreditan dos equipos.
