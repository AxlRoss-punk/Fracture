# F1-06 — Evidencias del estado visible de habilidades

**Criterio del checklist:** indicación clara de efecto activo y recarga.
**Código:** Codex (`229dc98`). **Base, HUD en el Editor, integración y pruebas:** Claude (`4358087`, `4d81d9f`, `3290808`). **Revisiones:** Claude sobre el código de Codex; Codex sobre la integración (`5e55bd1..3290808`).

## Diseño (Claude, por delegación D-021)
- Retícula en cruz: blanca; celeste cuando el objetivo es válido para la habilidad seleccionada.
- Casillas «1 Empuje» y «2 Gravedad»: la seleccionada resaltada; recarga con barra (`fillAmount`) y segundos restantes.
- Mensaje breve (1,2 s, se desvanece) según el motivo del rechazo: En recarga, Fuera de alcance, Bloqueado, Demasiado pesado, Sin objetivo, No se puede manipular.
- Efecto activo en el mundo: brillo violeta (`_EmissionColor`) en el objeto con gravedad alterada, que baja al acercarse el vencimiento y se apaga al restaurar.
- uGUI + TextMeshPro (recursos esenciales importados en `Assets/TextMesh Pro`); `Fracture.UI` solo referencia Contracts; `OfflineHudComposition` enlaza los eventos.

## 1. Pruebas automáticas (EditMode, UnityMCP, 2026-11-02)
**168/168** al integrar (128 anteriores + 40 de `HudPresentationTests` y `GravityPresentationTests`). Codex además compiló y ejecutó 35 casos puros fuera de Unity antes de entregar.

## 2. Prueba en la escena real (modo Play)
| Momento | Retícula | Casilla de gravedad | Mensaje | Brillo |
|---|---|---|---|---|
| Inicio | Blanca | Lista | — | — |
| Apuntando a una caja | Celeste | Lista | — | — |
| Gravedad aceptada + repetición inmediata | Celeste | Relleno 1,00, «1.5» | «En recarga» | — |
| 1 s después | Blanca (la caja sube fuera de la mira) | Relleno 0,33, «0.5» | — | Violeta (1,2; 0; 2,4) |
| 7 s después | Blanca | Lista | — | Apagado |

- Desvanecimiento del mensaje medido cada 0,2 s: 0,92 → 0,75 → 0,58 → 0,42 → 0,25 → 0,08 → oculto (1,2 s).
- Capturas: retícula en cruz, casillas con recarga, caja brillando y «Demasiado pesado» legible.
- Consola: 0 errores.

**Incidencia de prueba (no del código):** el mensaje pareció desaparecer antes de tiempo; la hipótesis de relojes distintos se descartó midiendo (desfase constante de 6,05 s entre `Time.time` y `Time.unscaledTime`) y la medición directa confirmó el comportamiento correcto.

**Ampliación de Claude:** `ReticleView._parts` para colorear las 3 piezas de la cruz (revisada por Codex: sin hallazgos).

## 3. Prueba manual del usuario (2026-11-02)
El usuario observó que la caja grande «fue levantada como si nada» → **D-022** (los objetos pesados flotan más despacio; ver `F1-04_EVIDENCIAS.md` §5). Tras el ajuste: «sí, está bien» (HUD, recarga, mensajes, brillo y caja grande).

## 4. Pendiente de baja severidad
Los segundos de recarga usan punto decimal («1.5»); en un juego en español convendría coma. Se revisa en F4-03 (pulido de interfaz).
