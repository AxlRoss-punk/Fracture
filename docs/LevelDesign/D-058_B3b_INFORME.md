**D-058-B3b — Parte 2 de B3: composición de armas e inventario**

Base `6092e32`, rama `codex/D058-B3b`, worktree `.worktrees/codex`.
Estado: **En revisión — No verificado en Unity**.

Leídos AGENTS.md, §1, §2, §6 y §13 de la especificación, B3a_ENGANCHES, B2_INFORME, B1_INFORME y los scripts implicados. Se aplicó la guía Unity/uGUI y se consultó la documentación TMP local (`com.unity.ugui/Documentation~/TextMeshPro/index.md`). No se abrió el Editor ni se modificaron escenas, prefabs, SO, metadatos, paquetes, registros o archivos de guardado.

**Resultado**

- Equipment se activa exclusivamente en D058 con `BossPermissions | Energy | Equipment`. Configuración incompleta, censo incorrecto, firma de recetas distinta, presupuesto ausente o avatar sin el componente requerido cierran el arranque. Con Equipment activo, un resolvedor ausente rechaza el cobro. Legacy y D058 sin Equipment mantienen las rutas anteriores.
- `EquipmentRules` es la autoridad pura compartida por Offline y Fusion. Conserva inventario real entre niveles, incluidas partes incompletas, y utiliza el ensamblaje de B3a; nunca entrega equipo por llegar a N2/N3. Una partida nueva elimina la memoria de la anterior. Los permisos proceden de B1.
- Selección personal: 0 inicial, 1/2 Empuje/Gravedad, 3/4 Magnetismo positivo/negativo, 5 Viento. La selección equipa la especializada poseída; V alterna, con secuencia deduplicada, y Tab abre/cierra el inventario local sin alterar simulación, cursor ni acciones del mundo. El cliente no declara un arma ni un importe. El signo se confirma y replica explícitamente.
- El resolvedor instalado en `AbilityEconomyRules.CostResolver` valida partida, época, jugador, generación de habilidad, actividad, permiso y física confirmada. El cobro existente por `CampaignRuntimePorts.Budget` sigue siendo el único de las cuatro físicas: 8/16/12/20 en especializada y 10/20/15/25 en base. B2 captura el coste al reservar, confirma tras el efecto y cancela ante rechazo; V o un ensamblaje posterior no recalculan reservas en vuelo. No cambian fuerzas, alcance, trayectorias, duración ni cupos.
- E pasa por el primer sólido y el alcance de `InteractionService` y exige flanco nuevo. La parte valida identidad/generación observadas; el dominio valida generación de interacción, actividad y contexto. Las generaciones de interacción y habilidad son independientes. Una recogida disputada tiene un ganador. En Equipment, Offline resuelve selección, E y habilidades; Fusion conserva el orden de B2 por jugador antes de los efectos. R completo se arbitra previamente.
- El host replica una foto coherente mediante `NetworkArray<byte>` de 246 bytes: las nueve identidades, estados, generaciones, ubicaciones, armas, granada y revisión del codec B3a, con RunId y época explícitos. No hay RPC de inventario ni NetworkObject por parte. `WeaponInventoryReplica` reconstruye la entrada tardía desde la foto vigente; el adaptador exige la época actual antes de aplicarla. `NetPlayerEquipment` replica selección personal con jugador implícito en el avatar, generación, revisión, signo, partida y época. La réplica personal descarta sobres antiguos.
- Recursos personales y selección se derivan de la misma autoridad, también después de resolver derribos. El HUD del inventario se enlaza por eventos y se vuelve a enlazar si cambia la generación o el dominio. Las invitaciones de E dicen «Parte ID», sin anunciar concesión de físicas.
- La invalidación de época rechaza escritores/contextos anteriores. `OfflineEquipmentAdapter.RestoreEquipment(snapshot)` y `NetMissionState.Equipment.RestoreEquipment(snapshot)` exigen admisión cerrada y época nueva. Reconstruyen inventario y selección segura; al reabrir se valida contra permisos y propiedad actuales. Estas son APIs para el enlace posterior con B4, sin introducir otro formato de guardado ni completar B4b.
- Granada: §6 usa su representación en inventario; §13 asigna su mecánica a B6. Este bloque conserva los campos y la presentación de B3a, sin fabricar, lanzar, consumir ni recuperar partes reservadas.

**Archivos de entrega: 27 C# y este informe**

Todos los nombres siguientes llevan `.cs`, desde `Assets/01_Scripts/`, salvo la fila de pruebas.

| Área | Modificados (15) |
|---|---|
| Composition | OfflineHudComposition, OfflineResourceAdapter, OfflineSimulationDriver |
| Contracts | PlayerInputFrame |
| Gameplay | AbilityEconomyRules, PlayerInputReader, WeaponProfileData |
| Networking/Fusion | FusionCampaignAdapter, NetAbilities, NetHud, NetInputMapper, NetMissionState, NetPlayerInput, NetResourceWorld, PlayerSyncCallbacks |

| Área | Nuevos (12) |
|---|---|
| Composition | OfflineEquipmentAdapter |
| Contracts | WeaponSelectionReplica |
| Gameplay | EquipmentCarry, EquipmentRules, EquipmentSceneConfig, WeaponPartPickup |
| Networking/Fusion | NetEquipmentAdapter, NetPlayerEquipment |
| Assets/Tests/EditMode | D058EquipmentCompositionTests, EquipmentNetworkInputTests, EquipmentReplicaTests, EquipmentRulesTests |

Listado de rutas: `Temp/D058-B3b-check/archivos.txt`. Claude debe importar los doce scripts nuevos y versionar sus `.meta` antes de conectarlos.

**Montaje exacto de Claude**

Aplicar solamente a `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`, `N2_CampoMagnetico_D058.unity` y `N3_AccesoNucleo_D058.unity`.

1. Crear `WeaponRecipeData_D058_B3` (`WeaponRecipeData`) con las tres recetas iniciales de B3a, y `WeaponProfileData_D058_B3` (`WeaponProfileData`) con `_consumptionMultiplier=0.8`. Son compartidos por los tres niveles y las dos composiciones; no requieren una variante por rol.
2. En `Config_D058`, fuera de las raíces Offline/Fusion, añadir **un** `EquipmentSceneConfig`. Asignar `_recipes=WeaponRecipeData_D058_B3`, `_profile=WeaponProfileData_D058_B3`, `_level` al nivel de la escena y `_parts` a sus tres componentes `WeaponPartPickup`.
3. Crear la raíz común `Partes_D058`. Reutilizar las visuales/ubicaciones de las piezas anteriores cuando corresponda, trasladarlas/renombrarlas a los nombres de la tabla y reemplazar su `DevicePiecePickup` por `WeaponPartPickup`. Ningún DevicePiecePickup activo puede quedar en estas variantes; tampoco otra parte activa fuera del censo de tres. Conservar DeviceAssemblySceneConfig y sus referencias de datos utilizadas por los bindings anteriores; el driver y el estado de misión dejan de escribir su progresión en Equipment.

| Escena | Objeto bajo Partes_D058 / _partId | Reto de §6 que Claude conserva o monta |
|---|---|---|
| N1_Experimento_D058 | Parte_1001 / 1001 | A: conservar ambas rutas elevadas; recoger no concede Empuje. |
| N1_Experimento_D058 | Parte_1002 / 1002 | Conservar barrera del jefe y despeje de escalera. |
| N1_Experimento_D058 | Parte_1003 / 1003 | Z2: cuerpo que libera una escalera estática con Gravedad. |
| N2_CampoMagnetico_D058 | Parte_2001 / 2001 | Conservar elevación y extracción del cuerpo retenido por el reborde. |
| N2_CampoMagnetico_D058 | Parte_2002 / 2002 | Desplazamiento magnético hacia cuna lateral. |
| N2_CampoMagnetico_D058 | Parte_2003 / 2003 | Z3: cobertura y despeje físico. |
| N3_AccesoNucleo_D058 | Parte_3001 / 3001 | Conservar reto de rampa D-053. |
| N3_AccesoNucleo_D058 | Parte_3002 / 3002 | Despeje con Viento antes de C3. |
| N3_AccesoNucleo_D058 | Parte_3003 / 3003 | Apoyo estático en antecámara anterior a NEXUS. |

En cada raíz `Parte_ID`, asignar `_catalog=WeaponRecipeData_D058_B3`, `_partId=ID` y `_visible=Parte_ID/Visible`. Mantener activos raíz y componente. `Visible` contiene malla y collider **sólido** habilitado, sin Rigidbody; no dejar colliders de recogida fuera del hijo que se oculta. Incluir su capa en las máscaras de ambos RaycastInteractionWorld. El sistema establece generación desde la foto; no configurar un número manual ni añadir partes al registro de cuerpos/actores. Los IDs de partes no sustituyen los EntityId de Centinelas ni los CatalogId de cajas. Ubicación 0 sigue significando sin banco B6, no una pose de recuperación certificada.

4. En `Jugador`, el mismo objeto que contiene `OfflineSimulationDriver` y `OfflineResourceAdapter` en la base B2, añadir `OfflineEquipmentAdapter` activo. Asignar `_hud` a `HUD/Inventario_D058`. El driver inicializa B2, B1 y después Equipment, y conduce los pasos; no agregar otro reloj.
5. Crear `HUD/Inventario_D058` con `InventoryView`. Hijos `Seleccion` (TMP, siempre visible) y `Detalles` (CanvasGroup) con `Texto` (TMP). Asignar `_selectedText=Seleccion`, `_inventoryText=Detalles/Texto`, `_details=Detalles`; mantener activa toda la jerarquía. Valores iniciales de CanvasGroup: alpha 0, interactable false, blocksRaycasts false; TMP sin raycastTarget. La vista B3a muestra tres contadores, instalada/reservas, granada y selección. Revisar legibilidad junto a Energia_D058 y al HUD existente en la resolución de build.
6. En `HUD_Red`, crear otra `Inventario_D058` idéntica con referencias propias y asignarla a `NetHud._inventory`. El adaptador de entrada de Fusion conecta Tab al HUD local y NetHud enlaza inventario de misión y selección del avatar local. No añadir PlayerInputReader al panel ni un controlador de pausa.
7. En `Assets/02_Prefabs/D058/Avatar_Red_D058_B2.prefab`, añadir `NetPlayerEquipment` **al mismo NetworkObject** de NetPlayer/NetAbilities/NetPlayerResources. En `Mision_Estado_Red_D058_B2.prefab`, `Mision_Estado_Red_N2_D058_B2.prefab` y `Mision_Estado_Red_N3_D058_B2.prefab`, añadir `NetEquipmentAdapter` **al mismo NetworkObject** de NetMissionState/NetResourceWorld. Componentes activos; sin referencias serializadas nuevas. Conservar nombres, referencias y componentes B1/B2 de estas variantes. No crear un segundo estado de misión ni cambiar slots legacy. Reimportar/weavear y actualizar el registro de prefabs de Fusion.
8. En el SO D058 referenciado por `Config_D058/CampaignFeatureSceneConfig`, conservar `ContentVersion=D058.1`, capacidades 9/3/1/2/8, y poner `Systems=BossPermissions | Energy | Equipment` (=7). Grenades y ManualSaves siguen apagados hasta sus enlaces propios.

Firmas del perfil:

- `parts = recipes = WeaponRecipeData_D058_B3.CreateCatalog().Signature = 7770595672249813719`.
- `WeaponProfileData_D058_B3.CreateProfile().Signature = 18172165966178395960` para ×0,8; no usar este número como firma compartida completa.
- Capturar **S_B2**, el valor `shared-rules` B1+B2 vigente antes de reemplazarlo, y escribir `shared-rules = WeaponProfileData_D058_B3.CombineSignature(S_B2, WeaponRecipeData_D058_B3)`. S_B2 conserva el balance energético y los tres catálogos reales 581/582/583 además de B1. El número final depende de esa firma montada; este encargo no leyó los SO ni inventa su valor. Recalcular desde las fuentes cuando cambie algún balance, evitando volver a componer sobre un valor que ya incluya B3.
- Fijar `CampaignData D058.NetworkContentVersion = D058.1-B3b.1` y actualizar sus referencias de conexión. Cambian entrada y esquema Networked; reconstruir host y cliente con los mismos datos. El token existente ya incorpora el perfil completo.

**Evidencia y pendientes**

- Compilación C# externa de 13 ensamblados: cero errores, 129 advertencias de APIs obsoletas en el código existente, ninguna en archivos nuevos. No ejecuta importación, weaver ni build. Script y log: `Temp/D058-B3b-check/Compile.ps1`, `compilacion.log`.
- 282 casos NUnit ejecutados por reflexión fuera de Unity: 23 nuevos y 259 de regresión, cero fallos. Cubren costes de las cuatro físicas, reservas en vuelo, signo, dos selecciones personales, generaciones independientes, un ganador, permisos tardíos, herencia, restauración, retirada de permiso, deduplicación, réplica y transporte de V. Script de arnés y resultado: `Temp/D058-B3b-check/PureRunner.cs`, `pruebas-puras.log`. No son resultados del runner EditMode de Unity.
- Siete casos nuevos de composición **compilados, no ejecutados** en `D058EquipmentCompositionTests`: rayo real y ocultación del sólido, oclusión, enlace real de resolvedor/HUD/Tab sin pausa ni cursor, restauración y nuevo origen personal, censo inválido/pieza legacy, firmas SO y D058 sin Equipment.
- Pendiente de Claude: importar/versionar `.meta`, montar SO/partes/HUD/prefabs, ejecutar EditMode real y comprobar consola/weaving; Offline, host y cliente recogiendo/ensamblando cada receta; V y 0–5 con los cuatro consumos; E/Fire simultáneos; disputa de última parte; entrada tardía con cero/dos/tres partes; transición con arma anterior incompleta; derribo/restauración sin acciones de época/generación antiguas; legibilidad del HUD; recorridos de los nueve retos sin cambios de trayectorias y humo Legacy/D058 sin Equipment. La accesibilidad y las poses de la tabla requieren observación en Editor/build.

No se marca Completado. Los archivos FBX/JPG de `_TripoRevision/M3` y `M4` ya aparecían como modificados al comprobar el worktree con el filtro LFS desactivado; no se han tocado ni forman parte de esta entrega.

Revisado el diff completo y el contenido de los archivos nuevos; `git diff --check` y la comprobación de espacios finales pasan. No se pudo preparar commit: `git add` rechazó crear `D:/RV/Fracture/.git/worktrees/codex/index.lock` por permisos. Los 28 archivos de entrega permanecen sin commit. Mensaje previsto: `feat(D-058-B3b): conecta armas e inventario en Offline y Fusion`.
