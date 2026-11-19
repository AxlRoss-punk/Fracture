# P-023 / P-020 — Postura independiente de Codex

2026-11-19 · Base examinada: `915cf80d301366784b59b9bc14948cf2559955c2`, rama `codex/F5-P023-P020-diseno`.
**En revisión — No verificado en Unity.** Propuesta de diseño para F5-08.a y la dependencia P-020 de F5-04/F5-05; no autoriza implementación ni declara aprobadas reglas nuevas. Solo se crea este documento; sin código, cambios de registros ni commit. No se consultaron archivos de posturas de Claude sobre P-023/P-020.

**Postura:** implementar la transición y el guardado mínimo ahora, conservar R como reinicio durante el aviso y guardar el avance localmente en ambos equipos. Para P-020, hacer una colección acotada de hitos por ID, con compatibilidad de los dos estabilizadores existentes; aplazar un sistema de misiones con árboles, condiciones configurables o editor propio.

**Marco leído:** AGENTS; GDD v1.0; MVP, CHECKLIST_MVP, PROGRESO y RESPONSABLES; DECISIONES D-027, D-028/029, D-035/036, D-039.5, D-041/042; F5-N1_DISENO §9; CAMPANA_F5; CHECKLIST_F5, F5-08.a/F5-04; lote aprobado en F5-N1_CONTROL_20NOV. Prevalecen D-039 y D-041 sobre calendarios/composiciones históricos. N1 conserva dos Centinelas (D-042); el laboratorio conserva uno.

## 1. Evidencia del código y consecuencias

Rutas de scripts relativas a `Assets/01_Scripts/`; líneas de la base indicada.

| Evidencia | Consecuencia para la propuesta |
|---|---|
| `Missions/MissionSession.cs:113`, `MissionDirector.cs:126` | La victoria exige jugador activo dentro de la salida abierta; abrirla no basta. `MissionCompleted` es el disparador existente, una vez por misión. |
| `Composition/OfflineSimulationDriver.cs:148`, `:222`, `:229` | Offline resuelve derribo antes de victoria, bloquea acciones al ganar y reinicia recargando la escena actual. No avanza de nivel. |
| `Gameplay/RetryHold.cs:22`; `Networking/Fusion/NetLife.cs:96` | Tras victoria, un nuevo flanco de R reinicia; en red el host ejecuta el reinicio común. No convertir R silenciosamente en «continuar». |
| `Networking/Fusion/FusionSessionGateway.cs:64`, `:77`, `:212` | Hay un runner por sesión, con scene manager, pero `StartGameArgs.Scene` no se establece. Destruir el gateway cierra la sesión. |
| `Networking/Fusion/PlayerSyncCallbacks.cs:162`, `:209`, `:449` | El mundo se crea en el primer `OnPlayerJoined`; `_boxesSpawned` y referencias readonly a layout/input duran toda la sesión. Los callbacks de carga están vacíos; los jugadores existentes no vuelven a «entrar» al cargar N2. |
| `Composition/ModeCompositionSelector.cs:21`; `Contracts/SessionLaunch.cs:71` | El selector depende de una petición pendiente que se consume una sola vez. Al cargar N2 sin contexto persistente elegiría Offline. |
| `Networking/Fusion/NetWorldLayout.cs:99`, `:131`; `NetPhysicsWorld.cs:41` | Plantillas, catálogos, registro físico y referencias pertenecen a una escena. No se puede conservar el layout de N1 para N2. |
| `Networking/Fusion/NetMissionState.cs:64`; `NetMissionWorld.cs:32`; `PlayerSyncCallbacks.cs:413` | Ya existe cierre de admisión al ganar/reiniciar, con rechazo de conexiones en vuelo; debe abarcar también la transición. |
| `Missions/MissionData.cs:10`, `MissionDirector.cs:38`; `Contracts/MissionSnapshot.cs:19` | El dominio exige exactamente dos estabilizadores y usa First/Second; `ExitOpen` equivale a dos activados. Cambiar solo el texto no generaliza objetivos. |
| `Networking/Fusion/NetMissionWorld.cs:115`, `NetMissionState.cs:111` | El cliente deduce las dos identidades ordenándolas por número, mientras el host usa el orden de MissionData: fragilidad que P-020 debe eliminar. |
| `UI/HudPresentation.cs:11`, `PlayerStatusPresentation.cs:10`; `Networking/Fusion/NetHud.cs:147` | HUD y victoria contienen «/2», «Estabilizadores» y «Pulsa R». Deben recibir datos de campaña/objetivos sin decidir avance. |
| `UI/MainMenuController.cs:109`, `:131`; búsqueda de `PlayerPrefs` en scripts | El menú carga escenas fijas y no hay guardado de campaña. `MainMenuPresentation` existe, pero el controller actual no lo utiliza. |
| `Networking/NetworkMissionReconciler.cs:32` y referencias | Su sobre con sesión/época es útil como antecedente, pero no lo usa la ruta Fusion actual; modificarlo por sí solo no arreglaría red/HUD. |

En `Assets/00_Scenes/Campana/` solo existe `N1_Experimento.unity` en esta base. La ausencia de N2 debe ser un estado explícito, nunca una carga por nombre supuesto.

## 2. P-023: comportamiento propuesto

### Victoria, aviso y R

1. El conductor confirma la victoria con las reglas actuales de N1 (A+B y un jugador activo en salida, D-017). Al cierre del paso, el coordinador de campaña consume el resultado definitivo; una victoria anulada por reinicio en ese paso no inicia una transición.
2. Si N2 está habilitado y disponible, comienza **un aviso de 5 s**: «N1 completado — Campo Magnético en 5… — R: repetir N1 · F10: menú». Duración en datos compartidos, no constante de balance. No hay votación, botón obligatorio ni espera por el compañero.
3. Movimiento, habilidades e interacción quedan bloqueados como al ganar actualmente; R y salida al menú siguen disponibles durante el aviso. El mundo puede seguir simulándose; no se usa `Time.timeScale = 0`. El cronómetro de misión conserva el tiempo de victoria; la cuenta usa otro vencimiento.
4. **R durante el aviso reinicia el nivel actual**, también si lo pide el cliente: cancela el avance y avisa a ambos («Reiniciando N1»). Conserva D-028 y los umbrales de checkpoint/reinicio durante juego normal. Repetir no borra niveles ya alcanzados.
5. Arbitraje único al final del paso: primero solicitudes válidas de reinicio, después vencimiento del aviso. Si coinciden en el tick del host, gana R. Una petición que llega después de confirmar `Loading` ya no cancela la carga; el HUD pasa a «Cargando N2…» y retira el aviso de R.
6. Al cargar el destino se descartan acciones pendientes y se exige soltar R antes de admitir otra pulsación. Durante carga no se ejecutan reinicios. Mantener R desde N1 no reinicia N2.
7. N2→N3 reutiliza las mismas reglas. N3, marcado como final, muestra el desenlace al completar la misión; R repite N3 y F10 vuelve al menú. Nunca se calcula un N4 implícito.

### Si N2 todavía no existe, no está en la build o falla

- Catálogo explícito por `LevelId`: orden, nombre, ruta completa, siguiente nivel o final y habilitación para campaña. N2 puede estar definido como próximo contenido, con disponibilidad falsa.
- Antes de iniciar el aviso y de despachar la carga, validar destino habilitado, ruta presente en las escenas incluidas y `Application.CanStreamedLevelBeLoaded`; solo crear un `SceneRef` con índice válido. Una ruta escrita o un asset en disco no acreditan disponibilidad en el ejecutable.
- Sin N2 disponible: victoria estable, sin cuenta atrás, «N1 completado — N2 aún no disponible en esta versión — R: repetir · F10: menú». Se conserva N1 como último nivel alcanzado; no se marca N2, no se cambia la sala ni se carga el laboratorio como sustituto.
- Si falla la carga después de iniciarse, mostrar error y volver al menú mediante el cierre normal de sesión; no repetir automáticamente ni fingir llegada. Cada equipo conserva su último avance confirmado. La build intermedia permite validar este fallback, pero **no completa F5-08.a ni F5-03**.

### D-041: dominio compartido y carga Offline/Fusion

**Dominio:** `CampaignFlow`, sin MonoBehaviour, Fusion, SceneManager ni PlayerPrefs, recibe victoria confirmada, intención de reinicio, tiempo de simulación y disponibilidad. Estados: Playing, VictoryCountdown, Loading, Unavailable y Final. Emite snapshots y una intención de carga identificada; no ejecuta efectos externos. Contexto: ID nuevo de partida, LevelId, época e ID de operación; cancelar/cerrar invalida sus callbacks.

**Offline:** un adaptador consume `MissionDirector.MissionCompleted` y el resultado del paso del driver, arbitra R y realiza una única carga asíncrona del destino. Mantiene solo contexto de campaña entre escenas. Al estar configurados misión, jugador y HUD de destino, confirma llegada y guarda; los checkpoints internos empiezan en Inicio.

**Fusion, misma sala y mismo runner:**

1. El host ejecuta `CampaignFlow`; el cliente presenta su snapshot. Replicar estado durable: nivel actual/destino, fase, época del nivel, ID de transición y tick de vencimiento. La UI calcula la cuenta con ese tick; no inicia un temporizador local de avance ni depende de haber recibido un RPC de victoria.
2. Dar al gateway, callbacks y estado de campaña una raíz de sesión persistente, separada de las raíces de mundo/HUD. Mantener el objeto replicado de campaña con `Runner.MakeDontDestroyOnLoad` en cada instancia; el aviso de carga y salida al menú también deben sobrevivir la descarga del HUD. No conservar por accidente todo N1 ni dejar dos gateways al activar N2.
3. El menú resuelve el LevelId elegido y deja el contexto antes de cargar: Individual/host van al destino; Unirse usa N1 como arranque de sesión, sin crear mundo local. Establecer la escena inicial en `StartGameArgs.Scene` del host; el cliente adopta la escena anunciada por Fusion, aunque sea N2. El manager permite tomar una escena ya cargada (`IsSceneTakeOverEnabled`); probar ese arranque, pues hoy `Scene` está vacío.
4. Publicar `Loading`, cerrar admisión y retirar el mundo anterior con `Runner.Despawn` (avatares, cuerpos, Centinelas y estado de misión), limpiando efectos/registros y suscripciones. El estado de campaña permanece. No confiar en que todos los objetos dinámicos desaparezcan al descargar una escena.
5. Solo el host, comprobando autoridad de escena, despacha una vez `Runner.LoadScene(SceneRef.FromIndex(indiceValidado), LoadSceneMode.Single)`. El cliente carga por el scene manager de Fusion. No llamar a `UnityEngine.SceneManagement.SceneManager.LoadScene` para avanzar una sesión viva. Este mecanismo está descrito por [Photon Fusion 2: Scene Loading](https://doc.photonengine.com/fusion/v2/manual/scene-loading).
6. `OnSceneLoadStart/Done` delimitan el enlace de cada escena, pero «Done» local no prueba que el compañero acabó. Reenlazar explícitamente layout, input, misión, física, magnetismo y HUD del destino; validar referencias antes de crear objetos. Rehacer los callbacks ligados a escena o hacer sus referencias reemplazables, conservando el dueño único de sesión.
7. Tras enlazar, el host crea una sola vez mundo/estado de misión y avatares de **los jugadores aún conectados**, aunque no haya otro `OnPlayerJoined`; usa poses A/B/alternativa libres de N2. Separar esa recreación de la admisión de jugadores nuevos: `TrySpawnPending` no debe expulsar a miembros existentes por estar la sala cerrada. El cliente conserva su PlayerRef y solo observa objetos replicados; las raíces de mundo siguen siendo excluyentes.
8. Un contexto persistente de composición, establecido antes de activar las raíces, tiene prioridad sobre `SessionLaunch.PendingRole`. `SessionLaunch` sigue siendo la solicitud de arranque, no una prueba de sesión viva. En N2 no se vuelve a crear/unir la sala desde `SessionDebugMenu.Start`.
9. Al quedar listo el host, inicia N2 sin esperar al cliente (D-029). El cliente muestra carga hasta enlazar escena y recibir estado/avatar; confirma preparación con nivel/época y el host valida antes de habilitar sus acciones. `CanAcceptPlayers` e `IsOpen` deben combinar fase Playing, mundo host listo y ausencia de victoria/reinicio: ningún NetMissionState nuevo puede reabrir la sala antes de ese punto.
10. Incluir época del nivel en el input y validar junto a `LifeGeneration`: una muestra vieja de N1 no puede mover, disparar ni reiniciar un avatar nuevo de N2 cuya generación vuelva a empezar en 1. Reinicio completo y cambio de nivel invalidan acciones/confirmaciones antiguas.
11. NetMissionState invoca al coordinador al terminar su cierre de tick; no depender del orden entre dos `AfterTick` independientes. Despachar cargas/guardados fuera de simulación, una vez por ID de transición y solo en avance confirmado; una resimulación, Render repetido o callback tardío no debe cargar/guardar otra vez.

El SDK local confirma estas piezas: `Assets/Photon/Fusion/Runtime/NetworkSceneManagerDefault.cs:25`, `:97`, `:241`; `Fusion.Runtime.xml:16233` (LoadScene), `:16336` (persistencia), `:18382` (escena inicial). No se modifica Photon ni se introduce otro transporte o GameMode.Single.

### Entrada tardía y desconexión

- Durante victoria, aviso, carga o reinicio: sala cerrada y guardas tanto en solicitud como en admisión/spawn de conexiones en vuelo; mensaje de indisponibilidad y opción de volver al menú. Sin cola de reconexión automática. Mantiene D-029; el estado persistente de campaña evita que el cierre se pierda al desaparecer NetMissionState.
- Después de que el host habilita N2: se puede entrar directamente al **N2 actual**, con sus objetivos/mecanismos replicados y checkpoint inicial. Reentrar no restaura el checkpoint antiguo, ni obliga a pasar por N1.
- Si sale el cliente durante el aviso o la carga, el host continúa solo; su salida no cancela ni reinicia la cuenta. Si sale el host, el cliente cierra y vuelve al menú con aviso (D-014), sin migración ni promoción automática a Offline.
- Evitar builds incompatibles antes de que Fusion cargue escenas: el cliente envía en `StartGameArgs.ConnectionToken` versión de protocolo y firma del catálogo real incluido (IDs, rutas, índices y contenido compatible); el host rechaza diferencias en `OnConnectRequest`. No confiar solo en el nombre de sala. Una build sin N2 no entra a otra que lo anuncia disponible.
- Una preparación local que no concluye dispone de salida al menú y plazo configurable propuesto de **30 s** para devolver al afectado con aviso. Si falla el host, termina la sala; si falla el cliente, sale ese cliente y el host continúa. Ese plazo no retrasa el inicio del host ni promete recuperación de la conexión.

### Progreso persistente y menú

- Guardar **el mayor nivel de esta campaña iniciado válidamente** («último alcanzado» en la campaña lineal). Llegada válida = escena local enlazada y misión/avatar inicializados; en red, además estado autoritativo de ese nivel/época. Ganar N1 o empezar la carga no acredita haber llegado a N2.
- **Ambos equipos conservan su propia copia local**, compartida entre Individual y Crear cooperativo. El host decide el nivel de la sala; cada cliente guarda únicamente al confirmar su propia llegada. No enviar preferencias del cliente para alterar la campaña del host. Quien entra tarde en N2 también lo alcanza y lo guarda, aunque no haya jugado N1.
- Si el cliente se desconecta antes de llegar a N2, conserva N1; si el host llegó a N2, conserva N2. No se promete igualdad de guardados tras una pérdida de conexión. Repetir/reiniciar un nivel inferior no rebaja el mayor alcanzado.
- Recomiendo `PlayerPrefs` detrás de `ICampaignProgressStore`: una única clave `fracture.campaign.progress.v1`, con versión de esquema, ID de campaña y LevelId; validación de formato/ID y orden por catálogo, sin guardar índices de build. Es progreso local pequeño, sin cuentas ni nube; no es un guardado resistente a manipulación ni a corte de energía.
- `PlayerPrefs.Save` al cambiar el nivel confirmado, fuera de simulación; no cada frame ni depender de `OnApplicationQuit`. Si no puede persistir, mantener avance en memoria y mostrar «No se pudo guardar el progreso»; la partida puede continuar. Falta/corrupción → N1 con aviso; esquema futuro → no sobrescribirlo automáticamente.
- No guardar poses, cajas, habilidades temporales, estabilizadores/hitos, Centinelas neutralizados, checkpoints por jugador, sala ni PlayerRef. Todo eso vive en la misión actual; D-016/D-018 continúan dentro de ella. Reanudar siempre reconstruye el inicio del nivel, también tras cerrarse el programa a mitad de N2.
- Menú Individual: **Nueva campaña (N1)** y **Continuar — N2** cuando hay avance. Crear cooperativo ofrece empezar en N1 o continuar desde el progreso local del host; Unirse usa exclusivamente el nivel vivo del host. Nueva campaña no borra el máximo alcanzado: omitir un flujo de borrado de progreso para esta entrega.
- Si el nivel guardado no está disponible en esta versión, conservar el dato y deshabilitar Continuar con explicación; permitir Nueva campaña en N1. Nunca bajar silenciosamente el guardado, ni cargar un destino ausente. Tras completar N3, Continuar vuelve al inicio de N3.
- `-fracture-scene Mision_Laboratorio` y bancos QA siguen accesibles para regresión, fuera de la campaña y sin escribir progreso. Los ensayos de persistencia usan almacenamiento inyectado/clave de QA aislada.

### Contratos y archivos previstos para P-023

Nombres nuevos orientativos; al delegar se concreta el conjunto autorizado. Cada tipo MonoBehaviour en su archivo.

| Área | Archivos nuevos / existentes a tocar y responsabilidad |
|---|---|
| Contracts | Nuevos `LevelId.cs`, `CampaignSnapshot.cs`, `CampaignLaunchContext.cs`, `ICampaignProgressStore.cs`, `ICampaignSceneLoader.cs`: identidad, contexto, progreso y puerto asíncrono sin dependencias de Fusion. Snapshot con época/ID de operación; eventos entregan estado actual al suscribir. |
| Missions | Nuevos `CampaignFlow.cs`, `CampaignProgress.cs`, `CampaignData.cs`, `CampaignLevelConfig.cs`: reglas puras, validación de guardado y datos comunes de niveles/tiempos. Configuración de campaña opcional: laboratorio/bancos conservan su flujo existente. |
| Composition | Nuevo `OfflineCampaignAdapter.cs`; tocar `OfflineSimulationDriver.cs` y `ModeCompositionSelector.cs`: orden al cierre del paso, arbitraje de R, carga y composición persistente. |
| Networking/Fusion | Nuevos `NetCampaignState.cs`, `FusionCampaignAdapter.cs`; tocar `FusionSessionGateway.cs`, `PlayerSyncCallbacks.cs`, `SessionDebugMenu.cs`, `NetMissionState.cs`, `NetMissionWorld.cs`: persistencia de sesión, carga inicial/entre niveles, admisión y enlace/desenlace. |
| Entrada de red | `NetPlayerInput.cs`, `NetInputMapper.cs`, `NetPlayer.cs`, `NetAbilities.cs`, `NetLife.cs`: época, descarte de input anterior y bloqueo hasta preparación; mantener R común. |
| UI | Nuevos `CampaignProgressStore.cs` (adaptador PlayerPrefs), `CampaignPresentation.cs`; tocar `MainMenuController.cs`, `HudPresenter.cs`, `PlayerStatusPresentation.cs`, `Composition/OfflineHudComposition.cs`, `Networking/Fusion/NetHud.cs`: Nueva/Continuar y avisos por eventos. Probar las funciones realmente usadas por el controller, no solo MainMenuPresentation. |
| QA | Nuevos EditMode de flujo, progreso, menú y ciclo de carga con dobles del loader/almacén; ampliar `SessionLaunchCycleTests.cs`, `CompositionModeResolverTests.cs`, `NetworkSessionCycleTests.cs`, `ModeCompositionSelectorTests.cs`. |

**Claude en Editor:** crear/asignar catálogo y configuración por nivel; raíz persistente de sesión y prefab del estado replicado; mantener raíces de mundo apagadas hasta selección; incluir escenas reales en el Build Profile, registrar prefab Fusion y versionar metas. Conectar UI, entrada y referencias nuevas; no editar el mapa del laboratorio ni su NavMesh. Antes de declarar llegada, comprobar que la configuración del destino funciona en ambas composiciones.

## 3. P-020: objetivos genéricos mínimos para N2/N3

**Recomiendo hacerlo mínimo antes de montar N2**, separado del primer bloque de transición. `ObjectiveId` ya es genérico; faltan una colección de estado y fuentes de cumplimiento distintas de E. No hace falta un framework de misiones.

- `MissionObjectives` pasa a colección ordenada de **1–8 hitos obligatorios** por ID estable de contenido. Ocho es capacidad técnica inicial, no requisito de ocho objetivos; rechazar configuración vacía, duplicados o exceso, nunca truncar. Conservar ObjectiveId completo en red/foco: hoy `NetAbilities.cs:146` lo convierte a int. Sin opcionales, árboles, expresiones ni progreso de varios pasos en esta entrega.
- Definición mínima: ID, texto y fuente `HoldInteraction` o `WorldSignal`; duración de E en datos. `ObjectiveSnapshot` conserva ID/completado/progreso. `MissionSnapshot` ofrece Count, acceso/búsqueda por ID y copia inmutable de la colección; conteos y salida se calculan sobre **todos** los hitos configurados, no sobre dos campos.
- `HoldInteraction` reutiliza HoldActivation: progreso individual, máximo visible sin sumar jugadores, cancelación/desregistro actuales y activación común permanente. `WorldSignal` acepta un hecho validado del mundo autoritativo por ID y época, idempotente y sin botón E ficticio. Ningún RPC de cliente puede declarar «objetivo completo».
- Cumplir todos habilita la salida; entrar activo confirma victoria, como N1. Para N3, el diseño del jefe deberá decidir si terminar fase 2 completa directamente la misión o habilita una salida: P-020 permite emitir el hecho, pero no aprueba por sí mismo otra condición de victoria.
- N2: un hito puede representar resolver el encuentro obligatorio de gravedad+magnetismo. Lo confirma la lógica real del mecanismo/encuentro; «usar ambas teclas alguna vez» no acredita la combinación exigida. La geometría y las reglas de ese encuentro se diseñan en F5-2.c.
- N3: la lógica pura de NEXUS controla el orden fase 1→fase 2 y emite sus hitos ambientales; la colección solo registra resultados. No introducir daño directo ni convertir los hitos en contador de vida.
- El actual `Physics/MagnetismMechanism.cs:17` emite `StateChanged` también desde presentación replicada. No conectar ese evento sin guarda al progreso: usar la confirmación de la simulación autoritativa mediante un puente mínimo de composición. Un cliente que presenta una puerta abierta no completa nada.
- Los hitos cumplidos permanecen durante derribo/checkpoint y salida del compañero; un R completo borra la colección, progreso parcial y secuencia del encuentro. El reset local del mecanismo restaura su solución física sin revocar hitos ya ganados; no equiparar «puerta físicamente abierta» a «encuentro cumplido».

**Compatibilidad sin remontar N1/laboratorio:**

1. Añadir una lista opcional a MissionData. Lista vacía → generar exactamente las dos definiciones actuales a partir de `_firstObjective`, `_secondObjective` y `_holdDuration`; conservar esos campos serializados y la firma de constructor antigua. No editar sus assets ni GUID.
2. First/Second y el constructor de dos snapshots quedan como fachada de compatibilidad para esos dos hitos, en su orden configurado. La ruta genérica usa únicamente colección/ID; no inventar un segundo hito en misiones de uno ni seguir suponiendo que dos IDs menores son los del host.
3. MissionDirector valida que cada hito tenga una fuente configurada única; estabilizadores existentes siguen usando `Bind/GetState/TryInteract`. Agregar una entrada de señal validada para fuentes ambientales y una abstracción pequeña de consulta/escritura de objetivos; no duplicar MissionDirector para N2.
4. Fusion publica colección completa acotada: Count + entradas (ID, completado, progreso), época/revisión, tiempo y victoria; usar `NetworkArray` de capacidad fija. Mantener First/Second como proyecciones de esa misma colección para QA legado, nunca dos copias escritas por separado. Cambia el esquema: build nueva idéntica en ambos equipos.
5. El cliente valida catálogo y reconstruye por ID, sin depender de `FindObjectsByType` ni de su orden. La primera recepción hidrata HUD, marcadores y mecanismos sin reproducir sonidos históricos. El adaptador publica eventos de snapshot/cambios; el HUD escucha y solo consulta reloj para animar tiempos.
6. HUD recibe etiqueta del nivel y total real («Objetivos 1/3», texto por ID); N1/laboratorio conservan «Estabilizadores 1/2». Los hitos ambientales muestran cumplido/pendiente, sin porcentaje de E. Briefing y controles también son datos del nivel. Audio deduplica por ID/época y se limpia al reiniciar/cambiar de escena.
7. El reinicio reconstruye todos los hitos y aumenta época; la entrada tardía recibe estado completo, no una historia de RPC. Un mensaje de la época anterior nunca completa una misión nueva.

**Archivos P-020:** `Contracts/MissionSnapshot.cs` y nuevo `ObjectiveDefinition.cs`/puerto de objetivos; `Missions/MissionObjectives.cs`, `MissionData.cs`, `MissionDirector.cs`, `Stabilizer.cs` y puente ambiental de composición. `MissionSession.cs` conserva checkpoints/victoria, recibiendo salida habilitada calculada con la colección.
En `Networking/Fusion`: `NetMissionState.cs`, `NetMissionWorld.cs`, `NetHud.cs`, `NetFeedbackAudio.cs`, `NetAbilities.cs` (nombre/estado de foco por ID) y nuevo tipo de entrada de red. En UI/Composition: `HudPresentation.cs`, `HudPresenter.cs`, `ObjectiveView.cs`, `MissionGuidancePresentation.cs`, `MissionBriefingPresentation.cs`, `FeedbackAudioHistory.cs`, `OfflineHudComposition.cs`; conservar OfflineFeedbackAudio por sus eventos genéricos. Revisar `NetWorldReport.cs` y `QA/EquivalenceWorld.cs` para que sus fachadas de N1 sigan observando la misma fuente. Los sobres/reconciliador de Networking sin consumidores runtime pueden seguir como legado de dos objetivos: no presentarlos como soporte genérico implementado.

## 4. Verificación propuesta, coste y alternativas

Pruebas **a escribir/ejecutar al implementar**, no realizadas por este documento. EditMode prueba reglas y adaptadores con dobles; no acredita sincronización real ni carga Fusion.

| EditMode | Casos de aceptación |
|---|---|
| CampaignFlowTests | Abrir salida sin victoria no avanza; victoria repetida emite una intención; a 4,99 s no carga; R en vencimiento gana; R en Loading no cancela; resimulación/callback duplicado u obsoleto no recarga; nivel final no tiene sucesor. |
| CampaignProgressTests | Solo llegada válida guarda; host/cliente independientes; reentrada tardía; máximo no decrece; nueva campaña/R no borran; corrupción, ID ajeno y esquema futuro; fallo de escritura; nivel ausente conserva dato; laboratorio/QA no escriben. |
| CampaignLoadCycleTests | Misma sesión atraviesa N1→N2; selección Network sin petición pendiente; un dueño de runner; mundo nuevo una vez para jugadores existentes; cierre durante carga invalida callbacks; falta de escena nunca invoca loader; token incompatible rechazado; epoch antigua no habilita acciones. |
| CampaignMenuTests | Nueva/Continuar en Offline y host; cliente ignora su guardado al unirse; Continuar indica nivel; escena ausente bloquea solo esa opción; carga fallida devuelve menú operable. |
| GenericMissionObjectivesTests | 1, 2, 3 y 8 hitos; 0/9/ID duplicado se rechazan; IDs mayores que int y orden distinto del numérico; señal duplicada/ajena/antigua; dos E simultáneas no suman; desregistro limpia parcial; checkpoint conserva y R completo limpia. |
| GenericMissionPresentationTests | Texto/total reales; snapshot completo por ID; recepción inicial silenciosa; delta suena una vez; reset limpia audio/foco; N1 y laboratorio conservan constructor, etiquetas y comportamiento. |

Ampliar suites existentes MissionData/Director/Objectives/Session, CoopReentryObjectives, Hud/MissionGuidance/FeedbackAudioHistory y ciclos de sesión; conservar su cobertura. Claude ejecuta EditMode completo y revisa consola. No usar pruebas que solo comprueben que existen los campos nuevos.

| Guion QA, con evidencia por rol | Resultado esperado |
|---|---|
| Q1 — Build sin N2, 1P y host/cliente | Completar N1 muestra fallback; esperar >5 s no carga ni guarda N2; R repite para ambos; F10 limpia runner antes del menú. No acreditar transición completa. |
| Q2 — Build con N2, 1P y dos procesos; alternar quién gana | A+B sin salir no avanza; salir inicia aviso común; una sola carga al vencer; misma sala/PlayerRef; ambos en N2, una composición y catálogo correcto; misión/objetos/checkpoints nuevos. |
| Q3 — R de host y de cliente | Probar durante aviso, en tick límite, mantenida desde antes de victoria y durante carga; reinicio común/avance mutuamente excluyentes; ningún R fantasma en N2. Registrar tick de decisión y petición recibida. |
| Q4 — D-029 y catálogos | Unirse durante aviso/carga/reinicio se rechaza incluso en vuelo; unirse con N2 activo lleva al estado actual y a Inicio; reentrada pierde checkpoint; cliente sin N2 se rechaza antes de cargarlo. |
| Q5 — D-014, carga lenta/fallida | Cliente sale durante aviso/carga → host termina solo; host sale → cliente menú con aviso; retrasar cliente no bloquea host; simular fallo/plazo de carga y comprobar cierre sin mundo residual. |
| Q6 — Persistencia real | Cerrar proceso a mitad de N2, reabrir menú y continuar en Inicio de N2, objetivos limpios; repetir como host/cliente, cambiar de composición y comprobar archivos/preferencias locales sin compartir por accidente. Probar dato inválido y nivel guardado no disponible. |
| Q7 — Objetivos de N2/N3 | Tres hitos con IDs desordenados, incluido señal ambiental; completar desde cada rol, entrar tarde con mecanismo activo, derribo, checkpoint y R completo; colección/HUD/mundo convergen. Demostrar encuentro gravedad+magnetismo con recuperación. |
| Q8 — Regresión y cierre | Laboratorio y N1 en 1P/2P: A/B, Centinelas, D-028/029, sonidos, checkpoints y recuperación; diez ciclos menú→campaña→menú sin runners/objetos/suscripciones duplicados. Luego menú→N1→N2→N3→final en dos laptops, con muestra de latencia/jitter y ventanas b/c de D-040 en ejecutable. |

Guardar en evidencia build/commit, roles, escenas, época/transición, motivo de cierre y momento de guardado. No exigir igualdad física exacta entre composiciones ni aplicar el umbral 110 % de Single (D-041).

**Coste orientativo, incluyendo ambas composiciones:** P-023, **3–4 jornadas** entre lógica, ciclo de escena/sesión, menú, guardado e integración/QA; P-020 mínimo, **2–3 jornadas** con compatibilidad y regresión. Unas **4–6 jornadas conjuntas** compartiendo pruebas; no incluye diseñar/construir N2, viento ni NEXUS. La estimación previa de 1–2 por propuesta no refleja el ciclo de vida real de los callbacks. Es riesgo material para el lote 21–27: integrar primero transición/fallback y después P-020, antes del montaje final de N2; no reducir pruebas para sostener la fecha.

**Riesgos principales:** gateway destruido al cambiar escena; selector activando Offline en cliente; objetos persistentes con referencias a N1; input/callback de una época anterior; apertura prematura de sala; versiones con catálogos distintos; señales del mecanismo emitidas desde presentación. Resolver con propiedad única de sesión, enlace explícito, época y pruebas de dos procesos. PlayerPrefs solo garantiza el guardado local ordinario; si se exige recuperación ante corrupción/corte de energía, un archivo versionado con copia de respaldo en persistentDataPath añade trabajo y debe presupuestarse.

**Alternativas mínimas:** (a) botón «Continuar» solo del host tras victoria conserva R y elimina la cuenta automática, pero apenas reduce el trabajo de escenas/sesión; prefiero aviso automático. (b) Guardar solo en host ahorra poco y deja al cliente sin continuación local: no recomendado. (c) Si el diseño N2/N3 se aprueba con exactamente dos hitos, conservar dos slots internos y añadir nombres/fuentes por ID ahorra aproximadamente una jornada: solución transitoria válida, pero no resuelve una P-020 de cantidad genérica. (d) Volver al menú y crear otra sala exige reunirse otra vez; sirve como apaño intermedio, no como aceptación de la campaña continua comprometida. Posponer árboles/editor de objetivos sí reduce alcance sin perder el mínimo.

## 5. Reglas nuevas que debe aprobar el usuario

D-039.5 ya exige transiciones autoritativas y reanudación al inicio del último nivel; D-041 fija ambas composiciones. El lote autoriza elaborar esta propuesta, pero D-027/D-015 mantienen aprobación de las concreciones siguientes. No necesitan nueva decisión los detalles técnicos que solo garantizan esas reglas.

| Regla a decidir | Recomendación de Codex |
|---|---|
| A1 — Disparador, espera y control 2P | Victoria confirmada al salir con objetivos; avance automático común tras 5 s, decidido únicamente por el host, sin votación ni espera al compañero. |
| A2 — R tras victoria y frontera de carga | Conservar reinicio común solicitado por cualquiera durante aviso; cancela avance y gana en el tick límite. Una vez Loading, bloquear R hasta terminar y soltar la tecla. Laboratorio conserva su victoria sin avance. |
| A3 — Progreso y momento de concesión | Ambos guardan localmente el mayor nivel iniciado válidamente; también quien entra tarde. No conceder N2 solo por ganar N1; desconectado antes de llegar conserva su nivel anterior. |
| A4 — Alcance del guardado y Nueva campaña | Una copia local compartida entre Offline/host, solo nivel; continuar al inicio, sin estado del mundo. Nueva campaña empieza N1 sin borrar el máximo. PlayerPrefs versionado, sin nube. |
| A5 — Falta de contenido o guardado incompatible | Victoria estable con R/menú si falta siguiente escena; no concederla. Si falta el nivel guardado, conservar dato y deshabilitar Continuar con explicación. No sustituirlo por otro mapa. |
| A6 — Entrada y fallos durante transición | Mantener D-029: rechazar entradas hasta mundo host listo; host sigue si sale cliente, cliente menú si sale host. Preparación >30 s devuelve al afectado al menú; no añadir espera conjunta ni reconexión automática. |
| A7 — Hitos ambientales P-020 | Cumplimiento permanente tras validación autoritativa, conservado en checkpoint/derribo; R completo lo borra. Reset local del mecanismo recupera física sin revocar un hito ya cumplido. |
| A8 — Mínimo P-020 y victoria N3 | Aprobar colección acotada y fuentes E/señal, aplazar framework/editor. Mantener salida activa como victoria por defecto; decidir en el diseño de NEXUS si fase 2 sustituye esa salida, sin darlo por aprobado aquí. |
| A9 — Cierre de campaña | N3 muestra desenlace sin cargar N4; R repite N3 y Continuar posterior arranca N3. |

**Pendiente de Claude:** revisión cruzada, presentación de su postura independiente y consolidación para decisión del usuario; después, delegaciones de implementación con base/archivos/aceptación y conexiones/pruebas en Editor. Este documento no cambia estados del checklist ni certifica F5-08.a/F5-04.
