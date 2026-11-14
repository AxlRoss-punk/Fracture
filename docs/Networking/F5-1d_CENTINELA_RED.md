# F5-1.d — aparición y navegación del Centinela en red

Base: `claude/F5-N1`, `b136cd0f28f7cb153bb3fbe3269eb714da383ed9`. Rama: `codex/F5-net-centinela`.
Estado: **En revisión — No verificado en Unity**.

## Diagnóstico y evidencia

Lectura del GDD v1.0, MVP, checklist, progreso, decisiones, responsables, F3-02, D-042, código y prefab solicitados. Sin abrir el Editor ni modificar registros o contenido serializado. Se inspeccionaron también el proveedor y el IL de `Assets/Photon/Fusion/Assemblies/Fusion.Runtime.dll`, el SDK 2.1.4 instalado; no se infieren sus condiciones solo a partir de documentación de otra versión.

**Salto: la hipótesis de Claude coincide con el orden comprobado del SDK.** `NetworkObjectProviderDefault.InstantiatePrefab` llama a `Instantiate(prefab)` sin posición. La raíz de `Centinela_Red.prefab` está en `(0,0,0)`, activa, con `NavMeshAgent` habilitado. Por tanto, el agente y `SentinelController.Awake` arrancan antes de recibir la pose pedida. En `NetworkRunner.SpawnInternal`, `TryAcquireInstance` precede a `ApplySpawnArgsUnity` y a los callbacks `onBeforeSpawned`/`Spawned`. `ConfigureWorld` guarda la pose para recuperación, pero no recoloca la simulación interna del agente. El respaldo sin layout conserva incluso la pose de recuperación capturada por `Awake` en el origen.

Los informes suministrados reproducen el fallo ya al primer cuarto de segundo:

| Log host | Tiempo Fusion | Entrada | Posición aproximada |
|---|---:|---|---|
| `Temp/evidencia/coop2/host.log` | 0,203125 | S1 / S2 | `(0,0,28)` / `(-6,0,47)` |
| mismo | 0,453125 | S1 / S2 | `(0.0, 0.08, 27.95)` / `(-0.003, 0.08, 0.671)` |
| `Temp/evidencia/mvp1/host.log` | 0,484375 | Laboratorio | `(-7.5, 0, -4.6)` |
| mismo | 0,734375 | Laboratorio | `(-0.001, 0.08, -0.001)` |

Que S1 conserve su zona no prueba que la inicialización sea correcta: el resultado depende de la vinculación inicial del agente y del primer ciclo de navegación. El mecanismo es anterior al catálogo D-042. La confirmación dinámica del orden nativo de Unity queda pendiente.

Límite de la evidencia: `coop2/client.log` termina con `GameNotFound` (32758), sin entrar en Playing. Ese ensayo reproduce el fallo del host, pero no demuestra una sesión N1 2/2 ni coincidencia entre pares; debe repetirse la conexión al validar.

**Velocidad: existe un conflicto de posición con la interpolación del host; no hay evidencia suficiente para atribuir las cifras únicamente a ventanas sin foco.** En esta DLL:

- `NetworkTransform.CanInterpolateCheckModeAndDisabled` excluye Server dedicado y Single; Host puede interpolar. `DisableSharedModeInterpolation` solo lo evita en Shared, aunque se active también esa bandera en Host.
- `CanInterpolateCheckForecastAndBody` permite interpolar el cuerpo cinemático del host con Forecast activado (como el prefab). Desactivar Forecast tampoco excluye un cuerpo cinemático de esa ruta.
- `NetworkTransform.Render` escribe posición/rotación sobre el mismo Transform raíz. `IBeforeAllTicks` puede restaurar además la pose del snapshot; `IAfterAllTicks` y `IBeforeCopyPreviousState` capturan su estado. Con `agent.updatePosition = true` la pose de presentación y la posición interna del agente están acopladas.
- `ApplyNavigation` asigna 2,5/3,8 m/s directamente desde el cerebro, sin multiplicar por delta. Solo cambia destino cuando procede; `isStopped` responde a llegada/espera, no se alterna por cada tick indiscriminadamente. El agente integra su movimiento en el ciclo nativo de Unity: llamar a `Simulate` 64 veces/s no equivale a moverlo manualmente 64 veces. El cuerpo es cinemático durante navegación; PhysX toma el control únicamente con el agente deshabilitado. `NetPhysicsWorld` no mueve por recuperación un cuerpo cinemático.

Recalculando la suma de distancias XZ entre informes y dividiendo por su intervalo Fusion: S1 en `coop2`, 8,21875–17,765625 s, recorre 2,30693 m → **0,24164 m/s**; laboratorio en `mvp1`, 8–18 s, 0,27920 m → **0,02792 m/s**. Son medias de recorrido con estado Patrol, no mediciones de velocidad máxima libre de paradas. Los logs antiguos no contienen FPS, `agent.velocity`, `isStopped` ni delta de Unity; no permiten separar cuantitativamente interpolación, esperas, bloqueo de ruta y estrangulamiento. La diferencia ×10 entre ejecuciones por sí sola no demuestra su causa. El parche corrige el acoplamiento comprobado; que explique toda la lentitud se debe verificar en builds.

## Cambio mínimo

`SentinelController.InitializeNavigation` deshabilita el agente, sitúa cuerpo/Transform, lo habilita y hace `Warp` a la pose de aparición; sincroniza la altura efectiva del NavMesh y guarda la pose configurada para recuperación. Solo admite inicialización antes del primer paso y con controlador activo, sin manipulación ni neutralización. Un Warp fallido deja el agente deshabilitado y `NetSentinel` informa el error y no lo registra como listo.

`NetSentinel.Spawned` lo llama **solo en el host**, después de aplicar el catálogo, con la pose recibida de `Runner.Spawn`. También cubre el banco sin layout. El reinicio global ya recrea cada instancia mediante `SpawnWorld`, por lo que repite esta inicialización. El cliente tardío sigue aplicando solo configuración, sin Warp ni restablecimiento de su pose viva.

El host solicita `externalPosePresentation: true`: desactiva únicamente `agent.updatePosition`. Antes de percepción, neutralización, captura y cesión a una habilidad, el controlador copia `agent.nextPosition` a cuerpo/Transform. Así, la presentación interpolada no realimenta la posición del agente. La recuperación desde manipulación conserva este desacoplamiento; durante manipulación o neutralización no se copia navegación sobre PhysX. Se mantienen velocidades, aceleración, rotación nativa del agente, destinos, esperas y reglas del cerebro. Offline conserva la actualización automática habitual.

Es el uso previsto de [`NavMeshAgent.updatePosition`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/ai/navmeshagent/updateposition) y [`nextPosition`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/ai/navmeshagent/nextposition): desacoplar posición simulada y Transform para controlar explícitamente su transferencia. El efecto completo de la interpolación sigue sujeto a prueba de ejecución.

No se modifica Forecast, `NetworkTransform`, frecuencia de tick/render, `Time.timeScale`, física global ni balance. No se necesita cambiar escenas, prefabs ni assets. `Mision_Laboratorio` conserva su catálogo antiguo y N1 sus dos entradas. Los argumentos QA existentes siguen funcionando.

Con `-fracture-report`, `NetSentinel` añade una línea `[Navegacion N]` por segundo: tick, frame, tiempos escalado/no escalado, delta, foco, cuerpo cinemático, agente navegando/parado, velocidad configurada/real y `nextPosition`. Permite distinguir el avance interno del agente de la pose interpolada de `[Mundo]`.

## Pruebas y validación pendiente

Nuevo `Assets/Tests/EditMode/SentinelNavigationSpawnTests.cs`: **13 casos**. Construye un NavMesh aislado en memoria y reproduce instancia activa seguida de cambio de Transform: poses de Laboratorio/S1/S2, modo automático y presentación externa, dos apariciones por caso. Comprueba cuerpo/agente/Transform y pose de recuperación; imposibilidad de recolocar una instancia ya simulada o un proxy; frames de presentación que no rebobinan al agente; cesión de la pose vigente a física y recuperación posterior. Dos casos comprueban mediante reflexión las condiciones de interpolación del SDK local. La prueba de desplazamiento conserva un avance nativo con `NavMeshAgent.Move`; **no mide una patrulla real de diez segundos ni ejecuta Fusion**.

Compilación C# externa con Roslyn y referencias locales: nueve ensamblados de producción y `Fracture.Tests.EditMode` compilados; las versiones finales de AI, Fusion y Tests se recompilaron después del parche. Log final: `Temp/F5-net-centinela-check/compile-final.log`. Advertencias de serialización y APIs obsoletas preexistentes; sin errores finales. `git diff --check` sin errores. No se ejecutaron las pruebas, el weaving, NavMesh de escenas, PhysX ni conexiones. El NavMesh de prueba no sustituye el de N1/Laboratorio.

Claude debe importar el nuevo `.cs` y versionar su `.meta`, ejecutar EditMode y reconstruir **ambos procesos con el mismo código**. No hay conexiones nuevas que montar en el Editor. Para cerrar:

1. En `Mision_Laboratorio` y `N1_Experimento`, ejecutar Host/Client con `tools/Start-CoopLab.ps1`, `-fracture-report`, primero visibles con foco en host. Registrar commit/build, 2/2 participantes, RTT y FPS del host. Mantener los jugadores fuera de detección para medir patrulla, sin habilidades.
2. Al aparecer y tras R global, registrar pose inicial y pose a **1 s desde la aparición** por `catalog`/`entityId`: laboratorio `(-7,5; 0; -4,6)`, N1 S1 `(0; 0; 28)`, S2 `(-6; 0; 47)`. Se admite movimiento de patrulla y ajuste de altura: como cota conservadora de patrulla, desplazamiento XZ ≤ 2,5 m más 0,2 m de tolerancia en ese segundo; ninguno debe aparecer cerca del origen por un salto. No exigir que permanezcan exactamente inmóviles un segundo. Comparar snapshots de host/cliente en el mismo tick o tiempo de simulación, admitiendo el retardo de presentación.
3. Medir **10 s por Centinela**, sumando distancias XZ consecutivas de `next` y de `[Mundo]`, divididas por el tiempo correspondiente. Anotar tiempo Fusion y tiempo Unity/no escalado; obtener FPS por diferencia de `frame`/`unscaled`. En un tramo despejado, Patrol, sin esperas y tras acelerar, la media debería acercarse a 2,5 m/s (referencia QA: ±10 %); Chase libre, a 3,8 m/s. Si la ruta no ofrece diez segundos continuos, registrar también el promedio bruto con paradas y separar los intervalos `detenido`; no exigir 2,5 al promedio que incluye frenado y esperas. Muestrear más de 1 Hz si los giros hacen que las cuerdas entre posiciones subestimen recorrido. No cambiar rutas ni balance para ocultar el fallo.
4. Repetir con host visible sin foco y luego oculto. Si `next` y `velocity` se mantienen correctos pero cambia el avance respecto al reloj de pared, contrastar delta, FPS y ambos relojes antes de atribuirlo a estrangulamiento. Si `velocity` sigue baja con `speed=2,5`, `detenido=false` y ruta libre, el defecto de velocidad sigue abierto: conservar esas líneas y el estado de ruta para investigar, sin compensar velocidad por FPS. La prueba visible con foco es obligatoria para cerrar velocidad.
5. Comprobar cliente tardío con Centinela desplazado/neutralizado, derribo/reaparición individual sin restablecer al neutralizado, empuje/gravedad y recuperación, R global iniciado por ambos roles, S1/S2 independientes, Offline y `-fracture-nosentinel`. La orientación/detección y el contacto de cajas con el cuerpo cinemático deben conservar su comportamiento.

## Archivos de la entrega

- Modificados: `Assets/01_Scripts/AI/SentinelController.cs`, `Assets/01_Scripts/Networking/Fusion/NetSentinel.cs`.
- Creados: `Assets/Tests/EditMode/SentinelNavigationSpawnTests.cs`, este informe.
- Pendientes: revisión de Claude, importación/GUID del test, ejecución de pruebas y mediciones anteriores. Estado máximo: **En revisión — No verificado en Unity**.

Intento de commit `fix(F5-1.d): sincronizar aparición y navegación del Centinela en red`: Git rechazó la preparación del índice porque no puede crear `D:/RV/Fracture/.git/worktrees/codex/index.lock` (`Permission denied`). Entrega sin commit; no se alteraron permisos ni se intentó integrar o publicar.
