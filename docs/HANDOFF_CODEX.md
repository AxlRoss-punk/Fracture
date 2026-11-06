# F2-05 — Ajustes menores del HUD

Fecha: 2026-11-05. Estado: **En revisión — No verificado en Unity**.

- Worktree: `D:/RV/Fracture/.worktrees/codex`.
- Rama: `codex/F2-05-hud-ajustes`, creada desde `claude/F2-05-victoria` por instrucción del usuario.
- Commit base y HEAD: `592b18c2b644b84a306cc3763e857ab1de5502ed`. Los cambios quedan sin commit, push ni integración.

## Cambios

La línea de objetivo ahora comprueba `MissionSnapshot.IsCompleted`: tras ganar muestra exactamente «Misión completada». Antes de la victoria conserva el progreso y, con los dos estabilizadores activos, «Estabilizadores 2/2 — Llega a la salida».

Los segundos del HUD se formatean con un decimal y cultura explícita `es-ES`, independiente de la cultura del sistema. Recargas y progreso de R comparten `HudPresentation.DecimalSeconds`; por ejemplo, «1,8 / 4,0 s». Las recargas vencidas siguen vacías y R puede mostrar «0,0 / 4,0 s». El reloj de victoria mantiene `mm:ss`.

Se revisaron `ObjectiveView`, `PlayerStatusView`, `AbilitySlotView`, `HudPresenter` y la entrega de snapshots desde `OfflineHudComposition`/`MissionDirector`: ya propagan el estado necesario; no requieren cambios.

## Archivos tocados

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/UI/HudPresentation.cs` | Prioridad de victoria en el objetivo y formato decimal compartido. |
| `Assets/01_Scripts/UI/PlayerStatusPresentation.cs` | Usa el formato compartido en ambos números del aviso de R. |
| `Assets/Tests/EditMode/HudPresentationTests.cs` | Coma decimal bajo `en-US` y `es-ES`, redondeo, cero visible/recarga vencida y expectativa del texto de `AbilitySlotView`. |
| `Assets/Tests/EditMode/PlayerStatusPresentationTests.cs` | Expectativa con coma y casos de R con cero y 1,8 s bajo ambas culturas. |
| `Assets/Tests/EditMode/MissionPresentationTests.cs` | Objetivo tras victoria y prueba de `ObjectiveView`: salida abierta → victoria → reinicio → limpieza. |
| `docs/HANDOFF_CODEX.md` | Este informe, creado para la entrega. |

No se modificaron escenas, prefabs, `.asset`, `.meta`, `ProjectSettings`, paquetes, registros de avance ni `.docx`. No hay scripts nuevos ni GUID pendientes.

## Verificación ejecutada

1. Compilación externa con Roslyn de .NET SDK 10.0.401, C# 9 y referencias administradas locales de Unity/NUnit: `Fracture.Contracts`, `Gameplay`, `Physics`, `Missions`, `AI`, `UI`, `Offline` y todos los fuentes de `Fracture.Tests.EditMode`, sin errores. El compilador externo emite advertencias CS0649 sobre campos serializados existentes.
2. Antes de corregir producción, las pruebas actualizadas detectaron **38 casos aprobados y 8 fallidos**: siete por puntos decimales y uno por el objetivo de victoria.
3. Tras corregir producción se recompilaron `Fracture.UI` y `Fracture.Tests.EditMode`: **46 casos puros aprobados, 0 fallidos** de `HudPresentationTests`, `PlayerStatusPresentationTests` y `MissionPresentationTests`. Se ejecutaron mediante un programa temporal que invoca los casos y las aserciones NUnit bajo .NET; no mediante Unity Test Runner.
4. **Tres pruebas de componentes no ejecutadas**, aunque sus fuentes compilan: `Slot_AppliesSelectionFillAndRemainingText`, `MessageView_IgnoresDuplicatesAndClearsAtExpiry` y `ObjectiveViewRefreshesOnVictoryAndMissionRestart`. Necesitan Unity.
5. `git diff --check`: sin errores de espacios. La carpeta principal conserva la rama y el commit originales, sin cambios de trabajo.

Artefactos locales de verificación, ignorados por Git: `Temp/F2-05-hud-ajustes-check/`. Contiene el ejecutor `HudPureRunner.cs`, los `.rsp`, ensamblados y registros `baseline-compile-results.log`, `baseline-results.log`, `final-compile-results.log` y `final-results.log`. Se usaron comandos en línea al estar deshabilitada la ejecución de `.ps1`; no se cambiaron políticas de seguridad.

Para repetir la comprobación final desde este worktree, usando los artefactos locales:

```powershell
dotnet 'C:/Program Files/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll' '@Temp/F2-05-hud-ajustes-check/Fracture.UI.rsp'
dotnet 'C:/Program Files/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll' '@Temp/F2-05-hud-ajustes-check/tests.rsp'
dotnet Temp/F2-05-hud-ajustes-check/HudPureRunner.dll
```

No se abrió ni ejecutó Unity, tampoco en batch, ni se usaron herramientas MCP de Unity. No se ejecutó la suite completa en Unity ni pruebas PlayMode.

## Pendiente para Claude

No hay conexiones nuevas en el Editor: se mantienen componentes y referencias serializadas existentes. Revisar el diff respecto del commit base, importar los cambios y ejecutar la suite EditMode, incluidas las tres pruebas de componentes pendientes.

En `Mision_Laboratorio`, comprobar visualmente:

1. Progreso 0/2 y 1/2; con 2/2 antes de entrar a la salida todavía se indica «Llega a la salida».
2. Al ganar, la línea de objetivo cambia a «Misión completada»; el aviso de estado conserva el tiempo final y la instrucción de R. Repetir con ambos órdenes de estabilizadores.
3. Tras pulsar R y recargar, el objetivo vuelve a 0/2.
4. Mantener R durante la misión: cero, fracciones y duración total usan coma y un decimal; alrededor de 1,8 s se ve «1,8 / 4,0 s». Se conserva el cambio de instrucción al superar el umbral del checkpoint.
5. Recargas de empuje y gravedad con coma decimal, que desaparecen al vencer; regresión del HUD en `Sandbox_Laboratorio`.

Solo después de estas verificaciones corresponde registrar evidencia, actualizar los registros e integrar.
