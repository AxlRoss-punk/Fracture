# F5-2.c — N2-R1: evidencia (2026-11-20)

Regla aprobada en D-044: el receptor de N2 solo inicia la captura si la misma pieza tiene carga opuesta y gravedad alterada vigente.

- Código: Codex `0306a7b` (rama `codex/F5-2c-N2R1`), integrado en `claude/F5-N1` con `62b840b`. `CaptureRequiresAlteredGravity` está apagado por defecto; banco MAG, laboratorio y N1 no cambian.
- Montaje (Claude): `_captureRequiresAlteredGravity: 1` solo en `Magnetismo_N2` de `Campana/N2_CampoMagnetico` (diff de 1 línea).
- EditMode **1757/1757** (antes 1719; +38 de N2-R1) y consola sin errores.
- **Play en Editor, Offline** (sonda por reflexión, mismo caso que el 19-nov):
  1. Carga − en `Caja_04` (25 kg), sin gravedad. Tras 25 s la caja queda a ~0,2 m del anclaje y no se captura (`latched=0`). Sin N2-R1 se capturaba en ≈ 8 s.
  2. Gravedad alterada aplicada con los datos de `AbilityData_Gravedad` (5 s, −0,15) → captura (`latched=4`) y `Compuerta_MAG` abierta (`IsOpen=True`, panel a y = 9).
  3. La gravedad vence (t = 89,7 > 87,06) y la captura sigue: coincide con la regla.
- Pendiente: el mismo caso con Host y Cliente (dos procesos), el recorrido 1P de N2 con el arma real (F5-2.e) y la revisión de Codex del montaje.
- 2026-11-21: precisión al punto 3. Tras capturar, la gravedad se retira al quedar la pieza cinemática; es la regla compartida por los dos adaptadores. 2P PASA 11/11 (`QA_Salida/Viento/z_n2r1_r1`; `docs/QA/F5/VIENTO/W69_EVIDENCIA.md`).
