# F5-1.f/g — QA-N1b y FPS b/c bajo carga (2026-11-25, Claude; arnés de Codex)

Evidencia en bruto: `QA_Salida/F5-1fg/` (`a_N1b_All`, `b_FPS_carga_N1`, `c_`/`d_humo_T12c`, `e_FPS_carga_N1|N2|N3`, `f_ritmo_*`; encargos de Codex en `codex/`). Región Photon `sa`. Builds: `F5-3g3` (`38ce497`), `F5-1fg2` (`b1ba963`) y `F5-1fg3` (`70e096c`). Solo cambia código QA. EditMode 2102/2102 en cada build.

## T7–T9 (`Run-N1bQa.ps1 -Scenario All -RestartAttempts 30`, F5-3g3)

**39 PASA · 1 SIN EVIDENCIA · `logs-sin-errores` PASA**: el filtro del rechazo esperado `GameClosed` de `04efde4` funciona.
- PASA: T7 A/AB/S1 (estado, aparición libre y poses), CP1 y reentrada con el checkpoint inicial, cierre único y rechazo durante la victoria. También T8: sale el Cliente (el host gana solo), sale el Host (el Cliente vuelve al menú con aviso) y cierre único. Y T9 en el mismo tick, con ±1 tick y en sentidos opuestos: dos comandos, dos aplicaciones, impulso con `clamp` ±0,001 m/s, límite y poses.
- **SIN EVIDENCIA: T7-rechazo-reinicio.** En 30 intentos ninguna negociación coincidió con el tick de R. Es el límite que el informe del arnés ya conocía. La regla está cubierta por EditMode (`NetworkRestartClosesAdmissionResetsObjectivesAndReopensOnlyOnTheNextTick`) y por la guarda de `OnConnectRequest`, pero no hay evidencia de extremo a extremo. **Propuesta:** aceptarla como cubierta por la prueba unitaria y la guarda (lo decide el usuario).

## T12b/c en N1 (`Medir-FPS-Carga-N1.ps1`, un rol con foco por corrida, Editor cerrado)

| Carga | Offline | Host | Cliente | Validez |
|---|---|---|---|---|
| b (F5-3g3, 3 reps) | 883 / 901 / 896 | 695 / 710 / 708 | 754 / 750 / 750 | **9/9 PASA**: carga efectiva en los seis tramos, 0 frames > 20 ms, `valida=si` |
| c (F5-1fg2, humo) | 898 | — | — | **1/1 PASA**, 0 frames > 20 ms |
| c 2P (F5-1fg3) | — | carga PASA 3/3 | carga PASA 1/3 | FPS **no representativos** (tirones, ver abajo) |

Defectos del banco c hallados y corregidos (código QA de Claude; la revisión BX de Codex pidió CAMBIOS y se aplicaron en `25fb28d`):
1. En x=9,7 la caja solo apoyaba 0,2 m, caía sola antes del empuje (+1 s) y el empuje salía `Blocked` en los 9 T12c (`b_`), así que se movió (`2b7b4f8`). Según BX, en x=11,6 la cápsula de red (radio 0,5 m) invadía `Pared_Este`, por lo que el banco c pasó al **borde norte del foso**: caja en (8; 0,55; 33,75) sobre `Suelo_Z2_Norte` y operador en (8; 0; 35,2), con empuje hacia −z. La geometría es igual en N1–N3.
2. S1 patrulla Z2 y derribaba al operador (`downed_cause Sentinel`), así que faltaba la caída `Fall` del tramo. Ahora N1 prepara S1 igual que N2/N3 (`b1ba963`). Según BX, eso rompía la carga b de T7-S1 (`banco_sin_preparar`), así que la guarda ahora exige solo S1 neutralizado (`25fb28d`). Regresión con `F5-1fg4` (`h_T7_fg4`): T7 16 PASA, incluido T7-S1, y 1 SIN EVIDENCIA (rechazo durante el reinicio).
3. Script: la comprobación de escena leía el estado del Cliente antes de que existiera (`665f160`).

Con `F5-1fg4` (`25fb28d`), humos con un rol con foco: **N1 c Host: carga PASA**; N1 c Cliente: 4 de 6 empujes (falta la entrada en un tramo, con 53 tirones); **N3 b Host: carga PASA** (N3 enlaza después de CE); N3 c Offline falla por el retraso de la simulación. Ninguna de estas cifras de FPS es válida (tirones). La tanda completa `g_N1b_All_fg4` dio 39 PASA y un `NullReferenceException` intermitente del arnés en `Publish` al cerrar la reentrada de T7-A (1 de 2 ejecuciones; defecto menor del arnés, no del juego).

**Tirones desde ≈07:30Z (hipótesis: estado de la máquina, causa no demostrada):** se pierden ~0,5 s cada 1–2 s (19,5 s de 60 s), tanto con `fg2` como con `fg3`, en Offline y en red. En la primera tanda, con las mismas builds, había 0 frames > 20 ms. La simulación Offline acumula retraso (11,1 s por 500 ticks frente a 10,0) y por eso faltan efectos en algún tramo de 10 s. Las tandas `e_`/`f_` tienen `valida=si` en el capturador (foco y escena), pero no son representativas como medida de rendimiento. **Pendiente:** repetir T12c 2P y N2/N3 con la máquina en reposo (comandos en `docs/QA/F5/N2/FPS_BC_N2N3_INFORME.md`).

## N2/N3 (FPS b/c con foco por rol)
- N2 (`e_FPS_carga_N2`): la preparación de S1 y la carga funcionan (Host b 3/3, Host c 3/3 y Cliente c 2/3 con carga PASA), pero los FPS no son válidos por los tirones de la máquina.
- N3: con `fg3` el runner no enlazaba (tick 0) porque Bind exigía dos estabilizadores y N3 no tiene ninguno. Corregido por Codex CE (`9b9da0f`), con un diagnóstico `bind_wait`/`harness_error` por motivo; con `fg4`, N3 b Host carga PASA.

## Estado
**2026-11-26:** el usuario acepta T7-rechazo-reinicio como cubierto por EditMode y la guarda de conexión («acepto T7 y D1»): F5-1.f **Completado**. F5-1.g: T12c 2P válida el 26-nov (`../FPS_BC_2026-11-26.md`); solo falta T11 manual, en el guion C de `../ACTA_F5-09.md`.

F5-1.f **En pruebas** (histórico): solo faltaba T7-rechazo-reinicio (propuesta arriba). F5-1.g **En pruebas**: T12b válida; faltan T12c 2P válida y T11, que es manual.
