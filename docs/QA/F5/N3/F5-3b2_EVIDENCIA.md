# F5-3 bloque 2: NEXUS cableado en N3 y regresión con la build F5-3b2 (2026-11-24, Claude)

Código: bloque 2 de Codex `0f0bd5c` (merge `877a0e5`, prueba `ddac2fe`), cableado de N3 `b55602b` y orden de arranque Offline `68d866a`. Revisiones de Codex: I con CAMBIOS (readquisición en OnEnable, medio) e I2 APROBADO (`QA_Salida/F5-3b2/codex_revision_I*.txt`). Build `Builds/F5-3b2/Fracture.exe`; N3 sigue fuera de Build Settings.

| Bloque | Resultado | Carpeta |
|---|---|---|
| EditMode en Unity | 2102/2102 PASA | — |
| Play Offline N3 (Editor) | NEXUS IsReady, `simulationMode` Script en N3 y FixedUpdate al salir; las piezas integran y se asientan; reactivación conjunta Jugador + Control_NEXUS readquiere en el FixedUpdate siguiente; consola sin errores | `QA_Salida/F5-3b2/cableado_N3.txt` |
| N1 T1 continuo (Offline, Host y Cliente) | Igual que el bloque 1: Host↔Cliente sin FALLA; Offline↔red solo la `secuencia_eventos` FALLA ya conocida | `QA_Salida/F5-3b2/N1_T1` |
| N2 `-Case All` + repeticiones F1, F2 y F5 | E1–E7 PASA; E8 sin soporte FALLA (caso artificial conocido); en red ningún FALLA. Hay SIN EVIDENCIA dispersos («falta resultado terminal del runtime») en casos distintos en cada corrida; en los 8 revisados, `events.jsonl` contiene `result=PASA` y `done=true`. 41 de 42 variante-rol tienen PASA del arnés; F5 Host-cupo1/Cliente tiene PASA del runtime en las dos corridas | `QA_Salida/F5-3b2/N2_All`, `N2_F1b`, `N2_F2b`, `N2_F5b` |

Conclusión: el bloque 2 no cambia el comportamiento de N1 ni de N2. Lo que sí sube es la frecuencia con que el arnés N2 no recoge el resultado terminal: es un defecto de lectura del arnés y queda como seguimiento.
