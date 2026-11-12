# Relevo a Codex (2026-11-12) — tareas largas mientras se reinician los tokens de Claude

**Reglas (D-006, D-015, D-019, D-027, D-030):** Codex trabaja solo en su worktree `.worktrees/codex`, rama `codex/F4-relevo-...`. No opera Unity, no edita escenas, prefabs ni `.meta`, no toma decisiones de diseño (las deja como pregunta en su informe), no integra a `main` ni hace push. **No cambia propiedades `[Networked]`** (el ejecutable de prueba para dos equipos debe seguir siendo compatible). Informe corto (D-030) al final de este archivo o en `docs/HANDOFF_CODEX.md`. Responde en español. Todo lo que escriba lo valida Claude en Unity antes de integrarlo.

**Estado de partida:** rama `claude/F2-07-validacion`, commit `ea5928c`. F3 funcionalmente completa (falta la prueba de dos equipos, la hace el usuario); F4-01 (menú) y F4-02 (HUD en red) en pruebas. EditMode 858/858.

## Bloque A — Hallazgos pendientes de la revisión de Codex (código de red, sin Unity)
Archivos: `Assets/01_Scripts/Networking/Fusion/` y, solo si hace falta, `Assets/01_Scripts/Missions/MissionDirector.cs`. Cambios mínimos y cada uno con su comentario de origen.
1. **Victoria vs derribo en el mismo tick (D-017):** evaluar la victoria después de resolver derribos y Centinela, sin depender del orden de los componentes (`NetAbilities`, `NetLife`, `NetMissionState.AfterTick`).
2. **Cápsula real en la pose de reaparición (D-016):** `NetLife.PoseWorld` debe validar radio 0,5 y centro a 1,1 m sobre los pies.
3. **Disponibilidad hacia el Centinela recreado (D-026):** al recrear el Centinela en un reinicio, reenviar `SetTargetAvailable` de cada jugador antes de simular.
4. **Admisión (D-029):** cerrar la sala también durante un reinicio y rechazar conexiones pendientes al ganar (`NetMissionState`, `PlayerSyncCallbacks.OnPlayerJoined`).
5. **Época de tiempo:** que la misión reiniciada no recupere el cronómetro anterior (`MissionDirector.RestartMission` y `NetMissionState`).

## Bloque B — Pruebas EditMode (código puro, en `Assets/Tests/`)
- `SessionLaunch` (consumo único, nombre inválido, rol ninguno).
- Más casos de `MissionDirector.RestartMission` (doble reinicio, reinicio tras victoria, jugadores registrados conservados, salida cerrada).
- Cualquier lógica pura nueva del Bloque A que se pueda aislar.
Sin tocar `.asmdef` existentes salvo para añadir referencias imprescindibles (anotarlo).

## Bloque C — Documentos de la fase F4 (carpeta `docs/QA/F4/`)
- `PLAN_F4-04_BUILD.md`: lista de verificación para el ejecutable de Windows (escena inicial = `Menu_Principal`, escenas en build, App ID dentro, `Player.log`, resolución, cursor, salir).
- `PLAN_F4-05_AUDITORIA.md`: auditoría de consola, FPS (método del arnés de 3 ventanas de 60 s de F1/F2) y asignaciones faltantes; incluye una lista de revisión de referencias `null` por escena.
- `PLANTILLA_ACTA_F4-06.md`: acta de la demostración completa (1 jugador y 2 jugadores) con tabla de criterios del MVP (`docs/MVP.md`), evidencias y firmas.
- `REVISION_CODEX_F4-01-02.md`: revisión del código de `MainMenuController`, `SessionLaunch`, `ReturnToMenuHotkey`, `NetHud` y `SessionDebugMenu`.

## Bloque D — Propuesta de F4-03 (solo diseño, sin implementar)
`docs/QA/F4/PROPUESTA_F4-03.md`: lista de efectos y sonidos provisionales (empuje, gravedad, activación, derribo, victoria, menú), su origen (generados por código o `AudioClip.Create`, sin assets externos), dónde se dispararían y cómo se probarían. Claude la revisa antes de implementar.

## Orden y límite de tiempo
A → B → C → D. Si se agota el tiempo, dejar en el informe qué quedó hecho y qué no. Agotar el tiempo nunca autoriza integrar sin revisión.

## Informe de Codex

2026-11-12 · `codex/F4-relevo` · HEAD/base efectiva `e971b8112ec8e43f0591aa36cafb9a344f511c82` (el relevo citaba `ea5928c`). **A → B → C → D ejecutados. En revisión — No verificado en Unity.** Sin commit, push, creación/cambio de ramas ni integración.

- **A — Código modificado:** `Assets/01_Scripts/Networking/Fusion/{NetAbilities,NetLife,NetMissionState,NetMissionWorld,NetSentinel,PlayerSyncCallbacks}.cs` y `Assets/01_Scripts/Missions/MissionDirector.cs`. Cierre explícito tras movimiento/habilidades: Centinela → todas las vidas → fin de paso → evaluación de jugadores → publicación. Se evalúa aunque falte input; se usa el centro real del avatar. Cápsula de reaparición: radio 0,5, centros extremos a 0,6/1,6 m (centro a 1,1; altura 2). Disponibilidad/gracia reenviada antes de simular cada Centinela. Admisión cerrada antes de restaurar el mundo y durante todo el tick de reinicio; rechazo en solicitud y `OnPlayerJoined` al ganar/reiniciar. Sesión nueva/reiniciada recibe su época absoluta del runner. Cada ajuste lleva comentario de origen. **Propiedades `[Networked]` intactas.**
- **B — Pruebas:** creado `Assets/Tests/EditMode/SessionLaunchTests.cs` (13 casos); ampliados `MissionDirectorTests.cs` (11: doble reinicio, victoria previa, ambos jugadores/checkpoints, compuerta/navegación, épocas altas y épocas inválidas sin pérdida de progreso) y `MissionSessionTests.cs` (1: época nueva y reloj terminal). **25 casos añadidos; ningún `.asmdef` modificado.**
- **C — Documentos creados en `docs/QA/F4/`:** `PLAN_F4-04_BUILD.md`, `PLAN_F4-05_AUDITORIA.md`, `PLANTILLA_ACTA_F4-06.md`, `REVISION_CODEX_F4-01-02.md`. Revisión de los cinco archivos solicitados sin modificarlos: 1 hallazgo alto, 4 medios y 2 bajos, con líneas/escenarios/sugerencias. **Alto R-01:** al salir el host, el cliente se queda en la sala en vez de volver al menú (D-014). El HUD aún usa tiempo global y omite estados/feedback; A5 corrige el director, no ese HUD.
- **D — Propuesta creada:** `docs/QA/F4/PROPUESTA_F4-03.md`, con seis familias de efectos/sonidos, generación por código/`AudioClip.Create`, eventos candidatos y pruebas. **Sin implementar ni aprobar decisiones nuevas.** Este informe es el único cambio en `RELEVO_CODEX.md`.
- **Evidencia:** compilación C# externa con Roslyn/.NET 10 y referencias reales de Unity 6000.5.6f1/Fusion: nueve ensamblados de scripts y `Fracture.Tests.EditMode` compilan. **71/71 casos puros ejecutados, 0 fallos** (SessionLaunch 13, SessionSnapshot 40, MissionSession 18); 14 de los casos ejecutados son nuevos. Los 11 nuevos casos de componentes solo compilaron. Artefactos locales ignorados: `Temp/F4-relevo-check/` (compilación, ejecutor y logs `compile.log`, `tests-compile.log`, `pure-results.log`). El arnés se ejecutó con comandos directos; no se cambió la política de ejecución de PowerShell. Validación del diff y enlaces relativos sin errores. No se operó Unity ni se leyeron credenciales/App ID.
- **No verificado / pendiente de Claude:** importar y ejecutar todos los EditMode; generar/versionar `.meta` de `SessionLaunchTests.cs`; weaving y build; orden efectivo de `AfterTick`, física de cápsula/poses ocupadas, gracia tras recreación, R simultánea, admisión pendiente, época del reloj y publicación en dos equipos. Las API `IAfterTick`, `Disconnect` y `ConnectRequest.Refuse` se contrastaron con el XML del SDK local; eso no verifica su ejecución. Compatibilidad real con el cliente antiguo pendiente pese a mantener el esquema `[Networked]`. No se tocaron escenas, prefabs, assets, `.meta`, paquetes, ajustes, GDD, checklist ni PROGRESO; no hay conexiones nuevas de Inspector para A. Claude debe resolver/revisar los hallazgos de C antes de certificar F4-01/02 y ejecutar los planes; ninguna casilla de QA está marcada como realizada.
- **Preguntas de diseño:** ¿qué información autoritativa compatible alimentará tiempo final/gracia/bloqueo y confirmaciones de habilidades en el HUD/audio sin cambiar `[Networked]`? ¿Se aprueba el mínimo de un sonido por evento, omitiendo zumbido/hover? ¿Avisos propios 2D, habilidades ajenas 3D y solo señal en objeto/HUD, o también aviso sonoro del compañero/pulso en pantalla? Opciones detalladas en la propuesta F4-03; no se resolvieron unilateralmente.

## Relevo 2

2026-11-12 · `codex/F4-relevo2` · base/HEAD `b7f0d66c48400d2abf1b909e13f28d5ae6e1030e`. **En revisión — No verificado en Unity.** Sin commit, push, ramas nuevas/cambiadas ni Editor.

- **Revisión:** `docs/QA/F4/REVISION_CODEX_RELEVO2.md`, commits `8f54b97`, `ec642fb`, `ad711b2` y `b7f0d66`: 1 alto, 5 medios y 2 bajos. Alto pendiente: once propiedades `[Networked]` añadidas por el último commit respecto de la build anterior; aclarar/validar binarios comunes. Refactor por eventos pendiente; los bajos solo se anotan.
- **Código tocado:** `Assets/01_Scripts/Networking/Fusion/{NetAbilities,NetFeedbackAudio}.cs`, `Assets/01_Scripts/UI/{FpsProbe,ProvisionalSounds}.cs`. Corregidos R2-02..R2-05: foco inicial/continuo, cambio de escena que invalida FPS, limpieza de E/retícula al bloquear acciones y sonido de reaparición por generación de vida. Síntesis de muestras aislada para pruebas; comentarios de origen y propiedades `[Networked]` intactas respecto del HEAD recibido.
- **Pruebas:** ampliado `Assets/Tests/EditMode/SessionLaunchTests.cs` (8 casos de Notice) y creado `ProvisionalSoundsTests.cs` (16, sin reproducir audio). Ningún `.asmdef` modificado. Compilación externa de 9 ensamblados + tests correcta; **95/95 casos puros, 0 fallos**. Evidencia local: `Temp/F4-relevo2-check/{compile.log,pure-results.log}`; primer intento con una referencia administrada ausente conservado y corregido en el arnés. No son resultados del Test Runner de Unity.
- **Propuesta:** `docs/QA/F4/PROPUESTA_FPS_BC.md`, sin carga implementada. Detalla inyección cada 1,5/2,5 s, autoridad, preparación, sincronización con sonda, contadores/CSV y validación por rol. Este informe es el único cambio de este relevo en `RELEVO_CODEX.md`.
- **No verificado / Claude:** importar/versionar `.meta` del test nuevo, ejecutar todos los EditMode, weaving/build, comprobar R2-02..R2-05 en Player y audio real/host-cliente en dos equipos. No hay conexiones nuevas de Inspector. Sin mediciones FPS nuevas ni cambios en escenas, prefabs, `.meta`, paquetes, ajustes, checklist o PROGRESO.
- **Preguntas:** ¿se sustituye el paquete anterior por una build común con el nuevo esquema? ¿se asigna el adaptador por eventos? Para FPS, ¿render F2 o Update actual; inyección directa F2 o habilidades reales; qué IDs/poses/jugador; puntos de QA en build final o separada; ventanas consecutivas o independientes y qué orden en el plazo final? No se tomaron decisiones de diseño.

## F3-08a — Arranque por modo (D-034)

2026-11-12 · `codex/F3-08a-arranque-modo` · base/HEAD `bbb4de2455c7019483f19092a2a40aec4cce4513`. **En revisión — No verificado en Unity.** Sin Editor ni commit.

- **Archivos:** creados `Contracts/CompositionMode.cs`, `Composition/ModeCompositionSelector.cs` (bajo `Assets/01_Scripts/`) y `Assets/Tests/EditMode/{CompositionModeResolverTests,ModeCompositionSelectorTests,ModeCompositionSceneTests}.cs`; modificados `Contracts/SessionLaunch.cs` (`PendingRole` sin consumir), `UI/MainMenuController.cs` (destino cooperativo por defecto) y `SessionLaunchTests.cs`, además de esta entrada. Sin cambios en `.asmdef`, escenas, prefabs o `.meta`.
- **Pruebas/evidencia:** 42 casos nuevos: resolvedor 23, buzón 2, selector 16 y escena 1 (`Category("Escena")`, abre/cierra una previsualización sin guardar). Compilación externa de 9 ensamblados y EditMode correcta; **46/46 casos puros pasaron, incluidos los 25 nuevos**. Los otros 17 solo compilaron. Evidencia ignorada en `Temp/F3-08a-check/` (`compile.log`, `tests-compile.log`, `pure-results.log`); la referencia duplicada de UnityEditor del primer intento se corrigió únicamente en el arnés.
- **Claude:** importar/versionar `.meta`; crear/asignar `Composicion_Offline` y `Composicion_Red`, distintas, ambas guardadas inactivas; `Selector_Modo` activo fuera de ellas, sin conductores offline/Fusion en objetos comunes activos. Cambiar `_cooperativeScene` serializado de `Menu_Principal` a `Mision_Laboratorio`. Ejecutar EditMode y Play individual/host/cliente; la prueba `Escena` debe fallar hasta preparar el laboratorio. Paridad pendiente de F3-08b/c.
- **Riesgos del diseño conservado:** los argumentos QA persisten en el proceso: tras volver al menú de una ejecución con `-fracture-host/-join <sala>`, elegir Individual vuelve a resolver Network aunque el menú ya haya consumido su arranque QA. También Network prevalece ante argumentos mixtos de red e individual, mientras el menú prioriza individual. La garantía anterior a `Awake/OnEnable` exige raíces guardadas inactivas: el aviso corrige el estado, pero no revierte callbacks ya ejecutados en una escena mal guardada. No se cambiaron esos flujos ni el diseño aprobado.
