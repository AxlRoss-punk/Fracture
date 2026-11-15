# F5-fix6 — preparación segura y comparador en streaming

2026-11-15. Filas 7–8 del lote aprobado. Worktree `D:/RV/Fracture/.worktrees/codex`, rama `codex/F5-fix6`, base/HEAD `3cbfd709a48ef844d2374669c9bc0293669611be` (incluye fix5). Sin commit ni operación del Editor/juego. **En revisión — No verificado en Unity.**

Se leyeron AGENTS, GDD v1.0 en solo lectura, MVP, checklist, PROGRESO, DECISIONES, RESPONSABLES, lote F5 y `F5_FIX5.md`. La asignación autoriza las correcciones del arnés, comparador, pruebas y este informe. Los registros siguen a cargo de Claude.

## Archivos

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Pose de gravedad de T4 sobre suelo; condición pura del corredor de impacto y detección; refugio de C2_impacto. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Caja de gravedad sobre suelo; lectura autoritativa reutilizada; ventana con geometría y metadatos; operador en refugio hasta consumir el disparo, con revalidación. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | Preparar la pose de tiro al consumir el flanco real, incluido el cliente operador. |
| `Assets/Tests/EditMode/EquivalenceSequenceTests.cs` | Márgenes de suelo/cápsula, corredor, sector, rumbo, estado, predicción, entradas inválidas, cono/proximidad y refugio durante toda la patrulla nominal. |
| `tools/EquivCsv.cs` (nuevo) | Lector .NET con StreamReader, parseo manual, validación completa, descarte temprano y datos indexados. No se importa en Unity. |
| `tools/Compare-Equiv.ps1` | Ruta streaming y estadística compacta de frames; conserva la ruta en memoria para las pruebas diferenciales. |
| `tools/Run-N1Qa.ps1` | Pasar explícitamente el directorio del comparador y su nuevo lector al invocarlo como scriptblock. |
| `tools/Test-Compare-Equiv.ps1` | Pruebas diferenciales del lector, validaciones de filas descartadas, CSV escapado/multilínea, columnas y salida completa. Temporales dentro del worktree. |
| Este documento (nuevo) | Causas, decisiones, tiempos, evidencia y pendientes. |

No se modifican IA, datos de habilidades, fuerzas, masas, tolerancias físicas/de equivalencia, recuperación, vida, reglas de misión ni duración nominal de los guiones. Los umbrales geométricos nuevos son requisitos de preparación QA, no ampliaciones de aceptación física. No se cambia la regla de comparación temporal. Los cambios de ejecución están en el arnés que solo nace con los argumentos QA; no hay cambios de composición ni de las rutas normales de MVP/N1. No se tocan escenas, prefabs, assets, `.meta`, paquetes, ajustes ni registros.

## Evidencia de entrada

Build de Claude `Builds/F5-fix5`, con `-fracture-qa-teleport`, en `D:/RV/Fracture/Temp/QA-N1/fix5-<T>-r1/`. Los 0 errores y resultados de ejecución corresponden a Claude, no a una nueva ejecución de Codex. Se consultaron CSV de T1/T4/T5/T12a/T12b/T12c, comparaciones y manifiesto; se conservaron hashes en `Temp/F5-fix6-check/input-hashes.csv`. Ninguna evidencia original se sobrescribe.

C1/C2/C3 **del guion** corresponden a C2/C3/C1 **del CSV**, respectivamente. En particular, el encuentro `C2_impacto` dispara la caja **C3 del CSV**, en `(-1;0,5;24)`. Los informes y sus nombres conservan esa identidad.

## 1. T4: gravedad fuera del suelo

La escena, leída como texto, sitúa `Suelo_Z2_Este` en `(11;-0,5;28)` con escala `(2;1;20)`: superficie x=10..12, z=18..38. La pose anterior del operador `(13,4;0;30)` está **fuera de ese suelo**. La caja en x=11,7 tampoco tenía un margen completo para sus dimensiones. Las causas `Fall` observadas a 28,54 y 38,06 s son coherentes con esa preparación, no con una captura de S1.

Preparación nueva de `expulsar_seguro_C4_gravedad` y `expulsar_seguro_C5_gravedad`:

- Operador `(11;0;30)`, centrado en la franja; incluso la cápsula Fusion de radio 0,5 queda dentro del suelo con 0,5 m a cada lado.
- Caja `(11;semialtura+0,05;32)`, también sobre esa franja, separada 2 m del operador; el apuntado automático queda hacia el **norte**, sin ponerse al este del mapa.
- La posterior expulsión sigue desde `(11,4;0;30)` con caja x=9,7/z=30 y tiro al oeste. Se mantiene la espera de restauración natural y el refugio posterior; no se restaura gravedad ni se provoca recuperación directamente.

Las pruebas puras comprueban las poses del operador y el margen de cápsula. La build nueva debe acreditar cinco cajas distintas BelowVolume, sin ningún derribo; esta corrección no convierte el CSV de fix5 en PASA.

## 2. T12a: ventana geométrica y exposición solo al disparar

En Host, S1 libera la ventana a 13,265625 s, `(0;…;28,120462)`, Patrol y rumbo sur. El tiro Accepted llega a 13,59375 s; S1 entra en Chase y derriba al operador a 14,515625 s, sin Impact. T1 Host sí neutraliza a S1 por Impact. Comprobar únicamente la franja z=28..28,15 y el rumbo no controla ni la trayectoria de la caja ni los 0,3 s de exposición previos al tiro.

La pose de tiro `(-1,5;0;23)` queda dentro de alcance/cono de S1: desde `(0;…;28,12)` son unos 5,34 m y 16,3° respecto al sur, dentro de 12 m / semicono 55°. Esa exposición dura aproximadamente el retardo de detección de 0,3 s. El CSV demuestra la persecución; no registra todos los rayos/contactos y no permite atribuir el fallo a un contacto concreto.

La condición nueva conserva la franja de liberación y exige además:

1. Patrol, sector x≈0 y rumbo sur, cerrándose contra el rayo de lanzamiento al noreste.
2. Operador detrás de la caja, separación horizontal 1..2 m, dirección horizontal del tiro con X=0,35..0,55 y Z≥0,85.
3. Proyección de S1 con su velocidad Patrol **leída de SentinelData** durante el retardo de disparo. Su posición prevista debe quedar por delante de la caja (1..4 m sobre el rayo) y dentro del corredor delimitado por las semiextensiones horizontales de ambos colliders. Se rechaza una caja/operador en otro sector.
4. Refugio `(-10,5;0;22)` fuera de detección, sin presuponer oclusión: alcance, cono y proximidad tomados de SentinelData. Se comprueba el tramo previo al tiro, incluida la separación mínima de proximidad. Una prueba recorre también los cuatro tramos nominales de patrulla de S1.

En modo preparado con teletransporte, liberar `ready` **conserva al operador en el refugio**. El apuntado se calcula desde la futura pose de tiro. Solo el flanco real `AbilityPressed` recibido por la autoridad coloca al operador en esa pose, en `InputConsumed`, antes del motor/raycast normales. No se utiliza el reloj peer para anticipar esa exposición; el cliente no coloca su avatar. La colocación es única por etapa/actor y se registra como `qa_teleport C2_impacto_disparo`.

Se revalida la geometría/Patrol en ese tick, con retardo restante cero. Si ya no es válida, se conserva el refugio y se emite un evento `error`: el comparador mantiene FALLA en reglas. No se inyecta un Impact, ni se altera/sustituye la solicitud de habilidad. `stage_wait` añade caja, operador, refugio y `geometry_ready` para auditar la decisión. No hay evento nuevo que conectar ni cambios al protocolo del relé.

Esto corrige la preparación; solo la siguiente build podrá demostrar contacto y neutralización. Latencia, snapshots y un cambio de estado durante el transporte pueden agotar/rechazar la ventana legítimamente.

## 3. T5/T12c: no es una diferencia de un tick

El paso observado es 0,019999992102384567 s Offline y 0,015625 s Fusion (50/64 Hz nominales). Un tick de cada composición suma **0,035624992102384567 s**. Incluso con ese presupuesto, los residuos no caben. No se añade esa suma a los 0,05 s actuales ni se reclasifica ningún derribo como CONOCIDA.

Se reutilizó el reloj de origen de fix5, descontando únicamente arranque medido y esperas completas. Resultado Offline↔Host, también aplicable al origen autoritativo retransmitido al cliente:

| Evento | Residuo de derribo | Residuo de reaparición |
|---|---:|---:|
| T5, primer Fall | 0,108750142 s | 0,108750734 s |
| T5, Fall desde CP1 | 0,073133048 s | 0,073133640 s |
| T5, Sentinel, tras descontar la espera captura | **0,150011096 s** | **0,150011688 s** |
| T12c, cuatro Fall | 0,073128704..0,073146474 s | 0,073129296..0,073147066 s |

El informe original solo muestra los tres primeros diagnósticos de normalización: el residuo de Sentinel en T5 es mayor que el resumen de ~0,1 s. Valores completos en `Temp/F5-fix6-check/downed-residuals.csv`.

Evidencia que descarta un simple desfase de arranque o cuantización:

- T5 primer teletransporte: Offline t=0, tick 1; Fusion t=0,015625, tick 681. Hay **un tick** de fase inicial, pero retirarlo aún deja 0,093125 s de diferencia en la caída.
- Tras colocar pies a y=0, la primera pose Offline es y=−0,03999996 y la siguiente y=−0,08399999. Fusion comienza en y=+0,09755862 y después +0,09023440: desplazamiento inicial de −0,0024414 m desde la pose nominal de pies de +0,1.
- El código explica dos condiciones iniciales distintas: `FpsMotor` vuelve a consultar `CharacterController.isGrounded` tras Relocate; el otro adaptador fija NCC.Grounded=false y Velocity=0 al teletransportar. La primera bajada Offline coincide con GroundStickSpeed=−2 durante un paso; Fusion integra desde velocidad cero. No se observó directamente el estado nativo interno del CharacterController.
- Las caídas de CP1/T12c repiten el residuo después del arranque. Las reapariciones están a 1,5 s del derribo en ambas composiciones: heredan su desfase, no demuestran otra duración de vida.
- La captura de T5 conserva 0,15 s tras descontar su espera; no cabe atribuirla a un tick ni al primer anclaje. El CSV no permite aislar por sí solo cada diferencia de percepción/captura entre adaptadores.

**Decisión: mantener FALLA**, sin nueva regla/exención de comparación. Las diferencias de pose/motor que D-041.5 conserva no autorizan automáticamente una exención temporal de eventos. Unificarlas o cambiar esa aceptación requiere una decisión aparte. No se modifica la física para hacer pasar el informe.

## 4. Rendimiento y reproducción exacta

El coste anterior incluía Import-Csv de todo el archivo, objetos PowerShell por frame/pose, validación de cada celda en bucles interpretados y nuevos recorridos de esos objetos. El lector nuevo:

- Usa StreamReader UTF-8 con buffer de 64 KiB y parser manual de columnas. Admite BOM, orden de columnas, comas/comillas escapadas y LF/CRLF dentro de celdas; rechaza encabezados duplicados/comillas abiertas.
- Valida **todas** las filas antes de descartarlas: identidad/cabecera, números finitos, tipos, secuencia, épocas, ticks, dt, estados, causas, FPS, entrada duplicada y cierre. No omite errores porque aparezcan en una pose o frame.
- Conserva solo eventos relevantes y poses de cajas/jugadores, indexadas por evento/objetivo/actor. Descarta sentinel_pose ordinarias; conserva nombres semánticos aunque su type sea inesperado, igual que la ruta anterior.
- Resume frames con vector de doubles: recuento, foco, primera/última muestra, suma ordenada, máximo y p95. No materializa cientos de miles de objetos frame ni los pasa por Sort-Object/Measure-Object en PowerShell. La suma mantiene el orden de la versión anterior.
- Mantiene sin cambios las funciones de reglas, hitos, secuencia, relojes, poses, tolerancias y las **96 filas** del informe completo.

Medición con los **tres CSV originales completos** de cada tanda; incluye lectura, validación, tres pares, exportación y formato del informe. Procesos PowerShell normales, sin juego/Editor ni muestras reducidas. Primera invocación incluye Add-Type del lector; las posteriores reutilizan el tipo. Salidas siempre en `Temp/F5-fix6-check/`.

| Tanda fix5 | Antes | Después | Informe contra original |
|---|---|---:|---|
| T1-r1 | Tiempo anterior no cronometrado por Codex | **35,876 s** | 96 filas; SHA-256 idéntico |
| T12b-r1 | Tiempo anterior no cronometrado por Codex | **36,912 s** | 96 filas; SHA-256 idéntico |
| T12a-r1 | **85 min**, informado por Claude | **36,718 s** | 96 filas; SHA-256 idéntico |
| T5-r1 | No repetido con el comparador antiguo | **24,724 s** | 96 filas; SHA-256 idéntico; FALLA conservados |
| T12c-r1 | No repetido con el comparador antiguo | **42,475 s** | 96 filas; SHA-256 idéntico; FALLA conservados |

T12a lee 120.212.327 + 60.947.978 + 97.369.227 bytes, aproximadamente **139× más rápido** respecto a los 85 min comunicados. No se volvió a gastar ese tiempo ejecutando la versión antigua: la referencia es el informe existente y la medición previa de Claude. Las cinco comparaciones suman menos de tres minutos.

Hashes **iguales para original y reproducción**, que cubren bytes, orden, resultados y todos los detalles, incluidos FPS:

| Caso | SHA-256 de comparacion.csv |
|---|---|
| T1 | `6E7ACC41E91F678144359F29BA48EC5A3CA268B95B22DAEB9293FFD384854641` |
| T12b | `D6CB28D601C76368A36F1E9DAF5287D894069D2314B11A6935781AA7CAE02D72` |
| T12a | `CD902D77C28721A1D8B549B908CA9FE5D46DA0B1B15B584D3237639875A397A5` |

Los otros hashes y tiempos completos están en `Temp/F5-fix6-check/benchmarks.csv`. No se renombra un extracto como CSV completo ni se aprueba integridad con extractos.

Reproducción desde la raíz del proyecto que reciba **también tools/EquivCsv.cs**:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools')
$evidence = 'D:/RV/Fracture/Temp/QA-N1/fix5-T1-r1'
Measure-Command {
    & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools') -Offline "$evidence/equiv_n1_Offline.csv" -HostCsv "$evidence/equiv_n1_Host.csv" -ClientCsv "$evidence/equiv_n1_Cliente.csv" -Output './Temp/fix6-T1-reproduccion.csv'
}
Get-FileHash "$evidence/comparacion.csv", './Temp/fix6-T1-reproduccion.csv' -Algorithm SHA256
```

Usar un nombre de salida nuevo y repetir cambiando T1 por T12b/T12a. `Run-N1Qa.ps1` pasa ToolsDirectory explícitamente, para no depender del directorio de trabajo al cargar el helper.

## Validación y pendientes para Claude

- Compilación C# externa de los nueve assemblies de juego, Assembly-CSharp QA y **suite EditMode completa** contra referencias Unity/Fusion instaladas: **0 errores**; advertencias existentes de serialización/obsolescencia. Sin Editor, weaving ni simulación física.
- **274/274 pruebas puras .NET**, incluida la condición geométrica y las regresiones anteriores. No equivalen a ejecutar la suite EditMode completa en Unity.
- **172/172 comprobaciones de Test-Compare-Equiv.ps1**, con comparación diferencial de filas/detalles entre la ruta anterior y streaming, causas de invalidación y formatos CSV.
- Cinco informes completos regenerados, cada uno **idéntico byte por byte** al de fix5. `git diff --check` sin errores. Sin commit.
- Evidencia local ignorada: `Temp/F5-fix6-check/{compile.log,qa.log,tests-final.log,pure-results.log,powershell-results.log,benchmarks.csv,input-hashes.csv,downed-residuals.csv,*-comparacion.csv,*-extract.csv}`. Los extractos solo sirven para diagnóstico.

Claude debe revisar el diff, importar los scripts existentes, ejecutar EditMode completo/PlayMode sin regresión y construir el mismo paquete nuevo para todos los procesos. **No hay scripts de Assets nuevos ni referencias de escena/prefab que conectar**; `tools/EquivCsv.cs` debe distribuirse junto al comparador.

En la build nueva: repetir T4 en tres roles sin Fall/Sentinel y con cinco BelowVolume; T1/T12a con S1 por Impact, incluidos cliente operador y latencia, verificando la pose en el refugio hasta el flanco consumido y los metadatos geométricos; regresión T2/T3/T6/T10/T12b; T5/T12c mantienen FALLA temporal mientras persistan estos residuos. Comprobar MVP y N1 sin argumentos QA en 1P/2P. Conservar XML, consola, hashes y CSV completos. Solo Claude/QA puede cerrar la aceptación observada.

Riesgos pendientes: contacto real de la caja con S1 y orden del teletransporte frente a la simulación de red; ventana rechazada por snapshots/latencia; descenso/restauración natural de C4/C5 en su nueva preparación; diferencias temporales de caída/captura que deliberadamente siguen abiertas. El lector depende del helper distribuido y conserva poses/vectores de dt en memoria (no es memoria constante respecto a la duración). Su mejora no certifica rendimiento del juego, foco simultáneo, recorrido continuo ni dos laptops.
