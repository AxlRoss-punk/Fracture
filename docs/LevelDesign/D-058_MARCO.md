# D-058 — Marco aprobado por el usuario (3-dic) para la especificación

Respuestas del usuario (3-dic, chat):
- «quiero realizar e implementar todas las propuestas que sugerí recientemente» (petición y ampliación en [D-058_PETICION_USUARIO.md](D-058_PETICION_USUARIO.md)).
- Arma inicial: **«Sin daño, aturde»**. Las balas no restan vida: aturden o empujan al Centinela y rompen objetos. **Se mantiene el pilar.**
- Fecha: **«Todo antes del 10-dic»**, asumiendo el riesgo de entregar con fallos o sin todas las pruebas.
- Habilidades: **«Jefe + 3 partes»**. El jefe de cada nivel da la física; el arma de esa física se arma con 3 partes, y con 2 partes se puede armar una granada.

Posturas previas: [D-058_POSTURA_CLAUDE.md](D-058_POSTURA_CLAUDE.md) y [D-058_POSTURA_CODEX.md](D-058_POSTURA_CODEX.md) (ronda 2). Las dos recomendaban dejarlo en el backlog; el usuario decide hacerlo todo.

## Estructura propuesta por Claude (la concreta y corrige Codex en la especificación)
1. **Dispositivo base desde el inicio:** disparo aturdidor sin daño. Aturde al Centinela unos segundos (dato), empuja un poco los cuerpos ligeros y rompe objetos frágiles. Nunca neutraliza.
2. **Jefe por nivel, al principio o en el centro del nivel y nunca después de un encuentro que requiera su física:**
   - N1: un Centinela jefe (Tripo); puede ser el `Centinela_Z1` de la sala B, que ya es obligatorio.
   - N2: el Guardián.
   - N3: un jefe antes de C3.
   - NEXUS es el jefe final.
   Cada jefe se neutraliza solo con el entorno y concede la física del nivel en el dispositivo base: Empuje y Gravedad en N1, Magnetismo en N2 y Viento en N3.
3. **Tres partes por nivel → arma especializada de esa física:** potencia, alcance o consumo mejores (datos), y la recompensa de los retos de D-053. Las piezas de D-051/D-053 pasan a ser partes; se añade la tercera.
4. **Granada con 2 partes (uso único):** efecto ambiental en área de la física del nivel, sin daño y sin neutralizar por sí sola. Al usarla, las 2 partes reaparecen en posiciones alternativas predefinidas que elige el host (en Fusion) o la época (en Offline).
5. **Energía limitada:** una barra por jugador para todas las físicas, con consumo por uso (dato). Se recarga con cápsulas dispersas, con objetos frágiles que sueltan cápsula al romperlos y con la neutralización de un Centinela. Una regeneración mínima garantizada hasta un umbral bajo evita bloqueos.
6. **Vida:** barra por jugador. La captura del Centinela y los peligros restan vida; a 0, derribo (mecánica actual). En 1P, o con los dos derribados en 2P, se pierde una vida del equipo y se vuelve a la **última estación de guardado**, con un retroceso mayor que el checkpoint actual. **3 vidas** por campaña (dato). Al agotarlas, **game over** y vuelta al inicio de N1.
7. **Estaciones de guardado:** hay que llegar a ellas y activarlas (E). Guardan nivel, estación, armas, partes y energía, y restauran el nivel a una configuración segura. Persisten entre sesiones.
8. **Más rivales con Tripo, zonas de camuflaje y dificultad creciente:** por datos (`SentinelData`) y volúmenes de camuflaje que reducen la detección de `SentinelSensor`.
9. **Inventario:** las armas especializadas obtenidas y la granada, con cambio de arma en el HUD.

Pendiente visual: el modelado de N3 (D-057) está en pausa y sin integrar en `codex/D057-n3-visual` (4abf07c). Se retoma desde `colocacion_N3.json` cuando D-058 fije la geometría de N3 (jefe antes de C3, estaciones de guardado y zonas de camuflaje).

Restricciones: pilar sin daño directo; dos composiciones con lógica pura compartida (D-041), con el host como autoridad en Fusion; R completo y recuperación sin bloqueos; regresión antes de integrar. La entrega segura de respaldo es D-053 cerrado (build c10 o posterior), que se conserva sin sobrescribir.
