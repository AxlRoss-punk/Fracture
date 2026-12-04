# D-058 — Pruebas EditMode de los retos de partes

Base: `ee35c0352e24708da543ae038af428de56b3cdc8`. Rama: `codex/D058-retosQA`.

**Estado: En revisión — No verificado en Unity.** No se abrió ni ejecutó Unity, no se ejecutó PhysX y no se hizo commit.

## Entrega y fuentes

- Nuevo: `Assets/Tests/EditMode/D058RetosSceneTests.cs`, dentro del asmdef EditMode existente, sin modificarlo.
- Nuevo: este informe, `docs/QA/D-058/RETOS_TESTS_INFORME.md`.
- Evidencia auxiliar local, no destinada a integración: `Temp/D058-retosQA-check/D058RetosSceneTests.rsp`, `D058RetosSceneTests.dll` y `compilacion.log`.

Leídos `AGENTS.md`, `docs/LevelDesign/D-058_B3b_INFORME.md` completo (incluido el punto 6 de montaje), los scripts y assets implicados y los `git show --stat` de `7532b45`, `0c41950` y `ee35c03`. Los tres informes solicitados de `QA_Salida` no existen en este worktree; se leyeron sus copias del mismo proyecto en `D:/RV/Fracture/QA_Salida/D-058/retos_B3b_s6.md`, `D:/RV/Fracture/QA_Salida/Codex/D-058/revision_retos_B3b.md` y `revision_retos_B3b_2.md`.

Se aplicó `unity:using-unity` y se leyó `references/fix-3d-physics-collisions/fix-3d-physics-collisions.md`. La prohibición del encargo de ejecutar Unity prevalece sobre las indicaciones de la guía para operar el Editor. Consultadas las referencias oficiales 6000.5 de [Physics.Simulate](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/physics/simulate), [Physics.simulationMode](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/physics/simulationmode) y [RestoreSceneManagerSetup](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityeditor/scenemanagement/editorscenemanager/restorescenemanagersetup).

## Cobertura escrita: 17 casos

| Casos | Verificación |
|---|---|
| 3 de montaje, N1/N2/N3 | Sufijos ordenados y sin duplicados de `_initialBodies` y `_bodyTemplates`; registros magnéticos/de viento correspondientes; SO, capacidades, masas, escalas, materiales, cuerpos dinámicos y sin restricciones. Captura real mediante `NetWorldLayout.TryGetBody`, incluido `BodyEntry.Magnetic`, y aplicación mediante `TryApplyBody`, también sobrescritura de material con `null`. Grupos y partes con sus nombres exactos. |
| 4 de geometría, 1003/2002/2003/3002 | Paso inicialmente cerrado; rayos de E de 2,5 m desde la altura de la cámara real, sobre suelo/peldaños exteriores y siete alturas de salto hasta 1,2 m. Regresión explícita de la cámara `(11; 2,8; 34)` de 1003, con puntos del sólido dentro del alcance y oclusión por la baranda corregida. |
| 4 de física positiva | 1003 con `ManipulableBody.ApplyGravity` real por reflexión y avance mediante `ManipulationRegistry.Simulate`; 2002 con cargas opuestas y velocidades de `MagnetismRules`; 2003 con `ApplyPush` real, verificando Δv = −80/15; 3002 con comandos, generaciones e integración de `WindRules`, 150 pasos activos y caducidad en el paso 150. |
| 4 controles negativos | 1003: Empuje contra el tope. 2002: Empuje rechazado por masa de 100 kg. 2003: carga magnética solitaria sin pareja y fuera del radio del anclaje. 3002: Empuje de 80/80 = 1 m/s. La abertura debe permanecer por debajo de 0,8 m durante todos los pasos observados. |
| 2 regresiones de capacidades | Gravedad rechazada con `MissingCapability` en 2002 y 3002; conserva gravedad natural y paso cerrado. |

Los cuatro positivos exigen una abertura de **al menos 0,8 m**, libre durante toda la altura del jugador (1,8 m), una cápsula real de 0,8 m de diámetro que quepa en ella y una pose libre desde la cual un rayo alcance la parte tras resolver. Los casos físicos comprueban primero el bloqueo inicial y tras 0,5 s en reposo; no basta con verificar que la caja se mueve.

Los tipos Offline/Fusion se acceden mediante componentes, `SerializedObject` y reflexión, porque el asmdef EditMode no referencia esos ensamblados. No se añadió `InternalsVisibleTo` ni se cambió producción.

## Valores fijados y supuestos del arnés

Estos valores proceden del montaje y los SO de la base; son expectativas de regresión, **no resultados medidos en esta sesión**.

| Elemento | Expectativa |
|---|---|
| Registros N1 | 12 cuerpos iniciales Offline; 9 plantillas Fusion. Último: `Caja_Reto_1003`. |
| Registros N2 | 15 cuerpos iniciales; 10 plantillas. Últimos, también en Magnetismo: `Caja_Reto_2002`, `Iman_Cuna_2002`, `Caja_Reto_2003`. |
| Registros N3 | 16 cuerpos iniciales; 12 plantillas. Último, también en Viento: `Caja_Reto_3002`; ausente del registro de Magnetismo. |
| Datos de cuerpos | 1003, imán y 2003: `ManipulableData_Caja`, Push + Gravity. 2002/3002: `ManipulableData_Caja_SoloEmpuje_D058`, solo Push. |
| Masas y escalas | 1003: 25 kg; 2002: 100 kg; imán: 150 kg; 2003: 15 kg; 3002: 80 kg. Cajas: escala 1,5 uniforme; imán: `(1,2; 3; 0,8)`. |
| Elegibilidad magnética | Sí para las dos cajas y el imán añadidos de N2; no para las cajas añadidas de N1 y N3. Solo la caja añadida de N3 tiene `WindBody`. |
| Materiales | Caja 2002: `Deslizador_Metal_D058`, fricción estática 0,06/dinámica 0,04. Otras cajas e imán añadidos: material `null`. Carril 3002: `Suelo_N3_Deslizante`, ambas fricciones 0,12. Materiales explícitos sin rebote, combinación de fricción Minimum. |
| Empuje | Impulso 80 N·s; límite de masa 80 kg; dirección −X en 2003, +X en controles de 1003/3002. Datos leídos de `AbilityData_Empuje`. |
| Gravedad | Masa máxima 100 kg; factor −0,15; ascenso máximo 0,5 m/s; duración 5 s; referencia 25 kg; escala mínima 0,25; damping adicional 0,1. Una aplicación a 1003, observada durante 4,5 s, antes de caducar. |
| Magnetismo 2002 | Radio 8 m; fuerza de par 300 N, máximo resultante 450 N; velocidad máxima 6 m/s. Caja negativa, imán positivo, ambos dinámicos; se aplican las velocidades calculadas por las reglas a ambos. Se verifica la fuerza inicial `300·(1−d/8)` y la reacción opuesta. |
| Viento 3002 | +X; 8 m/s² durante 3 s, límite horizontal 6 m/s, masa máxima 80 kg. Se usa la identidad registrada y `WindBody.Epoch` real; se conserva la velocidad vertical. |
| Simulación | Paso fijo 0,02 s. Reposo previo 25 pasos (0,5 s); positivos 2002/2003/3002 y sus negativos: 150 pasos (3 s); 1003: 225 pasos (4,5 s). Regresiones de capacidades: 150 pasos. No se congelan ni reposicionan cajas o imán para hacer pasar el caso. |
| Jugador y recogida | `Jugador`: altura 1,8 m, radio 0,35 m; cámara a 1,6 m; salto del SO de movimiento 1,2 m; alcance del SO de interacción 2,5 m. Máscara del `RaycastInteractionWorld` serializado; primer sólido, triggers ignorados. |

La abertura se mide por unión de intervalos sólidos de los colliders actuales en una sección de 2 cm alrededor del plano X de la puerta: X=8,45 (1003), −8,65 (2002/2003), 9,15 (3002). Los extremos Z se obtienen de la baranda/pared y muros nombrados del reto; el suelo de 1003 es la cara superior de `Repisa`. La cápsula usa separación vertical de 2 cm respecto al suelo para evitar confundir contacto con penetración.

Las poses finales de recogida son pies `(10; 1,75; 36,85)`, `(−10,1; 0; 35)`, `(−9,5; 0; 52,4)` y `(10,1; 0; 20,9)`, respectivamente. Se verifica que estén libres; no se teletransporta ni conduce al jugador para llegar a ellas.

## Alcance y límites de la evidencia

La geometría usa una cuadrícula horizontal de 0,25 m en 9×9 m alrededor de cada parte, siete alturas y 27 puntos interiores del collider (centro, caras, aristas y esquinas). Requiere más de diez poses exteriores libres y registra su número y los rayos próximos al alcance. Las zonas exteriores se delimitan según este montaje; se excluyen los interiores protegidos y se consideran suelo bajo y peldaños de N1. Es un muestreo de regresión local, no una demostración exhaustiva para todas las posiciones, escaladas o saltos con desplazamiento horizontal. El salto se representa elevando el origen de cámara, sin integrar el motor del jugador. La unión de AABB es conservadora cuando una caja gira; la comprobación adicional de cápsula usa colliders reales. No certifica el trayecto completo a través de la puerta ni la escalera y su tope.

Se activa `Composicion_Offline` y se mantiene apagada `Composicion_Red`. EditMode no conduce automáticamente los componentes ordinarios; el arnés registra los cuerpos y llama explícitamente a reglas e integración física. Las solicitudes de habilidades ya están validadas: no se prueba adquisición de permisos, entrada, selección, energía, cooldown, inventario ni confirmación efectiva de recogida. La captura del mecanismo principal de N2 se excluye al probar el par local; se conserva la posición/signo reales de su anclaje y la prueba comprueba que la fuerza inicial procede del par. El control de 2003 cubre una carga sin pareja; no declara que Empuje sea la única solución posible con otros cuerpos o habilidades.

El catálogo Fusion y su copia de datos/materiales/elegibilidad se comprueban como contrato de montaje. No hay sesión Fusion ni prueba del ciclo `Spawned`, física host/cliente, latencia o entrada tardía.

## Verificación realizada

- Compilación externa con Roslyn, `-langversion:9.0`, usando las referencias del proyecto generadas por Unity **6000.5.6f1**: **exit code 0, cero errores y cero advertencias**. Solo se compiló el archivo nuevo; no se lanzó Unity, NUnit ni PhysX. Respuesta y registro en `Temp/D058-retosQA-check/`.
- Revisión estática del archivo completo, sufijos serializados, componentes, SO y materiales de las tres escenas de la base.
- `git diff --check` y comprobaciones `--no-index --check` de los dos archivos nuevos: sin errores de espacios. El estado final solo añade el test y este informe.
- No se atribuyen a estas pruebas los 3242/3242 del informe anterior: son evidencia previa de Claude.
- **Ninguna prueba marcada `[Ignore]`**: no se ha observado un defecto nuevo mediante ejecución. No se ocultaron casos por falta de Editor. Si Claude identifica un fallo del producto al ejecutarlos, corresponde documentar el escenario y aplicar `[Ignore("motivo concreto")]` al caso afectado, sin cambiar producción dentro de este encargo.

## Pendiente de Claude

1. Importar el C# y versionar su `.meta` generado por Unity junto con el script. No hay nuevas conexiones de escena o prefab que realizar.
2. Ejecutar EditMode filtrando `Fracture.Tests.EditMode.D058RetosSceneTests` (17 casos), con escenas guardadas y limpias o una escena vacía. El arnés declara Inconclusive antes de abrir escenas si detecta cambios pendientes o una escena sin ruta con objetos, para conservar trabajo del Editor.
3. Verificar resultados, consola y descarte de cambios temporales: cada caso reabre su escena sin guardarla y restaura la configuración anterior de escenas; `simulationMode` vuelve a su valor previo en `finally`, incluso si falla la prueba o la restauración.
4. Confirmar recorridos completos de las cuatro partes en Offline y host/cliente, incluidas alternativas, salto y paso real por los huecos. Eso sigue pendiente; no se marca Completado.

No se modificaron escenas, producción, asmdefs, assets, metadatos, registros compartidos ni archivos QA B8 (`D058QaRuntime`, `D058QaContract`, `tools/Run-D058*`).
