# B-6 — Posturas independientes (D-015): el Centinela vuelve a atrapar al jugador recién reaparecido

Contexto: `docs/QA/F2/F2-06_EVIDENCIAS.md` §3 y caso P-27 de `docs/QA/F2/PLAN_F2-07.md`. La postura de Claude se guardó fuera del repositorio hasta recibir la de Codex.

## Postura de Claude (2026-11-06, escrita antes de leer la de Codex)

**1. ¿Cambiar ya o medir?** Medir primero lo justo (P-27 con el arnés: quieto / huir / volver), pero preparar ya una corrección pequeña, porque el riesgo es estructural: tras un derribo el Centinela queda donde estaba el jugador, y los checkpoints están pensados para quedar a más de 12 m de la *patrulla*, no del lugar del derribo. Un jugador nuevo que reaparece y vuelve hacia su objetivo (lo natural) cae en el mismo bucle que el arnés.

**2. Opción preferida: (b) gracia que también cubre la detección, combinada con (d) suave.**
- Durante la gracia (1,5 s → 3 s), el jugador recién reaparecido es **invisible para el Centinela** (no puede detectarlo ni ser alcanzado). El resto de reglas no cambia.
- Además, al derribar al jugador el Centinela olvida el objetivo y vuelve a patrullar hacia el **punto de patrulla siguiente de su ciclo** (no el más cercano), para que se aleje del lugar del derribo.
- Motivos: es la regla más fácil de explicar en el HUD («Protegido»: ya existe el aviso), no exige reordenar checkpoints ni geometría, y ataca las dos causas (cercanía y detección inmediata). (a) sola no basta porque la gracia actual no impide ver ni perseguir; (c) cambia poco en esta escena (las poses Norte están todas en el mismo lado) y complica el coop.

**3. Coop (F3) y balance**
- En coop la invisibilidad es por jugador y no afecta al compañero; el Centinela puede seguir persiguiendo al otro. Encaja con D-011 y D-016 (reaparición individual).
- Riesgo: abusar de la invisibilidad para cruzar la franja; 3 s es corto y empieza en el checkpoint, lejos de los objetivos. Valores en datos (B-5/B-6).

**4. Validación**
- EditMode: el sensor ignora al objetivo protegido; la gracia vence a los 3 s; olvidar al derribado elige el siguiente punto de patrulla.
- Play con arnés: repetir P-27 (quieto / huir / volver hacia la salida) y medir tiempo entre derribos; aceptar si no hay derribos encadenados en menos de N s y se puede continuar sin R.
- Prueba manual del usuario: confirmar que no se siente injusto ni explotable.

## Postura de Codex (2026-11-06, transcripción literal)

1. **Primero medir con P-27.** La evidencia demuestra repetición al regresar hacia el Centinela; no demuestra un bucle inevitable. Tampoco permite fechar la readquisición respecto a la gracia. Correr más rápido sugiere una salida posible, pero geometría, orientación y tiempo para reaccionar pueden impedirla. Mantendría las reglas hasta observar el escape manual. [Evidencia §3](D:/RV/Fracture/docs/QA/F2/F2-06_EVIDENCIAS.md:24).

2. **Si se confirma una recuperación injusta, prefiero (b).** Excluir temporalmente al recién reaparecido de la detección por **visión y proximidad**, conservando la protección frente al alcance. Mediría N desde que recupera el control; no fijaría su duración definitiva antes de probar. Ofrece una ventana comprensible para orientarse y separarse.
   
   (a) puede permitir que el Centinela lo siga y esté encima cuando venza la gracia. (c) puede ayudar, pero distancia máxima no garantiza cobertura ni una salida transitable; además, elegir otro checkpoint alteraría la regla del último alcanzado. (d) cambia demasiado el encuentro: una retirada obligatoria sin detección permite aprovechar deliberadamente cada derribo.

3. **Coop y balance.** La exclusión debe ser individual, decidida por el host y sincronizada mediante ticks de Fusion: el Centinela puede seguir detectando o persiguiendo al compañero. Se conservan checkpoints individuales, objetivos y neutralizaciones. El riesgo principal es convertir derribarse o usar R en una forma de obtener protección repetida para activar estabilizadores o cruzar la salida. N debe permitir recuperar iniciativa sin regalar el objetivo; esa posibilidad necesita prueba explícita.

4. **Validación.** Ejecutar [P-27](D:/RV/Fracture/docs/QA/F2/PLAN_F2-07.md:80): tres ensayos comparables por conducta —quieto, huir y regresar— con poses, orientación y estado inicial equivalentes. Registrar control recuperado, entrada, foco, distancias, visión, estados, detección, gracia y derribos; separar el intervalo total del tiempo realmente controlable. Después, escape manual y continuación hasta victoria, sin R ni ayuda. Exigir cero derribos durante gracia y una recuperación repetible y comprensible, sin reacción perfecta. Si ningún escape funciona, B-6 bloquea el cierre. Si se aplica (b), repetir y comprobar su vencimiento; en F3, añadir persecución del compañero, reapariciones simultáneas y latencia.

Leí AGENTS.md. No abrí B-6_POSTURAS.md, no modifiqué archivos ni ejecuté Unity. La validación queda pendiente de Claude/usuario.
