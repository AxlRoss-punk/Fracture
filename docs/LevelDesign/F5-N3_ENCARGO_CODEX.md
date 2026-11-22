# F5-05 / N3 — Encargo para Codex (listo para lanzar el 25-nov a partir de las 20:48)

Preparado por Claude el 2026-11-22. **No se ha lanzado.** Lo lanza Claude cuando Codex tenga cuota.

Son dos encargos separados, para que Codex tenga una postura independiente (D-015, modo 4). Primero, el A: Codex responde las preguntas de diseño **sin leer** la propuesta de Claude. Después, el B: revisa la propuesta y compara. Según D-043, el B es un encargo nuevo que nombra los archivos, y no una continuación con `CODEX_RESUME`. El A lee las fuentes completas y su sesión superará con holgura los 50 000 tokens, así que retomarla reenviaría todo el historial.

## Condiciones antes de lanzar

1. Hay que lanzarlo **desde este worktree** (`D:\RV\Fracture\.claude\worktrees\zealous-curran-0eeaa9`). Su rama `claude/zealous-curran-0eeaa9` contiene `claude/F5-N1` (con D-045, CHECKLIST_F5 y F5-2d_POSTURAS) y además los documentos de N3. En modo `review`, `tools/codex.sh` lee la carpeta desde la que se ejecuta. Si estos documentos ya se han integrado en `claude/F5-N1`, se puede lanzar desde `D:\RV\Fracture`.
2. Primero va la cola de revisión pendiente (`docs/QA/COLA_REVISION_CODEX.md`), sobre todo `c7f3876`, de riesgo alto, en un encargo propio. Este encargo de N3 **no la sustituye**. Si la cuota no da para todo, el orden es: `c7f3876`, encargo A y encargo B.
3. Las salidas van en `D:\RV\Fracture\QA_Salida\Codex\n3\`. Es la carpeta de la copia principal, la misma de los encargos anteriores, y git la ignora. Después Claude anota los «tokens used» en `docs/QA/D-043/MEDICION.md`.

## Encargo A — postura independiente (sin leer la propuesta de Claude)

Esfuerzo: `high`. Es diseño de nivel con red y arquitectura nueva (NEXUS); si se prefiere más margen en lo de Fusion, `xhigh` (D-043). Modo `review`, solo lectura.

```bash
mkdir -p /d/RV/Fracture/QA_Salida/Codex/n3
CODEX_EFFORT=high tools/codex.sh review "$(cat <<'EOF'
F5-05 / N3 «Acceso al Núcleo» — POSTURA INDEPENDIENTE de diseño (D-015, modo 4). Solo lectura: no modifiques archivos.
Es una tarea de diseño, alcance y reglas: lee las fuentes completas según AGENTS.md («Fuente de verdad»): GDD v1.0 (extrae el texto sin modificar el .docx), docs/GDD_v1.1_CAMBIOS.md, docs/MVP.md, docs/DECISIONES.md (en especial D-035, D-036, D-039, D-041, D-044 con A1–A9 y V-R1..V-R5, y D-045), docs/CHECKLIST_F5.md (F5-05, F5-08, F5-3.a–g), docs/LevelDesign/CAMPANA_F5.md, F5-N2_DISENO.md, F5-02_VIENTO_PROPUESTA.md, P-023_P-020_POSTURAS.md y F5-2d_POSTURAS.md. Puedes inspeccionar el código y el YAML de Campana/N2_CampoMagnetico y Pruebas/Sandbox_Viento.
NO LEAS docs/LevelDesign/F5-N3_DISENO.md ni F5-N3_POSTURAS.md: son la propuesta de Claude y tu postura debe ser independiente.
Contexto: congelación el 3-dic; N3 se construye entre el 28-nov y el 3-dic; control el 27-nov. N3 = viento sobre objetos, un encuentro combinado y NEXUS mínimo con dos fases ambientales, sin daño directo, viable en 1P y 2P, Offline y Fusion (D-039 p. 3, D-041).
Responde a cada pregunta con tu recomendación, la alternativa, el coste estimado (jornadas de Codex y de Claude) y el riesgo. Marca [NUEVA] lo que requiera aprobación del usuario:
Q1. ¿Cómo garantizar que el encuentro combinado EXIJA viento junto con otra habilidad? ¿Con qué mecanismo o criterio, reutilizando qué piezas? ¿Cuántas soluciones?
Q2. ¿Qué pasa con la compuerta o el acceso a la zona de NEXUS una vez abierto, si luego se libera la pieza o se reinicia el magnetismo? ¿Pondrías un checkpoint dentro de la zona de NEXUS?
Q3. ¿Cómo se recuperan las piezas de viento atascadas (no fuera de límites) sin tecla nueva?
Q4. Contenido y criterio de la fase 1 de NEXUS (qué se hace, con qué piezas, con qué umbrales).
Q5. Contenido y criterio de la fase 2 de NEXUS.
Q6. ¿Qué acciones hostiles hace NEXUS (GDD §8.1: altera la gravedad, desplaza objetos, levanta barreras, activa defensas), con qué aviso, y cuáles son recortables?
Q7. Forma de los objetivos de N3 según P-020/A8 (colección de 1–8 hitos frente a 2 ranuras). ¿Cuántos hitos y con qué fuente?
Q8. ¿Debe la fase 2 de NEXUS sustituir a la salida como victoria (cuestión que A8 dejó abierta)?
Q9. Enemigos en N3: ¿cuántos Centinelas? ¿Se extiende la adhesión de D-045 a N3? ¿Cuál es tu postura para el control del 27-nov sobre Guardián, Anulador y Recolector?
Q10. N3 mínimo si falla el control del 27-nov, conservando las dos fases y el desenlace.
Q11. Plan de pruebas mínimo para F5-3.e (1P) y F5-3.f (2P), y orden de implementación con estimación total y riesgo de calendario.
Formato: una sección por pregunta, en español, con referencias archivo:línea a lo que reutilizas. Termina con una tabla Ref | Recomendación | [NUEVA] sí/no.
EOF
)" /d/RV/Fracture/QA_Salida/Codex/n3/A_postura.txt
```

## Encargo B — revisión de la propuesta de Claude (después del A)

Esfuerzo: `high`. Modo `review`, solo lectura. Encargo nuevo (D-043), que nombra los archivos.

```bash
CODEX_EFFORT=high tools/codex.sh review "$(cat <<'EOF'
F5-05 / N3 — REVISIÓN de la propuesta de diseño de Claude. Solo lectura.
Lee: AGENTS.md; tu postura independiente en D:/RV/Fracture/QA_Salida/Codex/n3/A_postura.txt; la propuesta de Claude en docs/LevelDesign/F5-N3_DISENO.md; y la tabla de posturas en docs/LevelDesign/F5-N3_POSTURAS.md. Consulta DECISIONES (D-039, D-041, D-044, D-045), F5-N2_DISENO.md y F5-02_VIENTO_PROPUESTA.md solo si dudas de una regla.
1) Para cada fila N3-* del §9 de la propuesta: ¿de acuerdo, en desacuerdo o con matices? Compárala con tu respuesta del encargo A (cita la pregunta Q correspondiente) y redacta tu texto para la columna «Codex» de F5-N3_POSTURAS.md.
2) Revisión crítica del resto del documento: errores, contradicciones con decisiones aprobadas (V-R1..V-R5, A1–A9, D-041, D-045), riesgos de red y de orden de paso (N3-R1 frente a la cancelación de la corriente al capturar), geometría imposible con las masas y la gravedad actuales (5 s, 0,5 m/s a 25 kg, ≈ 0,21 m/s a 60 kg), bloqueos sin recuperación y lagunas en las pruebas E1–E11 y F1–F9.
3) Estimación propia frente a la del §8 y viabilidad del periodo 28-nov–3-dic; ¿basta N3-MIN?
Formato: hallazgos con archivo:línea, severidad (alta/media/baja), escenario de fallo y sugerencia; después, la columna Codex lista para copiar.
EOF
)" /d/RV/Fracture/QA_Salida/Codex/n3/B_revision.txt
```

## Después de los dos encargos (Claude)

1. Copiar la postura de Codex en la columna «Codex» de `F5-N3_POSTURAS.md`, escribir la síntesis y corregir la propuesta según los hallazgos que se acepten. Si la corrección es grande, Codex revisa solo el diff añadido.
2. Presentar las dos posturas al usuario y esperar su aprobación (no se implementa nada antes).
3. Con la aprobación: entrada en `DECISIONES.md`, asignación de F5-3.a–d a Codex (`codex/F5-3x-...`), actualización de CHECKLIST_F5 y su `.docx`, una fila en PROGRESO y los tokens en D-043/MEDICION.
