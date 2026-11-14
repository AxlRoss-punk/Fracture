# D-037 y D-038 — Posturas de Claude y Codex (acuerdos 3 y 7 del 2026-11-13)

**Contexto:** posturas independientes de Codex (`tools/codex.sh write`, 2026-11-14) y de Claude, redactadas por separado (D-015, modo 4); Unity 6/Fusion 2.1.4 Stable 2500, entrega MVP 2026-12-10 y laboratorio compartido con dos composiciones (D-034). A1–A15 y RTT medio de 24 ms según el usuario; Las pruebas descritas son propuestas, no ejecuciones.

## D-038 — Fusion Single (acuerdo 3)

### Postura de Codex

- **Favorable, después del 10-dic y del cierre F4-07.** Un mismo build y composición con arranques Single/Host/Client reduce divergencias futuras. D-034 ya resolvió el mapa compartido; cambiar ahora la simulación individual añade riesgo a una entrega que ya tiene cooperativo validado.
- **Viabilidad:** `GameMode.Single` simula localmente sin conexión a Photon ni sala; el individual no necesita App ID ni Internet. Sigue necesitando el SDK y su configuración local; el cooperativo conserva su App ID. [Documentación de NetworkRunner](https://doc.photonengine.com/fusion/v2/manual/network-runner).
- **No basta cambiar un enum:** `FusionSessionGateway` solo arranca Host/Client y `SessionLaunch` exige un rol de red y nombre de sala. Hay que representar Individual explícitamente, sin lobby, nombre obligatorio, RTT ni mensajes de conexión para jugar solo. Verificar callbacks, aparición del jugador y autoridad con el SDK fijado, sin actualizar Fusion durante la prueba.
- **Física y predicción:** comparar ticks de Fusion frente a `FixedUpdate`, input, cámara, impulsos, duración de gravedad y contactos del Centinela. Un único escritor físico; nunca aplicar una fuerza también desde el antiguo driver. Single no reproduce correcciones del cliente: la predicción cooperativa requiere regresión propia.
- **Escenas y menú:** conservar `Mision_Laboratorio`, registrar/cargar su mundo una sola vez y esperar el cierre del runner antes de regresar. Cada nueva partida usa un runner nuevo; probar cancelación, reinicio y alternancia Single/Host/Client sin cámaras, HUD, eventos u objetos persistentes duplicados.
- **EditMode:** `NetParitySceneTests` y otras pruebas dependen de las raíces Offline/Network. Sustituir esas expectativas por contratos de composición única, autoridad y ciclo de sesión; mantener las pruebas puras de habilidades/misión. Que desaparezca una raíz no justifica eliminar cobertura funcional.
- **Prueba corta propuesta:** máximo una jornada en rama aislada, con la composición offline conservada y una build de referencia. Arrancar Single desde el menú con Internet desconectado y App ID vacío en una copia de prueba; completar la misión y comprobar movimiento, empuje, gravedad, neutralización, checkpoints, recuperación, R y victoria.
- **Mediciones:** misma máquina, resolución, calidad y recorrido; tres muestras de 60 s por variante tras calentamiento. Registrar tiempo de entrada, tiempo por frame p95, CPU de simulación, memoria y GC; comparar desplazamiento tras empuje, duración de gravedad y ausencia de fuerzas/eventos dobles. Anotar versiones, base/HEAD y logs.
- **Aceptación de la prueba:** misión terminable sin red/App ID ni errores; mismos resultados de juego dentro de tolerancias fijadas antes de medir. Diez ciclos menú→Single→menú sin restos ni crecimiento sostenido de memoria. Presupuestos iniciales propuestos: p95 del frame ≤110 % del offline, ≥60 FPS y entrada ≤referencia +1 s; si falla o exige rediseño, conservar offline y replantear.
- **Aceptación para migrar:** además de la prueba corta, Claude ejecuta toda la suite EditMode y la regresión afectada de F4, y se repite A1–A15 en dos equipos. Los 24 ms aportados son una referencia, no cobertura de latencia: añadir una muestra con ~100 ms y jitter para revisar predicción, fuerzas y recuperación.
- **Retirada tras esa validación y revisión:** eliminar la raíz offline y sus adaptadores exclusivos de simulación, HUD, audio e interacción; retirar el selector de dos composiciones y las ramas de arranque obsoletas. Antes hay que trasladar los catálogos/configuraciones que hoy se leen de objetos offline. Conservar lógica pura, interfaces, datos de balance, presentadores compartidos y sus pruebas; sustituir solo los tests estructurales caducados. Claude realiza las retiradas/conexiones de escena y assets; conservar la build de referencia y el historial Git.

### Postura de Claude

- **A favor, después del 10-dic.** Hoy el individual y el coop son dos composiciones sobre el mismo mapa (D-034); los cambios que afectan a ambas composiciones pueden requerir adaptar sus integraciones y probar ambos modos, aunque parte de la lógica ya es compartida. Con Fusion en `GameMode.Single` quedaría un solo camino de código (el de red, ya validado A1–A15) y el individual dejaría de ser una rama aparte.
- **No antes del MVP:** el individual funciona y está probado; tocarlo ahora arriesga la entrega sin aportar nada al acta F4-06.
- **Prueba corta (≤ 1 día, rama propia):** arrancar `Mision_Laboratorio` desde el menú «Individual» con `GameMode.Single` y la composición de red, sin App ID ni conexión. Criterio: misión completa de principio a fin (empuje, gravedad, Centinela, estabilizadores, derribo/checkpoint, R, victoria), arranque sin red, FPS en el ejecutable ≥ 90 % del individual actual, EditMode sin regresiones y consola limpia.
- **Qué se borra al validar:** solo la composición offline y sus rutas exclusivas, y únicamente después de que el usuario lo pruebe a mano; hasta entonces el individual queda como respaldo detrás del selector.
- **Riesgo principal:** física y tiempo de simulación distintos (tick de Fusion frente a `FixedUpdate`), que pueden cambiar el tacto del empuje y la gravedad; por eso la prueba compara a mano los dos modos.


## D-037 — Reparto Claude/Codex y Blender (acuerdo 7)

### Postura de Codex

- **Favorable con límites de capacidad.** Codex puede asumir C# y pruebas, propuestas de diseño/campaña, modelos y revisión; Claude mantiene Editor, escenas, prefabs, importación, NavMesh, builds, integración, pruebas observadas, coordinación y registros. Equidad significa carga y esperas razonables, no igual número de archivos o tareas.
- **Cambio frente a D-006/D-015:** diseño y campaña ya caben en las propuestas de D-015; la ampliación real es permitir a Codex producir fuentes y exportaciones de Blender. No transfiere autoridad sobre Unity ni permite cambiar alcance/GDD unilateralmente. Tras contrastar ambas posturas, Claude debe reflejar los permisos acordados en `AGENTS.md`, `CLAUDE.md` y `RESPONSABLES.md`.
- **Revisión y flujo:** mantener revisión cruzada de código, configuración y diseño antes de integrar, registros según D-019 y lotes/worktree de D-027 con máximo dos bloques pendientes. Los modelos también requieren revisión visual de Claude y aceptación del usuario cuando fijen estilo; los documentos de campaña siguen siendo propuestas revisables.
- **Dependencia previa:** no hay herramientas MCP de Blender expuestas en esta sesión. El piloto debe empezar comprobando conexión, lectura y exportación dentro del worktree; no dar por demostrada esa capacidad ni consumir jornadas del MVP resolviendo la instalación. Aquí solo se propone la prueba.
- **Formatos y ubicación:** conservar `.blend` editable en `ArtSource/Blender/<ID>/`, fuera de `Assets`; entregar `.fbx` en `Assets/06_Models/<Personajes|Escenarios>/<Nombre>/`, con nombres estables y ajustes de exportación documentados. Propongo FBX explícito para evitar depender de importar `.blend` en cada equipo. [Guía de creación de modelos de Unity](https://docs.unity3d.com/es/2021.1/Manual/CreatingDCCAssets.html).
- **Escala y pivotes:** modelar en metros; comprobar 1 m = 1 unidad Unity, escala raíz (1,1,1), orientación final +Y arriba/+Z al frente y ausencia de escala negativa. Aplicar rotación/escala antes de exportar; pivote al centro para objetos físicos, en apoyo para elementos estáticos y en borde de encaje para módulos. Validar el resultado importado, no imponer un preset de ejes sin comprobarlo.
- **Presupuesto inicial propuesto:** ≤2.000 triángulos por prop, ≤5.000 por módulo y ≤15.000 por personaje, máximo dos materiales por pieza; revisar estos límites por visibilidad e instancias, no por el escenario completo. Normales correctas, geometría sin caras degeneradas y UV si usa texturas; sin rig, animaciones ni LOD en el piloto.
- **Materiales e importación:** colores simples y materiales compatibles con URP; no asumir que nodos procedurales de Blender se trasladan a Unity. Claude crea/asigna materiales `.asset`, importa el FBX, genera/versiona sus `.meta` estables y monta prefabs, colliders, NavMesh y escena. Codex entrega geometría; no altera por su cuenta colisiones, masas, balance ni jugabilidad.
- **Prueba pequeña:** una caja técnica estática de laboratorio de 1×1×1 m, pivote central, ≤2.000 triángulos y ≤2 materiales, sin texturas ni rig. Codex entrega `.blend`, `.fbx`, vista previa y ficha de dimensiones/conteos/exportación por MCP; Claude la importa en una escena de prueba y genera una build de comprobación. Tope conjunto: media jornada, incluida revisión e importación.
- **Aceptación:** apertura y reexportación reproducibles; dimensiones importadas con error ≤1 %, orientación correcta y sin correcciones manuales de escala/rotación. Cero errores de importación, materiales visibles sin rosa, sombreado correcto, presupuesto cumplido y reimportación sin referencias rotas ni cambio de GUID. Claude comprueba 20 instancias en build sin regresión apreciable frente a su referencia y registra tiempos/capturas; el usuario valora legibilidad y estilo. Solo entonces ampliar a un segundo modelo; un personaje con rig requiere otro piloto.
- **Plazo y reparto real:** el piloto puede entrar antes del 10-dic únicamente en un hueco del lote que no retrase F3/F4; si supera media jornada, se aplaza. Personajes, escenarios completos y campaña después del MVP. Revisar semanalmente horas de producción, revisión, importación y espera: Blender puede liberar trabajo de Claude, pero también aumentar su cuello de botella en integración. Priorizar defectos y cierre sobre decoración, como D-027.

### Postura de Claude

- **A favor.** Es una ampliación de D-006/D-015, no un cambio de roles: Codex ya escribe casi todo el `.cs`; lo nuevo es que pase a ser también dueño de los documentos de diseño/campaña y del modelado en Blender, y que Claude se concentre en lo que solo puede hacer él (Editor, integración, builds, registros).
- **Se mantiene:** Claude es el único que opera Unity (D-006); toda pieza de Codex se revisa y prueba en Unity antes de `main`, y todo lo de Claude lo revisa Codex (D-019); la aprobación de reglas nuevas sigue siendo del usuario.
- **Blender:** Codex entrega `.fbx` (y su `.blend` fuente) en una carpeta de entrega; Claude importa a `Assets/06_Models/` y configura escala, colliders y materiales URP. Convenciones mínimas: metros, Y arriba / −Z adelante al exportar, escala 1, pivote en la base, transformaciones aplicadas, nombres `SM_`/`SK_`, presupuesto de polígonos por pieza.
- **Prueba pequeña (después de F4-06, en su propio chat):** un solo objeto de atrezo estático del laboratorio (p. ej. una caja o consola, < 5 k triángulos). Criterio: se importa sin retoques de escala ni rotación, el collider encaja, el material se ve bien en URP y no cuesta FPS medibles. Si el MCP de Blender no está disponible para Codex, se registra como bloqueo y no se sigue.
- **Riesgo para el plazo:** Blender no entra en el MVP; hasta el 10-dic Codex sigue con código y revisiones, y el modelado arranca solo con la prueba pequeña.

## Resolución (usuario, 2026-11-14)
| Punto | Claude | Codex | Adoptado |
|---|---|---|---|
| D-038 cuándo | Después del 10-dic | Después del 10-dic y de F4-07 | Después del 10-dic y de F4-07 |
| D-038 umbral de FPS | ≥90 % del individual | p95 ≤110 %, ≥60 FPS, 10 ciclos de menú y muestra a ~100 ms | Criterios de Codex más la prueba manual del usuario antes de borrar el offline |
| D-037 piloto de Blender | Después de F4-06 | En un hueco antes del 10-dic si cabe en media jornada | **Después de F4-06** (elección del usuario) |
| D-037 archivos | Carpeta de entrega | `.blend` en `ArtSource/Blender/`, `.fbx` a `Assets/06_Models/` y la importación la hace Claude | Esquema de Codex |

Registradas como D-037 y D-038 en `docs/DECISIONES.md`.
