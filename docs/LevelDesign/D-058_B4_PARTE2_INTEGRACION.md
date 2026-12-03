# D-058-B4b — Estaciones, menú y restauración segura

Base asignada: `4fce1a3`. Continuación del WIP `98fb336c5964d58f4b55f8fcfc2b7e663e6bba7e`, rama `codex/D058-B4b`, worktree `codex-arn`.
Estado: **En revisión — No verificado en Unity**.

Se revisaron el stat y el diff completo del WIP y se terminó sobre él. No se rehízo B4a, no se rebasó ni se incorporaron los montajes posteriores `bea4c09` / `b4d9c49`; Claude los conserva al unir. No se abrió Unity ni se modificaron escenas, prefabs, SO, paquetes, metadatos o registros. La continuación queda sin commit; HEAD sigue siendo `98fb336`. El listado completo de entrega está abajo y en `Temp/D058-B4b/archivos.txt`.

**Resultado y límites del bloque**

- Se activa exclusivamente con D058 y `ManualSaves`, y exige B1/B2/B3 completos. Una configuración incompleta bloquea el arranque. Legacy conserva menú, progreso v1, llegada y reglas anteriores.
- `SaveStation` recibe E mediante el primer sólido del rayo de autoridad: 1 s continuo y alcance propio de 2,5 m. Soltar, ocluir, cambiar de objetivo/generación, omitir una muestra o desconectar cancela la pulsación. Basta un jugador activo; el otro puede estar lejos. Llegar no escribe y guardar no teletransporta.
- La captura se decide al final del paso. Revalida actor, generación, partida, época, actividad, admisión y recuperación; rechaza granada en vuelo y NEXUS activo. El inventario se valida también contra las recetas B3b.
- `CampaignSaveSession` reúne foto de estación y contador vivo. Un documento posterior de vidas puede conservar una foto anterior: tanto memoria como disco eligen por revisión de documento. Una confirmación tardía no repone vidas ni rebobina la época.
- `CampaignSaveQueue` serializa los escritores incluso entre escenas/partidas; `Enqueue` no realiza E/S. `Update` despacha el trabajo y el resultado se consume en el siguiente paso de autoridad. Los proxies no crean almacén ni cola. El menú espera las escrituras anteriores y relee el contador durable antes de Continuar.
- Se reutiliza el almacén v2 de B4a: dos slots, integridad, publicación atómica y lectura de verificación. Solo después se presenta `Guardado`; un fallo presenta `No se pudo guardar`. Un guardado futuro, ilegible o corrupto no se transforma en una partida nueva. El directorio está bajo `Application.persistentDataPath/CampaignSaves/`, separado de v1 y de QA.
- El menú ofrece `Nueva partida`, `Continuar` y `Continuar campaña del anfitrión`. Continuar conserva el Guid de partida, el nivel/estación y las vidas vigentes. La importación v1 se presenta sin escribir y solo se publica al elegir Continuar local o como host; Unirse no importa ni transporta el guardado del cliente. El texto original v1 permanece intacto.
- La restauración utiliza los cargadores asíncronos existentes y espera misión, mundo y avatares reales. Sobre la escena recién cargada prepara un único plan B0, cierra admisión, invalida la época, comprueba cuerpos/mecanismos/poses, aplica B1/B2/B3 y publica antes de reabrir. Una preparación fallida conserva el mismo plan; una aplicación fallida deja cerrado y diagnostica. El plazo existente `CampaignData.NetworkPreparationSeconds` limita también la preparación Offline; Fusion mantiene cerrado hasta tener la foto inicial o la restauración y utiliza su plazo de preparación actual.
- Los enemigos neutralizados se restauran en su pose canónica sin emitir recompensas ni neutralizaciones históricas. Los objetivos publican la foto lógica sin E falsas. El receptor restaura la caja que realmente fue capturada, entre las candidatas declaradas, con polaridad y pose canónica; reconstruye la compuerta sin emitir `AccessValidated` histórico.
- Se conservan ambas energías por rol; Offline usa anfitrión y reserva compañero. Se publica selección segura base y gracia desde `PlayerLifeData`. Fusion bloquea movimiento, habilidades y entrada durante preparación; la entrada tardía usa las tres poses del ancla restaurada y recibe gracia. Guardar otra estación no cambia ese ancla.
- Restaurar avanza la época de acciones sin cambiar la identidad de llegada del avatar. `CampaignFlow` y `CampaignLoadCycle` observan ese avance para que la transición normal siguiente use una época estrictamente posterior. Continuar tras un cierre en fase Restoring vuelve a Preparing con las mismas vidas/revisión, sin reanudar una aplicación a medias.

**Salud, vidas y game over: enganches B5**

La especificación asigna la decisión de salud, derribo colectivo, consumo de vida y game over al **§8, bloque B5**. Conforme a la condición del encargo, este bloque aporta su persistencia y los puertos, sin activar Health ni inventar otra decisión de recuperación:

- `Session.Run` inicia con tres vidas, se conserva entre niveles y se replica en `NetSaveAdapter.TeamLives/Recovery`.
- `PersistRun(CampaignRunSnapshot)` exige partida vigente, revisión creciente, época no anterior y vidas que no aumentan; encola el contador con la foto de estación confirmada. B5 debe llamarlo una sola vez por su RecoveryId.
- `RequestStationRestore()` carga el nivel de la estación confirmada mediante el coordinador actual, incluso si es anterior al nivel en curso. Rechaza repetición mientras hay recuperación.
- `FullRestartHandler` permite que B5 arbitre R completo y su coste/foto de entrada del nivel. Con Health apagado, el R completo provisional de ManualSaves restaura la estación sin consumir vidas; no acredita las reglas R de B5.
- `RestartAfterGameOver()` es el enganche de carga N1 con otra identidad de partida. **No implementa el aviso de 5 s ni la escritura previa de una nueva N1**: B5 debe completar ese protocolo durable antes de solicitar la carga. El menú ya impide Continuar una campaña agotada y Nueva partida abre N1 con otra identidad.
- B6 debe aportar `ICampaignSaveTransientState` para granada en vuelo y alternativas/ciclos; Grenades+ManualSaves sin ese proveedor se rechaza. B3b utiliza ubicación 0, sin bancos de recuperación inventados.

**Montaje de SO y firma**

Crear los assets nuevos en `Assets/_SO/D058/B4/` y compartir las mismas referencias entre menú y los tres niveles:

| Asset / tipo | Campos |
|---|---|
| `CampaignSaveData_D058_B4` / CampaignSaveData | `_campaign` al catálogo CampaignData D058 de los tres niveles; `_bosses` al BossUnlockData B1 montado; `_initialLives=3`, `_capacity=100`, `_initialEnergy=100`; `_stations` las seis de la tabla, en ese orden. |
| Sus nueve filas `_parts` | 1001/1002/1003 → KineticGravity; 2001/2002/2003 → Magnetic; 3001/3002/3003 → Wind; `Locations=[0]` en todas. Deben coincidir con B3b. |
| `SaveStationData_Nx_Sy_D058` / SaveStationData | `_stationId` de la tabla; `_stationName=Nx_Sy`; `_restoreProfile=SafeRestore_Nx_Sy_D058`; `_holdSeconds=1`, `_range=2.5`. |
| `SafeRestore_Nx_Sy_D058` / SafeRestoreProfileData | `_id=D058.Nx.Sy`; `_level=Nx`; `_isLevelStart=true` solo S0; `_allowsCompletion=true` en las seis; poses, objetivos y censos siguientes. |

| Nivel / estación | StationId | PlayerPoseIds, en orden A/B/C | Ubicación funcional |
|---|---:|---|---|
| N1_S0 | 58410 | 584101, 584102, 584103 | Refugio de `Checkpoint_Inicio`. |
| N1_S1 | 58411 | 584111, 584112, 584113 | Junto a `Checkpoint_Norte`, antes de Z3. |
| N2_S0 | 58420 | 584201, 584202, 584203 | Refugio de aparición N2. |
| N2_S1 | 58421 | 584211, 584212, 584213 | Puesto protegido de Z2, antes de cruzar G. |
| N3_S0 | 58430 | 584301, 584302, 584303 | Refugio de aparición N3. |
| N3_S1 | 58431 | 584311, 584312, 584313 | Observación anterior a C3. |

Son identidades de contenido nuevas; no sustituyen los EntityId de actores, IDs de partes ni CatalogId de cuerpos. Los valores propuestos no son coordenadas certificadas. Claude debe situar los candidatos sobre suelo real protegido y copiar sus posiciones mundiales/yaw a `_playerPositions/_playerYaw` del SO. Los tres candidatos de cada estación deben tener cápsulas no solapadas; usar al menos 1,1 m de separación horizontal y comprobar PhysX. No colocarlos dentro del terminal, patrullas, cajas canónicas ni recorridos de proyectiles. La configuración rechaza discrepancias entre las poses montadas y las firmadas.

En cada perfil:

- `_enemies`: todos los `SentinelController.Id.Value` del nivel que puedan quedar neutralizados, iguales al censo de ambas composiciones; `_rewards`: los mismos IDs elegibles para recompensa B2. No usar los bits 1/2/4 de jefe como ID de enemigo. Los IDs de jefe del catálogo persistente sí son los bits de B1.
- Para P=581/582/583 según N1/N2/N3: `_breakables=[P101,P102,P103]`, `_capsules=[P001,P002,P003,P004,P201,P202,P203]`. Por ejemplo, P101 en N2 es 582101.
- `_objectives`: copiar las identidades y dependencias reales de MissionData/MissionDirector que la estación admite conservar. No renumerar estabilizadores ni hitos. N3_S0 y N3_S1 excluyen C3 y NEXUS para repetirlos tras una restauración; la configuración no marca objetivos descartados artificialmente. Un estado que no satisface este perfil no se guarda.
- Cada objetivo que represente un receptor capturado incluye su Mechanism con ID, State=1, Item, Polarity y Pose de contenido. Si se pueden capturar varias cajas, declarar las demás en `AlternativeItems`; son alternativas del mismo mecanismo, no mecanismos simultáneos. Los prerrequisitos del objetivo deben estar incluidos en el perfil.

Firma y protocolo finales:

1. Perfil D058, `ContentVersion=D058.1`, capacidades 9/3/1/2/8 y `Systems=BossPermissions|Energy|Equipment|ManualSaves` **(39)**. Health y Grenades permanecen apagados hasta B5/B6.
2. Mantener `parts=recipes=7770595672249813719` si las recetas B3 montadas siguen siendo las originales.
3. Conservar **S_B3**, la firma compartida B1+B2+B3 vigente. Tras terminar los seis SO y sus poses, calcular `CampaignSaveData_D058_B4.CombineSignature(S_B3)` y escribir ese resultado en `shared-rules`. No componer sobre un valor que ya incluya B4. La función incluye estaciones, hold/range, geometría firmada, objetivos/mecanismos/alternativas, censos, partes y jefes; no incluye la firma final del perfil dentro de sí misma.
4. El número final depende del montaje real; no se proporciona uno inventado. Recalcular al cambiar poses o listas y comprobar que menú y tres escenas producen la misma firma de perfil.
5. Establecer `CampaignData D058.NetworkContentVersion = D058.1-B4b.1`. Cambian componentes y propiedades Networked. Reimportar/weavear, actualizar el registro de prefabs y reconstruir host y cliente con el mismo contenido. El formato de archivo continúa siendo v2; la compatibilidad de contenido se comprueba por firma.

**Montaje de escenas y prefabs**

Aplicar a `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`, `N2_CampoMagnetico_D058.unity` y `N3_AccesoNucleo_D058.unity`, preservando el montaje B3b y las partes apoyadas en suelo de Claude:

1. En el objeto común **`Config_D058`**, fuera de raíces Offline/Fusion, añadir un `CampaignSaveSceneConfig`. `_data=CampaignSaveData_D058_B4`; `_level` del nivel; `_mission` exactamente el MissionDirector utilizado por el driver Offline y NetMissionWorld; `_stations` las dos de ese nivel; `_enemyIds` el censo completo de actores. `_mechanisms` contiene los bindings de receptores que sus perfiles conservan, o vacío si no los hay. N3 requiere `_nexusSource` al **NexusEncounter de NEXUS** de esa escena; N1/N2 vacío. `_transientState` vacío con Grenades apagado.
2. Crear raíz común activa **`Estaciones_D058`**, con hijos **`N1_S0/N1_S1`**, **`N2_S0/N2_S1`** o **`N3_S0/N3_S1`**. Cada terminal lleva `SaveStation`, `_data` a su SO, visual y BoxCollider sólido habilitado incluido por ambos RaycastInteractionWorld. No necesita Rigidbody, trigger ni NetworkObject propio. No desactivar el componente después de guardar.
3. Crear raíz común **`Poses_Guardado_D058`**, con los seis hijos **`Nx_S0_A/B/C`**, **`Nx_S1_A/B/C`**. Asignarlos a las seis filas `_playerPoses` con los IDs de la tabla; son poses de pies, estáticas, sin Rigidbody/CharacterController en sus padres. Copiar la geometría exacta a los dos SO SafeRestore.
4. N2: en el receptor común crear **`Persistencia_Receptor_D058`** con `MagnetismSaveBinding`, `_mechanismId=584220`, `_poseId=5842210`, `_capturedPose` al Transform del **MagnetismAnchor real** y `_capturedPolarity` al signo de la caja que acepta ese ancla. No confundir ese signo con el de atracción del ancla. `_items` incluye **todas** las cajas elegibles: para la plantilla de `MagnetismSceneConfig.OfflineBodies` en índice i (base cero), usar `Id=584250+i` y `Template` a esa caja. Mantener esa correspondencia estable. Offline resuelve la plantilla; Fusion resuelve su caja viva por BodyCatalogId. No se asigna el NetworkId al SO.
5. En cada perfil N2 que conserve ese receptor, la fila Mechanism utiliza `Id=584220, State=1, Pose=5842210`, Item del primer candidato y `AlternativeItems` con los restantes. Position/Euler coinciden con el ancla. El binding va en `_mechanisms` de Config_D058. La captura admite la caja realmente utilizada y la restauración recoloca esa misma identidad. Si N3 conserva un receptor anterior a C3, montar otro binding con identidades propias y el mismo procedimiento; C3 excluido no debe añadirse como progreso persistente.
6. En **`Jugador`**, junto al OfflineSimulationDriver/OfflineResourceAdapter/OfflineEquipmentAdapter montados, añadir `OfflineSaveAdapter`, activo. Asignar `_status=HUD/Guardado_D058`. No añadir otro reloj o cargador. En **`HUD/Guardado_D058`** crear `CampaignSaveStatusView`, hijo TMP **`Texto`**, `_text=Texto`. Recomendación inicial: ancla superior izquierda, offset (24,-150), tamaño (600,80), fuente 22, sin raycastTarget; revisar que no tape energía/inventario.
7. En **`HUD_Red/Guardado_D058`** crear la misma vista con TMP propio y asignarla a **`NetHud._saves`**. NetHud se suscribe al NetSaveAdapter de misión; el cliente muestra vidas y resultado confirmado por el host.
8. En `Assets/02_Prefabs/D058/Mision_Estado_Red_D058_B2.prefab`, `Mision_Estado_Red_N2_D058_B2.prefab` y `Mision_Estado_Red_N3_D058_B2.prefab`, añadir **`NetSaveAdapter` al mismo NetworkObject** de NetMissionState/NetResourceWorld/NetEquipmentAdapter. Sin referencias serializadas nuevas; el componente resuelve la configuración común del nivel. No crear un segundo estado de misión.
9. **`Avatar_Red_D058_B2`** conserva NetPlayerEquipment/NetPlayerResources de B3b/B2. B4b modifica NetAbilities, NetPlayer y NetLife, sin componente nuevo en el avatar. Reimportar también este prefab y las variantes con los mundos magnético/viento. Mantener los slots del gateway apuntando a las variantes D058 ya montadas; no sustituir slots legacy.

En **`Menu_Principal`**, usar el objeto que ya contiene **CampaignMenuComposition** y su **MainMenuController**:

- `_campaignData` al mismo CampaignData D058; `_menu` al MainMenuController; `_features` al perfil D058 final (39); `_manualSaves=CampaignSaveData_D058_B4`; `_recipes=WeaponRecipeData_D058_B3`.
- Producción: `_qaProgressKey` y `_qaSavePrefix` vacíos. QA: clave v1 aislada y prefijo v2 explícito, por ejemplo `fracture.campaign.save.v2.qa.D058B4b.`. La CLI QA sin prefijo v2 dedicado se rechaza.
- El controller construye `MenuCanvas/PanelPrincipal` con **Individual** (`Nueva partida`), **Continuar** y **Cooperativo**; en el panel cooperativo **CrearContinuar** muestra `Continuar campaña del anfitrión`. No crear botones paralelos ni conectar directamente LoadScene a la campaña.
- Conservar los accesos QA/laboratorio existentes. Las variantes D058 con ManualSaves requieren entrada de campaña; abrir una escena directa sin el contexto/almacén no acredita una partida válida de este bloque.

**Verificación y pendientes de Claude**

- Compilación externa Roslyn contra referencias instaladas Unity 6000.5.6f1/Fusion: **13 ensamblados, cero errores y 129 advertencias de APIs obsoletas existentes**. No ejecuta importación, weaver ni build. Script y evidencia: `Temp/D058-B4b/Compile.ps1`, `compilacion-continuacion.log`.
- **313 casos NUnit puros pasaron, cero fallos**, ejecutados por reflexión fuera de Unity: **44 casos B4b y 269 de regresión**. Cubren sesiones/vidas, confirmaciones tardías, cola y backend real de archivos, menú/migración local-host-cliente, corrupción/futuro, proyección B2, cajas alternativas del receptor, restauración interrumpida, épocas de transición, B0/B1/B2/B3 y objetivos. Evidencia: `Temp/D058-B4b/pruebas-continuacion.log` y `PureRunner.cs`. La suite de archivos usa exclusivamente su directorio temporal del proyecto.
- **10 casos de D058SaveCompositionTests compilados, no ejecutados**: rayo/hold/oclusión/alcance reales, huecos de muestras, época, Legacy sin config, preparación sin plan, mapeo de anclas y restauración de dos cajas candidatas del receptor. Requieren Unity/PhysX/ciclo de componentes. Tampoco se presentan las pruebas puras como una ejecución EditMode real.
- Aplicadas las guías locales Unity/uGUI y consultadas `TextMeshPro/index.md` y `UIBasicLayout.md` del paquete instalado. La revisión visual de TMP, botones y HUD queda pendiente de Editor/build.
- Claude debe importar/versionar los `.meta` de los **20 C# nuevos**, integrar el diff añadido sobre el WIP y ejecutar EditMode completo, consola y weaving. Revisar los conflictos de conductores/menú con la rama actual antes del montaje.
- QA observado pendiente: las seis estaciones en Offline/host/cliente; compañero lejos; cliente entrando/reconectando después de restaurar; reserva de energía del compañero; entrada tardía bloqueada durante preparación; receptor N2 con dos cajas distintas; N3_S1 sin C3/NEXUS; guardado rechazado durante NEXUS; partes visibles/recogibles tras reabrir; transición después de Continuar; cuerpos sin duplicación/solapamiento; error real de disco; cierre/reapertura con vidas vigentes; regresión del laboratorio. El coste colectivo, R de B5 y game over completo quedan pendientes de ese bloque.

**Archivos de entrega**

Todos llevan extensión `.cs`, relativos a `Assets/01_Scripts/`, salvo la fila de pruebas. Son **62 C# (20 nuevos, 42 modificados)** y este informe nuevo. Los 59 del WIP se mantienen; la continuación añade al alcance de archivos existentes NetPlayer, PlayerSyncCallbacks y CampaignSaveRules y corrige el resto indicado por `git diff 98fb336`.

| Área | Nuevos | Modificados |
|---|---|---|
| AI | — | SentinelController |
| Composition | OfflineSaveAdapter | CampaignMenuComposition, OfflineCampaignAdapter, OfflineEquipmentAdapter, OfflineMagnetismComposition, OfflineResourceAdapter, OfflineSimulationDriver, OfflineTargetComposition |
| Contracts | ICampaignPersistentWorld | CampaignPersistentState, CampaignSnapshot, ValidatedInteraction |
| Gameplay | — | EnergyCarry, EquipmentRules, InteractionService, PlayerLife |
| Missions | CampaignPoseRules, CampaignSaveData, CampaignSaveProjection, CampaignSaveSceneConfig, CampaignSaveSession, SafeRestoreProfileData, SaveStation, SaveStationData | CampaignFlow, CampaignSaveContent, CampaignSaveRules, HoldActivation, MissionDirector, MissionObjectives, SaveStationRules |
| Networking/Fusion | NetSaveAdapter | CampaignLoadCycle, FusionCampaignAdapter, NetAbilities, NetEquipmentAdapter, NetHud, NetLife, NetMagnetismWorld, NetMissionState, NetPlayer, NetPlayerEquipment, NetResourceWorld, NetWindWorld, PlayerSyncCallbacks |
| Physics | MagnetismSaveBinding | BodyRecovery, MagnetismRules, MagnetismSimulation, ManipulableBody |
| UI | CampaignSaveFiles, CampaignSaveQueue, CampaignSaveStatusView | CampaignMenuPresentation, CampaignSaveStore, MainMenuController |
| Assets/Tests/EditMode | CampaignSaveProjectionTests, CampaignSaveQueueTests, CampaignSaveSessionTests, D058ManualMenuTests, D058SaveCompositionTests | — |

Informe: `docs/LevelDesign/D-058_B4_PARTE2_INTEGRACION.md`. No se marca Completado; la integración y la evidencia observada corresponden a Claude/QA.

**Montaje real (Claude, 3a2d0b0; revisión Codex APROBADO):** las escenas D058 tienen un único Canvas `HUD` compartido por Offline y Fusion. `HUD/Energia_D058`, `HUD/Inventario_D058` y `HUD/Guardado_D058` son vistas únicas: `OfflineResourceAdapter/OfflineEquipmentAdapter/OfflineSaveAdapter` y `NetHud._energy/_inventory/_saves` apuntan a la misma vista. No existen copias bajo `HUD_Red`; no duplicarlas.
