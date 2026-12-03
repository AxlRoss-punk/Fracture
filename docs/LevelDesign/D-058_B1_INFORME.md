**D-058 · B1 — Implementación y montaje pendiente**

Base: `089e6fc04ecc4f9d66423e4f06ace47e4fb8edf6`. Rama: `codex/D058-B1`.
Estado: **En revisión — No verificado en Unity**.

Se leyeron AGENTS.md, §1, §2 y §4 de la especificación desde la carpeta principal (el documento no estaba en este worktree), y el informe `QA_Salida/Codex/D-058/B0b.md`. No se abrió el Editor ni se modificaron escenas, prefabs, assets, paquetes, registros o archivos de guardado de B4.

**Comportamiento y decisiones**

- B1 se activa exclusivamente con el perfil D058 y `CampaignSystems.BossPermissions`. `Systems=None` conserva B0; Legacy mantiene sus permisos por piezas, sus controles 1–5 y sus rutas QA. `0` selecciona `BaseShot`, añadido al final del enum sin cambiar valores existentes. Empuje, Gravedad, selección, Magnetismo, Viento y extensiones consultan `Features.Permissions`; las piezas no conceden ni revocan estos permisos.
- El disparo inicial es hitscan, gratuito y sin daño. Sus datos son 12 m, 0,4 s, 3 N·s, 15 kg y 1,5 m/s. El primer sólido ocluye. Un actor recibe exclusivamente `IStunnable`; el impulso pequeño solo alcanza cuerpos manipulables dinámicos sin `IManipulationHost`. NEXUS no implementa `IStunnable`. La bala es una traza de presentación, sin proyectil físico.
- Cada actor copia su resistencia: Centinela 1,5 s + 2 s de inmunidad posterior; Guardián 0,75 s + 3 s. Disparar durante cualquiera de esos periodos no prolonga los vencimientos. El parámetro de duración del contrato B0 no puede sobreescribir el perfil del actor. El host replica ambos vencimientos por tick. Al vencer, un actor que navegaba reanuda Search en su posición; adhesión, velocidades y gravedad de un actor manipulado conservan sus escritores. La neutralización prevalece.
- `BossUnlockRules` acepta exclusivamente evidencia ambiental de la identidad y el nivel configurados. Un impacto requiere identidad del cuerpo que impactó; una caída procede del evento confirmado del controlador. No hay recompensa por desaparición, desactivación o disparo inicial. La máscara evita duplicados y representa permisos comunes a todo el equipo, incluidos jugadores que entran después.
- El host publica máscara de jefes, permisos, origen, revisión y época de la foto de progresión. Los clientes verifican la correspondencia máscara/permisos. La foto inicial y los cambios de época son silenciosos en el HUD; una concesión viva genera un solo aviso. No se depende de RPC históricos.
- La memoria de sesión conserva lo realmente obtenido entre niveles; entrar directamente en N2/N3 no regala permisos. R completo vuelve a la foto de entrada del nivel. D058 arbitra R antes de conceder progreso del mundo hostil; se preserva el orden anterior en Legacy.
- E instantánea requiere soltar y volver a pulsar, también después de una solicitud obsoleta. Dos operadores no pueden liberar y rearmar con la misma pulsación mantenida al recibir una generación nueva. La interacción mantenida de estabilizadores conserva su comportamiento.
- La trampa solamente alterna peso cinemático armado / cuerpo dinámico con gravedad. Rearmar exige pose libre y restaura gravedad, rotación y velocidades. Nunca llama a `Neutralize`. En Fusion enlaza el peso vivo por su `CatalogId`; la plantilla Offline nunca simula la caja de red.

**Archivos**

Todos los nombres de las dos tablas siguientes llevan extensión `.cs` y parten de `Assets/01_Scripts/`.

| Área | Modificados (20) |
|---|---|
| AI | SentinelController, SentinelData |
| Composition | OfflineHudComposition, OfflineSimulationDriver |
| Contracts | AbilityKind, IInteractable |
| Gameplay | AbilitySelection, InteractionService, PlayerInputReader |
| Networking/Fusion | FusionCampaignAdapter, NetAbilities, NetHud, NetMissionState, NetSentinel, NetWorldLayout, PlayerSyncCallbacks |
| UI | HudPresenter, InteractionPromptView, MagnetismHudView, WindHudView |

| Área | Nuevos de producción (22) |
|---|---|
| AI | SentinelStunRules |
| Composition | OfflineProgressionAdapter |
| Contracts | BaseShotContracts, BossProgressionSnapshot |
| Gameplay | BaseShotData, BaseShotSceneConfig, BaseShotService |
| Missions | BossPermissionGate, BossProgressionCarry, BossProgressionReplica, BossUnlockData, BossUnlockRules, BossUnlockSceneConfig |
| Networking/Fusion | NetProgressionAdapter |
| Physics | BaseShotWorld, EnvironmentalTrap, EnvironmentalTrapRules, EnvironmentalTrapSceneConfig |
| UI | BaseShotFeedbackView, BossProgressionPresentation, BossProgressionView, SentinelStunView |

Nuevos en `Assets/Tests/EditMode/`: `BaseShotNetworkInputTests.cs`, `BaseShotServiceTests.cs`, `BossUnlockRulesTests.cs`, `D058StunCompositionTests.cs`, `EnvironmentalTrapCompositionTests.cs`, `EnvironmentalTrapInteractionTests.cs`, `EnvironmentalTrapRulesTests.cs` y `SentinelStunRulesTests.cs`. Este informe es el único Markdown nuevo. Los artefactos de verificación viven en `Temp/D058-B1-check/` y no forman parte del código de entrega.

**Montaje exacto para Claude**

1. Importar los **30 scripts nuevos**, generar y versionar sus `.meta`. Para conservar las escenas y pruebas QA anteriores, montar B1 en copias `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`, `N2_CampoMagnetico_D058.unity` y `N3_AccesoNucleo_D058.unity`, con un catálogo `CampaignData` D058 que apunte a esas tres variantes. Mantener los catálogos y referencias legacy. No hace falta otro cargador de escenas.
2. Crear/configurar estos SO:

| SO | Valores / referencias |
|---|---|
| CampaignFeatureData_D058_B1 | Ruleset D058, contenido `D058.1`, Systems `BossPermissions` (1), capacidades 9/3/1/2/8. Mantener las firmas reales de `parts` y `recipes`; actualizar `shared-rules` por los nuevos datos de disparo, resistencia y jefes. No activar todavía Energy/Equipment/ManualSaves por este bloque. |
| BaseShotData_D058 | `_range=12`, `_interval=0.4`, `_impulse=3`, `_maxMass=15`, `_maxSpeed=1.5`. El coste cero está fijado por el contrato del disparo inicial. |
| BossUnlockData_D058 | Las tres filas de la tabla inferior. El nivel desambigua identidades que se reutilizan entre escenas. |
| SentinelData_D058 | Copiar el perfil que ya corresponde al actor; preservar percepción, masas y umbrales. `_stunSeconds=1.5`, `_stunImmunitySeconds=2`. |
| SentinelData_Guardian_D058 | Copiar el Guardián vigente, incluida su masa de 80 kg y umbral de 40 N·s; `_activationPolicy=AtStart`, `_guardianStunSeconds=0.75`, `_guardianStunImmunitySeconds=3`. No cambiar el SO legacy, cuyo comportamiento sigue siendo AfterReceptor. |

| Nivel | Actor existente / EntityId | Bit | Grants |
|---|---|---:|---|
| N1 | Centinela_Z1 / 1002 | 1 | Push + Gravity (3) |
| N2 | Guardian / 1002 | 2 | Magnetism (4) |
| N3 | Centinela_Z1 / 1002 | 4 | Wind (8) |

3. En cada variante, fuera de las raíces Offline/Fusion, añadir **un** `CampaignFeatureSceneConfig` con ese perfil, **un** `BossUnlockSceneConfig` con el catálogo y el nivel correcto, y **un** `BaseShotSceneConfig` con `BaseShotData_D058` y un `BaseShotWorld` común activo. La máscara de este último debe incluir mundo, cuerpos y actores; excluir Jugador, triggers y cadáveres neutralizados. Conservar el diagnóstico de B0. Añadir `OfflineProgressionAdapter` al mismo objeto que `OfflineSimulationDriver`. `NetProgressionAdapter` es una clase conducida por `NetMissionState`: **no** se añade como componente ni necesita un prefab propio. El arranque B1 rechaza un jefe ausente o un Guardián que no use AtStart.
4. N1: conservar `Centinela_Z1` 1002 y la barrera `Barrera_SalaB`, con su `SentinelGate` y su puerta estática. Conservar `Caja_05`, que tapa B, y las dos rutas elevadas hacia A. Reutilizar **Caja_03** (CatalogId 3) para el peso A; crear **Caja_06** para el peso B y añadirla al final de `_bodyTemplates` (CatalogId 7). En `_initialBodies` Offline conservar las nueve entradas actuales, incluidos los tres actores, y añadir la nueva caja al final; no insertar delante de actores ni desplazar sus identidades de registro.
5. N1: crear `EnvironmentalTrapSceneConfig` común con `_traps=[Trampa_A,Trampa_B]`, en ese orden. Dos `EnvironmentalTrap` activos con ID 58001/58002 y sendos pulsadores sólidos. Asignar `_weightTemplate` a Caja_03/Caja_06, `_armedPose` a sus poses y `_clearance` a sendos BoxCollider **trigger**, activos y de tamaño `(1.1,1.1,1.1)`, centrados en la pose armada. La máscara `_occupants` incluye todo sólido y los jugadores. El script excluye el propio peso de la prueba de ocupación; no excluir jugadores por capa.

Posiciones iniciales de montaje en coordenadas mundiales (rotación identidad; hay que comprobarlas sobre el NavMesh y los colliders reales):

| Elemento | Posición | Collider / configuración |
|---|---|---|
| Caja_03 / Pose_Peso_A | (-2, 3.5, 13.6) | 10 kg, escala 1, BoxCollider sólido de 1 m, ManipulableBody con datos válidos, gravedad activa, damping lineal 0. |
| Caja_06 / Pose_Peso_B | (2, 3.5, 15) | Igual al peso A. |
| Pulsador / Trampa_A | (-1.4, 3, 12.95) | BoxCollider sólido `(0.25,0.25,0.15)`, capa incluida por ambos RaycastInteractionWorld. El primer sólido debe resolver a EnvironmentalTrap. |
| Pulsador / Trampa_B | (2.6, 3, 16.25) | Igual al pulsador A. |
| Plataforma_A | (-2, 1, 12.5) | BoxCollider estático `(1.6,2,0.8)`; superficie a y=2. |
| Plataforma_B | (2, 1, 16.7) | Igual a plataforma A. |

Añadir ocho peldaños estáticos de 0,25 m de subida y 0,30 m de huella hacia cada plataforma. Para A, centros de peldaño en x=`0.55−0.30*i`, z=12.5; para B, x=`4.95−0.30*i`, z=16.7, con `i=0..7`; altura superior `0.25*(i+1)`, ancho transversal 0,8 m. Los bloques apoyan en el suelo. Marcar plataformas/peldaños como **no transitables en el NavMesh del Centinela**, conservando sus colliders para el jugador. Comprobar que la cápsula puede subir, que desde arriba hay visión al corredor y alcance E al botón, y que ningún apoyo o pasamanos invade la columna de caída. Mantener los cuatro puntos actuales de Patrulla_Centinela_Z1: (-5,0,13.6), (5,0,13.6), (5,0,15), (-5,0,15). No hace falta teletransportar al jefe bajo el peso.

La altura inicial **3,5 m** corrige una limitación geométrica de los 2,5 m aproximados de la especificación: el collider vigente mide 1,9 m y una caja de 1 m contactaría demasiado pronto. Para 10 kg y 40 N·s hacen falta 4 m/s normales, equivalentes a al menos 0,82 m de caída libre. Con centro a 3,5 m hay margen nominal por encima de cabeza + semialtura de caja. No se ha medido la velocidad real: conservar el umbral y elevar la pose si el impacto observado no lo alcanza. Usar CCD en los pesos; si el prefab común no lo permite, crear una variante D058 del prefab de caja de red y asignarla al gateway D058. No cambiar el prefab legacy.

6. N2: mover **Guardian 1002** a Z1, inicialmente `(6,0,14)`, con patrulla `(6,0,13)` / `(9,0,16)` sobre suelo navegable. Preservar su identidad, perfil pesado y pertenencia a los catálogos Offline/Fusion; asignar `SentinelData_Guardian_D058`. No confundirlo con el Centinela_Z1 1003 existente. Añadir `BossPermissionGate` común con `_source` al config de jefes, `_permission=Magnetism` y `_barrier` a un hijo estático que cierre el acceso a N2-R1. Propuesta inicial: centro `(-4.5,2,18)`, BoxCollider sólido `(13,4,0.2)` y obstáculo de navegación con carving. La barrera debe cubrir toda abertura hasta las paredes; el script vive fuera del hijo que desactiva. El receptor magnético y su puerta posterior conservan su función.
7. N3: conservar **Centinela_Z1 1002** en `(-11,0,9.8)` y su acceso con las físicas heredadas. Asignar el perfil de resistencia D058. Montar `BossPermissionGate` con permiso Wind antes de C3, con la misma sección inicial de cierre en Z1/Z2 indicada para N2 y sin sustituir la puerta del receptor. Mantener referencias de S2 y NEXUS: S2 sigue activando exclusivamente NEXUS; NEXUS conserva sus dos fases y no concede Viento.
8. HUD D058: montar `BossProgressionView` fuera de ambas composiciones; `_source` apunta a `BossUnlockSceneConfig`, y se conectan los HudPresenter/MagnetismHudView/WindHudView de la composición visible y un TMP_Text de avisos. Si hay dos HUD separados, usar una vista por HUD activo con la misma fuente. Sus ranuras muestran `BLOQUEADO — neutraliza al jefe`. No usar las recogidas para anunciar concesiones de físicas. La ayuda de la trampa reutiliza el prompt de interacción y muestra `E — Liberar/Rearmar peso`.
9. Para la bala y la confirmación de aturdimiento: añadir `BaseShotFeedbackView` con LineRenderer visual de dos puntos, sin collider/Rigidbody, y TMP_Text para `ATURDIDO`. En Offline, `_source=OfflineProgressionAdapter`; en Fusion, asignar la vista al nuevo campo `_baseShotFeedback` de NetHud, que la enlaza con el avatar local. Añadir `SentinelStunView` a las variantes de actor D058, `_source=SentinelController`, `_indicator` a un rótulo/icono hijo inicialmente inactivo, sin collider. Las vistas se alimentan por eventos, incluido el vencimiento del aturdimiento.
10. Reimportar/weavear Avatar_Red, los prefabs con NetSentinel y Mision_Estado_Red y sus variantes: han cambiado propiedades Networked. Incrementar `NetworkContentVersion`, añadir las variantes D058 al catálogo/build y reconstruir ambos Players con idénticos datos. La firma declarada de `shared-rules` debe corresponder a los SO realmente montados.

**Conexión con B4 y límites**

No se tocaron `Contracts/Save*`, `Gameplay/Save*` ni los DTO de guardado de B0. B4 puede leer `BossUnlockSceneConfig.Progression` (máscara incluida) y aplicar `OfflineProgressionAdapter.RestoreProgression(byte)` o `NetMissionState.Progression.RestoreProgression(byte)`. Primero debe invalidar a una época nueva y cerrar admisión mediante los puertos B0. Offline requiere aplicar poses y estado de actores antes de llamar al adaptador; Fusion vuelve a enlazar los actores/pesos al reabrir. Después se reabre con el protocolo B0. No aplicar una máscara en la misma época ni inferirla del número de nivel.

Las escenas D058 directas comienzan sin permisos: N2/N3 aislados deben prepararse mediante una transición real de campaña o una restauración autoritativa de B4. No se añade un atajo de QA que conceda físicas. Las pruebas actuales del laboratorio/campaña legacy conservan sus escenas, catálogos y comandos.

Las firmas de datos siguen siendo declaradas, como en B0. La replicación conectada, la velocidad normal de impacto, la protección/alcance de las plataformas, el bloqueo efectivo de accesos y la legibilidad del HUD necesitan observación en Unity/build. Las coordenadas anteriores son un montaje inicial concreto; no constituyen evidencia de un recorrido jugado.

**Verificación**

- Compilación C# externa contra las referencias instaladas de Unity/Fusion: 13 ensamblados (producción, QA, EditMode, Networking y PlayMode), cero errores y las 117 advertencias obsoletas preexistentes, sin abrir Unity ni ejecutar el weaver. Evidencias en `Temp/D058-B1-check/compilacion.log` y `tests-extra-compilacion.log`.
- Ejecución externa de reglas y protocolos puros con NUnit: **311 casos, 0 fallos**; incluye 33 casos B1 y 278 de regresión. Evidencia: `Temp/D058-B1-check/pruebas-puras.log`. No equivale a una ejecución EditMode dentro de Unity.
- Seis casos nuevos de adaptadores reales, en D058StunCompositionTests y EnvironmentalTrapCompositionTests, compilados para que Claude los ejecute en EditMode. Comprueban prioridad física/adhesión/neutralización, Search al vencer, activación AtStart y rearmado con gravedad y velocidades restituidas. La evidencia de impacto inyectada en uno de ellos es sintética.
- Pendiente de Claude: EditMode completo en Editor; humo legacy y rutas QA vigentes; N1 sin partes/permisos/energía, trampa fallada y rearmado, dos operadores simultáneos, los tres jefes en Offline/host operador/cliente operador, R completo, y entrada tardía antes/después de la concesión. Medir al menos 4 m/s normales al impactar el Centinela con cada peso de 10 kg.

El listado completo de entrega contiene 50 archivos C# y este informe. La integración y la certificación observada corresponden a Claude/QA.

No se pudo preparar el commit: Git rechazó crear `D:/RV/Fracture/.git/worktrees/codex/index.lock` por permisos. Los 51 archivos permanecen en el worktree, sin commit; las tablas anteriores son el listado de entrega. `git diff --check` pasó, y también se revisó el espacio final de los scripts nuevos.
