# D-058 B8h-fix1 — Q6a/Q4b vuelven a guiados

**En revisión — No verificado en Unity.** Base/HEAD `66ca5ed1e9b135f31d1577f448f727bfac1f8d2e`, rama `codex/D058-B8h-auto`, worktree `codex-arn`. Sin commit. No se abrió el Editor ni se ejecutaron Players en esta corrección.

## Resultado y motivo

Se retira la disponibilidad Auto de **Q6a y Q4b en todos los niveles y roles**, incluidas las cuatro variantes N2 candidatas. Se usa la alternativa guiada autorizada en el encargo: no hay una ruta declarada acreditada con barridos de la cápsula real, terminales visibles/en alcance y captura efectiva. No se inventan puntos de paso a partir de distancias ni se afirma que sea imposible encontrar un rodeo.

Claude comunicó que los cuatro casos de `QA_Salida/D-058/B8h/tanda_auto_02.txt` fallaron en la primera orden `auto-part`, con «Auto: sin objetivo cercano; no se altera la geometría ni el alcance». Según sus mediciones en N2:

| Objetivo | Obstáculo comprobado / evidencia que falta |
|---|---|
| Parte_2001, 15,8 m | Ocluida desde la semilla `(-2,0,3)` por Pantalla_Aparicion_Oeste y sólidos de SalaNucleo. Falta el rodeo con cápsula y terminal de E. |
| Parte_2002 / Parte_2003 | Ocluidas y detrás de Barrera_Magnetismo; no hay una segunda recogida acreditada sin resolver el puzle. |
| N2_S1, id 58421 | La posición `(-1.5,0,20.5)` no acredita una ruta desde la semilla ni desde 2001. |
| Centinela_Z1 | La cercanía a `(-4.5,0,8.5)` no prueba acceso ni captura. Falta observar salud cero, TeamDown y restauración antes de admitir al cliente. |

La NavMesh consultada por Claude devuelve PathPartial salvo hacia S0: no se usa como ruta del jugador. Los resultados comunicados anteriores (3688/3688 EditMode; 64/64 B8h; 47/47 Fix3; 18/18 Fix2; 114/114 general) corresponden al estado anterior y **no acreditan esta corrección ni el recorrido Player**.

## Cambio implementado

- `CanAuto` devuelve false para Q6a/Q4b, con y sin nivel/operador. `AutoUnavailableReason` explica los bloqueos concretos, incluida la diferencia entre proximidad y captura real.
- El lanzador rechaza `-Auto` antes de resolver la build, crear la carpeta de salida o iniciar procesos. El Player también rechaza CLI directa y órdenes B8h antes de buscar avatar/objetivo. No convierte silenciosamente una solicitud Auto en guiada.
- El modo guiado conserva su procedencia `guiado`. Q5b/Q6b/T1Synthetic conservan Auto. No se produce nueva evidencia `auto-script` para Q6a/Q4b.
- Se mantienen `d058-closure-v1` y todas las comprobaciones históricas de procedencia, acciones y restauración. La función privada `CanValidateAutoEvidence` conserva exactamente el conjunto anterior para probar/leer el contrato histórico; no habilita lanzamientos. La validación final del arnés rechaza Q6a/Q4b Auto por su disponibilidad retirada, incluso con fixtures coherentes.
- No se añaden flags. Se conservan los cambios de Claude en `D058ClosureFlags`/EquivalenceArguments y sus pruebas. Se guarda BOM UTF-8 en los PowerShell tocados con tildes, incluido Test-D058B8eFix3.

No hay teletransporte, concesión de permisos, cambios de estado/guardado, modificación de geometría/alcances ni relajación de validadores.

## Q6a: una parte después del guardado

El contrato **B8b permite** guardar con todas las partes Available y recoger solo 2001 después. Exige que inventario, energía y mundo difieran del guardado y que Continuar restaure el estado guardado. La recogida previa y la segunda recogida las exigía la secuencia Auto B8h, no B8b.

Se añaden pruebas puras de aceptación guiada con una única parte posterior (Offline/Host) y de rechazo si falta cualquiera de las tres mutaciones. No se cambia la secuencia histórica Auto ni se rebaja su contrato para forzar una pasada. Queda como propuesta para una futura ruta: llegar a S1 con gasto real de Empuje, guardar, recoger 2001, volver a gastar/mover una caja sin guardar y Continuar. Falta acreditar los trayectos y los efectos en ambas composiciones; no se presenta esa propuesta como conducción implementada.

## Archivos de fix1

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/D058QaClosureContract.cs` | Disponibilidad retirada y motivos; comprobaciones históricas conservadas. |
| `Assets/01_Scripts/QA/D058QaClosureRuntime.cs` | Puertas de CLI y órdenes directas del Player. |
| `Assets/Tests/EditMode/D058QaClosureContractTests.cs` | Variantes N2 retiradas, una parte posterior válida en B8b, tres mutaciones obligatorias y rechazo de órdenes sin avatar. |
| `Assets/Tests/EditMode/D058N23SceneTests.cs` | Tres regresiones geométricas sobre N2 real: oclusión y barrido de cápsula del tramo directo, detenido antes de cada pieza. Reutiliza radio/altura del CharacterController y carga/restauración de escena existentes, sin abrir la barrera. |
| `tools/Test-D058B8h.ps1` | Rechazos reales de fachadas y validación final, matriz de disponibilidad, motivos y BOM; conserva fixtures de secuenciación/efectos como regresión interna, sin llamarlos rutas viables. |
| `tools/Run-D058Scenario.ps1` | Alcance del manifiesto actualizado: Q6a/Q4b guiados. BOM conservado. |
| `tools/Test-D058B8eFix3.ps1` | Solo se añade BOM respecto a la copia recibida de Claude; se conservan sus stubs. |
| `docs/QA/D-058/B8h_AUTO_INFORME.md` | Este informe sustituye la candidatura Auto anterior. |

Los restantes cambios ya presentes en el worktree se conservan. No se modifican registros exclusivos de Claude, escenas, prefabs, assets ni GUID.

## Evidencia local de fix1

- Compilación externa Roslyn de Fracture.Contracts, Assembly-CSharp y Fracture.Tests.EditMode: **cero errores**, 0/41/71 advertencias respectivamente, con las respuestas de compilación existentes y D058N23SceneTests.cs añadido explícitamente a la respuesta de pruebas. No es una compilación observada en el Editor.
- **214/214 pruebas puras** fuera de Unity: 185 D058QaClosureContractTests y 29 D058QaContractTests.
- **130/130 comprobaciones** de Test-D058B8h; solo contrato/dobles, sin procesos Player ni evidencia jugada.
- **47/47** regresiones Test-D058B8eFix3 y **114/114** Test-D058Qa.
- Revisión del diff y `git diff --check` sin errores de espacios.
- Logs en `Temp/D058-B8h/{Fracture.Contracts-fix1,Assembly-CSharp-fix1,Fracture.Tests.EditMode-fix1,contract-tests-fix1,fix3-tests-fix1,general-tests-fix1}.log`; resultado general en `QA_Salida/Codex/D-058/B8h-fix1-general/tests.json`.

Las **tres pruebas nuevas de escena y dos del runtime están compiladas, pendientes de Unity**. Los barridos prueban que el tramo directo anterior está bloqueado; no validan una ruta alternativa ni la captura del Centinela. Al no habilitarse ninguna ruta, no se introduce un seguidor ni detector de atasco sin recorrido acreditado.

## Pendiente para Claude

Revisar el diff añadido, ejecutar EditMode (incluidas las tres regresiones de escena y las dos puertas de órdenes), reconstruir la candidata y observar los recorridos guiados. No hay componentes nuevos que conectar en el Editor.

```powershell
.\tools\Run-D058Q6a.ps1 -Build Builds/D058-B8h/Fracture.exe -Levels N2 -Mode All -Operator Host -OutputDirectory QA_Salida/D-058/B8h/Q6a-fix1-guiado
.\tools\Run-D058Q4b.ps1 -Build Builds/D058-B8h/Fracture.exe -Levels N2 -Mode 2P -Operator Both -OutputDirectory QA_Salida/D-058/B8h/Q4b-fix1-guiado
```

Para reactivar Auto se necesita una ruta declarada por acción con IDs estables, barridos por segmento con ambas cápsulas reales, terminales de E visibles/en alcance, prueba del recorrido con andar/mirar y fallo por atasco medido sin corregir la posición. Q4b requiere además captura real observada y Q6a las tres mutaciones/restauraciones. Hasta entonces, las instrucciones Auto de la candidatura B8h anterior quedan sustituidas por este informe.

Skill consultada: `unity:using-unity`, referencia `fix-3d-physics-collisions`. Se respetó la exclusividad del Editor de Claude y la lista de fuentes del encargo.
