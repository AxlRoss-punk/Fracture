# F5-05 / N3 «Acceso al Núcleo» — posturas independientes (pendientes de decisión del usuario)

Fecha: 2026-11-22. Propuesta completa de Claude: [F5-N3_DISENO.md](F5-N3_DISENO.md). Encargos para Codex: [F5-N3_ENCARGO_CODEX.md](F5-N3_ENCARGO_CODEX.md).
Estado: **postura de Claude escrita; la de Codex, pendiente.** Codex no tiene cuota hasta el 25-nov a las 20:48. Escribe su postura en el encargo A sin leer este documento ni la propuesta (D-015, modo 4), y después la compara en el encargo B. **Nada de esta tabla está aprobado** ni se implementa antes de la decisión del usuario.

## Comparación de reglas

| Ref. | Pregunta (encargo A) | Claude | Codex | Síntesis |
|---|---|---|---|---|
| N3-R1 | Q1: cómo exigir viento en el encuentro combinado | Se reutiliza el receptor magnético de N2 con un criterio nuevo por escena: solo captura una pieza con la carga opuesta **y una corriente de viento vigente** en ella, que se consulta antes de que la captura la cancele. N2-R1 queda apagada en N3. Dos vías (25 kg por el suelo; 60 kg desde la repisa con gravedad), viables en 1P de forma secuencial. Coste ≈ 0,5 jornadas | _Pendiente (Q1)_ | _Pendiente_ |
| N3-R2 | Q2: compuerta tras abrirla | G queda **enclavada** al abrirse: retirar la carga, cambiar el signo, Backspace o soltar la pieza no la cierran; solo el R completo. Evita encierros y permite CP2. Coste ≈ 0,25 jornadas | _Pendiente (Q2)_ | _Pendiente_ |
| N3-CP1 | Q2: checkpoint dentro de la zona de NEXUS | CP2 en la antecámara de Z3, que se activa al cruzar G (depende de N3-R2) | _Pendiente (Q2)_ | _Pendiente_ |
| N3-M1 | Q3: recuperar piezas de viento atascadas | Todas las piezas de N3 llevan viento y magnetismo; Backspace (con magnetismo seleccionado) las devuelve todas a su origen y cancela sus corrientes, sin borrar hitos ni cerrar G | _Pendiente (Q3)_ | _Pendiente_ |
| N3-N1 | Q4 y Q6: fase 1 y barreras | Sellar **dos rejillas** con piezas de ≥ 25 kg (≤ 0,5 m/s durante 1 s). Cada abertura tiene una **persiana** (5 s abierta, 3 s cerrada, aviso de 1,5 s) que nunca se cierra sobre nada. También se puede elevar la pieza por encima del muro. Escudo del núcleo hasta el fin de F1. Sub-hitos permanentes (A7) | _Pendiente (Q4/Q6)_ | _Pendiente_ |
| N3-N2 | Q5: fase 2 | **Dos impactos** de piezas de ≥ 25 kg a ≥ 3 m/s en la banda alta del núcleo (2,3–4 m), con 3 s de aturdimiento tras cada uno. Se llega con gravedad + viento o empuje, o desde la pasarela a y=2. Ninguna habilidad acepta el núcleo como objetivo: sin daño directo | _Pendiente (Q5)_ | _Pendiente_ |
| N3-N3 | Q6: acción hostil de F2 | **Pulso de anulación** cada 12 s con aviso de 2 s: termina la gravedad alterada de las piezas de Z3; no toca jugadores, cargas, corrientes ni sub-hitos. Recortable como mecanismo nuevo | _Pendiente (Q6)_ | _Pendiente_ |
| N3-O1 | Q7: forma de los objetivos | **Dos hitos de misión** (F1 y F2) con fuente ambiental, sin estabilizadores con E; los contadores de rejillas e impactos son estado de NEXUS. Cabe en la colección de A8 o en las dos ranuras (c); Codex elige la implementación por coste | _Pendiente (Q7)_ | _Pendiente_ |
| N3-V1 | Q8: victoria | Se **mantiene la salida** de evacuación, que abre F2; gana el primer jugador activo que entra (D-017). Después, aviso de 5 s, R durante el aviso, final de campaña y menú (A1/A2/A9) sin cambios | _Pendiente (Q8)_ | _Pendiente_ |
| N3-E1 | Q9: Centinelas | Dos: S1 en Z2 y S2 en Z3, con las reglas del MVP; no es obligatorio neutralizarlos | _Pendiente (Q9)_ | _Pendiente_ |
| N3-E2 | Q9: adhesión D-045 en N3 | Se activa en N3 con los mismos datos (4 s, inmunidad de 2 s), para que el magnetismo se comporte igual que en N2 | _Pendiente (Q9)_ | _Pendiente_ |
| N3-E3 | Q9: Guardián, Anulador y Recolector (control del 27-nov) | Fuera de la base de N3. Si falla el control, se propone recortarlos de la entrega (al backlog P2) tras los recortes previos de D-039 p. 9. Si pasa, solo el Anulador en Z2 (nunca en NEXUS) y el Recolector como variante de datos | _Pendiente (Q9)_ | _Pendiente_ |
| N3-MIN | Q10: N3 mínimo | C3 solo por la vía A; F1 con una rejilla con persiana; F2 con un impacto y sin pulso; solo Centinelas; salida. Conserva las dos fases y el desenlace | _Pendiente (Q10)_ | _Pendiente_ |
| — | Q11: calendario | Codex ≈ 4,5–7 jornadas (N3-R1/R2, P-020 en N3, NEXUS Offline y Fusion, arnés QA) y Claude ≈ 4–5 (escena, banco, pruebas y builds). **Riesgo alto** para el periodo 28-nov–3-dic: aprobar el 25/26-nov, adelantar la geometría base y tener N3-MIN preparado | _Pendiente (Q11)_ | _Pendiente_ |

## Ya aprobado y solo aplicado (no se vota)

V-R1..V-R5 y sus valores (8 m/s² por corriente, ≤ 16 m/s² en total, 3 s, recarga de 4 s, ≤ 6 m/s, ≤ 80 kg, 10 m, tecla 5, 1 por jugador y 2 por equipo; D-044); A1–A9 (D-044); dos composiciones con lógica compartida (D-041); alcance y orden de recorte (D-039, p. 3, 5 y 9); adhesión en N2 (D-045); D-014, D-016, D-017, D-018, D-026, D-028 y D-029.

## Decisión del usuario

_Pendiente._ Se presenta cuando esté la columna de Codex. Después: entrada en `DECISIONES.md` y asignación de F5-3.a–d.
