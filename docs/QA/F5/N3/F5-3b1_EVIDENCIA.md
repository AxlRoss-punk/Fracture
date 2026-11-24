# F5-3 bloque 1: regresión con la build F5-3b1 (2026-11-24, Claude)

Código: merge `6589c83` (bloque 1 de Codex `2d14507`: colección A8, N3-R1, N3-R2) más `dda08d0` (prueba con tipos explícitos y conexión de N3-R1/R2 en la escena N3). Build `Builds/F5-3b1/Fracture.exe`; N3 no está en Build Settings.

| Bloque | Resultado | Carpeta |
|---|---|---|
| EditMode en Unity | 2006/2006 PASA (antes 1 FALLA de prueba por ambigüedad del constructor `MissionSnapshot(default, default, …)`, corregida en `dda08d0`) | — |
| N2 `Run-QaN2 -Case All` | E1–E7 PASA; E8 sin soporte FALLA (el mismo caso artificial ya conocido de F5-2.e/f); F1–F4 PASA en Host y Cliente; F5 SIN EVIDENCIA en 1 de 14 (`Host-impacto`: el arnés leyó el estado antes de que existiera `ready`) | `QA_Salida/F5-3b1/N2_All` |
| N2 F5 repetida | 14/14 PASA en Host y Cliente | `QA_Salida/F5-3b1/N2_F5b` |
| N1 T1 continuo (Offline, Host y Cliente) | Victoria en los tres; Host↔Cliente 22 PASA y 0 FALLA; Offline↔red: `secuencia_eventos` FALLA ya conocida (reloj de origen incompleto, clasificada el 19-nov) | `QA_Salida/F5-3b1/N1_T1` |

Conclusión: el bloque 1 no cambia el comportamiento de N1 ni de N2 respecto a F5-2.g.
