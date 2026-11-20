# D-043 — Tokens de Codex por encargo (experimento reversible)

Fuente: la línea «tokens used» de cada `QA_Salida/Codex/lote2127/log*.txt`. Calidad: hallazgos útiles por encargo y retrabajo posterior.

| Encargo | Tipo | Antes/después de D-043 | Esfuerzo | Tokens | Hallazgos / calidad |
|---|---|---|---|---|---|
| L2 postura V-R4 | postura | antes | por defecto | 71 752 | Postura completa con parámetros y prueba |
| M revisión montaje F5-08.a b2 | revisión pequeña | antes | por defecto | 93 864 | 1 alto real (`_statePrefab` nulo), 1 medio |
| J2 bloque 2 Fusion | código | antes | por defecto | 176 123 | Compila; montaje y pruebas por Claude |
| K2 QA-N1b | código | antes | por defecto | 202 682 | Compila; sin verificar en Unity |
| O postura D-043 | postura | después | medium | 14 548 | 2 hallazgos reales en `codex.sh` (medio y bajo), corregidos |

Nota: los worktrees de Codex usan su copia de `AGENTS.md`; la lectura por tipo de tarea rige en ellos cuando su rama parte de `2dab91f` o posterior (el encargo N, que parte de `b26c5e4`, aún lleva la regla anterior más la indicación del prompt).
Criterio para revertir: si las revisiones con `medium` o con lectura acotada omiten hallazgos que después aparecen en Unity o en otra revisión, o si exigen más retrabajo del que ahorran.

**Esfuerzo por tipo de trabajo (2026-11-20, aprobado por el usuario).** El valor por defecto de Codex en este equipo es `gpt-6.1-sol` con esfuerzo `xhigh`: todos los encargos anteriores a D-043 corrieron así. Se elige por encargo con `CODEX_EFFORT`, sin cambiar la configuración global ni el modelo:
- `medium`: posturas, revisiones pequeñas y registros.
- `high`: código normal, revisiones medianas y scripts de QA.
- `xhigh`: red/Fusion, arquitectura y revisiones grandes o de riesgo.

Si un encargo en `high` rinde peor, ese tipo de trabajo vuelve a `xhigh`.

| N automatización Q2 | código QA | antes (AGENTS anterior) | xhigh | 162 341 | Compila; EditMode 1588/1588 en Unity |
| P revisión de correcciones Q2 (red, 25 líneas) | revisión pequeña de riesgo | después | high | 54 238 | APROBADO, sin hallazgos bloqueantes; riesgo residual anotado |
