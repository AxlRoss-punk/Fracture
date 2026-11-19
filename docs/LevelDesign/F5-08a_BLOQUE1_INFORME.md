# F5-08.a — Bloque 1: campaña offline

2026-11-19 · P-023, lote 21–27 de noviembre · Rama `codex/F5-08a-campana-1`.
Base y HEAD de partida: `90dcdf76f5d46ddd49b4a76c0c6ba19906809bfa`.

**En revisión — No verificado en Unity.** Implementación local sin commit. Las reglas A1–A6/A9 de P-023 siguen pendientes de aprobación: los valores iniciales del catálogo son provisionales. No se implementa Fusion en este bloque ni se acredita F5-08.a completo.

## Archivos

Rutas de código relativas a `Assets/01_Scripts/`.

| Área | Nuevos | Modificados |
|---|---|---|
| Contracts | `LevelId.cs`, `ICampaignCatalog.cs`, `CampaignSnapshot.cs`, `CampaignLaunchContext.cs`, `ICampaignProgressStore.cs`, `ICampaignSceneLoader.cs` | — |
| Missions | `CampaignData.cs`, `CampaignLevelConfig.cs`, `CampaignFlow.cs`, `CampaignProgress.cs` | — |
| Composition | `CampaignMenuComposition.cs`, `OfflineCampaignAdapter.cs` | `OfflineSimulationDriver.cs`, `OfflineHudComposition.cs` |
| UI | `CampaignProgressStore.cs`, `CampaignSceneLoader.cs`, `CampaignMenuPresentation.cs`, `CampaignPresentation.cs` | `MainMenuController.cs`, `HudPresenter.cs`, `PlayerStatusView.cs`, `ReturnToMenuHotkey.cs` |
| EditMode (`Assets/Tests/EditMode/`) | `CampaignTestObjects.cs`, `CampaignFlowTests.cs`, `CampaignProgressTests.cs`, `CampaignMenuTests.cs` | `OfflineCompositionTests.cs` |
| Documentación | Este informe | — |

Sin cambios en Networking/Fusion, `.asmdef`, escenas, prefabs, `.asset`, `.meta`, paquetes, configuración del proyecto ni registros del coordinador.

## Decisiones técnicas

- `LevelId` es una identidad estable, separada del índice de build. `CampaignData` contiene una lista ordenada de configuraciones serializables: ID, nombre, ruta completa, final y habilitación. N4/N5 son identidades reservadas de la visión; su existencia en el enum no crea niveles, rutas ni cargas. Solo se avanza al siguiente elemento del catálogo; nunca se salta uno deshabilitado.
- `VictoryCountdownSeconds` parte de **5 s**. `RestartDuringCountdown` parte de **RestartsLevel**, con alternativa **Ignored**. Cambiar la postura sobre R durante el aviso solo requiere cambiar el asset; el snapshot transporta `CanRestart` para que el HUD retire también la indicación. La marca de final y la disponibilidad son datos del catálogo.
- `CampaignFlow` es puro, con Playing, VictoryCountdown, Loading, Unavailable y Final. Recibe la victoria confirmada al cierre del paso, después de derribo y `RetryHold`. R válida en Playing gana a una victoria nueva del mismo paso. Durante el aviso decide la política: RestartsLevel gana al vencimiento; Ignored permite el avance. Loading no admite otro reinicio. En Final/Unavailable R repite el nivel actual, sujeto a disponibilidad.
- Tiempo de aviso separado del cronómetro de misión. La duración viene del catálogo y el vencimiento del reloj de simulación; no se pausa con `Time.timeScale`. Abrir la salida por sí solo no confirma victoria. El HUD solo formatea snapshots y tiempo; mostrar cero no despacha ninguna carga.
- El flujo produce una intención consumible una vez, identificada por partida, época y operación. Rechaza pasos repetidos/anteriores, fallos de otra operación y callbacks tras cierre. Cada cambio/reinicio prepara una época nueva; el destino exige soltar R antes de admitir otra pulsación.
- Se valida disponibilidad al iniciar aviso, al vencerlo y al consumir la intención. El loader local vuelve a comprobar `Application.CanStreamedLevelBeLoaded` antes de `LoadSceneAsync`. Con N2 deshabilitado/ausente queda victoria estable con **«N2 aun no disponible en esta version»**; no comienza cuenta, no se carga otro mapa y no se concede N2.
- El driver conserva la decisión al final de FixedUpdate; `OfflineCampaignAdapter.Update` despacha cargas y persiste. La finalización de `AsyncOperation` no concede progreso. El destino consume el contexto solo si coinciden campaña, ID y ruta de escena; guarda al tener misión inicializada, jugador/entrada/motor y composición listos en la escena activa. Un error de carga solicita volver al menú con aviso; si el menú tampoco está en la build, conserva el mensaje de fallo y F10/R.
- `CampaignLaunch` conserva solamente un contexto por valor entre escenas; no persiste objetos de N1. Menú y F10 cancelan el buzón. El adaptador cierra el flujo al deshabilitarse y los callbacks validan identidad y consumo. Las raíces de escena deben recrearse al cargar, como en el flujo existente.
- Esquema local **`1|fracture|N2`**, clave **`fracture.campaign.progress.v1`**. No contiene poses, checkpoints, objetivos, físicas ni índices de build. El máximo se compara por orden del catálogo. Repetir o Nueva campaña no lo rebajan. Un ID conocido deshabilitado, sin escena o incluso omitido del catálogo conserva el dato y bloquea Continuar con explicación. Un registro corrupto/ID desconocido/campaña ajena cae a N1 sin escribir al leer. Un esquema futuro o fallo de lectura se conserva sin sobrescribir.
- `RecordArrival` solo cambia memoria; `Flush` escribe y llama Save fuera de simulación, solo si hay un nuevo máximo o primera llegada. Un fallo conserva el valor en la instancia, muestra «No se pudo guardar el progreso» y permite reintento explícito de Flush; el adaptador no reintenta cada frame. No se promete durabilidad ante corte de energía ni supervivencia de un fallo de escritura al destruir esa instancia.
- El almacén permite clave inyectable y el adaptador permite dobles de almacén/loader. Las entradas directas, `-fracture-individual`, `-fracture-scene`, laboratorio y bancos sin contexto de campaña mantienen la ruta anterior y no guardan progreso. El contexto solo nace al elegir campaña explícitamente desde el menú o mediante una inyección QA deliberada.
- UI solo referencia Contracts; por eso `ICampaignCatalog` expone valores y `CampaignMenuComposition` enlaza Missions con el controller antes de su Awake. No se añaden referencias a los asmdef. Los botones del controller usan la misma `CampaignMenuPresentation` que prueban los dobles. Cooperativo conserva su flujo existente hasta el bloque 2; Nueva/Continuar de este bloque son individuales.

## Montaje de Claude en el Editor

1. Importar los scripts y versionar cada `.cs` nuevo junto con su `.meta` antes de conectarlo. Revisar compilación/consola del proyecto completo.
2. Crear **un asset CampaignData** para esta campaña, ID `fracture`, aviso 5, política provisional RestartsLevel. Lista inicial: N1 «El Experimento», ruta real `Assets/00_Scenes/Campana/N1_Experimento.unity`, habilitado, no final; N2 «Campo Magnético», ruta prevista de N2, **deshabilitado**, no final. Puede declararse N3 deshabilitado y final; no inventar una escena disponible. Nunca marcar N1 final solo para ocultar la ausencia de N2.
3. En `Menu_Principal`, añadir `CampaignMenuComposition` al objeto del menú; asignar ese asset y `MainMenuController`. Debe estar habilitado antes del Awake del controller (orden -300 ya declarado). Sin esta composición el menú conserva Individual y sus rutas actuales.
4. En la raíz Offline de N1, añadir `OfflineCampaignAdapter` **al mismo GameObject que OfflineSimulationDriver**. Asignar CampaignData, LevelId N1 y nombre real del menú. El driver encuentra el adaptador; no añadirlo al laboratorio ni a bancos. No añadir el adaptador a la raíz Network.
5. Mantener `OfflineHudComposition` con su driver/HudPresenter y `PlayerStatusView` con el TMP_Text existente. El enlace de campaña se hace por eventos, sin campos nuevos del HUD que haya que asignar. Comprobar que el panel admite los mensajes más largos sin recorte.
6. Incluir Menu/N1 reales en el Build Profile. N2 sigue deshabilitado aunque haya una ruta escrita. Para probar transición real más adelante, crear e incluir el destino, montarle misión/jugador/composición y su adaptador con LevelId correcto; recién entonces habilitarlo en el catálogo.
7. En pruebas de persistencia usar `fracture.qa.campaign.<caso>` tanto en la composición del menú como en los adaptadores de todos los niveles del ensayo, o inyectar almacenes en memoria. No borrar ni manipular la clave de producción para QA. Para probar campaña se entra por Nueva/Continuar; `-fracture-scene` sigue siendo la ruta de regresión sin guardado.

## Evidencia y pruebas pendientes

- Revisión de AGENTS, GDD v1.0, MVP, checklist, progreso, decisiones, responsables y propuesta P-023/P-020; inspección de las referencias de los asmdef.
- Comprobación externa con Roslyn del SDK .NET 10.0.401, C# 9, referencias instaladas de Unity **6000.5.6f1**, bibliotecas de paquetes ya compiladas del proyecto y las dependencias declaradas: **Contracts, Missions, UI, Offline y todos los fuentes de EditMode compilan sin errores**. Salidas, respuestas del compilador y logs locales en `Temp/F5-08a-check/`. Hay avisos de APIs obsoletas ya empleadas por el proyecto. Esto no ejecuta el Editor, la importación Unity, el pipeline de build ni NUnit.
- Nuevas suites: confirmación de victoria, duración, ambas posturas de R y arbitraje límite, intención única, repetición/pasos obsoletos, indisponibilidad que cambia antes del despacho, final explícito, callbacks repetidos/obsoletos, máximo y esquema v1, claves QA, errores de almacenamiento, continuación bloqueada y recuperación del menú tras fallo. `OfflineCompositionTests` añade la ruta real driver→adaptador: sin carga/Save en FixedUpdate, una carga/Save en Update, R en el límite, liberación de R y ausencia de campaña en accesos directos. El fixture inyecta el enlace de escena; no acredita rutas ni activación de escenas reales.
- `git diff --check` sin errores. No se ejecutaron suites de Unity ni se afirma que pasen. Claude debe ejecutar **EditMode completo**, además de las suites/regresiones existentes que correspondan, y registrar sus resultados.
- QA mínimo pendiente: Nueva→N1→victoria sin N2, esperar >5 s sin carga, R repite, F10 y diez ciclos menú; guardado/reapertura del proceso; Continuar con nivel no incluido; dos políticas de R; R mantenida al cambiar/repetir; carga real a un destino temporal de QA con clave aislada; F10 durante carga y fallo de carga sin guardado de destino; laboratorio y bancos intactos. La prueba N1→N2 de producción depende de una escena N2 real y preparada.

## Riesgos y límites

- La activación de raíces, disponibilidad de escenas en la build y referencias serializadas solo pueden verificarse en Unity. Un destino mal montado no concede progreso, pero puede quedar sin campaña operativa: revisar consola y referencias, no dar la transición por validada solo porque cargó la escena.
- El buzón es local y de un solo consumo; **no** resuelve selección de composición ni supervivencia del runner Fusion. Este bloque no debe utilizarse para avanzar una sala viva.
- PlayerPrefs es local, sin nube ni protección contra edición. Ante un esquema futuro se juega sin sobrescribirlo. La política de producto sigue pendiente de aprobación junto con las demás A de P-023.
- El cierre/cancelación invalida callbacks del dominio; la carga nativa ya despachada no tiene cancelación física. F10 limpia el contexto y usa el retorno existente al menú; verificar esa combinación en la build, incluida una carga lenta.

## Bloque 2 — Diseño Fusion, sin implementar

1. **Propiedad de sesión.** Separar la raíz persistente del runner/gateway/callbacks/estado de campaña de las raíces de mundo, entrada y HUD de cada escena. `NetCampaignState` durable replica partida, nivel actual/destino, época, operación, fase y vencimiento en tick. Mantener la misma sala/PlayerRef; evitar dos gateways y cualquier raíz Offline activa en destino.
2. **Composición y arranque.** Extender la selección para que una sesión Fusion viva tenga prioridad aunque `SessionLaunch.PendingRole` ya se haya consumido. Nueva/Continuar del host eligen el nivel local; Unirse ignora su progreso y adopta el nivel autoritativo. Configurar la escena inicial en StartGameArgs y verificar la toma de la escena ya cargada. No migrar a GameMode.Single.
3. **Decisión y efectos.** Solo el host alimenta CampaignFlow después del cierre de misión/vida/reintentos del tick; clientes presentan snapshots. Traducir el reloj del runner al vencimiento compartido. Separar estado autoritativo confirmado y efectos externos: un marcador local de último tick no basta como garantía ante rollback. Despachar una vez por operación fuera de simulación; replicar la política/CanRestart que decidió el host.
4. **Carga de red.** Validar habilitación, ruta e índice real en la build antes de construir SceneRef. Solo la autoridad de escena ejecuta Runner.LoadScene; nunca SceneManager sobre una sala viva. Rechazar catálogos/protocolos incompatibles antes de cargar mediante token de conexión con firma del contenido incluido.
5. **Desenlace/enlace de mundo.** Cerrar admisión antes del aviso/carga/reinicio y cubrir conexiones en vuelo. Despawn y limpiar objetos/registros/suscripciones del mundo anterior. En OnSceneLoadDone reenlazar layout, inputs, física, misión, magnetismo y HUD; crear una vez el mundo y avatares de jugadores ya conectados, sin depender de otro OnPlayerJoined. Descartar referencias a N1.
6. **Época e input.** Añadir época del nivel a las muestras y validarla junto a LifeGeneration. Rechazar acciones/confirmaciones antiguas, exigir liberación de R tras llegada y mantener Loading sin reinicios. Probar ambos valores del enum del catálogo, peticiones desde cada rol y coincidencia exacta con el vencimiento.
7. **Llegada y fallos.** Host listo empieza sin esperar al compañero (D-029). Cada equipo guarda su propia llegada local tras enlazar escena y recibir estado/avatar del nivel/época autoritativos; desconectarse antes no concede destino. Cliente que sale no detiene al host; host que sale devuelve cliente al menú sin migración (D-014). Plazo de preparación propuesto 30 s y políticas de fallo deben quedar en datos, pendientes de A6; no están implementados aquí.
8. **Admisión y QA.** Reabrir solo con Playing y mundo host listo; entrada tardía al nivel vivo con objetivos/avatares correctos. Probar dos procesos/equipos, ausencia/fallo/carga lenta, incompatibilidad de build, reconexión manual, callbacks/input de otra época y diez ciclos sin runner ni suscripciones residuales. Reutilizar dominio y puerto de progreso; las pruebas offline no acreditan ninguna de estas garantías de red.

P-020 (objetivos genéricos) permanece fuera de este bloque; no se cambian los contratos de estabilizadores ni la condición de victoria existente.
