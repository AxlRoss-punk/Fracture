# D-038 — Arnés de equivalencia, segundo bloque

Estado: **En revisión — No verificado en Unity**. Base inspeccionada: `6d9c08f1eaf40a7059c63609c75e086273f592e5`, rama `codex/D038-single`. Sin commit. Prevalece la revisión de Claude de `TOLERANCIAS_SINGLE.md`.

El arnés automatiza 30 subcasos, **tres sesiones limpias por subcaso y modo** (90 ensayos por modo). No constituye una aprobación de D-038: el comparador conserva las filas no cubiertas como SIN EVIDENCIA. Tampoco sustituye Single frente a Host 1P, el recorrido completo, rendimiento, entrada, ciclos ni la prueba del usuario.

## Ejecución por Claude

Importar los nueve `.cs` nuevos y versionar sus `.meta` generados por Unity, incluida la carpeta QA. No conectar nada en escenas/prefabs ni modificar asmdef. Los componentes del arnés están en Assembly-CSharp; la lógica pura está en Fracture.Contracts y las pruebas usan las referencias existentes. Ejecutar la suite EditMode antes de Play. La suite anterior 1071/1071 es evidencia del bloque anterior, no de este cambio.

En Play, desde UnityMCP, en un Editor sin argumentos `-fracture-single`:

```csharp
Fracture.QA.EquivalenceRunner.Start("d038_01", false); // Offline
// Esperar [Equiv] fin; invocación siguiente, después de destruir el arnés al fin del frame:
Fracture.QA.EquivalenceRunner.Start("d038_01", true);  // Single
```

En una build de esta rama, ejecutar por separado:

```powershell
.\Fracture.exe -fracture-equiv d038_01 -logFile equiv_offline.log
.\Fracture.exe -fracture-equiv d038_01 -fracture-single -logFile equiv_single.log
```

La entrada es automática, sin clics, mediante el menú y su `LaunchIndividual(false)`. El proceso cierra al terminar y escribe `[Equiv] fin`. El Editor permanece en Play. Las etiquetas admiten hasta 64 letras/dígitos, guion y guion bajo; usar una nueva por ejecución. `FileMode.CreateNew` evita sobrescribir evidencia. No combinar con autowalk/autofire/autointeract/autoretry ni ciclos: la entrada guionizada excluye esos atajos, pero no se están probando esas combinaciones.

Archivos en `Application.persistentDataPath`:

```text
equiv_Offline_d038_01.csv
equiv_Single_d038_01.csv
```

Conservar ambos CSV, ambos logs completos, commit/diff de la build, hashes y configuración del equipo. Comparar:

```powershell
& .\tools\Compare-Equiv.ps1 -Offline '<persistentDataPath>\equiv_Offline_d038_01.csv' `
    -Single '<persistentDataPath>\equiv_Single_d038_01.csv' -Output '.\equiv_d038_01.md'
& .\tools\Test-Compare-Equiv.ps1
```

No se cambia la política de ejecución de PowerShell. En este entorno, donde los archivos de script no se pueden invocar directamente, se comprobó el contenido de nuestros scripts como ScriptBlock con `ReadAllText`; no se alteró la configuración del sistema. En un terminal que ya admita scripts, los comandos anteriores son suficientes.

## Entrada, reinicio y relojes

`PlayerInputReader.ScriptedInput` es null por defecto. El overload `ConsumeFrame(SimulationStep)` delega al método original cuando no hay guion; no crea fuentes, tareas, objetos ni asignaciones por frame en esa ruta. Quedan guardas de null, no se promete literalmente cero instrucciones de CPU. Las pruebas comprueban equivalencia con el método original y cero bytes asignados en 1000 consumos sin guion.

Activado, el guion reemplaza movimiento, yaw/pitch absolutos, salto, sprint, disparo, selección, E y R. `Update` y callbacks de dispositivos no mezclan entrada real; `IsCapturing` no depende de foco/cursor. Se respetan los bloqueos del juego: derribo/victoria anulan las acciones salvo R. `BootInput` mantiene entrada neutra durante cargas. `Application.runInBackground` se habilita solo durante el arnés y se restaura al destruirlo; también se restaura la preferencia Single del Editor.

Offline consume en `OfflineSimulationDriver`; Single conserva `PlayerSyncCallbacks → NetInputMapper → GetInput` y la generación de vida. Se registra lo recibido por `NetPlayer`, antes de sus filtros de vida/estado. El estado de la muestra permite distinguir la intención recibida del movimiento permitido. El lector no se consulta desde render para avanzar el guion. Un poll repetido del mismo tick devuelve el mismo frame. El guion usa segundos del conductor, no tiempo de pared.

Entre **cada** subcaso/repetición se espera `FusionSessionGateway.RequestLeaveAsync`, se carga `Menu_Principal` y se invoca la acción Individual del juego. Así se destruyen tanto el mundo como el runner y se limpian IA, recargas, objetivos y vida. Se elige recarga completa porque un reinicio de mundo Single conservaría la gracia de 3 s y el runner; sería una base distinta del Offline recién cargado. Las variantes de R, en cambio, usan R real: Offline recarga su escena; Single conserva runner/avatar y recrea mundo por las reglas existentes. El arnés persiste y reanuda la parte restante del guion, sin volver al principio al recargar.

Jugador: `FpsMotor.Relocate` en Offline; `NetworkCharacterController.Teleport(NetSpawnSelection.AvatarPosition(pose), rotation)`, velocidad cero y apoyo false en Single, con yaw/pitch del avatar y lector coherentes. No se escribe directamente el Transform de un CharacterController activo para teletransportarlo. La pose registrada usa **el fondo real de la cápsula**, y la rotación de mirada se registra aparte de la entrada. El margen de 0,1 m de aparición Network se informa como conocido en la coordenada vertical de reaparición.

`t_sim` es el tiempo absoluto del conductor al inicio del paso; `paso` es su delta real; `t_caso` acumula los pasos observados y continúa a través del R completo. Se distinguen `consumida`, `post_sim`, eventos, `resumen`, `pre_impulso`, `post_impulso` y `post_phys`. Toda muestra incluye entrada, estado, pose, rotación, velocidad y campos metrica/valor/unidad. Los eventos registran el estado observado en ese punto, no necesariamente al final del tick. `post_sim` ocurre tras vida/R/misión; no equivale por sí solo a un paso PhysX.

Para empuje, `ManipulationAccepted` observa la velocidad inmediatamente después de aplicar, antes del siguiente paso físico; se guarda también la anterior. Una coroutine `WaitForFixedUpdate` guarda el fin del primer paso Unity posterior a la aplicación, con `t_fisica` además del tiempo del conductor. Esto es necesario porque los ticks Fusion y los pasos PhysX Unity no tienen por qué coincidir. Claude debe verificar esa frontera en Play antes de usarla como evidencia física; el comparador exige las tres muestras para cada aplicación aceptada. El arnés no llama a `Physics.Simulate` ni cambia pasos/física global.

## Cobertura por escenario

Cada nombre indicado se ejecuta tres veces en cada composición. Las magnitudes son filas individuales del informe, no una aprobación agregada de toda la mecánica.

| Escenarios | Entrada/montaje | Filas que producen |
|---|---|---|
| M1_avance, M1_diagonal, M1_sprint | Asentar 0,4 s; avanzar 3 s; soltar. Plano QA a y=5, dentro de los límites horizontales; evita contactos con el laboratorio. | Velocidad estable (4,5/7), recorrido, frenado; cápsula efectiva. Diagonal normalizada. |
| M1_salto | Un flanco de salto tras 0,4 s, en el mismo plano. | Altura máxima desde los pies previos al salto; duración hasta aterrizar. |
| M2_10, M2_25, M2_60 | Cajas existentes de esas masas, trasladadas a un apoyo QA, sin editar sus masas/datos/damping. Un disparo a 0,4 s. | Resultado, aplicaciones únicas, Δv=80/m, componente vertical, recarga; velocidades pre/post impulso y post PhysX, con fila escalar del primer paso físico. |
| M2_descendente | Caja de 10 kg en suelo y pitch de 18°. | Mismas filas; Δv vertical cero y descarte del componente descendente. |
| M2_recarga | Caja de 60 kg; disparos a 0,4/0,6/1,02 s. | Accepted/Cooldown/Accepted, dos aplicaciones y recarga 0,6 s. |
| M2_alcance, M2_oclusion | Caja a 12 m, o pared QA entre jugador y caja. | OutOfRange/Blocked, cero aplicaciones. |
| M3_10, M3_60 | Selección Gravity, un disparo, observación hasta 6,2 s; apoyo al sur y altura inicial que deja espacio para ascender. | Altura a 2 s desde aplicación, velocidad ascendente, duración 5 s, recarga, restauración exacta de useGravity/damping, gravedad global intacta. |
| M4_libre, M4_muro | Centinela sobre NavMesh en su pose inicial; jugador a 8 m delante; pared QA alta en el segundo caso. | Detección y tiempo a Chase, oclusión; altura efectiva del rayo inferior. Ventana corta de 1,2 s. |
| M4_gracia | R 2 s y soltar; luego colocar al jugador delante durante la gracia. | Una reaparición, gracia 3 s y cero ticks Chase durante gracia. |
| M5_bajo, M5_alto | El puerto PrepareForManipulation cede NavMesh a física; caja de 10 kg delante, velocidad nominal hacia él 3/8 m/s (30/80 kg·m/s). Contacto antes del tiempo de asentamiento. Se observa el Collision real en el Centinela. | Contacto obligatorio, momento normal observado según SentinelImpactRules, clasificación bajo/sobre umbral, causa Impact y neutralización binaria. Sin contacto no se aprueba el caso bajo. Tiempo desde contacto observado hasta neutralización. |
| M5_zona | El puerto PrepareForManipulation cede la física; se coloca el cuerpo del Centinela dentro de su zona existente. | Neutralización por zona y tiempo desde colocación. No se llama a Neutralize. |
| M6_12, M6_21 | Apuntar con pose fija y apoyo QA: E 0,5 s, soltar, E 1,25 s; después segundo objetivo E 1,25 s. | Progreso antes de soltar, cancelación al primer paso, tiempo a activación 1 s, dos activaciones, orden y objetivos permanentes durante el ensayo. |
| M7_foso, M7_captura | Adquirir checkpoint Norte mediante su volumen; colocar al jugador sobre foso o dentro del alcance de captura. | Causa real, checkpoint, espera 1,5 s, una reaparición, pose/yaw, velocidad residual inmediata y gracia 3 s. Velocidad vertical a 0,5 s del derribo como divergencia heredada. |
| M8_corta | R 1 s y soltar. | Cero reapariciones y cero reinicios. |
| M8_checkpoint | R 2 s y soltar. | Una reaparición y cero reinicios, velocidad residual. |
| M8_completa | R mantenida más de 4 s, sin soltar al alcanzar umbral. | Un reinicio y tiempo al umbral; objetivos/reloj/salida/checkpoint/recargas/cajas/estado inicial del Centinela; gracia heredada separada. |
| M8_victoria | Activar ambos por E, entrar a salida, pulsar R tras victoria. | Una victoria, reloj congelado, movimiento horizontal bloqueado, un reinicio por pulsación y estado limpio. |
| M9_0, M9_1, M9_2 | Entrar en el volumen de salida con 0/1/2 objetivos; los objetivos se obtienen por E, no por escritura de estado. | Número de objetivos, cero/cero/una victoria, evento único, tiempo al evento, reloj congelado y movimiento horizontal bloqueado cuando corresponde. Velocidad vertical se mide como divergencia heredada. |

Además, cada ensayo informa `estado_limpio`, `arnes_valido`, todas las entradas consumidas y estado/pose/velocidad por paso. Las piezas de montaje son colliders temporales de capa Default, sin materiales nuevos, NavMesh nuevo ni cambios de datos de juego. M5 prepara pose/velocidad para provocar contacto; no es una prueba de lanzar la caja mediante la habilidad hasta el Centinela. M7/M9 prueban los volúmenes/reglas, no el recorrido para alcanzarlos.

## Comparación y límites

El comparador fija las tolerancias en el script, sin leerlas del CSV: `tau = max(0,05; 2 * max(pasos observados en ambos modos))`, velocidad 2 %, recorrido max(0,10;3 %), altura 0,05, empuje max(0,05;2 %), gravedad max(0,10;5 %)/max(0,03;5 %), progreso 0,05, pose 0,05/yaw 1°. Los discretos son exactos. También exige los valores esperados donde existe un valor aprobado, para que dos fallos iguales no aprueben. Una sola repetición fallida produce FALLA; faltar un par, un resumen, el fin de caso o las muestras físicas requeridas produce SIN EVIDENCIA. Resúmenes duplicados no se seleccionan arbitrariamente.

Antes de comparar cada magnitud se contrastan los cambios de la entrada realmente recibida: mismo movimiento/orientación/botones/selección y fronteras temporales dentro de tau. Por eso un problema del arnés no puede convertirse en equivalencia por casualidad. Las duraciones discretizadas pueden diferir hasta un paso. No se interpola una colisión para aparentar trayectorias iguales. La tabla informa los tres pares por magnitud.

CONOCIDA está limitada a las categorías aprobadas por Claude antes de medir. Este montaje mide cápsula, altura de rayo, gracia de R y velocidad vertical en derribo/victoria. No transforma cualquier fallo de detección/captura en conocido: los casos se han colocado con margen para evitar sus límites. El orden simultáneo vidas/R/misión y las poses ocupadas quedan sin evidencia; requieren un montaje específico. Los valores de cápsula/rayo/gracia conocidos se contrastan además con sus valores previos; un valor nuevo distinto también falla.

Quedan explícitamente SIN EVIDENCIA en el informe: mouse real/rampa/pared/escalón; refresco y combinación gravedad-empuje; pérdida/búsqueda/velocidad/límites de visión; persistencia del neutralizado, paso de jugador/rayos y habilidades sobre él; cancelación E por distancia/oclusión e idempotencia; poses de respawn ocupadas y conservación tras derribo; caer durante gracia; recuperación de cajas; orden simultáneo vidas/R/misión; salida derribado, HUD y bloqueo de habilidades en el backend tras victoria; Host 1P, recorrido completo, auditoría Editor, FPS, entrada externa/clic y diez ciclos/memoria. No se amplían tolerancias ni se declara aprobada una fila por la presencia de código compartido.

Riesgos pendientes de Play: apoyos y puntos de mira de los estabilizadores, ruta de patrulla/posición del Centinela al contacto, primera frontera PhysX y comportamiento de OnInput durante catch-up. El arnés utiliza reflexión **solo de lectura** sobre campos privados existentes para observar vida/modelo/servicios/configuración; esos nombres se han comprobado en las fuentes, pero un renombrado o stripping de IL2CPP puede invalidarlo. Validar primero Editor y build Mono. Un montaje no factible se registra y permite continuar los demás ensayos; un fallo de arranque/cierre aborta porque no existe una sesión limpia comprobable.

## Evidencia de este bloque

- Creadas 13 pruebas/casos EditMode (5 de entrada y 8 de secuencia): inactividad y asignaciones, activación sin foco, todos los controles, bloqueo de vida/victoria con R operativa, retirada de guion, exclusión de dispositivos, 90 ensayos ordenados, flancos con pasos 50/60 Hz, acciones R y continuación tras recarga. **No ejecutadas aquí.**
- Ejecutadas 27 comprobaciones sintéticas del comparador PowerShell: tolerancias inclusive/fuera, valores esperados, conocidas acotadas, tau, ángulos, NaN, tres pares, falta de repetición, duplicados, entrada distinta, vacío, catálogo común, fronteras físicas y prioridad de fallos. Resultado: 27 PASA. Ejecutada además importación/exportación CSV y salida Markdown con datos sintéticos; no son evidencia de juego.
- Revisados `Fusion.Runtime.xml` para Tick, IBeforeTick/IAfterTick y cierre, y `Assets/Photon/Fusion/Runtime/NetworkCharacterController.cs` para Teleport/Velocity/Grounded. No se supone IsClient=true: Single 2.1.4 conserva el IsClient=false observado por Claude.
- `git diff --check` sin errores de whitespace. Sin compilación, Play, builds ni cambios de escenas/prefabs/configuración/registros. Claude debe importar, revisar, compilar y observar la ejecución para aceptar este bloque.

Archivos modificados: `PlayerInputReader.cs`, `OfflineSimulationDriver.cs`, `PlayerSyncCallbacks.cs`, `NetPlayer.cs`, `NetMissionState.cs`. Nuevos: `Contracts/SimulationInstrumentation.cs`, `Contracts/EquivalenceSequence.cs`, `QA/EquivalenceRunner.cs`, `QA/EquivalenceWorld.cs`, `QA/EquivalenceCsv.cs`, `QA/EquivalenceContactProbe.cs`, `QA/EquivalenceFusionProbe.cs`, las dos pruebas EditMode, ambos scripts PowerShell y este documento. El probe Fusion se añade con AddGlobal solo durante el ensayo y se retira al terminar; no se registra un BeforeTick adicional en juego normal.
