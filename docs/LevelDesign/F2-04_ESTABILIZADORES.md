# F2-04 — Estabilizadores y objetivo común (escena `Mision_Laboratorio`)

**Criterio del checklist:** ambos pueden activarse sin bloquearse.
**Diseño:** síntesis de Claude (D-021, D-024) a partir de dos posturas independientes (D-015), transcritas en `F2-04_POSTURAS.md`. Coinciden en el orden libre, el progreso común y persistente, que la salida desbloqueada no es victoria, que neutralizar al Centinela no es obligatorio y en la arquitectura. Difieren en la activación (Claude: mantener; Codex: pulsar) y en la ubicación del primer estabilizador; la decisión de cada punto y su motivo están abajo.

## Reglas (D-024)
| Regla | Decisión | Origen |
|---|---|---|
| Activación | **Mantener E 1 s** apuntando al estabilizador, a ≤ 2,5 m de los ojos a su superficie, con línea de visión (paredes, cajas y el Centinela tapan) | Mantener: Claude. 1 s en vez de 1,5 s: acercamiento a Codex. Alcance de 2,5 m medido a la superficie: ambos |
| Interrupción | Soltar E, salir de alcance, dejar de apuntarlo o quedar inactivo (derribo en F2-05) devuelve a 0 el progreso **de ese jugador** | Claude |
| Persistencia | Activado = activado para toda la misión (D-011); repetir no cambia nada ni emite eventos | Ambos |
| Coop | Cualquier jugador activa cualquiera; dos activaciones en el mismo paso se resuelven en orden en la autoridad y el estado cambia una sola vez (ambos). Si los dos mantienen el mismo, cada uno lleva su progreso y no se suman (Claude; Codex proponía activación instantánea) | Ambos / Claude |
| Objetivo común | «Activa los estabilizadores 0/2 → 1/2 → 2/2», el mismo para los dos jugadores; con 2/2, «Llega a la salida» | Ambos |
| Salida | Con 2/2 se abre la compuerta norte. **Abrirla no es ganar**: la victoria al llegar (D-017) es F2-05, que comprobará la zona cada paso (no solo al entrar), por si alguien ya está dentro | Ambos; la reevaluación por paso, Codex |
| Ajuste | La duración vive en `MissionData` (0 s equivale a pulsar) y el alcance en `InteractionData`. Pendiente de balance **B-4** en F2-07 | Claude |

**Por qué mantener y no pulsar:** activar debe exponer al jugador un instante; con el Centinela patrullando cerca eso da tensión sin convertirlo en combate, y en coop permite que uno cubra al otro. Codex prefería pulsar porque el riesgo ya está en llegar y para evitar la espera accidental de la interacción `Hold` del asset; esa espera se evita igualmente leyendo `Interact` como botón mantenido (sin `Hold`) y contando el tiempo en el paso fijo. Si la prueba manual lo encuentra molesto, basta poner 0 s.

## Ubicación
| Elemento | Posición (X; Y; Z) | Motivo |
|---|---|---|
| Estabilizador Oeste | Sobre `Plataforma_Oeste`, ≈ (−11,5; 2; −10,5) | La rampa empieza en la franja de patrulla junto a P0: hay que entrar en ella para subir. Comparte viaje con la solución 3 de F2-03 sin obligar a usarla. Postura de Claude |
| Estabilizador Este | Suelo norte, ≈ (8; 0; 12) | Obliga a cruzar la franja y rodear el foso. Postura de Codex |
| Salida (compuerta) | Suelo norte, (0; 0; 13,5) | Entre el estabilizador este y el paso oeste del foso; accesible por los dos lados. Postura de Codex |

Así el recorrido mínimo entra dos veces en la zona del Centinela (subir a la plataforma y cruzar al norte), en el orden que elija el jugador. Ninguno está en `Plataforma_Este` (sin acceso probado) ni depende de mover la caja de 60 kg.

**Contra bloqueos:** estabilizadores fijos y no manipulables (fuera de la capa `Manipulable`); pedestal estrecho con el panel inclinado (no sirve de apoyo para apilar); accesibles desde varias caras; a más de 3 m de cualquier punto de patrulla; con `NavMeshObstacle` para que el Centinela los rodee. En Play se prueba: caja empujada contra el panel, Centinela delante (también neutralizado) y la compuerta cerrada sin atrapar a nadie. F1-05 recupera cajas fuera de la zona jugable, pero no un tapón dentro del laboratorio, así que esos casos se comprueban expresamente.

## Arquitectura (síntesis; firmas definitivas al implementar)
- **Contracts:** `ObjectiveId`; `IInteractable` (identidad y `TryInteract` con una interacción validada por la autoridad); tipos de resultado; `ObjectiveStateChanged`; `MissionSnapshot` (estado de los dos objetivos, progreso, salida abierta y revisión). Un puerto de consulta de interactuables, para que Gameplay pruebe alcance y oclusión sin conocer Missions (Codex).
- **Physics:** implementa la consulta geométrica (rayo con máscara de oclusión).
- **Gameplay:** `PlayerInputFrame` gana «interacción mantenida»; el lector usa una copia de `Interact` leída como botón mantenido. `InteractionService` valida jugador activo, generación, alcance y oclusión en cada paso. Los identificadores de comando de habilidades e interacción no deben colisionar (Codex).
- **Missions** (`Fracture.Missions`, referencia solo Contracts): lógica pura de progreso por jugador y de objetivos; componentes `Stabilizer`, coordinador de misión y compuerta de salida; `MissionData`. El progreso pertenece a la sesión, nunca al ScriptableObject.
- **Offline:** el conductor resuelve la interacción en el paso fijo después del motor y antes de avanzar el mundo; `SetPlayerActive(false)` descarta también la interacción en curso.
- **UI mínima:** línea de objetivo y aviso «Mantén E» con progreso al apuntar a un estabilizador. Snapshot inicial y luego eventos, sin consultas por frame. El pulido es de F4-03.
- **Fuera de F2-04:** victoria, `MissionCompleted`, derribo, checkpoint y recuperación (F2-05); réplica desde el host (F3).

## Verificación
- EditMode: los dos órdenes; dos jugadores en el mismo paso; duplicados e idempotencia; reinicio al interrumpir; ID desconocido o repetido; alcance límite; oclusión; jugador inactivo y generación anterior; eventos solo ante cambios; snapshot inicial; datos inválidos rechazados; el ScriptableObject no cambia.
- Play: activar en los dos órdenes; interrumpir soltando, alejándose y apuntando a otro lado; con el Centinela patrullando y sin neutralizarlo; caja contra el panel; Centinela delante; compuerta abierta solo con 2/2; consola sin errores.
- Usuario: prueba manual de los dos estabilizadores y la salida.
