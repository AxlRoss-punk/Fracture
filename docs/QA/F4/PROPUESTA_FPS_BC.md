# F4-05 — Propuesta para ventanas FPS b/c en el ejecutable

2026-11-12 · Relevo 2 · **Propuesta pendiente de revisión y aprobación; carga no implementada.** Base revisada: `b7f0d66`. Se conserva el alcance PC, individual y Fusion Host Mode de dos jugadores. No se define un umbral nuevo de FPS.

## Punto de partida comprobable

La fuente conservada de la carga F2 es [el resumen P-31](../F2/evidencias/32_F2-07_P31_FPS_resumen.txt), junto con su CSV y [el acta](../F2/ACTA_F2-07.md). No se encontró la fuente reutilizable del arnés en `tools/` ni en las evidencias consultadas; sería una reconstrucción a partir de ellas si Claude no conserva el script original.

| Ventana F2 | Intervención sintética documentada | Resultado observado en aquella sesión |
|---|---|---|
| b, 60 s | Jugador quieto; alternar gravedad y empuje cada 1,5 s sobre una caja mediante `RaycastManipulationWorld.Apply`, con parámetros de los dos `AbilityData`. No pasa por teclado, selección ni `AbilityService`. | 40 aplicaciones aceptadas: 20 de cada habilidad. |
| c, 60 s | Cada 2,5 s, alternar expulsión de una caja fuera del volumen y `PlayerLife.TryDown`; recuperación y reaparición a cargo del juego. | 12 expulsiones y 12 derribos aceptados. La última reaparición seguía pendiente al cerrar c; los contadores globales también incluían recuperaciones de b. |

El arnés F2 medía render con `RenderPipelineManager.endContextRendering`, deduplicado por `Time.frameCount`, y reloj monotónico. `FpsProbe` mide actualmente `Update` mediante `Time.unscaledDeltaTime`, una ventana por proceso, desde su calentamiento inicial y con persistencia entre escenas. [El acta F4-05](ACTA_F4-05.md) reconoce esa diferencia y solo recoge ventanas a de individual y host. No hay una carga b/c activable en la build actual.

## Adaptación propuesta para revisar

Separar una secuencia de carga de la sonda que registra frames. La secuencia solo se crearía mediante una opción explícita de QA, sin botones de juego nuevos, y se desactivaría al cerrar la ventana o abandonar su sesión. Los nombres futuros de argumentos y su inclusión en build final requieren la decisión de abajo; no son opciones ya disponibles.

1. **Preparación:** cargar la escena objetivo, esperar a que el conductor o runner y mundo autoritativo estén listos, fijar avatar/cámara, identificar caja por ID estable y conservar su pose inicial. En coop comprobar dos jugadores conectados y esquema/build comunes. Registrar escena, cuerpos, masa, IDs, `AbilityData`, estado del Centinela, calidad, resolución, hardware, rol y hash de build. No iniciar el calentamiento en el menú ni durante la conexión.
2. **Calentamiento:** comenzar con escena y carga preparadas y foco comprobado. Se propone conservar 15 s de F2; la sonda actual usa 10 s por defecto y permite `-fracture-fps-warmup`. Cualquier duración adoptada queda explícita en la evidencia. No calentar disparando acciones que alteren el estado inicial sin registrarlo.
3. **Sincronización de inicio:** la sonda abre la ventana y entrega un único origen temporal a la secuencia; no usar dos cronómetros independientes desde `Awake`. Propuesta: programar acciones por pasos de simulación autoritativos y registrar también tiempo monotónico/frame. Ejecutar en el primer paso que cruce cada plazo, con el retraso real guardado. Revisar este orden contra la fuente original si aparece.
4. **b:** alternar gravedad/empuje a intervalos de 1,5 s usando los valores actuales de los assets, con identidad de comando/tick válida y una sola aplicación en la autoridad. Para reproducir F2 se propone usar el puerto `IManipulationWorld.Apply`, sin fingir un disparo del usuario. Registrar solicitud y `ManipulationResult` reales; comprobar 20 + 20 aceptadas, sin cambiar balance para conseguirlas. Si se exige usar `AbilityService` y su raycast/recarga, tratarlo como otra carga, no equivalencia literal con F2.
5. **c:** alternar cada 2,5 s dos inyecciones controladas: colocar la caja fuera del límite real del mundo y solicitar un derribo por el puerto de vida de autoridad. Después dejar actuar `BodyRecovery` y el conductor de vida normal; no devolver ni reactivar objetos manualmente. Probar caída/alcance reales sigue siendo otra prueba. `NetLife._life` es privado: haría falta un punto de entrada de QA expresamente acotado, o acordar una inyección física alternativa; no se añade aquí.
6. **Cierre:** detener las inyecciones al alcanzar 60 s, exportar todas las muestras y eventos y conservar cualquier recuperación/reaparición pendiente. Registrar separadamente si el evento del plazo de 60 s se ejecuta antes o después del cierre. El resumen F2 implica una última acción en esa frontera: decidir el orden evita obtener 39/23 en vez de 40/24 sin explicación. No retrasar el cierre para completar la última reaparición ni inventarla en el contador.
7. **Otra ventana:** preparar de nuevo un estado inicial conocido. Se propone primero una corrida por ventana/proceso, compatible con la sonda actual y fácil de repetir; para equivalencia con a/b/c consecutivas de F2 haría falta extender la sonda a varias ventanas y conservar el estado final de b al empezar c. Elegirlo antes de comparar resultados.

## Autoridad y puntos de integración

| Modo o rol | Quién ejecutaría la carga | Integración que debe revisar Claude |
|---|---|---|
| Individual, `Mision_Laboratorio` | Conductor offline en su paso; el presentador FPS solo observa. | Acceso acotado al mundo/caja y vida del `OfflineSimulationDriver`; iniciar la captura después de su preparación. |
| Host, `Sala_Prueba_Red` | Únicamente la autoridad de estado, con el tick/delta del runner. | Mundo de `NetPhysicsWorld`, caja autoritativa y puerto de QA de `NetLife`; coordinar el paso con el cierre de vida/misión de `NetMissionState.AfterTick`. No duplicar pasos del registro. |
| Cliente, segundo equipo | Solo captura FPS/observación; la carga sigue ejecutándose en el host. | Asociar el intento del cliente con el del host mediante un identificador y logs de ambos. No aplicar fuerzas ni derribos desde el cliente, ni introducir un RPC de QA sin revisión. |

En las tres corridas deben seguir activos HUD y audio como en la build final; registrar la creación inicial de clips y cualquier pico en vez de recortarlo. El coste de la sonda y del registro de eventos también pertenece al método y debe mantenerse comparable. D-033 implica geometrías distintas para 1P y coop: no presentar sus diferencias de FPS como si solo cambiara el rol de red.

## Datos y controles propuestos

- CSV de frames: intento, ventana, rol, `Time.frameCount`, tiempo monotónico, delta y foco. Guardar suficiente precisión para recalcular el resumen; el CSV actual de la sonda contiene solo índice local y delta redondeado a seis decimales.
- CSV de acciones, separado: ID de intento, plazo, tiempo/tick real, tipo, caja/jugador, autoridad, resultado, recuperación o reaparición observada y generación. Registrar pérdidas de foco/cambios de escena y comienzo/fin del calentamiento. Evitar logs y escritura a disco por frame: búfer y exportación posterior con estado explícito si queda incompleta.
- Invalidez: foco ausente al empezar o durante captura, cambio de escena/resolución, sesión incompleta, autoridad incorrecta, acción rechazada o perdida respecto del guion elegido, o exportación incompleta. Conservar el intento y su causa; no ocultar un rechazo cambiando de caja sin registro.
- Contadores por ventana: solicitudes, aceptaciones y consecuencias observadas. Las consecuencias pueden cruzar una frontera; asociarlas a su acción y registrar pendientes. No copiar los contadores globales de F2 como si fueran todos de c.
- Estadísticas desde el CSV: N, suma de deltas/duración, FPS = N/duración, peor frame, 1/delta máximo, p99 por rango más próximo (`ceil(0,99 × N)`) y frames >20 ms. Verificar continuidad, primer intervalo y ausencia de duplicados. Contrastar cifras con el resumen sin eliminar picos válidos.

Los ajustes locales R2-02/R2-03 de este relevo invalidan foco ausente y cambios de escena en la sonda actual. No incorporan el protocolo de preparación, la carga, las columnas nuevas ni múltiples ventanas de esta propuesta. Las ventanas a existentes no se repiten ni se certifican en este relevo.

## Preguntas que impiden implementar sin decidir

1. ¿Se conserva `Update/unscaledDeltaTime` con una serie F4 separada, o se exige portar también la captura de render de F2? Ambas opciones requieren una descripción honesta del método; la segunda permite una comparación más próxima, sin hacer equivalentes Editor y Player.
2. ¿Se quiere reproducir la inyección directa de F2 o ejercer las habilidades reales con selección/raycast/recarga? ¿Qué caja/pose/ID de cada escena y qué jugador de coop fija Claude para el guion, sin alterar balance ni neutralizar al Centinela artificialmente?
3. ¿Se autorizan puntos de entrada de QA en los conductores offline/red y la activación explícita de carga en el ejecutable final, o se preparará una build de QA identificada aparte? Ninguna ruta debe habilitar acciones arbitrarias solicitadas por clientes.
4. ¿Se ejecutan a/b/c consecutivas como F2, con arrastre de estado y acción final en la frontera, o ventanas independientes preparadas por proceso? ¿Se fija calentamiento de 15 s o se conserva el de F4 documentando la diferencia?
5. ¿Se sustituye el paquete anterior por una build común con el esquema de `b7f0d66` (R2-01)? Hace falta la misma identificación de binarios antes de medir host y cliente en dos equipos.

## Validación posterior a la decisión

Claude debe revisar el código futuro, importar sus scripts/metas si corresponden y compilar/weavear en Unity. Primero verificar el guion con eventos y contadores, sin aceptar una cifra FPS como prueba de carga. Después capturar individual, host y cliente con foco propio (dos equipos para medir coop simultáneamente), 60 s efectivos por ventana y exportación completa. Recalcular estadísticas desde cada CSV y adjuntar logs, hashes y limitaciones a F4-05. La propuesta no sustituye la partida humana, la prueba de audio ni el cierre F4-06/F4-07.
