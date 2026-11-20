# F5-08a — Q4/Q5/Q6 automatizados: evidencia (2026-11-20)

Runner: `tools/Run-CampaignQ456.ps1`, de Codex (F5-08a-Qauto, ab0146b), con correcciones de Claude:
- 8cb4e8c: T1 acepta las opciones del controlador; el censo no cuenta el Offline inactivo; protección contra `TMP_Text` nulo.
- eb53f0d, 1e11543: tolera un descriptor pasivo solo en la ventana de carga y la orden QA `menu` usa la ruta F10, que incluye `DestroySessionRoot`.
- 0d73349: Q6a usa el volumen real del checkpoint; Q5b acepta `ConnectionLost`.
- 3267e5d: filtro exacto de `GameClosed 32764` en Q4a.

Corridas con dos procesos en un PC; salidas en `QA_Salida/CampaignQ456/`. El validador sintético da 44/44 y EditMode 1684/1684.

| Caso | Resultado | Build / carpeta | Nota |
|---|---|---|---|
| Q5a-Countdown | **PASA** (en m y en n) | `m_all`, `n_all` | El cliente sale durante el aviso; el host llega a N2 solo y guarda |
| Q5a-Loading | **PASA** en m y p, **FALLA** en n | `m_all`, `p_Q5a-Loading` | En n la carga terminó antes de que el cliente saliera: sensible a la temporización |
| Q5b | **PASA** (revalidado) | `o_Q5b` | El cliente recibe `ConnectionLost` y vuelve a un menú limpio con aviso; el criterio se amplió a `reason=ConnectionLost` |
| Q4a-Countdown | **PASA** (revalidado) | `p_Q4a-Countdown` | Rechazo `GameClosed 32764` dentro del aviso del host, sin avatar nuevo |
| Q4a-Loading | **SIN EVIDENCIA** | `p_Q4a-Loading` | La carga dura unos 14 ms y la pausa de 3 s no se activa (en `scene_start` la fase aún es VictoryCountdown); Join sale tarde y Photon tarda unos 5 s en conectar |
| Q4b | **PASA** | `o_Q4b` | Entra al N2 vivo y llega a checkpoint Inicio |
| Q6a | **PASA** | `q_Q6a` (build q) | Checkpoint avanzado y caja desplazada 4 m antes de cerrar; Continuar en una sala nueva da un N2 limpio en ambos (checkpoints iniciales y cajas en su origen) |
| Q6b | **PASA**, 10 ciclos | `o_Q6b` | Tras usar la ruta F10, sin gateways, runners ni callbacks duplicados |
| Q1 / Q3 | No automatizados | — | Q1 necesita una build sin N2; Q3, coordinación por tick (Codex) |

Hallazgo de producto: ninguno. Todos los fallos estaban en los ganchos o en el validador QA. Que la orden QA `menu` no destruyera el gateway era un defecto del gancho; F10 sí llama a `DestroySessionRoot`.

Pendiente:
1. Q4a-Loading y Q4a-Countdown robusto. Rediseño de Codex: preconectar el cliente a Photon antes del aviso, o mantener una ventana de admisión cerrada más larga que la conexión.
2. Q5a-Loading estable.
3. Revisión de Codex del diff de Claude (adbd60d..3267e5d). La primera parte la revisó a las 06:40: un hallazgo medio, ya resuelto.
