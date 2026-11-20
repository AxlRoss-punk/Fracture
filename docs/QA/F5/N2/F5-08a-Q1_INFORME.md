# F5-08a-Q1 — Destino N2 ausente

2026-11-20. Rama `codex/F5-08a-Q1`. Base: WIP `6aab84a48e57a18afa2d283a1e5b0a873f94ad98`.

**En revisión — No verificado en Unity.** Implementación y validación sintética del guion Q1 de `docs/LevelDesign/F5-08a_BLOQUE2_INFORME.md:70`. No se ejecutó Editor, build de Unity ni Player. Los cambios se entregan sin commit; no se modificaron los nueve archivos de producción autorizados como lectura, escenas, assets, prefabs, configuración ni registros de Claude.

## Observación de «N2 no disponible»

`CampaignQaRuntime` se suscribe al evento público `FusionCampaignAdapter.SnapshotChanged`, el mismo que consume `NetHud`. Registra `[QA-Campaign-Control]` con `eventName=campaign_snapshot`, `detail=SnapshotChanged`, fase, nivel actual/destino, mensaje, `CanRestart`, RunId, época, operación, sala, PlayerRef y miembros activos. Solo emite al cambiar los valores relevantes; no deduce indisponibilidad por la ausencia de una carga.

El validador exige en **ambos peers** la publicación `Unavailable`, nivel N1, destino N2 y la razón real `N2 aun no disponible en esta version`. `presentation` es el texto derivado con `CampaignPresentation.Format`, igual al usado por la presentación de campaña: comprueba victoria, razón, R y menú. Es evidencia del estado/texto publicado, no una captura visual del HUD. La réplica de misión puede llegar después del evento; las muestras posteriores exigen misión completada, pareja lista y composición única.

La capacidad `q1-v2;snapshot-event;retry-scripted-input;scenes=...` y `n2Available=false` comprueban además la tabla real del Player mediante `SceneUtility`, conservando el WIP. Esta comprobación complementa el evento; por sí sola no aprueba Q1.

Se toman muestras explícitas antes y después de esperar `Ceiling(VictoryCountdownSeconds) + 2` segundos. Se exige superar el aviso tanto en UTC como en ticks × delta del runner, permanecer en N1/Unavailable con la misma identidad y conservar el progreso QA N1. Se rechazan eventos de carga/escena N2, guardados N2, cambios de PlayerPrefs o recargas durante la espera. La duración procede de `CampaignData`; no se fijan cinco segundos en el runner.

## R y cierre

La orden secuenciada `id retry`, solo con campaña QA válida en `Unavailable`, conecta temporalmente `CampaignQaRuntime` a `PlayerInputReader.ScriptedInput`, puerto QA ya usado por `EquivalenceRunner`. Implementa `IScriptedInputClock` para usar tiempo de entrada. Primero suelta R durante 0,5 s de simulación y luego mantiene `PlayerInputFrame.RetryHeld` durante `NetLife.RestartHold + 2` segundos como máximo. El margen pertenece al arnés; el umbral de juego sigue procediendo de los datos de vida.

La entrada recorre el mapper/`NetPlayerInput` y el procesamiento de R de `NetLife` del host. El arnés no llama a `RequestRestart`, `RestartMission` ni `LoadScene` para repetir campaña. Se registran `retry_armed` y `retry_input` (`released`, `held`). Al empezar la carga se retira la inyección y no se reactiva el guion T1 sobre el mundo que se está retirando. El hook no se instala como entrada de arranque de la escena nueva.

El runner envía R **desde el cliente**, exige una sola carga autoritativa de N1, llegada confirmada de ambos con época y operación mayores, mismo RunId/runner/sala/PlayerRef/pareja y misión limpia. El progreso continúa en N1. R ya está automatizada por la entrada QA; no queda como paso manual de Q1. Esto no cubre el teclado físico, R desde ambos roles ni las fronteras de tick de Q3.

Después envía `menu` primero al cliente y luego al host. Esa orden ya usa `SessionDebugMenu.ReturnToMenu`, ruta de F10. Exige `Closing` e `Inactive` entre la orden y `command_done`, seguido de muestra de menú con cero runners, gateways, avatares, mundos, estados de misión/campaña y drivers Offline activos. También se exige un solo estado de campaña durante la espera y tras R. La terminación posterior de los procesos por el lanzador no sustituye este cierre observado.

## Ejecución por Claude

Desde la raíz del checkout que contenga estos cambios, con ambos procesos usando la misma variante:

```powershell
./tools/Run-CampaignQ456.ps1 -Case Q1 `
  -NoN2Build ./Builds/F5-lote2127s-sinN2/Fracture.exe `
  -OutputDirectory ./QA_Salida/CampaignQ456/Q1-real-01
```

La carpeta de salida debe ser nueva. `-Visible` permite ver las ventanas. El runner crea sala y claves PlayerPrefs QA independientes por rol, conserva argumentos, ruta y SHA-256 del ejecutable en `q456-run.json`, y produce logs por peer y `q456-result.json`. `-Case All -Build <normal> -NoN2Build <sinN2>` añade Q1 a los ocho casos anteriores; sin la variante, All informa que Q1 se omitió.

**La variante preparada debe incorporar estos hooks nuevos.** Una build anterior a este cambio, aunque excluya N2, carece de la publicación/entrada `q1-v2` y el runner la rechaza. Claude debe actualizar esa variante manteniendo N2 fuera de Build Settings antes de obtener evidencia real. No se ha ejecutado ni inspeccionado el exe indicado. No se solicitan cambios de reglas o del catálogo para suplir la exclusión.

Para volver a validar evidencia existente, sin arrancar procesos:

```powershell
./tools/Run-CampaignQ456.ps1 -ValidateOnly `
  -OutputDirectory ./QA_Salida/CampaignQ456/Q1-real-01
```

## Verificación realizada

- **104/104 fixtures sintéticos** de `tools/Test-CampaignQ456.ps1`, ejecutado desde la raíz: 69 anteriores y 35 Q1 (dos positivos y 33 negativos). Incluyen publicación antes de réplica de misión, falta de evento/razón/presentación, variante incorrecta, espera corta/simulación parada, progreso N2, carga prematura/duplicada/del cliente, R sin entrada o sin liberación/pulsación, identidad/época divergentes y cierre incompleto. Evidencia: `QA_Salida/F5-08a-Q1/synthetic-final-v2/tests.json` y subcarpetas con logs/manifiestos/resultados sintéticos.
- **39/39 pruebas puras NUnit**, sin Unity nativo: `CampaignQaControlTests` (33) y `CampaignQ1Tests` (6). El segundo fixture usa catálogo y almacenes en memoria, prueba N2 excluido/deshabilitado con avisos de 0/5/12,5 s, publicación por evento, espera, despacho único de R, identidad/época y progreso independiente conservado en N1. Ejecutor externo temporal: `Temp/F5-08a-Q1-pure/`; salida: `QA_Salida/F5-08a-Q1/pure-tests.log`.
- **Compilación C# externa de 11 ensamblados**, incluido `Assembly-CSharp` QA y EditMode, con referencias locales de Unity/Fusion ya importadas. Evidencia: `Temp/F5-08a-Q1-compile/compilacion.log`. No ejecuta Unity, weaving ni una build de jugador.
- Revisión completa del diff y `git diff --check`. Las verificaciones anteriores prueban código/validador; no acreditan Q1 real.

Pruebas sintéticas reproducibles desde la raíz:

```powershell
./tools/Test-CampaignQ456.ps1
```

Si la política local impide ejecutar el archivo, se puede ejecutar su texto sin cambiar dicha política, siempre desde la raíz:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path (Get-Location) 'tools/Test-CampaignQ456.ps1'))))
```

## Archivos y pendientes

Modificados: `Assets/01_Scripts/Contracts/CampaignQaControl.cs` (buzón/generador QA puro), `Assets/01_Scripts/QA/CampaignQaRuntime.cs`, `Assets/Tests/EditMode/CampaignQaControlTests.cs`, `tools/Run-CampaignQ456.ps1`, `tools/Test-CampaignQ456.ps1`. Nuevos: `Assets/Tests/EditMode/CampaignQ1Tests.cs` y este informe. `tools/CampaignQa.Common.ps1` conserva los cambios de selección del WIP, sin diff adicional.

Claude debe revisar/importar el código, generar/versionar el `.meta` del test nuevo, ejecutar EditMode completo y la variante QA actualizada. No hay componentes que conectar en escenas/prefabs: el control sigue naciendo por CLI QA. Debe registrar commit/build, hash y evidencia real antes de marcar Q1 completado.

Riesgos pendientes: orden real de callbacks y réplicas, weaving, referencias serializadas y recarga nativa de N1 con la misma sesión. Las pruebas sintéticas no los reproducen. La observación automática comprueba snapshots y texto derivado, no la visibilidad del HUD. Dos procesos en un PC no sustituyen pruebas en dos equipos; Q3 y la pulsación física de R/F10 quedan fuera de esta evidencia.
