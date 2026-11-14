# F5-03 — N1 «El Experimento»: diseño base

Estado: **En revisión — No verificado en Unity**. Fecha: 2026-11-14. Rama: `codex/F5-N1-diseno`.
Base inspeccionada: `27a1e9df5e9b620c047a671bcd9152bb3cf89c3f`. Entregable autorizado: este diseño; sin C# ni cambios de Editor.
Dependencias documentadas: F4-06/F4-07 cerradas y respaldo conservado en PROGRESO; D-041 mantiene Offline + Fusion Host/Client.
Referencias: GDD v1.0 §§4.5–4.6, 7 y 9; MVP; CHECKLIST/PROGRESO/RESPONSABLES; DECISIONES D-011–D-018, D-023–D-026, D-028–D-030, D-032, D-034–D-036 y D-039–D-041; CAMPANA_F5 (N1/criterios comunes); F2-06_VERTICAL_SLICE; código de las siete áreas y YAML de `Mision_Laboratorio` (solo lectura).

## 1. Base y relación con el MVP

Claude **copia** `Assets/00_Scenes/Mision_Laboratorio.unity` a `Assets/00_Scenes/Campana/N1_Experimento.unity`, con GUID propio. El laboratorio original, sus conexiones y el respaldo del MVP se conservan. No escalar toda la jerarquía: recolocar módulos y ajustar volúmenes evita escalar jugadores, rayos y masas.
N1 amplía la arena a tres salas conectadas: aprender a apartar una caja, resolver una amenaza ambiental y estabilizar la instalación. Reutiliza cinco cajas (10/10/10/25/60 kg), un Centinela, dos estabilizadores, checkpoints, caída, salida y HUD/audio del MVP. La investigación se comunica con el aviso inicial y el laboratorio averiado; no exige leer registros.
Ruta principal viable en solitario con **empuje como única habilidad**, además de movimiento, salto y E. Gravedad disponible desde el inicio, solo como alternativa (D-032). Sin magnetismo, daño directo, puertas intermedias programadas ni mecanismos nuevos. Referencia de duración: 8–12 min; medir con el usuario, no alargar por repetición.
Las cantidades y medidas siguientes son referencias de montaje y balance, no requisitos rígidos; sí son obligatorias las reglas aprobadas y la ausencia de bloqueos en ambos modos.

### Conflicto con CAMPANA_F5 del 11-nov: inventario trazable

Prevalece D-039 §1. «Requiere» en el borrador anterior no demuestra que una pieza exista. Los nombres de escena siguientes son instancias del laboratorio, no prefabs inventados.

| Elemento solicitado o usado | Pieza concreta existente / NUEVO | Resolución para la base |
|---|---|---|
| Tres salas, jaulas, cobertura, rampa y miradores | Primitivas de `Entorno`, `Muro_Cobertura`, `Plataforma_Oeste`, `Rampa_Oeste` | Recolocar/duplicar módulos; jaulas decorativas sin lógica; ProBuilder solo si ya disponible |
| Cajas de distintos pesos | `Manipulables/Caja_Manipulable.prefab`, `Manipulables/Caja_Red.prefab`; `ManipulableBody`, `NetWorldLayout` | Conservar catálogo de cinco entradas y masas; todas admiten empuje/gravedad |
| Empuje y gravedad por objeto | `AbilityService`, `PushRules`, `ManipulableBody`; `AbilityData_Empuje/Gravedad` | Mismas reglas y datos en las dos composiciones |
| Placa de presión | **NUEVO**: no hay detector de peso ni estado de placa | Eliminar; función de progreso cubierta por estabilizador A con E, no por una placa disfrazada |
| Panel de impacto y su puerta | **NUEVO**: `ExitGate` no detecta impactos | Eliminar; enseñar impacto con caja contra Centinela, sin puerta adicional |
| Consola final con dependencia de terminal | **NUEVO** como regla/objetivo | Sustituir por estabilizador B (`Stabilizer` en `Estabilizador_Este`); no depende de texto |
| Tres terminales de registro (última obligatoria) | **NUEVO**: no hay lector ni progreso de registros | Ninguna terminal interactiva en la base; aviso `MissionBriefingView` existente |
| Dos estabilizadores y una salida | `Stabilizer`, `HoldActivation`, `MissionDirector`, `MissionSession`, `ExitGate`; instancias Oeste/Este/Salida | Exactamente A/B, E 1 s a ≤2,5 m y visión libre; orden libre; salida al activar ambos |
| Objetivos genéricos, más de dos | **NUEVO**: `MissionDirector.IsConfigured` exige dos; `MissionSnapshot` y `NetMissionState` tienen First/Second | No extender; neutralizar no es una condición de victoria |
| Centinelas: 2 en Z2 + 3 en Z3 | `Enemigos/Centinela.prefab` y `Enemigos/Centinela_Red.prefab`; **NUEVO** soporte de disposición/creación múltiple en red | Un Centinela en Z2; Z3 sin enemigo. `PlayerSyncCallbacks.SpawnWorld` crea uno y `NetWorldLayout` tiene una sola plantilla |
| Checkpoints y apariciones alternativas | `Checkpoint`, `MissionSession`, `CapsulePoseWorld`, `NetSpawnSelection`; Inicio/Norte, poses A/B/C | Reubicar dos checkpoints, con tres poses libres cada uno; progreso individual |
| Vacío, derribo y recuperación | `PlayerFallRules`, `PlayerLife`, `BodyRecovery`, `ManipulableData_Caja`, `Zona_Caida` | Volúmenes compartidos; retorno de cajas fuera de límites a origen libre |
| R checkpoint / reinicio | `RetryHold`, `OfflineSimulationDriver`, `NetLife`, `NetMissionWorld` | D-025/D-028 intactas; R individual no recupera por sí misma cajas atascadas |
| Balizas, fin de misión, menú y audio | `ObjectiveMarkerView`, `HudPresenter`, `PlayerStatusPresentation`, `MainMenuController`, `SessionDebugMenu`, `OfflineFeedbackAudio`, `NetFeedbackAudio` | Configuración existente; textos con estado además de color |
| Selector de composición | `ModeCompositionSelector`, `OfflineTargetComposition`, `NetPhysicsWorld` | Solo una raíz activa; geometría/misión comunes |
| Transición real N1→N2 y continuar campaña | **NUEVO**: `ExitGate` abre una barrera; `MissionSession` solo termina la misión | Cierre provisional existente hasta integración de campaña; propuesta P-023 |

## 2. Plano de montaje

Coordenadas en metros `(x;y;z)`, norte = +z; suelo principal y=0; cajas por centro y jugadores por pies. Huella de referencia: 24×56 m, altura libre ≥4 m. Z1 z=0–18; Z2 z=18–38; Z3 z=38–56. Conexiones a nivel del suelo, sin cargas de escena entre zonas.
Pasos normales de referencia ≥2,2 m; estrechamientos de cajas ~1,6 m y dintel ~2,6 m. Medir con **ambas cápsulas actuales**, sin unificarlas (D-041 §5). Ningún paso indispensable depende de saltar sobre un objeto flotante.

```text
                        N / +z
  +------------------------[SALIDA z54 -> N2]--+
  | Z3: CP1*       B z49 <- paso C3 <- rodeo E |
  |      cobertura     C3 z44       x8        |
  +--------- paso abierto z38 ---------------+
  | Z2: A z34      P3----P2     [VACIO]       |
  | rodeo O        | S  |      x6..10         |
  | x-9     C4     P0----P1     z27..33        |
  |            C2 z24                        |
  +--------- paso abierto z18 ---------------+
  | Z1: rodeo O -- C1 z12 -- paso principal   |
  |        C5 opcional        mirador         |
  |                 CP0 / apariciones A B C  |
  +-----------------------------------------+
  *CP1: refugio elevado; S: unico Centinela.
```

| Zona / pieza | Posición y tamaño de referencia | Uso y restricciones |
|---|---|---|
| Z1, vestíbulo | 24×18; cobertura/paneles caídos estáticos en torno a z8 | Entrada mirando +z; balizas marcan destinos, no revelan solución |
| CP0 inicial (ID 1) | Poses (-2;0;3), (2;0;3), (0;0;5), mirando +z | Zona segura inicial, separada de la patrulla por muros; ninguna caja nace sobre poses |
| C1, 10 kg, ~1 m de lado | (0;0,5;12) | Bloquea el paso central z11–14; ensanche receptor 4×4 al norte; acceso por detrás mediante rodeo |
| Rodeo oeste Z1 | x≈-8, z8–17, ancho ~2,5 m | Bucle con retorno a ambos lados de C1; evita que una caja encajada corte toda la misión |
| C5, 60 kg, ~2 m de lado | (7;1;10), nicho opcional 5×5 | Gravedad + empuje abre un acceso lateral al mirador; suelo continuo y retorno andando; nunca tapa la ruta principal |
| Z2, contención | 24×20; cobertura opaca entre rodeo oeste y arena | Paso al norte siempre accesible; «jaulas» no se cierran ni capturan automáticamente |
| C2, 10 kg, ~1 m de lado | (-1;0,5;24), frente a línea de tiro hacia z26 | Recurso de impacto, espacio para apuntar desde el sur y recolocarse por ambos lados |
| C4, 25 kg, ~1,5 m de lado | (-5;0,75;25), ensanche 5×5 | Recurso alternativo/combinación; no se exige moverla con empuje para terminar |
| S único | Inicio (0;0;28); P0(0;0;26)→P1(4;0;26)→P2(4;0;32)→P3(0;0;32)→P0 | Patrulla y persecución del MVP; no prometer que permanece en Z2 si persigue; NavMesh válido por Claude |
| Zona segura Z2 | Rodeo x≈-9, z22–35, pantallas opacas altas con giros | Cobertura de visión y distancia >2,5 m de patrulla; es evasión, no inmunidad si S logra acercarse |
| A, estabilizador ID 1 | (-6;0,9;34), suelo, área libre ~3×3 | Se llega por arena o rodeo; acceso con E sin cajas ni paredes en el rayo |
| Vacío Z2 | x6–10, z27–33; caída por debajo de y=-3, sin repisa que retenga cajas | Trigger de caída/neutralización; borde visible; paso oeste firme; fondo bajo el límite de recuperación |
| CP1 (reubica Norte, ID 2) | Poses (-9;0,8;40), (-7;0,8;40), (-8;0,8;42) | Refugio con pantalla opaca y plataforma sin enlace NavMesh desde arena; salto de ~0,8 m desde suelo firme; verificar acceso 1P/2P y seguridad |
| Z3, núcleo de pruebas | 24×18, z38–56; sin Centinela adicional | Consola decorativa no interactiva; B es el objetivo real; vuelta hacia A siempre posible |
| C3, 10 kg, ~1 m de lado | (0;0,5;44), paso central z43–46 | Ensanche receptor al norte, acceso por detrás; rodeo este x≈8, z41–51, ancho ~2,5 m |
| B, estabilizador ID 2 | (0;1;49), con suelo libre alrededor | Segundo estabilizador independiente; ningún terminal ni neutralización previa |
| Salida / volumen de victoria | Barrera z53; volumen centrado (0;1;54), ~4×2×2 | Sin hueco lateral para saltarse la barrera; rótulo «Salida hacia Campo Magnético (N2)» |

Volumen jugable de referencia: x=-12..12, z=0..56, y=-3..7. Compartirlo entre raycast/recuperación, driver Offline y `NetWorldLayout`. El umbral de caída del jugador sigue en datos (actual -1 m). Mantener máscaras/capas del MVP y no introducir suelo invisible sobre el vacío.
El catálogo C1/C2/C3/C4/C5 debe tener orden estable idéntico en las dos builds; poses de retorno separadas de checkpoints y objetivos. Las plantillas Offline quedan inactivas en red; el host crea los cuerpos con `CatalogId`.

## 3. Obstáculos, alternativas y recuperación

«Obligatorio» describe el obstáculo de la ruta principal; los rodeos son soluciones legítimas y no añaden condiciones al director. Todos pueden recorrerse con un operador, sin sincronización de dos personas.

| Obstáculo / condición | Solución principal con empuje | Alternativa viable 1P | Recuperación verificable |
|---|---|---|---|
| O1: paso de Z1 bloqueado por C1 | Empujar C1 hacia el ensanche norte y pasar; apuntado descendente usa D-023 | Gravedad + empuje para desplazarla al ensanche con menos rozamiento; o rodeo oeste sin habilidades | Si cae fuera, `BodyRecovery`; si encaja dentro, rodeo para empujar desde atrás; si no se libera, completar por rodeo |
| O2: atravesar contención y activar A con S activo | Lanzar C2 desde cerca contra S; confirmar impacto ambiental suficiente, luego E 1 s | Rodear por cobertura evitando S; o gravedad sobre S + empuje hacia vacío, secuencialmente | C2 perdida retorna a origen libre; si queda atascada se puede evadir a S, sin exigir neutralización; S neutralizado persiste tras derribo |
| O3: acceso central a B bloqueado por C3 | Empujar C3 al ensanche, acercarse a B y mantener E | Gravedad + empuje para apartar C3; o rodeo este y acceso al norte | Acceso a los dos lados de C3; caja perdida retorna; caja encajada no anula el rodeo ni la interacción con B |
| Cierre: abrir y atravesar salida | A+B activados; despejar cualquier caja arrastrada con empuje; caminar al volumen activo | Rodear la caja por el vestíbulo ancho, o apartarla con gravedad | B/A permanecen activos tras reaparecer; salida despejada por dos lados; R individual permite salir de un encierro físico |

No exigir empujar directamente al Centinela de 60 kg al vacío: D-023 conserva la dificultad de masas pesadas. C2 ligera es la solución de impacto sin gravedad; medir distancia/velocidad y corregir geometría, no alterar balance compartido del MVP. C4/C5 enseñan peso y combinaciones opcionales; no son llaves.
`BodyRecovery` solo detecta salida lateral o por debajo del volumen; por arriba cancela gravedad según datos. No detecta «atascado» dentro ni recupera porque el jugador pulse R corto. Retorna tras el retraso configurado (actual 1 s) **y con origen libre**; si alguien ocupa el origen, espera, sin superponer cuerpos.
Ensayar atasco adverso en cada estrechamiento y ambas caras de los estabilizadores. Si un rodeo también puede cerrarse sin acceso para despejarlo, ampliar geometría antes de aceptar el diseño. Ningún objeto único es indispensable: hasta recuperar cajas, los rodeos permiten terminar.
Derribo/vacío: reaparición individual en último checkpoint libre (o Inicio como respaldo), objetivos y neutralizado conservados, solo olvido de persecución del derribado; gracia existente sin protección del vacío. R soltada entre 1,5 y <4 s vuelve al checkpoint sin borrar progreso; R 4 s es el reinicio completo explícito de último recurso, que sí borra progreso.

## 4. Victoria y salida hacia N2

Se mantiene **D-017/D-024** en N1: exactamente A+B activos y un jugador **activo** dentro de salida; abrir no es ganar y no se espera al compañero. El orden sigue libre incluso al volver desde Z3 a A. No se comprueba Centinela, registros, cajas sobre placas ni consola final.
Así «victoria por nivel» del borrador se concreta para N1 con las condiciones existentes, sin generalizar contratos. D-039 posterior elimina los mecanismos que motivaban aquella extensión. Para N2/N3 harán falta diseños propios.
Hasta la transición prevista para el 27-nov, «hacia N2» es la orientación narrativa del umbral: al cruzarlo aparece el fin de misión existente, tiempo congelado y R para repetir; F10 vuelve al menú (en red mediante `SessionDebugMenu`, esperando cierre del runner). **No se carga una escena inexistente ni se finge progreso guardado.** N1 terminable al 20-nov no equivale a campaña completa.
Claude configura las rutas serializadas `_individualScene` y `_cooperativeScene` de `MainMenuController` hacia N1 en la rama/build de campaña; el menú sigue ofreciendo Solo/Crear/Unirse. Regresión del laboratorio por su escena y build de referencia separadas. No hace falta ahora un selector de niveles ni un botón «Continuar».
El cierre encadenado real y reanudar al comienzo del último nivel están comprometidos por D-039 §5, pero su implementación no existe aún: P-023 propone el detalle para el bloque de progresión, no lo incorpora a esta base.

## 5. Cooperativo y equivalencia (D-041)

- Offline usa sus conductores actuales. Fusion usa Host Mode de dos plazas: cliente solicita, host valida alcance/visión/recarga y aplica cada comando una vez; clientes reciben poses, objetivos, vida y estado de S. Nunca dos escritores de física, IA o HUD.
- Dos jugadores pueden empujar C2 al mismo tiempo: son **dos comandos válidos**, no un duplicado que deba descartarse; sumar en el host con límite de velocidad existente. Registrar Δv antes/después de cada aplicación y rechazar repeticiones del mismo comando. Empujes opuestos no deben duplicar impulso por predicción ni producir valores inválidos; no prometer orden idéntico ni ventaja garantizada.
- Entrada tardía: la misión comienza con el host; admitir mientras sigue activa, con uno o ambos estabilizadores activos y aún sin victoria. El recién llegado recibe objetivos, cajas, gravedad y neutralizado actuales, aparece en Inicio con pose alternativa, no en CP1; reconectar es jugador nuevo (D-029). Sin nuevas entradas durante victoria/reinicio.
- Cualquiera mantiene R 4 s o pulsa tras victoria: aviso compartido durante la espera, un solo reinicio global medido por host; restaura A/B, cajas, S y checkpoints de ambos. R corto sigue siendo individual (D-028). Probar ambas solicitudes simultáneas y tecla mantenida tras recarga.
- Cliente que sale: host continúa y puede terminar solo. Host que sale: cliente vuelve al menú con aviso, sin migración de host (D-014). Desconexión no exige conservar el checkpoint del que salió.
- Conservar las diferencias heredadas de D-041 §5 (cápsula, rayos de visión, gracia tras R completo, gravedad durante derribo/victoria y poses). Diseñar holguras para ambas y registrar diferencias; no convertirlas en una unificación implícita. Ninguna puede dejar una ruta obligatoria imposible.

## 6. Requisitos mínimos de implementación y pruebas EditMode previstas

Este encargo solo entrega diseño. Base jugable: **cero cambios de lógica C#**, cero objetivos nuevos. Claude monta, configura, hornea NavMesh y prueba. No cambiar assets compartidos para ajustar N1: si hace falta un dato específico, Claude crea copia para N1 y la conecta en ambos adaptadores.

| Trabajo posterior mínimo | Assembly afectado (archivo `.asmdef`) | EditMode que añadiría / conservaría |
|---|---|---|
| Montaje/rutas de menú/volúmenes/catálogo/patrulla/poses | Sin modificación de asmdef; consumidores `Fracture.Offline`, `Fracture.Networking.Fusion`, `Fracture.Missions` | En `Fracture.Tests.EditMode`: N1 tiene dos IDs únicos, cinco masas/entradas coincidentes, una plantilla S, referencias de volumen/caída coherentes y raíces inactivas; conservar pruebas del laboratorio |
| Instrumentación optativa del arnés, extraída por separado de D-038 | `Fracture.Contracts`, `Fracture.Gameplay`, `Fracture.Offline`, `Fracture.Networking.Fusion`; QA hoy compila en `Assembly-CSharp` sin asmdef propio | En `Fracture.Tests.EditMode`: muestreo repetido no duplica flancos; reloj por época; guion no arrastra R; observador ausente no cambia entrada; limpiar suscripciones al cambiar escena |
| CSV/comparador y guiones de recorrido/carga N1 | QA `Assembly-CSharp`; herramientas PowerShell sin asmdef | Reusar `EquivalenceInputTests/EquivalenceSequenceTests` adaptados; pruebas de herramienta para CSV incompleto/NaN/roles erróneos/duplicados; no cuentan como recorrido Unity |

Los tests actuales usan reflexión donde no referencian Fusion/Offline; no añadir dependencia de producción desde UI/Missions hacia Networking para facilitar QA. El assembly de pruebas `Fracture.Tests.Networking` conserva reconciliación pura. Cobertura de autoridad física, NavMesh, conexiones y dos procesos requiere Play/build, no se certifica con EditMode.

### Arnés D-041: integrar por piezas, no fusionar la rama Single

Inspección de `codex/D038-single` HEAD `f60bbce695e0c68d0f32b6fb043fb265a9f617f9`: `Assets/01_Scripts/QA` y `tools/Compare-Equiv.ps1` **no están en esta base**. Requieren revisión e importación/prueba propia de Claude.
Integrar ya lo reutilizable: `SimulationInstrumentation`/puerto de entrada optativo y observación de entrada consumida; idempotencia de `EquivalenceInputSequence`; `EquivalenceCsv`, `EquivalenceContactProbe` y observación por tick del adaptador Fusion. Mantenerlos apagados en juego normal y sin logs por frame durante medición de FPS.
Adaptar `EquivalenceWorld` a Offline/Host/Cliente: actualmente su rama de red exige `GameMode.Single` y autoridad local de estado. Un cliente no debe leer dominios privados del host ni escribir estado replicado; tomar su presentación/snapshot y correlacionar con el registro autoritativo por tick/época/CatalogId.
Adaptar `Compare-Equiv.ps1`: hoy exige etiquetas Offline/Single, tres repeticiones, reglas M1–M9 y valores esperados del laboratorio. Conservar validación de CSV, tolerancias declaradas y estados PASA/FALLA/CONOCIDA/SIN EVIDENCIA; añadir pares Offline↔Host y Host↔Cliente y casos N1. No renombrar CSV de Host a «Single» para hacerlo pasar.
Esperar: `IndividualLaunch`, `GameMode.Single`, cambios de menú/ciclos propios de la migración y retirada de Offline. `EquivalenceRunner` completo tampoco sirve sin adaptar: crea suelos, teletransporta y prepara velocidades para microcasos; conservar esos montajes **solo como ensayos aislados**, nunca evidencia de recorrido continuo. Dejar perfiles N2/N3 para sus escenas, sin aplazar las ventanas b/c de N1.

## 7. Plan de pruebas F5-1.e/f/g

Claude ejecuta y conserva commit/build/hash, configuración efectiva, guion, entrada consumida, tiempos de simulación, eventos, estados, posiciones/velocidades y logs en `docs/QA/F5/N1/`. Repetir microcasos tres veces desde estado limpio; recorridos en cada variante y rol indicado. Timeout, aborto o dato ausente = SIN EVIDENCIA, nunca PASA.
Arnés de recorrido al estilo F2-06/F3-08: WASD/giro/salto/clic/E/R por el camino normal de entrada, con comprobaciones por hitos, sin teletransportes, fuerzas inyectadas, activación directa ni `-fracture-nosentinel`. Preparaciones artificiales solo en pruebas aisladas identificadas. En 2P usar dos procesos con guion local distinto por rol; reutilizar lanzador/comparador de F3-08 además del adaptador de equivalencia. El recorrido completo necesita guion nuevo, no basta `-autowalk`.

| Caso | 1P Offline / 2P Host+Cliente | Aceptación observable |
|---|---|---|
| T1 ruta principal solo empuje | Menú→Z1→A→B→salida; en 2P alternar quién resuelve y quién cruza | C1/C3 despejadas, C2 neutraliza por Impact, cero usos de gravedad, victoria en ambos observadores |
| T2 evasión y orden libre | Rodeos, S activo; visitar B antes de A; repetir en 2P | Dos objetivos por E y salida alcanzable, sin exigir muerte de S ni compañero presente |
| T3 variantes con gravedad | Gravedad+empuje con C1/C3 y C4/C5, alternativa de S al vacío; ambos roles | Cada alternativa funciona secuencialmente en 1P; expira/restaura sin alterar gravedad global; caída de S registrada como Fall |
| T4 recuperación | Expulsar C1/C2/C3 con habilidades; origen libre/ocupado; atascar una dentro, también C4/C5 | Retorno único cuando origen queda libre; velocidades/efectos restaurados; rodeos permiten continuar sin esperar objeto |
| T5 derribo/checkpoints | Caída y captura antes/después de A; CP1 y poses ocupadas; S ya neutralizado | Progreso conservado, checkpoint individual, poses alternativas/fallback seguro; sin redetección durante gracia; vacío sigue derribando |
| T6 R | Corta (<1,5 s), soltar a ~2 s, mantener ≥4 s y pulsar tras victoria; en 2P pedir por host/cliente/ambos | Solo retorno individual en R intermedia; reinicio global único con aviso, A/B a cero, S/cajas iniciales, sin R arrastrada |
| T7 entrada tardía | Host avanza solo; cliente entra con A, con A+B sin salida y con S neutralizado/gravedad activa | Convergencia al estado actual, aparición inicial libre; rechazo al unirse durante victoria/reinicio; reentrada no conserva CP1 |
| T8 desconexión | Sale cliente a mitad de encuentro; otro ensayo sale host | Host restante termina sin compañero; cliente pierde host y vuelve a menú con aviso; cierre sin duplicados |
| T9 empuje común | Dos disparos sobre C2 mismo tick/aproximados/opuestos, ambos roles | Dos aplicaciones si son dos comandos válidos, ninguna por duplicado; límite de velocidad; pose final host/cliente converge |
| T10 bordes de victoria | 0/1/2 objetivos, activo/derribado, dentro antes de abrir, derribo/R en el mismo tick | Sin victoria prematura ni múltiple; un activo basta; reloj detenido y acciones bloqueadas; registrar orden heredado de cada composición |
| T11 regresión MVP | `Mision_Laboratorio` Offline y 2P; menú, ambas habilidades, S, E, caída, R, entrada tardía y victoria | Misma escena original y pruebas existentes pasan; suite EditMode completa/XML y cero errores bloqueantes; repetir tras cada cambio de simulación |
| T12 carga real en ejecutable (D-040) | Ventana a: recorrido; b: alternar empuje/gravedad; c: expulsión/recuperación y derribo; Offline/Host/Cliente | Tres ventanas de referencia 60 s con foco por rol, CSV de frame y eventos de carga; FPS/p95, pausas/errores y RTT informados; b/c realmente consumen acciones y registran sus efectos |

Para T9 comparar impulsos antes del siguiente paso físico y estado replicado tras asentarse, sin exigir trayectorias idénticas. Para b/c medir roles por separado con foco y carga comparable; una captura sin entrada efectiva no cubre la ventana. No heredar el 110 % de D-038 como umbral de N1: era aceptación de migración, no un requisito de campaña; D-040 no fija un umbral de FPS de campaña. Definir cualquier umbral nuevo antes de medir, con aprobación.
F5-1.g requiere revisión de los cambios, referencias válidas, consola/log limpios, matriz sin bloqueo permanente, todos los recorridos obligatorios en los dos modos, comparación separada de diferencias conocidas y regresión MVP. Usuario: prueba sin guía de soluciones en 1P y 2P en dos laptops; medir orientación, duración, dudas y sensación de control. Dos procesos locales no sustituyen esta validación.

## 8. Desglose F5-1.a–g y control del 20-nov

| ID | Entregable / responsable | Dependencia | Criterio verificable |
|---|---|---|---|
| F5-1.a | Escena derivada y tres zonas — Claude; diseño/revisión Codex | F4-07, revisión de este diseño | Ruta física Inicio→salida en copia con GUID propio; laboratorio sin diff |
| F5-1.b | Cinco cajas y ambas habilidades configuradas — Claude; revisión Codex | a | Ruta principal 1P solo empuje; gravedad accesible como alternativa; datos coinciden entre composiciones |
| F5-1.c | A/B, checkpoints, recuperación y cierre provisional — Claude; revisión Codex | a/b | E 1 s, salida solo A+B, tres poses por checkpoint, rodeos y recuperación T4/T6 sin bloqueos |
| F5-1.d | Centinela, patrulla/zonas y encuentro de impacto — Claude; revisión Codex | b/c | T1/T2 y alternativas T3 viables en 1P; neutralización ambiental persistente en 2P |
| F5-1.e | Arnés optativo adaptado y evidencia individual — Codex código/pruebas en futura asignación; Claude ejecuta | c/d, extracción revisada D-041 | T1–T6/T10 Offline y T11; recorrido continuo, sin resultados forzados |
| F5-1.f | Evidencia Fusion 2P — Claude ejecuta; Codex revisa/adapta arnés; usuario dos laptops | e, composición/catálogo comunes | T1–T10 pertinentes con host/cliente, entrada tardía, reinicio por cualquiera y D-014 |
| F5-1.g | Acta breve/paquete y validación — Claude integra/registra; Codex revisa; usuario juega | e/f, T11/T12 | N1 terminable en ambos modos, carga b/c medida, pruebas sin pendientes bloqueantes; no declarar transición N2 completada |

Estimación de trabajo, no promesa: Claude ~2 jornadas a–d + ~2 e–g/build/defectos, en paralelo. Codex ~0,5 diseño + ~0,5 revisión/integración QA + ~1 adaptación de arnés/soporte de pruebas; reservar **~3 jornadas** para prototipo de magnetismo D-036 §4/D-039 §2 (cajas, anclaje, un mecanismo, ambos signos, dos cargas por signo, lógica compartida y adaptadores Offline/Fusion). Total Codex ~5 jornadas más margen de defectos hasta el 20-nov; presupuesto ajustado.
Secuencia objetivo: 14–16 diseño/montaje y extracción mínima QA; 16–18 recorridos/recuperación/red mientras Codex desarrolla magnetismo; 19–20 regresión/carga, usuario y control. Máximo dos bloques pendientes de integrar (D-027); integrar y revisar unidades pequeñas. No iniciar aquí código de magnetismo sin su delegación propia.
Cabe antes del 20-nov **N1 compacto terminable con final provisional y prototipo magnético acotado**, condicionado a pruebas observadas. No presupuestar nuevos mecanismos, cinco S, lector de registros ni transición/guardado real para ese control. El bloque 21–27 conecta N1→N2 y progreso; si e/f/g no pasan, Claude informa lo abierto y aplica recortes, sin llamarlo terminado.

## 9. Decisiones o reglas nuevas propuestas

IDs **provisionales locales**, sin aprobación ni incorporación a la base. Costes orientativos incluyen implementación/prueba en las dos composiciones; revisar al asignar. Las posturas de Claude y del usuario siguen pendientes (D-015/D-039).

| ID | Propuesta y motivo | Riesgo | Coste estimado | Postura |
|---|---|---|---|---|
| P-020 | Objetivos genéricos en lugar de First/Second, para N2/N3 | Cambiar Contracts/Missions/red/HUD y compatibilidad de entrada tardía/reinicio | 1–2 jornadas + regresión | Posponer hasta diseño N2; N1 no lo necesita |
| P-021 | Lector de tres terminales con texto persistente; discutir aparte si alguna lectura sería obligatoria | UI/entrada/replicación/progreso; una condición de victoria nueva exige aprobación | 1–2 jornadas | No para N1 base; preferir narrativa en aviso y entorno |
| P-022 | Placa de presión y panel de impacto, con estado de puerta | Dos mecanismos nuevos, poses perdidas y autoridad/late join/reset; contradicen D-039 §1 sin excepción aprobada | 2–3 jornadas conjuntas como mínimo | Rechazar para N1 de esta entrega |
| P-023 | Detallar transición comprometida: tras victoria N1, avance común decidido por host y carga de N2; Offline equivalente; progreso al inicio del último nivel | Sesión/carga/reentrada y R tras victoria; decidir aviso/tiempo de transición y quién conserva progreso | 1–2 jornadas, bloque 21–27 | A favor del mínimo de D-039 §5; definir reglas y aprobar antes de implementarlas; nunca cargar N2 ausente |
| P-024 | Ampliar a cinco Centinelas y asignar patrullas/identidad por instancia | Red solo configura/crea uno; interferencia de persecución, recuperación y rendimiento | 1–2 jornadas + balance/pruebas | No para base; variedad espacial con un S es suficiente; no confundir con enemigos nuevos de campaña |

## 10. Riesgos y recorte

Prioridad local: holguras entre cápsulas y rayos heredados; impacto C2 que no alcance umbral; cajas acumuladas en accesos; origen de recuperación ocupado; checkpoint bajo persecución; entrada tardía con estado antiguo; arnés de microcasos tomado por recorrido. Resolver con geometría, configuración y evidencia antes de añadir sistemas.
Orden D-039 §9: Blender/decoración/música adicional → salas/encuentros opcionales (aquí mirador C5 y expansión ornamental) → enemigos nuevos de campaña (no se introducen en N1) → mecanismos nuevos (ya fuera de base) → repeticiones del jefe (N1 no tiene jefe; dos fases NEXUS se conservan). No eliminar una alternativa que sea la recuperación de un atasco; recortar espacio opcional, no seguridad.
No se recortan pruebas, recuperación, 1P/2P, cuatro habilidades de campaña, combinación obligatoria gravedad+magnetismo de N2 ni NEXUS/desenlace. Si el mínimo no cabe, Claude presenta al usuario fecha/alcance a renegociar. Este documento no aprueba ese cambio ni certifica Unity.

## 11. Revisión de Claude (2026-11-14)

Postura de Claude escrita antes de leer este diseño; coincide en: base con 2 estabilizadores + salida (D-017), placa/panel/consola/terminales fuera (D-039 §1), sin transición falsa a N2, arnés D-041 por piezas. Hallazgos:
1. **Centinelas (P-024), diferencia de postura.** Verificado: Fusion crea un único Centinela (`PlayerSyncCallbacks` + `NetWorldLayout._sentinelTemplate`). Claude prefiere 2 (Z2 y Z3) para que Z3 no quede sin amenaza y el nivel enseñe en escalada; coste estimado ~1 jornada de Codex (lista de plantillas en `NetWorldLayout`/`SpawnWorld` y en el driver Offline, con pruebas), sin regla nueva de juego. Codex: base con uno. Decide el usuario.
2. **Menú.** Redirigir `_individualScene`/`_cooperativeScene` a N1 saca el laboratorio del menú en la build de campaña; aceptable si la regresión del MVP carga `Mision_Laboratorio` directamente (T11) y el .zip de respaldo sigue siendo la entrega mínima. Se registra al integrar.
3. **NavMesh.** La copia de escena no debe compartir `Mision_Laboratorio/NavMesh-Entorno.asset`: hornear un NavMesh propio en `Campana/N1_Experimento/` y comprobar con `git diff` que el asset del laboratorio no cambia.
4. **P-020 (objetivos genéricos)** se decide con el diseño de N2, no ahora; P-021 y P-022 rechazadas para N1; P-023 va al bloque 21–27-nov.
Resultado: **diseño aprobado por Claude como base** con los hallazgos 2–3 incorporados al montaje; el punto 1 queda pendiente del usuario.
