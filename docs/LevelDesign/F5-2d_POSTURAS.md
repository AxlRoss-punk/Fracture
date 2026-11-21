# F5-2.d — Posturas independientes (2026-11-21), pendientes de decisión del usuario

## Claude

1. **Alcance.** En este lote, F5-2.d se limita al **Centinela adherido**. Anulador y Recolector (F5-08.c/d) no existen en código, el lote 21–27 aprobado no los nombra y D-039 p. 9 los coloca después de decoración y salas opcionales en el orden de recorte. Propongo decidirlos en el **control del 27-nov**: si N2 está cerrado y el viento listo para N3, se intentan en el lote 28-nov a 3-dic (Anulador primero, luego el Recolector como variante de datos); si no, se recortan según D-039 p. 9. **Requiere decisión del usuario.**
2. **Regla propuesta (nueva; requiere aprobación):**
   - «Adherir» = el disparo de polaridad sobre un Centinela lo carga con ese signo y consume un cupo del signo (2 por signo, compartido por el equipo, D-036 p. 5).
   - Efecto: queda **inmóvil 4 s** (dato en `SentinelData`/`MagnetismSettings`, no en código), sin patrullar ni perseguir, y con la percepción congelada. Al terminar pasa a Search en el sitio y la carga se libera sola (no hace falta retirarla, aunque la retirada explícita adelanta el final).
   - **Nunca neutraliza por sí solo.** Mientras está inmóvil puede neutralizarse por las reglas actuales (impacto de una caja o caída). No es atraído ni levantado por otros imanes; así se evitan rutas para sacarlo del NavMesh.
   - La re-adhesión durante el efecto no lo prolonga. Tras soltarse, 2 s de inmunidad, para evitar el bloqueo permanente con dos jugadores.
   - En red: el host resuelve la carga y el vencimiento por tick y replica el estado (`NetSentinel`) y la polaridad presentada. Las reglas viven en una clase pura compartida por Offline y Fusion (D-041).
   - Legibilidad: signo visible sobre el Centinela y estado Manipulated/Inmóvil en el presentador.
3. **Pruebas.** EditMode puro (duración, cupo, inmunidad, ninguna neutralización por la adhesión, impacto durante la adhesión que neutraliza); QA 1P (Play) y 2P (Host y Cliente operadores) en N2 con un caso automatizado nuevo.
4. **Esfuerzo:** Codex ≈4–6 h de código y pruebas; Claude ≈3–4 h de montaje, builds y QA.

## Codex (sesión 01a1ff59…, esfuerzo high, 53 030 tokens)
**1. Alcance.** Recomiendo limitar F5-2.d de este lote al **Centinela**, sin incorporar ahora Anulador/Recolector como dependencias de N2.
- El [diseño N2](/D:/RV/Fracture/docs/LevelDesign/F5-N2_DISENO.md:170) separa expresamente F5-08 y reconoce que magnetizar Centinelas todavía requiere implementación.
- La ausencia de enemigos nuevos en el lote **no los elimina del compromiso D-039**. Posponer su integración requiere planificación; recortarlos exige aplicar los controles y el orden de recorte aprobados.
- Propongo resolver su continuidad en el control del **27-nov**, con presupuesto explícito: si se retienen, F5-08.c antes de F5-08.d, implementados y probados como máximo el **3-dic**, sin desplazar N3/NEXUS ni sus pruebas.
- No hace falta otra decisión para mantener esos IDs separados. **Sí requiere aprobación del usuario** recortarlos o aplazarlos fuera de la entrega, y concretar las reglas nuevas de adhesión siguientes.
- No daría F5-2.d por completada alegando únicamente que existen S1/S2: debe quedar explícita la aceptación de su comportamiento magnético o su aplazamiento.

**2. Centinela adherido: propuesta concreta.** **[NUEVA]** identifica reglas de diseño que requieren aprobación.
- **[NUEVA] Definición:** carga directa sobre un Centinela habilitado para magnetismo en N2, seguida de contacto físico válido con una pieza de signo opuesto. Quedar bloqueado entre cajas sin carga propia sería una obstrucción ordinaria.
- **[NUEVA] Separación del receptor:** el Centinela no puede ocupar la captura funcional de H ni abrir la compuerta; N2-R1 sigue exigiendo una **pieza** con gravedad alterada. La adhesión al enemigo sería un vínculo distinto.
- **[NUEVA] Duración:** propongo **3 s máximos de adhesión** y **5 s máximos de carga sobre el Centinela desde el disparo**, para acotar también intentos sin contacto. Son valores iniciales de balance, no los 10–15 s alternativos de las cajas.
- Fuente: nuevos campos validados en `SentinelData`, capturados por las reglas compartidas; Claude configura el asset. Ninguna constante de balance en el controlador.
- **[NUEVA] Cupo:** la carga del Centinela consume una plaza de su signo dentro del **2/signo del equipo**; la pieza consume la suya. No sustituye cargas existentes. Repetir el mismo signo no refresca el plazo.
- **[NUEVA] Liberación:** retirada, cambio de signo, vencimiento, separación, empuje/gravedad sobre el enemigo o pérdida del soporte rompen la adhesión y eliminan su carga. La pieza conserva su carga persistente salvo retirada/reset propios.
- **[NUEVA] Estado:** desde la aplicación aceptada entra en `Manipulated`; durante la adhesión no navega ni captura jugadores. Solo un conductor controla su pose; no basta con añadirle `MagnetismBody`.
- Al liberarse continúa bajo física y recupera navegación mediante soporte/asentamiento y `ResumeAt → Search`; no debe recuperar navegación mientras siga retenido.
- `Neutralized` prevalece y cancela carga/vínculo. Impactos ambientales y zonas de caída siguen evaluándose durante la manipulación. **Adhesión, temporizador y recuperación nunca neutralizan por sí solos** —esto ya procede de D-036.
- **[NUEVA] Legibilidad:** signo y silueta afectable; vínculo visible y contador de retención distinto de la carga; aviso de cupo/rechazo. El Centinela liberado debe distinguirse del neutralizado.
- Fusion: cliente solicita; host valida objetivo, cupo, contacto y pose libre, y arbitra una vez por tick. Replicar signo, pareja, adhesión, ticks de vencimiento y pose; entrada tardía recibe el estado vigente. Los proxies solo presentan.
- D-041: mismas reglas, datos y prioridades en Offline/Fusion; distintos adaptadores de reloj y física.
- Recuperación: reset magnético libera vínculos sin resucitar neutralizados ni borrar objetivos. Destrucción/desactivación de una pareja limpia referencias y cupos; retorno al NavMesh exige espacio libre y reintento seguro.

**3. Riesgos y pruebas mínimas.**
- **Alta:** competencia NavMesh/Rigidbody, captura accidental del receptor y reanudación prematura. Hoy [MagnetismBody](/D:/RV/Fracture/Assets/01_Scripts/Physics/MagnetismBody.cs:25) exige cuerpo dinámico o capturado, mientras el Centinela navegante es cinemático.
- **Alta:** retención infinita por contactos repetidos. **[NUEVA]** No rearmar automáticamente con contacto continuo: exigir separación y una nueva carga explícita.
- **EditMode puras:** ambos signos/cupo compartido; comandos simultáneos y duplicados; límites exactos de ambos plazos; no refresco; prioridades neutralización/reset/liberación; pareja ausente; exclusión del receptor; equivalencia de muestras Offline/Fusion.
- **QA 1P:** arma real, adhesión y liberación, impacto débil/fuerte, caída, gravedad/empuje, reset y recuperación obstruida; completar N2 sin exigir neutralizar enemigos.
- **QA 2P:** repetir como host y cliente operadores; última plaza simultánea, retirada ajena, entrada tardía durante adhesión, salida del cliente y salida del host; convergencia de estados/poses y continuación por el restante.
- Regresión del banco, N1 y combinación N2-R1; EditMode no acredita contactos, NavMesh ni dos procesos.

**4. Esfuerzo estimado para esta variante:** **Codex 16–24 h** de código/pruebas/adaptadores; **Claude 8–14 h** de datos, prefabs, presentación, montaje y QA/build. No incluye Anulador/Recolector.
Es una ampliación sustancial: aprobaría sus reglas y presupuesto antes de incorporarla al lote. Sin archivos modificados ni pruebas ejecutadas; postura basada en `19b5e33`.