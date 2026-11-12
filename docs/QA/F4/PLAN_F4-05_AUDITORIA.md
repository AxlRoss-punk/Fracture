# F4-05 — Consola, rendimiento y referencias de escena

2026-11-12. Plan sin ejecutar, a cargo de Claude/QA después de F4-04. Usar el paquete identificado en [F4-04](PLAN_F4-04_BUILD.md); registrar commit, hash, Unity/Fusion, equipo, rol, calidad, API gráfica y resolución real. Las cifras de F1/F2 pertenecen al Editor y no son resultados de esta build.

## Consola y regresión

- [ ] Compilación y EditMode en Unity, con listado individual y resultado exportado. Las 858 pruebas de la base no certifican el relevo; hay 25 casos nuevos por importar/ejecutar.
- [ ] Desde proceso nuevo: menú → individual → victoria → reinicio → menú → host/cliente → victoria → reinicio → cierre → nueva sala. Capturar errores, advertencias y excepciones con hora, rol y pasos.
- [ ] Probar caída, caja perdida, Centinela neutralizado, reaparición ocupada, E interrumpida, R simultánea, entrada tardía y desconexiones. Resolver antes de ganar los derribos de ese tick; un jugador derribado no activa la victoria (D-017).
- [ ] Verificar el relevo A con registros por tick: neutralización/alcance/salida simultáneos; cápsula libre de radio 0,5 y centro a 1,1 m; gracia ante Centinela recreado; sala cerrada todo el tick de reinicio; conexión pendiente rechazada al ganar; reloj nuevo a cero con tick global alto.
- [ ] Cero errores bloqueantes, `Missing Script`, `NullReferenceException`, fallos de weaving o propiedades de red leídas fuera de su ciclo válido. Cada advertencia se clasifica con causa/evidencia; no se elimina el log para aparentar una consola limpia.
- [ ] Abrir defectos con archivo/línea cuando proceda; registrar corrección y repetición de la prueba. Los problemas de preparación del instrumento invalidan ese intento y se conservan como tales.

## FPS: tres ventanas de 60 segundos

Reutilizar el método de [F1 P-32](../F1/ACTA_F1-07.md) y [F2 P-31](../F2/ACTA_F2-07.md): registrar **cada frame de cámara Game** con `RenderPipelineManager.endContextRendering`, reloj monotónico y foco comprobado. **Pendiente de Claude:** adaptar el arnés del Editor al Player, conservar su fuente reutilizable en `tools/` y revisar que una segunda cámara no duplique muestras. `EditorApplication.update`, un contador de `Update` o solo un promedio en pantalla no bastan como evidencia equivalente.

1. Medir el ejecutable, no la vista Game. Anotar alimentación del portátil, hardware, procesos relevantes, Profiler/Development Build, vSync y límite de FPS. Para comparar con F1/F2 registrar vSync 0 y límite desactivado; documentar cualquier diferencia. No ajustar balance o calidad entre ventanas.
2. Calentar la escena hasta terminar cargas/compilaciones iniciales y registrar cuánto duró la preparación. Fijar resolución, mantener foco estricto y guardar por frame `intento, ventana, rol, frame, tiempo_monotonico_s, delta_s, foco`; guardar también eventos de carga y acciones aceptadas.
3. Ejecutar las tres ventanas siguientes, de al menos 60 s efectivos cada una, sin cambiar de ventana del sistema. En coop medir en dos equipos, o hacer corridas separadas por rol: dos ventanas del juego en un PC no pueden tener foco estricto simultáneo.

| Ventana | Escenario del método F2 | Datos de carga que se conservan |
|---|---|---|
| a | Cámara fija; Centinela patrullando y cajas presentes. | Pose inicial, número de cuerpos y estado de IA |
| b | Carga sintética: gravedad/empuje alternados cada 1,5 s, jugador quieto, como P-31. | Cada solicitud/aceptación, objeto y tiempo; comprobar que el arnés no aplica fuerzas en el cliente |
| c | Carga sintética: expulsión de una caja y derribo/reaparición alternos cada 2,5 s, como P-31. | Recuperaciones y derribos realmente observados; no inferirlos del número de solicitudes |

4. Realizar una serie a/b/c en individual y series identificadas para host y cliente con dos jugadores conectados. La carga sintética mide rendimiento; el recorrido manual y la cooperación real siguen siendo pruebas separadas. Si se cambia el guion de F2, describirlo y solicitar su revisión antes de usarlo como comparación.
5. Una pérdida de foco, cambio de resolución, exportación incompleta o numeración inesperada invalida la ventana afectada: conservar el intento y repetirla. Distinguir frame omitido por el instrumento de una pausa real del juego; no recortar picos válidos.
6. Exportar CSV y resumen al terminar cada ventana. Recalcular desde el CSV: N, duración efectiva, FPS medio = N/duración, peor frame en ms, FPS mínimo = 1/delta máximo, p99 de delta por rango más próximo (`ceil(0,99 × N)`), número de frames >20 ms y pérdidas de foco. Verificar continuidad y cómo se trata el primer intervalo, sin duplicarlo entre ventanas.

| Modo/rol | Ventana | N / segundos | FPS medios | Peor ms / mínimo FPS | p99 ms | >20 ms / pérdidas foco | CSV / veredicto |
|---|---|---|---|---|---|---|---|
| Individual | a / b / c (una fila por ventana) | Pendiente | — | — | — | — | — |
| Host, 2P | a / b / c (una fila por ventana) | Pendiente | — | — | — | — | — |
| Cliente, 2P | a / b / c (una fila por ventana) | Pendiente | — | — | — | — | — |

No hay un umbral de FPS aprobado en F2: las cifras son informativas. No declarar «aprobado por superar 60 FPS» ni inventar una tolerancia. Registrar bloqueos observables y elevar a diseño cualquier criterio numérico nuevo.

## Referencias `null` por escena (revisión en el Editor)

Cada fila requiere inspector o validación reproducible de objetos activos **e inactivos**, referencias `Missing`, escenas guardadas y prefabs instanciados. Anotar ruta jerárquica, componente, campo, esperado, observado y evidencia. Esta lista no afirma que las asignaciones actuales estén verificadas.

| Escena o prefab | Referencias/configuración a inspeccionar |
|---|---|
| `Menu_Principal` | Un `MainMenuController`; nombres de escenas incluidos en build; EventSystem único con `InputSystemUIInputModule`; fuente TMP predeterminada disponible en Player; `Canvas`, botones, campo de sala y mensajes creados al arrancar, sin superposición que intercepte clics. |
| `Mision_Laboratorio`: jugador/composición | `OfflineSimulationDriver`: input, motor, targets, misión, datos de vida y Centinelas. `OfflineTargetComposition`: mundo, selector, pivote, ambas `AbilityData`, input y cuerpos iniciales. `FpsMotor`/`PlayerInputReader`: datos de movimiento y todas las acciones. Cámara y pivote; `ReturnToMenuHotkey` apunta al menú. |
| `Mision_Laboratorio`: misión | `MissionDirector`: `MissionData`, exactamente dos estabilizadores únicos, salida, volumen trigger y checkpoints válidos con un único inicio. `Stabilizer`: ID/render; `ExitGate`: barrera/render y bloqueador de navegación si existe; cada checkpoint: volumen y poses. |
| `Mision_Laboratorio`: HUD/guía | `OfflineHudComposition`: driver, targets, selector, HUD, briefing, controles y marcadores. `HudPresenter`: push/gravity, retícula, mensaje, objetivo, interacción, estado; cada vista: TMP/Image y material necesarios. |
| `Sala_Prueba_Red`: sesión/mundo | `FusionSessionGateway`: prefabs de jugador, caja, Centinela y misión; posiciones y origen. `SessionDebugMenu`: gateway y latencia; `NetPhysicsWorld`: raycast y volumen jugable; `NetMissionWorld`: director, mundo/datos de interacción. Director/estabilizadores/salida/checkpoints con las mismas comprobaciones de 1P. |
| `Sala_Prueba_Red`: HUD | `NetHud._presenter`, cámara local y Canvas; vistas del HUD anterior, panel de compañero creado una sola vez. No basta con que exista el componente: comprobar retícula, E, resultado de habilidad, derribo, gracia, bloqueo de reaparición y R desde **ambos roles**. Ver hallazgos de la revisión F4-01/02. |
| `Avatar_Red` | `NetworkObject`, `NetworkCharacterController`/`CharacterController`, `NetPlayer`, `NetAbilities` con ambos datos, `NetLife._lifeData`; radio 0,5, altura 2, centro local cero, escala esperada. Ninguna referencia rota al cargar en un cliente. |
| Cajas/Centinela/estado de red | `NetworkObject` y sincronización; datos de cuerpo, Rigidbody, colisionadores y capas; `SentinelController`: datos, NavMeshAgent, rutas y zonas de caída; `NetSentinel`, `NetMissionState`; referencias registradas y GUID de scripts estables. |
| `Sandbox_Laboratorio` (regresión) | Composición offline, input, cámara, habilidades, cuerpos y HUD básicos válidos; ausencia de misión/vida puede ser intencional y se documenta. No exigir referencias exclusivas de la misión ni de Fusion para esta escena. |

Marcar una referencia opcional como tal solo tras leer su guarda y justificar el escenario; un `if (x == null) return` que oculta el HUD obligatorio es un defecto. Claude importa y versiona el `.meta` de `SessionLaunchTests.cs`; el relevo no crea ni cambia `.meta`.

## Acta de auditoría

Guardar en `docs/QA/F4/evidencias/` los logs completos por proceso, resultados EditMode, CSV/resúmenes de nueve ventanas, inspección de referencias y tabla de defectos. Cada resultado lleva fecha, ejecutor, build/commit, esperado, observado y estado. F4-05 queda pendiente si falta una medición o una referencia crítica, aunque la compilación C# externa del relevo haya pasado.
