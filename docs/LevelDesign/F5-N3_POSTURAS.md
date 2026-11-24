# F5-05 / N3 «Acceso al Núcleo» — posturas independientes (decididas por el usuario el 2026-11-24)

Fecha: 2026-11-22 (Claude) y 2026-11-23 (Codex). Propuesta completa de Claude: [F5-N3_DISENO.md](F5-N3_DISENO.md). Encargos para Codex: [F5-N3_ENCARGO_CODEX.md](F5-N3_ENCARGO_CODEX.md).
Estado: **las dos posturas están escritas.** Codex redactó la suya (encargo A, `QA_Salida/Codex/n3/A_postura.txt`, 181 906 tokens, esfuerzo `high`) desde `claude/F5-N1` (`0304a88`), donde no existen los documentos de N3, así que no pudo leer la propuesta de Claude (D-015, modo 4). Después la comparó en el encargo B (`QA_Salida/Codex/n3/B_revision.txt`, 86 007 tokens). Su veredicto es que **no recomienda aprobar la propuesta tal como está**: la base es viable, pero hay que corregir la geometría, concretar la validación física y resolver A8. **Nada de esta tabla está aprobado**, y no se implementa nada antes de la decisión del usuario.

## Comparación de reglas

| Ref. | Pregunta (encargo A) | Claude | Codex | Síntesis |
|---|---|---|---|---|
| N3-R1 | Q1: cómo exigir viento en el encuentro combinado | Se reutiliza el receptor magnético de N2 con un criterio nuevo por escena: solo captura una pieza con la carga opuesta **y una corriente de viento vigente** en ella, que se consulta antes de que la captura la cancele. N2-R1 queda apagada en N3. Dos vías (25 kg por el suelo; 60 kg desde la repisa con gravedad), viables en 1P de forma secuencial. Coste ≈ 0,5 jornadas | **Con matices.** Está de acuerdo con reutilizar la captura y con consultar antes de cancelar. Añade dos condiciones: que la resultante del viento apunte al receptor y que la pieza se acerque (valores iniciales: ≥ 4 m/s² y ≥ 1 m/s), con la misma identidad y generación de la pieza. Así se rechazan las corrientes canceladas o contrarias. La segunda vía sería de 60 kg desde un apoyo lateral alineado, con empuje, magnetismo y viento | Coinciden en el mecanismo. La diferencia es que Codex exige que el viento **contribuya** de verdad. Recomendación conjunta: adoptar su criterio y corregir la geometría de H y de la vía B (hallazgos 1–3 del encargo B) |
| N3-R2 | Q2: compuerta tras abrirla | G queda **enclavada** al abrirse: retirar la carga, cambiar el signo, Backspace o soltar la pieza no la cierran; solo el R completo. Evita encierros y permite CP2. Coste ≈ 0,25 jornadas | **De acuerdo.** Lo registra como el hito «Acceso habilitado», con un único escritor y con origen en la captura válida; `IsOpen` no sirve como prueba | Coinciden |
| N3-CP1 | Q2: checkpoint dentro de la zona de NEXUS | CP2 en la antecámara de Z3, que se activa al cruzar G (depende de N3-R2) | **De acuerdo.** Checkpoint individual en un refugio con suelo estático y tres poses seguras. La entrada tardía aparece en CP0 y no hereda el checkpoint del compañero | Coinciden |
| N3-M1 | Q3: recuperar piezas de viento atascadas | Todas las piezas de N3 llevan viento y magnetismo; Backspace (con magnetismo seleccionado) las devuelve todas a su origen y cancela sus corrientes, sin borrar hitos ni cerrar G | **De acuerdo.** Añade una condición: los orígenes deben quedar dentro de la arena y libres incluso con Centinelas neutralizados (D-025), y P2 queda a 1 m de la patrulla de S2 | Coinciden. Hay que revisar las poses de origen |
| N3-N1 | Q4 y Q6: fase 1 y barreras | Sellar **dos rejillas** con piezas de ≥ 25 kg (≤ 0,5 m/s durante 1 s). Cada abertura tiene una **persiana** (5 s abierta, 3 s cerrada, aviso de 1,5 s) que nunca se cierra sobre nada. También se puede elevar la pieza por encima del muro. Escudo del núcleo hasta el fin de F1. Sub-hitos permanentes (A7) | **Con matices.** Prefiere **un impacto ambiental único** contra el alimentador lateral del escudo (≥ 10 kg, ≥ 2 m/s y ≥ 50 kg·m/s), con un receptor de permanencia como alternativa. No pondría las dos persianas periódicas en la base. La vía por encima del muro de 1,2 m no funciona con 60 kg en 5 s (sube ≈ 1,05 m). El sellado necesita volumen, apoyo y continuidad de la pieza | Difieren. Hay que elegir entre rejillas con persianas y un impacto único. Las dos posturas conservan la fase y su hito |
| N3-N2 | Q5: fase 2 | **Dos impactos** de piezas de ≥ 25 kg a ≥ 3 m/s en la banda alta del núcleo (2,3–4 m), con 3 s de aturdimiento tras cada uno. Se llega con gravedad + viento o empuje, o desde la pasarela a y=2. Ninguna habilidad acepta el núcleo como objetivo: sin daño directo | **Con matices.** Prefiere **una caída** sobre el interruptor principal desde apoyos de 1,5 m (≥ 3 m/s y ≥ 75 kg·m/s), con un impacto horizontal como alternativa mínima. El aturdimiento no sustituye a contar solo los contactos nuevos con su normal y su velocidad previa. Prefiere un impacto válido por fase | Difieren en la forma (impactos en banda alta frente a caída sobre interruptor) y en el número de éxitos (2 frente a 1). Coinciden en que el núcleo no sea afectable |
| N3-N3 | Q6: acción hostil de F2 | **Pulso de anulación** cada 12 s con aviso de 2 s: termina la gravedad alterada de las piezas de Z3; no toca jugadores, cargas, corrientes ni sub-hitos. Recortable como mecanismo nuevo | **En desacuerdo con ponerlo en la base.** Propone una realización mínima, anunciada, de las **cuatro familias** del GDD §8.1: alterar la gravedad de un contrapeso, desplazarlo, levantar una pantalla al cambiar de fase y activar un Centinela. Eliminar una familia requeriría aprobación explícita | Es la discrepancia de fondo: Claude cubre «altera la gravedad» y las barreras (persianas), y Codex pide las cuatro familias. Le toca decidir al usuario |
| N3-O1 | Q7: forma de los objetivos | **Dos hitos de misión** (F1 y F2) con fuente ambiental, sin estabilizadores con E; los contadores de rejillas e impactos son estado de NEXUS. Cabe en la colección de A8 o en las dos ranuras (c); Codex elige la implementación por coste | **En desacuerdo** con dejar libre la elección de dos ranuras: según DECISIONES:47, A8 reserva las dos ranuras para N2 y la colección para N3. Recomienda la colección (1–8) con **tres hitos**: acceso, blindaje y NEXUS detenido | Codex tiene razón sobre A8. Recomendación: la colección; el usuario elige entre dos y tres hitos |
| N3-V1 | Q8: victoria | Se **mantiene la salida** de evacuación, que abre F2; gana el primer jugador activo que entra (D-017). Después, aviso de 5 s, R durante el aviso, final de campaña y menú (A1/A2/A9) sin cambios | **En desacuerdo como preferencia.** La victoria llega al completar F2, aunque los dos jugadores estén derribados; el R completo conserva la prioridad. Acepta la salida como alternativa de menor cambio, siempre que espere a un jugador activo | Difieren. Lo decide el usuario (A8 lo dejó abierto) |
| N3-E1 | Q9: Centinelas | Dos: S1 en Z2 y S2 en Z3, con las reglas del MVP; no es obligatorio neutralizarlos | **De acuerdo.** El de la arena lo activaría NEXUS una sola vez; en la variante mínima, uno solo | Coinciden |
| N3-E2 | Q9: adhesión D-045 en N3 | Se activa en N3 con los mismos datos (4 s, inmunidad de 2 s), para que el magnetismo se comporte igual que en N2 | **De acuerdo**, con aprobación explícita y con la regresión completa en N3 (cupo, inmunidad, liberación, exclusión del receptor y entrada tardía) | Coinciden |
| N3-E3 | Q9: Guardián, Anulador y Recolector (control del 27-nov) | Fuera de la base de N3. Si falla el control, se propone recortarlos de la entrega (al backlog P2) tras los recortes previos de D-039 p. 9. Si pasa, solo el Anulador en Z2 (nunca en NEXUS) y el Recolector como variante de datos | **Con matices.** Coincide con recortar los tres si falla el control, con la aprobación del usuario. Si el control pasa, D-039 no permite retirar al Guardián automáticamente: se presupuestan los tres o se plantea otra decisión de alcance | Coinciden en el caso de que falle. Si pasa, Codex tiene razón con D-039: Claude corrige su postura |
| N3-MIN | Q10: N3 mínimo | C3 solo por la vía A; F1 con una rejilla con persiana; F2 con un impacto y sin pulso; solo Centinelas; salida. Conserva las dos fases y el desenlace | **En desacuerdo** con este mínimo: conserva la colección con tres hitos, la puerta permanente y el checkpoint interior, un Centinela, un éxito por fase, **dos soluciones demostradas** y una ejecución de cada familia hostil. Recortaría los mecanismos (la persiana) antes que las alternativas verificables | Difieren en qué se recorta primero: Claude recorta las vías y Codex los mecanismos |
| — | Q11: calendario | Codex ≈ 4,5–7 jornadas (N3-R1/R2, P-020 en N3, NEXUS Offline y Fusion, arnés QA) y Claude ≈ 4–5 (escena, banco, pruebas y builds). **Riesgo alto** para el periodo 28-nov–3-dic: aprobar el 25/26-nov, adelantar la geometría base y tener N3-MIN preparado | **Riesgo alto.** Su postura: 5–6,5 jornadas por agente. La propuesta de Claude, ya corregida y con la colección, costaría 6,5–9 (Codex) y 5,5–7,5 (Claude). El mínimo corregido, 4–5,5 y 4,5–6. Ninguna variante tiene margen fiable en las seis jornadas | Coinciden en riesgo alto. Hay que aprobar las reglas antes del 28-nov y adelantar la geometría |

## Hallazgos del encargo B sobre la propuesta de Claude (resumen)

Severidad alta:
- Corriente vigente sin contribución real (1).
- La pose de H choca con la bandeja: 0,2 m de penetración con 60 kg (2).
- La vía sobre el muro no funciona con 60 kg (4).
- El aturdimiento no deduplica contactos (7).
- Dos ranuras frente a A8 (9).
- El presupuesto y N3-MIN no sostienen la congelación (17).

Severidad media:
- Margen de la vía B en 5 s (3).
- La pasarela está incompleta (5).
- El sellado no tiene condición espacial (6).
- Falta fijar el orden entre integración, contactos y pulso (8).
- Orígenes junto a la patrulla de S2 (10).
- Falta la época de reinicio en las muestras (11).
- La enseñanza del viento depende de la masa, en contra de V-R4 (12).
- El Guardián con el control aprobado (13).
- F4/F5 de las pruebas (14).
- E11 frente a D-045 (15).
- Faltan los bordes del final (16).

Detalle completo, con archivo:línea, en `QA_Salida/Codex/n3/B_revision.txt`. Claude los acepta todos como correcciones de la propuesta. Solo se aplicarán después de que el usuario decida las filas con discrepancia.

## Decisiones pendientes del usuario

1. **N3-N1/N3-N2:** fase 1 con dos rejillas y persianas, o con un impacto único contra el alimentador. Fase 2 con dos impactos en la banda alta, o con una caída sobre el interruptor.
2. **N3-N3 y familias del GDD §8.1:** el pulso de anulación solo (Claude) o una ejecución mínima de las cuatro familias (Codex).
3. **N3-O1:** la colección de A8 (las dos posturas la aceptan tras el hallazgo 9), con dos hitos (Claude) o tres (Codex).
4. **N3-V1:** victoria por la salida (Claude) o al completar F2 (Codex).
5. **N3-MIN:** qué se recorta primero, las vías alternativas (Claude) o los mecanismos (Codex).
6. Si hay coincidencia, se aprueban tal cual: N3-R1 con el criterio de contribución de Codex, N3-R2, N3-CP1, N3-M1, N3-E1, N3-E2 y N3-E3 con la corrección sobre el Guardián.

## Ya aprobado y solo aplicado (no se vota)

V-R1..V-R5 y sus valores (8 m/s² por corriente, ≤ 16 m/s² en total, 3 s, recarga de 4 s, ≤ 6 m/s, ≤ 80 kg, 10 m, tecla 5, 1 por jugador y 2 por equipo; D-044); A1–A9 (D-044); dos composiciones con lógica compartida (D-041); alcance y orden de recorte (D-039, p. 3, 5 y 9); adhesión en N2 (D-045); D-014, D-016, D-017, D-018, D-026, D-028 y D-029.

## Decisión del usuario

2026-11-24, en el chat: «1. claude 2. codex, q tenga varios tipos de ataque 3. codex 4. claude 5. claude». Es decir: (1) F1 con dos rejillas y persianas y F2 con dos impactos en la banda alta (Claude); (2) las cuatro familias hostiles del GDD §8.1 en lugar del pulso (Codex); (3) la colección de A8 con tres hitos (Codex); (4) victoria por la salida (Claude); (5) N3-MIN recorta primero las vías alternativas (Claude). Las filas en las que había coincidencia entran tal cual (punto 6). La propuesta queda corregida con los 17 hallazgos de B en el §0 de [F5-N3_DISENO.md](F5-N3_DISENO.md). D-046 se registra después de la revisión de Codex.
