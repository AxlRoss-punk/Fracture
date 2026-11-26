# F5-08.b — Guardián: evidencia

**F5-08.b Completado (2026-11-26).** El usuario declara superadas las filas M21–M25 y M16d (1P y dos laptops, build `F5-08b-cq`; declaración global, sin detalle por fila: `docs/QA/F5/PRUEBAS_USUARIO_2026-11-26.md`). Plazo de D-048 cumplido: el Guardián se queda.

**F5-08.b En pruebas (2026-11-25 21:20).** Codex CT aprobó los registros con cambios, ya aplicados. **Estado a 2026-11-25 21:15:** integrado en `claude/F5-N1` (`71f2387`). QA G superada en 1P, Host y Cliente con la build `F5-08b-cq`; el código de juego no cambia desde CQ, porque CR y CS solo tocan el arnés. Pendiente: revisión de Codex de los registros, después `main` y F5-08.b En pruebas.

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
| N2 G | `F5-08b-cq` + arnés CR (`23f30df`), j_G | Offline PASA 10/10. Host y Cliente: resultado agregado SIN EVIDENCIA, pero todas las comprobaciones individuales PASA, incluidos **G2-gravedad** (proporción vG/vS2 en [0,62; 0,88]) y **G5** (restos en capa 11, Magnetism y Push los atraviesan, el jugador pasa). Solo queda SIN Cliente-G3-impacto-G5: el arnés colocaba a S1 sobre los restos y S1 quedaba neutralizado |
| N2 All | `F5-08b-cq`, j_All | E1–E7 y F1–F5 PASA (regresión de D-045: E3–E7, F1, F5). E8 sin soporte FALLA (caso artificial conocido desde F5-2ef, sin cambios). S: los 20 hallazgos visuales de S-10 y una interrupción intermitente de lectura en Offline |
| N2 S | `F5-08b-cq`, j_S | Solo los 20 hallazgos visuales de S-10, sin interrupciones |
| N2 G | `F5-08b-cq` + arnés CS (`e452b10`), k_G | Offline PASA 10/10; Cliente-G3-impacto-G5 PASA completo (captor por un lateral libre, derribo y reaparición); 482 PASA. Dos SIN intermitentes de preparación en Host: pose local/autoridad en G3-impacto-G5 y `G_Tabique_Este` tapando un tiro en G4-inmunidad. Las dos variantes pasan enteras en j_G |
| Regresión N1, laboratorio y N3 | `F5-08b-cq`, l_reg (22:05–22:48) | N1, 10 guiones `-Teleport`: 0 FALLA y mismos recuentos que F5-3g; en T12a/b/c, `frames_*` SIN porque ninguna ventana tuvo foco (`foco=0`). T1 continuo: solo la `secuencia_eventos` Offline↔red conocida. Laboratorio y N3: humo 1P y 2P (2/2), 0 excepciones; S1/S2 de N3 en las posiciones de F5-3g |

**Conclusión: cobertura acumulada de criterios superada.** Sumando j_G y k_G, con la misma build, cada criterio de G (G1–G5) pasa en los tres roles; no hubo ninguna ejecución completa limpia. Limitaciones visibles: las dos interrupciones de k_G, E8 sin soporte y S-10. No se ha demostrado ningún defecto de juego del Guardián.

**Hallazgo decidido** (no es de D-048 ni se corrige aquí): las capas 10 y 11 colisionan, y `SentinelController` acepta como impactor a un Centinela neutralizado dinámico. En j_G, S1 colocado artificialmente sobre el cuerpo de G pasa a Neutralized por `Impact, impactor=9`: es compatible con un impacto del cuerpo de G, pero la atribución está pendiente de confirmar (Codex CS no registró el contacto concreto). Afecta también a S1/S2 desde antes del Guardián. Excluirlo sería una regla nueva. Posturas: Codex (CT) propone mantenerlo como reacción en cadena ambiental y Claude coincide (encaja con «disparas al mundo»; los restos ya no bloquean habilidades, G5; sin defecto reproducido fuera del solape artificial; cambiarlo a 15 días de la entrega añade regresión). **Decisión del usuario (2026-11-25): «Sí, mantener».** Se conserva el comportamiento actual, sin regla nueva ni cambio de código.

Evidencia (no versionada): `QA_Salida/F5-08b/` (a_All, b_Q456, c_Q2, d_Q4a, e_G, f_All, g_G parcial, h_*, i_*, j_G, j_All, j_S, k_G); informes de Codex en `QA_Salida/Codex/f508b/`.

## Siguiente
1. Pruebas manuales del usuario en el lote del cierre de fase: filas M16d y M21–M25 de `GUION_PRUEBA_USUARIO_N2.md`, con la build `Builds/F5-08b-cq`.

Plazos de D-048: candidato revisable el 30-nov y QA 1P/2P superada el 1-dic; si no, se retira.
