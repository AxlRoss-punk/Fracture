# F2-06 — Evidencias de la escena vertical slice

**Criterio del checklist:** misión completa de principio a fin en solitario.
**Diseño:** `docs/LevelDesign/F2-06_VERTICAL_SLICE.md`, síntesis de dos posturas independientes (`F2-06_POSTURAS.md`). **Código:** Codex (`a6fa1d2`: aviso inicial, línea de controles y balizas con rótulo de estado). **Escena, materiales, conexiones y pruebas en Unity:** Claude (`06f0a5f`, `7ab63ce`, `3693e17`). **Revisiones:** Claude sobre el código de Codex: sin hallazgos de producción; 2 pruebas comparaban colores con igualdad exacta y fallaban por redondeo del `MaterialPropertyBlock` (se pasaron a tolerancia, `7ab63ce`). Revisión de Codex sobre lo de Claude (`ad09803..c4eff67`): sin altos ni bloqueantes; 3 medias (el criterio no se puede dar por cumplido con una sola ruta automática; la sección F de la guía no mide a un jugador nuevo si va después de A–E; B-6 sobredeterminaba la causa) y 2 bajas (faltaban el listado de EditMode y las capturas; distinguir la duración de la ruta del reloj de misión). Atendidas en este documento y en la guía.

## Qué se añadió a `Mision_Laboratorio`
- **Aviso inicial** (10 s de simulación, con fondo): objetivo, orden libre y cómo afrontar al Centinela. Se oculta solo y al ganar.
- **Línea de controles** fija abajo, con la explicación de R; se oculta al ganar.
- **Balizas y rótulos** sobre los dos estabilizadores y la salida: columna translúcida sin colisión ni sombras y texto que mira a la cámara («Estabilizador Oeste — pendiente / activado», «Salida — cerrada / abierta»), naranja/verde y rojo/verde. Ajustados tras verlos en Play: más anchos y legibles desde el inicio, y rótulos reducidos a un tamaño que no tapa la escena.
- El jugador ya empezaba mirando al norte, hacia el muro de cobertura.

## 1. Pruebas automáticas (EditMode, UnityMCP)
**693/693** (658 anteriores + 35 de F2-06). Lista completa en `evidencias/27_F2-06_EditMode_693.txt`.

## 2. Play
- **Arranque** (`3693e17`): aviso, controles, objetivo «Estabilizadores 0/2» y los tres rótulos con su estado; consola 0/0. Capturas desde la cámara del jugador: `evidencias/capturas/28a` (rótulos antes de reducirlos) y `28b` (tamaño final, mirando al noroeste).
- **Recorrido completo sin teletransportes** (`evidencias/26`): el arnés camina con W + Shift reales por una ruta del NavMesh, gira la cámara, mantiene E y pulsa R; el Centinela actúa libremente.
  - **Ruta 1 (Este → Oeste → salida): VICTORIA**, con 2 derribos y reaparición. El recorrido duró 33,9 s; el reloj de la pantalla de victoria marcó 01:16 porque cuenta desde que arranca la escena e incluye los 43 s que el arnés esperó el foco. **Recorrido automático aprobado; la validación del criterio sigue pendiente** de la prueba del usuario como jugador nuevo.
  - **Ruta 2 (neutralizar desde la plataforma): no completada.** El arnés no esquiva y se entrega una y otra vez al Centinela. No se validaron con el arnés ni la ruta neutralizando al Centinela ni el orden inverso (Oeste → Este; sí probado en F2-04/F2-05 con teletransportes). El vídeo continuo que proponía Codex queda como opcional en la prueba del usuario.

**Regresión de `Sandbox_Laboratorio`** (sin vistas de orientación asignadas): conductor, lector y HUD activos; consola 0/0.

## 3. Hallazgo para F2-07 (B-6)
Patrón observado: tras atrapar al jugador, el Centinela vuelve a patrullar desde donde lo atrapó. Cerca de la salida, con el checkpoint Norte a 8 m, se encadenaron derribos cada ~3,3 s. **Causa sin demostrar:** la gracia impide el derribo, no la detección, y el arnés volvía cada vez hacia la salida, aún cerrada con 1/2, es decir, hacia el Centinela; no se probó qué ocurre si el jugador se queda quieto o huye. **Hipótesis pendiente de prueba:** una persona podría escapar porque corre más (6,1 m/s frente a 3,8 m/s). Es un riesgo de frustración a medir en la prueba manual y en F2-07. Opciones para F2-07: una gracia más larga, que el Centinela ignore al jugador reaparecido unos segundos o que la reaparición elija el checkpoint o la pose más alejados del Centinela. Cambia una regla visible: se decidirá con ambas posturas y con el usuario.

## 4. Pendiente
- Revisión de Codex de la escena y de este documento.
- **Prueba del usuario sin la guía de soluciones** (sección F de la guía): jugar desde cero y anotar el tiempo hasta entender el objetivo, las dudas, los derribos y el tiempo total.
