# F2-06 — Evidencias de la escena vertical slice

**Criterio del checklist:** misión completa de principio a fin en solitario.
**Diseño:** `docs/LevelDesign/F2-06_VERTICAL_SLICE.md`, síntesis de dos posturas independientes (`F2-06_POSTURAS.md`). **Código:** Codex (`a6fa1d2`: aviso inicial, línea de controles y balizas con rótulo de estado). **Escena, materiales, conexiones y pruebas en Unity:** Claude (`06f0a5f`, `7ab63ce`, `3693e17`). **Revisiones:** Claude sobre el código de Codex: sin hallazgos de producción; 2 pruebas comparaban colores con igualdad exacta y fallaban por redondeo del `MaterialPropertyBlock` (se pasaron a tolerancia, `7ab63ce`). Revisión de Codex sobre lo de Claude: pendiente.

## Qué se añadió a `Mision_Laboratorio`
- **Aviso inicial** (10 s de simulación, con fondo): objetivo, orden libre y cómo afrontar al Centinela. Se oculta solo y al ganar.
- **Línea de controles** fija abajo, con la explicación de R; se oculta al ganar.
- **Balizas y rótulos** sobre los dos estabilizadores y la salida: columna translúcida sin colisión ni sombras y texto que mira a la cámara («Estabilizador Oeste — pendiente / activado», «Salida — cerrada / abierta»), naranja/verde y rojo/verde. Ajustados tras verlos en Play: más anchos y legibles desde el inicio, y rótulos reducidos a un tamaño que no tapa la escena.
- El jugador ya empezaba mirando al norte, hacia el muro de cobertura.

## 1. Pruebas automáticas (EditMode, UnityMCP)
**693/693** (658 anteriores + 35 de F2-06).

## 2. Play
- **Arranque** (`3693e17`): aviso, controles, objetivo «Estabilizadores 0/2» y los tres rótulos con su estado; consola 0/0. Capturas revisadas por Claude desde la cámara del jugador.
- **Recorrido completo sin teletransportes** (`evidencias/26`): el arnés camina con W + Shift reales por una ruta del NavMesh, gira la cámara, mantiene E y pulsa R; el Centinela actúa libremente.
  - **Ruta 1 (Este → Oeste → salida): VICTORIA en 33,9 s**, con 2 derribos y reaparición. Cumple el criterio.
  - **Ruta 2 (neutralizar desde la plataforma): no completada.** El arnés no esquiva y se entrega una y otra vez al Centinela. No invalida el criterio, pero revela el hallazgo de abajo.

**Regresión de `Sandbox_Laboratorio`** (sin vistas de orientación asignadas): conductor, lector y HUD activos; consola 0/0.

## 3. Hallazgo para F2-07 (B-6)
Tras atrapar al jugador, el Centinela vuelve a patrullar desde donde lo atrapó. Si eso ocurre junto a la salida, el checkpoint Norte queda a 8 m, dentro de su visión, y al terminar la gracia de 1,5 s vuelve a detectarlo: se encadenan derribos cada ~3,3 s si el jugador no huye. Una persona puede escapar (6,1 m/s frente a 3,8 m/s), pero es un riesgo de frustración. Opciones para F2-07: una gracia más larga, que el Centinela ignore al jugador reaparecido unos segundos o que la reaparición elija el checkpoint o la pose más alejados del Centinela. Cambia una regla visible: se decidirá con ambas posturas y con el usuario.

## 4. Pendiente
- Revisión de Codex de la escena y de este documento.
- **Prueba del usuario sin la guía de soluciones** (sección F de la guía): jugar desde cero y anotar el tiempo hasta entender el objetivo, las dudas, los derribos y el tiempo total.
