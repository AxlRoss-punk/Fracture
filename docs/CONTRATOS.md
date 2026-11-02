# F0-06 — Contratos y responsables del MVP

**Estado:** propuesta para revisión de Claude; no implementada ni verificada en Unity.  
**Fecha:** 2026-11-01. **Base:** `ed05ca5816c1ccbb084ae5ee6899d9b50ba5d639`.  
**Alcance de esta entrega:** solo este documento; no crea scripts, carpetas, assemblies ni assets.

Fuentes leídas: `AGENTS.md`, GDD v1.0, `MVP.md`, `CHECKLIST_MVP.md`, `PROGRESO.md`, `DECISIONES.md`, `RESPONSABLES.md` y `ENTORNO.md`. Ante conflicto prevalecen el alcance aprobado y D-011 a D-015. Las elecciones técnicas siguientes son propuestas, no decisiones aprobadas adicionales.

## 1. Límites y reglas comunes

- FPS 3D Windows, teclado y mouse, caminar, **correr**, mirar, saltar e interactuar; sin VR (D-010, D-013).
- Una misión, dos estabilizadores y salida; empuje y gravedad temporal por objeto; un Centinela; solo offline y cooperativo de dos con Fusion 2 Host Mode. La zona gravitacional es alternativa posterior dentro de F1-04 si las pruebas la justifican, no un segundo sistema obligatorio.
- El Centinela admite ambas habilidades (D-012). Manipularlo no lo neutraliza automáticamente: solo una caída o colisión ambiental válida cambia su estado. No hay vida, daño directo ni interfaces de daño.
- Jugador alcanzado por el Centinela o caído al vacío: derribo y reaparición individual en checkpoint, sin barra de vida. Persisten estabilizadores; la autoridad recupera objetos de misión fuera de zona y restaura la patrulla (D-011).
- Si sale el cliente, el host continúa solo; si sale el host, el cliente vuelve al menú con aviso (D-014). Sin migración de host ni reinicio global por derribo.
- Balance en ScriptableObjects; estado mutable por sesión separado de esos assets. No cambiar `Physics.gravity` ni pausar la partida en red con `Time.timeScale = 0`.

Entorno comprobado documentalmente: Unity **6000.5.6f1**, URP 17.5.0, Input System 1.20.0 exclusivamente nuevo, AI Navigation 2.0.14 y Test Framework 1.7.0. Fusion **2.1.3 aún no instalado**: su integración y cualquier addon se verifican en F3-01, no se presuponen disponibles en F1.

## 2. Carpetas, responsables y asignaciones

Los roles son los de `RESPONSABLES.md`; no asignan automáticamente trabajo a un ejecutor. Claude delega cada ID y sus archivos. Codex solo modifica lo autorizado en su worktree; Claude importa, conecta y prueba en Editor, versiona los `.meta`, integra y mantiene checklist/bitácora. No hay dos editores simultáneos del mismo archivo.

| Carpeta | Dueño del área | Responsabilidad propuesta |
|---|---|---|
| `Assets/01_Scripts/Gameplay/` | GMP / gameplay-physics | Entrada, motor FPS, selección y validación de habilidades, estado de jugador |
| `Assets/01_Scripts/Contracts/` (propuesta) | DIR; cambios revisados por áreas consumidoras | Interfaces, identificadores, mensajes y snapshots compartidos; sin implementaciones |
| `Assets/01_Scripts/Composition/` (propuesta) | DIR, con GMP | Composición y conductor offline; une servicios sin introducir referencias entre áreas |
| `Assets/01_Scripts/Physics/` | GMP / gameplay-physics | Cuerpos manipulables, raycast físico, empuje, gravedad local y recuperación de objetos |
| `Assets/01_Scripts/AI/` | AIA / enemy-ai | Centinela: navegación, detección, contacto, alternancia de física y neutralización |
| `Assets/01_Scripts/Missions/` | AIA / enemy-ai | Estabilizadores, checkpoints y estado compartido de misión; DES define contenido |
| `Assets/01_Scripts/Networking/` | NET / multiplayer-fusion | Adaptadores Fusion, sesiones, autoridad, reloj y composición online; sin duplicar reglas |
| `Assets/01_Scripts/UI/` | UI / interface-audio | Presentadores, menú, HUD y receptores de feedback/audio |
| `Assets/02_Prefabs/UI/`, `Assets/07_Sprites/`, `Assets/05_Audio/` | UI; integración exclusiva de Claude | Recursos visuales y sonoros; sin lógica de misión |
| `Assets/Tests/` | QA / qa-integration; autor del cambio aporta casos | EditMode, PlayMode y pruebas de integración diferenciadas |
| `Assets/00_Scenes/`, `docs/LevelDesign/` | DES / game-design | Encuentro, rutas y soluciones; escenas/prefabs solo Claude |
| `docs/QA/` | QA | Actas con evidencia observada y commit |

Las subcarpetas propuestas no existen por efecto de este documento. Las instancias `.asset` de datos van en `Assets/_SO/<Área>/` (D-020); sus clases, en `01_Scripts/<Área>/`. Claude crea los `.asset`. DIR autoriza los `.asmdef` y su importación: no se incluyen entre los `.cs` delegables por defecto.

### Cobertura de F1 a F4

Cada fila conserva el responsable del checklist y distingue colaboradores del dueño de los archivos. Las dependencias del checklist siguen vigentes; esta tabla no las sustituye ni marca tareas completadas.

| ID | Responsable del checklist | Área/carpeta de entrega y colaboración |
|---|---|---|
| F1-01 | GMP | Gameplay: entrada y motor FPS, incluida carrera; NET revisa frontera de entrada/paso |
| F1-02 | GMP | Gameplay: selección; Physics: consulta sobre capas/componentes permitidos |
| F1-03 | GMP | Gameplay: reglas de activación; Physics: empuje y límites |
| F1-04 | GMP | Gameplay: reglas/recarga; Physics: gravedad temporal y restauración |
| F1-05 | GMP | Physics: masas/capas/recuperación; Missions define qué objetos son necesarios |
| F1-06 | UI | Scripts/UI, UI y Audio: estado visible y feedback; consume eventos de GMP |
| F1-07 | QA | Tests y docs/QA: controles/física offline; Claude ejecuta Editor |
| F2-01 | AIA | AI: patrulla/detección/persecución; datos SentinelData |
| F2-02 | AIA | AI: neutralización; GMP colabora en Physics para manipulación y choques |
| F2-03 | DES | Scenes y docs/LevelDesign: encuentro con dos soluciones; AIA/GMP validan viabilidad |
| F2-04 | DES | DES define posiciones/reglas; AIA implementa componentes de estabilizador en Missions bajo asignación expresa |
| F2-05 | GMP | Gameplay: derribo/reaparición; AIA implementa misión/checkpoint en Missions; DIR coordina contrato compartido |
| F2-06 | DES | Scenes: recorrido completo; Claude conecta componentes de las áreas |
| F2-07 | QA | Tests y docs/QA: recorrido solo, recuperación y ausencia de bloqueos |
| F3-01 | NET | Networking; Claude instala SDK/addon si se aprueba y configura Packages/SDK/assets |
| F3-02 | NET | Networking y propuesta técnica en docs: Host Mode, autoridad y desconexión; DIR revisa |
| F3-03 | NET | Networking: crear/unirse, límite dos, ciclo de sesión; UI presenta resultado |
| F3-04 | NET | Networking: adaptador de entrada/motor y avatares; GMP conserva motor común |
| F3-05 | NET | Networking: adaptadores de habilidades/cuerpos; GMP conserva reglas de Physics |
| F3-06 | NET | Networking: réplica de AI/Missions/jugadores; AIA/GMP revisan estados |
| F3-07 | QA | Tests y docs/QA: dos instancias/equipos, latencia medida y desconexiones |
| F4-01 | UI | Scripts/UI y UI: Solo / Crear sesión / Unirse / Salir; NET expone puerto de sesión |
| F4-02 | UI | Scripts/UI y UI: HUD y compañero; consume snapshots/eventos |
| F4-03 | UI | Scripts/UI, UI y Audio; materiales/VFX y conexión en Editor por Claude |
| F4-04 | DIR | Claude: build Windows, configuración y escena inicial; QA verifica ejecutable |
| F4-05 | QA | docs/QA y Tests: consola, rendimiento real y referencias sin asignar |
| F4-06 | QA | docs/QA: demostración completa 1P/2P con evidencia |
| F4-07 | DIR | Claude: cotejo de criterios, checklist/PROGRESO y documentos; revisión cruzada |

**Desajuste detectado:** F2-04 figura como DES y F2-05 como GMP, mientras Missions pertenece a AIA. Se propone separar definición/aceptación del ID y escritura del código según la tabla, mediante delegaciones concretas. No trasladar Missions a Gameplay ni editarla por inferencia del ID. La expresión «daño ambiental» de RESPONSABLES se interpreta como neutralización por evidencia física, nunca puntos de vida.

## 3. Namespaces y Assembly Definitions

Un namespace raíz por assembly, `Fracture.<Área>`. Contracts y Composition tienen carpeta propia en `01_Scripts/` (D-020) y su propio `.asmdef`; Contracts **no depende de Gameplay**. Ningún contrato expone tipos de Fusion, Input System, NavMeshAgent, UI ni un Rigidbody mutable.

La tabla enumera **todas las referencias internas directas permitidas**; las no listadas se prohíben. Todos los runtimes pueden usar UnityEngine/System según necesidad. Las referencias externas específicas se indican aparte y se verificarán por nombre real al importar.

| Assembly / namespace | Ubicación del `.asmdef` propuesto | Referencias internas permitidas | Externas específicas |
|---|---|---|---|
| `Fracture.Contracts` | 01_Scripts/Contracts | Ninguna | UnityEngine para tipos geométricos; sin SDKs |
| `Fracture.Gameplay` | Gameplay | Contracts | Unity.InputSystem |
| `Fracture.Physics` | Physics | Contracts | Módulo Physics de Unity |
| `Fracture.AI` | AI | Contracts, Physics | Navegación de Unity; Unity.AI.Navigation si usa sus componentes |
| `Fracture.Missions` | Missions | Contracts | Ninguna adicional |
| `Fracture.UI` | UI | Contracts | Framework UI elegido por Claude para F1-06/F4; no decide este documento |
| `Fracture.Offline` / `Fracture.Composition` | 01_Scripts/Composition | Contracts, Gameplay, Physics, AI, Missions, UI | Ninguna adicional |
| `Fracture.Networking` | Networking | Contracts, Gameplay, Physics, AI, Missions, UI | Assemblies de Fusion y, si se adopta, Physics Addon |
| `Fracture.Tests.EditMode` | Tests/EditMode | Contracts, Gameplay, Physics, AI, Missions | Unity Test Framework/NUnit; solo Editor/test assemblies |
| `Fracture.Tests.PlayMode` | Tests/PlayMode | Contracts, Gameplay, Physics, AI, Missions, UI, Offline | Unity Test Framework; solo pruebas |
| `Fracture.Tests.Networking` | Tests/Networking | Contracts, Networking y runtimes probados | Test Framework y Fusion; solo después de F3-01 |

En la tabla, nombres abreviados como Contracts significan `Fracture.Contracts`. El namespace de tipos auxiliares puede añadir `.Abilities`, `.Players`, `.Presentation` o `.Data` sin crear otro assembly.

**Solo `Fracture.Networking` y `Fracture.Tests.Networking` pueden referenciar Fusion en código propio.** Las dependencias del SDK/addon son externas y no modifican esta regla. Los nombres exactos de sus assemblies y la configuración de weaving se verifican en F3-01; no asumir que el nombre del namespace es el del `.asmdef`.

Orden topológico válido: Contracts → Gameplay/Physics/Missions/UI → AI → Offline/Networking → Tests. Aquí la flecha expresa orden de construcción, no referencia inversa. Offline y Networking nunca se referencian entre sí. Ningún runtime referencia Tests ni assemblies Editor. Así no existen ciclos; una dependencia nueva exige revisión de DIR y de las áreas afectadas.

Claude crea los assemblies de F1 y sus referencias explícitas antes de importar scripts consumidores. Networking y sus pruebas se crean **cuando Fusion esté instalado**; no dejar un `.asmdef` con referencias inexistentes ni confiar solo en un `#if` dentro del código para arreglarlo. Si se necesitan herramientas Editor, irán en un assembly hijo exclusivo de Editor con dependencia hacia runtime, nunca al revés.

**Justificación:** una frontera pequeña de contratos permite que UI, Physics y Missions colaboren por interfaces/eventos. La composición conoce las implementaciones y las inyecta. Evita que Gameplay deba importar Networking para preguntar si puede aplicar una fuerza. No se propone un contenedor DI ni un bus global estático.

## 4. Tipos, puertos y datos compartidos

Los nombres siguientes fijan semántica; no son una implementación ni obligan a crear un archivo por cada mensaje desde F1-01. Se introducen cuando su ID consumidor lo requiera. Contracts contiene tipos de valor, enums, interfaces y snapshots; los servicios y assets viven en su área.

### 4.1 Identidad, comandos y tiempo

| Tipo | Contenido y regla |
|---|---|
| `EntityId`, `PlayerId`, `CheckpointId`, `ObjectiveId` | Identificadores propios, únicos dentro de la sesión; valor inválido explícito. No usar GetInstanceID ni nombres de GameObject como identidad de red |
| `CommandId` | Generación de sesión + jugador autenticado + secuencia creciente; distingue duplicados de una nueva pulsación. Nueva sesión no hereda comandos pendientes |
| `SimulationStep` | Tick, delta y tiempo monotónico del conductor. Offline usa paso fijo; online traduce tick/tiempo de Fusion. Duraciones almacenadas como vencimientos de simulación |
| `PlayerInputFrame` | Movimiento normalizado, orientación, carrera mantenida, salto/interacción/uso como flancos y habilidad seleccionada. Sin InputAction ni PlayerRef |
| `AbilityRequest` | CommandId, AbilityKind, dirección de apuntado y EntityId sugerido opcional. No incluye fuerza, masa, duración ni resultado decidido por el cliente |
| `InteractionRequest` | CommandId y objetivo sugerido. La autoridad reconstruye alcance y línea de visión |
| `AbilityKind`, `ManipulationCapabilities` | Solo empuje y gravedad para MVP; capacidades independientes por objetivo |
| `ActionResult` | Comando, aceptado/rechazado y motivo tipado: inválido, sin objetivo, bloqueado, fuera de alcance, recarga, derribado o sesión cerrada |
| `PlayerSnapshot`, `MissionSnapshot`, `AbilitySnapshot` | Copias de lectura con revisión y vencimientos; sin referencias mutables a servicios |

NET traduce PlayerRef/NetworkId a identidades propias y vuelta, mantiene registros de spawn/despawn y rechaza entidades obsoletas. Un ID de objetivo enviado nunca concede autoridad. Offline usa el mismo registro conceptual con un jugador local; no necesita Photon ni conectividad.

### 4.2 Interfaces propuestas

Firmas orientativas, sin cuerpos de implementación:

```csharp
public interface IManipulable
{
    EntityId Id { get; }
    ManipulationCapabilities Capabilities { get; }
}

public interface INeutralizable
{
    EntityId Id { get; }
    bool IsNeutralized { get; }
    bool TryNeutralize(in EnvironmentalEvidence evidence);
}

public interface IInteractable
{
    EntityId Id { get; }
    InteractionAvailability GetAvailability(in InteractionContext context);
    InteractionResult TryInteract(in ValidatedInteraction interaction);
}

public interface IPlayerActionGateway
{
    void RequestAbility(in AbilityRequest request);
    void RequestInteraction(in InteractionRequest request);
}

public interface IPlayerMotor
{
    void Simulate(in PlayerInputFrame input, in SimulationStep step);
}

public interface IManipulationWorld
{
    TargetQueryResult Query(in TargetQuery query);
    ManipulationResult Apply(in ValidatedManipulation manipulation);
}

public interface ICheckpointRestorable
{
    EntityId Id { get; }
    void Restore(in RestoreContext context);
}
```

| Contrato/servicio | Dueño, consumidor y límite |
|---|---|
| IManipulable | Physics implementa cuerpos; AI expone la capacidad del Centinela delegando en su cuerpo. Gameplay consulta; UI recibe la selección, no modifica el cuerpo |
| INeutralizable | AI implementa. Solo la evaluación autoritativa de caída/contacto aporta EnvironmentalEvidence (causa, entidades, tick y magnitud física medida); habilidad y UI no lo llaman |
| IInteractable | Missions implementa estabilizadores/salida. Gameplay valida actor, alcance y oclusión antes de TryInteract; activación repetida es idempotente |
| IPlayerActionGateway | Offline o Networking implementa el envío/encolado. Gameplay/UI solicita; el retorno inmediato no confirma ejecución. ActionResult llega por evento |
| IPlayerMotor | Gameplay implementa motor sin leer input global ni elegir su propio reloj. Offline/Networking conduce Simulate; cámara local se presenta aparte |
| IManipulationWorld | Physics implementa consultas/aplicación; Gameplay coordina reglas. AI recibe cambios mediante el contrato del cuerpo/eventos, sin dependencia Physics → AI |
| ICheckpointRestorable | Physics recupera objetos; AI restaura patrulla/cuerpo. El coordinador autoritativo despacha RestoreContext, nunca la UI |
| `ISessionGateway` (puerto adicional) | Métodos de solicitar solo, crear, unirse y salir; implementación de sesión offline/NET y consumo UI. Respuestas por SessionStateChanged |

`ValidatedInteraction`, `ValidatedManipulation`, `InteractionContext`, `RestoreContext` y `EnvironmentalEvidence` son tipos de Contracts con datos de la autoridad y su tick/generación. El nombre «Validated» expresa una precondición interna, **no una garantía criptográfica**. No se deserializan desde el cliente como autorizaciones. Cada adaptador de ejecución verifica contexto autoritativo y registro vivo; rechaza uso desde proxies. Los métodos mutadores no se exponen como RPC genéricos.

`ValidatedManipulation` lleva objetivo resuelto, actor, punto/dirección y parámetros obtenidos del catálogo de datos local de la autoridad. Apply no vuelve a consumir recarga ni emite una segunda activación. Un único componente por entidad es dueño del Rigidbody; otros componentes no escriben directamente velocidad/Transform.

**Decisión propuesta:** IManipulable es una capacidad de lectura y no ofrece AddForce al llamador. Concentrar las escrituras en IManipulationWorld facilita comprobar autoridad y evita que un resaltador de objetivos aplique física accidentalmente. No añadir IHealth, IDamageable ni ApplyDamage.

### 4.3 ScriptableObjects y estado de sesión

| Asset / carpeta de scripts | Parámetros mínimos propuestos | Estado runtime separado |
|---|---|---|
| `PlayerMovementData` / Gameplay | Velocidades de marcha/carrera, salto, sensibilidad y límites del motor | Velocidad actual, grounded, entrada, estado activo/derribado |
| `AbilityData` / Gameplay | ID/tipo, alcance, cooldown y duración; empuje: impulso en N·s, masas permitidas y velocidad máxima; gravedad: factor 0..1. Máscaras de objetivo/oclusión | Próxima activación por jugador/habilidad; efecto activo por entidad |
| `ManipulableData` / Physics | Capacidades, límites físicos, reglas de recuperación y límites espaciales válidos | Estado original del cuerpo, versión de restauración y efecto actual |
| `SentinelData` / AI | Velocidades/rangos/ángulos de detección, contacto de derribo, umbral físico de neutralización, tiempos para recuperar navegación | Estado patrulla/persecución/manipulado/neutralizado, destino y temporizadores |
| `MissionData` / Missions | Dos ObjectiveId, requisitos de salida, demora de reaparición y política de checkpoint | Estabilizadores activados, checkpoint de cada jugador, victoria y revisiones |

Referencias de escena (puntos de patrulla, poses seguras y volúmenes de recuperación) pertenecen a componentes de escena, enlazados con IDs; no a un asset que retenga objetos de una escena descargada. Los assets se validan antes de jugar: IDs únicos, rangos no negativos, objetivos existentes y máscaras coherentes. Catálogo y balance deben coincidir entre peers; NET verifica versión de contenido al conectar. Los assets nunca guardan cooldowns ni progreso y no se escriben durante la partida.

### 4.4 Semántica física y Centinela

- Empuje: un impulso acotado por comando aceptado, considerando masa y velocidad máxima según AbilityData; sin atravesar paredes. Propuesta: ForceMode.Impulse, por tener una unidad explícita y no depender del número de callbacks. El valor de balance se ajusta en pruebas.
- Gravedad: factor por cuerpo durante duración simulada. Capturar estado original una sola vez; evitar acumulación de componentes que compensen gravedad varias veces. Restaurar al vencer, reiniciar, desactivar, despawn o terminar sesión. No sobrescribir configuración original con valores globales asumidos.
- Propuesta de simultaneidad: empujes aceptados se ordenan por tick/actor/secuencia; cada comando aplica una vez. Gravedad repetida refresca vencimiento con el mismo factor del catálogo, sin multiplicar intensidad ni acumular duraciones; recarga por jugador/habilidad. Dos estabilizadores activados simultáneamente producen un avance por objetivo.
- Centinela: estados exclusivos de control del movimiento. En navegación manda NavMeshAgent con cuerpo no dinámico; al aceptar una manipulación se suspende navegación y se habilita cuerpo dinámico **antes** del impulso/efecto. Physics notifica el cambio; AI coordina la transición, sin dos escritores sobre la pose.
- Finalizar gravedad no implica volver inmediatamente a navegación: esperar apoyo/velocidad válidos y un punto NavMesh seguro. Si cayó a la zona de neutralización, queda neutralizado; si no hay punto válido, aplicar recuperación definida por AI. Las transiciones y poses finales pertenecen a la autoridad.
- Colisión/caída se evalúa con umbrales y capas del catálogo; excluir contactos triviales de patrulla. La solicitud de una habilidad jamás fabrica evidencia de neutralización. No introducir un contador oculto de vida.

## 5. Eventos, lecturas y restauración

Canales C# tipados de ámbito sesión, con acceso diferenciado de emisor/suscriptor. Suscripción y baja simétricas; sin singletons persistentes que arrastren listeners al volver al menú. UnityEvent puede adaptar feedback en Inspector; no es el registro autoritativo de progreso.

| Evento | Emisor de dominio / dueño | Oyentes y efecto |
|---|---|---|
| `TargetSelectionChanged` | Gameplay local | UI: retícula/resaltado; orientativo, sin confirmar permiso remoto |
| `SelectedAbilityChanged` | Gameplay local | UI/audio: selección |
| `AbilityResolved` | Gameplay de autoridad tras validación/aplicación | UI/audio, NET para confirmación; comando, resultado, objetivo y tick |
| `AbilityStateChanged` | Gameplay de autoridad | UI: cooldown/vencimiento; NET replica snapshot |
| `ManipulationStateChanged` | Physics de autoridad | AI alterna control; UI muestra efecto; NET replica estado necesario |
| `SentinelNeutralized` | AI de autoridad, una vez por generación | Missions si procede; UI/audio y NET |
| `ObjectiveStateChanged` | Missions de autoridad | UI/audio, puerta/salida mediante contrato, NET |
| `PlayerDowned` | Gameplay de autoridad tras evidencia de AI/volumen | Missions solicita reaparición individual; UI/audio y NET |
| `CheckpointReached` | Missions de autoridad | Gameplay y UI; NET replica checkpoint |
| `RecoveryRequested` | Missions de autoridad | Coordinador offline/NET organiza restauración de cuerpos y patrulla |
| `PlayerRespawned` | Gameplay de autoridad tras restauración | UI/cámara/audio y NET; jugador, checkpoint y generación |
| `MissionCompleted` | Missions de autoridad | UI final, Gameplay bloquea nuevas acciones, NET replica victoria |
| `SessionStateChanged` | Composición offline o NET | UI, control de entrada y cierre de presentaciones; incluye motivo de salida |

Mensajes de dominio incluyen sesión, revisión/tick e IDs implicados; los asociados a comandos incluyen CommandId. Cambios persistentes tienen snapshot de lectura y evento de cambio, no solo un evento fugaz. La suscripción entrega estado inicial (o un snapshot único al enlazar), después del cual HUD/audio reciben cambios; **no hacen polling** por frame. El presentador puede interpolar una cuenta regresiva desde un vencimiento recibido y el reloj de presentación, sin consultar al servicio cada frame.

En red, el emisor autoritativo sigue siendo el sistema de dominio del host. Networking replica estado y publica su proyección local en el cliente; no ejecuta allí lógica de misión ni neutralización. Revisiones/generaciones evitan sonidos duplicados por reconciliación. Un snapshot inicial restaura el HUD sin reproducir todos los sonidos históricos. Los RPC son adecuados para mensajes puntuales, pero no conservan por sí solos el progreso para quien se conecta tarde: estabilizadores, victoria, derribo y efectos activos deben quedar en estado replicado. Véase [RPC y estado persistente, Photon](https://doc.photonengine.com/fusion/v2/manual/data-transfer/rpcs).

### Reaparición según D-011

1. Autoridad detecta contacto válido o vacío, cambia Active → Downed una vez y deja de aceptar acciones del jugador. No modifica estabilizadores ni derriba al compañero.
2. Missions agenda el reintento con tiempo de simulación y emite RecoveryRequested con identidad/generación. El coordinador recupera solo objetos de misión fuera de zona y restaura patrulla del Centinela; no teletransporta cajas válidas ni al compañero.
3. Restaurar un cuerpo cancela efectos, restablece configuración original y velocidades, y usa pose segura comprobada. Una restauración compartida ejecuta cada entidad una vez por lote/tick aunque ambos jugadores estén derribados. Nuevos comandos se validan después contra la versión restaurada.
4. Gameplay coloca únicamente al jugador afectado en su checkpoint, limpia entrada/velocidad pendiente y emite PlayerRespawned al quedar Active. Comandos de su vida anterior se invalidan por generación. Estabilizadores activados permanecen activados.

Propuesta para concretar lo no explicitado: checkpoint por jugador (posición inicial si aún no alcanzó ninguno), y restauración del Centinela a patrulla incluso si estaba neutralizado; la segunda interpretación debe confirmarse antes de F2-05 (§8). No equivale a borrar el avance de misión. Las restauraciones compartidas pueden afectar el encuentro del compañero: debe probarse y comunicarse visualmente.

## 6. Autoridad offline y Host Mode

### 6.1 Mismo dominio, dos conductores

| Responsabilidad | Solo offline F1/F2 | Host Mode F3 |
|---|---|---|
| Captura de entrada | Adaptador Input System local, Update | Mismo adaptador; NET transporta frames/acciones del propietario |
| Comandos | Gateway local encola, no ejecuta desde Update | Cliente solicita; gateway NET encola en host; jugador host usa el mismo camino de validación |
| Validación | AbilityService/InteractionService locales | Los mismos servicios en State Authority; identidad ligada a la conexión |
| Paso de reglas/motor | Conductor offline, paso fijo con SimulationStep | Adaptador de NetworkBehaviour, paso de simulación de Fusion |
| Física compartida | Un único conductor offline, simulación Unity | Host decide y aplica; proxies reciben resultado, sin aplicar fuerzas de habilidades |
| IA/misión/checkpoints | Autoridad local | Exclusivamente host; cliente proyecta estado |
| Presentación | Eventos/snapshots locales | Eventos/snapshots confirmados; retícula y selección pueden ser locales |

El motor y servicios de F1 no contienen `FixedUpdate` propio que aplique fuerzas ni leen `Time.deltaTime`, Input System o Fusion desde su lógica de simulación. El adaptador de entrada sí puede usar Input System; los conductores son los únicos que eligen el reloj. Offline puede conservar la simulación automática de Unity; el conductor aplica cambios antes del paso físico, sin llamar además a Physics.Simulate.

Para F3 se añaden adaptadores, prefabs y serialización; se sustituye la composición y la fuente de SimulationStep. Esto evita reescribir las reglas de F1, aunque **no promete integración sin cambios**: habrá que configurar cuerpos, colisiones, motor, orden de ejecución y réplica. No aplicar fuerzas desde Update, Render ni callbacks de UI. Nunca activar a la vez el conductor offline y el de Fusion sobre una misma entidad.

### 6.2 Recepción y validación de una habilidad

1. Cliente captura pulsación una vez y genera CommandId. Puede mostrar apuntado/animación de intención, pero no mueve cuerpos ni confirma cooldown/objetivos.
2. NET liga la solicitud al jugador con Input Authority; no acepta PlayerId arbitrario del payload. Propuesta MVP: entrada continua para locomoción y RPC fiable de solicitud para habilidad/interacción, con filtro InputAuthority → StateAuthority en el objeto del jugador y verificación del remitente. Encolar para el tick, sin aplicar dentro del callback RPC.
3. Host verifica sesión/generación, secuencia no procesada, frecuencia, jugador activo, habilidad/cooldown, valores finitos y dirección válida. Reconstruye origen desde pose autoritativa, limita dirección y hace raycast de alcance/oclusión sobre su escena física. El objetivo enviado solo es una sugerencia. Una pared bloquea aunque la capa de la pared no sea manipulable.
4. Resuelve capacidad, masa y estado del cuerpo; prepara transición del Centinela si corresponde. Solo después acepta, aplica una vez, consume cooldown y publica resultado. Rechazos no consumen cooldown. Registrar rechazo también evita que un duplicado tardío se convierta en una acción nueva.
5. Reintentos del transporte conservan CommandId; duplicados devuelven resultado conocido sin repetir impulso. Dedupe por jugador y sesión, con ventana acotada y rechazo de secuencias anteriores; se limpia al terminar sesión. Dos solicitudes válidas de distintos jugadores no se confunden.
6. Host replica pose/velocidades, efecto/vencimiento, cooldown, estados de IA/jugador y misión. Cliente recibe confirmación; no vuelve a aplicar la acción al observarla. Tras despawn/restauración se rechazan referencias y generaciones obsoletas.

El orden entre orientación de entrada y petición debe definirse en F3-04/F3-05: validar el apuntado del comando frente al estado autoritativo disponible y probar latencia. No se ofrece compensación histórica de impactos sobre rigidbodies en el MVP. Registrar resultados rechazados por desfase para ajustar UX sin confiar en un origen de raycast arbitrario del cliente.

### 6.3 Física de Fusion y papel del Addon 2.1

Fusion 2.1 ofrece Forecast, Forecast desactivado y Physics Addon, con distintos costes y comportamiento de proxies. Con Forecast desactivado, estos son cinemáticos por defecto y las interacciones se resuelven en la autoridad. [Comparación oficial de física de Fusion](https://doc.photonengine.com/fusion/v2/manual/physics/physics-overview).

**Propuesta inicial:** probar sincronización autoritativa con Forecast desactivado para los pocos cuerpos compartidos. Es compatible con solicitudes al host y limita simulaciones, pero puede sentirse retrasada al empujar cajas o caminar sobre ellas. No declararla suficiente sin probar interacción de avatar/caja y Centinela a latencia real. Forecast es otra alternativa del SDK a evaluar si mejora ese contacto; no concede autoridad de gameplay al cliente.

El **Physics Addon 2.1** es para Fusion 2.1.x y Client Host/servidor dedicado. `NetworkRigidbody` replica estado del cuerpo; `RunnerSimulatePhysics` toma el control de los pasos físicos, y la lógica debe integrarse con `FixedUpdateNetwork`. Su predicción y resimulación pueden elevar el coste de CPU en clientes. [Documentación oficial del Addon 2.1](https://doc.photonengine.com/fusion/v2/addons/physics-addon-2.1).

Evaluarlo en F3-01/F3-05, sin importarlo por defecto. Si se adopta, NET configura un solo propietario de la simulación de cada escena física y elimina la ejecución offline concurrente. No combinar física automática, llamadas manuales adicionales y callbacks del addon para el mismo paso. Mantener inicialmente el paso offline de 0,02 s; NET documentará tick rate y delta online, sin asumir que son iguales.

**Límite de la propuesta:** el addon no sustituye autenticación, validación ni deduplicación. Las habilidades compartidas siguen aplicándose en el host. Activar resimulación predictiva completa de esos cuerpos exigiría diseñar estado reproducible de efectos/recargas y reglas de replay; deduplicar todo por CommandId puede impedir una resimulación legítima. Esa variante necesita revisión propia y pruebas antes de adoptarse. No habilitarla parcialmente sobre código de F1 pensado para autoridad única. El movimiento local del avatar puede requerir predicción en F3-04; sus efectos visuales/callbacks tampoco pueden confirmar progreso compartido.

### 6.4 Sesión, pérdida de foco y desconexión

- Composición de sesión: solo una raíz activa, Offline o Networking. Al iniciar/cerrar, limpiar colas, listeners, registros de entidades y efectos; el modo solo debe arrancar sin servicios Photon. Las transiciones del menú no dejan runners vivos.
- Host con State Authority sobre jugadores, cuerpos compartidos, Centinela y misión; cada jugador solo tiene Input Authority sobre su avatar. El cliente no se adjudica estado al manipular una caja.
- Salida de cliente: NET retira avatar/entrada pendiente, actualiza compañero y conserva misión/host activo. Desconexión del host o pérdida de sesión en cliente: bloquear envíos, cerrar runner, limpiar proyecciones y volver al menú con motivo visible. Sin migración. Manejar también fallo al crear/unirse y salas llenas.
- `runInBackground: 0` es un riesgo documentado en ENTORNO: Claude debe habilitar ejecución en segundo plano y probar pérdida de foco en build de host/cliente antes de certificar F3-07. No cambiarlo desde esta propuesta ni afirmar que ya se corrigió.
- F3-01 debe comprobar compatibilidad real de SDK/addon y Unity, nombres de assemblies, weaving, colisiones y ruta ignorada del App ID antes de introducir configuración local. No se requiere instalar Unity Multiplayer Services ni Netcode for GameObjects.

## 7. Convenciones y pruebas

### Nombres y comentarios

- Tipos/archivos en inglés y PascalCase; interfaz con I; un MonoBehaviour por responsabilidad y archivo de igual nombre. Métodos/propiedades/eventos públicos en PascalCase, parámetros/locales en camelCase, campos privados serializados `_camelCase`. Namespaces explícitos; evitar tipos globales y clases genéricas llamadas Manager para sistemas distintos.
- Nombres de dominio: Push/Gravity, Manipulable, Sentinel, Downed/Respawned, Checkpoint y Objective. No llamar Death/Damage a derribo/neutralización ni introducir salud.
- Campos privados con SerializeField y referencias validadas al configurar; dependencias obligatorias explícitas e inyectadas/enlazadas en composición. No buscar singletons, nombres de escena o componentes cada frame para comunicar áreas.
- Comentarios en español al nivel del código existente: explicar autoridad, unidades, restauración y motivos de límites; XML en contratos públicos con precondiciones y efectos. No narrar instrucciones obvias ni dejar promesas de pruebas realizadas.
- Eventos llevan datos, no referencias a objetos destruidos; snapshots inmutables para consumidores. Errores de configuración se detectan al arrancar; rechazo normal de una habilidad es ActionResult, no una excepción por pulsación.
- Cambiar un contrato requiere revisar sus productores, consumidores y pruebas. Commit Conventional Commits en español con ID, sin firmas/coautores/menciones de IA. Claude versiona scripts junto con `.meta` después de importación y antes de enlazarlos.

### Plan mínimo de verificación futura

No se ejecutan estas pruebas en F0-06; son criterios para las tareas correspondientes. EditMode verifica reglas puras con reloj/mundo falsos; PlayMode observa integración real. No exigir determinismo bit a bit de PhysX entre máquinas ni igualar una prueba de un solo proceso a una prueba de red.

| Tipo / IDs | Casos que deben aportar evidencia |
|---|---|
| EditMode F1-02..F1-05 | Capas/capacidades, alcance y pared; cooldown con reloj controlado; comandos duplicados/rechazados; mismo orden de reglas en conductor local y gateway remoto falso |
| PlayMode F1-01..F1-07 | Caminar/correr/saltar/mirar; empuje en tres cuerpos y límites de masa/velocidad; gravedad restaura estado inicial, también al desactivar/reiniciar; capturas de entrada no repiten salto/uso por tick |
| PlayMode F2-01..F2-03 | Centinela patrulla/persigue, acepta ambas habilidades, no tiene dos escritores de pose, se neutraliza por choque/caída y no por solicitud; dos soluciones observadas |
| EditMode/PlayMode F2-04..F2-07 | Dos activaciones simultáneas idempotentes; salida bloqueada hasta objetivos; derribo individual sin vida, conserva estabilizadores, recupera objeto perdido y patrulla, no mueve al compañero; doble derribo sin restauración duplicada |
| Red real F3-03..F3-07 | Dos instancias con IDs de comandos/ticks y contadores de aplicación del host: un impulso por solicitud aceptada, gravedad simultánea, oclusión revalidada, replicación de IA/victoria/checkpoint; entrada tardía recibe snapshot; medir latencia y observar UX |
| Red/robustez F3-07 | Pérdida de foco, desconexión cliente/host según D-014, comandos obsoletos tras reaparecer, volver al menú y crear nueva sesión sin listeners/runners residuales; memoria/CPU si hay addon |
| Build F4-01..F4-07 | Flujo completo offline sin conectividad y 2P, menú/HUD/audio, ausencia de referencias faltantes/errores bloqueantes, FPS medidos y guía de ejecución |

Cada acta identifica ID, base/HEAD, versiones/configuración, fecha, pasos, resultado observado y log/captura. QA distingue resultado esperado de observado; Claude/QA ejecuta Editor/build. Codex puede proponer tests y revisar fuentes en IDs delegados, pero no certifica jugabilidad sin prueba observada.

## 8. Riesgos, alternativas y preguntas abiertas

No se reabren D-011 a D-014. Estas preguntas concretan sus bordes y las elecciones aún no probadas; Claude presenta las opciones al usuario cuando corresponda.

| Tema | Riesgo / alternativa crítica | Propuesta y punto de decisión |
|---|---|---|
| Restauración del Centinela neutralizado | D-011 exige restaurar patrulla, pero no explicita si revive un Centinela ya neutralizado; hacerlo puede sorprender al compañero | Interpretación propuesta: restaurar a patrulla al reintentar. **Usuario confirma antes de F2-05**; mantener estabilizadores en ambos casos |
| Checkpoint individual o compartido | Reaparición separada no fija quién actualiza el último checkpoint | Proponer registro por jugador y poses seguras alternativas para no solapar cuerpos; **usuario confirma antes de F2-05** |
| Salida en coop | Activar dos estabilizadores no define si ambos deben estar en la salida; esperar a un desconectado causaría bloqueo | Proponer victoria común cuando un jugador activo llega a salida con ambos activos; **usuario confirma antes de F2-04/F2-05** |
| Recuperación durante acción del compañero | Restaurar patrulla puede interrumpir una maniobra válida en coop | Conservar cuerpos dentro de zona, agrupar restauraciones del tick y señalizar recuperación; probar en F2-07/F3-07. No convertirlo en reinicio global |
| Gravedad concurrente | Suma/multiplicación de factores puede disparar física y complicar restauración | Proponer refresco sin acumulación (§4.4); usuario puede preferir otra combinación tras pruebas, sin cambiar interfaz |
| Motor FPS de F1 | Un controlador acoplado a Update/FixedUpdate exige reescritura al añadir Fusion | Separar motor, captura y conductor desde F1-01. GMP/NET eligen controlador concreto en F3-04 tras prueba; no prometer que cualquier CharacterController se predice automáticamente |
| Addon frente a SDK integrado | Instalar addon como requisito anticipa CPU y complejidad; física solo host puede sentirse retrasada | Comparar MVP autoritativo, Forecast y addon en F3-05; documentar coste/latencia reales. No tomar compatibilidad documental como prueba de funcionamiento |
| Retrasar toda validación de red a F3 | F1/F2 pueden consolidar supuestos incompatibles con Host Mode | Mantener hitos/dependencias, pero revisar contrato de cada F1 con NET y hacer una prueba mínima de cuerpos al disponer de F3-01; Claude planifica esa comprobación sin ampliar alcance |
| Frontera de assemblies excesiva | Muchos assemblies antes de tener scripts añaden configuración; uno solo oculta ciclos | Usar los seis de área más Contracts y composición; crear tests/integración según se necesiten. Evitar nuevos assemblies por cada habilidad |
| Responsabilidad de Missions | IDs DES/GMP pueden provocar modificaciones simultáneas en carpeta AIA | Aplicar división de §2 y delegaciones por archivo; Claude confirma dueño antes de iniciar F2-04/F2-05 |

## 9. Entrega y siguiente revisión

Esta propuesta cubre F1-01 a F4-07 y mantiene fuera F5. La inspección documental de la base no encontró scripts propios de gameplay: son contratos propuestos, no una descripción de una arquitectura existente.

Claude debe revisar el documento, resolver las preguntas de diseño con el usuario cuando bloqueen su tarea y registrar la revisión/estado real de F0-06 en los registros exclusivos. Para implementarlo después: crear `.asmdef` y subcarpetas aprobados, importar scripts con GUID estables, crear assets de datos, configurar capas/Input Actions/NavMesh y conectar escenas/prefabs/eventos. Nada de ello se ha realizado en esta entrega. Estado máximo: **En revisión — No verificado en Unity**.

## 10. Revisión de Claude (2026-11-01)

**Veredicto:** se acepta como contrato base del MVP con los ajustes siguientes. Prevalecen sobre las secciones anteriores cuando haya diferencia.

### 10.1 Se acepta sin cambios
- Separación motor / captura de entrada / conductor (§4.2, §6.1): es lo que evita reescribir F1 en F3.
- `IManipulable` solo de lectura y escrituras concentradas en `IManipulationWorld` (§4.2): un único escritor por `Rigidbody`.
- `INeutralizable` alimentado solo por evidencia física autoritativa; sin vida ni daño (§4.4). Cumple el pilar del GDD.
- Centinela con alternancia NavMesh ↔ cuerpo dinámico gestionada por AI (§4.4).
- Gravedad sin acumulación: refrescar vencimiento con el mismo factor (§4.4, §8).
- División de autoría de Missions (§2, desajuste F2-04/F2-05) y convenciones (§7).

### 10.2 Ajustes de Claude
| # | Ajuste | Motivo |
|---|---|---|
| C-1 | **Implementación por fases.** En F1–F2 se crean solo los tipos que su tarea consume (`PlayerInputFrame`, `SimulationStep`, `AbilityRequest`, `ActionResult`, `EntityId`, interfaces de §4.2, datos de §4.3). Desde F1, `CommandId` conserva su **identidad compuesta** (jugador + secuencia creciente) y la protección local mínima: rechazar secuencias repetidas o anteriores e invalidar comandos pendientes al derribar/reaparecer, con sus pruebas EditMode de §7. Solo la maquinaria exclusiva de red (generación de sesión, ventana acotada de deduplicación entre peers, verificación de versión de contenido, registro `PlayerRef`↔`PlayerId`) se implementa en F3. Conservar la semántica, no solo las firmas, es lo que evita reescribir colas y validación (observación de Codex). | Proyecto académico de dos personas: evitar pagar por adelantado complejidad que solo se valida con dos clientes. Los campos ya existen en los contratos, así que F3 no rompe firmas. |
| C-2 | **Assemblies incrementales.** F1-01 crea `Fracture.Contracts`, `Fracture.Gameplay`, `Fracture.Physics`, `Fracture.Offline` y `Fracture.Tests.EditMode`/`PlayMode`. `Fracture.AI`, `Fracture.Missions` y `Fracture.UI` se crean con su primera tarea (F2-01, F2-04, F1-06). `Fracture.Networking` y sus pruebas, en F3-01 (como ya indica §3). **Las referencias de §3 son el máximo permitido, no la configuración inicial:** cada `.asmdef` (en especial `Offline` y `Tests`) solo referencia assemblies que ya existen, y se añaden cuando se crea cada uno. | Coherente con §8 («frontera de assemblies excesiva»); ningún `.asmdef` vacío ni referencias a assemblies inexistentes. |
| C-3 | **Envío de habilidades en red: decisión en F3-04/F3-05, no ahora.** Se mantiene la propuesta de RPC fiable (la documentación de Photon recomienda RPC para acciones puntuales porque el input viaja sin garantía de entrega), pero se comparará con botones en el input por tick antes de fijarla. `PlayerInputFrame` admite ambas formas sin cambiar contratos, aunque sus flancos no garantizan por sí solos conservar cada pulsación. | La comparación mide latencia, **pérdida y duplicación de acciones**, correspondencia con `CommandId` y orden respecto al apuntado; se elige con datos, no por documentación. |
| C-4 | **Restauración del Centinela neutralizado: se discrepa de §5/§8** (ver P-006). Codex revisó la objeción y **cambió su recomendación**: ambos proponen conservarlo neutralizado. | La intención está escrita en `REVISION_ALCANCE.md` §5 (P-001): «el Centinela vuelve a su patrulla si estaba persiguiendo al derribado». Requiere aprobación del usuario. |

### 10.3 Preguntas para el usuario (análisis conjunto, D-015 modo 4)
Registradas en `DECISIONES.md` como P-006 a P-008. Bloquean F2-04/F2-05, no F1.

| ID | Pregunta | Postura de Codex | Postura de Claude |
|---|---|---|---|
| P-006 | Al reaparecer un jugador derribado, ¿un Centinela **ya neutralizado** vuelve a patrullar? | Inicialmente sí (restaurar siempre, más simple). **Tras revisar la objeción de Claude: no**; tratar la neutralización como estado terminal hasta reiniciar la misión evita deshacer el logro del compañero. | **No.** La intención de P-001/D-011 era devolver a patrulla a un Centinela que *perseguía* al derribado. Neutralizarlo es progreso del jugador, igual que un estabilizador activado; revivirlo castiga el éxito y, en coop, deshace el logro del compañero. |
| P-007 | ¿Checkpoint por jugador o compartido? | Por jugador (posición inicial si aún no alcanzó ninguno), con poses seguras alternativas para no superponer cuerpos. | **De acuerdo** con Codex. |
| P-008 | ¿Cuándo hay victoria en coop? | Cuando **un** jugador activo llega a la salida con ambos estabilizadores activos; no se espera al compañero. | **De acuerdo:** evita bloqueos si el compañero está derribado o se desconecta (D-014). |
