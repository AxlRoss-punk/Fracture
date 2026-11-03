# F2-02 — Evidencias de la neutralización ambiental del Centinela

**Criterio del checklist:** no requiere disparo directo; eventos reproducibles.
**Diseño:** Claude (D-021). **Código:** Codex (`e4aab32`); corrección de Claude sobre el impacto (`fdf65eb`, rehecha tras la revisión de Codex). **Escena e integración:** Claude (`11e7a3b`, `9012b12`). **Revisiones:** Claude sobre el código de Codex (aceptada la objeción 2 de Codex); Codex sobre lo de Claude (`fdf65eb`, `454fd29..9012b12`, evidencias hasta `6c2542d`): **1 alta** (la primera corrección restaba valores absolutos y rechazaba un alcance por detrás de 60 N·s como 20 N·s), 1 media y 2 bajas sobre esta evidencia; conexiones de escena sin hallazgos. Todo corregido (ver §2 bis).
**Base:** rama de F2-01 (`454fd29`), a la espera de la prueba manual de F2-01 (opción A aprobada por el usuario).

## Reglas (Claude, D-021; CONTRATOS §4.4, D-012, D-018)
- Empuje y gravedad se aplican al Centinela. Al **aceptarse** (capacidad y masa validadas antes), el Centinela cede la pose: agente apagado y `Rigidbody` dinámico erguido **antes** de aplicar el impulso o el efecto (`IManipulationHost`). Un rechazo no lo toca.
- Manipularlo **no** lo neutraliza. Al asentarse (sin gravedad alterada, < 0,3 m/s durante 0,5 s, con apoyo) vuelve al NavMesh, busca 3 s en el sitio y retoma la patrulla. Sin punto NavMesh durante 10 s, vuelve a su pose inicial (nunca se neutraliza por esto).
- Solo dos evidencias neutralizan, confirmadas en el paso de autoridad:
  - **Caída:** su centro de masa entra en `Zona_Caida` (foso).
  - **Impacto:** lo golpea un cuerpo manipulable no cinemático de ≥ 5 kg con ≥ 1 m/s y ≥ 40 N·s, contando **solo la velocidad que aporta el que golpea** (el Centinela empujado contra una caja quieta no se neutraliza).
- Neutralizado es terminal hasta reiniciar la misión (D-018): visor apagado, cuerpo libre (puede volcar), sin navegación ni sensor; `SentinelNeutralized` (causa, tick, impactor) una sola vez.
- Visor: Manipulated blanco; Neutralized apagado; se reaplica en `LateUpdate` para que el resaltado al apuntar no lo pise.

## Escena
- Capa `Centinela` añadida a las capas objetivo del mundo de manipulación (se puede apuntar).
- `Centinela.prefab`: `ManipulableBody` (empuje + gravedad, **sin** `ManipulableData`: sin la recuperación genérica de las cajas, que lo devolvería a su sitio desde el foso) y `GravityGlowPresenter` sobre el cuerpo (no sobre el visor).
- `_neutralizationZones` = `Zona_Caida`; el Centinela figura en `_initialBodies` de la composición.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-03)
**376/376** al integrar el código de Codex; **383/383** con la corrección final (307 anteriores + 69 nuevas: `ManipulationHostTests`, `SentinelImpactRulesTests`, ampliaciones de `SentinelBrainTests` y `SentinelDataTests`). Lista completa en `evidencias/05_F2-02_EditMode_376.txt`.

## 2. Prueba en la escena real (modo Play)
| Caso | Observado | Resultado | Evidencia |
|---|---|---|---|
| A. Empuje al Centinela en patrulla | Aceptado; dinámico y agente apagado en el mismo paso; se desplaza 0,16 m; Search a los 33 ticks (0,66 s), Patrol 3 s después; vuelve cinemático con agente | Correcto | 03 |
| B. Gravedad al Centinela | Aceptada; sube 1,01 m en 5 s; al vencer cae, se asienta y vuelve a patrullar | Correcto | 03 |
| N2. Flotando y empujado contra `Caja_Grande` quieta | Contacto (separación 0,00) y **no** se neutraliza (posición inicial de la caja no registrada; final (12,06; 1,00; 1,21)) | Correcto | 03 |
| C. Gravedad + empuje hacia el foso | Deriva, cae al foso: `Neutralized` causa **Fall**, un evento (tick 3655) | Correcto | 03 |
| I1b. Caja de 10 kg en el aire a 3 m/s (30 N·s) | Contacto con rebote (−0,20 m/s); **no** se neutraliza | Correcto | 04 |
| I2b. Caja flotando + empuje contra el Centinela en persecución | Caja a 7,74 m/s; `Neutralized` causa **Impact**, impactor Caja_01 (ID 1), un evento; después: cuerpo dinámico, agente apagado, rotación (356; 110; 357) | Correcto | 04 |

Consola: 0 errores y 0 advertencias en ambas sesiones. Intentos no concluyentes conservados en las evidencias (N1 sin contacto demostrado; I1/I2 con la caja apoyada en el suelo).

## 2 bis. Corrección del impacto con signos (tras la revisión de Codex)
- La primera corrección de Claude (`fdf65eb`) restaba valores absolutos: una caja de 10 kg a 6 m/s que alcanza por detrás a un Centinela que se aleja a 2 m/s contaba 2 m/s (20 N·s) en vez de 6 m/s (60 N·s).
- La segunda versión usaba `|cierre|` y Codex demostró que convertía una **separación** en impacto (contacto persistente con el Centinela alejándose a 0,6 m/s de una caja quieta de 60 kg → 1,2 m/s, 72 N·s).
- Versión final: `SentinelImpactRules.ImpactorNormalSpeed` usa el convenio de Unity (`Collision.relativeVelocity` = otro − este, comprobado en el código fuente de `Collision.cs`), orienta la normal del impactor al Centinela, **rechaza cierre ≤ 0** y suma la velocidad previa del Centinela · normal: frontal 8 − 2 = 6; alcance 4 + 2 = 6; Centinela contra caja quieta 1,33 − 1,33 = 0; cinemático = cierre; separación → 0.
- EditMode: casos frontal, alcance por detrás, caja quieta, cinemático, separación de caja quieta y Centinela que se aleja más rápido, cada uno con las dos orientaciones de la normal; movimiento tangencial y entradas inválidas (recuento en §1 tras la ejecución).
- Play (`evidencias/06_F2-02_play_impacto_con_signos.txt`):
  - **I2c:** caja flotando + empuje contra el Centinela que camina → `Neutralized` causa Impact, impactor 1.
  - **N2d:** Centinela flotando y empujado contra `Caja_Grande` quieta → primer solape detectado en el tick 10537 (cápsula inflada 2 cm; Centinela 1,19 m/s, caja 0,02 m/s) y en el paso siguiente (10538) el Centinela baja a 0,62 m/s y la caja sube a 0,40 m/s; **no** se neutraliza y vuelve a patrullar.
  - N2b y N2c quedan como intentos no concluyentes por el instrumento (medida de separación inadecuada en diagonal y con el Centinela flotando).
- **I2d** (fórmula final, Play nuevo): caja flotando + empuje → `Neutralized` causa Impact, impactor 1; confirma en contacto real el convenio de signo.
- **383/383** EditMode con la fórmula final.
- El alcance por detrás no se reprodujo en Play (requiere un Centinela dinámico alejándose); queda cubierto por las pruebas unitarias de la función.

## 3. Hallazgo de balance (B-1, F2-03)
Empujar una caja **apoyada en el suelo** desde la altura de los ojos casi no la mueve: el empuje conserva la componente vertical del apuntado y el rozamiento anula la horizontal (diagnóstico en evidencia 04: 7,32 m/s horizontales → 0,02 m de recorrido). En las condiciones ensayadas (caja apoyada a 2–2,5 m del jugador) el impacto no llegó; sí llegó con la caja flotando (**gravedad + empuje**, sin rozamiento). No se probaron otras distancias, alturas ni direcciones, así que no se afirma que la combinación sea la única vía. Se decide en F2-03, con el encuentro diseñado, si se mantiene así (la combinación como mecánica central) o si el empuje descarta la componente hacia abajo. Coincide con lo anotado en F1-03 §4.

## 4. Prueba manual del usuario
Pendiente (junto con la de F2-01).
