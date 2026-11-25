# F5-08.b — Guardián: evidencia (En curso)

**Estado a 2026-11-25 18:25 (segunda parada segura pedida por el usuario):** integrado en `claude/F5-N1` (`8978200`), **`main` sin avanzar** (`746dc5b`). Falta superar la QA G en 1P, Host y Cliente.

## Código y montaje
- Codex CM (`142be70`): `SentinelData_Guardian` (80 kg, 1,25/2,2 m/s; umbrales de impacto del Centinela), encuentro liberado por el primer N2-R1 válido, D-045/D-018/D-025 extendidas, tipo replicado por catálogo, marcador de presentación.
- Revisión de Claude (`1e5eda1`): se revierte la exclusión de actores como impactores (cambiaba S1/S2; fuera de D-048; Codex lo acepta en CO); `SetEncounterActive` solo al liberarse.
- Montaje en N2: Guardián ID 1002 en (9;0;44), yaw 180, patrulla (9;0;44)→(9;0;46), zona de caída del foso; `Armadura_Guardian` (sin collider) en `Centinela`/`Centinela_Red`; **`Caja_06`** de 10 kg en (9;0,5;42), al final de los catálogos (precisión de montaje de D-048 aprobada por el usuario: «ok, Caja_06 nueva»).
- Codex revisó `1e5eda1`: **APROBADO CON CAMBIOS** (CO; el cambio era del arnés y está aplicado).

## Pruebas
| Prueba | Build / commit | Resultado |
|---|---|---|
| EditMode | `48e7be0` | 2227/2227 PASA (incluye la prueba de montaje del Guardián) |
| Play 1P (Editor) | `1e5eda1` | `Caja_06` a 8 m/s neutraliza al Guardián (capa 11, en su sitio); liberado, persigue y derriba al jugador (reaparece en CP0) |
| Campaña Q2 | `F5-08b` | PASA (Host y Cliente, 0 errores) |
| Campaña Q456 | `F5-08b` | 8/8 PASA (Q4a-Loading PASA al repetir tras un timeout de lanzamiento) |
| N2 All | `F5-08b` (`1e5eda1`) | E1–E7, F1–F4 PASA; E8 sin soporte FALLA (artificial conocido); F5 1 SIN; **S FALLA**: el Guardián liberado derriba al operador (el arnés no lo veía) |
| N2 All | `F5-08b-co` (`48e7be0`, Guardián aparcado) | S Offline y C1 en red vuelven a PASA; **F2/F3/F4 SIN EVIDENCIA** (regresión del arnés de CO); S Host: el host reaparece en el spawn a mitad del caso |
| N2 G | `F5-08b-co` | Offline SIN 10/10, Host/Cliente FALLA/SIN: defectos del arnés (CP) y `ExceptionOnConnect` de Photon en 2 variantes del Cliente |
| N2 G, F2–F4, S | `F5-08b-cp` (`c2981c2`), ejecución de las 17:07 | F2 y F4 PASA; F3 SIN (S1 derriba al host); G: disparos tapados por `G_Tabique_Oeste`, G1 Offline por el criterio, G5 por `Caja_06` en el rayo; S Cliente derribado por S1. Sin defecto de juego (Codex CQ) |
| EditMode | `8978200` | 2229/2229 PASA |
| N2 G | `F5-08b-cq` (`d2751a9`) | **PASA en los tres roles:** G1, G2-empuje (se desplaza menos que S2), G3-directo (el empuje no neutraliza) y G4 completo (D-045: 4 s, inmunidad, cupo y fin por empuje); G4-impacto PASA en Offline y Host (en Cliente, sin resultado). **G2-gravedad FALLA por el criterio:** el Guardián sube más despacio (proporción 0,75 = 60/80, la esperada), pero el arnés exige además los máximos teóricos en una ventana de 0,12 s. **G3-impacto-G5 SIN:** preparación del rayo que debe cruzar el cuerpo neutralizado (Offline y Host) y timeout del Cliente |
| N2 F3 | `F5-08b-cq` | PASA (Host y Cliente) |
| N2 S | `F5-08b-cq` | Solo los 20 hallazgos de legibilidad visual ya conocidos de S-10 (4 Offline, 8 Host, 8 Cliente); sin cortes; la red termina completa (220 PASA por rol) |

Evidencia (no versionada): `QA_Salida/F5-08b/` (a_All, b_Q456, c_Q2, d_Q4a, e_G, f_All, g_G parcial); informes de Codex en `QA_Salida/Codex/f508b/`.

## Siguiente
1. Encargo CR a Codex (`QA_Salida/Codex/f508b/CR_encargo.md`, detenido por la parada antes de cambiar nada): criterio de G2-gravedad (proporción, no máximos) y preparación de G5.
2. Build y repetición de G con la corrección; después E1–E8/F1/F2/F4/F5 con la build final (regresión de D-045 y de N2).
3. Registros → revisión de Codex de los registros y del código de Claude → `main`; F5-08.b En pruebas.
Plazos de D-048: candidato revisable el 30-nov y QA 1P/2P superada el 1-dic; si no, se retira.
