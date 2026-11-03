# F1-07 — Plan de prueba offline de física y controles

**En revisión — No verificado en Unity.** Propuesta, no acta ejecutada. Fecha: 2026-11-02. Base verificada: fe96e9912f52db3c2722b862b19f3dcc984ca9df. Rama: codex/F1-07-plan. Dependencias F1-01..F1-06 completadas según delegación y checklist. Claude revisa y ejecuta en Unity; el usuario verifica entrada real y percepción visual. Codex solo crea este archivo.

## Alcance y trazabilidad

Fuentes: AGENTS.md, GDD v1.0 (solo lectura), docs/MVP.md, CHECKLIST_MVP.md, PROGRESO.md, DECISIONES.md (D-011..D-022), CONTRATOS.md (incluida revisión §10), RESPONSABLES.md y docs/QA/F1/F1-01_EVIDENCIAS.md a F1-06_EVIDENCIAS.md. Las cifras anteriores son antecedentes, nunca observaciones nuevas de F1-07.

| Fuente | Cobertura |
|---|---|
| MVP 2 / F1-01 | P-01..P-03: caminar, correr, mirar y saltar. Interacción F1 = selección/uso de habilidades; interacción con estabilizadores corresponde a F2. |
| MVP 3 / F1-02..F1-04 | P-04..P-15; ambas habilidades sobre al menos tres cuerpos distintos identificados. |
| MVP 8 / F1-05 | P-16..P-21 y P-29: recuperación de cajas y nueva sesión Play. Reinicio de objetivo/checkpoint completo queda para F2-05/F2-07; no certificar todo MVP 8 con F1. |
| F1-06 | P-22..P-24, P-26: habilidad, recarga, rechazos y efecto activo visibles. |
| Pruebas prácticas MVP | Mover caja, expulsión y recuperación, alcance/recarga, consola P-30 y FPS P-32. Centinela/estabilizadores: F2; cooperativo: F3; build Windows: F4. |
| D-011..D-019 | Sin daño/vida ni reaparición del jugador inventada en F1. D-016 regula poses del jugador en F2; aquí se prueba la recuperación ya implementada de cajas. Claude opera Editor y mantiene registros. |
| D-020..D-022 | Usar rutas actuales, caja pesada como objeto de combinación y ascenso escalado por masa. No exigir que 60 kg se mueva como 10 kg. |

## Preparación, métodos y evidencia

1. Claude registra fecha/hora/zona, operador, base y HEAD realmente ejecutado, diff si cambió la base, Unity/paquetes y escena Assets/00_Scenes/Sandbox_Laboratorio.unity. Modo offline. Registrar equipo real y configuración; no deducirlos de otro proyecto.
2. Abrir escena desde disco; comprobar referencias de motor/lector/conductor, mundo/registro, selección y HUD. Registrar cinco cajas (10/10/10/25/60 kg), EntityId, capas, colliders, detección de colisión, poses iniciales y datos efectivos de los assets. Referencia faltante = incidencia. Conservar consola previa, después limpiar para delimitar esta sesión.
3. Cada caso comienza con recargas listas, cuerpos en reposo y sin efectos, mediante nueva sesión Play o restauración documentada. Fixtures de masa/capacidad/pose solo temporales en Play, descartados al salir; no guardar escena/assets. La inyección de pose es preparación, no evidencia de una acción del jugador.
4. **A:** automatizado por Claude con UnityMCP en Play, con secuencias y muestreo por tick/frame. **M — requiere usuario:** teclado/ratón físicos, foco del SO y percepción visual. **E:** Test Runner EditMode por Claude. Una llamada directa al motor/servicio en A no verifica bindings, sensación ni legibilidad; esas partes requieren M.
5. Un solo conductor y reloj: documentar aislamiento si hace falta; no duplicar física automática con Physics.Simulate. No desactivar el conductor a mitad de una secuencia invalidando generación de comandos. IDs crecientes excepto duplicados deliberados. Proteger fragmentos con marca única de ejecución ante repeticiones de UnityMCP; registrar cualquier repetición del instrumento descartada.
6. Guardar por caso/sesión: tick/tiempo, EntityId, masa, pose, velocidades, gravedad, petición/resultado, recarga y eventos relevantes. Capturas/vídeos para presentación; XML/listado para EditMode y serie cruda para FPS. Si no se puede medir una condición, queda No verificado.
7. Tolerancias propuestas de QA: tiempo de recarga/efecto ±un paso fijo; impulso aislado ±0,05 m/s, muestreado antes del siguiente paso físico. Recuperación justo en BodyRecovered: posición ≤1 mm, rotación ≤0,1°, velocidades lineal/angular ≤0,001 en sus unidades; después la gravedad puede volver a mover el cuerpo. Penetración nueva >1 mm = fallo; apoyo original conserva tolerancia implementada de 2 cm. Muestreo sin precisión suficiente = No verificado, sin relajar umbrales después del ensayo.

Referencias de la base a comprobar antes de ejecutar: empuje alcance 10 m, recarga 0,6 s, impulso 80 N·s, límite 12 m/s y masa máxima 80 kg. Gravedad alcance 10 m, recarga 1,5 s, duración 5 s, factor −0,15, ascenso máximo 0,5 m/s, masa máxima 100 kg, referencia 25 kg y escala mínima 0,25. Volumen por **centro del cuerpo**: x/z [-15,15], y [-1,7]; recuperación lateral/inferior tras 1 s; techo cancela gravedad. Si los datos difieren, documentar cambio y revisar expectativas antes del ensayo; no ajustar balance para pasar pruebas.

## Controles FPS

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-01 | Suelo libre, motor detenido, datos y paso fijo registrados. | Inyectar marcha 1 s; reiniciar y correr 1 s; repetir marcha diagonal; soltar 1 s. | Con datos base: 4,21 y 6,10 m ±0,15 m respectivamente; diagonal no supera recta en >1%; tras frenado velocidad horizontal ≤0,01 m/s. | **A:** posiciones/velocidad por tick. Bindings reales en P-03. |
| P-02 | Jugador apoyado; rampa/pared accesibles. | Saltar, mantener botón y dar otro flanco en aire; aterrizar; subir rampa y correr 2 s contra pared. | Un ascenso por salto, altura 1,20 ±0,10 m con datos base; grounded vuelve al aterrizar. Llega al nivel de plataforma; no atraviesa pared ni deja penetración >1 mm. | **A:** altura, grounded, poses y contactos. |
| P-03 | Game View enfocada, entrada sin sustitución. | WASD, Shift, Espacio; mirar ambos lados/extremos verticales; rampa, pared y regreso. | Cada control responde; sin doble salto ni vuelco de cámara. Usuario confirma que puede regresar y no percibe tirones molestos (vigilar R-1 de F1-01). | **M — requiere usuario:** entrada física y sensación. |

## Apuntado y selección

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-04 | Dos cajas alineadas dentro de alcance; pared/suelo/vacío visibles. | Apuntar y refrescar selección en cada ubicación; intentar uso. | Selecciona solo primer collider sólido permitido; pared/suelo bloquean y vacío no tiene objetivo. Cero efectos sobre geometría no manipulable. | **A:** consulta, ID/eventos. **M — requiere usuario:** resaltado coincide con retícula. |
| P-05 | Caja ante rayo horizontal libre. | Medir distancia al primer impacto; probar alcance−0,01 m y alcance+0,01 m para ambas habilidades con recarga lista. | Dentro acepta; fuera rechaza por alcance sin cambio físico ni gasto de recarga. Medir al impacto, no al centro. | **A:** distancia, hit, resultado y estado antes/después. |
| P-06 | Caja tras Muro_Cobertura y lateral visible. | Seleccionar desde lateral; volver detrás de muro y activar; despejar rayo otra vez. | Tras muro rechaza bloqueo aunque existiese selección previa; no aplica efecto ni conserva resaltado. Despejado selecciona de nuevo. | **A:** consulta/aplicación/material. **M — requiere usuario:** oclusión y resaltado visibles. |
| P-07 | Fixtures temporales: Rigidbody sin IManipulable, trigger ante caja y cuerpo solo Push. | Apuntar/usar ambas habilidades en cada fixture, con recargas listas. | Sin contrato no admite uso; trigger no tapa caja sólida; solo Push rechaza Gravity sin efecto ni recarga consumida. | **A:** capacidades, IDs, rechazos y escrituras físicas. |
| P-08 | Caja seleccionada/resaltada. | Retirar mira; repetir deshabilitando y destruyendo objetivo en Play. | Al siguiente refresco limpia selección sin referencias inválidas/excepciones; restaura material si objeto aún existe. | **A:** estado/eventos/material y consola. |

## Empuje

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-09 | Tres cuerpos distintos de 10/25/60 kg, suspendidos sin colisión inmediata, velocidad cero. | Un empuje horizontal a cada uno con recarga lista; medir antes del siguiente paso físico. Después mover caja sobre suelo real. | Con impulso 80: Δv = 8,00/3,20/1,33 m/s ±0,05; una aplicación por cuerpo. En suelo medir desplazamiento sin exigir igual distancia para 60 kg (D-021). | **A:** tres IDs/velocidades. **M — requiere usuario:** mover caja con clic real. |
| P-10 | Caja libre; reloj controlado y empuje listo. | Activar t0, nueva secuencia a +0,2 s, otra tras recarga+un paso; reenviar ID aceptado y uno anterior. En fixture libre repetir con velocidad inicial de 8 m/s en dirección de empuje. | En recarga rechaza sin prolongar vencimiento; después acepta. Duplicado/anterior no aplica impulso. Velocidad horizontal resultante en fixture ≤12,05 m/s. | **A:** secuencias, aplicaciones, vencimiento y velocidad. |
| P-11 | Caja a máxima velocidad hacia pared; variante dirigida al CharacterController en suelo seguro. | Empujar contra pared; reiniciar y dirigir choque al jugador. Observar 3 s e intentar salir caminando. | No atraviesa pared/jugador ni deja penetración persistente >1 mm; estados finitos. Jugador puede caminar y salir en ≤3 s tras choque. No exigir derribo/vida de F2. | **A:** contactos, penetración y desplazamiento; **M — requiere usuario:** atasco percibido. Documentar emisor de prueba para tiro hacia jugador; no presentarlo como tiro normal desde su cámara. |

## Gravedad

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-12 | Tres cuerpos distintos de 10/25/60 kg, espacio vertical libre, originales capturados. | Aplicar por separado con recarga lista; muestrear hasta vencer y aterrizar. | Los tres elevan centro >0,01 m; Physics.gravity y testigo no afectado sin cambios. Durante efecto useGravity=false; al vencer restaura useGravity/amortiguación originales. Con estado normal inicial aterriza en ≤5 s tras vencer. Ascenso ≤0,5×Clamp(25/masa;0,25;1)+0,05 m/s. | **A:** tres IDs, propiedades, altura y testigo. **M — requiere usuario:** 60 kg sube visiblemente más despacio (D-022). |
| P-13 | Gravedad activa debajo del límite superior. | Renovar tras recarga y antes de vencer; dejar terminar. Repetir en fixture con useGravity=false y amortiguación inicial no nula. | Vence último uso+5 s, sin acumulación de factor/velocidad; no termina al vencimiento anterior. Restaura estado previo al primer uso, incluso useGravity=false. | **A:** reloj, límites y copia de originales. |
| P-14 | Caja con efecto/brillo activos. | Deshabilitar/rehabilitar cuerpo; repetir saliendo de Play durante efecto y entrando de nuevo. | Deshabilitar restaura propiedades capturadas; rehabilitar no revive efecto viejo. Nueva sesión sin efecto/recarga/listeners heredados. | **A:** propiedades/eventos. **M — requiere usuario:** brillo residual. |

## Combinación

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-15 | Caja 60 kg, misma pose/suelo; otras sin interferencia. | Medir desplazamiento horizontal a 5 s con empuje solo; reiniciar, gravedad y empuje al despegar antes de vencer. Tres pares de ensayos. | Una persona realiza 2→1 con recargas independientes. En cada par combinación desplaza >empuje solo+0,5 m y restaura gravedad. Medir altura/distancia: antecedentes 1,03/3,66 m no son observaciones nuevas ni exigencias exactas. | **A:** seis recorridos/tiempos. **M — requiere usuario:** secuencia real y utilidad percibida. Si falla margen propuesto, registrar balance sin reajustarlo durante el caso. |

## Recuperación y límites

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-16 | Cajas 10 y 60 kg; poses iniciales libres registradas. | Llevar cada una al foso (centro y<−1); variante con gravedad y velocidad angular; observar ≥3 s. | Tras 1 s fuera+máximo un paso vuelve al origen, quieta en evento, sin efectos y mismo EntityId. Nueva selección/uso funciona; suelo de apoyo no impide recuperación. | **A:** cruce, evento/pose, identidad y nueva activación. **M — requiere usuario:** expulsar una caja al foso jugando. |
| P-17 | Pose inicial libre y cuerpo dentro de volumen. | Sacar por x>15, x<−15, z>15 y z<−15; variante fuera 0,5 s→dentro→fuera. | Recupera por cada lado tras 1 s continuo; reentrada reinicia demora. Sin recuperación prematura ni cambio de ID/efecto residual. | **A:** trayectoria, tiempo continuo y evento. |
| P-18 | Caja con gravedad bajo y=7 y x/z distintas del origen. | Renovar cada 1,5 s hasta cruzar y>7; intentar nueva gravedad mientras siga arriba. Dos ciclos. | Siguiente paso de recuperación cancela gravedad y cae allí sin volver al origen. Nueva aplicación encima se cancela como máximo en ese paso; no mantiene ascenso indefinido. Medir máxima altura/inercia; no exigir techo sólido en y=7. | **A:** alturas/estados por tick, aplicaciones y ausencia de recuperación lateral/inferior. |
| P-19 | Caja en borde del foso, origen libre, jugador seguro. | Gravedad y empuje lateral; renovar antes de caída y dejar vencer; repetir sin renovar. | Sin NaN/levitación permanente; salida inferior/lateral recupera según P-16; si permanece dentro restaura al vencer. No queda cuerpo perdido durante los 10 s posteriores al último uso. | **A:** trayectoria/cruces/restauración. **M — requiere usuario:** borde y recuperación comprensibles. |
| P-20 | Caja fuera; jugador ocupa su origen con penetración candidata >1 mm. | Mantener ocupación 3 s después de demora; apartarse. Repetir con otra caja invadiendo 1 cm. | Mientras ocupada espera sin superponer; al liberar recupera al siguiente paso sin otra demora de 1 s. Jugador controlable/caja reutilizable. Margen de apoyo de 2 cm no se aplica a invasor nuevo. | **A:** ComputePenetration en pose candidata, eventos/separación. **M — requiere usuario:** ocupar/apartarse y poder continuar. |
| P-21 | Caja fuera esperando origen ocupado; efecto vencido. | Esperar 10 s, liberar pose y repetir tres pérdidas/recuperaciones. | Espera sin errores/teletransportes; un evento por pérdida, mismo EntityId y originales. Tras liberar no queda perdida. Espera ocupada es política actual, no pose alternativa de F2. | **A:** reloj, identidad y eventos por ciclo. |

## HUD y feedback

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-22 | HUD conectado, habilidades listas. | Teclas 1/2; apuntar válido/pared/vacío; activar y observar recarga. | Una casilla seleccionada coincide con habilidad aplicada; retícula celeste solo en válido, blanca en resto. Barra 1→0 y segundos llegan a lista según reloj ±un paso, sin alterar otra recarga. | **A:** eventos/texto/fillAmount. **M — requiere usuario:** entrada, contraste y legibilidad. |
| P-23 | Cada rechazo preparado aislado; fixtures temporales >80 kg Push y >100 kg Gravity, y sin capacidad. | Provocar recarga, alcance, pared, vacío, masa y capacidad. | Motivo/mensaje coherentes: En recarga, Fuera de alcance, Bloqueado, Sin objetivo, Demasiado pesado, No se puede manipular. Sin aplicación/gasto extra. Mensaje aislado se oculta a 1,2 s ±un frame. | **A:** resultado/texto/opacidad/reloj. **M — requiere usuario:** leer mensajes. |
| P-24 | Material original de caja capturado. | Gravedad; mirar/dejar de mirar; renovar; vencer; repetir con recuperación/deshabilitado. | Brillo violeta activo disminuye cerca de vencimiento; resaltado no borra emisión ni queda pegado. Tras restaurar, propiedades originales sin residuos. | **A:** estado y MaterialPropertyBlock. **M — requiere usuario:** percepción de brillo/resaltado/desvanecimiento renderizados. |

## Robustez

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-25 | Caja válida, recargas listas; contador de aplicaciones. | Inyectar 20 peticiones nuevas en 0,2 s. Después mantener clic real 2 s y hacer diez clics rápidos. | Ráfaga acepta primer uso, rechaza resto por recarga; sin fuerzas acumuladas. Mantener botón no crea nuevos usos tras primer flanco; clics separados respetan recarga; cero excepciones. | **A:** solicitudes/aplicaciones. **M — requiere usuario:** botón mantenido/clics reales. |
| P-26 | Gravedad/Push listos y caja válida. | Usar gravedad; cambiar 2→1→2 diez veces durante recarga; intentar Gravity y luego Push. | Cambio no reinicia recarga ni prolonga efecto; Gravity antes de 1,5 s rechaza, Push listo acepta. Resultado coincide con habilidad en el flanco y HUD sigue selección. | **A:** reloj/selección/resultados. **M — requiere usuario:** cambios rápidos por teclado. |
| P-27 | Game View enfocada; efecto activo y lugar seguro. | Mantener W/Shift, Escape, soltar fuera; salto/uso sin captura; volver con clic. Repetir con Alt-Tab. | Escape libera cursor; sin captura no hay salto/uso ni movimiento sostenido por entrada vieja. Al volver, clic de captura no dispara, sin giro brusco ni acciones en cola; nuevo clic deliberado funciona. Registrar pausa del Editor sin foco: duración por reloj de simulación. | **M — requiere usuario indispensable:** foco SO/periféricos. **A** solo apoyo de trazas; no sustituye M. |
| P-28 | Tres cajas separadas/IDs distintos, orígenes libres. | Gravedad a A, esperar recarga, a B, esperar, a C; empujar una mientras otras flotan. Mandar dos al foso mismo tick; variante con un origen ocupado por otra caja. | Efectos/vencimientos por entidad; recarga por jugador no permite dos Gravity simultáneas. Recuperaciones no se solapan, bloqueada espera; un efecto no cancela otro ni duplica eventos. | **A:** tres IDs, tiempos, contactos/eventos. |
| P-29 | Recarga, cuerpo flotando y otro esperando recuperación. | Salir/entrar Play dos veces; comprobar inicio sin entrada y después empujar. | Poses iniciales guardadas, sin efectos previos; HUD listo, sin MissingReference, un impulso por uso y sin cambios persistentes de datos/escena. | **A:** snapshots/eventos/datos. **M — requiere usuario:** estado visible al volver. |
| P-30 | Consola previa archivada; nueva delimitada por sesión. | Revisar inicio/fin y momentos críticos de todos los casos; exportar logs/conteos/stack traces. | Cero errores de compilación, excepciones, referencias faltantes o errores bloqueantes. Cada warning/error queda registrado/clasificado; rechazo normal no produce excepción. No ocultar errores con Clear posterior. | **A:** consola exportada asociada a casos/sesión. |

## Regresión EditMode

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-31 | Fuera de Play, compilación terminada; HEAD registrado. | Claude ejecuta suite completa Fracture.Tests.EditMode con UnityMCP Test Runner; espera terminación y conserva XML/listado/log. | **196/196 aprobadas**, 0 fallidas, ignoradas/inconclusas en esta base; incluye movimiento, selección, empuje, gravedad, múltiples habilidades, recuperación, presentación y D-022. Cambio de inventario exige explicación del diff; un filtro parcial no acredita 196. | **E.** No sustituye Play/usuario; preservar fallos aunque luego pase. |

## Rendimiento en este equipo

| ID | Precondición | Pasos | Resultado esperado concreto y medible | Verificación |
|---|---|---|---|---|
| P-32 | PC real/escena registrados, compilación terminada, Game View enfocada y configuración fija. | Aplicar método siguiente: calentamiento 10 s, tres ventanas de 60 s y exportar tiempos/cálculos. | Tres mediciones completas con N, duración, FPS medio/mínimo y datos crudos trazables al equipo. Sin umbral FPS aprobado: entregar cifras medidas sin declarar aceptabilidad inventada. Sin captura = No verificado. | **A:** captura/cálculo por Claude. **M — requiere usuario:** solo correlación opcional con tirones percibidos. |

Método explícito para P-32:

1. Registrar CPU, GPU, RAM, Windows, Unity, resolución efectiva Game View, calidad/URP, paso fijo, VSync, Application.targetFrameRate, Profiler/Deep Profile, maximización, foco, procesos relevantes y alimentación. Mantener iguales en tres ventanas; declarar cualquier limitador de FPS.
2. Capturar una muestra por frame renderizado en Play mediante Profiler o callback temporal instalado por Claude vía UnityMCP, sin asset persistente. Guardar número de frame y timestamps monotónicos consecutivos de alta resolución en segundos. Duraciones positivas dt_i = t_i − t_(i−1); no usar fixedDeltaTime/reloj de simulación. Con Profiler exportar serie equivalente de duraciones completas de frames, identificando contador/unidad, no solo tiempo de CPU de un subsistema.
3. Preparar captura/escenario antes; calentar 10 s. Evitar consultas UnityMCP/logs por frame durante medición; acumular en memoria y exportar después. Tres ventanas ≥60 s: (a) vista fija de cinco cajas/HUD sin acciones; (b) gravedad→empuje automatizados rotando cajas cada 3 s, cámara fija; (c) pérdidas/recuperaciones automatizadas de al menos dos cajas cada 5 s con HUD. Etiquetar la inyección de pérdidas como carga sintética. Mantener calidad/balance.
4. Por ventana: **FPS medio = N/suma(dt_i)**; **FPS mínimo = 1/max(dt_i)**, peor frame individual. Informar peor frame en ms, N y duración exacta. No promediar FPS instantáneos ni llamar mínimo a una lectura aislada de Stats/1% low. Si se agrega todo, sumar N/duraciones y conservar peor frame global, sin medias sin peso.
5. Arranque/compilación previos quedan fuera; GC/tirones reales dentro se conservan. Si pierde foco o herramienta interrumpe, etiquetar captura inválida, preservarla y repetir ventana completa; nunca eliminar muestras lentas. Declarar coste de instrumentación/Profiler y que Editor no equivale a build Windows.

## Cierre y plantilla del acta

Todos los casos comienzan **No ejecutado**. Claude/QA emite el acta y mantiene registros. Para cerrar F1, cubrir cada variante requerida: A/E con evidencia nueva y M con respuestas del usuario. Parte manual ausente queda No verificado. Fallo reproducible que bloquee controles, pierda caja tras liberar origen, deje efecto permanente o genere error bloqueante impide cierre hasta corregir/repetir caso y regresión afectada. FPS se entrega sin inventar umbral. B-1/B-2 continúan para F2-03/F2-07; punto decimal del HUD para F4-03. No certificar aquí F2/F3/F4.

Cabecera a completar: fecha/hora/zona; ejecutor y usuario de M; base/HEAD/diff; escena; Unity/paquetes; equipo/configuración; sesiones; enlaces a logs/capturas/vídeo/XML/serie FPS. Si hay correcciones, separar ejecuciones por HEAD, preservar fallos y anotar repetición.

| ID / variante / método / sesión | Resultado esperado | Observado | Veredicto | Evidencia |
|---|---|---|---|---|
| <P-xx, objeto/variante, A/M/E, sesión> | <expectativa concreta copiada antes del ensayo> | <vacío hasta ejecutar: hecho/valor/unidad/tiempo medido o respuesta literal del usuario> | No ejecutado | <vacío hasta evidencia: archivo/enlace + timestamp/frame/tick + HEAD> |

Veredictos: **Aprobado** solo con observación que satisface expectativa y evidencia accesible; **Fallido** si hecho observado la contradice; **No verificado** si evidencia insuficiente o parte M pendiente; **Bloqueado** si falla precondición, indicando cuál; **No ejecutado** sin ensayo. Una fila por variante/objeto/método: no aprobar todo con una sola variante. No llenar observado con expectativas, inferencias de código o cifras antiguas. No usar OK sin hecho concreto; respuesta del usuario verifica solo lo respondido. Adjuntar severidad, reproducción mínima, esperado/observado, evidencia y responsable de cada hallazgo.

## Guion de prueba manual para el usuario

**Máximo 4 min 50 s.** Claude prepara escena/cajas y registro antes de iniciar cronómetro. Si algo falla/no se alcanza, registrar lo observado o No verificado y terminar a 4:50; no extender para completar toda la matriz. Silencio/duda no es sí. Variantes M no realizadas quedan pendientes de prueba dirigida.

1. **0:00–0:45, controles (P-03).** Clic para capturar; WASD, Shift, Espacio, mirar arriba/abajo, rampa y pared sin ir al foso. ¿Cada control responde? ¿Corres más rápido? ¿Saltas una vez sin atravesar pared? ¿Cámara estable y sin tirones molestos? Sí/no por pregunta.
2. **0:45–1:20, selección/empuje (P-04/P-06/P-09).** Tecla 1, apunta caja cercana y empuja; mira pared/suelo/caja tras muro y lejana marcada por Claude. ¿Retícula/resaltado identifican solo cajas alcanzables visibles? ¿Mueves caja cercana? ¿Pared/muro/lejanía impiden el uso? Sí/no por pregunta.
3. **1:20–2:10, gravedad/combinación (P-12/P-15/P-24).** Tecla 2+clic en caja ligera; luego pesada, esperando recarga. En pesada flotante, tecla 1+clic; espera caída. ¿Pesada sube más despacio? ¿Combinación la desplaza más que empuje solo? ¿Brillo permite identificar efecto y se apaga al caer? Sí/no por pregunta.
4. **2:10–2:50, HUD/ráfagas (P-22/P-23/P-25/P-26).** Activa y repite clic en recarga; alterna 1/2; mantén clic 2 s y suelta. ¿Se leen habilidad, recarga y rechazo? ¿Alternar conserva recarga? ¿Mantener clic evita usos repetidos? Sí/no por pregunta.
5. **2:50–3:40, recuperación (P-16/P-20).** Empuja caja preparada al foso; Claude identifica su origen. Ocúpalo 2 s y apártate. ¿Espera mientras ocupas? ¿Vuelve tras apartarte sin atraparte? ¿Puedes seleccionarla y usarla otra vez? Sí/no por pregunta.
6. **3:40–4:30, foco/Escape (P-27).** En suelo seguro mantén W, Escape, suelta; clic para volver. Repite Alt-Tab y regreso; luego camina/mira/dispara deliberadamente. ¿Cursor se libera? ¿Se evita movimiento/uso fantasma al volver? ¿Recuperas control sin giro brusco? Sí/no por pregunta.
7. **4:30–4:50, cierre.** ¿Quedaste atrapado o perdiste una caja permanentemente? ¿Algo visual impidió entender objetivo, efecto o recarga? Responde sí/no y señala paso; sí aquí es incidencia. Claude registra palabras exactas y enlaza evidencia, sin completar observaciones ausentes.
