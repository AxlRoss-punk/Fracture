# F5-fix4 — recorridos preparados de N1 y cierre tras R

2026-11-15. Filas 7–8 del lote aprobado. Base y HEAD: `b0241b8b85738c3bce64058c3a4e6339491f9718`, rama `codex/F5-fix4-guiones`. **En revisión — No verificado en Unity.** Sin commit ni operación del Editor o del ejecutable. Se leyeron AGENTS, fuentes de verdad, ARNES_CAMPANA, F5_FIX2 y ANALISIS_IMPACTO_2P.

## Archivos y alcance

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Preparación de T2/T4/T5, ventanas adicionales y presupuesto del observador. Conserva las duraciones nominales 59/43/36 s. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Visitas breves, colocación segura de T4 y guardas de objetos Fusion vigentes al observar/reconectar. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | Detectar R de red y cambiar de época antes de capturar el mundo retirado. Reanudar ambos guiones. |
| `Assets/Tests/EditMode/EquivalenceSequenceTests.cs` | Regresión de las preparaciones y presupuestos nuevos. |
| `tools/Compare-Equiv.ps1` | Diagnóstico de aborto/secuencia, hitos más estrictos T2/T4/T5 y excepción temporal acotada para T1 preparado. |
| `tools/Test-Compare-Equiv.ps1` | Casos de clasificación temporal, causas esperadas de T5, capturas indebidas y diagnóstico de aborto. |
| Este informe | Evidencia, decisiones y aceptación pendiente. |

Solo cambia el arnés explícito de QA y su comparador. Sin cambios en IA, datos, fuerzas, cooldowns, cápsulas, recuperación, reglas de victoria ni tolerancias físicas/temporales. Ningún componente QA nace sin los argumentos requeridos. No se modifica el lanzador: la evidencia de T6/T10 identifica un aborto del observador, no un fallo al lanzar procesos. Escenas, prefabs, assets, `.meta`, paquetes, ajustes y registros de avance permanecen intactos.

## Evidencia analizada

Entradas en `D:/RV/Fracture/Temp/QA-N1/`: `base-T2-r1`, `base-T4-r1`, `base-T5-r1`, `base-T6-r1`, `base-T10-r1`, `T1-fix3-r1` y `fix3-T2-r1`. Se leyeron los CSV de los tres roles, comparaciones y manifiestos, sin modificarlos. `fix3-T2-r1` ya incluye las esperas y el giro nuevo: confirma que el fallo Offline de T2 persiste. No se atribuye a la build anterior una ejecución de fix2/fix3. En la última consulta también había aparecido `fix3-T3-r1`, fuera de las incidencias asignadas; todavía no estaban disponibles fix3-T4/T5/T6/T10.

Los manifiestos conservan ruta de build y hash de `Fracture.exe`, pero el mismo hash del ejecutable aparece en builds distintas: no identifica los assemblies administrados ni acredita por sí solo el commit del paquete completo. Conservar además los hashes del paquete/assemblies de la siguiente build.

SHA-256 del CSV Offline de cada entrada (hashes de todos los archivos de entrada en la evidencia temporal local):

| Carpeta | SHA-256 |
|---|---|
| base-T2-r1 | `C7A44FBC9E94FC3CA63C6FE08C9227F26F387EBFD5F2450A489BFC5C640C069F` |
| base-T4-r1 | `F3B491B1259C3A2086167B54039D73F5D56DBF9C5921F87D06393BAC958B09FA` |
| base-T5-r1 | `5851B09F9791FB7E51D93CEED3B34E2670CA5A4EA08F30CD85AB4FAF26EAA316` |
| base-T6-r1 | `34032B3D16C6529284AC7B3877777FE19D421DE8B7065F0BCFEB1590FA47506B` |
| base-T10-r1 | `973B9E060477374708669E7700FA329D2EA5D3ED2E58993826C3B8C4021E5BA3` |
| T1-fix3-r1 | `04BE72C65162CB279DC8A2D6857BC376387B1DFF5A600D0A2AF70F0EFFCC14FD` |
| fix3-T2-r1 | `3577A9F7E2D4D3C6469B940D639A48EB6169892D68D02FF94BE403CBA14F128F` |

### T2: captura antes de A, no un problema de victoria

En base Offline, B se activa en `seq=169471`, t=23,83999. Al entrar en A desde el sur se registra `downed_cause=Sentinel` en `seq=334630`, tick 2310, t=46,17998; no se activa A ni hay victoria. Host activa A a 47 s, cae a 47,3125 y gana a 54 s: ganar no convierte la evasión en válida.

**Las poses apuntan a S1, no S2.** En el tick del derribo Offline, jugador=(-6;34) en X/Z, S1=(-4,84106;33,73053) en Chase y S2=(-0,78157;51,5) en Patrol. La causa no contiene ID del captor; la proximidad a S1 (~1,19 m) y la gran distancia de S2 sustentan esta identificación, sin inventar un evento.

La tanda nueva confirma otra exposición anterior: `fix3-T2-r1`, Offline `seq=358981`, tick 2369, t=47,35998, durante `volver_oeste`, con jugador=(-9;38), S1=(-8,64852;36,90852), S2=(-3,68946;51,5). B sí se activa a 23,83999; A y victoria siguen ausentes. Host/Cliente de esa tanda alcanzan A y victoria, lo que no demuestra evasión equivalente.

Decisión: sustituir la permanencia en (-9;38) por espera en CP1. A se aborda desde (-6;0;37,2), al sur del muro de z=38 y al norte del estabilizador. Esperar desde CP1 hasta que S2 esté en Patrol y a ≥6,9 m de la visita, y S1 a ≥6,9 m; visitar A durante 1,25 s y regresar a CP1. El regreso a salida usa dos puntos por el este (8,5;0;42) y (8,5;0;54); la salida espera también a S2 en Patrol y separado ≥6,9 m. B conserva su visita breve y exige Patrol en T2. Cada ventana tiene límite de 21 s, con timeout explícito y acciones suprimidas. Presupuesto T2: **63 s de espera**, duración máxima nominal+esperas ≈122 s; Quieto cubre 123 s.

El comparador exige B→A, victoria, ausencia de neutralizaciones **y ausencia de derribos**. El recorrido anterior no obtiene una exención.

### T4: exposición y preparaciones que ya no coinciden con el tiro

Offline registra cuatro capturas a 4,94/9,46/25,46/41,34 s; únicamente recupera C2 de catálogo (C1 lógico) a 3,90 s y C5 a 42,60 s. Host registra cinco capturas y recupera C2 a 3,875 s y C3 de catálogo a 37,828125 s. Son cajas distintas: coincidir en el número dos no demuestra equivalencia.

Dos causas del guion:

- Las etapas `esperar_*` se marcan como espera y conservan la pose anterior. Aunque sus pies declarados eran el inicio seguro, **no trasladaban al jugador**: permanecía en (3,5;0;29), junto a S1. Las capturas bloquean/omiten tiros o los ejecutan desde una reaparición. Por ejemplo, el empuje de C4 Offline devuelve `Blocked` a 27,71999 s, tras caer a 25,45999 s.
- La caja podía desplazarse durante los 2,2 s entre preparación y empuje. Para C3 lógico/C1 de catálogo, se preparó (5,1;0,7;29) a 16,01999 s; antes del disparo ya está en (2,91398;0,53189;26,76823), con velocidad hacia el oeste. El Accepted de `seq=133402`, t=18,21999, aplica velocidad (-3,10480;0,28637;-7,37515), hacia el suroeste, y no al foso. Termina cerca de (1,13896;0,5;23,25454). No se atribuye el desplazamiento previo a un contacto concreto: faltan los callbacks de colisión.

Los **14 FALLA** antiguos se explican por estas ejecuciones diferentes: 2 secuencias; 6 poses de C1/C3/C4; 2 poses de pies (Offline está aún derribado cerca de la ventana final); 4 filas adicionales Offline↔Host de uso, resultado, causa y recuperación. No son errores a silenciar con tolerancias.

Decisión: T4 dispara desde la orilla este, pies=(11,4;0;30), caja=(9,7;semialtura del collider+0,05;30), hacia el oeste. Antes de cada una de las siete acciones se espera a S1 en Patrol y a ≥6,9 m de ese puesto, desde el inicio seguro. Solo al liberar se prepara la caja; el disparo ocurre a +0,3 s y el operador vuelve al inicio a +0,6 s. Las etapas `refugio_*` también colocan explícitamente al entrar. C4/C5 conservan gravedad previa y todos los efectos/fuerzas normales. Presupuesto: **7×16=112 s**, duración máxima ≈155 s; Quieto cubre 156 s.

La colocación pisa parcialmente el borde del foso: es una preparación artificial que puede iniciar la caída por gravedad antes del empuje. No demuestra que el jugador pueda llevar allí la caja. El comparador requiere empuje Accepted para cada caja lógica, cinco cajas distintas recuperadas con causa BelowVolume y ningún derribo. No invoca recuperación ni garantiza un resultado sin Play. Deben observarse el rayo temprano, los colliders, gravedad y tiempos de recuperación de las cajas grandes. T12c conserva su preparación anterior; su ajuste no forma parte de este bloque.

### T5: tres fallos que no son todos caídas deliberadas

| Causa/etapa | Offline t (s) | Host t (s) |
|---|---:|---:|
| Fall antes de A | 0,36000 | 0,46875 |
| **Sentinel adicional durante A** | **10,219996** | **Ausente** |
| Fall después de CP1 | 20,37999 | 20,453125 |
| Captura deliberada | 28,01999 | 29,578125 |

A se activa a 8,019997/8 s. El guion anterior seguía allí hasta 15 s, dando tiempo a la captura adicional Offline. De ahí el FALLA de `downed_cause` Offline↔Host (4 frente a 3 causas) y los dos FALLA de secuencia Offline↔red (un derribo/reaparición extra, además de diferencias temporales). Las causas faltantes del cliente antiguo permanecen SIN EVIDENCIA: esa tanda precede a la corrección del relé.

Decisión: E en A durante 1,25 s y los otros 6,75 s en el inicio seguro. CP1 sigue comenzando a 15 s; las caídas y la captura intencionales conservan sus etapas y la espera de fix2. Exigir exactamente **Fall→Fall→Sentinel**, reapariciones confirmadas **CP0→CP1→CP1**, A activado y persistente. Una captura adicional ahora falla explícitamente en hitos.

Los desfases de caída de ~0,109/~0,073 s y la distinta captura anterior a fix2 no se convierten automáticamente en CONOCIDA. D-041.5 conserva cápsula, integración durante derribo y alturas de detección; si tras repetir el guion queda una diferencia exclusivamente heredada, deberá delimitarse con evidencia propia. La excepción de T1 no se aplica a T5.

### T6 y T10: aborto de QA al reiniciar el mundo

No hay CSV vacío ni error del lanzador. Offline tiene `run_end=1`: T6 `seq=132769`, época 1, t=19,300008; T10 `seq=229740`, época 1, t=45,200008. Los dos procesos de red terminan con **abort**, sin run_end:

| Caso | Host: seq / tick / t | Cliente: seq / tick / t |
|---|---|---|
| T6 | 53859 / 1474 / 13 | 56162 / 1479 / 13 |
| T10 | 160796 / 3229 / 40,015625 | 167404 / 3234 / 39,953125 |

Los cuatro abortos contienen `capture: InvalidOperationException: Error when accessing NetSentinel.State. Networked properties can only be accessed when Spawned() has been called.` R ya retiró los Centinelas, pero sus GameObjects todavía existen. `AfterStep` llamaba Capture antes de comprobar RestartCount; Capture leía el State tejido de esas instancias retiradas. Los tres SIN EVIDENCIA de cada comparación son la consecuencia correcta de esos abortos, no una aprobación de las reglas.

Decisión: comprobar el reinicio antes de capturar, emitir epoch_end/restart, reanudar fuente y plan remoto y reconectar al mundo nuevo. Bind filtra los dos Centinelas Fusion vigentes, del mismo Runner, con catálogo único 1–2; Capture/Prepare evitan leer State de un NetworkObject inválido durante la transición del cliente. El comparador conserva el motivo del aborto en la fila de integridad. No se añade un catch que transforme abortos en éxito ni se cambia R del juego. Un resumen de «0 errores de log» no sustituye el cierre válido de los CSV.

### T1 nueva: diferencias de preparación, no de resultado de juego

Los cuatro eventos, su orden e identidades coinciden. No basta alinear el arranque: `t` ya es tiempo local de guion, **incluidas** las esperas. La patrulla de red comienza antes de que QA reúna dos jugadores; su fase inicial difiere de Offline. Las esperas observadas son:

| Ventana | Offline (s) | Host (s) |
|---|---:|---:|
| C2_impacto | 11,519995 | 0,828125 |
| B | 3,259999 | 2,687500 |

| Evento | t Offline / Host (s) | t lógico Offline / Host / Cliente (s) |
|---|---|---|
| S1 neutralizado | 24,139990 / 13,453125 | 12,619995 / 12,625000 / 12,625000 |
| A | 30,539988 / 19,828125 | 19,019992 / 19,000000 / 19,000000 |
| B | 40,799984 / 29,546875 | 26,019990 / 26,031250 / 26,031250 |
| Victoria | 60,799976 / 49,515625 | 46,019982 / 46,000000 / 46,000000 |

Cliente recibe las mismas confirmaciones de origen; sus snapshots tienen t=13,421875/19,75/29,46875/49,4375. No se usa esa llegada para fechar una acción del host. El máximo desfase lógico es ~0,019993 s, inferior al límite original de 0,05 s.

Decisión: los dos FALLA temporales se clasifican **CONOCIDA**, no PASA. Excepción exclusiva para T1 con host operador/cliente Quieto, época 0, secuencia exacta S1→A→B→victoria y ambas parejas waiting→ready completas. Verifica wait_s contra source_tick y dt, límites 16/21 s y logical_t=12/25 dentro de dos pasos. Cada evento se fecha desde el último ready; A/victoria exigen su confirmación autoritativa y el cliente exige tick de origen. Todos los tiempos lógicos deben coincidir con **la tolerancia original**. Cualquier residual fuera de margen, cambio de identidad/orden/época, captura, espera incompleta/timeout o falta de confirmación impide la excepción.

La causa documentada es el arranque de la patrulla antes del arnés 2P y las preparaciones observadas (D-029/fix2); **no se atribuye a una excepción general de D-041.5**. Se conservan los tiempos reales y sus seq en el detalle del informe. Esta excepción sustituye únicamente para este microcaso la política de fix2 de dejar FALLA por tiempos absolutos diferentes; no modifica el CSV ni certifica duración real, recorrido continuo o rendimiento.

## Validación y entrega a Claude

- Compilación C# externa de los nueve assemblies de juego, QA y EditMode completo contra Unity/Fusion instalados: sin errores. No ejecuta el Editor ni el weaver.
- **235/235 pruebas puras .NET** y **92/92 comprobaciones sintéticas PowerShell**. No equivalen a la suite Unity completa ni a una prueba física de las rutas.
- Evidencia local ignorada por Git: `Temp/F5-fix4-check/compile.log`, `qa.rsp.log`, `pure-results.log`, `powershell-results.log`, `events.txt`, CSV de eventos extraídos, `T4-pose-samples.csv`, `input-hashes.csv` y revisión completa de T1. Las extracciones de eventos sirven para diagnóstico; no se presentan como CSV completos válidos para aprobar integridad.
- Comparación completa de los CSV originales de T1: **52 PASA / 8 CONOCIDA / 36 SIN EVIDENCIA / 0 FALLA**, 96 filas. El informe anterior tiene 52 PASA / 6 CONOCIDA / 36 SIN EVIDENCIA / 2 FALLA (los «58 PASA» resumidos incluyen las seis conocidas). Solo cambian de estado las dos `secuencia_eventos` Offline↔Host/Cliente, de FALLA a CONOCIDA; el resto de estados se conserva. Se verificaron las guardas finales de la excepción también contra los mismos eventos reales extraídos. Resultado local: `Temp/F5-fix4-check/T1-comparison.csv`; no se sobrescribió `comparacion.csv` original.

No hay scripts nuevos, GUID ni referencias que conectar en el Editor. Claude debe revisar el diff, importar, ejecutar EditMode completo sin regresión y PlayMode, conservar XML/consola y reconstruir **el mismo paquete nuevo en ambos procesos**. Repetir T2/T4/T5/T6/T10 y T1 tres veces, incluyendo cliente operador. Confirmar:

1. T2: B→A→victoria, cero neutralizaciones y cero derribos; esperar en refugio hasta ready, sin timeouts.
2. T4: cinco recuperaciones BelowVolume de cajas distintas, cada empuje Accepted, gravedad normal de C4/C5, cero derribos; revisar que el retiro a +0,6 s ocurre después de consumir el tiro.
3. T5: tres causas/reapariciones esperadas, A persistente y CP1 adquirido; separar diferencias temporales heredadas que aún fallen.
4. T6/T10: epoch_end/restart, nuevo epoch_start, run_end=1 en los tres roles, ausencia del aborto y recepción completa del relé. Verificar T6 con exactamente tres R, un retorno individual y un reinicio; T10 con salidas cerradas 0/1 objetivos, victoria con dos, bloqueo posterior y R.
5. N1 y `Mision_Laboratorio` sin argumentos QA: regresión 1P/2P. Los cambios son inertes en ese flujo; no se afirma haber ejecutado esa regresión.

Ejemplo de ejecución para Claude, desde la raíz que reciba el diff, sin sobrescribir evidencias:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Test-Compare-Equiv.ps1')))) -ToolsDirectory (Join-Path $PWD 'tools')
foreach ($scenario in @('T1','T2','T4','T5','T6','T10')) {
  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix4/Fracture.exe -Scenario $scenario -Teleport -TimeoutSeconds 360 `
    -OutputDirectory "./Temp/QA-N1/fix4-$scenario-host-r1"
  & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) `
    -Build ./Builds/F5-fix4/Fracture.exe -Scenario $scenario -HostScenario Quieto -ClientScenario $scenario `
    -Teleport -TimeoutSeconds 360 -OutputDirectory "./Temp/QA-N1/fix4-$scenario-cliente-r1"
}
```

Riesgos pendientes: viabilidad física de la colocación de T4, ventanas/retiradas con latencia y cliente operador, reconexión al mundo nuevo tras R y entrega final del relé. Los relojes del operador cliente y del plan remoto siguen siendo independientes; no se presentan como sincronizados. El comparador puede tardar varios minutos y aún importa los CSV completos. Sin teletransporte no hay navegación que garantice salvar paredes; estos cambios **no certifican recorrido continuo**, dos laptops ni tiempos/FPS humanos. Ningún resultado nuevo de Unity se declara completado aquí.
