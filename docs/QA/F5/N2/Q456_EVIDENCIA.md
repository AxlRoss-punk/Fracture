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
| Q3 | En curso (Codex F5-08a-Q3) | Alineado con D-028: tras la victoria basta pulsar R. Política configurada: RestartsLevel. Con la build w, Q3-Host pasa early y edge; late falla porque el arnés mantiene una pulsación nueva en N2 hasta los 4 s, que por la regla MVP reinicia, así que no es defecto de producto. Q3-Client: la medición del tick de entrada está en ajuste |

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
