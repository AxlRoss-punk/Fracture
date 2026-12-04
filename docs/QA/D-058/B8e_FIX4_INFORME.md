# D-058 B8e-fix4 — Q5b automático

Estado: **En revisión — No verificado en Unity**. Sin commit.

Base y HEAD: `fe04a1c36f2887e54c55838cdfc30d37fe193c43`; rama `codex/D058-B8e-fix4`, worktree `codex-arn`. Dependencias comunicadas por Claude: T1 sintético 6/6 y Q6b 3/3 pasan en tanda 06; Q5b 2P falla. Worktree limpio al comenzar.

## Diagnóstico, en el orden solicitado

1. **Entrada E.** `AutoInput` ya entregaba `interactHeld: true` al guardar. `PlayerSyncCallbacks.cs:374-388` consume el frame y llama a `MapScriptedHeld`; `NetAbilities.cs:245-246` lee `ButtonInteract`. Se ejecutó el mapper real de las DLL de la build, sin leer fuentes adicionales: con captura activa y ticks consecutivos, E llega al botón. Repetir dos muestras distintas con el mismo tick reutiliza la primera; las pruebas definitivas usan ticks 500, 501 y 502. Esto verifica la conversión, no constituye una captura de los inputs del host durante tanda 06.

2. **Ojo y puntería.** `AutoEye` usa el mismo origen que `NetAbilities.cs:241-242`: posición Fusion + `_eyeHeight` (0,6). Para la posición final del log y el collider medido por Claude, ojo = (-3,872461; 1,68; 2,687987), yaw = -99,465495°, pitch = 43,374101°. Distancia al centro = 1,572604 m; entrada al collider = 1,084451 m; umbral de parada = 1,8 m; rango de estación = 2,5 m. El mapper conserva estos ángulos. El segmento hacia la estación recorre z 2,688 → 2,5, fuera del volumen medido de Fragil_01 (z 3,6 → 4,4). No se cambia el movimiento, la altura del ojo ni la geometría.

3. **Foco y selección previa.** El arnés forzaba `AbilityKind.Push` tanto en reposo como al guardar. El log autorizado, leído en `D:/RV/Fracture/QA_Salida/D-058/B8e/Q5b-auto-06/Q5b-2P-Host-N1-r1-none/initial-host.log`, muestra permisos = 0 y armas = 0. En las reglas reales de la build, `WeaponSelectionRules.TrySelect(Push, ...)` rechaza ese estado; la selección inicial `Base/None` sí es utilizable. `NetAbilities.cs:385-388` retorna antes de `SimulateMission` cuando equipamiento rechaza la selección. Este es el corte previo al foco que explica el fallo con Empuje; debe corroborarse en la siguiente ejecución de Unity. La publicación del foco está en `NetAbilities.cs:255-264` y su eco al input en `PlayerSyncCallbacks.cs:402-403`. El log anterior no incluye esos campos: **no se afirma haber observado el foco fijado ni medido su valor en tanda 06**.

   La codificación de la entrada base requiere `BaseShot` registrado: la prueba del mapper devuelve Empuje para `None`, y también para `BaseShot` sin registrar; devuelve `BaseShot` después de `RegisterAbility(BaseShot)`. Por eso el parche usa ese token explícito y comprueba `IsAbilityAvailable(BaseShot)`, condición que usa `OnInput` para registrarlo (`PlayerSyncCallbacks.cs:382`). `NetAbilities.cs:39-42` contempla BaseShot mediante el perfil de campaña. No se concede ninguna habilidad ni se pulsa disparo.

4. **Regla de estación.** `SaveStation.cs:23-26` asigna la generación de objetivo a la época. `SaveStation.cs:33-42` exige estación activa/vinculada, admisión y muestras continuas. `SaveStationRules.cs:47-62` valida contexto, jugador/generación, secuencia, objetivo/generación, E, rango, visibilidad y tiempo de hold. No exige un guardado anterior ni un permiso de Empuje. El contexto de un primer tick con objetivo 0 puede rechazarse; el foco publicado permite que ticks posteriores lleven la identidad correcta, sin inyectarla desde QA.

## Parche

Único archivo de producción modificado: `Assets/01_Scripts/QA/D058QaClosureRuntime.cs`.

- Solo en Q5b automático, reposo y guardado seleccionan `BaseShot`, sin disparar. Es necesario corregir también el reposo para no solicitar Empuje antes de `auto-save`.
- Antes de iniciar el guardado Fusion se exige que la entrada permita BaseShot; si no, se informa explícitamente y no se desbloquea ni se fuerza ningún dato del juego.
- Si guardar vuelve a agotar el plazo, el error incluye disponibilidad de BaseShot, `FocusSaveStation`, `FocusActionTarget`, generación y progreso.
- T1 y Q6b conservan su selección y conducta anteriores. La acreditación sigue exigiendo revisión nueva, estación correcta y persistencia durable confirmada.

No se modificaron fuentes del juego, escenas, prefabs, assets, metas, paquetes, registros compartidos ni estado de guardado. No hay un fallo de juego confirmado corregido o eludido por este parche. Si continúa sin foco con selección base válida, el punto de bloqueo a revisar en juego es `NetAbilities.cs:385-388`; si sí hay foco, los siguientes puntos son la identidad/generación de `PlayerSyncCallbacks.cs:402-403` y las condiciones de `SaveStationRules.cs:47-62`.

## Pruebas ejecutadas

- Compilación del **archivo C# completo modificado** con Roslyn del SDK 10.0.401 contra las DLL reales de `Builds/D058-B8/Fracture_Data/Managed`: salida 0. Aviso CS0436 esperado porque la build también contiene la versión anterior de esta clase; se utiliza la fuente modificada. Información CS9236 en una lambda existente. Esto comprueba tipos y referencias, no reemplaza la compilación de Unity.
- Prueba .NET independiente: **20 comprobaciones pasan**. Ejecuta el cuerpo extraído de `AutoInput` con dobles de avatar/entrada/collider y las estructuras y matemáticas de la build; sustituye únicamente el acceso al reloj por cero. Cubre selección base al esperar/guardar, E sin disparo, parada, ángulos medidos, selección independiente del lector, T1/Q6b, y conversión real a botón/ángulos/selección Fusion durante tres ticks. Incluye rechazo de Empuje y validez de Base/None con permisos/armas cero. Un aviso CS0649 corresponde al campo Orientation del doble de prueba.
- Control de regresión: el mismo ejecutable con el cuerpo de `AutoInput` de `fe04a1c` falla en `Q5b idle preserves BaseShot` (salida 1); el cuerpo corregido termina con `20 checks PASS` (salida 0).
- `git diff --check`: pasa. Revisión completa del diff realizada.

Artefactos locales de pruebas, ignorados por Git, dentro de este worktree: `QA_Salida/D-058/B8e/fix4-tests/` (`Probe.csproj`, `Probe.cs`, `AutoInputProbe.cs`, `baseline-result.txt`, `patched-result.txt`, `Fracture.QA.Fix4.Check.dll`). Para repetir el ejecutable desde la raíz del worktree con las DLL de esa build disponibles:

```powershell
$env:DOTNET_CLI_HOME = Join-Path (Get-Location) 'QA_Salida/D-058/B8e/fix4-tests/dotnet-home'
dotnet build QA_Salida/D-058/B8e/fix4-tests/Probe.csproj --no-restore -p:UseAppHost=false
dotnet QA_Salida/D-058/B8e/fix4-tests/bin/Debug/net10.0/Probe.dll
```

## Pendiente para Claude / QA

Recompilar en Unity y repetir Q5b 2P Host y Client con almacenes QA nuevos. Observar el registro de BaseShot y la llegada del foco a la estación seleccionada, después revisión y estación durable. Si falla, conservar el nuevo diagnóstico completo: distingue falta de selección base de falta de foco o progreso. Los dobles de prueba no verifican el raycast PhysX real, el foco autoritativo, el hold en red ni el guardado durable.

No se necesita conectar nada en el Editor ni crear GUID nuevos. No se abrió Unity, no se ejecutó una build nueva ni se dio Q5b por aprobado. Guías leídas: `using-unity/SKILL.md` y `references/fix-3d-physics-collisions/fix-3d-physics-collisions.md`; se respetó la prohibición de usar el Editor y la lista de fuentes del encargo.
