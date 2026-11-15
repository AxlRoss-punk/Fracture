# F5-fix2 — ventanas de patrulla y observaciones autoritativas

**En revisión — No verificado en Unity.** Worktree `.worktrees/codex`, rama `codex/F5-fix2`, base/HEAD `451882a` de `claude/F5-N1`. Sin commit. Filas 6–7 del lote aprobado. No se operó Unity ni se modificaron escenas, prefabs, assets, `.meta`, paquetes, ajustes o registros de avance.

## Archivos y decisiones

| Archivos | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Espera pura, acotada e idempotente; ventanas leídas del mundo y presupuesto para el observador. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Observa S1/S2, registra espera y prepara al operador desde un refugio con el mecanismo QA existente. Separa neutralización replicada de confirmación autoritativa. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | CSV con tiempo transcurrido completo; observador/watchdog cubren las esperas; lista común del relé y tick original. |
| `Assets/01_Scripts/Contracts/QaObservationMessage.cs` | Lista de eventos reenviados y extracción del `source_tick` original. No cambia el formato binario ni su versión. |
| `Assets/01_Scripts/Networking/Fusion/PlayerSyncCallbacks.cs` | Retira la exigencia `player == PlayerRef.None` del callback cliente; conserva activación QA, dirección cliente, formato y clave. Registra también `transport_source_player`. |
| `Assets/Tests/EditMode/EquivalenceSequenceTests.cs`, `QaObservationMessageTests.cs` | Esperas, liberación, timeout, flancos, reinicio, presupuesto por caso y transporte de confirmaciones con tick original. |
| `tools/Compare-Equiv.ps1`, `tools/Test-Compare-Equiv.ps1` | Validación única por archivo, índices de evidencia/frames/poses y fallo explícito por timeout; regresión sintética ampliada. |
| Este informe | Evidencia, límites y comandos para Claude. |

La evidencia suministrada (`D:/RV/Fracture/Temp/QA-N1/T1-tp-r2`) muestra el disparo Offline contra **C3 de catálogo / C2 lógico**, aceptado en tick 617, y la neutralización por Impact en tick 631. Al comienzo de esa etapa S1 vuelve hacia el sur por x≈0, z≈28.06. El cliente de esa misma corrida no contiene ninguna fila `relay=host`. No se modifica esa evidencia.

Se espera la condición observable antes de comenzar la acción, manteniendo la simulación del mundo. Para `C2_impacto` (cuando dispara), `S_gravedad` y `captura`: S1 en Patrol, |x|≤0.15, z entre 28 y 28.15 y dirección sur (componente z < −0.9). Antes de `S_empuje_vacio` se exige el estado Manipulated y pose dentro de la zona del tiro (x −0.5..4.5, z 26..30). Máximo **16 s por etapa**, superior al ciclo nominal de S1 (20 m / 2.5 m/s + cuatro esperas). Son condiciones de preparación QA; no alteran la IA, las fuerzas ni las tolerancias de aceptación.

La autoridad consulta estado vivo y `NavMeshAgent.nextPosition`/velocidad, o `Rigidbody.position` si no navega; el cliente lee los snapshots. Así se evita usar una pose interpolada del host para decidir sobre física. Con `-Teleport`, S1 se espera detrás de `Pantalla_Z2`, en (−8.5,0,22), y la captura de T5 en CP1. Solo al liberar se coloca al operador en los pies originales de la etapa. No se recoloca al Centinela ni a la caja del impacto. Sin `-Teleport` se conserva el intento de recorrido; su viabilidad sigue requiriendo observación.

B aplica la misma espera observable a S2, hasta **21 s**, conservando el criterio previo: neutralizado o separado al menos 6.9 m del punto de interacción. Tras liberar se conserva la visita de 1.25 s y la retirada existentes. T1/T3/T5/T12a comparten las ventanas de S1 correspondientes; T1/T2/T3/T10/T12a comparten B. T3 no prepara un impacto que no va a disparar.

`stage_wait` registra `waiting`, `ready` o `timeout`, actor, etapa, pose, estado, dirección, `wait_s`, `logical_t` y `source_tick`. El timeout suprime las acciones de esa etapa y produce **FALLA** en reglas/hitos del comparador, aunque después haya victoria. La observación local del cliente se llama `stage_wait_snapshot`; su timeout también falla. `ready` nunca confirma un impacto, una habilidad ni un objetivo.

El reloj lógico mantiene los pulsos y duraciones originales. La columna `t` incluye las esperas, al igual que la medición de frames. `run_start.duration` sigue declarando la duración nominal del catálogo; la duración real puede ser mayor, hasta nominal + presupuesto de espera (aproximadamente T1 88 s, T2 80 s, T3 126.5 s, T5 52 s, T10 66.2 s, T12a 97 s; resolución de un tick por vencimiento). El observador Quieto recibe ese presupuesto +1 s. Con esperas explícitas, la pose asentada Offline/red se busca 0.5 s antes del final real de cada corrida; Host/Cliente conserva su límite de tick común. **No se descuentan esperas de la secuencia ni se amplía ninguna tolerancia temporal/espacial**: una diferencia de tiempo real puede seguir dando FALLA.

El emisor ya reenviaba habilidades y causas. La guarda de recepción descartaba cualquier callback cuyo `PlayerRef` no fuera None, supuesto no garantizado por el flujo `Connection2Player` del SDK instalado. En Host Mode el cliente recibe por su conexión al servidor; se retira ese filtro, conservando las demás guardas. Se reenvían `ability_result`, `ability_used`, `neutralized`, `neutralized_cause`, `downed_cause`, `recovered`, `objective_confirmed`, `victory_confirmed`, checkpoint/reaparición/R, preparaciones, transiciones y esperas. `source_tick` conserva el tick del evento si estaba disponible; `source_seq`, `arrival_tick`, `transport_arrival_tick` y el remitente del callback permiten auditar la recepción. La neutralización observada por snapshot se llama `neutralized_snapshot` después de la captura inicial, evitando duplicarla al recibir la confirmación del host. La causa sigue procediendo únicamente de su evento.

El comparador valida **todas** las filas antes de seleccionar datos y conserva comillas/saltos de línea mediante `Import-Csv`. Cada archivo se valida una vez para los tres pares; luego las búsquedas recorren eventos, frames o el grupo de poses necesario. También conserva eventos semánticos etiquetados con otro `type`, para no ocultar errores ni cambiar criterios. No se implementa un lector CSV propio ni streaming completo: todavía hay un pico de memoria al importar cada archivo.

## Evidencia y pendientes

- Compilación C# externa de los nueve assemblies de juego, QA (`Assembly-CSharp`), EditMode y Networking tests contra Unity/Fusion instalados: sin errores; advertencias de APIs obsoletas/campos serializados. No ejecuta Editor, PhysX, weaving ni build.
- **231/231 pruebas puras .NET**, incluyendo 23 casos nuevos de este bloque. No ejecutan los fixtures que necesitan componentes Unity, escenas o Runner.
- **77/77 comprobaciones sintéticas PowerShell** (61 previas +16), incluidos timeouts, conservación de estados/errores con `type` inesperado, corrupción en poses descartadas y asentamiento tras esperas.
- Sobre los CSV originales de Claude (79.88/49.62/51.86 MB), el comparador optimizado produjo **las mismas 96 filas**, incluidos Par/Magnitud/Resultado/Detalle. Medición de esta ejecución: **407.21 s**. El anterior seguía ejecutándose tras más de 15 minutos y se interrumpió únicamente esa ejecución propia. Hubo solapamiento entre procesos: no es un benchmark aislado ni permite fijar un factor de aceleración. La herramienta todavía puede tardar minutos; no se presenta como resuelto todo su coste.
- Evidencia local ignorada: `Temp/F5-fix2-check/compile.log`, `compile-tests-final.log`, `Fracture.Networking.Fusion.rsp.log`, `qa.rsp.log`, `pure-results.log`, `comparison-after.csv` y `seconds-after.txt`. El informe se contrastó con `D:/RV/Fracture/Temp/QA-N1/T1-tp-r2/comparacion.csv` sin modificar el original.
- Pendiente de Claude: suites Unity completas y build idéntica en los dos procesos, confirmar neutralización real por Impact/Fall, recepción del relé, y repetir ambos roles. Sin componentes ni GUID nuevos que conectar: solo importar cambios, ejecutar suites y reconstruir.

La ventana reproduce la preparación de una corrida observada, **no garantiza** colisión ni neutralización. La ruta sin teletransporte y la latencia/temporización del operador cliente pueden impedir el resultado. Los relojes del operador cliente y del plan remoto del host siguen comenzando en momentos distintos; los registros muestran el desfase. La entrega final del relé al cerrar/reiniciar sigue necesitando observación. No se certifican recorridos, T7/T8/T9/T11, dos laptops ni FPS sin instrumentación.

## Comandos para Claude

Desde la raíz donde se aplique el diff; suites **sin argumentos QA**. Con un Editor ya abierto, usar su Test Runner. Codex no ejecutó estos comandos Unity:

```powershell
New-Item -ItemType Directory -Path ./Temp/QA-F5-fix2 -Force | Out-Null

& 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe' `
  -batchmode -nographics -projectPath $PWD.Path -runTests -testPlatform EditMode `
  -testResults ./Temp/QA-F5-fix2/editmode.xml -logFile ./Temp/QA-F5-fix2/editmode.log

& 'C:/Program Files/Unity/Hub/Editor/6000.5.6f1/Editor/Unity.exe' `
  -batchmode -nographics -projectPath $PWD.Path -runTests -testPlatform PlayMode `
  -testResults ./Temp/QA-F5-fix2/playmode.xml -logFile ./Temp/QA-F5-fix2/playmode.log

& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) `
  -ToolsDirectory (Join-Path $PWD 'tools')
```

Después de reconstruir `Builds/F5-fix2/Fracture.exe`, conservar hash/commit del paquete completo y ejecutar en carpetas nuevas:

```powershell
foreach ($scenario in @('T1','T2','T3','T5','T10','T12a')) {
  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix2/Fracture.exe -Scenario $scenario -Teleport -TimeoutSeconds 360 `
    -OutputDirectory "./Temp/QA-N1/F5-fix2-$scenario-host-r1"

  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix2/Fracture.exe -Scenario $scenario -Teleport -TimeoutSeconds 360 `
    -HostScenario Quieto -ClientScenario $scenario `
    -OutputDirectory "./Temp/QA-N1/F5-fix2-$scenario-cliente-r1"
}
```

Repetir con carpetas r2/r3. Revisar `stage_wait` y sus vencimientos, C3 de catálogo/C2 lógico Accepted, causa Impact confirmada por evento, A/B/victoria y sus confirmaciones con `relay=host;source_tick`, orden de `source_seq`, remitente de transporte y errores. Mantener toda fila FALLA/SIN EVIDENCIA en el informe. Añadir la regresión del arnés restante y comprobar `Mision_Laboratorio`/N1 en 1P/2P **sin argumentos QA**; no necesitan conexiones nuevas de Editor.
