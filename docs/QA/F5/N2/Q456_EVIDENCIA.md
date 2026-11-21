# F5-08a — Q4/Q5/Q6 automatizados: evidencia (2026-11-20)

Runner: `tools/Run-CampaignQ456.ps1`, de Codex (F5-08a-Qauto, ab0146b), con correcciones de Claude:
- 8cb4e8c: T1 acepta las opciones del controlador; el censo no cuenta el Offline inactivo; protección contra `TMP_Text` nulo.
- eb53f0d, 1e11543: tolera un descriptor pasivo solo en la ventana de carga y la orden QA `menu` usa la ruta F10, que incluye `DestroySessionRoot`.
- 0d73349: Q6a usa el volumen real del checkpoint; Q5b acepta `ConnectionLost`.
- 3267e5d: filtro exacto de `GameClosed 32764` en Q4a.

Corridas con dos procesos en un PC; salidas en `QA_Salida/CampaignQ456/`. El validador sintético da 44/44 y EditMode 1684/1684.

**Resultado consolidado (08:32, build `F5-lote2127s`, `QA_Salida/CampaignQ456/s_all`): Q456 PASA 8/8.** Incluye Q6b con 10 ciclos. Q5a-Loading además PASA 2/2 por separado (`s_Q5aL_1`, `s_Q5aL_2`).

| Caso | Resultado | Nota |
|---|---|---|
| Q5a-Countdown | PASA | El cliente sale durante el aviso; el host llega a N2 solo y guarda |
| Q5a-Loading | PASA | El cliente termina en su `scene_start` con `Process.Kill`, porque `Environment.Exit` se bloqueaba en el Player. El host ve `left` y llega a N2 solo |
| Q5b | PASA | Al caer el host, el cliente recibe `ConnectionLost` y vuelve a un menú limpio con aviso |
| Q4a-Countdown | PASA | La ventana QA de 12 s antes de liberar Join da un rechazo `GameClosed 32764` durante el aviso, sin avatar nuevo |
| Q4a-Loading | PASA | Igual, durante la carga, acreditada por `scene_start`/`scene_done` |
| Q4b | PASA | Entra al N2 vivo y llega a checkpoint Inicio |
| Q6a | PASA | Checkpoint avanzado y caja movida antes de cerrar; Continuar en una sala nueva da un N2 limpio en ambos |
| Q6b | PASA, 10 ciclos | Ruta F10 (`DestroySessionRoot`) sin gateways, runners ni callbacks duplicados |
| Q1 | PASA 3/3 (build `u-sinN2`: `u_Q1_1..3`) | Victoria estable con «N2 aun no disponible en esta version»; esperar más del aviso no carga ni guarda N2; R por entrada QA scripted repite N1 (época 1→2, misma partida/runner/PlayerRef/sala); el menú cierra el runner |
| Q3 | PASA (build `F5-lote2127x`: `x_Q3-Host`, `x_Q3-Client`) | Alineado con D-028: tras la victoria basta pulsar R; política RestartsLevel. Host y Cliente: early (−8 ticks) y edge (0, frontera exacta: petición válida en vencimiento) reinician N1; late (pulsación tras el vencimiento, ya en destino) sigue a N2. Checkpoint individual, R común antes de la victoria siguiente y política alternativa siguen manuales |

Historial: con las builds j–q hubo fallos, todos en los ganchos o el validador QA, ninguno de producto.
- Claude: argumentos T1; censo de Offline y del descriptor pasivo; orden `menu` sin `DestroySessionRoot`; volumen del checkpoint; `File.Replace`; sala de Q6a.
- Codex: ventana previa al Join; cierre en `scene_start`.

Revisiones de Codex:
- 06:40: un hallazgo medio, resuelto.
- F5-08a-Qauto2: tres hallazgos medios sobre el diff de Claude, resueltos.
- 61fc23b: sin hallazgos bloqueantes.

Pruebas: EditMode 1698/1698; sintéticas 69/69.

Límites:
- Las corridas son de un solo PC. Faltan Q2, Q4 y Q5 esenciales en dos laptops, una prueba del usuario.
- La ventana de 12 s y `Process.Kill` son artificiales: solo QA, con la CLI `-fracture-qa-*`.
- Q1 y Q3 siguen siendo manuales.

Regresión Q2 con la build s (08:37, `QA_Salida/CampaignQ2/s_regresion`): PASA en HostExit y en ClientExit.

**Actualización 09:43 (build `F5-lote2127u`):**
- Q456 PASA 8/8 (`u_all`) y Q1 PASA 3/3 (`F5-lote2127u-sinN2`).
- Correcciones: Codex F5-08a-Q1, y la guarda `SafeDeltaTime` de Claude (`0687899`). Antes, el cliente desactivaba el controlador QA al leer `DeltaTime` antes del primer estado del servidor.
- Validador: el cliente puede ver dos generaciones de objetos entre `scene_start` y `scene_done` durante la recarga por R. Se tolera solo en esa ventana y con convergencia a 1 misión y 2 avatares; anotado como transitorio de `FindObjectsByType`.
- EditMode 1710/1710; sintéticas 121/121.

**Actualización 11:40 (build `F5-lote2127x`, Codex `ad30e08` + Claude `4d4a748`, `a1d768f`):**
- **Q3-Host PASA y Q3-Client PASA** (`x_Q3-Host`, `x_Q3-Client`), 3/3 pruebas cada uno.
- Regresión **Q456 PASA 8/8** con 10 ciclos (`x_all`).
- EditMode 1719/1719; sintéticas 159.
- Con esto, Q1–Q6 de F5-08.a bloque 2 están automatizados y pasan en un PC. Falta la prueba en dos laptops (usuario).
- Revisión de Codex de `4d4a748` y `a1d768f` (medium, 19 871 tokens): sin hallazgos.

**Regresión 15:59 (build `F5-lote2127y`, con N2-R1 `62b840b` y viento en Fusion `f60fdac`, que cambian NetAbilities/NetInputMapper):** Q3-Host PASA, Q3-Client PASA, Q456 PASA 8/8 con 10 ciclos (`y_Q3-Host`, `y_Q3-Client`, `y_all`) y Q2 PASA HostExit/ClientExit, 0 errores (`QA_Salida/CampaignQ2/y_regresion`). EditMode 1798/1798.

**Regresión 2026-11-21 (build `F5-lote2127z`, corrección del pulso tras tick sin entrada en `NetAbilities.cs:222`, `e8ebec3`):** Q3-Host PASA (`z_Q3-Host`). Q3-Client FALLA una vez en edge por `[QA-N1] SIN EVIDENCIA capture: NullReferenceException` del observador `EquivalenceRunner.Capture` durante la recarga por R (arnés, en el cliente; el cambio solo corre en el host) y PASA al repetir (`z_Q3-Client`, `z_Q3-Client-r2`). Q456 7/8 en `z_all`: Q5a-Countdown FALLA antes de jugar por `GameNotFound` de Photon (el cliente se une antes de que la sala sea visible) y PASA 10/10 al repetir (`z_Q5a-Countdown-r2`). Q2 PASA HostExit/ClientExit, 0 errores (`QA_Salida/CampaignQ2/z_regresion`). EditMode 1799/1799. La carrera del observador se encarga a Codex (F5-02-W).

**Regresión 2026-11-21 (build `F5-02-We`, con el arnés de viento y el observador QA corregido, `b6f1177`):** Q3-Host PASA, Q3-Client PASA a la primera (sin la carrera del observador), Q456 PASA 8/8 con 10 ciclos y Q2 PASA HostExit/ClientExit, 0 errores (`zw_Q3-Host`, `zw_Q3-Client`, `zw_all`, `QA_Salida/CampaignQ2/zw_regresion`). EditMode 1837/1837.
