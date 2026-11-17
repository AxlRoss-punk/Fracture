# F5-fix7 — intercepción de C3 y recuento real de T3

2026-11-15. Filas 7–8 del lote aprobado. Worktree `D:/RV/Fracture/.worktrees/codex`, rama `codex/F5-fix7`, base/HEAD `1e7f0173531fb167e3d345e2f814e0958d8d6e63` de `claude/F5-N1`, con fix6. Comparación de referencia `3cbfd709a48ef844d2374669c9bc0293669611be..1e7f017` en EquivalenceWorld/EquivalenceSequence/EquivalenceRunner. **Sin commit ni operación de Unity. En revisión — No verificado en Unity.**

Se leyeron AGENTS, GDD v1.0 en solo lectura, MVP, checklist, PROGRESO, DECISIONES, RESPONSABLES, ARNES_CAMPANA y F5_FIX5/F5_FIX6. La asignación autoriza corregir el arnés, revisar el comparador, sus pruebas y este informe. Los registros de avance siguen a cargo de Claude.

## Archivos

| Archivo | Cambio |
|---|---|
| `Assets/01_Scripts/Contracts/EquivalenceSequence.cs` | Montaje lateral de C2_impacto; geometría con tiempo de cruce y seguridad de la pose de tiro; T3 espera en refugio durante la etapa sin disparo. |
| `Assets/01_Scripts/QA/EquivalenceWorld.cs` | Preparar C3 una sola vez; revalidar trayectoria y rayo consumido; retirar al operador en el resultado autoritativo, sin volver a colocarlo delante de S1. |
| `Assets/01_Scripts/QA/EquivalenceRunner.cs` | Al cerrar el paso, retirar y denunciar un flanco preparado que no haya producido resultado. |
| `Assets/Tests/EditMode/EquivalenceSequenceTests.cs` | Barrido caja/cápsula a 50/64 Hz, pose fuera del cono, rechazo de fix6 y de trayectorias tardías; refugio T3. |
| `Assets/Tests/EditMode/EquivalenceRouteSceneTests.cs` | LOS con la preparación lateral de T1/T12a; conserva los rayos anteriores de C3/gravedad. Solo Claude ejecuta estas pruebas en Unity. |
| `tools/Test-Compare-Equiv.ps1` | Regresión explícita 12/14 con derribo/reaparición adicionales; el comparador debe conservar FALLA. |
| Este documento | Evidencia, causas, decisiones y validación pendiente. |

No hay cambios en IA, fuerzas, masas, datos de habilidades, recuperación, reglas de vida/misión, tolerancias de aceptación, duración de etapas ni presupuestos de espera. Se conserva la corrección T4 de fix6 y el lector streaming; `Compare-Equiv.ps1` y `EquivCsv.cs` no se modifican. Sin escenas, prefabs, assets, `.meta`, paquetes, ajustes ni registros modificados. No hay scripts nuevos en Assets ni referencias que conectar en el Editor.

## Evidencia de entrada

CSV originales de Claude en `D:/RV/Fracture/Temp/QA-N1/{fix5-T1,fix6-T1,fix6-T12a,fix6-T3}-r1/`, tres roles. No se sobrescribió esa evidencia. La ejecución, las builds y los 0 errores comunicados pertenecen a Claude.

SHA-256 del CSV Offline; los doce hashes completos quedan en `Temp/F5-fix7-check/input-hashes.csv`:

| Caso | SHA-256 |
|---|---|
| fix6-T1 | `DCF539C1637B80C5E45CF39E0607844233B8D2E2963F2207DDC5D3DA7B67B5B5` |
| fix6-T12a | `DBC8211D6EA4E8D800BD4E79EF203F4C7432D802FE68809BB730B6164A14821B` |
| fix6-T3 | `42DDF075CFD8580FC6ADFDEDB3392A4DA4FA85A7546652AE7B4C6833D94AFF54` |

C2 **lógica del guion** es C3 **del catálogo CSV**, la caja original `(-1;0,5;24)`. C1/C3 lógicas corresponden a C2/C1 del catálogo. Se conserva esa identidad, también al registrar la colocación nueva de C3.

## 1. Causa de la regresión de fix6

Fix5 y fix6 conservaban la misma pose de tiro `(-1,5;0;23)`, el empuje a +0,3 s y la ventana de S1 en Patrol, x≈0, z=28..28,15, rumbo sur. La diferencia decisiva de fix6 es **cuándo coloca al operador**: antes lo exponía al liberar ready; ahora espera al flanco consumido. Eso desplaza la detección de S1 respecto al lanzamiento.

| T1 | ready | Accepted C3 | S1 → Chase | S1 → Impact | Derribo por S1 |
|---|---:|---:|---:|---:|---:|
| fix5 Offline | 23,719991 | 24,019991 | 24,019991 | 24,319990 | ninguno |
| fix6 Offline | 23,539991 | 23,839991 | 24,139990 | ninguno | 24,919990 |
| fix5 Host | — | 12,578125 | 12,562500 | 12,875000 | ninguno |
| fix6 Host | 14,437500 | 14,765625 | 15,062500 | ninguno | 15,828125 |

Fix6 T12a repite exactamente la etapa Offline; Host dispara a 13,765625, entra en Chase a 14,062500 y derriba a 14,828125. El cliente observa la misma autoridad.

Hay tres defectos concretos del guion:

1. **El éxito anterior dependía de atraer a S1.** En fix5, S1 ya empieza a perseguir cuando sale la caja. En fix6 conserva Patrol durante otros ~0,3 s. Cambian el cierre y la dirección del encuentro aun con la misma fuerza y el mismo rayo. La caja sí avanza: en fix6 Offline pasa por `(-0,2439;0,5348;25,6256)` a 24,139990, con velocidad `(1,5554;0,3472;3,7426)`; después cambia bruscamente de velocidad y retrocede. Por tanto no corresponde atribuirlo a que el disparo Accepted no aplicó impulso. El CSV no contiene la normal ni el evento de contacto físico: no se afirma un valor medido de momento normal. El código exige ≥40 de momento para esta caja de 10 kg; un encuentro más tardío/oblicuo puede dejar de satisfacerlo.
2. **La guarda de fix6 no comprobaba la llegada de la caja.** Proyectaba a S1 hasta el disparo y medía su distancia horizontal al rayo; no incluía tiempo de vuelo/cruce ni exigía que la pose de tiro estuviera fuera del cono. Solo verificaba seguridad del refugio y separación de proximidad del operador.
3. **No había retirada tras Accepted.** `_impactShots` cambiaba la colocación de refugio a `leg.Feet`, donde el operador permanecía hasta terminar los 2 s de la etapa. La captura a ~1,08 s del tiro ocurre antes de esa salida. Retrasar la exposición sin cambiar esa pose no eliminaba el peligro.

Restaurar solo la exposición anticipada de fix5 volvería a depender de Chase y conservaría el riesgo que el bloque pide eliminar.

## 2. Corrección del encuentro

Se conservan de fix5 la ventana sur de S1, Patrol, el único empuje normal a +0,3 s, la etapa de 2 s, sus relojes y el recorrido posterior. Se conserva de fix6 esperar en refugio y colocar **solo en la autoridad al consumir el flanco real**, incluido el cliente operador.

El montaje preparado con `-fracture-qa-teleport` cambia a:

- C3 del catálogo: centro `(-1,8;semialtura;26,75)`, sobre suelo, al oeste de la patrulla. Se coloca una sola vez al entrar en la etapa, con velocidad inicial cero, y queda registrada como `qa_body_place C3`, `logical_target=C2`. No se recoloca después de disparar, no se altera gravedad ni se mueve S1.
- Operador: pies `(-6;0;26,75)`, a 4,2 m al oeste de la caja. El empuje apunta al este. La pose queda fuera del cono/proximidad durante el tramo de preparación y cruce, usando los datos de detección de S1. El refugio sigue siendo `(-10,5;0;22)`.
- La geometría exige caja quieta y sin efecto de gravedad, solapamiento vertical de colliders, sector/rumbo correctos, rayo lateral y corredor de intercepción de S1 **después** del disparo. La velocidad de lanzamiento procede de `min(Impulse/masa, MaxSpeed)`, sin constantes de balance nuevas. Se comprueba el tramo de cruce entre esa velocidad y su mitad contra las extensiones reales de ambos colliders. Estas son guardas de preparación QA; no cambian los criterios físicos de neutralización.
- En el flanco recibido se revalida con retardo restante cero. Además se consulta el mundo de raycast normal con el yaw/pitch consumido, alcance y capacidad originales: debe seleccionar C3 y mantener la dirección horizontal prevista. Un fallo emite `error` y conserva al operador en refugio; no corrige la entrada ni fabrica un resultado.
- `AbilityResolved` registra primero `ability_result` y **retira inmediatamente al operador**, tras la aplicación del impulso y sin esperar snapshot/reloj/fin de etapa. Lo hace también ante un rechazo. La marca de retirada conserva el refugio en las siguientes preparaciones, sin reexposición. Si la vida/victoria impide producir resultado, el cierre de paso retira al operador y emite `error sin_resultado`.

La colocación lateral de la caja es deliberada: permite un contacto corto mientras S1 patrulla y una pose de tiro segura, sin necesitar su persecución. Amplía el montaje artificial de QA existente; no demuestra que se haya transportado la caja hasta allí mediante juego. Sin `-Teleport` no se certifica este montaje ni el recorrido continuo. Las pruebas geométricas no sustituyen PhysX: la build debe acreditar el Impact real con sus umbrales originales.

## 3. T3: los dos eventos adicionales

El recuento correcto de la secuencia observada es 12: ocho cambios de gravedad de cuatro cajas, una neutralización de S1, A, B y victoria. En red hay dos adicionales:

| Evento contado | Host, actor local | Cliente, actor peer |
|---|---|---|
| `downed=1` | seq 78500, t=16,5, tick 1646 | seq 82707, t=16,390625, tick de llegada 1649 |
| `downed=0` | seq 86488, t=18, tick 1742 | seq 91423, t=17,890625, tick de llegada 1745 |

La causa es `Sentinel`, confirmada en Host seq 78492/tick 1646 y retransmitida al cliente con ese mismo origen. La reaparición autoritativa está en Host seq 86480/tick 1742. `downed_cause` y `respawn_checkpoint` se evalúan aparte: **los dos elementos que explican 12/14 son los cambios de estado downed**, no esos eventos de diagnóstico.

T3 entra en C2_impacto a t=15 y coloca al jugador en `(-1,5;0;23)` durante 2 s, aunque `Fire=false` porque su solución es gravedad + caída. No espera ventana en esa etapa. Host entra en Chase a 15,296875 y derriba a 16,5; Offline no sufre esa captura en su fase de patrulla. No son duplicados del relé ni restauraciones de gravedad faltantes.

**Corrección en el guion:** esa etapa sin disparo conserva sus 2 s y espera en `ImpactRefuge`. No prepara ni dispara C3. S_gravedad y los dos empujes al centro del foso permanecen intactos. **El comparador no cambia:** una captura real adicional debe seguir siendo FALLA.

Se regeneró el informe de los **tres CSV completos** de fix6-T3-r1 en 48,117 s. Sus 96 filas son idénticas byte por byte al original, SHA-256 `F4DB3A9591B985AECEAC0A878E14F4BCDB9D8AF93D3770F9268DDEEA4F514296`: Offline↔Host y Offline↔Cliente mantienen FALLA 12/14; Host↔Cliente PASA. Esto valida el diagnóstico y que no se oculta el fallo antiguo; no es evidencia de la ejecución de fix7.

## Validación y entrega a Claude

- Compilación C# externa de los nueve assemblies de juego, QA Assembly-CSharp y suite EditMode completa contra referencias instaladas de Unity/Fusion: **0 errores**, advertencias existentes. Sin Editor, build ni weaving.
- **278/278 pruebas puras .NET**. Las nuevas comprueban el cruce de rectángulo/cápsula a 50/64 Hz y 4/6/8 m/s, seguridad de operador/refugio, rechazo del montaje anterior y del lanzamiento demasiado lento, y T3 sin visita a una pose de disparo inutilizada. No ejecutan contactos, NavMesh ni Fusion.
- **176/176 comprobaciones PowerShell**, incluidas cuatro nuevas sobre 12/14: conservar la captura adicional del host/cliente y aceptar doce eventos cuando no existe esa captura.
- `git diff --check` sin errores. No se hizo commit.
- Evidencia local ignorada en `Temp/F5-fix7-check/`: `compile.log`, `qa.log`, `pure-results.log`, `powershell-results.log`, `input-hashes.csv`, `impact-timing.csv`, `T3-comparacion.csv` y extractos para diagnóstico. Los extractos no se presentan como CSV íntegros aprobables.

Claude debe revisar este diff, ejecutar EditMode/PlayMode y construir **el mismo paquete nuevo** para los procesos Offline/Host/Cliente. No hay referencias nuevas de escena/prefab que conectar. Conservar XML, consola, hashes de paquete/assemblies y CSV completos.

Aceptación pendiente, sin ampliar tolerancias:

1. **T1 y T12a: dos corridas consecutivas con hitos PASA en Offline, Host y Cliente.** Comprobar C3 Accepted, S1 por Impact con impactor C3, ausencia de derribos, `qa_body_place` único, tiro lateral y `C2_impacto_retirada_autoritativa` en el mismo tick del resultado. Repetir con cliente operador para cubrir el flanco recibido por el host.
2. **T3 sin FALLA de recuento:** doce eventos en cada rol, sin Sentinel downed; conservar S1 por Fall, gravedad/restauraciones y el resto de los hitos. No basta con que desaparezca 12/14 si falta otro evento.
3. Regresión T2/T4/T6/T10/T12b según la tanda limpia informada por Claude; conservar T4 sin derribos y con sus cinco recuperaciones. T5/T12c mantienen sus hitos y sus FALLA temporales de downed mientras persistan los residuos; este bloque no los reclasifica. N1 y laboratorio sin argumentos QA en 1P/2P.

Ejemplo desde la raíz que reciba el diff, usando carpetas nuevas:

```powershell
foreach ($scenario in @('T1','T12a')) {
    foreach ($run in 1..2) {
        & ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Run-N1Qa.ps1')))) -Build ./Builds/F5-fix7/Fracture.exe -Scenario $scenario -Teleport -TimeoutSeconds 360 -OutputDirectory "./Temp/QA-N1/fix7-$scenario-r$run"
    }
}
```

Para cliente operador, añadir `-HostScenario Quieto -ClientScenario $scenario` y usar otra carpeta, por ejemplo `fix7-T1-cliente-r1`. T3 usa una carpeta propia con `-Scenario T3`. Solo Claude/QA puede cerrar los resultados tras observar la build nueva.

Riesgos pendientes: contacto y momento normal reales de C3, asentamiento final entre 50/64 Hz, actualización del NavMesh alrededor de la caja preparada, orientación/snapshots del cliente y llegada tardía del flanco. La revalidación puede rechazar un montaje si cambian esas condiciones; el error se conserva en la comparación. El montaje no certifica transporte natural de C3, recorrido continuo, foco, rendimiento humano ni dos laptops.
