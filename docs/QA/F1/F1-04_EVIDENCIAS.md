# F1-04 — Evidencias de la gravedad alterada

**Criterio del checklist:** el objeto flotante vuelve a su estado normal.
**Código:** Codex (`54b5f15`). **Integración, balance y pruebas en Unity:** Claude (`014a2a1`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`de25762..014a2a1`).
**Reglas de diseño (Claude, por delegación D-021):** efecto por objeto, factor -0,15 (sube suavemente), 5 s, recarga 1,5 s independiente, alcance 10 m, masa máx. 100 kg, refresco sin acumular, restauración exacta; selección directa tecla 1 = Empuje, tecla 2 = Gravedad.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-02)
`Fracture.Tests.EditMode`: **101/101 superadas** (71 anteriores + 30 de `AlteredGravityTests` y `MultipleAbilitiesTests`).

## 2. Prueba en la escena real (modo Play, reloj del conductor, muestreo por frame)
| Caso | Resultado |
|---|---|
| Caja 10 kg, gravedad (ascenso máx. 1,5 m/s) | A los 3 s: `useGravity=False`, amortiguación 0,10, y = 4,26 m. **Al vencer: `useGravity=True`, amortiguación 0,00, de vuelta en el suelo (y = 0,50)**. Altura máxima 7,34 m |
| Ajuste de balance | La altura superaba las paredes (6 m) en un laboratorio sin techo: ascenso máximo bajado a **0,5 m/s** |
| Caja 60 kg, gravedad + empuje (ascenso 0,5 m/s) | Desplazamiento horizontal **3,98 m** (0,10 m solo con empuje); centro máx. 3,45 m (subió 2,45 m, bajo las paredes); estado restaurado al vencer. **D-021 verificada** |

Consola: 0 errores. Los fragmentos de prueba se protegieron contra ejecuciones repetidas (marca en `EditorPrefs`); se confirmó que UnityMCP ejecutó el fragmento dos veces y la segunda ejecución quedó ignorada.

**Error propio de prueba corregido:** en el primer intento se pidió gravedad para dos cajas en el mismo instante; la segunda cayó en la recarga de 1,5 s (comportamiento correcto) y se repitió por separado.

**Cambio de formato:** `ProjectSettings/DynamicsManager.asset` re-serializado por Unity (versión 13 → 24) al cambiar y restaurar el modo de simulación en las pruebas. `m_SimulationMode: 0` (automático en FixedUpdate) y gravedad -9,81 sin cambios.

## 3. Prueba manual del usuario (2026-11-02)
El usuario probó tecla 2 + clic (la caja flota, sube despacio y cae al terminar), la combinación sobre la caja de 60 kg (tecla 2 para flotar y tecla 1 para empujarla: se desliza lejos) y el empuje solo sobre la caja grande (apenas se mueve). Resultado: correcto.

## 4. Pendientes
- **B-2 (balance):** valores de `_SO/Gameplay/AbilityData_Gravedad` (ascenso 0,5 m/s, duración 5 s, recarga 1,5 s) a revisar en F2-03/F2-07.
- **Contención (Codex, riesgo medio):** renovar el efecto cada 1,5 s permite seguir subiendo; el límite es de velocidad, no de altura. Se resuelve en **F1-05** con un volumen de recuperación que cubra todo el espacio jugable, incluido el límite superior.

## 5. Ajuste posterior (D-022, 2026-11-02)
Observación del usuario durante F1-06: «la caja más grande fue levantada como si nada». Los objetos pesados ahora flotan más despacio (escala 25 kg / masa, mínimo 0,25). 196/196 EditMode. Play, caja de 60 kg con gravedad + empuje: sube **1,03 m** (antes 2,45) y se desplaza **3,66 m** (antes 3,98; sin gravedad 0,10); estado restaurado al vencer.
