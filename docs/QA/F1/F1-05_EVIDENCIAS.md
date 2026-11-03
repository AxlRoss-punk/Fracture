# F1-05 — Evidencias de capas, límites y recuperación

**Criterio del checklist:** no queda misión bloqueada por cajas perdidas.
**Código:** Codex (`27d785b`, corrección `cb099cb`). **Base, integración y pruebas en Unity:** Claude (`7fe3687`, `c597ef8`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`40b8ff4..c597ef8`, 1 hallazgo medio corregido por el propio Codex).

## Reglas (decididas por Claude, D-021)
- Volumen jugable `Marcadores/VolumenJugable`: x, z de -15 a 15; y de -1 a 7 (el foso queda fuera).
- Salir por **arriba**: se cancela la gravedad alterada y el objeto cae ahí mismo (resuelve la contención señalada en F1-04).
- Salir por los **lados o por abajo** (foso): tras 1 s vuelve a su pose original, quieto, sin efectos y con el mismo `EntityId`; si la pose está ocupada, espera.
- Capa **Jugador** (9) excluida de los obstáculos del apuntado: en coop el compañero no tapa el rayo.
- Masas: cajas de 10, 10, 10, 25 y 60 kg en la capa `Manipulable`; `ManipulableData_Caja` (`_SO/Physics`): demora 1 s, techo `CancelGravity`.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-02)
- Primera ejecución: **122/123**. Falló `FloorContactAndNearbyNonOverlappingCollider_DoNotBlockRecovery`: PhysX reporta el apoyo en el suelo como penetración y la caja nunca volvía (riesgo que Claude había señalado en la revisión).
- Corrección de Claude (tolerancia de 2 cm a todo contacto) → 123/123, pero Codex detectó que permitía reaparecer solapado con una caja que invadiera ≤ 2 cm (hallazgo medio).
- Corrección de Codex: el margen de 2 cm solo vale para los contactos de apoyo presentes en la pose original (mismo collider y misma transformación); el resto usa 1 mm. 5 pruebas nuevas (invasión de 1 cm, apoyo sustituido o movido). **128/128**.

## 2. Prueba en la escena real (modo Play, muestreo protegido contra ejecuciones repetidas)
| Caso | Resultado |
|---|---|
| Caja 10 kg soltada sobre el foso | Vuelve a su origen (-4; 0,5; -6), quieta |
| Caja 10 kg fuera del laboratorio (x = 20 y x = -20) | Vuelve a su origen, quieta |
| Caja 60 kg tirada al foso | Vuelve a su origen (5; 1; 1) |
| Caja con gravedad soltada a 7,6 m en (8; -1) | Pierde la gravedad (`useGravity` True) y cae en (8; 0,5; -1); nunca pasa por su origen |

Consola: 0 errores. Error de diseño propio de la primera prueba del techo (soltada sobre su propio origen, resultado ambiguo) corregido repitiéndola en otra posición.

## 3. Prueba manual del usuario (2026-11-02)
El usuario empujó cajas al foso (reaparecen en su lugar original) y renovó la gravedad para elevar una caja por encima de 7 m (deja de flotar y cae dentro del laboratorio). Resultado: correcto.
