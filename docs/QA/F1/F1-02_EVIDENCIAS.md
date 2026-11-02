# F1-02 — Evidencias de selección y resaltado de objetivos

**Criterio del checklist:** se resaltan y detectan objetivos válidos.
**Código:** Codex (`bc56a31`). **Base, integración y pruebas en Unity:** Claude (`4744462`, `7f32e0c`, `f0e90a6`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`94c59c0..f0e90a6`).

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-02)
`Fracture.Tests.EditMode`: **39/39 superadas** (14 de F1-01 + 25 de `TargetSelectionTests`). Cubren objetivo válido, pared que ocluye aunque esté en otra capa, fuera de alcance, rigidbody sin `ManipulableBody`, triggers ignorados, capacidades, `EntityId` únicos sin reutilización, evento solo al cambiar y resaltado que restaura el `MaterialPropertyBlock` original al deseleccionar, destruir o deshabilitar.

**Defecto de prueba corregido:** 2 casos de resaltado usaban `SendMessage("OnEnable"/"OnDisable")` en EditMode y fallaban con la aserción interna `ShouldRunBehaviour()`. Se sustituyó por invocación directa por reflexión; Codex confirmó que conserva la intención.

## 2. Prueba en la escena real (modo Play, UnityMCP, 2026-11-02)
Orientación fijada a mano desde la cámara del jugador y `LocalTargetSelector.RefreshSelection()`:

| Caso | Resultado |
|---|---|
| Apuntar hacia `Caja_01` desde (0, 0, -12) | Válido sobre `Caja_02`, que se interpone en la línea de tiro (decide el primer collider sólido) |
| Pared sur | `BlockedByGeometry`, sin resaltado |
| Suelo | `BlockedByGeometry` |
| `Caja_Grande` a 13,1 m (alcance 10 m) | `OutOfRange`, sin resaltado |
| Caja detrás de `Muro_Cobertura` | `BlockedByGeometry` |
| La misma caja vista de lado | Válido y **resaltada** (`_BaseColor` celeste) |

Consola: 0 errores y 0 advertencias.

**Defecto de integración corregido:** la referencia `_ability` se guardó vacía porque el asset se cargó antes de abrir la escena en la misma llamada (Unity lo descargó al abrirla). Se reasignó después de abrir la escena y se comprobó en el YAML.

## 3. Prueba manual del usuario (2026-11-02)
El usuario apuntó con el centro de la pantalla: las cajas se resaltan y vuelven a su color, paredes/suelo/plataformas no cambian y las cajas lejanas no se resaltan hasta acercarse. Resultado: correcto.

## 4. Configuración conectada
- Capa `Manipulable` (8) en las 5 cajas; prefab `02_Prefabs/Manipulables/Caja_Manipulable` con `Rigidbody` y `ManipulableBody` (Push + Gravity).
- `Sistemas_Offline`: `RaycastManipulationWorld` (`_solidLayers` = todo salvo Ignore Raycast; `_targetLayers` = Manipulable) y `OfflineTargetComposition`.
- `Jugador`: `LocalTargetSelector` y `TargetHighlighter`. Datos: `_SO/Gameplay/AbilityData_Empuje` (Push, alcance 10 m).

## 5. Pendiente
Sin retícula todavía (se apunta con el centro de la pantalla): la aporta F1-06 / F4-02.
