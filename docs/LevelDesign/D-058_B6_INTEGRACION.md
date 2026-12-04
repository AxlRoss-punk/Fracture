# D-058 B6 — Granada común y recuperación de partes (integración)

Rama `claude/D058`. El código base es de Codex (WIP 8c9405d, cortado por cuota y fusionado en 220f9c0). Claude lo completó: pruebas en d9f6218, montaje y arreglos en bcafa19. **La revisión de Codex está pendiente.**

## Reglas (ESPECIFICACION §9)
- **Preparar (F):** dos partes `Collected` de la receta del nivel pasan a `ReservedForGrenade`. Pulsar F otra vez desmonta la granada. Nunca hay dos granadas, y una tercera parte no se monta mientras dos estén reservadas.
- **Lanzar (G):** es un solo vuelo. Si la salida está bloqueada, no se consume nada.
- **Mecha:** 1 s con balística. La explosión de área aplica la carga elegida: N1 Push o Gravity con 1/2, N2 Magnetism, N3 Wind. Sin daño.
- **Recuperación:** tras la explosión, o si el proyectil se pierde, cada parte reaparece en otro banco y sube de generación. Una recogida con la generación vieja se rechaza (`Obsolete`).
- **Elección del banco:** rotación por ciclo, sin repetir la ubicación previa. Solo se usan bancos con la compuerta abierta y del segmento del lanzador.
- **Guardado:** el estado transitorio (`ICampaignSaveTransientState`) conserva los ciclos. La restauración cancela el vuelo. Al cambiar de nivel, la granada preparada se desmonta.

## Datos
- **`GrenadeData_D058_B6`:** valores por defecto (velocidad 8, elevación 2, mecha 1 s, radio 4 m).
- **`PartRecoveryData_D058_B6`:** 72 bancos, holgura 0,4 m. En todas las partes, la ubicación 0 es la posición original.
  - **N1:** 4 bancos por parte (ubicaciones 0–3, segmento 1). La ubicación 0 de la parte 1002 depende de la compuerta 581001.
  - **N2/N3:** 10 bancos por parte: la ubicación 0 más 3 por cada segmento (1, 2 y 3).
- **`CampaignSaveData_D058_B4`:** las `Locations` de cada parte siguen el orden de sus bancos (`RequireLocations`).
- **Perfil:**
  - `Systems = 63`
  - grenades = 18030427957089480159
  - shared-rules = 1378824473814419325
  - profile = 17603606016792265170
  - `NetworkContentVersion = D058.1-B6.1`

## Escenas N1–N3
- **Raíz `Granada_D058`** con `GrenadeSceneConfig`:
  - segmentos: BoxCollider trigger **desactivados**, que solo aportan geometría.
    - N1: uno.
    - N2/N3: tres, con cortes en z=18 (barrera) y z=38 (compuerta G).
  - `_gates`: en N1, 581001 → collider de `Barrera_SalaB`.
  - `_collisionLayers`: todas las capas salvo Jugador (9) e Ignore Raycast.
  - `_playableBounds`.
  - visual: `Granada_Visual_D058` (esfera sin collider).
- **`CampaignSaveSceneConfig._transientState`** apunta a `GrenadeSceneConfig`.
- **HUD:** `HUD/Granada_D058`, con `GrenadeView` arriba a la derecha.
- **Offline:** `OfflineGrenadeAdapter` en Jugador.
- **Red:** `NetGrenadeWorld` en los tres prefabs `Mision_Estado_Red_*_B2`. Busca el HUD en la escena en tiempo de ejecución, porque un prefab no puede referenciar la escena.
- **Menú:** `CampaignMenuComposition._grenades` / `_partRecovery` asignados para comprobar la firma.

## Arreglos de Claude sobre el WIP
1. `GateOpen` comprueba el collider (`ExitGate` desactiva `_barrier`, no el objeto).
2. La esfera de holgura se elevó sobre el suelo, porque a ras de suelo nunca quedaba libre.
3. La validación de segmentos ya no exige el volumen activo, solo que sea trigger y de la misma escena. Además, valida las compuertas: id distinto de 0 y único, collider no trigger, misma escena.
4. `NetGrenadeWorld` busca el `GrenadeView` activo si `_hud` es nulo.
5. `GrenadeRuntime`: cuando se recogen otra vez las dos partes recuperadas, el HUD vuelve a mostrar la ayuda «2 partes → F…» en lugar de quedarse en «Recupera las dos partes». Lo cubre la prueba `HudHintReturnsOnlyAfterBothRecoveredPartsAreCollectedAgain`.

## Evidencia
- **EditMode:** 3181/3181 (17 pruebas en `GrenadeRulesTests`).
- **Play offline en N1** (menú → Nueva partida), con el permiso del jefe concedido y las partes 1001/1002 recogidas por script:
  - preparar: las partes pasan a `ReservedForGrenade`;
  - lanzar: «Granada en vuelo»;
  - explosión: «1 cuerpos afectados»;
  - 1001 y 1002 pasan a generación 2 en la ubicación 1, y los objetos se mueven a (-2,0,26) y (10,0,54);
  - recoger con la generación 1 da `Obsolete`, y con la 2, `Accepted`;
  - consola sin errores.
  - Captura: `QA_Salida/D-058/play_N1_B6_granada.png`.
- **Límites de la prueba:**
  - Las teclas F/G no se pulsaron con el teclado real: sin foco, `PlayerInputReader` descarta la entrada. Se llamó a `Runtime.Act` con los mismos argumentos que `Submit`.
  - La mecha se forzó al reloj del conductor, porque la prueba usó un reloj distinto.

## Pendiente
- Revisión de Codex de todo B6: código WIP, arreglos, pruebas y montaje.
- Cargas N2 y N3 en Play.
- Guardado bloqueado durante el vuelo.
- QA de Fusion entre host y cliente.
- Prueba manual del usuario con F/G reales.
