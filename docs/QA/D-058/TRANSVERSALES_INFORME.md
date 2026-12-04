# D-058 B8c — Pruebas EditMode transversales

**Estado: En revisión — No verificado en Unity.**

Rama `codex/D058-transversales`. Base y HEAD sin modificar: `062293c3eb48d44267a19fe63ced8969703029bb`, coincidente con `claude/D058` al comenzar. Entrega sin commit.

## Entrega y evidencia

Se añaden **8 C#** en `Assets/Tests/EditMode/` y este informe. Son **15 métodos / 51 casos NUnit nuevos**, todos de lógica pura: sin escenas, GameObjects, ScriptableObjects, Editor ni runner Fusion. No se modificaron producción, pruebas existentes, archivos `D058Qa*`, `tools/Run-D058*`, `D058RivalesGranadaSceneTests.cs`, registros ni metadatos.

- Compilación externa Roslyn con **`-langversion:9.0`**, referencias instaladas de **Unity 6000.5.6f1 y Photon Fusion**: **13 ensamblados, 0 errores, 129 advertencias de APIs obsoletas en archivos existentes**. Tras el último ajuste se recompiló el ensamblado EditMode, también sin errores ni advertencias en los archivos nuevos.
- Ejecución externa por reflexión con NUnit: **51/51 casos nuevos pasan; 304/304 casos existentes de regresión pura pasan; 0 fallos**. No son resultados del runner EditMode de Unity ni de una sesión Fusion conectada.
- Evidencia local: `Temp/D058-transversales-check/Compile.ps1`, `compilacion.log`, `pruebas-compilacion-final.log`, `PureRunner.cs`, `PureRunner.rsp`, `pruebas-puras.log` y `regresion-pura.log`. Los `.rsp` permiten comprobar referencias y versión de lenguaje. Estos artefactos temporales no forman parte de la entrega.
- Revisados el contenido completo de los archivos añadidos, el estado de Git y los espacios finales. No se hizo commit ni integración.

Las fuentes utilizadas son AGENTS.md, §11 de la especificación, los ocho informes B1/B2/B3b/B4 parte 1/B4 parte 2/B5/B6/B7 indicados en el encargo, los contratos solicitados y las pruebas existentes de composición/dominio. La guía local `using-unity/SKILL.md` y su referencia `references/unity-cli/unity-cli.md` se consultaron respetando la prohibición de ejecutar Unity.

## Lista de pruebas nuevas

Todos los archivos de esta tabla están en `Assets/Tests/EditMode/`.

| Archivo | Método | Casos | Evidencia que añade |
|---|---|---:|---|
| `D058ProgressionTests.cs` | `ReorderedBossPhotosCannotReassembleEquipmentRestoredWithoutThePermission` | 1 | Una foto vieja de jefe no reensambla las tres partes restauradas sin permiso; una concesión actual sí lo hace y su duplicado no repite el aviso ni el ensamblaje. |
| | `RepeatedAuthorityRestoresConvergeOnALateReplicaWithoutHistoricalGrantMessages` | 1 | Diez épocas restauradas: réplica convergente, mensajes silenciosos y evidencia ambiental de épocas previas rechazada. |
| `D058EnergyAdmissionTests.cs` | `OldCompletionsCannotReleaseOrChargeNewReservationsWithTheSameSequence` | 2 | Dos jugadores reutilizan secuencia tras restaurar; Commit/Cancel antiguos, en ambos órdenes, no liberan reservas nuevas ni cobran al mundo restaurado. |
| | `ThirdPartAssemblyCannotRetroactivelyDiscountTheActionAlreadyReserved` | 1 | Recogida/ensamblaje entre dos reservas: se cobran 20 antes de montar el arma y 16 después, aunque se confirmen al revés. |
| | `RemovingAndReconnectingARoleCannotCompleteItsPreviousReservationAgainstTheReplacement` | 1 | Retirada y sustitución de rol con reserva pendiente: las terminaciones anteriores no consumen ni liberan capacidad de la nueva fuente. |
| | `RepeatedWorldRestoresKeepRewardConsumptionAndRejectPreviousCapsuleIntents` | 1 | Diez restauraciones del mundo energético, con aplicación repetida: conserva máscaras/recompensas, rechaza intenciones anteriores y permite una recogida nueva con secuencia reiniciada. |
| `D058EquipmentReplicaTests.cs` | `InventoryAndPersonalSelectionConvergeAcrossRestoreInEitherDeliveryOrder` | 6 | Las seis ordenaciones de inventario restaurado, selección restaurada y paquetes antiguos convergen. Mantiene nueve partes, acepta revisiones restauradas inferiores y emite un cambio por fuente. |
| | `OfflineFramesAndPureFusionMappingProduceTheSameSelectionAndCharges` | 5 | Entrada directa frente a `NetInputMapper`/`NetPlayerInput.TrySelection`: cuatro físicas, ambos signos magnéticos, selección especializada, V, V repetida y selección directa; mismas selecciones, inventario y cuatro cobros con importes esperados explícitos. |
| `D058SaveRestoreTests.cs` | `TenRestoresConvergeOnTheStationWithoutRefundingLivesOrApplyingOldOrders` | 2 | Equipos de uno/dos: diez ciclos de codec, sesión, planificación, protocolo B0 y aplicación pura de progresión/equipo/energía/salud. Cancela reservas pendientes, retira órdenes de todas las épocas anteriores, conserva dos vidas, energía por rol y foto durable; restablece selección base, salud y gracia. Offline conserva la reserva ausente del compañero. |
| `D058TeamRecoveryTests.cs` | `ConsecutiveRecoveriesIgnorePreviousWriteCallbacksAndSpendOncePerTeam` | 4 | Uno/dos jugadores, muerte colectiva/R completo: dos recuperaciones sucesivas, un cobro por equipo, fallo/reintento de confirmación y callbacks de la operación anterior incapaces de autorizar la nueva carga. |
| | `GameOverWriteOrderCannotReplaceTheNewRunWithTheExhaustedRun` | 2 | Confirmaciones de pérdida/reemplazo en ambos órdenes, con duplicados/fallos posteriores: mantiene identidad nueva, durabilidad y un único plazo de aviso. |
| `D058GrenadeRecoveryTests.cs` | `PickupCraftAndThrowInTheSameStepNeverDuplicateParts` | 12 | Seis órdenes P/F/G, con granada previamente preparada o sin preparar. Cada caso recorre N1/N2/N3: **36 disputas** de dos jugadores sobre la misma revisión/paso. Comprueba resultados de F/G, nueve identidades únicas, reservas, instalación, explosión única, generaciones/ciclos y réplica mediante codec. |
| | `RepeatedRestoresRetireQueuedPickupCraftAndThrowWhilePreservingBanksAndCycles` | 3 | N1/N2/N3, diez restauraciones tras una explosión: reaplica ciclos sin recolocar, rechaza todas las órdenes previas de recogida/F/G y permite nuevas secuencias bajas al finalizar. |
| | `OfflineAndMappedFusionGrenadeIntentsPreserveChargeAndPolarity` | 6 | N1/N2/N3 y ambos signos: la entrada directa y la traducción pura de F/G generan el mismo inventario y vuelo. N1 elige Gravedad; N2/N3 conservan carga/signo aunque esté seleccionada otra física. |
| `D058CamouflageTests.cs` | `MappedFusionActionsBreakCamouflageExactlyLikeOfflineInput` | 4 | Disparo inicial y lanzamiento rompen el camuflaje; preparar y V lo conservan. Compara las muestras Offline con `NetInputMapper` y el muestreador puro usado en Fusion, paso a paso. |

`D058TransversalTestData.cs` es el octavo C#: acceso por reflexión a los tipos Fusion, comparación completa por codec y un banco de granada con dos jugadores. Su puerto físico determinista solo acepta la salida, mantiene el vuelo y cuenta explosiones; no simula PhysX ni acredita efectos ambientales. Reutiliza `D058EnergyTestData` y `D058EquipmentTestData` sin modificarlos.

## Cobertura existente conservada, sin duplicar

No se crea `D058ActionContextTests.cs`: las 13 variantes de `CampaignActionContextTests`, las 4 de `CampaignInteractionContextTests` y el protocolo de `CampaignRuntimePortsTests` ya comprueban identidad de partida, época, jugador, generaciones, objetivo, cierre y reintento de preparación. Los nuevos ciclos ejercitan esos contratos a través de sus consumidores reales.

Los filtros básicos de revisión/época/generación ya están en `EquipmentReplicaTests`, `WeaponInventoryCodecTests`, `EnergyWorldReplicaTests` y `BossUnlockRulesTests`. En particular, `WeaponInventoryCodecTests.ReplicaPublishesChangesWithSameObtainedCountButDifferentStatesAndLocations` cubre **cambios con igual cantidad de partes**. Se conserva ese caso y se añade la convergencia entre canales después de restaurar.

Tampoco se repiten las fronteras de activación/velocidad/bloqueo de camuflaje, la independencia entre objetivos, los bancos individuales, el doble lanzamiento, la selección personal básica ni los rayos/oclusión/configuración de las suites `D058*CompositionTests`. El nuevo camuflaje cubre exclusivamente la traducción de acciones entre sistemas.

La regresión pura ejecutada comprende 21 suites: contexto/interacción/puertos, jefes, energía/recogida/admisión/réplica, equipo/réplicas/inventario/codec/selección, guardado/validación/sesión/proyección, recuperación, salud, granada y muestreador de camuflaje. Los nombres y conteos por suite están en `regresion-pura.log`.

## Defectos encontrados

**No se han reproducido defectos de producción con estos casos. No hay `Ignore` nuevos ni cambios de producción propuestos.**

La ejecución inicial detectó dos errores del código de pruebas: reflexión ambigua sobre las sobrecargas de `NetworkButtons.IsSet`, y una expectativa que daba por desmontada la granada cuando la recogida había vuelto obsoleta la F pendiente. Se corrigieron las pruebas: selección explícita de la sobrecarga no genérica `IsSet(int)` y conservación de las dos reservas cuando F se rechaza. No se atribuyen estos fallos a producción ni se ocultan mediante `Ignore`.

## Pendiente de Claude/QA

1. Importar los ocho C# nuevos, generar/versionar sus `.meta` y ejecutar los 51 casos en **EditMode real**, además de las regresiones completas. No hay componentes nuevos que conectar en escenas/prefabs.
2. Verificar participantes reales de restauración, cargadores, poses libres, cuerpos, receptores, enemigos, trampas, suscripciones y HUD en ambas composiciones. La prueba pura invoca explícitamente las APIs de aplicación; no certifica el montaje ni el orden de callbacks de los adaptadores de escena.
3. Observar transporte Fusion conectado: captura de revisión/contexto por el cliente, entrega atómica, entrada tardía/reconexión, resimulación y admisión durante recuperación. La paridad aquí cubre el adaptador de entrada puro y las reglas compartidas; no ejecuta `NetworkRunner`, RPC ni propiedades Networked weaveadas.
4. Observar disputas reales de E/F/G, mecha y trayectorias, explosiones con efectos, ocupación/accesibilidad de bancos y ausencia de partes físicas duplicadas en N1/N2/N3. Aquí se prueban las decisiones serializadas del mismo paso, no concurrencia de hilos ni colisiones.
5. Mantener pendientes las pruebas de disco/cierre de proceso, game over visible, campaña completa, dos equipos y FPS del §11. B8c no sustituye QA B8 ni las suites de escena ya entregadas.

Estas comprobaciones permanecen **SIN EVIDENCIA de Unity/build en este encargo**. No se marca el bloque Completado.
