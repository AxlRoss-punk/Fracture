# D-051 (pedida como D-050) — Petición del usuario (2026-12-02): niveles con más contenido y propósito

Estado: **propuesta en análisis** (posturas independientes de Claude y Codex; decide el usuario). Cambia el alcance y quizá el calendario de D-039/D-049.

## Petición literal (resumida en sus puntos)
1. Los escenarios son muy cortos (el recorrido guionizado de N3 dura unos 2 min; N1 y N2, poco más).
2. No hay power-ups.
3. El juego se siente plano: no hay historia ni propósito y los niveles se parecen, aunque cambien colores y detalles.
4. Quiere un arma que active los poderes: **recolectar piezas para formar el arma**, y que esa arma active la manipulación de físicas.
5. Pregunta por el «código procedural» (está en `BACKLOG_P2.md` B2-02; nunca se comprometió, D-004).
6. Quiere poder **botar (lanzar) las armas para hacer daño**.
7. Los Centinelas se terminan muy rápido: busca algo más entretenido.
8. La interfaz ya mejoró; ahora quiere trabajar **escenarios y niveles**.
9. Analizar el proyecto anterior ShooterVR (bitácora abajo) y rescatar lo útil: sonidos, interfaz, diseño de menús y demás. **Sonidos y música se harán al final con IA** (memoria: el usuario los hace).

## Restricciones vigentes
- GDD v1.0 §1 y §4.3: combate indirecto, **sin daño directo**; la herramienta futurista es el «arma principal» y dispara efectos físicos. §3: el operador «recupera núcleos de estabilidad». §9: «Habilidades incorporadas gradualmente a la campaña». §13.2: fuera de alcance «numerosas armas y habilidades secundarias».
- D-039: entrega el 2026-12-10; **congelación de contenido el 3-dic**; 4–9 dic para defectos, regresión, rendimiento, demostración y paquete.
- D-041: toda mecánica nueva funciona en Offline y Fusion con lógica pura compartida.
- D-046/D-048: reglas de N3 y enemigos (solo el Guardián además del Centinela).

## ShooterVR (proyecto anterior, Unity 6 VR) — sistemas de su bitácora
- Enemigos por composición con `EnemyData` (Normal, Tirador, Kamikaze por enum).
- Encuentros por oleadas (`EncounterController`: Waiting→Running→Completed, oleadas por `waveIndex`, aviso de emboscada, pausa del avance), disparadores de zona y zonas de despawn.
- `LevelManager`: encuentro final, nivel completo solo con salida + encuentros obligatorios; guardado al completar.
- Guardado JSON atómico con historial por nivel (puntuación, enemigos derrotados, tiempo); botón Continuar.
- `ScoreManager` por evento estático de muerte; pantalla de resultado (victoria/derrota) que congela y guarda.
- UI: briefing de nivel con controles, avisos de emboscada parpadeantes, HUD de vida/puntaje, `UIHoloPulse` (pulso holográfico en bordes), `ButtonAudio` (hover/click).
- Audio: `SceneAudio` (música con fade, sonidos de inicio/fin de encuentro, victoria/derrota) y `OneShotAudio` (sonido temporal 2D/3D).
- Ataque cuerpo a cuerpo por velocidad del gesto; recarga por gesto (VR, no aplica a FRACTURE).
