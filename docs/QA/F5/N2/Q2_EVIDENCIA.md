# F5-08.a — Q2 real (transición N1→N2 en red), 2026-11-20

Build `Builds/F5-lote2127e` (HEAD `2c377be` + registros), dos procesos en un PC, `tools/Run-CampaignQ2.ps1`.

| Corrida | Resultado | Causa |
|---|---|---|
| q2_1 | FALLA | Guion T1 del host: `despeje_fallido:C3` |
| q2_2 | FALLA | Ambas pasadas llegan a N2 y guardan, pero: errores «Can't remove…» al retirar el descriptor (gateway) y NullReference del arnés tras descargar N1 |
| q2_3 | FALLA | Host limpio; en el cliente, `NetHud` lee `CampaignEpoch` del avatar retirado |
| q2_4, q2_5 | FALLA | `despeje_fallido:C3`: el empuje a C3 golpea C1 (`logical_target=C3 target=C1`); ajeno a la campaña |
| q2_6c | FALLA | `PhotonCloudTimeout` al arrancar (red externa) |
| **q2_7c** (cliente operador) | **PASA** | 0 errores |
| **q2_8h** (host operador) | **PASA** | 0 errores |

Correcciones: `2c377be` (Codex APROBADO, `QA_Salida/Codex/lote2127/outP.txt`). Validación de Q2: mismo runner, sala y PlayerRef; una sola carga; N2 Playing; progreso guardado por rol con claves QA distintas.

Pendiente:
- Q1 y Q3–Q6.
- Q2 en dos equipos.
- Fragilidad del guion T1 en C3 (el empuje alcanza C1), para el arnés de Codex.
- Reglas A1–A9 sin aprobar: los valores siguen provisionales y nada entra en `main`.

## Actualización 04:45: guion T1 estable

| Corrida | Build | Resultado |
|---|---|---|
| t1fix_h1..3 (solo host) | F5-lote2127g | 1/3 PASA: revalidar el rayo no basta |
| s2wait_h1..4 (solo host) | F5-lote2127h | 4/4 PASA tras esperar a que S2 salga del corredor |
| s2wait_full | F5-lote2127h | Host PASA; cliente FALLA por regresión del proxy (identificaba C5) |
| **final_1..3 (completo)** | **F5-lote2127i** | **3/3 PASA, 6/6 pasadas** |
| T1 Offline (`QA_Salida/N1/t1fix_off1`) | F5-lote2127i | PASA: C3 despejado, victoria y 0 errores |

Causa de `despeje_fallido:C3`: la caja chocaba con el Centinela S2, que en esa fase de su patrulla cruza el pasillo (x≈0, z=47).

Correcciones de Codex: `04efde4` (más el filtro de T7-victoria), `28c548c` y `39d7d05`. Las revisó Claude con prueba en Unity. EditMode 1643/1643.

Riesgo residual: S2 podría entrar al corredor mientras la caja viaja (~1,5 s); 9 de 9 corridas pasan con esta lógica.
