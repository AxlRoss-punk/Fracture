# D-059 (propuesta) — Alerta de los Centinelas junto a los objetivos: postura de Claude

Fecha: 2026-12-05. Origen: feedback C1 del usuario (04-dic), punto A4. Redactada antes de leer la postura de Codex.

## 1. A favor, acotada
A favor de hacerlo antes del 8-dic **solo como regla pura pequeña y por datos**, con todos los valores neutros por defecto (multiplicadores 1, duración 0), de modo que el laboratorio del MVP, los bancos y las escenas de QA no cambien salvo que su `SentinelData` lo active. Si la regresión automática no queda en PASA el 7-dic, se desactiva por datos y no se recorta nada más.

## 2. Diseño mínimo
- **Puntos vigilados:** lista de transforms asignada por escena al Centinela (estabilizadores A/B en N1; el objetivo equivalente de cada zona en N2/N3). No se ata a la clase `Stabilizer`, para poder ampliarlo por datos.
- **Vigilancia (pasiva):** si un jugador está a menos de `_guardRadius` (inicial 5 m) de un punto vigilado **no activado**, el sensor usa para ese jugador alcance × `_guardRangeMultiplier` (1,25) y el retardo de detección × `_guardDetectionMultiplier` (0,5). Se calcula por objetivo, igual que el camuflaje B7, sin tocar `SentinelData`.
- **Alerta (activa):** al activarse un punto vigilado, los Centinelas que lo vigilan pasan a Search **en ese punto** durante `_alertSeconds` (inicial 6 s), con velocidad × `_alertSpeedMultiplier` (1,15) mientras dura. Si ven a alguien, persiguen con las reglas normales.
- **Regla pura compartida** (`SentinelGuardRules`), host como autoridad en Fusion; el proxy solo presenta. El estado `Search` ya existe y se replica; no hace falta un estado nuevo en red, solo el destino y el vencimiento por tick.
- **Presentación:** el ojo cambia a su color de alerta ya existente en Search; sin HUD nuevo.

## 3. Qué no debe hacer
- No afecta al `Centinela_Z1` jefe de N1 ni al Guardián (sin puntos vigilados).
- No anula el camuflaje: el multiplicador de vigilancia se aplica antes y el del camuflaje después; el alcance nunca baja del radio de proximidad.
- No bloquea la ruta ni impide activar A/B en 1P: la alerta llega *después* de activar; la vigilancia solo adelanta la detección.
- No se acumula: varias activaciones renuevan la duración y no suman velocidad.

## 4. Riesgos de QA
Las rutas T1/T12a, el humo y la equivalencia dependen de tiempos del Centinela. Mitigación: valores neutros en los datos que usan esas rutas o expectativas actualizadas con medición; regresión completa antes del 7-dic.

## 5. Archivos y pruebas
`SentinelData.cs` (+5 campos), `SentinelGuardRules.cs` (nuevo, puro), `SentinelSensor.cs`, `SentinelBrain.cs` (`Alert(position, seconds)`), `SentinelController.cs` y `NetSentinel.cs` (cableado y autoridad), escenas N1–N3 (puntos vigilados). EditMode: valores neutros sin efecto; radio límite; activación → Search en el punto con vencimiento; renovación sin acumulación; camuflaje + vigilancia; paridad Offline/Fusion de la regla pura.
