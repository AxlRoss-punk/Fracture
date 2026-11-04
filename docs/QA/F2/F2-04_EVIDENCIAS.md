# F2-04 — Evidencias de los estabilizadores y el objetivo común

**Criterio del checklist:** ambos pueden activarse sin bloquearse.
**Diseño:** `docs/LevelDesign/F2-04_ESTABILIZADORES.md` y D-024 (posturas independientes en `F2-04_POSTURAS.md`). **Código:** Codex (`8e01b38`; correcciones `09b08b9`, `c96f0c6`, `e608388`, `5ce8fe6`). **Escena, datos, materiales, HUD, integración y pruebas en Unity:** Claude (`2b65052`, `deb0156`, `53cc6ba`, `451bc2d`). **Revisiones:** Claude sobre el código de Codex: 2 medias (el conductor y el HUD exigían misión y rompían `Sandbox_Laboratorio`; se perdía la guarda de objetivos listos) y 1 alta encontrada en Play (en `Awake` se comprobaba `isActiveAndEnabled` de objetos que aún no habían pasado por `OnEnable`: el conductor se desactivaba según el orden de carga). Todas corregidas por Codex. Revisión de Codex sobre lo de Claude (`fc8f4be..9a6b5de`): sin altos; 2 medias (la compuerta abierta seguía bloqueando la navegación; faltaban los casos de obstrucción) y 4 bajas (afirmaciones sin respaldo, orden de la guía, atribuciones y ubicación del alcance en el diseño). Atendidas: `5ce8fe6` + `451bc2d` y §2 bis; las bajas en este documento, el diseño y la guía. Segunda revisión (`9a6b5de..8326998`): sin bloqueantes, 2 bajas de redacción corregidas.

## Qué se construyó
- `Mision_Laboratorio`: **Estabilizador Oeste** sobre `Plataforma_Oeste` (−11,5; 2; −10,5), **Estabilizador Este** en el suelo norte (8; 0; 12) y **salida** en un nicho contra la pared norte, cerrada por una **compuerta** translúcida (roja cerrada, verde abierta) en z = 12,5. Pedestal y panel inclinado, fuera de la capa `Manipulable`, con `NavMeshObstacle`. Rutas del NavMesh medidas en Play en §2 bis (A y E).
- Datos: `_SO/Gameplay/InteractionData_Default` (alcance 2,5 m) y `_SO/Missions/MissionData_Default` (mantener 1 s; objetivos 1 y 2). `RaycastInteractionWorld` en `Sistemas_Offline` (oclusión: todo salvo Ignore Raycast y Jugador). HUD: línea de objetivo (arriba a la izquierda) y aviso «Mantén E — <nombre> — n %» (centro).

## 1. Pruebas automáticas (EditMode, UnityMCP)
**524/524** (405 anteriores + 119 de F2-04: objetivos de misión, progreso al mantener, servicio y mundo de interacción, datos, director, compuerta, presentación, entrada y composición offline con y sin misión). Lista completa en `evidencias/19_F2-04_EditMode_524.txt` (código `8f6748f`, escena `451bc2d`). La ejecución anterior, 519/519 (`evidencias/15`, HEAD `8715644`), es la de las sesiones de §2.
Dos pruebas de entrada de la primera entrega fallaban en Unity (en EditMode, sin `InputTestFixture`, el teclado simulado no llega a las acciones). Codex las sustituyó por lo verificable en EditMode; la lectura real de E mantenida se comprueba en Play (§2).

## 2. Play en `Mision_Laboratorio` (configuración final, HEAD `8715644`)
Arnés de Claude con **entrada real del Input System** (teclado virtual: E y W encoladas, leídas por `PlayerInputReader` y el conductor). Unity no tenía el foco del sistema, así que durante las sesiones se cambió **en memoria** el ajuste `editorInputBehaviorInPlayMode` para que la entrada llegara al juego; se restauró al terminar y no hay cambios en disco. Las dos sesiones, en Play nuevo, con preparación y consola registradas.

| Caso | Oeste→Este (`evidencias/13`) | Este→Oeste (`evidencias/14`) | Resultado |
|---|---|---|---|
| Compuerta cerrada: caminar 1,5 s hacia el nicho desde z = 10,8 | Se detiene en z = 12,00 | z = 12,00 | Correcto |
| Fuera de alcance (≈ 3,1 m a la superficie), E 0,6 s | Progreso 0, sin aviso | Igual | Correcto |
| Caja entre los ojos y el panel, E 0,6 s | Progreso 0, sin aviso | Igual | Correcto |
| Soltar E a 0,5 s | 0,50 → 0 | 0,50 → 0 | Correcto |
| Apartar la mirada 100° con E mantenida | 0,40 → 0, aviso desaparece | Igual | Correcto |
| Alejarse a ≈ 3,1 m con E mantenida | 0,40 → 0 | Igual | Correcto |
| Activar el primero | E en t = 39,28, `Activated` en 40,28 (**1,00 s**) | 39,86 → 40,86 (**1,00 s**) | Correcto |
| Seguir manteniendo 0,5 s | Revisión 119 → 119 | 119 → 119 | Correcto (idempotente) |
| Activar el segundo | 41,68 → 42,68 (**1,00 s**); 2/2, salida abierta, collider de la compuerta desactivado, HUD «Estabilizadores 2/2 — Llega a la salida» | 42,26 → 43,26 (**1,00 s**); igual | Correcto |
| Compuerta abierta: caminar 1,5 s desde z = 10,8 | Entra en el nicho hasta z = 14,60 | z = 14,60 | Correcto |
| Mantener E sobre uno ya activo | Revisión 170 → 170 | No evaluable: el Centinela estaba en el punto de uso y el arnés colocó al jugador superpuesto a él; el aviso vacío indica que no se alcanzó el estabilizador | Correcto en Oeste→Este; la idempotencia también la respaldan los casos «seguir manteniendo» |

Consola: 0 errores y 0 advertencias al inicio y al final de ambas sesiones. Neutralizar al Centinela no fue necesario en ningún caso.

**Observación (Este→Oeste):** el Centinela detectó al jugador, lo persiguió hasta el Estabilizador Este y quedó en el punto de uso al terminar la sesión. Que después se va se midió aparte (§2 bis, B).

**Sesiones anteriores (no cuentan como evidencia final):** con el código previo a las correcciones (`deb0156`) una sesión Oeste→Este dio los mismos resultados salvo la oclusión. Ese fallo era del arnés: la caja se colocó con los ojos del jugador dentro de ella, y un rayo que empieza dentro de un collider no lo detecta. Se comprobó a mano que la consulta devuelve `Blocked` y se corrigió la colocación. Con `09b08b9` el conductor se desactivaba al entrar en Play (hallazgo alto de arriba), corregido en `e608388`.

## 2 bis. Obstrucciones y navegación de la salida (HEAD `451bc2d`; `evidencias/17` y `18`)
Mismo método de entrada que §2 (E y clic izquierdo reales del Input System).
| Caso | Observado | Resultado |
|---|---|---|
| A. Rutas en Play con la compuerta cerrada (carving activo) | Desde el inicio: acceso Oeste, acceso Este y ante la compuerta `PathComplete` (26,7 / 25,8 / 29,5 m); dentro del nicho `PathPartial`, termina en z = 11,9 | Correcto |
| B. Centinela vivo delante del Estabilizador Este | Con el jugador visible en el acceso, llega a 1,99 m en 10,0 s (Chase). Con el jugador fuera de su vista, se aleja a más de 3 m en 7,0 s y vuelve a Patrol; luego el Este se activa desde el acceso habitual | Correcto: no bloquea |
| C. Caja empujada con la habilidad contra el Estabilizador Oeste | La caja se detiene a 0,96 m (horizontal) del centro del estabilizador, en el punto de acceso habitual. Desde el lado oeste se activa (`Activated` en t = 88,36; el instante de pulsar E no quedó registrado). El intento desde el acceso habitual no es válido: el arnés colocó al jugador superpuesto a la caja | Correcto: se activa desde otro lado |
| D. Centinela neutralizado junto al Estabilizador Oeste (neutralización **forzada** por el arnés para colocar el cuerpo; la física está probada en F2-02/F2-03) | El cuerpo queda de pie a 1,5 m del acceso habitual y no se mueve en toda la prueba. Desde el lado este se activa (2,56 m del cuerpo). El intento «detrás del cuerpo» quedó fuera de alcance (~3,85 m) y no demuestra oclusión. Un primer intento, anexado, no es válido (jugador superpuesto al cuerpo) | Correcto: se activa desde otro lado |
| E. Rutas con los dos activos (compuerta abierta) | Dentro del nicho: `PathComplete`, 31,1 m; bloqueador de navegación y collider de la compuerta desactivados | Correcto (el Centinela puede entrar en el nicho) |

Consola: 0 errores y 0 advertencias en ambas sesiones.

**Hallazgo de diseño:** un Centinela neutralizado no acepta empuje ni gravedad, así que el jugador no puede apartar su cuerpo. En la disposición probada (caso D) no bloqueó, porque el Estabilizador Oeste se usa también desde el este; otras posiciones del cuerpo no están validadas. Queda para F2-05/F2-07 (pasillos estrechos, la rampa).

## 3. Regresión de `Sandbox_Laboratorio` (escena sin misión; `evidencias/16`)
- El lector de entrada exige ahora la acción `Interact`; en esta escena no estaba asignada y el jugador no podía actuar (1 error en consola). Claude la asignó (`53cc6ba`).
- Después: conductor y lector activos sin misión (`Interactions` y `Mission` nulos), HUD activo, empuje aceptado y caja desplazada 3,35 m (la misma cifra que la evidencia 08 de D-023), Centinela patrullando, consola 0/0. El clic real no llegó por falta de foco y el empuje se disparó por el servicio, como en F2-03. Por lectura del código, la corrección posterior `e608388` solo afecta a escenas con misión.

## 4. Pendiente
- Prueba manual del usuario (pasos añadidos a la guía única).
- Balance **B-4** (duración de 1 s y alcance de 2,5 m) en F2-07, junto con el Centinela parado delante de un estabilizador.
