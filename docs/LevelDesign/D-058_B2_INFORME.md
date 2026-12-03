**D-058 · B2 — Energía, recargas y objetos frágiles**

Base: `ff0c438e4db4f172347734a698fd14ab97849598`, rama `codex/D058-B2`.
Estado: **En revisión — No verificado en Unity**.

Se leyeron AGENTS.md, las secciones 1, 2, 5 y 13 y la tabla de integración de la especificación, B1.md (desde la carpeta principal, al no existir en el worktree), D-058_B1_INFORME.md, D-058_B3a_ENGANCHES.md y los scripts afectados. Se aplicó la skill local de Unity; su flujo de Editor/Netcode de Unity no sustituye las restricciones de este proyecto: no se abrió el Editor, no se cambiaron paquetes ni se usó otra red que Fusion. No se editaron escenas, prefabs, assets, metadatos, registros ni contratos de guardado.

**Comportamiento**

- Solo `CampaignRuleset.D058` con `CampaignSystems.Energy` instala el dominio energético. Configuración incompleta bloquea el arranque. Legacy y D058 sin Energy conservan sus presupuestos anteriores. `AbilityService` ya reservaba/confirmaba/cancelaba desde B0: no fue necesario modificarlo.
- Capacidad/inicio 100; Empuje 10, Gravedad 20, carga magnética/adhesión aceptada 15 y Viento 25. El disparo base B1 sigue gratis y no desplaza la demora de regeneración. Retirar carga y Backspace siguen gratis. Los efectos activos no cobran por tick.
- La reserva retiene capacidad y captura coste y tiempo, sin publicar un gasto hasta confirmar. Los rechazos y excepciones cancelan; duplicados, generaciones antiguas, otra partida y épocas cerradas no cobran. Cambiar el resolvedor o la selección después de reservar no recalcula el importe. Magnetismo y Viento reservan después de validar objetivo, inmunidad, recarga y cupos.
- Regeneración de 5/s, a partir de 3 s desde el último gasto, hasta 40. Integra intervalos en doble precisión; suspende sin acumular recuperación pendiente mientras el jugador no puede actuar. Incluye derribo, preparación de escena, recuperación y victoria. El presupuesto 40 paga Gravedad+Empuje, Gravedad+Magnetismo y Magnetismo+Viento; la aceptación temporal de los encuentros reales sigue pendiente de QA.
- La actividad energética tiene su propio evento y estado replicado: suspender por carga o victoria no escribe salud cero. Hasta B5, la salud representa el modelo binario de PlayerLife (1/0); B2 no añade daño ni un balance de salud.
- E usa el primer sólido del rayo autoritativo, alcance del servicio y flanco nuevo. A capacidad no consume la cápsula. Cada recogida tiene un único ganador. La recarga personal es de hasta +25, limitada a capacidad.
- Cada frágil estático libera una sola cápsula: disparo base válido o impacto ambiental >=20 N·s. La rotura no llama a neutralización ni concede daño. Las colisiones solo acumulan evidencia; el conductor la consume dentro del paso. El collider y la visual intacta desaparecen al publicar la rotura; la cápsula vive en otra raíz.
- Cada neutralización confirmada del controlador recompensa +20 a cada jugador presente, incluido el compañero derribado, una sola vez. No requiere atribución de último golpe. Una entrada tardía no repite la recompensa. El host elimina participantes retirados antes de repartir.
- La memoria de la partida conserva energía y demora restante por plaza personal, y roturas, cápsulas y recompensas por nivel. En cooperativo las dos plazas son anfitrión y compañero: sustituir/reconectar el compañero hereda el presupuesto de esa plaza, sin rellenado gratuito. No se pretende autenticar una identidad de cuenta que el juego todavía no tiene.
- Backspace, recuperación local de cajas y reentrada no restauran consumos. Una restauración completa corresponde a B4 y exige cerrar admisión e invalidar época antes de aplicar las APIs de abajo. No se añadió otro formato de guardado.
- Offline usa el reloj del driver. Fusion usa exclusivamente el host y propiedades Networked para recursos personales y máscaras del mundo. NetResourceWorld cierra entradas en IAfterTick a orden -150; después siguen Viento (-100), Magnetismo (-50) y NetMissionState. R completo se arbitra antes de las acciones de B2. Las entradas se ordenan por PlayerId, y E se procesa antes de Fire dentro de la entrada personal. Los clientes presentan fotos, nunca recogen ni simulan rotura.
- Réplica de mundo: valida máscara/catálogo, revisión y época, e impide recuperar consumidos en la misma época. La entrada tardía reconstruye la foto actual. La firma combinada incluye balance y los tres catálogos, además de la firma de los otros sistemas.
- HUD personal por eventos: barra, coste confirmado, estado de regeneración, falta de energía y valor de la cápsula en E. Permiso bloqueado tiene prioridad sobre recarga; la falta de energía se muestra cuando la ranura está lista. Magnetismo y Viento conservan su presentación de cupos y recarga.

**Archivos de entrega**

Todos los nombres de las tablas llevan extensión `.cs` y parten de `Assets/01_Scripts/`, salvo la fila de pruebas.

| Área | Modificados (23) |
|---|---|
| Composition | OfflineHudComposition, OfflineMagnetismComposition, OfflineSimulationDriver, OfflineWindComposition |
| Contracts | InteractionResult, MagnetismState, WindState |
| Networking/Fusion | FusionCampaignAdapter, NetAbilities, NetHud, NetMagnetismWorld, NetMissionState, NetWindWorld |
| Physics | BaseShotWorld, MagnetismRules, WindRules, WindSimulation |
| UI | AbilitySlotView, HudPresentation, HudPresenter, MagnetismHudView, WindHudView, WindPresentation |

| Área | Nuevos (23) |
|---|---|
| Composition | OfflineResourceAdapter |
| Contracts | EnergyContracts |
| Gameplay | AbilityEconomyRules, EnergyCarry, EnergyData, EnergyPickup, EnergyPickupRules, EnergyRules, EnergySceneConfig, EnergyWorldData, EnergyWorldReplica |
| Networking/Fusion | NetPlayerResources, NetResourceWorld |
| Physics | BreakableProp, BreakableRules, BreakableSceneConfig |
| UI | EnergyHudView |
| Assets/Tests/EditMode | D058EnergyTestData, EnergyRulesTests, EnergyPickupRulesTests, EnergyAbilityAdmissionTests, EnergyWorldReplicaTests, D058EnergyCompositionTests |

Este informe es el único Markdown nuevo: 46 C# y un informe. Los archivos temporales de verificación no forman parte de la entrega. Claude importa los nuevos scripts y versiona sus `.meta` antes de enlazarlos.

**Montaje exacto para Claude**

Aplicar únicamente a:

- `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`.
- `Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity`.
- `Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity`.

1. Crear `EnergyData_D058_B2` con los valores iniciales de §5: `_capacity=100`, `_initial=100`, `_push=10`, `_gravity=20`, `_magnetism=15`, `_wind=25`, `_capsule=25`, `_neutralization=20`, `_delay=3`, `_rate=5`, `_ceiling=40`, `_breakImpulse=20`.
2. Crear `EnergyWorldData_N1_D058_B2`, `EnergyWorldData_N2_D058_B2` y `EnergyWorldData_N3_D058_B2`, con `_level` N1/N2/N3. Cada SO contiene estas diez filas. En la tabla, P vale 581 para N1, 582 para N2 y 583 para N3; por ejemplo P001 es 581001 en N1. Los números son identidades estables, no índices ni NetworkId.

| ID | Kind | ReleasedBy | Objeto de escena |
|---|---|---|---|
| P001 | Capsule | 0 | Capsula_Inicio |
| P002 | Capsule | 0 | Capsula_AntesCombinacion |
| P003 | Capsule | 0 | Capsula_EstacionAvanzada |
| P004 | Capsule | 0 | Capsula_RutaAlternativa |
| P101 | Breakable | 0 | Fragil_01 |
| P102 | Breakable | 0 | Fragil_02 |
| P103 | Breakable | 0 | Fragil_03 |
| P201 | Capsule | P101 | Capsula_Fragil_01 |
| P202 | Capsule | P102 | Capsula_Fragil_02 |
| P203 | Capsule | P103 | Capsula_Fragil_03 |

3. Fuera de las raíces Offline/Fusion, crear un objeto activo `Recargas_D058`, con `EnergySceneConfig` y `BreakableSceneConfig`. Asignar `_data` al SO común, `_catalog` al SO del nivel, `_capsules` a las siete cápsulas y `_props` a los tres frágiles. Los arrays pueden reordenarse: el enlace utiliza el ID, no la posición. El catálogo debe corresponder al nivel de BossUnlockSceneConfig.
4. Bajo `Recargas_D058`, crear los siete objetos Capsule de la tabla. Cada raíz permanece activa y lleva `EnergyPickup`: `_catalog` al SO del nivel y `_catalogId` al ID de la fila. Hijo `Visible` con la visual y un BoxCollider sólido pequeño (inicio sugerido 0,3 m por lado), sin Rigidbody; asignarlo a `_visible`. Las tres cápsulas liberadas usan raíces separadas de `Fragil_XX/Intacto` y comienzan con `Visible` inactivo. Mantener activos los siete componentes y todas las raíces para poder restaurar/presentar. El sistema decide disponibilidad desde la foto.
5. Crear `Fragil_01..03`, con `BreakableProp` y `_catalogId=P101..P103`. Rigidbody en la raíz: `isKinematic=true`, `useGravity=false`; sin ManipulableBody ni interfaces de enemigo. Hijo `Intacto` con malla y BoxCollider **sólido**, asignado a `_intact`. El componente en el Rigidbody recibe OnCollisionEnter del collider hijo. No añadir estos estáticos al registro de cuerpos manipulables, a `_initialBodies` ni a `_bodyTemplates`: así no cambian los IDs de B1. Situar cada `Capsula_Fragil_XX` junto al correspondiente frágil, con su collider fuera de `Intacto` y del suelo, a alcance E tras romperlo. No hace falta un prefab ni un NetworkObject por cápsula o frágil.
6. Ubicación funcional de las cuatro cápsulas sueltas en cada escena (todas por rutas transitables sin gasto, fuera de columnas de caída, puertas y pasos obligatorios):

| Escena | Capsula_Inicio | Capsula_AntesCombinacion | Capsula_EstacionAvanzada | Capsula_RutaAlternativa |
|---|---|---|---|---|
| N1_Experimento_D058 | Junto a Checkpoint_Inicio | Antes del acceso a B/Barrera_SalaB | Junto a la futura estación avanzada; usar Checkpoint_Norte mientras se monta B4 | En la ruta accesible a Trampa_B, sin ocupar su peso, pulsador ni plataforma |
| N2_CampoMagnetico_D058 | En el suelo de entrada de Z1, accesible antes de Guardian | Antes de N2-R1 | Junto a la estación avanzada | Desvío accesible sin Magnetismo, fuera de la compuerta del receptor |
| N3_AccesoNucleo_D058 | En el suelo de entrada de Z1, fuera de la patrulla de Centinela_Z1 | Antes de C3 | Junto a la estación avanzada | Antes del acceso a NEXUS |

Colocar `Fragil_01` junto al área de inicio, `Fragil_02` en una ruta alternativa y `Fragil_03` junto al área de la estación avanzada, visibles y alcanzables por el disparo gratuito desde suelo seguro. Estos son puntos de montaje por función y nombre; no son coordenadas ni evidencia de accesibilidad observada. Claude debe ajustar las poses sobre la geometría real y comprobarlas en Editor. Hay cuatro cápsulas sueltas y tres frágiles por nivel, además de sus tres cápsulas liberadas.

7. En el objeto existente `Sistemas_Offline` que contiene OfflineSimulationDriver, añadir `OfflineResourceAdapter`, activo. El driver lo inicializa y avanza; no añadir otro reloj. En `HUD`, crear `Energia_D058` con EnergyHudView, Image de barra Filled/Horizontal y TMP_Text; asignar `_bar` y `_text`. `_slots` referencia Empuje/Gravedad y las ranuras adicionales si existen; enlazar `_magnetism` y `_wind` a las vistas de ese mismo HUD. Asignar esta vista a `_hud` del adaptador. No consultar entrada desde la vista.
8. Crear o actualizar variantes D058 de prefabs con nombres `Avatar_Red_D058_B2` y `Mision_Estado_Red_D058_B2`, conservando todos los componentes/referencias de las variantes B1. Añadir `NetPlayerResources` al mismo NetworkObject del avatar que NetPlayer/NetAbilities/NetLife; añadir `NetResourceWorld` al mismo NetworkObject que NetMissionState. Ambos activos y sin campos serializados nuevos que rellenar. Asignar estas variantes exclusivamente a los slots de avatar y estado de misión de la composición/gateway D058. No tocar los slots legacy. No añadir NetResourceWorld a un segundo NetworkObject ni instanciar otro estado de misión.
9. En `HUD_Red`, crear otra vista `Energia_D058` con la misma estructura y sus propias referencias a ranuras/MagnetismHudView/WindHudView. Asignarla a `_energy` de NetHud. NetHud enlaza NetPlayerResources del avatar local y su coste confirmado. Incluir los sólidos de cápsulas/frágiles en las máscaras de BaseShotWorld y de ambos RaycastInteractionWorld; conservar exclusiones de jugador y triggers. No usar un trigger para E ni para la superficie de impacto del frágil.
10. Perfil D058: conservar ContentVersion `D058.1`, activar `BossPermissions | Energy` (=3) y mantener apagados los sistemas aún no integrados. Mantener las firmas reales de `parts` y `recipes`. Calcular `shared-rules` con `EnergyData_D058_B2.CombineSignature(firmaCompartidaB1, catalogoN1, catalogoN2, catalogoN3)`; conservar como entrada la firma de los otros sistemas y no sustituirla por el balance energético aislado. Si se integra otro bloque después, recomponer la firma incluyendo sus datos reales.
11. Establecer `NetworkContentVersion = D058.1-B2.1` en el catálogo CampaignData D058 y todas sus referencias de conexión. Reimportar/weavear las variantes y los prefabs que llevan NetAbilities, NetWindWorld y NetMagnetismWorld; registrar las nuevas variantes en Fusion. El esquema Networked cambió: reconstruir host y cliente con el mismo contenido y datos. Conservar separado el paquete D-053 y los catálogos/escenas legacy.

**Enganches para B3 y B4**

- `CampaignRuntimePorts.Budget` ya expone IActionBudget. El dominio concreto es `OfflineResourceAdapter.Budget` o `NetMissionState.Resources.Budget`, de tipo AbilityEconomyRules. B3 instala un único `IAbilityCostResolver` en `CostResolver` y mantiene el cobro existente en las cuatro rutas. El resolvedor recibe contexto, física e importe base: debe consultar selección confirmada, permisos e inventario del actor y verificar jugador/generación/física. Nunca toma arma ni precio del cliente. La reserva captura el importe; Commit no vuelve a consultarlo. La selección personal de EnergyRules debe derivarse de la misma autoridad que WeaponSelectionSnapshot cuando B3 se conecte.
- No volver a cobrar en NetAbilities ni en los callbacks de resultado. El disparo inicial no pasa por un consumo. Remove/Reset tampoco deben reservar como Charge. Los efectos activos no consultan el presupuesto por tick.
- B4: capturar PlayerResourceSnapshot por los puertos y EnergyPickupRules.Snapshot/RewardedActors. Primero cerrar admisión con época nueva; después `OfflineResourceAdapter.RestoreResources(energy, delayRemaining, world, rewardedActors, now)`, o en host `NetMissionState.Resources.RestorePersonal(player, energy, delayRemaining, now)` por cada jugador y `RestoreWorld(world, rewardedActors)`. Aplicar también las poses/progresión del resto del mundo antes de reabrir mediante B0. El tiempo de demora es relativo al reloj de destino. No aplicar solo máscaras sin sus IDs/catálogo ni usar una época antigua. B4 debe validar/preparar el conjunto antes de aplicar; estas APIs no constituyen por sí solas una transacción de guardado completa.

**Evidencia y pendientes**

- Compilación externa de los 13 ensamblados (producción, Offline, Fusion, QA, EditMode, Networking y PlayMode): cero errores. Log y script en `Temp/D058-B2-check/`. No ejecuta importación ni weaver y no es una build.
- 256 casos NUnit ejecutados por reflexión fuera de Unity, cero fallos: 35 casos nuevos y 221 de regresión. Incluye economía, cápsulas, neutralización, presupuesto de combinaciones, Magnetismo/adhesión, Viento, réplica, B0/B1 e inventario B3a. Log: `Temp/D058-B2-check/pruebas-puras.log`.
- `D058EnergyCompositionTests` añade seis casos compilados, pendientes de ejecutar en EditMode: rayos/E a capacidad y tras gasto, oclusión, disparo gratuito sobre frágil real, restauración tras invalidación, rechazo/aceptación con AbilityService y presupuesto real, y firma canónica de SO. No se presentan como ejecutados.
- Durante la preparación del arnés externo se descartó una ejecución que intentaba invocar casos de motor y no convertía algunos argumentos numéricos de NUnit. Se corrigió el arnés y se ejecutó la lista pura explícita anterior; no se cambiaron pruebas para ocultar fallos del juego.
- Pendiente de Claude/QA: importar scripts y `.meta`; ejecutar EditMode real completo; revisar consola y weaving; montar/certificar posiciones y HUD; agotar recursos antes de B/N2-R1/C3/NEXUS y resolver después de regenerar; cliente que recoge y dispara; última cápsula con dos operadores; impactos 19,9/20 N·s; entrada tardía y reconexión sin rellenado; derribo/victoria/carga sin regeneración; Backspace y retorno de cajas sin recuperación de consumidos; humo legacy. No hay evidencia de Fusion conectado ni de recorrido real desde 40.

No se ha marcado B2 Completado. La integración, el montaje y la certificación en Unity corresponden a Claude/QA.

`git diff --check` pasó; también se comprobaron espacios finales de los archivos nuevos. No se pudo preparar el commit: `git add` rechazó crear `D:/RV/Fracture/.git/worktrees/codex/index.lock` por permisos. Los 47 archivos de las tablas permanecen sin commit. Lista completa de rutas: `Temp/D058-B2-check/archivos.txt`. Mensaje previsto: `feat(D-058-B2): implementa energía, recargas y objetos frágiles`.
