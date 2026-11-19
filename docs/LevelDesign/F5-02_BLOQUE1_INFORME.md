# F5-02 — Bloque 1: viento offline y núcleo compartido

Estado: **En revisión — No verificado en Unity**. Fecha: 2026-11-19.
Rama: `codex/F5-02-viento-1`. Base/HEAD sin modificar: `e8f8a3b01455ef772ff365b52d70cc173608c334`.
Asignación: bloque 1 del lote aprobado 21–27 nov; propuesta `F5-02_VIENTO_PROPUESTA.md`, revisada por Claude. Sin commit.

La implementación hace revisable el comportamiento solicitado. **V-R1..V-R5 siguen pendientes de aprobación del usuario**: los valores iniciales y la tecla son hipótesis editables en `WindData`, copiadas a `WindSettings`; este informe no las declara aprobadas ni equilibradas.

## Archivos creados

Todos los scripts están bajo `Assets/01_Scripts/`, salvo las pruebas indicadas.

| Archivo | Responsabilidad |
|---|---|
| `Contracts/WindState.cs` | Motivos, comando con épocas y generación, resolución, snapshot de corriente y snapshot de presentación por jugador |
| `Physics/WindSettings.cs` | Validación de datos inmutables y conversión común de segundos a ticks |
| `Physics/WindRules.cs` | Muestras/movimientos y reglas puras: lote estable, deduplicación, recarga, cupos, expiración, suma y topes horizontales |
| `Physics/WindData.cs` | ScriptableObject con todos los valores provisionales y la ruta del botón de selección |
| `Physics/WindBody.cs` | Opt-in de pieza registrada, invalidación de su vida física y bloqueo durante retorno |
| `Physics/WindSceneConfig.cs` | Configuración única por escena, catálogo offline y máscara de sólidos |
| `Physics/WindSimulation.cs` | Rayos, revalidación, muestras, vida de registros, integración autoritativa y eventos |
| `Composition/OfflineWindComposition.cs` | Disponibilidad/entrada/HUD offline y ciclo de vida, avanzado únicamente por el driver |
| `UI/WindPresentation.cs` | Texto puro de selección, recarga, cupo y resultado a partir de snapshots |
| `UI/WindHudView.cs` | Vista TMP que recibe los eventos de la composición |
| `Assets/Tests/EditMode/WindRulesTests.cs` | 41 casos de reglas y límites |
| `Assets/Tests/EditMode/WindSimulationTests.cs` | 16 casos del puente, recuperación, captura y vida de piezas |
| `Assets/Tests/EditMode/WindInputPresentationTests.cs` | 19 casos de entrada, selección y presentación |
| `Assets/Tests/EditMode/WindCompositionTests.cs` | 7 casos del driver, composición, combinaciones, reset magnético y cierre/reactivación |
| `docs/LevelDesign/F5-02_BLOQUE1_INFORME.md` | Este informe |

## Archivos modificados

| Archivo bajo `Assets/01_Scripts/` | Cambio |
|---|---|
| `Contracts/AbilityKind.cs` | `Wind` al final: conserva `None=0`, `Push=1`, `Gravity=2`, `Magnetism=3`; `Wind=4` es el identificador, su tecla provisional es 5 |
| `Gameplay/AbilitySelection.cs` | Disponibilidad y selección explícita de viento, conservando selección directa 1/2 y magnetismo |
| `Gameplay/PlayerInputReader.cs` | Acción privada con binding recibido de datos; despacho explícito de selección QA y bloqueo de disparos con selección desconocida/no disponible |
| `Composition/OfflineSimulationDriver.cs` | Enganches pequeños descritos abajo; sin cambiar el flujo de misión, R ni IA |
| `Composition/OfflineTargetComposition.cs` | Suprime la consulta/resaltado heredado de empuje cuando se selecciona viento, igual que magnetismo |
| `Physics/BodyRecovery.cs` | Invalida viento antes de restaurar la pose |
| `Physics/ManipulableBody.cs` | Invalida al cambiar de identidad/registro |
| `Physics/MagnetismBody.cs` | Invalida antes de la captura autoritativa; `Present` de proxies no aplica física |
| `Physics/MagnetismSimulation.cs` | Marca retorno pendiente antes de restaurar, lo libera al terminar/desregistrar/cerrar y cancela incluso si la pose está ocupada |

No se modificaron Networking/Fusion, escenas, prefabs, assets, metadatos, asmdef, paquetes, configuración del proyecto, documentos Word ni los registros de checklist/progreso.

## Decisiones técnicas

1. **Un único `WindRules.Step` cierra lote e integra.** Ordena por jugador/secuencia y desempates explícitos. Un tick repetido no integra; una secuencia repetida no crea ni refresca corriente. También consume los rechazos de consulta para impedir que el mismo comando rechazado se acepte después. Datos/muestras/delta inválidos no consumen el tick.
2. **Reloj de simulación fijo, sin reloj de pared.** Offline usa los ticks y el delta del driver. `SecondsToTicks` aplica techo con división decimal para evitar un tick extra por la representación binaria de `0.02f`. Inicio inclusivo y fin exclusivo. El delta debe permanecer fijo durante la época; un cambio requiere nueva época/configuración. El mismo método queda disponible para Fusion.
3. **Tres identidades distintas.** Época de mundo, generación de vida del jugador y época de registro/retorno de pieza. Cada registro e invalidación recibe una época de pieza creciente dentro de la simulación; sustituir una pieza por otra con el mismo ID de catálogo no hereda comandos. La composición avanza su época al reinicializarse. `WindSimulation.Reset(nuevaEpoca)` limpia efectos, recargas, secuencias y cola; después hay que registrar las generaciones de jugadores de nuevo.
4. **Sin pérdida de recarga por cancelación.** Captura, retorno, desactivación, desregistro o ausencia de muestras cancelan corrientes. Derribo/checkpoint solo invalidan nuevas solicitudes mediante la generación del servicio existente; las corrientes aceptadas y su recarga continúan. Las reglas no liberan plazas por desconexión: una corriente aceptada ocupa su plaza hasta vencer/cancelarse.
5. **Datos propios, sin fallback a empuje.** La entrada recibe el binding como string, sin añadir una referencia Gameplay→Physics ni modificar el mapa Player. La selección QA conserva Wind y rechaza su disparo si no está disponible. El driver solo despacha Push/Gravity al servicio del MVP. E/R, 1–4 y las acciones magnéticas mantienen su ruta; derecho/Backspace con Wind no cancelan ni reinician viento.
6. **Primer sólido y doble validación.** El puente consulta con triggers ignorados, sin buscar detrás del primer impacto; revalida el rayo al cerrar el paso. Exige WindBody habilitado, ManipulableBody activo y registrado y Rigidbody dinámico. Excluye actores que implementan `IManipulationHost` y objetos bajo CharacterController, además de los objetos sin opt-in. Una configuración ambigua, catálogo duplicado o datos inválidos fallan cerrados. Cambiar datos durante la sesión cierra la simulación en lugar de mezclar configuraciones.
7. **Una escritura por cuerpo/paso.** Suma vectores por pieza, limita fuerza, integra F·Δt/m y limita XZ conservando Y. Usa acumulación intermedia en double para soportar entradas finitas extremas sin desbordar el cálculo. No usa AddForce, no restaura velocidad al vencer y no cambia gravedad global ni `maxLinearVelocity`. Después actúa el magnetismo existente, conservando su límite total y su prioridad de captura.
8. **Eventos para presentación y cancelación.** La vista no consulta reglas ni entrada en Update. El modelo puro recibe tick/readyTick; un snapshot tardío muestra solo la recarga restante y no reproduce un inicio. Recuperación/captura notifican antes de mover o fijar el cuerpo. Las suscripciones se retiran al cerrar.

## Enganches del driver y coordinación con F5-08.a

El diff del driver es **8 líneas añadidas y 1 sustituida**, en puntos locales equivalentes a los del magnetismo; no se extrajeron ni reordenaron métodos heredados. Dos líneas corresponden a la ruta operativa Submit/Step; el resto conserva referencia, inicialización y cierre:

| Lugar | Enganche que debe conservarse al integrar F5-08.a |
|---|---|
| Junto a `_magnetism` | Campo `_wind` |
| `Awake`, después de inicializar magnetismo | Obtener componente y llamar `Initialize(_input, player)` |
| `FixedUpdate`, tras fijar orientación de cámara, dentro de `canAct` | `_wind?.Submit(...)`; recibe también el reset magnético para impedir viento en sus piezas en ese mismo paso |
| Despacho de habilidad del MVP | Guardar la condición explícita Push/Gravity; Wind no entra en ese servicio |
| `AdvanceWorld` | **World.Simulate → Wind.Step → Magnetism.Step → Centinelas** |
| `OnDisable` | `Wind.Shutdown` |
| `OnEnable` | Reinicializar viento con los mismos datos de jugador/entrada |

El reset completo actual de Offline recarga la escena: OnDisable elimina cola/efectos/recargas y la escena nueva crea estado limpio. **Si F5-08.a sustituye esa recarga por un reinicio en memoria**, conectar también un reset de viento con época nueva, limpieza de flancos/solicitudes antiguas y actualización de generación del jugador. No conectar ese reset al derribo ni al checkpoint individual. La restauración de poses sigue a cargo del sistema de recuperación/misión, no de viento.

## Evidencia y pruebas pendientes

- `git diff --check`: sin errores.
- Compilación estática con Roslyn del SDK .NET 10.0.401, C# 9, usando las referencias/defines de los rsp existentes de Unity **6000.5.6f1**. Compilaron, en orden, **Fracture.Contracts, Fracture.Physics, Fracture.Gameplay, Fracture.UI, Fracture.Offline y Fracture.Tests.EditMode**. Los assemblies dependientes usaron las DLL nuevas de esta comprobación.
- **0 errores; 24 advertencias CS0618 en código previo** (`MainMenuController`, `EquivalenceRouteSceneTests`, `EquivalenceInputTests`, `MagnetismPoseSafetyTests`), ninguna en los archivos nuevos. Rsp, DLL y log local en `Temp/F5-02-compile/`; son temporales ignorados por Git, no una build ni evidencia de ejecución Unity.
- **83 casos nuevos escritos y compilados; ninguno ejecutado.** Las pruebas de composición cargan Offline por reflexión, siguiendo la suite existente: EditMode no referencia Fracture.Offline directamente. No se añadieron referencias Fusion ni se alteraron asmdef.
- Cubiertos por código de pruebas: escala por masa/tiempo, límites/NaN/infinitos, intervalo de vigencia, delta fijo, suma/oposición, cupos y orden estable, deduplicación, generaciones/épocas, captura/retirada, retorno bloqueado, BodyRecovery antes del teletransporte, sustitución de IDs, revalidación de oclusión, triggers, opt-in/actores/cinemáticos, selección real mediante su callback y binding, QA sin fallback, foco/cursor, presentación, cierre/reactivación, gravedad→viento→empuje y reset magnético antes de integrar viento en el driver.
- **Pendiente de Claude:** ejecutar la suite EditMode completa, incluidas F5-MAG y las nuevas Wind*, importar con sus GUID, comprobar consola y hacer Play/build. La prueba de entrada por callback no sustituye el teclado real. No se certifican regresión, contactos PhysX, balance ni jugabilidad a partir de la compilación.

## Montaje en Editor a cargo de Claude

1. Importar los nuevos `.cs` y versionar sus `.meta` junto con ellos antes de conectar referencias. No se generaron GUID fuera del Editor.
2. Crear **WindData por defecto** mediante `Fracture/Wind Data`. Valores provisionales: alcance 10 m, masa máxima 80 kg, fuerza 120 N, duración 3 s, recarga 4 s, fuerza combinada máxima 240 N, velocidad horizontal máxima 6 m/s, una corriente por jugador, dos por equipo, binding `<Keyboard>/5`. Confirmar aprobación/balance antes de tratarlos como definitivos. No cambiar assets del MVP para simular estos datos.
3. Crear **`Sandbox_Viento` derivado de `Sandbox_Magnetismo`**, con GUID/NavMesh propios. Mantener el original. Añadir un único WindSceneConfig en la raíz común, asignar WindData, máscara que incluya todos los oclusores y catálogo de cajas offline sin duplicados.
4. Añadir WindBody solo a las cajas/piezas permitidas (10/10/10/25/60 kg del banco). Mantener ManipulableBody/Rigidbody y su registro en `OfflineTargetComposition._initialBodies`; configurar también ManipulableData/volumen de recuperación. El catálogo de viento no sustituye ese registro. No añadir a Centinela/jugador, anclaje, panel, objetivos ni núcleo. Una devolución local nueva debe llamar BeginReturn/EndReturn, o invalidar antes de cambiar pose si es inmediata.
5. Añadir **OfflineWindComposition al mismo GameObject que OfflineSimulationDriver**, dentro de la raíz Offline. No añadirlo a la raíz Fusion ni poner otro FixedUpdate. Conservar OfflineMagnetismComposition y sus referencias.
6. Crear un texto TMP en el Canvas existente, añadir WindHudView y enlazar `_text`; asignar esa vista a `_hud` de OfflineWindComposition. Comprobar selección, Listo/Recarga, motivos y ocultación al deshabilitar. El binding mostrado procede de la acción configurada, no de una tecla incrustada en el HUD.
7. Montar suelo/recepción estáticos, escalón, refugio y retorno seguro, según §9 de la propuesta. Probar W1–W5/W8/W9 offline: 5/clic, mantener clic, masas, oclusión, vertical inválida, cajas capturadas, gravedad/viento en ambos órdenes, empuje, Backspace magnético con pose libre/ocupada, recuperación, derribo/R/checkpoint y salida/reentrada de escena. Laboratorio, N1 y banco MAG deben mantener sus controles y resultados.

## Riesgos y bloque 2

La fuerza y el tope de velocidad se escriben en el paso autoritativo previo a PhysX. Contactos/fricción y posibles excesos horizontales causados después por colisiones necesitan observación en Play; no se ha impuesto un tope total de Rigidbody que altere Y. Tampoco se han creado flecha/silueta/temporizador sobre la pieza ni audio: este bloque entrega el HUD mínimo solicitado. El coste de consultas/asignaciones y el recorrido secuencial se medirán en el banco.

Plan del bloque 2, **sin implementación en este bloque**:

1. `NetWindWorld`: host único; obtener origen/orientación de la pose autoritativa, validar vida/época/selección, traducir NetworkId↔CatalogId, cerrar el lote después de todos los inputs y llamar al mismo WindSimulation/WindRules antes del magnetismo. Nada de delta-v en clientes.
2. Nuevo **bit de selección Wind en NetInputMapper**, sin renumerar botones existentes; reutilizar Fire, rechazar selecciones incompatibles y descartar flancos ante pérdida de captura, derribo, victoria, reinicio y transición.
3. Snapshot replicado acotado de corrientes y recargas: identidad de efecto/época/pieza, dirección fija, inicio/fin y revisión/configuración compatible. Reutilizar poses físicas existentes y presentación pura; añadir los indicadores de pieza que se asignen.
4. Entrada tardía: snapshot vigente y solo tiempo restante, sin disparo/sonido histórico ni fuerza atrasada. Salida/reentrada de cliente no libera anticipadamente corrientes ni permite una tercera; no heredar generación previa. Cierre de runner/escena y reinicio común limpian cola, efectos, recargas y suscripciones con época nueva.
5. EditMode de mapper/autoridad/snapshots y QA W* Host+Cliente, alternando operador, más entrada tardía, captura/retorno, reset simultáneo y dos sesiones consecutivas. Registrar evidencia real y repetir regresión MAG/laboratorio/N1 antes de integrar.
