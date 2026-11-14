# Lote propuesto 14–20 nov (F5, N1 + prototipo del magnetismo) — pendiente de aprobación del usuario (D-027)

Rama de Claude `claude/F5-N1`; Codex en `codex/F5-<ID>-...`. Diseño base: `F5-N1_DISENO.md` (Codex, revisado por Claude). Integración a `main` por unidad revisada por Codex y probada en Unity (D-019/D-027).

| # | ID | Tarea | Quién (esfuerzo) | Depende | Aceptación verificable |
|---|---|---|---|---|---|
| 1 | DOC-D039 | GDD v1.1 (`.docx` nuevo, v1.0 intacto), `CAMPANA_F5.md` a 3 niveles, checklist F5 (`.md`+`.docx`, IDs conservados, tarea propia del magnetismo), `AGENTS.md` y `CLAUDE.md` con el alcance del 10-dic | Codex redacta (high); Claude revisa y genera los `.docx` | — | Solo transcriben D-035/D-036/D-039/D-041 aprobadas; revisión de Codex/Claude cruzada; sin reglas nuevas |
| 2 | F5-1.a | Escena derivada `Campana/N1_Experimento.unity`, 3 zonas en primitivas, NavMesh propio | Claude (alto) | diseño | GUID propio; `git diff` de `Mision_Laboratorio` y su NavMesh vacío; consola limpia |
| 3 | F5-1.b | 5 cajas y empuje/gravedad con datos del MVP en ambas composiciones | Claude | 2 | Ruta 1P solo con empuje; catálogo idéntico Offline/Fusion |
| 4 | F5-1.c | Estabilizadores A/B, 2 checkpoints con 3 poses, recuperación, salida con cierre provisional; menú apunta a N1 | Claude | 3 | E 1 s, salida solo con A+B (D-017), rodeos sin bloqueo (T4/T6) |
| 5 | F5-1.d | Centinela(s), patrulla, zona segura y encuentro de impacto | Claude; Codex si se aprueba P-024 (high) | 4 | T1/T2/T3 viables en 1P; neutralización persistente en 2P |
| 6 | QA-ARN | Extraer y adaptar piezas del arnés D-041 (instrumentación, CSV, comparador Offline↔Host↔Cliente, guion de recorrido N1) | Codex (high); Claude prueba en Unity | — | EditMode verde; desactivado fuera de QA; sin código de `GameMode.Single` |
| 7 | F5-1.e/f | Recorridos automáticos 1P y 2P (T1–T10) | Claude ejecuta; Codex revisa | 5, 6 | Evidencia en `docs/QA/F5/N1/`; SIN EVIDENCIA ≠ PASA |
| 8 | F5-1.g | Regresión del laboratorio (T11), carga b/c en ejecutable (T12), build de N1 | Claude; Codex revisa | 7 | EditMode completo, 0 errores, FPS informados (sin umbral nuevo) |
| 9 | F5-MAG | Prototipo del magnetismo (D-036 p. 4–6): lógica pura compartida + adaptadores Offline/Fusion, cajas, anclaje fijo, un mecanismo, 2 cargas por signo compartidas, ambos signos por jugador | Codex (high); Claude prueba en `Sandbox_Laboratorio` | — | EditMode propio; prueba en Sandbox 1P y host/cliente; no entra en N1 |
| 10 | F5-1.h | Prueba manual del usuario sin guía: N1 en 1P y en dos laptops | Usuario | 8 | Acta corta; orientación, duración y bloqueos |

Control del 20-nov (D-039 p. 8): filas 2–8 y 9 en prueba; la 10 al cierre del nivel. Fuera del lote: transición N1→N2 y progreso (P-023, 21–27 nov), objetivos genéricos (P-020, con el diseño de N2).
Decisiones que necesitan al usuario antes de construir: P-024 (uno o dos Centinelas en N1).
