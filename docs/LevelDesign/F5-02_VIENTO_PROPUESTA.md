# F5-02 — Viento sobre objetos: propuesta para N3

Estado: **En revisión — No verificado en Unity**. Fecha: 2026-11-19. Rama: `codex/F5-N2-viento-diseno`.
Base inspeccionada: `915cf80d301366784b59b9bc14948cf2559955c2`. Solo diseño; sin C#, Editor ni commit.
Fuentes: AGENTS; GDD v1.0 y GDD_v1.1_CAMBIOS §§4.4–4.6/7/8; DECISIONES D-035, D-036 completa, D-039/D-041; MVP/CHECKLIST/PROGRESO/RESPONSABLES; CAMPANA_F5 N2/N3; P-017/F5-N1_DISENO; código, tests y banco F5-MAG; geometría actual N1, solo lectura.
Compromiso aprobado: cuarta habilidad, viento **sobre objetos**, encuentro combinado y NEXUS con dos fases ambientales en N3, viables 1P/2P; lógica compartida y adaptadores Offline/Fusion. Forma, teclas y balance siguientes son propuestas pendientes, no reglas ya aprobadas ni implementación existente.

## 1. Forma mínima recomendada

**Habilidad del jugador: corriente temporal dirigida sobre una pieza seleccionada.** Un clic inicia fuerza sostenida sobre ese objeto durante 3 s, con dirección fijada al disparar; permite seleccionar después gravedad o magnetismo sin mantener clic. Empuje conserva su impulso instantáneo; viento permite desplazamiento sostenido y preparación secuencial.

| Forma | Ventaja / coste | Recomendación |
|---|---|---|
| Habilidad sobre un objeto | Misma entrada/raycast y catálogo que las demás; estado pequeño por operador; enseña la cuarta habilidad | **Base F5-02**; corriente ligada a la pieza, no volumen ambiental |
| Zonas/corrientes de entorno | Legibilidad espacial, pero añade volúmenes, pertenencia/solapamientos y configuración de cada sala | Ampliación si sobra margen; por sí sola no cubre la habilidad activable del jugador |
| Ambas | Más soluciones y riesgos de acumulación, autoridad y balance | Aplazar; N3/NEXUS no deben depender de zonas adicionales |

No afecta al movimiento/salto del jugador ni al Centinela directamente. El desplazamiento de cajas causa colisiones y caídas ambientales con las reglas existentes. No introduce daño, salud, impulso de arma contra NEXUS ni físicas de fluidos. El viento no neutraliza al aceptar el disparo.

## 2. Entrada y lectura del resultado

- **5 selecciona Viento; clic izquierdo activa sobre el primer sólido apuntado**, usando el mismo flanco de disparo. No mantener para aumentar fuerza ni girar una corriente ya lanzada. Disponibilidad por configuración de escena; habilitar en N3 y su banco, sin activación accidental en laboratorio/N1/N2.
- Conservar WASD, mouse, Espacio, Shift, E, R, 1 empuje, 2 gravedad, 3/4 polaridades, clic derecho retirar carga y Backspace reiniciar magnetismo cuando esté seleccionado. No reutilizar rueda/Q/F ni alterar R. No usar clic derecho como cancelación de viento.
- Con viento seleccionado, clic derecho/Backspace no realizan acciones nuevas. Pérdida de foco, cursor libre, derribo, victoria y transición descartan flancos; recapturar cursor no puede disparar una corriente pendiente.
- HUD por eventos: habilidad/recarga, silueta de pieza afectable, flecha de dirección y duración restante sobre la pieza. Mensajes: aceptado, fuera de alcance, obstruido, objeto no afectable, masa excesiva, pieza capturada, dirección inválida, recargando, cupo ocupado. No depender solo del color ni fingir respuesta física antes de aceptación autoritativa.

El proyecto hoy solo enumera Push/Gravity/Magnetism; `AbilityData` valida empuje/gravedad y `NetInputMapper` codifica selección mediante botones. Añadir Wind al final del enum, extender selección real/guionizada y mapearla explícitamente; nunca dejar que una selección desconocida caiga en empuje.
Propuesta de red: un bit nuevo de selección sin renumerar botones actuales, reutilizando Fire. Host rechaza combinaciones de selección incompatibles. Cliente transmite orientación/intención, nunca fuerza, duración, ID elegido ni origen arbitrarios.

## 3. Contrato y balance inicial propuestos

Todos los valores en un `WindData` propio de N3/banco, copiados a `WindSettings` para reglas compartidas; no constantes de balance en adaptadores. Se afinan con prueba, sin cambiar assets del MVP.

| Parámetro | Propuesta inicial | Límite / significado |
|---|---|---|
| Alcance de activación | 10 m | Primer impacto sólido; visión libre autoritativa, triggers ignorados, paredes y piezas ocluyen |
| Objetos | Opt-in `WindBody` + `ManipulableBody` + Rigidbody dinámico registrado, masa >0 y ≤80 kg | Cajas/piezas de prueba de 10/25/60 kg. Excluir jugador, enemigos, decorado, anclajes fijos, paneles, objetivos y núcleo de NEXUS |
| Dirección | Proyección horizontal normalizada del apuntado aceptado | Se mantiene en coordenadas del mundo; apuntado vertical sin proyección válida se rechaza; sin fuerza vertical ni ayuda al salto |
| Fuerza por corriente | 120 N constantes | Δv=F·Δt/masa; 10/25/60 kg → 12/4,8/2 m/s² antes de rozamiento/topes, no distancias garantizadas |
| Duración | 3 s desde aceptación | Sin concentración, sin refresco por mantener botón; en red vence por tick, no por reloj del cliente |
| Recarga | 4 s desde aceptación, por jugador | Rechazos no gastan recarga; una corriente por jugador y como máximo dos en equipo |
| Acumulación | Suma vectorial sobre la misma pieza, magnitud ≤240 N | Dos iguales cooperan; opuestas se cancelan; cada corriente cuenta una vez, sin multiplicar por colliders |
| Velocidad | Horizontal ≤6 m/s mientras hay corriente activa | Conservar componente vertical y reglas gravitatorias; si está cargada, también rige límite magnético actual de velocidad total ≤6 |
| Movimiento posterior | Corriente sigue ligada a la pieza hasta terminar | Los 10 m limitan el disparo, no se exige seguir apuntando ni permanecer cerca; el volumen jugable acota la pieza |
| Fin anticipado | Recuperación/retorno de la pieza, captura magnética, destrucción/desregistro, reinicio global o salida de escena | Limpiar fuerza/visual; no restaurar una pose anterior ni frenar artificialmente al vencer |

En cada paso sumar las corrientes vigentes, acotar la fuerza de viento y aplicar Δv **una sola vez**; no añadir también `AddForce` por esa corriente. Rozamiento/contactos son de PhysX y no están predichos por la regla pura. No cambiar `Physics.gravity` ni material de fricción global.
Sin sustitución/cancelación voluntaria en la base: duración < recarga evita dos corrientes del mismo jugador. Un intento durante recarga informa rechazo. Si la pieza desaparece, el efecto termina pero la recarga ya consumida permanece; ambas se limpian al reinicio completo.
Instante de vigencia: activo desde paso de aceptación inclusive hasta `fin` exclusivo; no aplicar en el paso de vencimiento. Offline usa tiempo de simulación; Fusion `ceil(duración/Δtick)` ticks. Compartir esta conversión y probar el redondeo (diferencia máxima de un paso), sin reloj de pared.

## 4. Interacción con las otras físicas y con la misión

| Sistema | Regla recomendada | Prueba relevante |
|---|---|---|
| Empuje | Impulso existente + corriente sostenida; durante viento se aplica su tope horizontal menor | No duplicar el impulso ni restablecer velocidades al expirar; empujes opuestos frenan normalmente |
| Gravedad | Mantiene duración/factor/ascenso por objeto; viento solo horizontal | Aplicar gravedad y luego viento, o lanzar viento y seleccionar gravedad; corriente sigue sin concentración |
| Magnetismo | Signos/cupo/fuerzas permanecen; sumar viento antes del paso magnético existente | Atracción/repulsión pueden compensar o reforzar corriente; conservar saturación final magnética |
| Captura magnética | Rechazar viento sobre pieza ya capturada; captura nueva termina corrientes de esa pieza | Si se captura al final del paso, la captura pone velocidad cero y prevalece; no volver dinámico un cuerpo capturado |
| Retirada de carga | No crea ni renueva viento | Una corriente terminada por captura no reaparece al soltar la pieza |
| Backspace magnético | Conserva su función; al restaurar poses magnéticas, cancelar viento de las piezas retornadas | No convertir Backspace en reset de todo N3 ni borrar objetivos/fases |
| BodyRecovery / mecanismo que retorna pieza | Cancelar efecto por identidad antes de reaparecer en origen | No arrastrar de nuevo la pieza restaurada ni aplicar un efecto antiguo a un ID reutilizado |
| Derribo / R checkpoint | Bloquear disparos nuevos; corriente ya aceptada sigue hasta vencer, igual que un efecto temporal del mundo | No borrar efectos del compañero; R individual no resuelve por sí sola un atasco físico |
| Victoria / transición | Bloquear solicitudes nuevas; limpiar efectos al cambiar escena; no alterar política heredada de físicas durante pantalla final | Sin `Time.timeScale=0`; guardado/reanudar al inicio de nivel no conserva corrientes |

Orden propuesto común: validar vida/época y prioridad de reinicios → consumir comandos de empuje/gravedad/viento/cargas → gravedad/recuperación existentes → cancelar efectos de retornos y vencer corrientes → integrar viento → paso magnético/captura → publicar estado. Procesar primero **todos** los comandos de los jugadores; orden estable por jugador/secuencia para conflictos.
Respetar la prioridad de reset magnético del banco sobre sus disparos. Si ese reset retorna una pieza, no aceptar viento sobre ella en el mismo paso. No reordenar las reglas heredadas del MVP fuera de lo necesario para insertar viento; revisar por separado cualquier diferencia de orden Offline/Fusion (D-041).

## 5. Uso de N3: mínimo que demuestra la propuesta

Banco antes de montar N3: plataforma firme, caja de 25 kg y repisa fija baja; gravedad permite librar el borde, corriente horizontal desplaza hacia una recepción amplia. Dos soluciones a validar: **gravedad→viento** desde alineación frontal, o **viento→gravedad** desde posición lateral preparada con empuje. Ajustar recorrido para que ambas quepan en la ventana, sin exigir simultaneidad humana.
En N3, un encuentro obligatorio debe usar viento combinado con una habilidad previa; recomendar gravedad por legibilidad. La repisa por sí sola no demuestra obligatoriedad: intentar empuje/gravedad solos y diseñar el criterio del receptor en F5-3.c antes de cerrar el nivel. No añadir aquí un contador oculto de teclas usadas ni un objetivo genérico como supuesto aprobado.
Para NEXUS, el viento mueve **piezas externas** hacia mecanismos ambientales; nunca apunta al núcleo como blanco de daño. El diseño F5-05 debe fijar sus dos fases, receptores, varias soluciones y recuperación local. Esta propuesta no aprueba una tercera fase, mecanismos adicionales ni define cómo contar sus objetivos (P-020).
Apoyos/camino del jugador siempre estáticos. Una pieza mal dirigida cae a zona recuperable; previsión de retorno local sin borrar fase ya conseguida. Ni viento ambiental ni magnetizar enemigos son dependencias del mínimo.

## 6. Arquitectura compartida, siguiendo F5-MAG

Nombres orientativos para una futura asignación; **ninguno de estos tipos Wind existe en esta base**. Evitar dos implementaciones de reglas según composición.

| Capa | Pieza propuesta / patrón existente | Responsabilidad |
|---|---|---|
| Contracts | Wind al final de `AbilityKind`; comando, motivo y snapshot por corriente | Identidad jugador/secuencia/época, objetivo estable, dirección y vencimiento; tipos sin referencias Fusion |
| Physics, lógica pura | `WindSettings`, `WindRules` como `MagnetismSettings/Rules` | Validar datos/muestras, resolver lotes, recarga, idempotencia por tick/comando, acumulación, expiración y Δv; sin objetos Unity, raycast ni reloj global |
| Physics, datos/puente | `WindData`, `WindBody`, `WindSceneConfig`, `WindSimulation` como familia Magnetism | Opt-in, una configuración por escena, consultas/rayos, muestras, escritura autoritativa y cancelación por retorno/captura; sin Update autónomo |
| Composition | `OfflineWindComposition`, avanzado por `OfflineSimulationDriver` | Registrar cuerpos, habilitar input/HUD y ejecutar paso una vez; sin segundo FixedUpdate que integre física |
| Networking/Fusion | `NetWindWorld` como `NetMagnetismWorld`, cola por tick y autoridad del host | Validar intención, cerrar lote tras entradas de todos, invocar lógica/puente y publicar snapshots; clientes nunca aplican Δv |
| UI | Presentación compartida + puente de snapshots/eventos Offline/Fusion | Selección, recarga, mensajes y flecha/temporizador; listeners sin consultar lógica host ni decidir resultados |
| QA | Guiones y observación del arnés actual | Entrada real/consumida, aceptación, delta aplicado, contacto/recuperación y snapshots por rol; apagado en juego normal |

No meter Wind en `AbilityData` mediante el caso por defecto actual: usar sus datos/reglas propios como F5-MAG y un despacho explícito. Reutilizar `IManipulable`/registro existente para identidad y consulta; `WindBody` es adhesión voluntaria, sin duplicar registro de la misma pieza. No añadir viento a los enemigos por compartir `ManipulableBody`.
Mantener firmas/datos puros comprobables con muestras; `Vector3` como valor es compatible con el patrón magnético. El adaptador transforma IDs de red a catálogo: `NetworkId` y `CatalogId` no son intercambiables. Validar masas/configuración/catálogos coincidentes, máximos finitos y configuración ambigua que falla cerrada.

## 7. Autoridad, replicación y ciclo de sesión

- **Host único:** valida primer sólido/rango, opt-in, masa, dirección, jugador activo, selección, recarga y generación de vida; comandos repetidos o anteriores no producen segunda corriente. Offline ejecuta las mismas reglas. No predicción física ni RPC de «aplica esta fuerza» desde cliente.
- Replicar poses por `NetManipulableBody`/transform existente. Añadir un snapshot acotado de hasta dos corrientes: ID de efecto/época, operador, identidad estable de pieza, dirección, tick inicial/final y versión de configuración; recarga por operador y revisión/resultado. Fuerza en datos comunes, no aportada por cliente.
- Clientes presentan estado vigente y duración por tick de Fusion; nunca integran reglas para decidir la trayectoria. Las dos builds deben compartir datos; una versión/configuración incompatible no se acepta silenciosamente. No prometer igualdad bit a bit de PhysX entre Offline y red.
- **Entrada tardía:** recibir poses/efectos/recargas vigentes y mostrar solo tiempo restante; no reproducir el disparo ni fuerza histórica, sonido de inicio o 3 s completos. Aparecer en checkpoint inicial del nivel según D-029; rechazo de entrada durante victoria/reinicio.
- Cliente que sale: sus efectos aceptados persisten como máximo hasta vencer en 3 s y siguen ocupando plaza. Si reentra alguien con las dos plazas aún ocupadas, se rechaza viento con aviso y sin gastar recarga hasta liberarse una; nunca aparece una tercera corriente. Reentrada es nuevo jugador; generación/época impide heredar o reactivar solicitudes/efectos antiguos. Salida del host: cliente al menú con aviso, sin migración.
- R ≥4 s por cualquiera: reinicio común único, limpia corrientes/recargas/colas con nueva generación, y restaura piezas/objetivos/fases según misión. Descartar disparos anteriores y R arrastrada. R checkpoint conserva efectos/progreso; no borra recargas para facilitar abuso.
- Desregistro, desactivación de composición, cambio de escena o cierre de runner: cancelar efectos y suscripciones, vaciar colas; nueva sesión admite reloj nuevo sin estado estático anterior. Transición/guardado no serializan corrientes: reanudar empieza el nivel limpio (D-039).

## 8. Pruebas EditMode que acompañarían la implementación

Pruebas de comportamiento y límites; reutilizar cobertura de entrada/ciclo de sesión de F5-MAG. Suite completa y XML reales a cargo de Claude; no se han ejecutado en este encargo.

| Grupo | Casos necesarios |
|---|---|
| Datos/reglas | Rechazar cero/NaN/infinito, masa inválida/excesiva, dirección vertical nula y delta inválido; sin consumo de tick por dato rechazado |
| Fuerza/tiempo | F·Δt/m, pasos distintos con tiempo total equivalente, dirección fija, inicio/fin exclusivo y redondeo por tick; duración/recarga independientes por jugador |
| Cupo/identidad | Una corriente/operador, dos/equipo incluso con desconexión/reentrada, rechazado no gasta; repetir comando/tick no integra; reset gana, épocas/vida nuevas descartan solicitudes viejas |
| Combinación | Dos corrientes iguales/opuestas, orden de muestras no cambia suma, tope de fuerza y horizontal; componente vertical conservada; captura cancela y retirada no revive |
| Puente físico | Primer sólido ocluye, triggers no; opt-in/masa/registro; ningún doble por collider; viento no toca enemigos ni cuerpos cinemáticos; recuperación cancela antes del retorno |
| Entrada | 1–4/E/R intactos, 5 y Fire, guion con Wind sin fallback; foco/derrota/victoria no arrastran flancos; mapper/buffer de red y selección inválida |
| Composición/presentación | Offline y autoridad usan mismas reglas/datos; proxies cinemáticos sin Δv; HUD por eventos; late join muestra solo restante sin repetir inicio |
| Ciclo | Derribo/R corto, reset completo simultáneo con disparo, desregistro/reutilización de ID, desactivar/reactivar, dos sesiones consecutivas y cambio de escena sin suscripciones/efectos residuales |

EditMode verifica reglas/adaptación; contactos, rozamiento, sincronización de dos procesos, sensación de fuerza y recorrido secuencial requieren Sandbox/build. No dar por demostrado alcance o neutralización con una prueba de fórmula aislada.

## 9. Banco Sandbox y guiones de aceptación

Claude crea `Assets/00_Scenes/Pruebas/Sandbox_Viento.unity` derivado del banco magnético, con GUID/NavMesh propios. Mantener originales. Reutilizar sus cinco cajas (10/10/10/25/60 kg), un anclaje, compuerta y Centinela; añadir carril de ensayo **solo pintado**, suelo plano, escalón/recepción estáticos y refugio. Sin grúa, rieles físicos ni plataforma móvil.
Conectar una raíz Wind común, adaptadores en raíces respectivas, HUD y catálogo opt-in igual en ambas. Orígenes libres, caída/BodyRecovery, retorno local de piezas accesible y R completo; no reutilizar Backspace como tecla nueva. El retorno local debe cancelar corrientes y respetar pose ocupada; su implementación/configuración se asigna explícitamente.
Ejecutar W* Offline y Host+Cliente, alternando quién dispara; microcasos tres veces desde estado limpio. Recorridos por controles normales, sin inyectar fuerzas/poses. Guardar en `docs/QA/F5/Viento/` commit/build/hash/datos, acciones consumidas, aceptaciones/ticks, velocidad previa/posterior, contactos, retornos y snapshots. Datos ausentes = SIN EVIDENCIA.

| Guion | Acción | Aceptación observable |
|---|---|---|
| W1 activación | 5/clic en cajas de cada masa; mantener clic; volver a 1–4/E/R | Un efecto por flanco, duración/recarga según datos, controles previos intactos; vector visible corresponde a desplazamiento |
| W2 rechazos | Fuera de 10 m, detrás de pared, decorado, Centinela, anclaje, capturada; apuntar vertical | Sin fuerza ni recarga gastada; motivo claro; ninguna neutralización por disparo directo |
| W3 masa/topes | Misma orientación y tiempo en 10/25/60 kg, con y sin empuje | Tendencia de aceleración por masa verificable; límites horizontales, vertical y velocidades anteriores no restauradas al vencer |
| W4 combinación 1P | Repisa: gravedad→viento y viento→gravedad; después magnetismo sobre caja con corriente | Ambas secuencias completas con un operador y margen humano; captura detiene corriente; sin tocar gravedad global |
| W5 ambiental | Desplazar caja hacia Centinela y fuera del mapa | Solo impacto/caída válidos neutralizan; retorno no arrastra fuerza vieja; origen ocupado espera sin penetrar |
| W6 2P | Dos corrientes iguales/opuestas sobre una pieza; duplicar entrega del mismo comando | Suma/cancelación limitada; dos comandos válidos cuentan, uno repetido no; solo host aplica y cliente converge |
| W7 entrada tardía | Entrar a mitad de corriente y cerca del vencimiento, con pieza capturada/recuperada | Pose/tiempo restante actuales, sin replay ni fuerza del cliente; no efecto fantasma ni repetición de sonido de inicio |
| W8 recuperación/red | Derribo, R corto/completo, reset magnético con viento, desconexión, transición, sesión nueva | Política §7 observable; reset único, sin efectos/inputs de la época anterior; host restante termina solo |
| W9 carga/regresión | Laboratorio/N1/banco MAG; a recorrido, b fuerzas combinadas, c retorno/derribo, ventanas 60 s/rol | Suite/logs sin errores bloqueantes; fuerzas/retornos realmente ejecutados; FPS/p95/RTT informativos, sin umbral nuevo D-038 |
| W10 humano/N3 | Usuario Offline y dos laptops; repetir encuentro N3 y dos fases NEXUS al integrarlos | Viento legible/útil, varias soluciones y recuperación sin bloqueos; el banco solo no acredita F5-05 |

## 10. Coste, riesgos y orden de integración

Estimación inicial, no compromiso: Codex 1 jornada reglas/datos/entrada+EditMode, 1 adaptadores/ciclo de sesión, 0,5–1 presentación/guiones y correcciones; Claude 0,5–1 banco/conexiones y 1–2 pruebas/build/regresión. Total Codex **2,5–3 jornadas**, Claude **1,5–3**, con margen adicional si falla red/contactos; no incluye montaje N3, objetivos/fases NEXUS ni P-023.
Integrar primero reglas/entrada y banco con prueba 1P, después adaptador Fusion y pruebas 2P/late join/reset; revisar cada unidad antes de integrar. Máximo dos bloques pendientes. Objetivo del 27-nov: viento probado en ambos modos, antes de depender de él en N3; congelación 3-dic (D-039).
Riesgos: rozamiento impide mover masa pesada, se percibe como empuje repetido, efecto invisible tras cambiar habilidad, sobrescritura de velocidades por dos sistemas, captura/retorno con fuerza residual y tecla 5 sin mapeo de red/guion. Resolver con datos/legibilidad y orden único; no aumentar fuerza indefinidamente ni ampliar a enemigos para aparentar utilidad.
Recorte: zonas, turbulencia, fuerza vertical, giro en vivo y VFX ornamentales fuera de base. Seguir orden D-039 para arte/salas/enemigos/mecanismos/repeticiones, manteniendo viento, encuentro combinado, dos fases NEXUS, recuperación, pruebas y 1P/2P. Si no cabe el mínimo, Claude presenta renegociación, no elimina una composición.

## 11. Reglas que requieren aprobación

Referencias locales para discusión, sin ocupar IDs P-* ni modificar DECISIONES. Requieren postura/revisión de Claude y decisión del usuario antes de implementar reglas visibles.

| Ref. | Decisión propuesta | Recomendación |
|---|---|---|
| V-R1 | Habilidad de corriente por objeto frente a zonas o ambas | Aprobar habilidad de objetivo único; zonas aplazadas |
| V-R2 | 5 selecciona, clic inicia, sin concentración ni cancelación manual; disponibilidad por escena | Aprobar; mantener íntegros 1–4, E, R y retirada/reset magnéticos |
| V-R3 | Dirección horizontal fija, alcance 10 m, opt-in ≤80 kg, sin enemigos/jugador | Aprobar este mínimo; vertical/zonas exigen evaluación aparte |
| V-R4 | 120 N, 3 s, recarga 4 s; una corriente/jugador, dos/equipo, suma ≤240 N y horizontal ≤6 m/s | Aprobar como hipótesis inicial de balance, con ajuste observado y registrado; no balance divergente según modo |
| V-R5 | Captura/retorno cancelan; derribo/R corto no; desconexión conserva como máximo el tiempo restante; reset completo limpia recargas/efectos | Aprobar política explícita para evitar bloqueos y efectos residuales |
| P-020 / F5-3.c | Objetivos/receptor de encuentro N3 y dos fases ambientales | Resolver con diseño N3; no aprobar genéricos ni obligatoriedad por geometría desde esta propuesta |

Autoridad del host, datos/reglas compartidos, ausencia de daño directo, entrada tardía coherente y soporte 1P/2P ya vienen de las decisiones. Claude debe conectar después datos, prefabs/opt-in, raíces, HUD, volúmenes, retorno y guiones en el Editor. Resultado de este encargo: propuesta revisable, sin certificación Unity.
