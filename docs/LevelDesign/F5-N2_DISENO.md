# F5-04 — N2 «Campo Magnético»: diseño base

Estado: **En revisión — No verificado en Unity**. Fecha: 2026-11-19. Rama: `codex/F5-N2-viento-diseno`.
Base inspeccionada: `915cf80d301366784b59b9bc14948cf2559955c2`. Encargo: diseño documental; sin C#, Editor ni commit.
Dependencias: F4-06/F4-07 cerradas; F5-1.a–h y F5-MAG completados según registros del 19-nov. Transición/progreso F5-08.a y detalle P-023 pendientes; no se declara F5-03 cerrado por tener N1 jugable.
Referencias: GDD v1.0 (solo lectura); MVP/CHECKLIST/PROGRESO/RESPONSABLES; DECISIONES D-035, D-036 **completa**, D-039 y D-041; GDD_v1.1_CAMBIOS; CAMPANA_F5 (N2/N3); P-017; formato F5-N1_DISENO. Código F5-MAG y YAML de `Pruebas/Sandbox_Magnetismo` y `Campana/N1_Experimento`, inspeccionados sin Editor.

## 1. Base y relación con el MVP

Objetivo: estabilizar la fundición y abrir el acceso al núcleo mediante relaciones magnéticas. Recorrido patio de clasificación → ensamblaje → generador; referencia 8–12 min, por medir. Empuje y gravedad siguen disponibles; **un encuentro de gravedad + magnetismo es obligatorio**, también para quien juega solo. Sin viento en N2.
Claude crea `Assets/00_Scenes/Campana/N2_CampoMagnetico.unity` copiando N1, con GUID y NavMesh propios. Reutiliza su huella 24×56 m, salas z=0–18/18–38/38–56, dos Centinelas y sistemas comunes. Recolocar primitivas; no escalar las raíces de simulación. No modificar N1, laboratorio ni banco.
Identidad: suelo industrial gris, metal manipulable con silueta y signo, anclaje fijo con rótulo propio; naranja para bordes. Paneles y conductos decorativos no tienen componentes de habilidad. Narrativa por aviso inicial y señalización, sin terminales obligatorias.

| Elemento | Base concreta inspeccionada | Uso / diferencia necesaria |
|---|---|---|
| Geometría y dos Centinelas | N1: `Suelo_Z1/Z3`, suelos Z2, `Z1Z2_*`, `Z2Z3_*`, `Refugio_CP1`, `Centinela`/`Centinela_Z3` | D-042 ya tiene soporte múltiple Offline/Fusion; reubicar patrullas, no inventar enemigo |
| Cinco cajas | N1 y banco: tres de 10 kg, una de 25 y una de 60 | Prefabs magnéticos del banco para ambas composiciones; mismo orden de catálogo |
| Magnetismo | `MagnetismRules/Simulation`, `MagnetismSceneConfig`, `MagnetismBody/Anchor` | Una configuración, un anclaje y un mundo de equipo; activar solo en N2/banco |
| Mecanismo único | Banco: `Compuerta_MAG` + `MagnetismMechanism`, un panel que sube 3 m | Reutilizar captura→apertura y cierre seguro; **añadir criterio local N2-R1**, no grúa/rieles/cerradura |
| Recuperación | `BodyRecovery`, reinicio magnético y `MagnetismPoseSafety` | Límites espaciales + Backspace para atascos interiores; poses libres obligatorias |
| Objetivos y salida | `MissionDirector`, `Stabilizer`, snapshots First/Second, `ExitGate` | Dos estabilizadores y salida; **N2 no necesita P-020** si la combinación se exige en el mecanismo |
| Entrada/HUD/red | `OfflineMagnetismComposition`, `NetMagnetismWorld/Body/Presentation`, `MagnetismHudView/SignView` | Conectar piezas del banco a la copia de N1; N1 por sí sola no habilita magnetismo |
| Campaña | F5-08.a / P-023 | Transiciones N1→N2→N3 y reanudar al inicio del nivel requieren integración propia |

Balance existente del banco: disparo 10 m, radio 8 m, fuerza por pareja 300 N con caída lineal, acumulada ≤450 N, velocidad ≤6 m/s; captura a ≤0,65 m y ≤6 m/s con pose libre. Anclaje positivo inmutable, fuera del cupo; dos cargas por signo en cajas **compartidas**, persistentes (`ExpiresTick=0`), sin sustitución automática. No activar los 12 s alternativos del asset.
Controles existentes: 1 empuje, 2 gravedad, 3 magnetismo +, 4 magnetismo −; clic izquierdo aplica, derecho retira la carga apuntada y Backspace reinicia magnetismo mientras está seleccionado. E y R conservan su función.

## 2. Plano de montaje

Metros `(x;y;z)`, +z hacia N3; suelo y=0, cajas por centro, jugadores por pies. Conservar paredes exteriores N1 x=±12, z=0/56, altura 6 m; añadir techo sólido continuo a y=6 y sellar encuentros con paredes/tabique para impedir rodeo exterior o por apilamientos. Pasos ≥2,5 m y áreas de operación ≥4×4 m; comprobar ambas cápsulas heredadas de D-041.

```text
                         N / +z
  +------------------ SALIDA z54 → N3 --------+
  | Z3: refugio / B z49 / S2 / cobertura       |
  |      retorno firme a compuerta            |
  +=========== G z38 / SIN RODEO =============+
  | Z2: A z23   CP1   H+ z34,5                 |
  |     refugio     M4↑     M5← apoyo alto     |
  |     S1 / M3           foso este acotado    |
  +----------- conexiones abiertas z18 -------+
  | Z1: M1 + / M2 −; espacio de ensayo         |
  |             CP0 / Inicio A B C            |
  +------------------------------------------+
```

| Zona / pieza | Montaje de referencia | Función / condición |
|---|---|---|
| Z1, clasificación | 24×18 m; retirar el estrechamiento `Z1_Paso_*` | Ensayo sin amenaza: atraer M1/M2, cambiar signos y repeler; salida siempre accesible |
| CP0, inicial ID 1 | Poses (-2;0;3), (2;0;3), (0;0;5) | Entrada tardía aquí; pantalla opaca hacia Z2 y espacio libre |
| M1/M2, 10 kg, lado 1 m | (-2;0,5;10), (2;0,5;10) | Enseñanza entre cajas sin segundo anclaje; también reservas transportables |
| Z2, ensamblaje | z18–38; ampliar conexión oeste; suelo principal continuo | Zona de operación y rutas a ambos lados de las cajas; ningún jugador viaja sobre ellas |
| A / First, ID 1 | (-6;0,9;23), área libre 3×3 m | «Estabilizador de ensamblaje», E según MVP; accesible antes del mecanismo |
| CP1, ID 2 | Poses (-9;0;24), (-7;0;24), (-8;0;26) | Refugio tras dos pantallas; acceso fijo, sin NavMesh enemigo; tres poses fuera del trabajo de cajas |
| S1, Centinela existente | Inicio (2;0;25); patrulla (1;0;23)→(5;0;23)→(5;0;28)→(1;0;28) | Cobertura permite evadir; M3 permite impacto ambiental; no exigir neutralización |
| M3, 10 kg, lado 1 m | (-1;0,5;25) | Recurso ambiental y reserva para el receptor; no es una llave única |
| Foso, reutiliza Z2 | x8–10, z28–32; fondo bajo límite de recuperación | Peligro optativo; paso firme oeste ≥3 m y borde visible; sin piezas necesarias dentro |
| H+, único anclaje | (0;2,8;34,5); imán visual detrás, sin sólido en el destino | Posición de **centro** capturado; hueco libre para caja de 2 m y su rotación, no un imán sólido ocupando esa pose |
| M4, 25 kg, lado 1,5 m | (0;1,15;33), sobre apoyo fijo de y=0,4 | Solución inferior: suspensión + atracción hacia H; espacio para reajustar por ambos flancos |
| M5, 60 kg, lado 2 m | (3;2,5;34,5), apoyo estático con cara superior y=1,5 | Solución lateral elevada; soporte ≥2,4×3 m, borde abierto hacia H; rampa fija de servicio, nunca plataforma levitante |
| Apoyos del receptor | Bandeja fija bajo H con cara superior y=0,4, fondo ≥3 m; accesos laterales | Sostiene M4 al inicio y cualquier caja liberada; separación a caja capturada ≥1,4 m; no tapa su desplazamiento ni la visión |
| Puesto seguro de operación | (-4;0;33), plataforma firme 4×4 con pantalla al sur | H/M4/M5 visibles a <10 m; permite cambiar 2→4 sin correr ni exponerse a S1 |
| G, único mecanismo | Paso centrado x0, z38, ancho ≥3 m; panel alto ~2,8 m, apertura +3 m | Tabique de lado a lado y techo fijo del paso; reservar bolsillo de apertura; sin rodeo hacia Z3 ni salto por encima |
| Z3, generador | z38–56; quitar barrera `Z3_Paso_*` de N1 | Retorno libre hasta G; cobertura contra S2, sin segundo puzzle |
| Refugio Z3, sin checkpoint | (-8;0;42), suelo fijo y pantalla opaca | Conserva CP1 al sur como retorno con R individual si G se cierra; no crear checkpoint que encierre al jugador al norte |
| S2, Centinela existente | Inicio (3;0;47); patrulla (2;0;45)→(6;0;45)→(6;0;49)→(2;0;49) | Evasión por oeste o caja lanzada; no detecta CP2 a través de paredes |
| B / Second, ID 2 | (-3;0,9;49), tras G, suelo continuo | «Estabilizador del generador»; muros opacos impiden E desde el lado sur |
| Salida | Barrera z53, volumen (0;1;54) de ~4×2×2 | Salida MVP solo con A+B; sin paso lateral; transición real a N3 depende de F5-08.a |

Volumen común propuesto x=-12..12, z=0..56, y=-3..7; configurar volumen, caída, catálogo y poses iguales en Offline/NetWorldLayout. No compartir NavMesh con N1. Ajustar apoyos/altura del receptor antes que alterar datos comunes: gravedad actual dura 5 s, ascenso máximo 0,5 m/s para 25 kg y ~0,21 m/s para 60 kg.

## 3. Obstáculos, alternativas y recuperación

### Encuentro obligatorio: alimentar el receptor suspendiendo una pieza

**Limitación real:** el banco captura cualquier caja opuesta, incluso sin gravedad. Elevar el anclaje no garantiza la combinación: una caja ligera, apilamientos o varios empujes pueden resolverla. Por eso este diseño depende de **N2-R1**, una extensión pequeña pendiente de aprobación, no de prometer que la geometría basta.
**N2-R1 recomendada:** el receptor de N2 solo inicia captura cuando la **misma pieza** tiene carga opuesta y gravedad alterada vigente en ese paso, además de distancia, velocidad y pose libre existentes. Consultar la muestra autoritativa **antes** de hacerla cinemática; el siguiente paso restaura gravedad en cuerpos cinemáticos. Una captura válida se mantiene sin exigir reaplicar gravedad; retirada/cambio de signo/reinicio la libera como ahora. Criterio configurable, desactivado en el banco original.
La compuerta se abre únicamente por esa captura válida. No hay contador de poderes usados ni requisito de quién los lanzó. Sin magnetismo no hay captura; sin gravedad el receptor informa «Suspende la pieza con Gravedad». No se exige que A esté activo para capturar: el orden de A/B sigue libre.

| Obstáculo | Solución 1P principal | Otra solución 1P / cooperación opcional |
|---|---|---|
| Aprender polaridad en Z1 | 3 + clic sobre M1; 4 + clic sobre M2: se atraen | Mismo signo en ambas: repulsión; retirar con derecho y repetir. Ninguna asignación exclusiva por jugador |
| Llegar a A / operar en Z2 | Evadir S1 con cobertura, activar A y usar puesto seguro | Lanzar M3 contra S1 o gravedad+empuje hacia foso; magnetismo mueve cajas, no neutraliza directamente al robot |
| **C1 obligatoria, vía inferior** | M4 alineada bajo H: 2 + clic gravedad; 4 + clic carga negativa; esperar atracción/captura | Un jugador hace ambas acciones secuenciales. Reaplicar gravedad si se demora; no mantener dos teclas ni dos operadores |
| **C1 obligatoria, vía lateral** | Desde puesto lateral, gravedad y carga negativa a M5 sobre apoyo alto; atraída horizontalmente hacia H | Trayectoria y masa distintas, sin elevarla desde suelo. Puede prepararse con empuje; despejar antes M4. Reserva: transportar M1/M2 al área y suspenderlas también |
| C1 en 2P | Uno prepara/alinea y aplica gravedad; otro carga; cualquiera puede hacerlo todo | Papeles intercambiables; repulsión entre cajas como ayuda optativa, dentro del cupo; ninguna solución depende de sincronía exacta |
| B y salida | Evadir S2, E sobre B, A+B y un jugador activo en salida | Impacto/caída ambiental sobre S2; volver por A si se omitió. No exigir neutralizar a los dos |

Las dos vías del receptor son **diseño para validar**, no resultados observados. Medir margen ≥2 s antes de vencer gravedad tras el cambio de habilidad; acercar apoyos si falta margen, y permitir refrescar gravedad sin recargo especial. Solo aceptar C1 cuando T1/T2 demuestren ambas vías secuenciales en Offline y por cada rol Fusion.
Captura/compuerta nunca sirven de suelo para jugadores. El cierre del panel ocupado permanece pendiente (`GateClosePending`); dejar suelo firme y refugio a ambos lados. Si alguien queda en Z3 tras liberar la pieza, puede activar B y salir si A ya está activo; si omitió A, R individual lo devuelve a CP1 al sur, conserva B y permite rehacer la captura. Por eso no se añade checkpoint al norte de G. Probar este retorno; no depender de atravesar paredes ni borrar objetivos.
Objetos fuera de límites: BodyRecovery espera retraso/origen libre; no detecta atasco interior. Atasco, piezas arrastradas lejos o cupo malgastado: Backspace con magnetismo restaura **todas las piezas magnéticas** a sus orígenes, vacía cargas y libera mecanismo. No borra A/B, checkpoints ni neutralizados; esta separación ya existe en el banco.
Si un origen está ocupado, `RecoveryPending` espera y avisa; dejarlo libre desbloquea. Separar cada origen de checkpoints, receptores, patrullas y panel; rampa y pasillos permiten salir del área sin mover cajas. R corto solo devuelve al jugador; R completo es último recurso y borra progreso del nivel.

## 4. Victoria y salida hacia N3

Recomendación para **P-020: posponer objetivos genéricos en N2**. Mantener exactamente A/First y B/Second, E 1 s a ≤2,5 m y visión libre, y A+B más un jugador activo en salida (D-017/D-024). La combinación es obligatoria porque G separa físicamente B de la entrada; no añadir tercer objetivo ni condición «Centinelas neutralizados».
G es el mecanismo magnético; la barrera final es `ExitGate` existente. No confundir `MechanismActive`, panel aún abierto por seguridad y victoria. La prueba de imposibilidad sin gravedad debe incluir cajas ligeras, apilamientos, E a través del tabique y entrada tardía; no crear aparición/checkpoint inicial tras la compuerta.
D-039 exige N1→N2→N3 autoritativo y reanudar al inicio del último nivel. F5-08.a/P-023 aún deben fijar aviso, R tras victoria y dueño del progreso. Hasta integrarlo, fin de misión provisional identificado; no declarar campaña completa ni cargar N3 ausente. Esta decisión de P-020 **no resuelve objetivos/fases de N3**.

## 5. Cooperativo y equivalencia (D-041)

- Un mundo magnético por escena/equipo y un escritor físico: Offline o host Fusion. Cliente envía intención; host consulta rayo, valida vida/época, resuelve comandos y aplica fuerzas una vez; parejas calculadas una vez.
- Dos cargas por signo para todo el equipo; el anclaje no consume plaza. Cualquiera usa ambos signos y retira cargas ajenas; el host conserva orden estable del banco y rechazos con aviso. Sin nuevos cupos por jugador.
- Replicar poses, signos, captura, vencimiento persistente 0, compuerta abierta/cierre pendiente y recuperación pendiente. El criterio de N2-R1 se evalúa solo en autoridad; el cliente presenta su resultado, sin calcular otra captura.
- Entrada tardía en CP0 recibe el estado vigente, incluso G abierto, A/B activos o S neutralizados. No reejecutar el puzzle, no reiniciar cargas; impedir entrada durante victoria/reinicio. Reconectar cuenta como jugador nuevo (D-029).
- Sale cliente: mundo/cargas permanecen y host termina solo. Sale host: cliente al menú con aviso (D-014), sin migración. R ≥4 s por cualquiera: un reinicio común con aviso; R entre 1,5 y <4 s: checkpoint individual.
- Derribo/R corto conservan objetivos, cajas/cargas y neutralizados; no cambian N2-R1 ni liberan una captura válida. Conservar cápsulas y diferencias heredadas de D-041; comprobar holguras sin unificarlas.

## 6. Requisitos mínimos de implementación y pruebas EditMode previstas

Este encargo no implementa lo siguiente; Claude asigna cualquier C# por separado. El montaje solo no garantiza el encuentro obligatorio.

| Trabajo posterior | Área / pieza | Verificación prevista |
|---|---|---|
| Criterio de captura N2-R1 | Physics: configuración/muestra de gravedad + filtro de candidatos de `MagnetismSimulation`; regla compartida | Sin gravedad no captura, efecto en otra pieza no cuenta, expiración exacta, captura válida persiste, reinicio limpia; banco sin requisito sigue igual |
| Montaje de N2 | Claude: escenas, datos propios si hacen falta, HUD/signos, prefabs del banco, NavMesh y máscaras | Catálogos coincidentes de cinco cuerpos; único anclaje/configuración; dos S con IDs únicos; dos CP/poses libres al sur de G; ambos objetivos tras sus barreras correctas |
| Adaptadores y presentación | Offline/Fusion existentes, sin copiar reglas de N2 a cada uno | Mismas muestras producen mismo rechazo/captura; réplica de estados pendientes, entrada tardía/reset, cero simulación en proxy |
| Progresión separada | F5-08.a / P-023, no P-020 obligatorio | Cambio de nivel una vez, objetos/suscripciones anteriores liberados, progreso al inicio de N2/N3 y R definido |

Conservar tests F5-MAG (`MagnetismRules/Composition/Input/PoseSafetyTests`) y suite completa. EditMode no demuestra colisiones, NavMesh, timing humano ni dos procesos; Claude conserva XML y ejecuta Play/build.

## 7. Plan de pruebas F5-2.e/f/g

Guiones T* por entrada normal (WASD, orientación, 1–4, clic, E/R/Backspace); sin teletransportes ni activación directa en recorridos. Microcasos artificiales se identifican aparte. Ejecutar Offline y Host+Cliente, intercambiando operador; repetir microcasos tres veces. Evidencia en `docs/QA/F5/N2/`: commit/build/hash, datos, guion, acciones consumidas, ticks/época/CatalogId, eventos, poses y logs. Ausencia de datos = SIN EVIDENCIA.

| Guion | Acciones / roles | Aceptación observable |
|---|---|---|
| T1 vía inferior | Menú/N1→N2; M1/M2 atracción/repulsión; A; C1 con M4; B→salida; Offline/host/cliente operador | Un operador aplica gravedad+carga a la misma pieza, captura válida, A+B y victoria/transición; sin compañero necesario |
| T2 vía lateral | C1 con M5; repetir llevando caja ligera; B antes de A | Vía elevada completa sin atajos, margen humano de cambio de habilidad; cajas no únicas; orden de objetivos libre |
| T3 obligatoriedad | Intentar G/B solo empuje, solo magnetismo, solo gravedad; cargas ligeras, apilar/saltar, E desde sur | Ninguna victoria ni acceso inicial a B sin captura combinada; gravedad expirada o en otra pieza no basta |
| T4 fuerzas/cupo | Dos signos por operador; tercera carga; cambiar con cupo lleno; disparos simultáneos/opuestos | Cupo 2/signo compartido, cambio atómico/rechazo visible, una aplicación/comando, límites respetados y convergencia |
| T5 pérdida/atasco | Expulsar cajas, atascar dentro, ocupar origen/H/panel, retirar/cambiar captura, Backspace desde ambos lados; omitir A y quedar al norte | Recuperación sin penetraciones; panel espera, cargas liberadas; origen libre permite retorno único; B persiste al volver con R individual a CP1, activar A y rehacer captura |
| T6 expiración | Gravedad vence antes/en/después de captura; dejar cargas >15 s; retirar luego | Criterio temporal inequívoco; carga persistente, captura válida estable; liberada cae sobre bandeja, nunca quita suelo al jugador |
| T7 S/CP/R | Evasión/impacto/caída; derribo antes/después de A/B, CP1 ocupado; R corto/completo por ambos | Neutralización ambiental, persistencia D-018; CP individual seguro, reinicio común único sin entrada arrastrada |
| T8 entrada tardía | Entrar con G capturado, G cierre pendiente, recuperación pendiente, A/B activos y S neutralizado | CP0 libre y estado convergente, sin duplicar cuerpos ni reiniciar mecanismo; no entrada en victoria/reinicio |
| T9 desconexión | Cliente sale preparando/capturando pieza; host sigue; otro ensayo sale host | Host termina solo con ambos signos; cliente sin host vuelve al menú; sesión nueva sin estados anteriores |
| T10 cooperación | A gravedad/B magnetismo y papeles invertidos; ambos apuntan misma caja; Backspace contra disparo | Combinación opcional útil; orden autoritativo, reset gana como banco; no doble fuerza ni bloqueo si falta compañero |
| T11 cierre/regresión | 0/1/2 objetivos, activo/derribado, R/victoria simultáneos; laboratorio, N1 y banco originales | Sin victoria prematura; diferencias heredadas registradas; escenas originales y pruebas sin regresión; N1→N2 real antes de cerrar F5-04 |
| T12 carga/usuario | Ejecutable: a recorrido, b fuerzas/gravedad/magnetismo, c expulsión/derribo/reset; 60 s/rol; luego usuario 1P/dos laptops | FPS/p95/RTT/errores informativos y acciones efectivas (D-040); usuario termina ambas vías, reconoce metal y recupera fallos sin guía de soluciones |

## 8. Desglose F5-2.a–g y control del 27-nov

| ID | Entrega / responsable | Dependencia / puerta de aceptación |
|---|---|---|
| F5-2.a | Claude monta primitivas, apoyos, CP y NavMesh propios | Diseño revisado; rutas y poses válidas en las dos cápsulas |
| F5-2.b | Claude conecta F5-MAG/HUD; Codex revisa | a + banco conservado; reglas/cupos iguales |
| F5-2.c | Codex implementa N2-R1 en futura asignación; Claude prueba | Aprobación N2-R1; T1/T2/T3/T5/T6; P-020 genérico innecesario para esta base |
| F5-2.d | Claude reutiliza S1/S2; Codex revisa | IA actual, T7; F5-08 nuevo separado y recortable |
| F5-2.e/f | Claude recorridos Offline/2P; Codex guiones/revisión; usuario dos laptops | c/d, T1–T10; no suplir 1P con una solución simultánea |
| F5-2.g | Claude build/acta/regresión; revisión Codex | T11/T12 + transición F5-08.a; conservar evidencia y respaldo MVP |

Estimación inicial: Codex 0,5–1 jornada criterio/pruebas + 0,5 revisión/guiones; Claude 1–2 montaje y 1–2 pruebas/build, más margen de defectos. Progresión P-023 y viento se presupuestan aparte; no afirmar que caben por reutilizar la escena. Objetivo 27-nov: N2 y N1→N2 reales, recuperación probada y viento en ambos modos.

## 9. Decisiones o reglas nuevas propuestas

Referencias **locales**, pendientes de revisión de Claude y aprobación del usuario; no son nuevas entradas de DECISIONES ni se consideran aprobadas por este documento.

| Ref. | Propuesta / recomendación | Riesgo / alternativa |
|---|---|---|
| N2-R1 | Aprobar receptor que inicia captura solo con gravedad activa en esa misma pieza; conserva captura hasta retirada/cambio/reset | Extensión compartida ~0,5–1 jornada. Solo altura/masa no garantiza obligatoriedad; si se rechaza, rediseñar y demostrar T3 antes de montar nivel definitivo |
| P-020 existente | Resolver para N2 a favor de First/Second; posponer generalización | Evita tocar contrato de objetivos/red/HUD; N3 debe evaluarlo por sus fases propias |
| N2-E1 | Dos Centinelas reutilizados, patrullas aquí propuestas | Cantidad N2 propuesta, no extensión de D-042 a toda la campaña; ajustar geometría para permitir evasión |
| P-023 existente | Integrar transición/reanudación mínima ya comprometida; mantener pendiente su detalle | No fijar unilateralmente tiempo de transición, R tras victoria ni dueño de guardado |

No son reglas nuevas: cupo/persistencia, ambos signos por jugador, retirada, apoyos/reinicio, host autoritativo ni exclusión de grúa/rieles/cerraduras: proceden de D-036/D-039. Configuración de masas/fuerzas no se cambia implícitamente.

## 10. Riesgos y recorte

Riesgos principales: sin N2-R1 el puzzle no exige gravedad; consultar gravedad después de captura la pierde por cuerpo cinemático; cuerpo/panel invaden el receptor; poco margen al cambiar habilidad; campos actúan entre parejas sin prueba de oclusión; reset con origen ocupado; bypass de pared con pila; confundir panel abierto por seguridad con captura válida. Aislar entrenamiento a >8 m del receptor y probar T3/T5 antes de decorar.
F5-08: prever hueco opcional en el lateral de Z2 para Guardián/Anulador/Recolector cuando estén revisados y probados. No sustituir S1/S2 por dependencias inéditas ni exigir sus pulsos para C1. Magnetizar Centinelas **no está implementado** (`MagnetismBody` los excluye); si se incorpora después, adherir solo inmoviliza temporalmente, nunca neutraliza por sí solo (D-036 §9).
Recorte D-039: Blender/decoración/música → ensayo lateral y encuentros opcionales → enemigos nuevos solo tras controles 20/27-nov → mecanismos adicionales → repeticiones NEXUS manteniendo dos fases en N3. Conservar dos vías del receptor y sus apoyos aunque se quite decoración; no recortar el mecanismo mínimo, combinación obligatoria, recuperación, pruebas ni 1P/2P. Si el mínimo no cabe, Claude plantea renegociación al usuario.

## 11. Revisión de Claude

Pendiente. Claude debe revisar N2-R1/P-020, aprobar el montaje de referencia y, tras la decisión del usuario sobre reglas nuevas, conectar configuración, prefabs magnéticos, panel, objetivos, CP, volúmenes, HUD, patrullas/NavMesh y progresión. Este documento no acredita pruebas Unity ni modifica registros.
