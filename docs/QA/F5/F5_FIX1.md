# F5-fix1 — entrega de correcciones

**En revisión — No verificado en Unity.** Base/HEAD de partida `b77a1ba`, rama `codex/F5-fix1`. Cambios sin commit para que Claude aplique el diff, importe y pruebe. No se operó Unity ni se modificaron escenas, prefabs, assets, `.meta`, paquetes, ajustes, registros de avance o balance.

## Archivos y decisiones

| Área | Archivos modificados / nuevos |
|---|---|
| Seguridad MAG | `Assets/01_Scripts/Physics/MagnetismPoseSafety.cs`; nuevo `Assets/Tests/EditMode/MagnetismPoseSafetyTests.cs` |
| Comparador | `tools/Compare-Equiv.ps1`, `tools/Test-Compare-Equiv.ps1` |
| Relé QA | Nuevo `Assets/01_Scripts/Contracts/QaObservationMessage.cs`; `Assets/01_Scripts/Networking/Fusion/NetMissionState.cs`, `PlayerSyncCallbacks.cs`; `Assets/01_Scripts/QA/EquivalenceRunner.cs`; nuevo `Assets/Tests/EditMode/QaObservationMessageTests.cs` |
| Ruta N1 | `Assets/01_Scripts/Contracts/EquivalenceSequence.cs`, `Assets/01_Scripts/QA/EquivalenceWorld.cs`; nuevo `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs` |
| Banco sin teclado | Nuevo `Assets/01_Scripts/Contracts/MagnetismQaSequence.cs`; `Assets/01_Scripts/Gameplay/PlayerInputReader.cs`, `PlayerSyncCallbacks.cs`; `Assets/Tests/EditMode/EquivalenceInputTests.cs`; nuevo `Assets/Tests/EditMode/MagnetismQaSequenceTests.cs` |
| Logs MAG | `Assets/01_Scripts/Networking/Fusion/NetMagnetismWorld.cs`, `NetMagnetismBody.cs`, `NetAbilities.cs` |
| Documentación | Este informe; [arnés N1](ARNES/ARNES_CAMPANA.md), [banco MAG y comando Start-CoopLab](MAG/MONTAJE_SANDBOX.md) |

Se retira el único `[Rpc]` del proyecto. `SendReliableDataToPlayer` y el callback ya existente de Fusion 2.1.4 transportan observaciones, con formato explícito UTF-8, validación de tamaño/cabecera/identidad/números, cola anterior al Bind y orden causal por secuencia. La configuración local existente `ReliableDataTransferModes=3` permite cliente↔servidor; no se cambia. Se comprobaron firmas públicas en los XML y el flujo del SDK instalado mediante lectura de IL, sin ejecutarlo. Referencia pública: [INetworkRunnerCallbacks](https://doc-api.photonengine.com/en/Fusion/current/interface_fusion_1_1_i_network_runner_callbacks.html). Solo se activa con argumentos QA válidos; no envía órdenes de juego.

La consulta MAG obtiene el centro/radio del volumen desde geometría **local** y `localToWorldMatrix` trasladada/rotada a destino. No lee `Collider.bounds` propio ni reconstruye centros con `rotation * lossyScale`. Rechaza cizallamiento (hijo rotado bajo escala no uniforme con ejes no ortogonales), como permite la asignación; no intenta reproducir una forma que PhysX no representa. Conserva el margen de consulta y la tolerancia de penetración existentes.

Las poses comparadas necesitan asentamiento continuo, reciente y de una sola época. Todas las posiciones deben tener diámetro ≤0,02 m durante ≥0,25 s; faltas de muestras y movimiento de ida/vuelta producen SIN EVIDENCIA. Las tolerancias de equivalencia permanecen iguales.

El banco automag mueve una caja únicamente con preparación espacial explícita del host; las acciones se ejecutan con frames normales del lector y autoridad normal. T1/T2/T3/T12a comparten las poses corregidas; B espera en refugio y usa dos teletransportes QA registrados. T5 mantiene la caída/captura intencionadas y CP1; T10 conserva las visitas a salida con 0/1 objetivos y añade retiradas al refugio. Ningún guion confirma hitos por sí mismo.

## Evidencia externa y límites

- PowerShell: **61/61** comprobaciones sintéticas del comparador, incluidas ventanas Offline/red, ida/vuelta, oscilación, hueco de un tick, época distinta, muestra obsoleta, cobertura insuficiente y hueco causal del relé.
- Compilación C# externa contra Unity 6000.5.6f1/Fusion 2.1.4 y assemblies de paquetes existentes: los nueve assemblies de juego, QA (`Assembly-CSharp`), EditMode y Networking tests. Avisos de campos serializados/consultas obsoletas; sin errores. **No es build de Unity ni ejecuta el weaver.**
- Runner .NET: **208/208 pruebas puras**, incluidas serialización QA, secuencias N1/automag y regresión. No ejecuta componentes Unity, PhysX, SceneManager ni NetworkRunner. Evidencia local ignorada: `Temp/F5-fix1-check/compile.log`, `compile-qa.log`, `pure-results.log`, `reliable-il.txt`.
- Se añaden **22 casos EditMode**: 9 mensaje, 5 secuencia MAG, 4 seguridad de pose, 3 rayos en N1 y 1 lector MAG. Solo los puros forman parte de las 208 ejecuciones externas. Claude debe correr la suite EditMode completa más los 11 PlayMode, conservar XML/consola y observar las builds.

Riesgos pendientes: contacto/impacto de C2 sobre una IA cuya fase de patrulla cambia durante el arranque cooperativo; LOS/contactos reales en N1; tiempo de entrada del cliente para E durante la visita de 1,25 s a B; captura y cierre/recuperación MAG en dos procesos; envío/recepción real del relé y entregas pendientes al cerrar/reiniciar. El fixture de Rigidbody comprueba expresamente que hay divergencia respecto al Transform antes de consultar. El rechazo de cizallamiento puede mantener una captura/recuperación pendiente hasta normalizar la jerarquía. Las pruebas preparadas no certifican el recorrido continuo ni T7/T8/T9/T11.

## Comandos exactos para Claude

Desde la raíz del proyecto donde aplique el diff, sin argumentos QA para las suites. Importar primero los seis `.cs` nuevos, conservar sus `.meta` y crear `Temp/QA-F5-fix1`. Si ya hay un Editor abierto con ese proyecto, ejecutar las suites en su Test Runner en lugar de abrir otra instancia. Los comandos siguientes son para una instancia exclusiva gestionada por Claude; Codex no los ejecutó:

```powershell
New-Item -ItemType Directory -Path ./Temp/QA-F5-fix1 -Force | Out-Null

& 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe' `
  -batchmode -nographics -projectPath $PWD.Path -runTests -testPlatform EditMode `
  -testResults ./Temp/QA-F5-fix1/editmode.xml -logFile ./Temp/QA-F5-fix1/editmode.log

& 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe' `
  -batchmode -nographics -projectPath $PWD.Path -runTests -testPlatform PlayMode `
  -testResults ./Temp/QA-F5-fix1/playmode.xml -logFile ./Temp/QA-F5-fix1/playmode.log

& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools')
```

Después de construir **ambos procesos con la misma build nueva** en `Builds/F5-fix1/Fracture.exe`, ejecutar N1 (menú configurado para N1), sin sustituir archivos de evidencias anteriores:

```powershell
foreach ($scenario in @('T1','T2','T3','T5','T10','T12a')) {
  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix1/Fracture.exe -Scenario $scenario `
    -OutputDirectory "./Temp/QA-N1/F5-fix1-$scenario-host-r1" -Teleport

  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix1/Fracture.exe -Scenario $scenario -HostScenario Quieto -ClientScenario $scenario `
    -OutputDirectory "./Temp/QA-N1/F5-fix1-$scenario-cliente-r1" -Teleport
}
```

El comando MAG exacto, poses/ángulos y resultados esperados están en [MONTAJE_SANDBOX.md](MAG/MONTAJE_SANDBOX.md). Repetir por rol/variante tres veces con carpetas `r2`/`r3`; añadir los demás casos de regresión del arnés. Revisar `MethodAccessException`/errores (deben desaparecer), `source_seq`/`transport_arrival_tick`, C2 Accepted, causa Impact observada, A/B/victoria y todas las filas SIN EVIDENCIA. Probar además Mision_Laboratorio y N1 1P/2P **sin argumentos QA** para comprobar la inercia. No hay conexiones nuevas de Editor: solo importación/metas, suites y build con la composición ya montada.

## Opinión sobre balance (Claude decide)

No cambié valores. Mantendría primero la curva lineal para este banco y la preparación a 2,55 m: a 6 m el radio de campo no garantiza vencer el rozamiento, y la combinación con gravedad conserva utilidad. Si se quiere que una caja apoyada responda visiblemente a 6 m, probaría después una caída más suave, por ejemplo `Fmax * (1 - (d/R)^2)` dentro del radio, manteniendo los topes actuales. A 6/8 m pasaría de 0,25 a 0,4375 de Fmax, sin aumentar el pico cerca del anclaje. Es una propuesta de balance separada, pendiente de medir 10/25/60 kg, repulsión, captura y límites de velocidad; subir toda la fuerza puede empeorar la llegada/captura. La evidencia actual de 71 N y captura a 2,5 m no basta para fijar valores nuevos.
