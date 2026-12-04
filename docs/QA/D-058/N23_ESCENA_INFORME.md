# D-058 B8f — Escenas N2/N3

Base y HEAD: `19dac46880e179d2527bd3f6cea26ea9ef655265`. Rama: `codex/D058-n23scene`.
Estado: **En revisión — No verificado en Unity**. Sin commit.

Se crea únicamente `Assets/Tests/EditMode/D058N23SceneTests.cs` y este informe. No se modificaron producción, escenas, SO, prefabs, metadatos, registros ni los archivos de QA B8 `D058Qa*` / `tools/Run-D058*`.

Se leyeron AGENTS.md, el encabezado de PROGRESO, RESPONSABLES, la QA mínima de §11 de D-058_ESPECIFICACION, los informes B1/B2/B4 parte 2 y los modelos D058N1SceneTests / D058RivalesGranadaSceneTests. Para contrastar NEXUS se consultaron las secciones pertinentes de F5-N3_DISENO y sus componentes. Se aplicó `unity:using-unity` y su guía de navegación; se consultaron `Documentation~/AboutObstacles.md` y `NavMeshObstacle.md` del paquete instalado `com.unity.ai.navigation@134dd6a3b97b`. Su demora de un frame para carving justifica verificar el cierre con colliders en EditMode, sin atribuir a NavMesh un cambio de carving que no se ha avanzado.

## Cobertura entregada

Categoría: **D058N23Scene**; también `Escena`. **37 casos declarados: 33 activos pendientes de ejecución y 4 ignorados por los tres defectos siguientes.** No son resultados de Test Runner.

| Área | Casos | Comprobaciones |
|---|---:|---|
| Paridad de montaje | 2 | Jefe 1002, concesión/bit por nivel, Guardián AtStart, censo Offline/Fusion, poses/datos/masa/escala y elegibilidad magnética de los cuerpos, datos de Empuje/Gravedad en avatar y composición, adaptadores magnético/viento/NEXUS y fuentes comunes. |
| Jefes antes de concesión | 2 | Permisos heredados explícitos N2=1 y N3=3, sin regalar la física del propio jefe; rayo alcanzable desde entrada; patrulla NavMesh anterior a la barrera; pieza empujable con impulso nominal neutralizante y corredor libre hacia la patrulla, o borde navegable con caída libre registrada. |
| BossPermissionGate | 2 | Fuente/permiso, observador fuera de la barrera, collider sólido y carving, sección física completa entre paredes, búsqueda sin rodeo hacia Z2, concesión por evidencia ambiental sintética y apertura real del hijo; restaurar la máscara anterior vuelve a cerrar. |
| N2-R1 / C3 | 2 | Gravedad alterada / viento requeridos, datos y referencias, enclavamiento e hito C3, panel G, acceso desde entrada y una misma pieza compatible, seleccionable y con pose de captura libre. |
| NEXUS F1/F2 | 2 | Dos placas con sensores, dos piezas pesadas distintas seleccionables, bahías alcanzables, volúmenes de seguridad, bandas/umbrales/dos impactos, piezas compatibles con Gravedad+Empuje, contrapeso excluido de habilidades, S2 en el índice Fusion esperado y dependencias Acceso→Refrigeración→Detenido. F2 usa el actuador real con una foto sintética para exponer la banda. |
| Energía | 12 | Seis encuentros: jefe N2, N2-R1, jefe N3, C3, F1 y F2. Tabla B2 real, stock del prefijo sin contar dos veces una cápsula, recarga suelta alcanzable por primer sólido antes del encuentro y presupuesto acumulado. Otro caso por encuentro agota todas las cápsulas/frágiles y energía; comprueba rechazo sin energía, disparo base gratuito, regeneración y reserva/confirmación de cada acción por EnergyRules/AbilityEconomyRules. |
| Estaciones | 8 | Las cuatro estaciones y sus doce poses: IDs, SO firmado, yaw/posición, segmento, referencias comunes, rango/hold, suelo bajo pies y huella, cápsula libre incluyendo actores/cuerpos canónicos, separación y terminal alcanzable desde entrada. |
| SafeRestore | 7 | Censos de enemigos/recargas, misión compartida, exclusión de C3/NEXUS al restaurar N3, binding N2 y alternativas, identidad de cuerpos, polaridad y pose canónica. Incluye los cuatro casos ignorados. |

La búsqueda geométrica de entrada usa una rejilla de 0,5 m sobre suelo a y=0, con apoyo central y cuatro apoyos de huella, ocupación y barrido de la cápsula real en cada arista. Mantiene los cuerpos manipulables como obstáculos; los actores móviles se excluyen de la arquitectura de esa búsqueda. La prueba de poses de restauración **sí incluye** a los actores canónicos. Las consultas usan todas las capas; las pruebas no heredan una máscara que pudiera ocultar sólidos. Las rutas no permiten diagonales, saltos ni atravesar fosos. La sección de la barrera se sondea además cada 0,2 m.

Presupuesto de referencia a costes base, sin descuentos de arma ni recompensa por neutralización:

| Encuentro | Acciones nominales | Coste propio | Coste acumulado del nivel |
|---|---|---:|---:|
| Jefe N2 | Empuje ambiental | 10 | 10 |
| N2-R1 | Gravedad + Magnetismo | 35 | 45 |
| Jefe N3 | Empuje ambiental | 10 | 10 |
| C3 | Magnetismo + Viento | 40 | 50 |
| NEXUS F1 | Empuje para cada una de dos piezas | 20 | 70 |
| NEXUS F2 | Gravedad + Empuje por impacto, dos impactos | 60 | 130 |

Es una cota nominal de las acciones elegidas, no una medición de cuántos intentos necesita un recorrido real. El stock contabiliza energía inicial 100 y cada cápsula suelta una sola vez en el prefijo accesible; no suma frágiles aún cerrados, cápsulas posteriores al acceso ni premios del propio encuentro. La prueba de agotamiento usa cero inicial y todas las cápsulas consumidas: la regeneración recupera hasta 40 tras 3 s a 5/s; comprueba cada combinación y permite esperar entre rejillas/impactos. El resolvedor de coste de prueba devuelve el coste base B2 y no simula descuentos de un arma equipada. No se atribuye a esta comprobación una demostración temporal de movimiento, sellado o impacto.

## Defectos aislados

**1. Alta — Recompensas de los rivales ausentes en las cuatro estaciones.**

- `Assets/_SO/D058/B4/SafeRestore_N2_S0_D058.asset:49` y `SafeRestore_N2_S1_D058.asset:49`: `_enemies` incluye 1004; `_rewards` acaba en 1003.
- `Assets/_SO/D058/B4/SafeRestore_N3_S0_D058.asset:33` y `SafeRestore_N3_S1_D058.asset:33`: `_enemies` incluye 1003; `_rewards` acaba en 1002.
- `Assets/01_Scripts/Composition/OfflineResourceAdapter.cs:61` suscribe todo el censo; concede la recompensa en línea 67. Fusion hace lo mismo en `Assets/01_Scripts/Networking/Fusion/NetResourceWorld.cs:90`. `Assets/01_Scripts/Missions/CampaignSaveRules.cs:44` rechaza una recompensa fuera de `RewardIds`.

Escenario: neutralizar Rival_M3/M4, recibir su recompensa B2 e intentar guardar. La foto contiene una recompensa que ninguna estación del nivel admite. Evidencia de listas y flujo de código, sin ejecución Unity.

Corrección propuesta: añadir 1004 a los dos `_rewards` de N2 y 1003 a los dos de N3, conservar las identidades y actualizar la firma compartida de guardado donde corresponda. No eliminar la recompensa ni relajar el validador. Regresión: `SafeRestore_RecompensasIncluyenATodosLosActoresQueAmbosConductoresPremian`, dos casos ignorados.

**2. Media — Binding persistente N2 anterior a las nuevas plantillas magnéticas.**

`Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity:58879` declara siete `_items` (584250–584256). El catálogo magnético en la misma escena, línea 87045, tiene diez plantillas: añade Caja_Reto_2002, Iman_Cuna_2002 y Caja_Reto_2003. B4 parte 2 exige identidad persistente por plantilla del catálogo. `Assets/01_Scripts/Physics/MagnetismSaveBinding.cs:38` solamente puede capturar los cuerpos incluidos en `_items`.

Escenario de riesgo: una plantilla nueva consigue ocupar el receptor, especialmente Caja_Reto_2003, que admite Gravedad y Magnetismo; el binding no puede describir su captura. La discrepancia de censos está verificada estáticamente; transportar esa caja hasta H no se ha jugado.

Corrección propuesta: completar los IDs estables del binding sin desplazar los siete existentes y actualizar las alternativas de ambos perfiles N2 y su firma. Comprobar en Unity cuáles de las nuevas piezas pueden capturarse realmente y su pose libre; una exclusión deliberada exige justificarla respecto al contrato B4. Regresión: `SafeRestore_N2_TodasLasPlantillasMagneticasTienenIdentidadPersistente`, un caso ignorado.

**3. Alta — Caja_Grande capturada no cabe junto a Caja_04 canónica al restaurar N2.**

`Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity:107041` configura Caja_04 con escala 1,5 y centro `(0;1,15;33)`; el prefab `Assets/02_Prefabs/Manipulables/Caja_Manipulable.prefab` usa BoxCollider unitario centrado. Sus límites son x ±0,75, y 0,40..1,90, z 32,25..33,75. Caja_Grande tiene escala 2 en la escena, línea 112878, y su identidad persistente 584254 se monta en línea 58888.

Ambos SafeRestore N2 admiten esa alternativa (línea 42) y firman centro de captura `(0;2,8;34,5)` en línea 44. Restaurada ahí, Caja_Grande ocupa x ±1, y 1,8..3,8, z 33,5..35,5: intersección con Caja_04 de **0,10 m vertical** y 0,25 m longitudinal. Supera la tolerancia de penetración de 0,02 m de MagnetismPoseSafety. `Assets/01_Scripts/Physics/MagnetismSimulation.cs:228` exige esa pose libre para CanRestoreCapture.

Escenario: mover Caja_04 durante el recorrido, capturar Caja_Grande y guardar. En la escena recién cargada Caja_04 vuelve a su origen y la preparación de la captura encuentra ocupada la pose firmada. Es una inferencia geométrica de los colliders serializados y el código; el fallo de CanRestore debe confirmarse con PhysX.

Corrección propuesta: recolocar el origen canónico de Caja_04 fuera del volumen de Caja_Grande en H, preservando la solución de N2-R1 y los catálogos de ambas composiciones. Si se cambia H en su lugar, actualizar también ancla, geometría firmada de ambos perfiles y firma. No omitir cuerpos de la prueba de seguridad. Regresión: `SafeRestore_N2_CajaGrandeCapturadaDebeCaberConLosDemasCuerposCanonicos`, un caso ignorado; el resto de alternativas conserva su prueba activa.

## Evidencia y pendientes

- **Compilación externa Roslyn:** C# 9, referencias instaladas del proyecto Unity 6000.5.6f1, cero errores y cero advertencias en la versión final. `Temp/D058-n23scene-check/D058N23SceneTests.rsp`, `compilacion.log` y DLL/PDB. No ejecuta Editor, importación, weaver ni Test Runner.
- **Auditoría estática:** lectura de YAML, transformaciones jerárquicas y límites de colliders en `Temp/D058-n23scene-check/Audit.ps1` y `auditoria-estatica.log`. Incluye las secciones físicas de las dos barreras y la resolución de las instancias de cajas. No equivale a PhysX ni a navegación ejecutada.
- **Aislamiento:** OpenScene Single; SO cargados después; guarda solo ante una escena con ruta guardada y cambios; se permite escena sin título del Runner; Physics.simulationMode Script restituido en finally anidado; recarga del archivo y recuperación del SceneManagerSetup; ActivateOffline antes de consultas físicas. No se llama a Physics.Simulate ni se inicializan conductores o Runner. La evidencia sintética se indica en el código.
- **Revisión local:** compilación y revisión completa del archivo nuevo, conteo de casos, UTF-8 y espacios finales. `git diff --check` sobre cambios rastreados; revisión adicional de los dos archivos nuevos aún sin seguimiento.

Claude debe importar el C# y versionar su `.meta`, ejecutar la categoría **D058N23Scene** y el EditMode completo, confirmar los tres hallazgos en Editor y corregirlos en sus escenas/SO antes de retirar cada Ignore. No hay nuevos componentes que conectar en escenas. Tras corregir, revisar el diff añadido, recalcular las firmas afectadas y repetir las pruebas.

Permanece **SIN EVIDENCIA**: ejecución de los 37 casos en Unity, impacto real de los jefes, transporte/sellado de piezas, ventanas temporales de N2-R1/C3/F1/F2, recuperación bajo presión con recursos agotados, Continuar/restauración y paridad en Fusion conectado con host y cliente operadores. La geometría nominal y una foto sintética F2 no certifican estos recorridos ni dos equipos.

## 2.ª vuelta

Base/HEAD conservado: `19dac46880e179d2527bd3f6cea26ea9ef655265`; rama `codex/D058-n23scene`. **En revisión — No verificado en Unity para esta corrección. Sin commit.** Solo se han editado la prueba y esta sección del informe. El `.meta` recibido no se ha modificado.

Antecedente aportado por Claude: **24 PASA, 11 FALLA, 2 ignorados**, de 37 casos. Se conservan sus cambios `RebindGate`, el mensaje de `Context.Common` y la retirada del Ignore de recompensas tras corregir los cuatro SafeRestore. Las cifras y pendientes anteriores pertenecen a la primera entrega: la versión actual declara **35 casos activos y 2 ignorados**. El resultado de esta vuelta aún debe ejecutarlo Claude; no se deduce un «PASA» de la compilación.

### Causa geométrica y corrección

La causa común verificable es la salida del spawn. `N2_CampoMagnetico_D058.unity:124577` y `N3_AccesoNucleo_D058.unity:60411` sitúan **Umbral_Aparicion** en `(0;0,45;5,8)`, escala `(2;0,9;0,4)`, con BoxCollider unitario: ocupa x ±1, y 0..0,9, z 5,6..6. Las pantallas laterales cierran x -12..-1 y 1..12 hasta y=2,6: N2 líneas 91590 y 170933; N3 líneas 36069 y 100872 (nombres y transformaciones siguientes). Un BFS a y=0 nunca sale, aunque la puerta del jefe se haya desactivado. Esto explica que fallen conjuntamente destinos anteriores y posteriores a la compuerta; no demuestra un defecto del nivel.

`PlayerMovementData_Default.asset:15–25` permite caminar a 4,5 m/s, aceleración 30 m/s², salto 1,2 m, gravedad -20 m/s², pendiente 45° y escalón 0,3 m. `PlayerMovementModel.cs:51`, `:63` y `:65` integran esos datos. La búsqueda ahora conserva apoyos a distintas alturas, recorre pendientes/escalones y añade saltos con trayectoria parabólica y aceleración horizontal desde reposo. Cada tramo barre la cápsula; también se comprueba ocupación durante el salto. Ni las pantallas ni el umbral se excluyen. Un salto nominal `(0;0;4,5) → (0;0;7)` dura 0,69282 s y requiere velocidad horizontal máxima 3,99175 m/s: queda dentro de los datos. El cálculo independiente frente al umbral deja aproximadamente **0,1166 m** de separación mínima con radio completo 0,35, sin usar la holgura de consulta. Es geometría nominal, no ejecución de PhysX ni del controlador.

El apoyo exige centro y al menos dos muestras de huella; admite juntas y variación de altura según la pendiente permitida. Se mantiene el radio completo, centro y altura serializados del CharacterController. Solo se eleva la consulta 3 cm, por debajo de su skin de 5 cm, para evitar contactos tangenciales con suelo/rampas; no se reduce el ancho de la cápsula. Se excluyen jugador y Centinelas únicamente del apoyo/barrido de navegación; las piezas manipulables conservan sus sólidos. Las poses de restauración siguen comprobando también los actores. No hay diagonales; los saltos tienen origen y destino apoyados y no pueden atravesar paredes ni techos.

El apuntado usa cada collider sólido del objetivo, su cara cercana, centro y varias muestras interiores. Conserva el **primer sólido real**, incluidos Centinelas que ocluyan, y usa la distancia al impacto para el alcance, como `RaycastInteractionWorld.cs:19–29` y `WindSimulation.cs:72–77`. Un centro lejano u oculto ya no descarta una cara visible. Los triggers y el propio jugador siguen excluidos; para el ancla sin collider se exige visibilidad hasta su punto. No se permite atravesar otra pieza para «encontrar» el objetivo.

| Fallos comunicados | Cambio y evidencia |
|---|---|
| 1–2: compuerta N2/N3 | Se conserva el reenlace de Claude. Hay mensajes explícitos para cierre tras reenlace, aceptación de evidencia, desactivación y cruce de z=19. Las rutas cerrada/abierta incorporan el salto de salida; se conservan la sección física completa y la restauración de máscara. |
| 3–4: acceso a N2-R1/C3 | Ruta desde la entrada con el salto sobre el umbral, sin abrir G ni omitir obstáculos. N2 también tiene `Rampa_Servicio_M5` de unos 20,56° (`N2…unity:171440`), incompatible con una ruta exclusivamente a y=0. Se conserva la exigencia de una misma pieza seleccionable y restaurable en H. |
| 5: prefijo F2, 125 < 130 | Presupuesto secuencial mediante EnergyRules y AbilityEconomyRules: reserva/confirmación real, consumo único de cada cápsula nominal, límite de capacidad y espera entre grupos completos. Detalle debajo. |
| 6–7: terminal S1 N2/N3 | Ruta corregida desde entrada y selección por superficie/primer impacto. Los sólidos de las terminales están en N2 `:59534` (centro visual `(-1,5;0,6;20,5)`) y N3 `:2583` (`(5;0,6;21)`): el destino queda detrás del umbral de aparición. No se acercan las terminales ni se aumenta el rango. |
| 8–9: jefe N2/N3 | El mismo salto permite examinar posiciones de tiro posteriores al spawn, conservando permisos heredados, rango/masa y oclusores. Se mantienen las alternativas nominales de impacto ambiental/caída; no se neutraliza directamente al jefe. |
| 10: dos piezas F1, censo 0 | Se separan elegibilidad y visibilidad para diagnosticar nombres/rutas, posiciones, masas y número seleccionable. Se conservan los filtros: masa mínima, máxima de viento y z>38. N3 `:139568` contiene Caja_P1_25 en `(-4;0,75;40,5)` y `:140917` Caja_P2_25 en `(5,5;0,75;40)`, ambas de 25 kg; existen además P3_60, P4_10 y P5_25. No era un catálogo vacío: el BFS anterior no alcanzaba esa zona. |
| 11: banda F2 | Además de salir del spawn, se permite la rampa de 20° `N3…unity:73795–73797` hacia el tablero con cara superior y=2 (`:114774–114775`). La banda tiene centro y=3,15 y MeshCollider convexo (`:121040`, `:121046`, `:121065`). Se prueban superficies visibles, conservando los sólidos del núcleo. El actuador real y su snapshot sintético F2 se mantienen; no se certifica la transición jugada. |

### Diagnósticos

Las **167 aserciones `Check`** requieren mensaje explícito y añaden método/línea y el contexto geométrico disponible. Las 123 que carecían de texto reciben la expresión comprobada; las de compuerta reciben además una descripción específica de cada transición. `DoesNotThrow` también incluye mensaje. Los fallos geométricos muestran objetivo y ruta jerárquica, pies/ojo/punto, distancia y rango, primer collider golpeado con su ruta, punto y distancia de impacto, **número de puntos de ruta y z máxima**, además del último barrido, ocupación y apoyo. Cuando aún no hubo una consulta se indica expresamente; no se inventa un collider. El fallo de F1 lista también las piezas elegibles y el recuento seleccionable.

### Energía: el stock no es el presupuesto completo cuando se permite esperar

No hay evidencia de que falte una cápsula. El coste acumulado nominal sigue siendo **130** y el stock comunicado por Unity sigue siendo **100 + 25 = 125**. `EnergyRules.cs:47–51` regenera hasta 40 mientras el jugador está activo, a la tasa de la tabla B2, y `:63` aplica el retardo desde el último gasto. La regeneración se admite en ambas composiciones: `OfflineSimulationDriver.cs:248–249` pasa el mismo estado `canAct` para actividad y regeneración; `OfflineResourceAdapter.cs:81` integra el recurso; `NetResourceWorld.cs:147–154` hace lo equivalente para el jugador activo. No hay una exclusión por estar en F2.

Con una sola cápsula, una distribución nominal sin desperdicio es: jefe 100→90; C3 90→50; recoger 25 antes de F1, 50→75; dos empujes F1, 75→55; primer impacto F2 (Gravedad+Empuje), 55→25; **esperar 3 s + 5/5 s = 4 s**, 25→30; segundo impacto, 30→0. La implementación añade 1 ms de margen numérico. No espera dentro de Gravedad+Empuje ni reutiliza la cápsula. Usa el stock accesible del prefijo como presupuesto nominal entre encuentros, sin afirmar una ruta temporal de recogida. Si la ruta corregida descubre más cápsulas, el balance se calcula con ese censo y puede requerir menos regeneración. La prueba separada de agotamiento conserva sus comprobaciones desde cero y espera por grupo. No se modifica ningún dato de juego.

### Verificación y entrega a Claude

- Compilación externa con Roslyn del SDK .NET 10.0.401, `-langversion:9.0` y las referencias instaladas de Unity 6000.5.6f1 mediante el `.rsp` existente: **salida 0, sin diagnósticos**. No se inicia Unity, importación, weaver ni Test Runner.
- Auditoría estática de los YAML y cálculo independiente del salto descrito. Revisión completa de los cambios, mensajes, 37 casos y dos Ignore conservados. No se añade ningún Ignore a los once fallos comunicados.
- Modificados: `Assets/Tests/EditMode/D058N23SceneTests.cs` y esta sección de `docs/QA/D-058/N23_ESCENA_INFORME.md`. Sin cambios de producción, escenas, SO, `.meta`, D058Qa*, Run-D058* ni registros. Sin commit.
- Claude debe volver a ejecutar **D058N23Scene** (35 activos, 2 ignorados) y revisar cualquier fallo con su nuevo diagnóstico antes de integrar. No hay componentes que conectar en el Editor. Permanecen los dos Ignore previos de binding magnético N2 y Caja_Grande, con sus propuestas de corrección en la sección histórica; no se reabre el defecto de recompensas ya corregido por Claude.

El humo y los recorridos 1P/2P citados por el usuario son evidencia aportada por él/Claude; esta corrección no los repite ni sustituye su validación observada. La nueva heurística sigue siendo una comprobación geométrica nominal, no una simulación del transporte, contacto ambiental o presión temporal del combate.
