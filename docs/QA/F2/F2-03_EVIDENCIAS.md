# F2-03 — Evidencias del encuentro con varias soluciones

**Criterio del checklist:** dos soluciones diferentes probadas sin guion rígido.
**Diseño:** Claude (D-021) con opinión independiente de Codex (D-015); ver `docs/LevelDesign/F2-03_ENCUENTRO.md`. **D-023** (empuje sin componente hacia abajo) aprobada por el usuario; código de Codex (`16aae5a`), ajuste de orden de Claude (`825105b`: la dirección se valida antes de que el host ceda la pose). **Escena:** Claude (`3dae194`, `74c955d`; evasión de obstáculos del Centinela desactivada `ee1e7fd`; Caja_03 a 1,7 m de la ruta). **Revisiones:** Claude sobre el código de Codex (1 baja corregida); Codex sobre lo de Claude: 1.ª revisión (`89f038f`) 2 medias y 2 bajas; 2.ª (`acb818b`) 2 medias y 1 baja; todas atendidas (§3 bis, §3 ter); 3.ª pendiente.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-04)
**405/405** (383 anteriores + 22 de `PushDirectionTests`). Lista completa en `evidencias/10_F2-03_EditMode_405.txt`.

## 2. D-023 en Play (comparación pedida por Codex; `evidencias/08`)
| Caso | Antes (F2-02, ev. 04) | Con D-023 |
|---|---|---|
| Caja de 10 kg apoyada, jugador a 2,5 m (apuntado 24° hacia abajo) | 7,32 m/s horizontales, recorrido 0,02 m | v inicial (8; 0; 0), recorrido **3,35 m** |
| Caja de 10 kg sobre otra de 10 kg | — | La de arriba sale a (8; 0; 0) y recorre 6,03 m sin elevarse (altura máx. 1,50 = la inicial); la de abajo se desplaza 0,00 m |
| Caja flotando (gravedad + empuje 1 s después) | — | Apuntado (0,97; −0,26; 0), hacia abajo: impulso horizontal (8 m/s); los 0,5 m/s verticales son el ascenso que ya tenía. 7,85 m en 2 s. (Que el apuntado hacia arriba se conserva lo cubren las pruebas EditMode, no este caso) |

## 3. Encuentro en `Mision_Laboratorio` (modo Play)
| Caso | Observado | Resultado | Evidencia |
|---|---|---|---|
| Inicio | Jugador quieto en el inicio 20 s: 4 llegadas a la patrulla (P0→P1→P2→P0), sin persecución. Todos los puntos a > 12 m del inicio | Correcto | 07 |
| **Solución 1: foso** | Centinela esperando en P1; gravedad y, 1 s después, empuje hacia el norte → cae al foso: `Neutralized` **Fall** | Correcto | 07 |
| **Solución 2: caja desde el suelo** | Intento 1 (Caja_03): la caja llega tarde (separación mínima 0,26 m), sin neutralizar. Intento 2 (Caja_02): empujada a 8 m/s hacia el Centinela que camina → `Neutralized` **Impact**, impactor 2 | Correcto (depende de la sincronización, sin guion) | 09 |
| **Solución 3: caja desde la plataforma** | Jugador sobre `Plataforma_Oeste` empuja Caja_01 hacia el Centinela que espera en P0 → `Neutralized` **Impact**, impactor 1, 25 ticks después | Correcto | 08 |
| Paso junto a las cajas del suelo | Primera colocación: 3,13 m y 4,47 m de la ruta (demasiado lejos para el rozamiento medido). Se recolocaron a ~1,8 m del recorrido real calculado con el NavMesh | Ajuste de nivel | 08 |

Consola: Claude la consultó (`read_console`, errores y advertencias) solo al terminar la sesión de la evidencia 09 y estaba vacía; esa salida no se conservó (observación sin archivo adjunto) y en las sesiones 07 y 08 no se consultó. Las sesiones de variaciones (§3 bis) sí adjuntan la consulta. Las tres soluciones usan caminos distintos (caída / impacto desde el suelo / impacto desde la altura) y ninguna depende de disparadores ni de una caja concreta.

## 3 bis. Variaciones en la versión final (tras la revisión de Codex; `evidencias/11`)
Cada variante en un Play nuevo, con D-023, y con la consola contada al inicio y al final de cada sesión (0 errores y 0 advertencias en todas).
| Variante | Diferencia respecto del primer éxito | Resultado |
|---|---|---|
| **V1 foso** | Gravedad con el Centinela **caminando** a 1,5 m de P1 (no esperando); empuje en diagonal desde el suroeste | `Neutralized` **Fall** (tick 536) |
| **V2 caja desde el suelo** | **Otra caja** (Caja_03) y disparo calculado por intercepción con el Centinela caminando | 4 intentos fallidos documentados (ver abajo) y éxito final: `Neutralized` **Impact**, impactor 3 (tick 1385) |
| **V3 caja desde la plataforma** | Centinela **caminando** hacia P0 (no esperando), apuntando a su posición prevista | `Neutralized` **Impact**, impactor 1 (tick 1635) |

Hallazgos de V2 (corregidos en el nivel, no en el código):
1. Con umbral de 2,2 m el disparo nunca ocurrió: el Centinela pasa a ~2,4 m del centro de Caja_03.
2. Dos fallos a 0,23 m (V2b, V2c) con la **evasión de obstáculos del `NavMeshAgent`** activa (`HighQualityObstacleAvoidance`; las cajas llevan `NavMeshObstacle`). Causa probable: el agente se apartaba de la caja en movimiento. No se midió su trayectoria; lo apoya, sin demostrarlo, que sin evasión la separación bajara a 0,11 m en condiciones parecidas (disparo con el Centinela en x = 4,84 en V2c y x = 5,12 en V2d). Desactivada en el prefab (`ee1e7fd`); afecta también a `Sandbox_Laboratorio`.
3. Sin evasión, fallo a 0,11 m: a 2,4 m de la ruta la caja frena antes de tocarlo. Caja_03 se acercó a 1,7 m → impacto.

## 3 ter. Regresión y verificación final (tras la segunda revisión de Codex; `evidencias/12`)
Las variaciones de §3 bis mezclaban configuraciones (V1 se ejecutó antes de desactivar la evasión). Se repitió todo en la **configuración final** (HEAD `a4daf23`), cada sesión en un Play nuevo con su preparación registrada (evasión, D-023, posiciones de jugador, Centinela, patrulla y cajas) y la consola contada al inicio y al final (0 errores y 0 advertencias en todas).

**Regresión de F2-01/F2-02 sin evasión de obstáculos**
| Caso | Observado | Resultado |
|---|---|---|
| R1. Caja quieta en mitad del tramo P1→P2 | Rodeada a 0,13 m; la caja no se mueve (0,000 m) | Correcto |
| R2. Caja colocada 0,75 m delante del Centinela que camina | La **empuja 3,99 m** por su ruta (no llega a recortar el NavMesh mientras se mueve); no se neutraliza | Riesgo confirmado; aceptado como **B-3** (ver §4) |
| R3. Detección → persecución → búsqueda → patrulla | Chase a los 15 ticks (0,30 s); Search 2,50 s después de ocultarse; Patrol 3,28 s después | Correcto (el primer intento, en R, fue inválido por preparación) |
| R4. Empuje → Manipulated → Search → Patrol | Vuelve cinemático, con agente y sobre el NavMesh | Correcto |

**Soluciones en la configuración final**
| Variante | Resultado |
|---|---|
| V1 foso, Centinela caminando a 1,5 m de P1, empuje en diagonal desde el suroeste | `Neutralized` **Fall** (tick 3308) |
| V2 Caja_03 desde el suelo, disparo por intercepción | `Neutralized` **Impact**, impactor 3 (tick 1382) |
| V3 Caja_01 desde la plataforma, Centinela caminando hacia P0 | `Neutralized` **Impact**, impactor 1 (tick 1635) |

## 4. Observaciones de balance (para F2-07)
- Una caja de 10 kg empujada desde el suelo frena más de lo estimado: recorre 3,35 m desde 8 m/s (deceleración media ~9,5 m/s²). A 2,2 m le quedarían ~4,7 m/s (47 N·s, apenas por encima de 40). La solución 2 pide acercarse; se revisa con la misión completa.
- La solución 2 requiere calcular el momento (el primer intento falló). Es deseable que exija algo de habilidad, pero se confirma con la prueba manual.
- **B-3 (comportamiento del Centinela):** sin evasión de obstáculos, una caja suelta que queda justo delante del Centinela es arrastrada (R2: 3,99 m). Decisión de Claude (D-021): se acepta por ahora, porque con evasión la solución 2 falló en todos los intentos registrados (V2b y V2c, causa probable: el agente se apartaba de la caja) y es una dificultad pendiente de validar en la prueba manual; no lo neutraliza ni rompe la misión (las cajas fuera del volumen se recuperan). Se confirma con la prueba manual; alternativa si molesta: que se detenga ante una caja suelta hasta que esta recorte el NavMesh.

## 5. Prueba manual del usuario
Pendiente (al menos dos soluciones distintas).
