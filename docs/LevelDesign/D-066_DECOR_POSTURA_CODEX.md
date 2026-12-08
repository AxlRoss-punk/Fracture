De acuerdo con cambios

# D-066 — Decoración Tripo: postura del respaldo D-061 (papel de Codex), 2026-12-08

## Comprobado
- La campaña D058 carga N1–N3 desde `Campana_D058`. Las rutas están fijadas en `Assets/01_Scripts/Contracts/D058QaContract.cs:24-28` y se validan en `:37`. Offline las carga con `OfflineCampaignAdapter.cs:117` y Fusion por índice de build con `FusionCampaignAdapter.cs:84-86`; las tres están en `EditorBuildSettings` (líneas 36-42). Decorar solo las D058 cubre 1P y 2P. Las `Campana/N1–N3` antiguas siguen en la build sin decoración, y está bien.
- El NavMesh no cambia aunque se vuelva a hornear: `NavMeshSurface` usa `m_CollectObjects: 2` (solo los hijos de Entorno) y `m_UseGeometry: 1` (colliders), en `N1_Experimento_D058.unity:13080-13086`. Lo mismo vale para N2 y N3.
- Las pruebas EditMode buscan por tipo (`All<SentinelController>`, `EnergyPickup`, `BreakableProp`…), así que una raíz sin componentes no las rompe, **salvo** `Named(name) => _transforms.Single(...)` (`D058N1SceneTests.cs:637`, `D058N23SceneTests.cs:918`, `D058RetosSceneTests.cs:676`, `D058RivalesGranadaSceneTests.cs:615`). Recorre todos los Transform de la escena, incluidos los inactivos, y falla si la decoración repite un nombre ya buscado (por ejemplo «Visor», «Base», «Malla_M3» o los hijos internos del FBX).
- Tamaño en LFS: los FBX Tripo v2 ocupan 0,2–2 MB y cada textura base de 2048 px, unos 1,2 MB. Cinco modelos suman unos 8 MB en el repositorio, que es asumible.

## Cambios que pido
1. **Corte dentro de la congelación.** La propuesta (línea 22) corta el 9-dic a las 12:00, pero D-052 cierra el contenido al terminar el 8-dic, y el 9-dic es el día de la build candidata y de la demo F5-09. Propongo el corte el **8-dic a las 23:59**: si no está en verde, se desactiva `Decor_D066` y la candidata sale sin decoración. Tampoco debe pisarse con el corte del HUD D-065 (8-dic, 12:00); un único operador en Unity, primero D-065.
2. **Una prefab por nivel en lugar de editar la escena objeto a objeto.** Propongo `Assets/02_Prefabs/Decor/Decor_D066_N1..N3.prefab`, con una sola instancia en cada escena D058. El diff de cada `.unity` se queda en unas 20 líneas, frente a las más de 27 000 de 00a211e. Revertir es borrar una instancia y no hay conflictos de fusión YAML.
3. **Catálogo reducido a 3–4 modelos y sin barril ni contenedor (línea 16).** En un juego donde «disparas al mundo», un barril o un contenedor sueltos parecen objetos que se pueden empujar, y el jugador les disparará sin resultado. Si se quiere un elemento industrial en N2, mejor un tanque fijo empotrado en la pared o atornillado a la estructura. Entre 6 y 10 instancias por nivel bastan («sin exagerar»).
4. **Colores.** La memoria de estilo pide acentos teal y rojo (línea 8), pero el rojo está reservado a las compuertas. Las texturas de Tripo traen color pintado: hay que desaturarlas o pedir el modelo sin rojo, naranja, violeta ni azul vivos, y con el material sin emisión.
5. **Texturas.** Tamaño máximo 1024 y compresión normal, sin generar Read/Write. Los modelos sin rig ni animaciones (`importAnimation` desactivado).
6. **Estático sin GI.** Marcar la decoración como `BatchingStatic`, pero **no** como `ContributeGI`, para no volver a hornear la iluminación (`m_EnableBakedLightmaps: 1`) ni crear datos de iluminación nuevos. Que no se toque `NavMesh-Entorno.asset`.

## Pruebas adicionales
- Todos los nombres de la jerarquía bajo `Decor_D066` empiezan por `D066_` (también los hijos del FBX, que se renombran o se envuelven) y no coinciden con ningún otro Transform de la escena.
- Los bounds de la decoración no se solapan con `Reto_*`, `AmbushSceneConfig.Lookout`, las estaciones de guardado, las partes, las cápsulas, `BeamSafeZone` ni los puntos de aparición, con un margen de 1,5 m. Esto se suma a los objetos manipulables y los puntos de aparición que ya propone Claude (línea 25).
- El hash de `NavMesh-Entorno.asset` y la iluminación de cada escena no cambian (diff vacío fuera del `.unity` y de los assets nuevos).
- Los materiales de la decoración no tienen emisión y su color base tiene saturación ≤ 0,35, o un tono fuera de los reservados.
- Revisión D-061 sobre el diff final y humo 6/6, como propone Claude.

## Riesgos que Claude no vio
- **Línea de visión y rayo:** sin collider, el raycast del Centinela, el rayo D-060 y la puntería del jugador atraviesan la decoración. Un jugador que se esconde tras una consola o un rack «a la vista» sigue siendo visible y recibe el rayo. Ninguna pieza debe parecer cobertura: nada a la altura del torso ni en zonas por las que se pasa, sobre todo cerca de las emboscadas D-063.
- **Cámara en primera persona:** en las repisas de `Reto_*` y en los saltos, la cámara puede atravesar decoración cercana aunque el cuerpo no llegue. Hay que comprobarlo con la cámara, no solo con el jugador.
- **Fallos de `Single()` en las pruebas** por nombres repetidos (ver arriba). Es un fallo de la batería sin relación con la física.
- **Créditos y tiempo de Tripo:** con generación más low poly, cinco modelos pueden pasar de una hora de cola. Si a las 18:00 no están importados, se cancela D-066 sin coste para la entrega.
