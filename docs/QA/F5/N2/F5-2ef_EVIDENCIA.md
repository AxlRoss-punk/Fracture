# F5-2.e / F5-2.f — QA de N2 en build: evidencia parcial (2026-11-21)

Rama `claude/F5-N1`. El arnés es de Codex (`6ced478`, merge `1798b7e`): `N2QaRuntime`/`N2QaWorld`, `-fracture-qa-n2 <caso>` y `tools/Run-QaN2.ps1`. **El encargo se cortó porque Codex agotó su cuota, que no vuelve hasta el 2026-11-25 a las 20:48. No hay informe de Codex.** Claude terminó la integración y corrigió el arnés; esas correcciones están **pendientes de revisión de Codex**.
Uso: `powershell -File tools\Run-QaN2.ps1 -Build <exe> -Case E1..E8|F1..F5|All -OutputDirectory QA_Salida\<nueva>`.

## Defecto de nivel hallado y corregido (montaje, Claude)
- **El panel de la compuerta G de N2 (`Compuerta_MAG/Panel`) no tenía `NavMeshObstacle`.** Un Centinela colocado en Z3 (z=46) volvía patrullando a Z2 a través de G cerrada (cruzó z=38 en `QA_Salida/F5-2ef/d_E1`). Se añadió un `NavMeshObstacle` de caja con tallado y `carveOnlyStationary=0`, que sigue al panel al abrirse. Es el mismo componente que ya tiene `Compuerta`, la compuerta de salida. Cambio de 17 líneas en la escena. Con la build `F5-2ef-b`, S1 se queda en Z3.

## Correcciones de Claude al arnés
1. `To-C1N2`: la ruta original cruzaba la patrulla de S1 y el jugador era derribado (`a_E1`). Ahora va por el oeste hasta el puesto seguro (−3,5; 32,5), rodeando `Pantalla_Puesto`. Además, S1 se coloca en Z3 como **preparación explícita y registrada**: la evasión de S1 es habilidad del jugador y queda para el guion manual.
2. `Captured-N2`: la carga y la captura pueden caer en el mismo tick. Se exige gravedad vigente en la muestra previa y signo − en la muestra de captura.
3. `Start-N2`: `$p.Handle`, porque en PowerShell 5.1 el `ExitCode` llegaba vacío.
4. `Rows-N2 -Event`: filtro textual previo; el JSONL de varios MB agotaba la espera del resultado terminal.
5. `N2QaRuntime`: apunta y selecciona la habilidad desde que se arma la orden. También registra un diagnóstico `aim` con el collider que toca el rayo.

## Resultados 1P (Offline), builds `F5-2ef-c`/`-d`/`-e` (`QA_Salida/F5-2ef/h_*`, `i_*`, `j_E4`)
| Caso | Resultado | Nota |
|---|---|---|
| E1 C1 vía inferior (M4) | **PASA** | Control N2-R1: carga − sin gravedad durante 8 s, sin captura. Después, gravedad + carga −: captura y compuerta abierta |
| E1 C1 vía lateral (M5) | **PASA** | |
| E6 recuperación | **PASA** | Backspace libera; BodyRecovery; C1 repetible |
| E7 empuje durante la adhesión | **PASA** | Termina la adhesión y libera la plaza |
| E7 inmunidad + gravedad | **PASA** (`h_E7`) | En `i_E7`, SIN EVIDENCIA por un archivo de salida repetido del arnés |
| E8 aire tras empuje | **PASA** | Pose fijada en el aire, caída tras vencer |
| E2, E3, E4, E5, E8 borde-Chase | **SIN EVIDENCIA** | Los disparos a M1, en Z1, no generan ningún comando: el rayo toca `Caja_01` a 4,23 m, pero el HUD no muestra mensaje ni resultado. Las cargas a S1, M4 y M5 sí funcionan. Causa abierta, probablemente del arnés |
| E7 impacto (M3 contra S2 adherido) | **SIN EVIDENCIA** | Tiempo agotado: el empuje de M3 no llega. Probablemente la misma causa |
| E8 sin soporte | **FALLA (caso artificial)** | Con el collider de `Suelo_Z1` desactivado por la QA, el Centinela sigue navegando 4,4 s sobre el NavMesh sin suelo físico hasta Z2. En N2 ningún suelo desaparece; es el comportamiento del `NavMeshAgent` cinemático, no de D-045. Queda abierto para la revisión de Codex |

## Resultados 2P
Build `F5-2ef-e` (`QA_Salida/F5-2ef/k_*`): **F4 restante, F2 desconexión y F3 entrada tardía: SIN EVIDENCIA** en Host y Cliente. En F4 y F3 el disparo de gravedad o de carga no genera comando (`resoluciones=0`, el mismo patrón que en Z1). En F3, además, no arrancó el cliente diferido. F2 no demuestra convergencia en tres snapshots. F1 y F5 no se han corrido. No hay ningún FALLA de juego en 2P; tampoco hay evidencia.

## Pendiente
- Causa de los disparos sin comando hacia M1 y M3 en Z1. Después, repetir E2–E5, E7 impacto, E8 borde, F1 y F5.
- Revisión de Codex del arnés y de la corrección de la escena, desde el 25-nov.
- Pruebas con el arma real: `GUION_PRUEBA_USUARIO_N2.md` (F5-2.g).

## 2026-11-22: defecto de 1P corregido y nueva corrida (build `F5-2ef-f`, `QA_Salida/F5-2ef/o_*`)
**Causa del «disparo sin comando»: es un defecto de juego en 1P, no del arnés.** `OfflineMagnetismComposition.Initialize` registraba cada caja solo si `isActiveAndEnabled` era verdadero. Esa propiedad sigue en falso hasta el `OnEnable` de cada componente, y el driver la consulta desde su `Awake`/`OnEnable`. Según el orden de inicialización, en N2 solo entraban 3 de 5 cajas, y `Caja_01` quedaba fuera (diagnóstico temporal: `TryQuery=NotMetal`, `registrado=False n=3`). Corrección: comprobar el estado serializado (`enabled && activeInHierarchy`), también para los Centinelas. EditMode 1942/1942.

| Caso 1P | Resultado |
|---|---|
| E1 (M4 y M5), E3 (los dos signos, cajas y Centinela), E4 (los dos signos), E5, E6, E7 inmunidad + gravedad, E8 aire | **PASA** |
| E2 | FALLA del arnés: el par −,− empieza a 8,6 m, fuera del radio magnético de 8 m, porque las cajas venían separadas del par anterior; con +,− y +,+ se cumple |
| E7 empuje | SIN EVIDENCIA: colisión de archivo de salida en el arnés (con `F5-2ef-e` PASA) |
| E7 impacto, E8 borde-Chase | SIN EVIDENCIA: el empuje de M3 o la carga tras `edge` no llegan; causa abierta |
| E8 sin soporte | FALLA en un caso artificial (sin cambios) |

| Casos 2P | Resultado |
|---|---|
| F1–F5 | Casi todo **SIN EVIDENCIA** porque `Converge-N2` no demuestra la convergencia en tres snapshots; F3 sigue sin arrancar el cliente diferido |
| F1 Centinela | FALLA de la expectativa: el arnés pide 2 plazas, y D-045 (p. 6) dice que readherir al mismo Centinela no consume otra plaza ni prolonga la adhesión; el juego da 1, que es lo correcto |
| F5 Host-empuje | FALLA `readherir-no-prolonga` (`venceSegundo=0`): por analizar, posible orden empuje/carga en el arnés |
No hay ningún FALLA de juego demostrado en 2P. El arnés 2P necesita depurar `Converge-N2`, que es el siguiente paso.

## 2026-11-23: arnés 2P depurado y cierre automático (builds `F5-2ef-f`/`-g`, `QA_Salida/F5-2ef/p_*`…`w*_F3`, `v_All`)
Ningún defecto de juego nuevo. Las causas eran del arnés o de la infraestructura:
1. **`Converge-N2` nunca juntaba 3 snapshots:** releía y parseaba todo el JSONL del host en cada vuelta (~1,6 s con 4,6 MB) y tenía un plazo de 4 s. Con los mismos datos de `o_F2`, sin conexión, coinciden 632 de 634 pares. Ahora la lectura es incremental, con un plazo de 12 s y la historia conservada por variante (`897e0d4`, `27a33e3`).
2. **Lecturas tardías:** el lanzador leía el estado después de que venciera la adhesión de 4 s. Pasaba en F1 Centinela (1/0 con 2/0 en la resolución; **la expectativa correcta sigue siendo 2 plazas**: M3 más la carga aceptada), en F5 `readherir-no-prolonga` (`venceSegundo=0`) y en E3/E4/E7 2P. Ahora se mide la fila del tick, y la retirada, el empuje y la gravedad deben liberar **antes** del vencimiento original.
3. **F3:** el cliente diferido sí arrancaba. Fallaban tres cosas: la tolerancia de `ability-applied` (en Host se registra con el tick previo a la cita); S1, que volvía por G abierta y derribaba al host; y la adhesión, que vencía antes de que el cliente cargara. Ahora el cliente se precarga antes de C1 y S1 se carga justo tras `RequestJoin`, y se exige que la carga sea anterior a la entrada y siga vigente en el primer snapshot del cliente.
4. **`GameNotFound` de Photon (32758):** host y cliente elegían regiones distintas por ping (`cae`/`sa`). Se añadió `-fracture-region`, solo para QA (`861985b`; sin el argumento, el juego no cambia), y el arnés usa `sa` por defecto: 42/42 procesos en `sa` en `v_All`, 0 GameNotFound.
5. **Montajes 1P:** E2 devuelve M1/M2 a su pose inicial antes de cada par. En E7 impacto, M3 se coloca a 2 m de S2: desde 4 m, el rozamiento y el vuelco la frenaban a ~3,6 m/s (momento 36 < 40 del umbral). En E8 borde, el jugador se coloca en z=9: desde z=6, el borde quedaba a 11,06 m, fuera del alcance magnético de 10 m (rechazo correcto del juego). En E7 empuje, se reintenta el reemplazo de `command.json`.

Revisión de Codex: c7f3876 y bfaf483 APROBADO (revisión 1); arnés NO APROBADO → corregido → APROBADO (revisiones 2 y 3); `-fracture-region` APROBADO CON CAMBIOS, cambio aplicado en `434af83` (revisión 4). Detalle en `docs/QA/COLA_REVISION_CODEX.md`.

| Corrida `v_All` (build `F5-2ef-g`, 319 comprobaciones PASA) | Resultado |
|---|---|
| E1–E7 (1P) | **PASA** (E2 3 pares; E7 empuje, inmunidad + gravedad e impacto) |
| E8 borde-Chase, aire tras empuje | **PASA** |
| E8 sin soporte | FALLA en un caso artificial (sin cambios: con el collider de `Suelo_Z1` desactivado por la QA, el `NavMeshAgent` sigue navegando; en N2 ningún suelo desaparece). Codex: no basta para atribuirlo al juego ni para excluirlo; queda para el guion manual (M12/M13) |
| F1 (cajas y Centinela, ambos signos), F2, F4, F5 (14 variantes, Host y Cliente operadores) | **PASA**, con convergencia en tres snapshots |
| F3 entrada tardía | `v_All`: SIN EVIDENCIA (el cliente ya entraba antes de la carga, a los 2,5 s); con la carga inmediata: ver `w*_F3` abajo |
| F3 entrada tardía, carga inmediata tras `RequestJoin` (`w1_F3`, `w2_F3`, `w3_F3`) | **PASA 3/3** (carga 1273–1293 < entrada 1413–1456 < vencimiento 1529–1541; gate, M4 adherida y S1 adherido en el primer snapshot del cliente; convergencia) |

**Cierre de F5-2.e/f (automático):** todos los casos 1P y 2P PASA, salvo E8 sin soporte (caso artificial, causa documentada arriba). EditMode 1951/1951. Lo que solo puede comprobar una persona (arma real, teclado, dos laptops, el tránsito de S1 por G abierta y su bloqueo al cerrarla) pasa a F5-2.g: `GUION_PRUEBA_USUARIO_N2.md` con la build `Builds/F5-2ef-g`.
