# F5-2.b — señales D-036.7 en 1P/2P (caso S del arnés N2)

**2026-11-25, Claude (ejecución) + Codex (arnés CB/CC/CD).** Build `Builds/F5-1fg3` (`70e096c`; los scripts CD de `c4ec771` no cambian el Player). Región `sa`. Evidencia en bruto: `QA_Salida/F5-2b/S-2`, `S-3` y `S-4` (comprobaciones, `events.jsonl` y PNG/JSON por momento y rol). Informe del arnés: `F5-2b_SENALES_INFORME.md`.

## Resultado (S-4: 376 PASA · 20 FALLA · 4 SIN EVIDENCIA · 54 PNG)

| Señal (D-036.7 / D-045.8) | Offline | Host | Cliente | Evidencia |
|---|---|---|---|---|
| Metal manipulable sin carga: «METAL ○» | PASA | PASA | PASA | `base-metal.png` en los tres roles |
| Signo y color (+ naranja, − azul) con «· ∞» (persistente hasta retirar) | PASA | PASA | PASA | `positiva.png`, `negativa.png`; texto/color en JSON |
| Persistencia tras 4,5 s y retirada (vuelve a «METAL ○») | PASA (texto) | PASA (texto) | PASA (texto) | `persiste-*.png`, `retirada.png` |
| Cupo compartido y aviso «Límite de cargas del equipo» | PASA | PASA | PASA | `cupo.png` + HUD en JSON |
| Centinela adherido «+ · INMÓVIL», visible ≈ 4 s y desaparece al vencer | ver nota 2 | PASA (3,94–3,95 s) | PASA (3,94–3,95 s) | `duracion-*.png`, muestras cada 0,05 s |
| Relación activa «· UNIDO», imán fijo «IMÁN FIJO», separación y neutralizado frente a inmóvil | SIN EVIDENCIA | SIN EVIDENCIA | SIN EVIDENCIA | el recorrido se corta antes (nota 4) |
| Silueta del objeto afectable al apuntar | **FALLA (juego)** | **FALLA (juego)** | **FALLA (juego)** | nota 1 |
| Metal decorativo distinguible | no existe en N2 | — | — | límite: la escena no tiene metal decorativo |

## Hallazgos

1. **Sin silueta con el magnetismo seleccionado (decisión de diseño, no se cambia sin el usuario).** `OfflineTargetComposition.cs:49` suprime `LocalTargetSelector` con Magnetism y Wind. En red, `NetAbilities.UpdateTarget` publica NoTarget y `NetHud` limpia `TargetHighlighter`. Con el magnetismo, lo único que marca un objeto afectable es su etiqueta «METAL ○». Postura de Claude: activar el resaltado al apuntar también con el magnetismo, solo sobre piezas magnéticas (presentación local en ambas composiciones, sin cambiar reglas). Alternativa: aceptar las etiquetas como «silueta» y cerrar D-036.7 así. Falta la postura independiente de Codex y la decisión del usuario.
2. **Duración en Offline:** etiqueta visible 4,48 s para una adhesión de 4 s (tolerancia ±0,3 s). Puede ser un retraso de presentación al vencer o un artefacto de muestreo (hueco máximo 0,59 s); hay que revisarlo. En 2P la duración coincide.
3. **Legibilidad con piezas unidas:** al atraerse y unirse M1(+) y M2(−) cerca de la cámara, ninguna de las dos etiquetas se ve en las capturas de los tres roles (`persiste-positiva.png`, `negativa.png`). En Offline el cartel de misión, además, tapa la franja superior. Hay que revisarlo a mano en el guion de N2.
4. **Arnés (defectos propios, sin evidencia de defectos del juego):** tiempos de espera de ruta (Offline waypoint 1, Host tick 5499, Cliente id 29 sin resolución). Además, «antes-impacto-etiqueta-S2» espera texto en un Centinela sin carga, cuando lo correcto es que no tenga etiqueta. Quedan UNIDO, IMÁN FIJO, separado y neutralizado: hace falta otra iteración del arnés (Codex) o la prueba manual.
5. Huecos de muestreo de 0,53–0,59 s en los procesos de 2P (dos ventanas visibles en un PC). No se pueden atribuir con los registros.

**Estado:** F5-2.b sigue **En pruebas**. Quedan acreditados METAL, signo/color, ∞, persistencia/retirada, cupo e INMÓVIL con su duración en 2P. Pendientes: la decisión sobre la silueta, UNIDO/IMÁN FIJO/neutralizado y la legibilidad con las piezas unidas.
