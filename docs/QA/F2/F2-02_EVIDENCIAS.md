# F2-02 — Evidencias de la neutralización ambiental del Centinela

**Criterio del checklist:** no requiere disparo directo; eventos reproducibles.
**Diseño:** Claude (D-021). **Código:** Codex (`e4aab32`); corrección de Claude sobre el impacto (`fdf65eb`). **Escena e integración:** Claude (`11e7a3b`, `9012b12`). **Revisiones:** Claude sobre el código de Codex (aceptada la objeción 2 de Codex y corregida); Codex sobre la integración y la corrección de Claude (pendiente).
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
**376/376** (307 anteriores + 69 nuevas: `ManipulationHostTests`, `SentinelImpactRulesTests`, ampliaciones de `SentinelBrainTests` y `SentinelDataTests`). Lista completa en `evidencias/05_F2-02_EditMode_376.txt`.

## 2. Prueba en la escena real (modo Play)
| Caso | Observado | Resultado | Evidencia |
|---|---|---|---|
| A. Empuje al Centinela en patrulla | Aceptado; dinámico y agente apagado en el mismo paso; se desplaza 0,16 m; Search a los 33 ticks (0,66 s), Patrol 3 s después; vuelve cinemático con agente | Correcto | 03 |
| B. Gravedad al Centinela | Aceptada; sube 1,01 m en 5 s; al vencer cae, se asienta y vuelve a patrullar | Correcto | 03 |
| N2. Flotando y empujado contra `Caja_Grande` quieta | Contacto (separación 0,00) y **no** se neutraliza; la caja apenas se mueve | Correcto | 03 |
| C. Gravedad + empuje hacia el foso | Deriva, cae al foso: `Neutralized` causa **Fall**, un evento (tick 3655) | Correcto | 03 |
| I1b. Caja de 10 kg en el aire a 3 m/s (30 N·s) | Contacto con rebote (−0,20 m/s); **no** se neutraliza | Correcto | 04 |
| I2b. Caja flotando + empuje contra el Centinela en persecución | Caja a 7,74 m/s; `Neutralized` causa **Impact**, impactor Caja_01 (ID 1), un evento; queda volcado y libre | Correcto | 04 |

Consola: 0 errores y 0 advertencias en ambas sesiones. Intentos no concluyentes conservados en las evidencias (N1 sin contacto demostrado; I1/I2 con la caja apoyada en el suelo).

## 3. Hallazgo de balance (B-1, F2-03)
Empujar una caja **apoyada en el suelo** desde la altura de los ojos casi no la mueve: el empuje conserva la componente vertical del apuntado y el rozamiento anula la horizontal (diagnóstico en evidencia 04: 7,32 m/s horizontales → 0,02 m de recorrido). Por eso hoy la solución de impacto exige combinar **gravedad + empuje** (la caja flotando no roza). Se decide en F2-03, con el encuentro diseñado, si se mantiene así (la combinación como mecánica central) o si el empuje descarta la componente hacia abajo. Coincide con lo anotado en F1-03 §4.

## 4. Prueba manual del usuario
Pendiente (junto con la de F2-01).
