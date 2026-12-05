# D-060 — Informe de código

2026-12-05. Rama `codex/D060-rayo-escudo`, base `0f04b13931eac39f6ec2838b916960b9e97c62aa`. Cambios sin commit. **En revisión — No verificado en Unity.**

Implementadas las reglas compartidas del rayo y del escudo, sus adaptadores Offline/Fusion y presentación mínima. El rayo empieza con recarga; fija origen/dirección en el aviso, detiene navegación/captura y consume cada pulso una sola vez, incluso si falla o encuentra invulnerabilidad. Salud admite el impacto antes de descontar cargas. Las cápsulas reservan su consumo antes de emitir eventos y conceden energía y reparación en la misma operación. Q usa `Keyboard.current`, como los controles existentes; Fusion transporta botón 15 y secuencia de muestra creciente. Los clientes presentan el estado del host.

## Archivos

Rutas bajo `Assets/01_Scripts/`; **nuevo** indica archivo creado:

| Área | Archivos |
|---|---|
| AI | **Nuevos:** `GuardianBeamRules.cs`, `GuardianBeamPhysics.cs`, `GuardianBeamPresenter.cs`. Modificados: `SentinelData.cs`, `SentinelController.cs`. |
| Contracts | **Nuevo:** `PlayerShieldSnapshot.cs` (incluye ajustes por valor). Modificados: `PlayerHealthSnapshot.cs`, `PlayerInputFrame.cs`, `D058QaContract.cs`. |
| Gameplay | **Nuevos:** `PlayerShieldRules.cs`, `PlayerShieldData.cs`, `PlayerShieldSceneConfig.cs`. Modificados: `PlayerHealthRules.cs`, `EnergyPickupRules.cs`, `PlayerInputReader.cs`. |
| Composition | `OfflineSimulationDriver.cs`, `OfflineResourceAdapter.cs`, `OfflineGrenadeAdapter.cs`, `OfflineHealthPresenter.cs`. |
| Networking/Fusion | `NetPlayerInput.cs`, `NetInputMapper.cs`, `NetLife.cs`, `NetSentinel.cs`, `NetResourceWorld.cs`, `NetAbilities.cs`, `NetGrenadeWorld.cs`, `NetHud.cs`. |
| UI | **Nuevo:** `PlayerShieldView.cs`. Modificado: `PlayerHealthView.cs`. |

También: **nuevo** `Assets/Tests/EditMode/D060BeamShieldTests.cs`; actualización de versión en `tools/D058Qa.Common.ps1` y `tools/Test-D058Qa.ps1`; este informe. No se editaron escenas, prefabs, assets, metas, paquetes, registros ni documentos de decisiones. Las rutas binarias/LFS que ya aparecían modificadas al comenzar no se tocaron.

## Cableado de Claude en Editor

1. Importar los nueve `.cs` nuevos (incluidas las pruebas) y versionar sus `.meta` antes de conectar referencias. No se necesita otro `NetworkBehaviour`: el estado nuevo vive en `NetLife` y `NetSentinel`; comprobar el weaving de Fusion.
2. Habilitar `_beamEnabled` **solo** en el perfil del Guardián de N2. Revisar si `Assets/_SO/D058/SentinelData_Guardian_D058.asset` se comparte con otros actores: separar su perfil si hace falta. Conservar aviso **1,2 s**, separación **1 s**, recarga **3,5 s**, alcance **10 m** y daño **15**; son dos pulsos. Mantener desactivados los demás perfiles. Conectar `_beamOrigin` del `SentinelController` al ojo en la plantilla Offline y en el prefab de red; sin referencia usa `EyeHeight`. El catálogo copia datos, pero no copia esta referencia de escena al prefab.
3. Crear `PlayerShieldData` con **3 cargas / 100°**. Añadir una única configuración `PlayerShieldSceneConfig` en cada escena D058 de N2 y N3, activa, `_available=true`, `_level` correspondiente y `_data` asignado. N1 conserva la ausencia de configuración o `_available=false`. Requiere la composición Health/Energy D058 existente. No añadir firmas al perfil.
4. Los presentadores se añaden automáticamente al necesitarlos: línea de aviso y destello, y quad frontal sin collider para cada jugador. Opcionalmente preañadir `GuardianBeamPresenter` / `PlayerShieldView` para referenciar materiales URP Unlit existentes. El material del escudo debe ser transparente y de doble cara. Con el material generado por código, comprobar que la build conserve el shader y su variante transparente. No se crearon assets visuales. El HUD reutiliza `PlayerHealthView._text`: ampliar su RectTransform si las nuevas líneas se recortan y comprobar los glifos de los tres segmentos `[|]`.
5. **Protocolo nuevo `D058.1-B7.9`:** contrato C# y comparadores QA actualizados. Claude debe cambiar `_networkContentVersion` de `Assets/_SO/Campana/Campana_D058.asset` de `D058.1-B7.8` a **`D058.1-B7.9`** antes de generar Players o ejecutar humo. El token de conexión usa ese valor; el asset no se editó por las restricciones del encargo.
6. Verificar la máscara de visión del Guardián: geometría y piezas físicas deben estar incluidas. El rayo usa exactamente esa máscara y consulta aparte las cápsulas; solo alcanza al primer jugador, aunque Player esté excluido de la máscara.

## Compatibilidad y evidencia

- Captura preservada: **25 / 1,25 s**. `Beam` se añadió al final del enum. Las funciones `CombineSignature` son idénticas a la base; ningún dato nuevo entra en firmas de perfil o guardado. No se modificaron snapshots persistentes. Escudo lleno e inactivo y rayo en recarga al reconstruir, cargar o reaparecer; sin regeneración pasiva del escudo.
- Compilación externa de **11 ensamblados**, incluidos ambos adaptadores y EditMode, con Roslyn y referencias de la importación existente de Unity **6000.5.6f1**. Registro: `Temp/QA-D060-compile/compilacion.log`. No equivale a weaving, build ni ejecución del Editor.
- **76 casos PASA, 0 FALLA**: ejecución externa de los casos puros de `D060BeamShieldTests`, `PlayerHealthRulesTests`, `EnergyPickupRulesTests` y `EnergyRulesTests`, mediante un ejecutor temporal que invoca sus métodos NUnit sobre los ensamblados compilados. Registro y ejecutor en `Temp/QA-D060-compile/`; resultado en `reglas-externas.log`.
- **114 comprobaciones PASA** de `tools/Test-D058Qa.ps1`, con evidencia sintética en `QA_Salida/D-060/validador/tests.json`. No acredita juego ni red reales.
- Las pruebas nuevas cubren ciclo, límites, dirección fija, cancelaciones, pulso único, captura suspendida, gracia/invulnerabilidad/cadencia, arco frontal/trasero, rotura, reparación, recogida disputada/reentrante, restauración, configuración desactivada, bloqueo de acciones y equivalencia de reglas a 50/60 ticks por segundo. Los casos de componentes, raycast, HUD y mapper Fusion **solo se compilaron**; Claude debe ejecutarlos en EditMode.

## Pendiente de observación y corte

Sin abrir Unity: no se verificaron NavMesh inmóvil, alineación del ojo, materiales/glifos/layout, weaving, builds, latencia, entrada tardía, desconexión ni humo 1P/2P. Ejecutar EditMode, humo N1–N3, T1, Q5b y Q6b; comprobar Q junto a disparo/granada/habilidades, huecos de input, muerte/carga y cápsula disputada con energía llena. La pérdida de una muestra baja el escudo; un paquete repetido no lo reactiva.

Mantener las puertas aprobadas: integración y humo el **6-dic**; regresión y revisión cerradas el **7-dic a las 20:00**. Si falla una puerta, desactivar `_beamEnabled` y `_available` en todas las configuraciones correspondientes, reconstruir/cargar las escenas y repetir humo. Si la regresión es estructural, revertir este bloque conservando D-058/D-059.

## Ronda 1

2026-12-05. Base revisada: `ffeacd786da7720d71a79412b2505726e7c5ed06`. Leído `D:/RV/Fracture/QA_Salida/D-060/fallos_editmode.txt`. **En revisión — No verificado en Unity.** Sin commit ni cambios de código de juego.

- **(a), siete cancelaciones: defecto del montaje.** `WithController` suponía que activar el objeto ejecutaba `Awake` en EditMode. Sin esa llamada, `_brain` y `_beam` quedaban nulos: `Beam` devolvía el valor por defecto (`Idle`) y `Simulate` salía inmediatamente. La prueba ahora invoca el `Awake` real después de asignar las referencias y libera el encuentro. Comprueba perfil válido, `Chase`, objetivo 0 y `Warning` antes de probar las interrupciones. Conserva todas las aserciones originales.
- **(b), tres capturas: mismo defecto del montaje.** Sin cerebro, retirar `_beam` tampoco podía permitir captura. Con la inicialización real se conserva la comparación de la misma pose con/sin rayo. Además se comprueban las fases y los pulsos 1/2 en sus ticks, incluido el bloqueo durante el tick del segundo pulso aunque la fase ya sea `Cooldown`.
- **(c), mapper: defecto de reflexión de la prueba.** Se seleccionan expresamente `Map(PlayerInputFrame, bool)` e `IsSet(int)`. La inspección externa de los ensamblados de esta base muestra una sola firma `Map`; la ambigüedad reproducida está en `NetworkButtons.IsSet`, que tiene las variantes `IsSet(int)` e `IsSet<T>(T)`. Se mantienen las comprobaciones del botón 15, liberación y secuencia creciente.

El montaje del controlador usa ahora pasos continuos de 0 a 175, ojo de **1,5 m**, Guardián con rayo habilitado y máscara que excluye solo jugador/Centinela. Dos casos nuevos comprueban aviso a **0,8 m** y **9,98 m horizontales** (distancia del ojo al centro del jugador inferior a 10 m). En Play, Unity llama `Awake`: el perfil N2 descrito crea `SentinelBrain` y `GuardianBeamRules`; una vez liberado el encuentro, un jugador visible permite entrar en `Chase` y, tras la recarga inicial de 3,5 s, en `Warning` si está dentro del alcance. Estos fallos no justifican cambiar esas reglas ni el perfil real.

**Archivos modificados:** `Assets/Tests/EditMode/D060BeamShieldTests.cs` y este informe. **Evidencia:** recompilación externa de `Fracture.Tests.EditMode` con Roslyn y las referencias existentes de Unity 6000.5.6f1, sin errores; `git diff --check` correcto. Ejecución externa: **77 PASA / 0 FALLA** (76 casos puros y el caso del mapper). Registros y ejecutor temporal en `Temp/QA-D060-compile/ronda1-compilacion.log`, `ronda1-reglas-externas.log` y `RunRonda1Tests.cs`; no acreditan ejecución en Editor.

**Pendiente de Claude:** ejecutar en Unity los diez casos del controlador corregidos y los dos nuevos, repetir EditMode completo y observar en Play el aviso del Guardián N2 con el encuentro liberado. No requiere cableado nuevo para esta ronda. Guías consultadas: `using-unity/SKILL.md`, `fix-3d-physics-collisions.md`, `raycast-checklist.md` y `unity-cli.md`; no se abrió ni controló Unity.
