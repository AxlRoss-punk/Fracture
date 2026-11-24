# F5-2.g — Regresión automática con la build F5-2ef-g (2026-11-23/24, Claude)

Build `Builds/F5-2ef-g/Fracture.exe` (código de `82a7a9d`). Variante sin N2 para Q1: `Builds/F5-2g-sinN2` (misma HEAD, `manage_build` con N2 fuera de la lista de escenas; los ajustes de compilación no cambian). Dos procesos en un PC. Evidencia bruta en `QA_Salida/F5-2g/`.

| Bloque | Resultado | Carpeta |
|---|---|---|
| Q4a-Countdown, Q4b, Q5a-Countdown, Q5a-Loading, Q6a, Q6b (10 ciclos), Q3-Host | PASA | `a_Q456` |
| Q5b, Q4a-Loading, Q3-Client | FALLA en `a_Q456`, **defecto del arnés** → PASA al repetir con región fija | `c_Q5b`, `c_Q4a-Loading`, `c_Q3-Client` |
| Q2 (HostExit y ClientExit) | PASA | `c_Q2` |
| Q1 (variante sin N2) | PASA 3/3 | `e_Q1_1..3` |
| N1, 10 guiones con `-Teleport` (T1–T6, T10, T12a/b/c) | 0 FALLA en Offline, Host y Cliente; 0 `GameNotFound` | `b_N1tp_*` |
| N1, T1 continuo (operador Host) | Victoria en Offline, Host y Cliente, sin aborto ni excepciones; Host↔Cliente PASA. Offline↔red: `secuencia_eventos` FALLA, ya conocida y clasificada (reloj de origen incompleto; sin defecto de jugabilidad, decisión del usuario del 19-nov) | `b_N1cont_T1` |
| Laboratorio MVP 1P (`-fracture-individual -fracture-scene Mision_Laboratorio`) | Humo PASA: Offline, 0 excepciones | `c_Lab1P`, `d_Lab1P` |
| Laboratorio MVP 2P (`Start-CoopLab` con `-fracture-scene` en los dos roles) | Humo PASA: 2/2, Direct, RTT medio 6–7 ms (máx. 31), Centinela patrullando, 0 excepciones | `d_Lab2P` |

**Causa de las tres FALLA de Q456:** `GameNotFound` (32758). El host eligió por ping la región `cae` o `sa`, y el cliente buscó la sala en otra región. Es el mismo defecto que en F5-2.e/f: `Run-CampaignQ456` y `Run-CampaignQ2` no pasaban `-fracture-region`. Corrección en `83c5b18`: `-Region`, `sa` por defecto, vacío = mejor región por ping. Validador sintético 159/159; revisión de Codex APROBADO (`QA_Salida/F5-2g/codex_rev1`). `Run-N1Qa` y `Start-CoopLab` no se tocaron: en esta tanda eligieron `sa` sin fallar. Si aparece `GameNotFound`, hay que añadirles el mismo argumento.

**Falsos negativos de uso, descartados:**
- `c_Lab2P`: el cliente sin `-fracture-scene` recibe `ConnectionRefused`.
- `powershell -File` no admite arrays en `-HostArguments`.

Ninguno de los dos es un defecto del juego.

Pendiente de F5-2.g: la prueba manual del usuario (`GUION_PRUEBA_USUARIO_N2.md`, incluidos M14b/M14c), la medición b/c en el ejecutable y T1 continuo con el Cliente como operador (opcional; ya pasó con fix9o).
