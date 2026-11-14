# D-042 / P-024 — entrega de soporte para varios Centinelas

Base: `3e27c95`. Rama: `codex/F5-P024-centinelas`. Estado: **En revisión — sin verificar en Unity**.

`NetWorldLayout._sentinelTemplates` es un catálogo ordenado de `SentinelController` offline. Cada entrada captura su pose inicial, `EntityId`, `SentinelData`, patrulla y zonas de neutralización. Fusion crea una instancia del prefab de red por entrada y replica `NetSentinel.CatalogId` (índice + 1) antes de `Spawned`. Host y cliente aplican la misma entrada; aplicar configuración no mueve la pose recibida por red. Los cerebros, objetivos no disponibles, captura, neutralización y presentación son propios de cada instancia.

Compatibilidad: una lista vacía o nula usa `_sentinelTemplate`, `_patrolPoints` y `_neutralizationZones` antiguos si existe esa plantilla. Sin lista ni plantilla antigua hay cero Centinelas. Una lista no vacía reemplaza los campos antiguos y rechaza referencias nulas, plantillas repetidas, IDs cero/duplicados, datos inválidos y patrullas/zonas inválidas. `Mision_Laboratorio` no necesita migración ni tiene cambios en esta entrega. El banco sin `NetWorldLayout` conserva el prefab/posición únicos de `FusionSessionGateway`.

Reinicio global Fusion: el ciclo existente retira todos los objetos creados, restaura efectos y recrea todas las entradas con sus poses capturadas e IDs originales. El neutralizado se conserva por instancia durante un derribo/reaparición individual (D-018); el reinicio global sí crea estado de patrulla nuevo (D-028). La entrada tardía recibe objetos y estados actuales, sin volver a crear el mundo (D-029). `-fracture-nosentinel` impide crear todos en el host; en Offline desactiva todos los GameObjects indicados en el driver, incluidos sus colliders y presentación.

Offline ya admitía varios: `OfflineTargetComposition._initialBodies` registra un array y `OfflineSimulationDriver._sentinels` recorre un array para simular, resolver captura, comunicar gracia y olvidar al jugador al reaparecer. R completo mantiene la recarga de escena existente, restaurando ambos desde su serialización; no se cambia esta diferencia heredada (D-041). Los IDs del controlador son las identidades de los eventos del Centinela; los IDs de `ManipulableBody` pertenecen al registro local de habilidades, como antes.

HUD y audio (`OfflineHudComposition`, `NetHud`, `OfflineFeedbackAudio`, `NetFeedbackAudio`) consumen vida, misión y habilidades; no guardan un Centinela global. `SentinelStatePresenter` escucha su controlador o el estado de su propio `NetSentinel`. No requieren cambios. `NetWorldReport` añade `sentinelEntries`, ordenado por catálogo, con ID, estado/neutralizado, pose actual/inicial y gravedad por instancia; mantiene los campos únicos anteriores para las herramientas del laboratorio, asociados a la primera entrada. Los comparadores antiguos solo cubren el laboratorio; para QA de N1 hay que inspeccionar ambas entradas del array.

## Configuración exacta de N1 por Claude

1. Bajo la composición Offline, montar dos objetos completos: S1 en Z2 y S2 en Z3, con los componentes del Centinela existente. En **cada `SentinelController`** configurar:
   - `_entityId`: **1000 para S1, 1001 para S2**, sin repetir; los mismos valores viajan a las instancias Fusion.
   - `_data`: el `SentinelData` válido correspondiente (pueden compartirlo); conservar masas/escala del prefab existente.
   - `_patrolPoints`: ruta propia de esa zona, al menos un Transform; no compartir accidentalmente la ruta Z2 con Z3.
   - `_targets`: jugador Offline de N1; Fusion sustituye objetivos por los avatares actuales.
   - `_neutralizationZones`: triggers comunes de caída/neutralización que le correspondan. Pueden compartir fosos; un array vacío es válido.
   - Transform: pose inicial sobre el NavMesh de N1. Cada presentador offline debe referenciar su propio `_controller` y `_visor`, con `_externalPresentation = false`.
2. En **`OfflineSimulationDriver._sentinels`**: `[S1, S2]`.
3. En **`OfflineTargetComposition._initialBodies`**: conservar las cinco cajas e incluir el `ManipulableBody` de S1 y el de S2, una sola vez cada uno (orden recomendado C1…C5, S1, S2). Ambos deben poder recibir empuje y gravedad.
4. En **`NetWorldLayout._sentinelTemplates`**: `[SentinelController de S1, SentinelController de S2]`, en ese orden, mediante referencias a los objetos Offline de esta misma escena. Los campos antiguos `_sentinelTemplate`, `_patrolPoints` y `_neutralizationZones` dejan de consumirse con esta lista; se pueden vaciar en N1. Para una escena con cero Centinelas, vaciar también `_sentinelTemplate`.
5. En **`FusionSessionGateway`**: `_sentinelPrefab` sigue apuntando al prefab de red de Centinela existente; `_layout` debe apuntar al mismo `NetWorldLayout` que **`NetPhysicsWorld._layout`**. `_sentinelPosition` solo se usa en el banco sin layout. No hay un prefab de red distinto por entrada. El presentador de ese prefab conserva `_externalPresentation = true` y su propio visor.
6. Conservar la selección exclusiva de composiciones, catálogo de cajas, `_playableVolume`, `_fallZones`, `_spawnPoints` y referencias comunes del montaje N1. Las zonas de neutralización deben estar habilitadas, activas y ser triggers en una raíz común a ambos modos. Hornear el NavMesh propio de N1, con ambas patrullas; no tocar el laboratorio ni su NavMesh.

El nuevo campo `[Networked] CatalogId` exige recompilar **host y cliente con la misma versión** y pasar el weaving de Fusion en Unity. No se crean scripts nuevos ni se requieren GUID nuevos en esta entrega.

## Evidencia y pruebas pendientes

- 21 casos EditMode añadidos en `NetWorldLayoutTests` y `OfflineCompositionTests`: 0/1/2 entradas y cuerpos registrados, respaldo antiguo vacío/nulo y posición sin layout, precedencia de lista, orden e identidad entre catálogos, aplicación sin mover pose replicada, patrullas/datos/zonas por instancia, referencias e IDs inválidos, selección de apariciones y recreación de ambos con pose/estado inicial, neutralizar uno y reaparecer sin alterar el otro, cerebros/gracia independientes y exclusión QA de todos en ambos modos. La selección de apariciones probada es la que llama `SpawnWorld` al empezar y reiniciar.
- Compilación C# externa con Roslyn, referencias instaladas y DLL de Fusion: nueve ensamblados de producción y `Fracture.Tests.EditMode`. No ejecuta Unity, weaving, PhysX, NavMesh ni las pruebas de componentes. Log local: `Temp/D042-check/compile.log` (ignorado por Git).
- `git diff --check` sin errores. Intento de commit `feat(D-042): admitir varios Centinelas en offline y Fusion` detenido al preparar el índice: Git no puede crear `D:/RV/Fracture/.git/worktrees/codex/index.lock` por permisos. Cambios sin commit.
- No cambia lógica pura de `Fracture.Networking`; no se añaden casos en `Fracture.Tests.Networking`.
- Claude debe ejecutar las suites EditMode completas y Play/build: Offline y Host/Client con 0/1/2 Centinelas, neutralizar solo uno, derribo/reaparición con el otro activo y gracia para ambos, entrada tardía con uno neutralizado y otro manipulado, R global por host/cliente/ambos (dos poses/estados iniciales), `-fracture-nosentinel` y regresión de `Mision_Laboratorio` sin reconfigurarlo. El test de recreación comprueba catálogo/configuración; la destrucción y creación real mediante `NetworkRunner` y la recarga Offline requieren estas pruebas observadas.

Archivos de producción modificados: `SentinelController.cs`, `OfflineSimulationDriver.cs`, `NetWorldLayout.cs`, `PlayerSyncCallbacks.cs`, `NetSentinel.cs` y `NetWorldReport.cs`. Pruebas modificadas: `NetWorldLayoutTests.cs` y `OfflineCompositionTests.cs`. Documento nuevo: este informe. Sin cambios en escenas, prefabs, assets, paquetes ni registros de progreso.
