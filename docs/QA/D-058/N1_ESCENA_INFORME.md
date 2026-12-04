# D-058 B8d — Escena N1 y bancos de recuperación N1–N3

Base y HEAD: `879c5d3865470a8c284a2a0d20ea7b7130700a67`, coincidente con `claude/D058` al retomar. Rama: `codex/D058-n1scene`. Incluye la corrección RG-01 de `31f075b`.

**Estado: En revisión — No verificado en Unity.** No se abrió ni ejecutó Unity, Play Mode, NUnit, Runner Fusion o simulación PhysX. No se hizo commit.

## Entrega

- `Assets/Tests/EditMode/D058N1SceneTests.cs`: completado a partir del archivo sin versionar de la sesión anterior; categoría `D058N1Scene`, ensamblado EditMode existente.
- `docs/QA/D-058/N1_ESCENA_INFORME.md`: nuevo, este informe.
- Evidencia auxiliar local, no versionable: `Temp/D058-n1scene-check/`, con respuesta de compilación, DLL/PDB, log de compilación y script/log de contraste geométrico de YAML.

No se modificaron producción, escenas, SO, prefabs, asmdef, metadatos, `D058Qa*`, `tools/Run-D058*`, checklist ni bitácora. Claude debe generar/versionar el `.meta` del test al importarlo. No hay componentes que conectar en escenas para esta suite.

## Fuentes y cobertura

Leídos `AGENTS.md`, `RIVALES_GRANADA_TESTS_INFORME.md`, `D-058_B1_INFORME.md`, `D-058_B6_INTEGRACION.md`, `D-058_B3b_INFORME.md`, las suites `D058RivalesGranadaSceneTests` y `D058RetosSceneTests`, y los scripts/datos/escenas implicados. Se consultaron la skill `unity:using-unity` y su referencia `fix-3d-physics-collisions.md`; sus pasos de ejecución en Editor no se aplican por la prohibición expresa del encargo. Versión declarada: Unity `6000.5.6f1`.

**98 casos escritos: 89 activos y 9 con Ignore.** Los números describen la suite, no resultados de ejecución.

| Casos | Verificación |
|---|---|
| 1 de montaje del prólogo | Configuraciones B1 compartidas fuera de las composiciones, SO de disparo/jefes y perfil, Centinela_Z1=1002, bit 1, concesión Push+Gravity y adaptador Offline. Paridad de actores Offline/Fusion y captura real de NetWorldLayout; pesos presentes en ambos catálogos, CatalogId, pose, escala, masa y datos. |
| 1 de disparo inicial | BaseShotService/BaseShotWorld reales contra el collider del jefe, inicializando su controlador sin navegar. Balance 12 m/0,4 s/3 N·s/15 kg/1,5 m/s, máscara que excluye Jugador, aturdimiento y cooldown; sin desplazamiento, neutralización ni permisos. |
| 2 de trampas | Trampa_A/B=58001/58002 con Caja_06/07; 10 kg, CCD, damping cero, pose armada, holgura trigger y máscara de ocupantes. Registro real y liberación por TryInteract: cinemático → dinámico con gravedad, sin neutralización automática. Columna libre hasta una intersección con la patrulla; caída libre nominal suficiente según SentinelImpactRules. Evidencia ambiental sintética con la identidad del peso y concesión única según el catálogo real de jefes. |
| 1 de barrera | Barrera_SalaB enlazada al mismo jefe, collider sólido, bloqueador de navegación, banco 1002/0 condicionado a 581001, GateOpen sigue el collider al abrir/cerrar ExitGate y reglas comunes de la compuerta. |
| 3 de banco cero | 1001, 1002 y 1003 coinciden con su posición mundial guardada. PresentParts del inventario inicial no las mueve, conserva generación 1 y colliders de recogida. 1003 permanece en su repisa tras RG-01. |
| 12 de recuperación | Tres parejas posibles de las partes N1 × Push/Gravity × explosión/pérdida. EquipmentRules y GrenadeRuntime reales con perfil, recetas y bancos de escena; tres ciclos por caso. Reserva exactamente la pareja, lanza, cambia ubicación dentro del segmento 1, aumenta generación y ciclo, rechaza recuperar dos veces y recoger con generación vieja, y acepta la nueva. PresentParts aplica posición/generación como réplica admitida. |
| 1 del reto 1003 | Parte apoyada en Repisa estática, caja de 25 kg con Gravity, límite de masa suficiente y balance de referencia 25 kg, ascenso 0,5 m/s durante 5 s y factor inverso. Complementa D058Retos: no repite trayectorias, pruebas de paso, rayos exteriores ni el control negativo de Empuje. |
| 2 de guardado | Estaciones N1_S0=58410 y N1_S1=58411, referencias al SO correcto, censo completo y validación firmada. E mantenida 1 s y alcance 2,5 m. Sus tres poses por estación coinciden en posición/yaw con SafeRestore y están en límites jugables y libres para la cápsula del jugador mediante OverlapCapsule. Proveedor transitorio B6 enlazado. |
| 3 de auditoría de catálogo | Por nivel: catálogo compartido de 72 bancos, radio 0,4 m, 4 bancos por parte N1 y 10 por parte N2/N3, orden persistente de Locations, validación de perfil, posición dentro de límites jugables y segmento declarado para cada banco. |
| 63 de geometría activos + 9 ignorados | Un caso por cada uno de los 72 bancos. OverlapSphere contra todas las capas y todos los sólidos activos de la escena: mundo estático, cajas y otros obstáculos. Se comprueba además que el pivote no está dentro de un sólido. Los nueve casos conocidos permanecen explícitos con `[Ignore("D058-BUG: …")]`, según las tablas siguientes. |

## Defectos encontrados por contraste estático

Las posiciones proceden del SO de la base y las intersecciones se calcularon leyendo los BoxCollider y sus transformaciones jerárquicas guardadas. Es evidencia estática; las consultas Unity escritas aún no se han ejecutado. Las líneas de escena siguientes apuntan al bloque del collider. N1/N2/N3 abrevian respectivamente:

- `Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity`
- `Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity`
- `Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity`

Todos los bancos de las tablas están en `Assets/_SO/D058/B6/PartRecoveryData_D058_B6.asset`; se indica la línea de Position.

### N1-01 — Alta: bancos invadidos por geometría estática de retos

| Banco | Posición / SO:línea | Obstáculo / escena:línea |
|---|---|---|
| 1003/2 | `(10, 0, 36)` / `PartRecoveryData_D058_B6.asset:70` | `Reto_1003_D058/Repisa`, `N1_Experimento_D058.unity:41918`. Volumen mundial x=7,6–12, y=0–1,75, z=35,9–37,7: contiene el centro de holgura `(10, 0.45, 36)`. |
| 2003/4 | `(-10, 0, 36)` / `PartRecoveryData_D058_B6.asset:200` | `Reto_2002_D058/Muro_Norte_Fondo`, `N2_CampoMagnetico_D058.unity:111952`: contiene el centro de holgura. La esfera también invade `Cuna_Oeste` (`:159995`, distancia 0,1414 m) y `Tope` (`:142663`, distancia 0,3606 m), ambas menores que 0,4 m. |

**Escenario de fallo inferido:** `PartRecoveryRules.Select` (`Assets/01_Scripts/Gameplay/PartRecoveryRules.cs:16`) selecciona por parte, ubicación anterior, segmento y compuerta, sin consultar ocupación. Al elegir uno de estos bancos, `GrenadeSceneConfig.PresentParts` (`Assets/01_Scripts/Gameplay/GrenadeSceneConfig.cs:96`) encuentra sólidos estáticos y deja la parte esperando sin recolocarla. La geometría no se despeja moviendo cajas; se impide la reaparición normal en ese banco. No se afirma un bloqueo de partida observado.

**Corrección propuesta para Claude:** reubicar estos dos bancos fuera de los volúmenes completos de los respectivos retos, sobre apoyo accesible del mismo segmento, manteniendo Location y un radio libre de 0,4 m. En 2003/4 hay que despejar los tres sólidos, no solo el muro. No modificar la repisa ni el reto para acomodar el banco. Regresión: `Auditoria_RegresionBancosInvadidosPorGeometriaEstatica` (2 Ignore).

### N1-02 — Baja: cinco pivotes N3 están dentro de carriles sólidos

| Banco | Posición / SO:línea | Carril / escena:línea |
|---|---|---|
| 3001/1 | `(0, 0, 9)` / `PartRecoveryData_D058_B6.asset:235` | `Carril_Z1_Ensayo`, `N3_AccesoNucleo_D058.unity:85490` |
| 3002/3 | `(6, 0, 8)` / `PartRecoveryData_D058_B6.asset:295` | `Carril_Z1_Ensayo`, `N3_AccesoNucleo_D058.unity:85490` |
| 3003/2 | `(-8, 0, 9)` / `PartRecoveryData_D058_B6.asset:340` | `Carril_Z1_Ensayo`, `N3_AccesoNucleo_D058.unity:85490` |
| 3001/8 | `(-7, 0, 44)` / `PartRecoveryData_D058_B6.asset:270` | `Carril_RO_Oeste`, `N3_AccesoNucleo_D058.unity:11423` |
| 3003/8 | `(5, 0, 43)` / `PartRecoveryData_D058_B6.asset:370` | `Carril_RE`, `N3_AccesoNucleo_D058.unity:31178` |

Los tres carriles están centrados en y=−0,008 con espesor 0,02 m: ocupan y=−0,018…0,002. Los pivotes y=0 quedan 2 mm por debajo de su cara superior. La esfera elevada de producción queda libre; por sí sola no detecta este incumplimiento. No se atribuye un fallo de recogida a esos 2 mm sin prueba observada.

**Corrección propuesta para Claude:** elevar el pivote de estos cinco bancos sobre la cara superior, por ejemplo a y=0,01, conservando X/Z, segmento y Location. Validar de nuevo holgura y apoyo. Regresión: `Auditoria_RegresionPivotesDentroDeCarriles` (5 Ignore).

### N1-03 — Media: holgura ocupada por cajas en su pose inicial

| Banco | Posición / SO:línea | Caja / escena:línea |
|---|---|---|
| 2002/8 | `(-9, 0, 54)` / `PartRecoveryData_D058_B6.asset:170` | `Caja_Reto_2003`, `N2_CampoMagnetico_D058.unity:36647`: centro mundial `(-8.65, 0.76, 54)`, semiextensión 0,75 m; el centro de holgura cae dentro. |
| 3002/5 | `(10, 0, 20)` / `PartRecoveryData_D058_B6.asset:305` | `Caja_Reto_3002`, `N3_AccesoNucleo_D058.unity:160224`: centro mundial `(9.15, 0.76, 19.6)`, semiextensión 0,75 m; distancia del centro de holgura al sólido 0,10 m, menor que 0,4 m. |

**Escenario de fallo inferido:** si se recuperan partes hacia estos bancos sin haber desplazado esas cajas, la aparición queda esperando espacio. A diferencia de N1-01, el obstáculo es móvil y puede despejarse durante el juego; no es evidencia de bloqueo permanente.

**Corrección propuesta para Claude:** escoger otras posiciones libres de las cajas en su montaje inicial y dentro del mismo segmento, conservando Location y sin alterar la colocación funcional de las cajas de reto. Regresión: `Auditoria_RegresionBancosOcupadosPorCajasIniciales` (2 Ignore).

Tras cualquier cambio de posiciones, recalcular la firma de recuperación/granadas y las firmas compartidas/perfil dependientes desde sus fuentes; actualizar la compatibilidad de contenido de red conforme al procedimiento de RG-01. Mantener coherente el catálogo persistente. Retirar cada Ignore únicamente después de corregir su banco y ejecutar su regresión.

## Aislamiento y límites de la evidencia

Cada caso abre su escena con `EditorSceneManager.OpenScene(..., Single)` antes de cargar SO. La guarda solo bloquea escenas guardadas con cambios; permite la escena sin título del Test Runner. Se mantiene el estilo de las suites existentes y la API de NUnit disponible en el proyecto. `Physics.simulationMode=Script` se restaura en finally anidados, aunque falle la limpieza; las escenas se reabren sin guardar y se restaura el montaje previo o una escena vacía. No hay referencias Unity estáticas entre casos; los datos estáticos de parametrización solo contienen números.

La holgura reproduce el centro de producción `Position + up * (0.4 + 0.05)`, con radio 0,4 m, pero consulta **todas las capas** para detectar también geometría omitida por una máscara. Se excluyen triggers, sólidos inactivos/de otra escena y el collider propio de la parte. Se activa la composición Offline y se desactiva Fusion antes de sincronizar transformaciones y consultar. No se excluyen el mundo estático ni las cajas de reto. El pivote se consulta con esfera de 1 mm y seis sondas de ClosestPoint a ±0,1 mm para distinguir interior de apoyo superficial exacto.

El contraste auxiliar de YAML calcula intersecciones con BoxCollider; no sustituye la auditoría Unity, que consulta todos los colliders sólidos activos. Los 63 casos de geometría activos **no están certificados como aprobados**. Un hallazgo adicional al ejecutarlos debe registrarse con su evidencia y corrección.

Los doce casos de recuperación sustituyen IGrenadePhysics por un vuelo controlado, con reloj creciente, siguiendo la suite de rivales. Usan una máscara de réplica admitida para comprobar la aplicación de pose/generación; esa máscara no demuestra la holgura del host. La holgura se exige en los 72 casos de geometría independientes, incluidos los nueve Ignore, sin falsear su resultado ni ignorar el ciclo de dominio completo. No hay entrada de teclado ni sesión host/cliente.

Las trampas se liberan mediante el componente real. La velocidad de impacto se deduce de altura y gravedad, sin medir contacto, y la evidencia de neutralización suministrada a BossUnlockRules es sintética. No se afirma que el controlador haya emitido Neutralized ni que se haya observado una caída real del peso. La coincidencia con la patrulla y la columna libre no certifican el recorrido manual a los pulsadores. La paridad Fusion se limita al montaje compartido y NetWorldLayout, sin Spawned, transporte ni entrada tardía.

Las estaciones validan configuración y geometría de las seis poses firmadas, sin crear un archivo de guardado ni restaurar una sesión. El balance de gravedad del reto 1003 se comprueba sin simularlo: su trayectoria y resolución pertenecen a D058RetosSceneTests.

## Verificación realizada y pendiente de Claude

- Compilación externa del archivo con Roslyn del SDK .NET `10.0.401`, C# `9.0`, y referencias existentes de Unity/proyecto: **exit code 0, cero errores y cero advertencias**. No ejecuta Unity ni NUnit.
- Contraste geométrico estático reproducido en esta continuación contra los YAML de la base, con composición de transformaciones jerárquicas y colliders de las tablas. Se revisó el archivo completo y se comprobaron espacios con Git, también para los dos archivos nuevos.
- Pendiente: importar el script y versionar su `.meta`; ejecutar la categoría `D058N1Scene` en EditMode con escenas guardadas y sin cambios; revisar cualquier resultado adicional, corregir los nueve bancos en un cambio autorizado a Claude y ejecutar sus regresiones sin Ignore. No marcar este bloque Completado antes de observar los resultados.
- No requiere cableado adicional en el Editor. La corrección de SO/firmas y la certificación de las pruebas corresponden a Claude/QA. Continúan pendientes la medición física de impacto del prólogo y la comprobación de juego Offline/host/cliente; esta suite no las reemplaza.
