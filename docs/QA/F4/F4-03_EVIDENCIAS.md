# F4-03 — Sonidos y feedback provisionales

**2026-11-12 · Claude (Editor) · estado: Completado** (prueba manual del usuario el 2026-11-12 con el ejecutable `a77641c`: todos los sonidos se oyen)

Antes: (los eventos disparan el sonido correcto; falta **oírlos** con altavoces y el feedback visual adicional).

**Mínimo aprobado (decisión de Claude sobre la propuesta de Codex; mecánica delegada por el usuario, sin cambiar reglas):** un sonido corto por evento, sintetizado por código con `AudioClip.Create`, creado una sola vez, reproducido por un único emisor 2D persistente (volumen 0,45), sin zumbido sostenido ni hover. Sonidos: **Click** (menú), **Invalid** (nombre de sala inválido), **Push**, **Gravity**, **Activate** (estabilizador), **Down**, **Respawn**, **Victory**. Código: `ProvisionalSounds` (UI), `OfflineFeedbackAudio` (misión individual, escucha los eventos del dominio), `NetFeedbackAudio` (sala cooperativa, escucha solo el estado replicado y toma el estado inicial como referencia sin sonar), clics en `MainMenuController`. No se añadieron propiedades `[Networked]`. Los efectos visuales de la propuesta (anillos, pulsos) **no se implementaron**: el brillo de la gravedad, el verde de los estabilizadores y el atenuado del derribado ya existentes siguen siendo la señal visual.

| Prueba | Resultado |
|---|---|
| Los 8 clips se generan sin errores ni avisos | Sí (Editor, Play) |
| Misión individual: estabilizador activado | `PlayedCount` 0 → 1, último cue `Activate` |
| Misión individual: derribo | `PlayedCount` 9 → 10, último cue `Down` |
| Sala cooperativa (host Editor + cliente build): el cliente activa el estabilizador A | `[Sonido] Activate (jugador local 2)`; al entrar no suena nada (`F4-03_cliente_sonido.log`) |
| EditMode | 883/883, consola limpia |

**No verificado:** que se oiga (la verificación fue por eventos y contadores, no por altavoces); empuje, gravedad, reaparición y victoria en red; mezcla con varios sonidos; el audio en un equipo sin salida de sonido (se protege con `Application.isBatchMode` pero no se probó); los efectos visuales nuevos; los avisos 3D de habilidades ajenas y el derribo del compañero (preguntas 2 y 3 de Codex: se dejó solo el panel del HUD); R-02 a R-04.
