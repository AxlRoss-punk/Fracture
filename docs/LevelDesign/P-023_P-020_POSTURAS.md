# P-023 / P-020 — Posturas de Claude y Codex para decisión del usuario

> **Aprobado por el usuario el 2026-11-20 (D-044):** A1–A9, N2-R1 y V-R1..V-R5 (V-R4 en su versión revisada).

2026-11-19. Propuesta completa de Codex: [P-023_P-020_PROPUESTA_CODEX.md](P-023_P-020_PROPUESTA_CODEX.md) (rama `codex/F5-P023-P020-diseno`). Claude escribió su postura antes de leerla (se guardó fuera del repositorio hasta recibir la de Codex, D-015). **Pendiente de aprobación del usuario.**

## Comparación de reglas (A1–A9 de Codex)

| Regla | Claude (antes de leer a Codex) | Codex | Revisión de Claude |
|---|---|---|---|
| A1 Disparo y control 2P | Victoria → aviso automático de 5 s (dato); en 2P decide el host | Igual, sin votación ni espera al compañero | **Coinciden** |
| A2 R tras la victoria | Se ignora durante el aviso (evita la carrera reinicio/carga) | R reinicia el nivel y cancela el avance; gana en el tick límite; bloqueada desde Loading | **Difieren.** El argumento de Codex es sólido: hoy R tras la victoria ya reinicia y él resuelve la carrera con el arbitraje en un solo tick. Claude acepta la postura de Codex. Se implementa como dato (`RestartDuringCountdown`) por si el usuario prefiere ignorarla |
| A3 Progreso | Cada equipo guarda el nivel al cargarlo | Cada equipo guarda el mayor nivel **iniciado válidamente** (escena enlazada + misión lista); también quien entra tarde | **Coinciden**; la definición de llegada de Codex es más precisa y Claude la adopta |
| A4 Alcance del guardado | PlayerPrefs, solo nivel; Nueva partida / Continuar; manda el host | Igual, clave versionada; Nueva campaña no borra el máximo | **Coinciden** |
| A5 Nivel ausente | Comprobar Build Settings; si falta, se queda la victoria actual | Igual, con mensaje «N2 aún no disponible» y Continuar deshabilitado si falta el guardado | **Coinciden** |
| A6 Entrada tardía y fallos | Rechazar durante la transición; host sigue / cliente al menú | Igual + plazo de preparación de 30 s y token de versión del catálogo | **Coinciden**; el plazo de 30 s y el token son añadidos de Codex que Claude acepta |
| A7 Hitos ambientales (P-020) | — | Permanentes tras la validación del host; R completo los borra | Claude de acuerdo |
| A8 Mínimo de P-020 | Posponer salvo que N2/N3 necesiten más de 2 objetivos | Colección acotada de 1–8 hitos antes de montar N2; alternativa (c): 2 slots con nombre/fuente por ID ahorra ~1 jornada | **Difieren en el momento.** Claude: decidir con el diseño de N2 (en redacción por Codex). Si N2 cabe en 2 hitos, usar (c) y dejar la colección para N3. Codex deja expresamente **sin decidir** si en N3 terminar la fase 2 de NEXUS sustituye a la salida como victoria: se decide con el diseño de N3 |
| A9 Cierre de campaña | Victoria en N3 → fin → menú | Desenlace en N3, sin N4; R repite N3 | **Coinciden** |

## Riesgo de calendario
Codex estima P-023 en 3–4 jornadas y P-020 en 2–3 (4–6 en conjunto, sin N2, viento ni NEXUS). Es un riesgo material para el control del 27-nov. Orden propuesto: transición y fallback primero; P-020 mínimo (o la alternativa c) antes del montaje final de N2; no se recortan pruebas.

## Qué se avanza mientras el usuario decide
El bloque 1 de F5-08.a (lógica pura, guardado, adaptador Offline y menú, sin Fusion) está en curso en `codex/F5-08a-campana-1`. Las reglas en disputa son datos, no código. Nada entra en `main` sin la aprobación de A1–A9.

## N2 «Campo Magnético» y viento (F5-04 / F5-02)
Diseño de Codex: [F5-N2_DISENO.md](F5-N2_DISENO.md) y [F5-02_VIENTO_PROPUESTA.md](F5-02_VIENTO_PROPUESTA.md) (rama `codex/F5-N2-viento-diseno`).

| Regla | Claude (antes de leer a Codex) | Codex | Revisión de Claude |
|---|---|---|---|
| P-020 en N2 | Posponer si N2 cabe en 2 objetivos | N2 con A/B (First/Second) y la combinación exigida por la compuerta; P-020 para N3 | **Coinciden.** Esto resuelve la A8 a favor de posponerla; su propuesta de P-023 (colección antes de N2) queda superada por el diseño de N2 |
| N2-R1 (nueva) | — | El receptor de N2 solo captura una pieza con carga opuesta **y gravedad alterada vigente en esa misma pieza**; sin ella no hay combinación obligatoria (una caja ligera bastaría) | Claude de acuerdo: es la forma mínima de garantizar la regla de D-036 sin un contador de poderes. Es configurable y está apagada en el banco **Evidencia (Claude, Play en el Editor, 19-nov, montaje `12c620e`):** una carga − en M4 (25 kg), **sin gravedad**, lo deja capturado en H+ en ≈ 8 s y la compuerta se abre: sin N2-R1, la combinación no sería obligatoria. |
| N2-E1 | — | Dos Centinelas reutilizados en N2 | De acuerdo (sin enemigos nuevos en la base) |
| V-R1 Forma del viento | Habilidad sobre un objeto (patrón F5-MAG); zonas opcionales | Igual; zonas aplazadas | **Coinciden** |
| V-R2 Teclas | La siguiente tecla libre | 5 + clic izquierdo, sin cancelación manual; solo en N3 y su banco | De acuerdo |
| V-R3 Alcance y objetos | Horizontal, sin jugadores ni Centinelas | 10 m, horizontal fija, opt-in ≤ 80 kg | **Coinciden** |
| V-R4 Balance | ~3 s, 1 corriente por jugador | 120 N, 3 s, recarga 4 s, 1 por jugador y 2 por equipo, ≤ 240 N, ≤ 6 m/s | De acuerdo, como hipótesis inicial en datos |
| V-R5 Fin y ciclo | Se reinicia con R; la entrada tardía ve las corrientes | Captura y retorno cancelan; derribo y R corto no; si un jugador se desconecta, sus corrientes siguen hasta vencer (y ocupan plaza); R completo limpia **corrientes y recargas** | **Coinciden** |

Mientras el usuario decide, el bloque 1 del viento (reglas puras, datos, adaptador Offline y EditMode) avanza en `codex/F5-02-viento-1`, con los valores en datos. Nada entra en `main` sin aprobación.

## V-R4 revisada tras la prueba en Play (2026-11-19, 21:00)
Evidencia (banco `Sandbox_Viento`, `b719cb2`): con 120 N la caja de 10 kg recorre ~15 m en 3 s, y las de 25 y 60 kg no se mueven (rozamiento 0,6 ≈ 147 N).

| Punto | Claude | Codex (`QA_Salida/Codex/lote2127/outL2.txt`) |
|---|---|---|
| Modelo | Aceleración constante en datos (~8 m/s², mayor que 0,6 g ≈ 5,9 m/s²); se mantienen 6 m/s y la suma por pieza | **Coinciden**: 8 m/s² por corriente, 3 s, recarga 4 s, ≤ 6 m/s, 1 por jugador y 2 por equipo, suma limitada a 16 m/s², ≤ 80 kg |
| Alternativa | 300 N fijos (mueve 25 kg, no 60 kg) | La descarta: 60 kg sigue inmóvil |
| Contrato | Cambia `WindRules`: `Force/MaxForce` → `Acceleration/MaxAcceleration` | Igual; migrar datos de forma explícita (no reinterpretar 120/240) y actualizar pruebas |
| Riesgos | — | Desaparece la diferencia de aceleración según la masa; las piezas pesadas impactan más; con menos gravedad el recorrido aumenta |
| Validación | W3 en Play | W3 actualizado (10/25/60 kg comparables) ×3 en Offline, Host y Cliente; además W6, W4 y W5 |

Pendiente de aprobación del usuario. Después: Codex migra `WindRules`/`WindData`/pruebas y Claude migra `Wind_Sandbox.asset` y vuelve a medir.
