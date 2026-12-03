# D-058-B5 — Salud, vidas, derribo, R y game over

Base y HEAD: `8c97d02`, rama `codex/D058-B5`, worktree `codex-arn`. Entrega **sin commit**.
Estado: **En revisión — No verificado en Unity**.

Se implementó §8 de `D-058_ESPECIFICACION.md` sobre los puertos B4b y la integración B4c. No se abrió el Editor ni se modificaron escenas, prefabs, SO, `.meta`, paquetes o registros. El perfil versionado sigue en Systems=39; Claude activa Health al terminar el montaje siguiente.

**Comportamiento entregado**

- `PlayerHealthRules` decide el daño exclusivamente del jugador. Captura: 25 cada 1,25 s por jugador, incluso alternando Centinelas; invulnerabilidad común de 1 s. El adaptador conserva `CanCatchTarget`: estado, distancia, altura, oclusión y aturdimiento. Contacto explícito: datos propios. Vacío/fuera del volumen jugable: letal, también con gracia. No hay regeneración de salud ni curación por cápsulas. El disparo base conserva su aturdimiento, sin daño directo a enemigos.
- `PlayerLife` conserva estado, generación, plazo y reaparición. En Fusion se evalúa primero el daño de todos, después la decisión colectiva y finalmente las reapariciones individuales. Uno derribado con otro activo reaparece tras 1,5 s en su checkpoint, con 50 de salud, energía conservada y 3 s de gracia. La desconexión del único compañero activo provoca una sola decisión común; no se cuenta como activo un avatar desconectado o todavía no preparado.
- `CampaignLivesRules` y `CampaignRecoveryRules` comparten el cobro Offline/Fusion. `CampaignRecoveryTransaction` llama `PersistRun` una vez por RecoveryId y espera su confirmación durable antes de pedir la restauración. La revisión vigente impide recuperar vidas de una foto antigua. No se procesan acciones, reapariciones individuales ni admisiones durante la recuperación colectiva.
- R corto exige soltar entre 1,5 y 4 s. Recoloca sin curar ni recargar; no adelanta un derribo. R completo conserva prioridad antes de las acciones/victoria, cuesta una vida y restaura la entrada del nivel actual. Pulsar R durante el aviso de victoria conserva el mismo coste. Loading no admite otra recuperación y la llegada exige soltar R mediante el filtro compartido.
- La sesión captura la entrada de cada nivel antes de admitir sus acciones. Cada guardado incluye la entrada correspondiente a su nivel, además de la estación. R completo pierde los permisos, partes, armas y recursos posteriores a esa entrada; la muerte colectiva conserva el destino de estación confirmado. Ambas recuperaciones completas restauran salud 100. La reserva de salud por rol evita curar al cambiar de nivel o reconectar; la generación del rol aumenta al recrear su avatar.
- Game over cobra la última vida y encola inmediatamente una nueva N1 con otra identidad: tres vidas, energía inicial, disparo base, sin permisos ni armas ni partes recogidas. El aviso común de 5 s empieza **después de confirmar durable esa nueva N1**. Luego `RestartAfterGameOver` pasa su misma identidad al flujo de carga existente. Si la aplicación se cerró entre la escritura de la campaña agotada y su reemplazo, el menú B5 publica una nueva N1 antes de ofrecer Continuar; no selecciona el avance agotado.
- Un fallo de escritura deja la recuperación bloqueada y se muestra en el HUD. Los proxies reciben salud, causa, derribo, generación, vidas, RecoveryId, destino y plazo; no crean reglas de salud ni ejecutan reapariciones o escrituras.
- Se mantiene v2 con una extensión opcional `FLE5` para `CampaignSaveDocument.LevelEntry`, protegida por la integridad del registro. Los documentos sin entrada mantienen su codificación anterior. El perfil B5 exige una entrada al continuar; su firma de contenido es nueva. No se convierte un guardado incompatible/corrupto/futuro en una partida nueva. La importación v1 explícita conserva su procedencia y aporta una entrada inicial.

**SO de B5**

Crear en `Assets/_SO/D058/B5/` y compartir las mismas referencias entre menú y N1–N3:

| Asset / tipo | Campos serializados |
|---|---|
| `PlayerHealthData_D058_B5` / `PlayerHealthData` | `_maximum=100`, `_captureDamage=25`, `_captureInterval=1.25`, `_invulnerability=1`, `_individualHealth=50`, `_downedSeconds=1.5`, `_graceSeconds=3`, `_gameOverSeconds=5`. |
| `PlayerHazardData_Contacto_D058_B5` / `PlayerHazardData` | `_lethal=false`, `_damage=25`, `_interval=1`. |
| `PlayerHazardData_Vacio_D058_B5` / `PlayerHazardData` | `_lethal=true`, `_damage=25`, `_interval=1`; la regla de vacío lleva siempre la salud a cero. |

El catálogo de peligros tiene **este orden exacto**: `[Contacto, Vacio]`, incluso en un nivel sin volúmenes de contacto nuevos. Así todas las composiciones firman el mismo balance.

Conservar `Assets/_SO/Gameplay/PlayerLifeData_Default.asset` en `OfflineSimulationDriver._lifeData` y `NetLife._lifeData`: derribo 1,5, gracia 3, mínimo −1, R corto 1,5 y completo 4. Ya contiene esos valores en la base. Las duraciones y umbrales se validan contra Health. Conservar `CampaignSaveData_D058_B4._initialLives=3`; `Campana_D058._restartDuringCountdown=RestartsLevel` (0, valor actual).

**Montaje en las tres escenas D058**

Aplicar a `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`, `N2_CampoMagnetico_D058.unity` y `N3_AccesoNucleo_D058.unity`:

1. En el **`Config_D058` común**, fuera de Offline/Fusion, añadir `PlayerHealthSceneConfig` activo. `_data=PlayerHealthData_D058_B5`; `_hazardCatalog=[Contacto,Vacio]`; `_hazards` contiene todos los `PlayerHazardVolume` de esa escena, una sola vez. No añadir otra configuración bajo una composición. Se rechazan ausencia, duplicación, desactivación, balance sin firma y censos incompletos.
2. Para cada peligro explícito que Claude monte: GameObject común con `PlayerHazardVolume` activo y **BoxCollider propio**, habilitado y `isTrigger=true`. Asignar `_volume` a ese collider, `_data` al SO adecuado y `_id` único positivo. Reservar `585101…` para N1, `585201…` para N2 y `585301…` para N3; numerar solo los volúmenes realmente montados y añadirlos al censo anterior. La consulta usa la caja orientada y escalada real, sin callbacks de daño ni NetworkObject propio. No hace falta Rigidbody.
3. Los fosos, volumen jugable y altura mínima ya conectados a ambos conductores siguen siendo letales. No duplicarlos para hacerlos funcionar. Si no hay otro peligro explícito, `_hazards=[]` es el censo correcto. No convertir ataques, acciones o ciclos de NEXUS en fuentes de daño nuevas. La geometría y ubicación de cualquier peligro añadido requieren la comprobación observada de Claude.
4. En **`Jugador`**, junto a `OfflineSimulationDriver` y `OfflineSaveAdapter`, añadir **`OfflineHealthPresenter`** activo. `_view=HUD/Salud_D058`; `_presenter` al **HudPresenter real ya utilizado** por el HUD Offline. El driver inicializa salud y el presentador; no añadir otro reloj, controlador de vida ni cargador.
5. En el **único Canvas común `HUD`**, crear **`Salud_D058`** con `PlayerHealthView` y un hijo TMP **`Texto`**; asignar `PlayerHealthView._text=Texto`. La vista, el TMP y sus padres deben estar activos. Punto inicial de maquetación: ancla/pivote superior izquierdo, offset `(24,-250)`, tamaño `(1050,260)`, fuente 20, alineación superior izquierda y `raycastTarget=false`; ajustar en Editor para no solapar energía, inventario, guardado u objetivos. Debe caber salud personal, compañero, vidas, causa, destino, aviso de escritura/game over y la advertencia permanente de R.
6. En el **NetHud existente de la escena**, asignar **`_health=HUD/Salud_D058`** y conservar su `_presenter` actual. Offline y Fusion alimentan la misma vista, igual que energía/inventario/guardado en B4c. **No crear un `HUD_Red` duplicado.** El HUD escucha cambios; solo anima el plazo con el reloj del conductor. La composición Fusion rechaza un NetHud/vista/TMP incompleto.
7. Mantener B4: seis estaciones, poses, censos, mecanismos y restauración canónica ya aprobados. La foto de entrada se obtiene de los perfiles S0 existentes, no de una estación adicional ni de coordenadas nuevas en código.

**Prefabs y menú**

- `Assets/02_Prefabs/D058/Avatar_Red_D058_B2.prefab`: mantener sus componentes; `NetLife` añade propiedades Networked de salud y causa. No necesita un componente `NetHealth`. Comprobar `_lifeData=PlayerLifeData_Default` y la configuración existente de NetPlayer/NetAbilities/NetPlayerResources/NetPlayerEquipment.
- `Mision_Estado_Red_D058_B2.prefab`, `Mision_Estado_Red_N2_D058_B2.prefab` y `Mision_Estado_Red_N3_D058_B2.prefab`: mantener el `NetSaveAdapter` del mismo NetworkObject. Sus campos Networked nuevos publican la recuperación; no hay una segunda misión ni un prefab de recuperación. `NetMissionState` y `NetResourceWorld` coordinan la inicialización y el orden del paso.
- En `Menu_Principal`, en el **CampaignMenuComposition existente**, añadir `_health=PlayerHealthData_D058_B5` y `_healthHazards=[Contacto,Vacio]`. Mantener `_features`, `_manualSaves`, `_recipes` y `_campaignData` de B4. Producción conserva `_qaSavePrefix` vacío. Para QA usar un prefijo v2 nuevo aislado, por ejemplo `fracture.campaign.save.v2.qa.D058B5.`, y la clave v1 QA aislada existente; no sobrescribir ni borrar guardados incompatibles para superar la validación.
- Importar/versionar los `.meta` de los **16 C# nuevos** antes de conectar componentes. Reimportar/weavear los prefabs D058 anteriores y actualizar el registro de prefabs; reconstruir host y cliente con el mismo contenido.

**Perfil y protocolo finales**

Solo después de terminar y validar el montaje:

| Campo | Valor objetivo |
|---|---:|
| `CampaignFeatureData_D058._systems` | **55** = BossPermissions + Energy + Equipment + Health + ManualSaves. |
| `ContentVersion` y capacidades | `D058.1`; 9/3/1/2/8. Grenades sigue apagado. |
| `parts`, `recipes` | `7770595672249813719`. |
| Base **S_B4**, leída del perfil en `8c97d02` | `17717294176000733235`. |
| Nuevo catálogo **`health`** | **`9684032936166661994`**. |
| Nuevo **`shared-rules`** | **`1916438074495991792`**. |
| Firma resultante del perfil | **`2624808849089024742`**. |
| `Assets/_SO/Campana/Campana_D058.asset._networkContentVersion` | **`D058.1-B5.1`**. |

Los números corresponden exactamente a los valores de los tres SO y al orden `[Contacto,Vacio]` anteriores, sobre el montaje B4c de esta base. Son resultados calculados, no valores arbitrarios:

- `health = PlayerHealthSceneConfig.CombineSignature(14695981039346656037UL)`.
- `shared-rules = PlayerHealthSceneConfig.CombineSignature(S_B4)`; aplicar B5 una sola vez, sin componer sobre la firma que ya lo incluye.
- Si Claude cambia B4 (poses, censos, perfiles), primero recalcula S_B4 según su informe. Si cambia balance/catálogo B5, recalcula ambos valores. Menú y las tres escenas deben producir el mismo perfil final. Evidencia reproducible en `Temp/D058-B5/Signatures.cs`, `Signatures.rsp` y `firmas.log`.

**Verificación realizada y pendientes**

- Compilación externa Roslyn contra las referencias instaladas de **Unity 6000.5.6f1 y Photon Fusion**: **13 ensamblados, 0 errores, 129 advertencias preexistentes de APIs obsoletas**. Incluye los tres ensamblados de pruebas. Evidencia: `Temp/D058-B5/Compile.ps1` y `compilacion.log`.
- **397 casos NUnit puros pasaron, 0 fallos**, por reflexión fuera de Unity: 44 nuevos B5 y 353 de regresión B0–B4c/disparo/aturdimiento. Cubren simultaneidad, intervalo de captura, gracia, vacío, orden colectivo, desconexión, R/victoria/cargas, vidas históricas, entrada durable, game over repetido, fallo de escritura, cierre entre las dos escrituras, identidad nueva y carga entre niveles con el mismo CampaignLoadCycle. Evidencia: `Temp/D058-B5/RunPure.ps1`, `PureRunner.cs`, `PureRunner.rsp`, `pruebas-puras.log`.
- **16 pruebas nuevas `D058HealthCompositionTests` compiladas, no ejecutadas**. Comprueban resolución Legacy/Health, cierre por configuración incompleta, firma, censos, triggers, caja orientada real, contacto y vacío. Requieren Editor/componentes Unity. Las 397 pruebas anteriores no se presentan como ejecución EditMode ni como una sesión Fusion conectada.
- Revisadas las guías locales Unity/uGUI y las páginas instaladas `TextMeshPro/index.md` y `UIBasicLayout.md`. La maquetación y visibilidad reales quedan pendientes de Editor/build.
- Claude debe ejecutar EditMode completo, consola, weaving y builds; observar Offline/host/cliente: captura con Centinela aturdido y sin aturdir, contacto, vacío durante gracia, derribo individual con energía conservada, dos muertes en el mismo paso, desconexión del único activo, tres pérdidas, R corto a cero, R completo de N2/N3 a su entrada, R en victoria, R mantenida al cargar, rechazo de entrada/reconexión durante recuperación/victoria/Loading, reintegración del compañero y HUD desde ambos roles.
- Observar restauración de N2/N3 hacia una estación de nivel anterior manteniendo el runner; cierre durante el aviso de game over y Continuar a la nueva N1; montaje y restauración de receptor/partes/objetivos B4 sin regresión. Con error de disco debe permanecer bloqueado y mostrar el fallo.

**Archivos de entrega**

41 C#: 16 nuevos y 25 modificados. Rutas relativas a `Assets/01_Scripts/`, salvo pruebas:

| Área | Nuevos | Modificados |
|---|---|---|
| Composition | OfflineHealthPresenter | CampaignMenuComposition, OfflineCampaignAdapter, OfflineResourceAdapter, OfflineSaveAdapter, OfflineSimulationDriver |
| Contracts | PlayerHealthSnapshot, PlayerHealthHudSnapshot | CampaignSaveCodec, CampaignSaveDocument |
| Gameplay | PlayerHealthRules, PlayerHealthData, PlayerHealthCarry, PlayerHealthSceneConfig, PlayerHazardData, PlayerHazardVolume | PlayerLife, RetryHold |
| Missions | CampaignLivesRules, CampaignRecoveryRules, CampaignRecoveryTransaction | CampaignFlow, CampaignSaveProjection, CampaignSaveRules, CampaignSaveSession |
| Networking/Fusion | — | FusionCampaignAdapter, NetHud, NetLife, NetMissionState, NetPlayer, NetResourceWorld, NetSaveAdapter |
| UI | PlayerHealthView | CampaignMenuPresentation, CampaignSaveStore, HudPresenter, PlayerStatusPresentation, PlayerStatusView |
| Assets/Tests/EditMode | PlayerHealthRulesTests, CampaignRecoveryRulesTests, D058HealthCompositionTests | — |

Este informe es nuevo; no modifica `PROGRESO`, checklist ni decisiones. Los scripts y logs de `Temp/D058-B5/` son evidencia local de la comprobación y no se presentan como montaje ni como build del juego.
