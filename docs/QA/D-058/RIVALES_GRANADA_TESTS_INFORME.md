# D-058 — QA de rivales y granadas en N2/N3

Base y HEAD comprobados: `69d5c88d9908750826a9667a824c745eb5c2f493`. Rama: `codex/D058-rivalesQA`.

**Estado: En revisión — No verificado en Unity.** Se escribió y compiló la suite; no se abrió Unity ni se ejecutaron NUnit, NavMesh o PhysX. No se hizo commit.

## Archivos entregados

- `Assets/Tests/EditMode/D058RivalesGranadaSceneTests.cs`: nuevo, dentro del ensamblado EditMode existente, sin cambiar su asmdef.
- `docs/QA/D-058/RIVALES_GRANADA_TESTS_INFORME.md`: nuevo, este informe.
- Evidencia auxiliar local, fuera de la entrega versionable: `Temp/D058-rivalesQA-check/D058RivalesGranadaSceneTests.rsp`, `D058RivalesGranadaSceneTests.dll` y `compilacion.log`.

No se modificaron producción, escenas, prefabs, SO, archivos de QA B8 (`D058Qa*`, `tools/Run-D058*`), checklist ni bitácora. El `.meta` del test queda para la importación de Claude.

## Fuentes y criterio

Leídos `AGENTS.md`, `docs/LevelDesign/D-058_B6_INTEGRACION.md`, `docs/LevelDesign/D-058_B7_INTEGRACION.md` y `Assets/Tests/EditMode/D058RetosSceneTests.cs`. Contrastados con los scripts, referencias serializadas y SO implicados en las escenas de la base. El encabezado de `PROGRESO.md` se consultó como contexto, sin editarlo.

Se aplicó `unity:using-unity` y se leyeron `references/initialize-ai-navigation/initialize-ai-navigation.md` y `references/navigation-system.md`. Referencias consultadas: [NavMeshSurface, AI Navigation 2.0](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html) y [NavMesh.CalculatePath, Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/ai/navmesh/calculatepath). El proyecto declara Unity `6000.5.6f1` y AI Navigation `2.0.14`; no se modificaron paquetes ni se ejecutaron las operaciones del Editor de la guía, por la prohibición expresa del encargo.

## Cobertura escrita: 33 casos, 30 activos y 3 ignorados

Categoría para seleccionar la suite: `D058RivalesGranada`. Escenas: `N2_CampoMagnetico_D058` y `N3_AccesoNucleo_D058`.

| Casos | Verificación |
|---|---|
| 2 de montaje de rivales | Censo Offline completo (5/4 actores), mismo orden en `_sentinelTemplates`, EntityId únicos, M3=1004 y M4=1003 al final del catálogo, inscripción en `_initialBodies`, patrullas y objetivos de la misma escena, zonas trigger válidas, NavMeshAgent/Rigidbody, perfiles regulares N2/N3 y conservación del Guardián pesado de N2. También `_enemyIds` y los perfiles de SafeRestore. Captura real de `SentinelEntry`: ID, datos, pose, masa y escala. |
| 2 de visual | `_sentinelVisualTemplates` tiene igual longitud que el catálogo, con el visual del rival en su mismo índice. Hijo directo, malla visible, sin collider/Rigidbody y pieles sustituidas desactivadas. Se llama a `CanCopy` y `Create` de producción: la copia conserva mallas, materiales y estado de renderers y carece de física y MonoBehaviours. |
| 2 de accesibilidad ambiental | Muestreo NavMesh con el tipo de agente y máscara reales. Camino completo desde la aparición a la patrulla y entre todos sus puntos. Desde cada punto debe existir ruta completa a un borde próximo a una zona registrada del rival, con entrada y columna de caída despejadas mediante consultas físicas. |
| 2 de configuración B6 | SO compartidos de granada y recuperación, validación contra el perfil firmado, nivel de receta, carga Magnetism/Wind, exclusión de las recetas Push/Gravity en N2/N3, enlace de guardado transitorio, HUD/adaptador Offline y `NetGrenadeWorld` en el prefab de misión que referencia el gateway. Balance: velocidad 8, elevación 2, mecha 1 s, radio 4, masa Push 80, Gravity 100 y límite de 4 cuerpos. |
| 2 de elegibilidad de explosión | Todos los cuerpos de `_initialBodies`, incluidas las cajas 2002/3002 y los rivales. Se llama a `GrenadeProjectile.Explode` con cada carga, aislando el cuerpo objetivo mediante el puerto de pertenencia. Se comprueban capacidades, masa, aceptación/eventos y exclusión de actores. Las cajas de reto conservan solo Push: 2002 pesa 100 kg (no admite granada Push de 80 kg), 3002 pesa 80 kg (frontera inclusiva); ninguna admite Gravity. |
| 2 de magnetismo N2 | Explosión conectada a `MagnetismSimulation.ApplyGrenade`, por separado para signo positivo y negativo, sobre cada cuerpo metálico del catálogo Offline, con cupos independientes. Se verifica la polaridad presentada y la paridad del catálogo metálico con las plantillas de red. Incluye caja 2002 de 100 kg e imán de 150 kg: el límite de masa de Push no se impone a Magnetism. |
| 1 de viento N3 | Cada cuerpo de viento debe tener registro de manipulación y registro propio en `WindSimulation`. Rechazo antes del segundo registro; admisión según masa después. En caja 3002: 80,01 kg rechazados, 80 kg admitidos, retorno pendiente rechazado y baja de registro rechazada. Explosión real conectada al adaptador compartido, creación de corriente y paso de viento que cambia velocidad X conservando Y, sin aplicar Gravity. |
| 2 de bancos y persistencia | Catálogo global de 72 bancos, holgura 0,4 m, 10 ubicaciones por parte de N2/N3, secuencia y orden coincidentes con `CampaignSaveData`. Cada banco pertenece al segmento declarado y está dentro de los límites jugables. Hay al menos tres bancos incondicionales por parte/segmento y una alternativa distinta de cualquier ubicación previa incluso con compuertas cerradas. |
| 12 de ciclo de recuperación | N2/N3 × segmentos 1/2/3 × explosión/pérdida. `GrenadeRuntime` y `EquipmentRules` reales con receta, balance y bancos de escena; tres ciclos consecutivos por caso. Reserva exactamente dos partes, lanza, recupera en otra ubicación del mismo segmento, aumenta generación y ciclo, rechaza duplicar recuperación y recoger con la generación anterior, y acepta volver a recoger. `PresentParts` aplica la ubicación y generación para presentación de réplica. |
| 3 de ubicación original activos | Bancos cero de 2001, 3001 y 3003 coincidentes con las partes de escena; presentar el inventario inicial debe conservar su posición. |
| 3 con `[Ignore]` | Regresión de bancos cero de 2002, 2003 y 3002: defecto estático RG-01, descrito abajo. No se ignoran las pruebas restantes de recuperación. |

## RG-01 — Alta: bancos iniciales anteriores al montaje de los retos

**Defecto comprobado por lectura de YAML y código; efecto en ejecución pendiente de observación.** B6 define `Location=0` como la ubicación original, pero los datos y las escenas difieren:

| Parte | Banco cero en `PartRecoveryData_D058_B6.asset` | Posición mundial guardada en la escena |
|---|---|---|
| 2002 | `(3, 0, 26)`, línea 130 | `(-11, 0, 35)`, N2 línea 63232 |
| 2003 | `(0, 0, 46)`, línea 180 | `(-11.3, 0, 52.4)`, N2 línea 176462 |
| 3002 | `(4, 0, 22.8)`, línea 280 | `(11.2, 0, 20.9)`, N3 línea 66725 |

Rutas completas de evidencia:

- `Assets/_SO/D058/B6/PartRecoveryData_D058_B6.asset:130`, `:180`, `:280`.
- `Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity:63232` y `:176462`.
- `Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity:66725`.

Los padres de estas partes tienen transformación identidad: las posiciones locales citadas también son mundiales. `GrenadeSceneConfig.PresentParts`, en `Assets/01_Scripts/Gameplay/GrenadeSceneConfig.cs:92`, compara cualquier parte `Available` con el banco de su ubicación, incluida la ubicación cero. Si hay holgura, la mueve al banco en la línea 98. No exige que haya ocurrido un lanzamiento. `OfflineEquipmentAdapter.cs:74`, `NetEquipmentAdapter.cs:132` y `NetGrenadeWorld.cs:103` usan ese método.

**Escenario de fallo inferido del código:** al presentar el inventario inicial, una parte del reto puede salir de su sala y reaparecer en su antigua posición si la holgura está libre. Si está ocupada, puede quedar esperando espacio en ese banco. En la réplica, una máscara de admisión positiva permite igualmente recolocarla. Eso puede eludir los retos o impedir la recogida inicial. No se afirma haber observado estos efectos en Play.

Se añadieron tres casos bajo `Recuperacion_BancoCeroDePartesDeRetoDebeActualizarseSinSacarlasDeSuSala`, con `[Ignore("... RG-01 ...")]`. La expectativa de posición ya contradice los assets de esta base, sin necesitar ejecutar Unity. Los otros tres casos de banco cero siguen activos.

**Sugerencia para Claude:** actualizar las posiciones de esos bancos cero al montaje actual, revisar su holgura/visibilidad inicial y recalcular las firmas de recuperación, reglas compartidas y perfil que dependan del catálogo, junto con la compatibilidad de contenido de red. Verificar ambos adaptadores y retirar el Ignore después de corregir y ejecutar la regresión. Este encargo no cambia SO, producción ni escenas.

## Aislamiento y límites

Cada caso abre la escena con `EditorSceneManager.OpenScene(..., Single)`. Los SO se cargan después; no se conservan referencias entre casos. Se protege únicamente una escena guardada con cambios mediante `Assert.Inconclusive`, sin bloquear por la escena sin título del Test Runner. `Physics.simulationMode` pasa a `Script` y se restaura en un `finally` anidado, incluso si falla la limpieza. La escena se reabre sin guardar y se restaura el montaje anterior o una escena vacía. Las copias visuales y los registros se liberan.

La ruta ambiental prueba geometría y conectividad del NavMesh guardado. Muestrea columnas cada 0,25 m dentro de los triggers, con margen según el radio real del agente, búsqueda local de borde y consultas de esfera. No demuestra un empuje concreto, una trayectoria física completa del Centinela ni la emisión final del evento de neutralización. No se usa una interfaz de daño directo; las explosiones sobre actores deben quedar excluidas.

Las pruebas de explosión usan los colliders y el filtro de producción, pero aíslan cada cuerpo para que cupos o vecinos no oculten su elegibilidad. La matriz general cuenta el despacho de Magnetism/Wind mediante puertos; los casos específicos conectan las simulaciones compartidas reales. No se prueba aquí el reparto de un área con varios candidatos simultáneos ni la balística completa del vuelo.

En los doce casos de recuperación se sustituye únicamente `IGrenadePhysics` por un vuelo controlado, para disparar explosión o pérdida con reloj creciente. No se simulan teclas, motor del jugador ni permisos de jefes: el arnés concede los permisos necesarios. La presentación usa `authorityMask=ushort.MaxValue`, como réplica admitida, para verificar ubicación y generación sin depender de obstáculos temporales. No certifica la holgura física de cada banco ni el raycast de recogida; eso requiere ejecución observada y QA de juego.

Se inspeccionan las plantillas de Fusion y se copia su visual mediante código real, sin sesión de red. Quedan fuera host/cliente, `Spawned`, entrada tardía, latencia y sincronización de capturas/recuperación. Tampoco se declara verificado el camuflaje por leer B7: no forma parte de estos criterios de aceptación.

## Verificación realizada y siguiente paso

- Compilación externa con Roslyn del SDK .NET `10.0.401`, `-langversion:9.0` y referencias del proyecto/Unity `6000.5.6f1`: **exit code 0, cero errores y cero advertencias**. Se compiló solo el archivo nuevo, sin ejecutar Unity ni las pruebas. No se atribuyen a esta entrega los resultados EditMode previos de Claude.
- Revisión completa del archivo y contraste estático de los catálogos, datos, visuales y posiciones citados. Comprobación de espacios con `git diff --check` y `git diff --no-index --check` para los archivos nuevos.
- Pendiente de Claude: importar el `.cs`, generar/versionar su `.meta` y ejecutar la categoría `D058RivalesGranada` en EditMode con Unity 6000.5. Los 30 casos activos todavía no tienen resultado observado. Los tres Ignore son deuda explícita RG-01; no equivalen a casos aprobados.
- No hay componentes que conectar en escenas para usar esta suite. La corrección del catálogo de recuperación y su validación posterior corresponden a otro cambio de Claude.
