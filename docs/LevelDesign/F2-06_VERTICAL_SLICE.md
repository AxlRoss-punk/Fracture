# F2-06 — Escena vertical slice (`Mision_Laboratorio`)

**Criterio del checklist:** misión completa de principio a fin en solitario.
**Diseño:** síntesis de Claude (D-021) de dos posturas independientes (`F2-06_POSTURAS.md`). No cambia reglas del juego: es orientación y presentación.

## Qué se añade
| Elemento | Decisión | Origen |
|---|---|---|
| Aviso inicial | Panel central unos 10 s de simulación: «Misión: activa los 2 estabilizadores (en cualquier orden) y llega a la salida norte. El Centinela te derriba si te alcanza: evítalo o úsalo contra el entorno». Se oculta solo, al ganar y al reiniciar | Claude + Codex (Centinela y orden libre) |
| Controles | Línea compacta fija abajo: «WASD mover · Shift correr · Espacio saltar · 1 Empuje · 2 Gravedad · Clic usar · E mantener: activar · R 1,5 s checkpoint / 4 s reiniciar»; se oculta al ganar | Codex (R explicada), Claude |
| Balizas | Columna de luz fina, alta, semitransparente y sin colisión ni sombras sobre cada estabilizador y sobre la salida. Naranja/verde (estabilizadores), rojo/verde (salida) | Claude |
| Rótulos | Texto en el mundo sobre cada baliza, orientado a la cámara: «Estabilizador Oeste — pendiente / activado», «Salida — cerrada / abierta». El color nunca es la única señal | Codex |
| Orientación inicial | El jugador empieza mirando al norte, hacia el muro de cobertura y el laboratorio | Ambos |
| Final | El existente (F2-05). Al ganar se ocultan las ayudas anteriores | Codex |

**Fuera de F2-06 (F4):** menú, pausa, opciones, audio, efectos, modelos y materiales nuevos, HUD definitivo, build. **Fuera de F2-06 (F2-07):** balance sistemático y matriz de bloqueos.

## Reparto
- **Codex (C#, ensamblado UI):** vista del aviso inicial (temporizada con el reloj de simulación; se oculta al ganar y no consulta servicios por frame), vista de la línea de controles y vista de baliza y rótulo que sigue el estado de un objetivo o de la salida a partir del snapshot de la misión; enlace en `OfflineHudComposition`. Pruebas EditMode.
- **Claude (Unity):** objetos de balizas y rótulos, textos del HUD, material, orientación inicial, conexiones, arnés y evidencias.

## Verificación
1. **Recorrido automático sin teletransportes** (arnés de Claude con W, giro de cámara y E reales, Unity en primer plano): desde el inicio hasta la victoria con el Centinela activo; un recorrido esquivándolo y otro neutralizándolo; también con un derribo intermedio y continuación. Se registran tiempos, derribos y reintentos.
2. **Prueba del usuario sin la guía de soluciones:** jugar desde cero en Play, anotando cuánto tarda en entender el objetivo y el primer destino, dudas, derribos y tiempo total. Referencia (a medir, no requisito): orientarse en ~30 s y ganar en 5–10 min.
3. EditMode completo, consola limpia y regresión de `Sandbox_Laboratorio`.
4. Propuestas de Codex aplazadas: el recorrido en orden inverso con otra resolución del encuentro (el arnés no esquiva; queda para la prueba del usuario y F2-07) y el vídeo continuo (opcional en la prueba del usuario).

## Riesgos
- Señales que impongan un orden o revelen una solución: las balizas marcan destinos, no rutas ni cajas.
- Exceso de texto: el aviso se va solo y los controles quedan en una línea.
- El recorrido automático necesita Unity en primer plano.
