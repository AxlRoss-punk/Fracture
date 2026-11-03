# F1-03 — Evidencias del empuje cinético

**Criterio del checklist:** empuja cajas físicas; no atraviesa paredes.
**Código:** Codex (`9e002ea`). **Base, integración y pruebas en Unity:** Claude (`2b97531`, `36ac353`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`822ea0a..36ac353`).

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-02)
`Fracture.Tests.EditMode`: **71/71 superadas** (39 anteriores + 32 de `AbilityServiceTests` y `KineticPushTests`): recarga (rechazo antes de vencer, aceptación después, el rechazo no consume recarga), `CommandId` duplicado o anterior sin segundo impulso, pared que ocluye al aplicar, fuera de alcance, sin capacidad, masa excesiva, Δv = impulso/masa y límite de velocidad.

## 2. Prueba en la escena real (modo Play, `AbilityService.Simulate` con la pose del pivote)
| Caso | Resultado |
|---|---|
| Caja 10 kg | Aceptado, 8,00 m/s (esperado 80/10) |
| Caja 25 kg | Aceptado, 3,20 m/s (esperado 80/25) |
| Caja 60 kg | Aceptado, 1,33 m/s (esperado 80/60) |
| Repetir a +0,2 s / +0,7 s | En recarga / aceptado |
| Secuencia repetida / anterior | Rechazadas como duplicada u obsoleta |
| Dos empujes seguidos (8 + 8 m/s) | Velocidad limitada a 12,00 m/s |
| Caja a 12 m/s contra la pared este (cara en x = 15) | Se detiene con el borde en x = 14,73, sobre el suelo: **no atraviesa** |

Consola: 0 errores. El prefab `Caja_Manipulable` usa detección de colisión continua (`ContinuousDynamic`).

**Incidencias de la prueba (no del código):**
- Desactivar el conductor para controlar la prueba marcó al jugador como inactivo y cambió la generación: los rechazos «duplicada u obsoleta» resultantes eran correctos.
- Un primer intento de la prueba de pared colocó la caja dentro de `Plataforma_Este`; se descartó y se repitió en una zona libre comprobada con `OverlapBox`.
- En dos ocasiones los resultados indican que el fragmento de prueba se ejecutó más de una vez. Codex confirmó que ningún camino del código produce esos resultados.

## 3. Prueba manual del usuario (2026-11-02)
«Funcionó bastante bien». Observación: **la caja grande (60 kg) no se movía**. Medición: cada empuje la desplaza ~0,10 m (1,33 m/s frenados por la fricción por defecto 0,6 en ~0,2 s; el apuntado ligeramente descendente la presiona contra el suelo). No es un defecto: es balance.

## 4. Pendiente de balance (B-1)
Revisar en F2-03 y confirmar en F2-07, con el encuentro ya diseñado: valores de `_SO/Gameplay/AbilityData_Empuje` (alcance 10 m, recarga 0,6 s, impulso 80 N·s, velocidad máx. 12 m/s, masa máx. 80 kg), masas de las cajas y si el empuje conserva la componente vertical (Claude y Codex recomiendan conservarla). Para la caja de 60 kg, la propuesta es tratarla como objeto de combinación (gravedad reducida + empuje, o empuje simultáneo en coop) y verificarlo en F1-04.
