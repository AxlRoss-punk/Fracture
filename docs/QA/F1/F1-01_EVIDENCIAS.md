# F1-01 — Evidencias del controlador FPS

**Criterio del checklist:** movimiento estable y cámara sin errores.
**Código:** Codex (`01e8300`). **Integración y pruebas en Unity:** Claude (`00abfe4`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`76a37a5..00abfe4`).

## 1. Pruebas automáticas (EditMode, UnityMCP `run_tests`, 2026-11-02)
`Fracture.Tests.EditMode.PlayerMovementModelTests`: **14/14 superadas**, 0 fallidas, 0,06 s. Cubren velocidad de marcha y carrera sin ventaja diagonal, frenado, dirección por yaw, salto una vez por flanco, sin doble salto, altura de salto con pasos de 0,01 y 0,02 s, gravedad, techo y límites de mirada.

## 2. Prueba del motor en la escena real (modo Play, UnityMCP, 2026-11-02)
Conductor desactivado y pasos de 0,02 s inyectados en `FpsMotor.Simulate` sobre `Sandbox_Laboratorio`:

| Prueba | Esperado | Medido |
|---|---|---|
| Caminar 1 s | ≈4,2 m (4,5 m/s con aceleración 30 m/s²) | 4,21 m |
| Correr 1 s | ≈6,2 m (7 m/s) | 6,10 m |
| Altura de salto | 1,20 m | 1,20 m, aterriza en el suelo |
| Nuevo flanco de salto en el aire | sin subida extra | sin subida extra |
| Subir `Rampa_Oeste` | llegar a 2 m | y = 2,05 m, en el suelo |
| Correr contra `Pared_Sur` (cara en z = -15) | no atravesar | se detiene en z = -14,60 (radio 0,35 + skin 0,05) |

Arranque en Play: motor, lector, cámara y conductor activos; jugador en el suelo; cursor capturado; consola sin errores ni advertencias.

**Defecto encontrado y corregido durante la prueba:** la referencia `_movementData` del motor y del lector se guardó vacía en la escena (`fileID: 0`), lo que desactivaba ambos componentes en Play. Las pruebas EditMode no lo detectaban. Se reasignó y se comprobó en el YAML de la escena.

## 3. Prueba manual del usuario (2026-11-02)
El usuario jugó la escena en el Editor con teclado y mouse (WASD, Shift, Espacio, mirar con el mouse, rampa, Esc): «la experiencia se siente bien». No percibió el movimiento entrecortado de R-1.

## 4. Observaciones abiertas
| ID | Severidad | Estado |
|---|---|---|
| R-1 | Media | Riesgo confirmado en el código (posición a 50 Hz sin interpolación), **no perceptible** en la prueba del usuario. Si aparece en otras frecuencias de pantalla, aplicar la corrección mínima propuesta por Codex: interpolar solo la posición visual del pivote de cámara en la composición offline. |
| R-2 | Media | Pendiente para **F3-04**: antes de conectar Fusion, el motor debe aplicar el yaw simulado al cuerpo y la presentación solo orientar la vista local. |
| R-3 | Baja | Control total en el aire: decisión de balance; si se limita, el parámetro va en `PlayerMovementData`. |
