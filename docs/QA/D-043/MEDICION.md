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
