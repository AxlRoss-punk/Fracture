# D-058 B8g — Sesión manual de la candidata B8

Guía para jugar y entregar evidencia a Claude. Build: **`D:\RV\Fracture\Builds\D058-B8h\Fracture.exe`** (código `14eadeb`, verificada el 4-dic: EditMode 3703/3703, automáticos y humo PASA). Preparada sobre `a02caa5` y B8e aplicado, a partir de los informes B8b/B8e, los parámetros de los lanzadores, las instrucciones de `Run-D058Scenario.ps1` y la §11 de la especificación. **Guía sin ejecución en la build; tiempos de juego estimados, por confirmar.** Claude debe confirmar que la candidata incorpora B8e antes de empezar.

## Preparación (5 minutos)

1. Abre Inicio, escribe **Windows PowerShell** y abre la versión 5.1. No necesitas abrir Unity.
2. Copia esta línea y pulsa Enter:

```powershell
Set-Location D:\RV\Fracture
```

3. Ejecuta los comandos de las fichas desde esa ventana, uno cada vez. El lanzador abre el juego; no abras el `.exe` por separado. Espera a que termine y vuelva el indicador de PowerShell antes del siguiente comando.
4. La evidencia queda en **`D:\RV\Fracture\QA_Salida\D-058\B8b\<escenario>`**, con subcarpetas para cada caso. Conserva toda la carpeta: incluye el manifiesto `d058-closure-run.json`, logs y el resultado `d058-closure-result.json`. FPS añade CSV de frames. No hace falta mover estos archivos.
5. Cada carpeta de salida debe ser nueva. Si repites, cambia solo su nombre, por ejemplo `Q3-1P` por `Q3-1P-02`. No borres ni sobrescribas la primera evidencia.

**Si algo se cuelga:** anota escenario, fase, hora y lo último visible; toma una captura si puedes. Si la consola está esperando una acción de juego, comprueba primero la instrucción pendiente. Si el juego no responde, vuelve a PowerShell y pulsa **Ctrl+C** para interrumpir. Si quedan ventanas de esta prueba abiertas, ciérralas; si siguen bloqueadas, finaliza solo sus procesos `Fracture.exe` desde el Administrador de tareas. Conserva la carpeta y marca FALLA con «interrumpido / sin evidencia completa». La ausencia de resultado nunca equivale a PASA. En Q5a, el cierre y la reapertura previstos son parte de la prueba.

**Regla para todas las fichas:** cuando aparezca `Juega y después pulsa Enter aquí para capturar (no aprueba la prueba)`, realiza primero la acción indicada, vuelve a la consola y pulsa **Enter sin escribir nada**. No respondas «PASA», «sí» ni números. Cada etiqueta (`boss`, `saved`, etc.) identifica una captura, no una tecla. Guarda y captura en reposo; en 2P, ambos deben estar quietos y sin acciones durante las marcas. Enter solo captura: el validador decide después.

**Controles confirmados en estas fuentes:** `0` selecciona el disparo inicial; `E` interactúa con trampas/estaciones; `F` prepara la granada y `G` la lanza; para el estrés FPS, R corto se suelta entre 1,5 y 4 segundos. **Por confirmar en la candidata:** teclas de caminar/correr, botón de disparar, selección exacta de cada habilidad D-058, rutas hasta jefes/estaciones/escondites y solución paso a paso de encuentros. No deduzcas esos controles de la build antigua D-051. Si no sabes ejecutar una acción, anota «por confirmar» y solicita la indicación a Claude; no improvises una aprobación.

## Agenda de una sesión de 60–90 minutos

Haz primero 1P y después 2P. Agenda orientativa: preparación 5 min; Q3 1P 10–15 min; Q5a 1P 8–12 min; FPS c 1P en N1 7–10 min; Q4a 2P 10–15 min; un bloque 2P de Q3 o Q5a 10–15 min; anotaciones 5 min. Si un bloque se alarga, deja los siguientes como **SIN EVIDENCIA**. No fuerces un cierre dentro del tiempo previsto.

**Esta sesión no garantiza cerrar toda D-058.** La matriz completa de FPS b/c, con tres niveles, tres roles (Offline/Host/Client), tres repeticiones y 30 + 60 segundos cada una, ya ocupa **81 minutos**, sin preparación ni cargas. Los demás recorridos requieren partidas separadas. Las fichas siguientes permiten continuar la cobertura pendiente; no se pueden sumar sus resultados entre partidas para fingir T1 continuo. Un ensayo aislado de Q3 o un solo nivel FPS tampoco completa su matriz.

Para reducir un bloque de Q3 puedes sustituir `-Trial All` por `-Trial early`, `edge` o `late`, usando carpeta nueva. Registra exactamente cuál ejecutaste. Para FPS/Camuflaje se puede limitar `-Levels` a un nivel y dejar los otros pendientes. El comando de FPS c 1P ya limita la agenda a N1.

## Ficha 1 — Q3: R durante la salida de N1

**Tiempo orientativo:** 10–20 min por modo/operador con los tres ensayos; depende del recorrido. Primero 1P:

```powershell
.\tools\Run-D058Q3.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-1P
```

Después, en el bloque 2P, ejecuta host y cliente por separado:

```powershell
.\tools\Run-D058Q3.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-H
```

```powershell
.\tools\Run-D058Q3.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Trial All -OutputDirectory QA_Salida/D-058/B8b/Q3-C
```

1. Cada ensayo abre una campaña N1 nueva con tres vidas. En la pregunta `boss`, el operador indicado debe usar el disparo inicial 0, cambiar realmente una trampa con E, neutralizar al jefe por el entorno y verificar Empuje/Gravedad. Ruta y solución del jefe: **por confirmar**. Pulsa Enter en la consola después.
2. Espera el texto `Completa N1 y su salida. R se pulsa por ticks...`. Completa la salida normalmente. **No pulses R manualmente.** El lanzador programa la pulsación antes del límite (`early`), en el borde (`edge`) o después (`late`).
3. Observa la recuperación: debe quedar una sola vida menos. El lanzador espera además unos siete segundos para comprobar que la R retenida no causa otra recuperación. No hay otra pregunta: espera el siguiente ensayo o el resultado.

**PASA:** solicitud y destino validados, una sola vida perdida y sin segundo reinicio. Si la autoridad recibe R durante el aviso hasta su límite, conserva N1; si la carga ya ganó, llega a N2 y la nueva R conserva N2. En red, `edge` se juzga por la recepción real del host. **FALLA:** destino incorrecto, pérdida adicional, bloqueo o resultado distinto de PASA; anota ensayo y rol.

## Ficha 2 — Q5a: cerrar durante aviso y durante carga

**Tiempo orientativo:** 8–15 min por modo/operador; son dos partidas independientes.

```powershell
.\tools\Run-D058Q5a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-1P
```

```powershell
.\tools\Run-D058Q5a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-H
```

```powershell
.\tools\Run-D058Q5a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Cut Both -OutputDirectory QA_Salida/D-058/B8b/Q5a-C
```

1. En `boss`, realiza el prólogo N1, disparo inicial 0, cambio de trampa E y jefe ambiental; verifica Empuje/Gravedad. Pulsa Enter.
2. En `savedN1`, activa una estación N1 con E y espera **Guardado**, también en el otro jugador si hay dos. La estación guardada debe seguir siendo el destino de Continuar. Pulsa Enter.
3. Cuando la consola anuncie el corte, termina N1 y sal. El juego se cerrará automáticamente en `VictoryCountdown` (aviso) o `Loading` (carga). No lo cierres tú.
4. El lanzador reabre mediante Continuar. Sin moverte, observa si vuelves a N1 y a la estación guardada, con recursos y equipo restaurados. No hay pregunta para `resumed`; la captura es automática.
5. Repite los pasos cuando empiece la otra partida. `-Cut Both` cubre los dos cortes; no reutiliza la primera campaña.

**PASA:** ambos cortes vuelven a N1 y a su estación con el estado guardado y el validador aprueba. **FALLA:** aparece N2, estación/estado incorrectos, no reabre o falta evidencia de uno de los cortes.

## Ficha 3 — FPS c: expulsión, recuperación y R corto

**Tiempo:** por nivel y rol, tres ventanas de 30 s de calentamiento + 60 s de medida = **4 min 30 s mínimos**, más preparación. Reserva 7–10 min para N1 1P.

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Levels N1 -Load c -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSc-1P-N1
```

Los comandos 2P siguientes cubren N1–N3 y tres repeticiones por nivel: **13 min 30 s mínimos cada uno**, sin preparación. Para acortarlos usa `-Levels N1` y registra N2/N3 pendientes.

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Levels N1,N2,N3 -Load c -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSc-H
```

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Levels N1,N2,N3 -Load c -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSc-C
```

1. Antes de medir, prepara un circuito que permita expulsar y recuperar cuerpos y sostener acciones con cápsulas normales. Ubicación del circuito, forma de expulsar/recuperar y suministro suficiente: **por confirmar**; si no es practicable, registra el obstáculo para Claude.
2. La pregunta es `Prepara la carga; Enter inicia 30 s de calentamiento y 60 s de medición. Después enfoca Offline` (o `Host`/`Client`). Pulsa Enter sin texto y vuelve inmediatamente a la ventana del rol indicado.
3. Mantén el foco en ese juego durante los **90 s completos**; no vuelvas a la consola. Mantén gasto aceptado y cuerpos en movimiento en cada tramo de diez segundos. Expulsa/recupera cuerpos y usa R corto, soltando entre 1,5 y 4 s. Evita daño letal.
4. No cambies escena ni provoques derrota, carga de estación o game over dentro de la ventana: esas mediciones van separadas. Cuando acabe, el lanzador cerrará el caso y abrirá la siguiente repetición. Atiende de nuevo la misma pregunta.

**PASA:** tres ventanas válidas por nivel/rol, media de al menos 60 FPS, foco continuo, carga efectiva y evidencia de recuperaciones, sin cambio de escena/época/vidas. **FALLA:** carga ausente aunque los FPS sean altos, agotamiento que impide gastar, pérdida de foco, recuperación inválida o validador distinto de PASA. Las cifras antiguas «85/0» no acreditan esta candidata.

Para completar 1P en N2/N3, fuera del bloque N1:

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Levels N2,N3 -Load c -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSc-1P-N2N3
```

## Ficha 4 — Q2: conservar equipo y energía entre N1 y N2

**Tiempo orientativo:** 8–15 min por modo/operador.

```powershell
.\tools\Run-D058Q2.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -OutputDirectory QA_Salida/D-058/B8b/Q2-1P
```

```powershell
.\tools\Run-D058Q2.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q2-H
```

```powershell
.\tools\Run-D058Q2.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -OutputDirectory QA_Salida/D-058/B8b/Q2-C
```

Responde a cada captura con Enter, después de lo siguiente:

| Etiqueta | Qué hacer antes de Enter |
|---|---|
| `boss` | N1 desde cero: disparo inicial 0, cambio de trampa E, jefe ambiental y comprobar Empuje/Gravedad. |
| `savedN1` | Activar una estación N1 con E y esperar Guardado en ambos jugadores. |
| `beforeExit` | Recoger las partes deseadas y detenerse antes de salir, con el equipo/recursos que viajarán a N2. |
| `arrivedN2` | Salir normalmente y esperar N2 jugable en ambos, sin activar estación N2. |
| `savedN2` | Activar N2_S0 con E y esperar nueva confirmación de guardado. |

**Desde `beforeExit` hasta `arrivedN2`, ambos se limitan a salir y quedarse quietos:** no disparar, gastar energía, recoger cápsulas ni activar mecanismos/estaciones.

**PASA:** mismo recorrido N1→N2, equipo y revisión conservados, energía por plaza compatible con la regeneración permitida, llegada sin guardar y nuevo guardado solo tras N2_S0. **FALLA:** equipo/energía intercambiados o restablecidos indebidamente, guardado espontáneo al llegar o evidencia inválida. La disciplina anterior es necesaria para poder juzgarlo.

## Ficha 5 — Q6a: guardar, alterar y Continuar

**Tiempo orientativo:** 5–10 min por modo/operador. N2 se prepara mediante importación QA; esta ficha no acredita haber llegado desde N1.

```powershell
.\tools\Run-D058Q6a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-1P
```

```powershell
.\tools\Run-D058Q6a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-H
```

```powershell
.\tools\Run-D058Q6a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q6a-C
```

1. En `saved`, usa S1, preferiblemente N2 con receptor capturado. Recoge alguna parte, deja energía menor de 100 y guarda con E. Espera confirmación y pulsa Enter. Ruta a S1 y solución del receptor: **por confirmar**.
2. En `mutated`, cambia partes, gasta energía y mueve cajas **sin volver a guardar**. Pulsa Enter.
3. El lanzador cierra y reabre por Continuar; `resumed` se captura automáticamente. **No te muevas ni gires al reaparecer**, para que la captura inmediata conserve las poses de restauración.

**PASA:** se recuperan equipo, lógica y energía guardados, salud segura, vidas correctas y poses canónicas; las cajas libres vuelven al origen y el mecanismo capturado conserva su estado lógico. **FALLA:** persisten cambios sin guardar, faltan estados guardados, aparecen solapamientos o el validador rechaza las poses/recursos.

## Ficha 6 — T1 continuo: campaña completa

**Tiempo orientativo:** 20–40 min o más por recorrido; no cabe sumar los tres recorridos a la agenda corta. El límite de espera del comando es 3600 s, no una promesa de duración.

```powershell
.\tools\Run-D058T1.ps1 -Build Builds/D058-B8h/Fracture.exe -Preparation Continuous -Mode 1P -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-1P
```

```powershell
.\tools\Run-D058T1.ps1 -Build Builds/D058-B8h/Fracture.exe -Preparation Continuous -Mode 2P -Operator Host -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-H
```

```powershell
.\tools\Run-D058T1.ps1 -Build Builds/D058-B8h/Fracture.exe -Preparation Continuous -Mode 2P -Operator Client -TimeoutSeconds 3600 -OutputDirectory QA_Salida/D-058/B8b/T1-C
```

Sigue las preguntas en este orden; pulsa Enter sin texto tras cada acción:

| Etiqueta | Qué hacer y observar |
|---|---|
| `boss` | Prólogo N1 desde cero, disparo inicial 0, trampa E, neutralización ambiental del jefe y Empuje/Gravedad. |
| `grenadeReady` | Recoge DOS partes N1. F prepara la granada antes de instalar el arma; aún no recojas la tercera. |
| `grenadeRecovered` | G lanza; observa explosión/recuperación y recoge AMBAS partes en sus bancos nuevos. |
| `saved` | Recoge la tercera, verifica el arma N1, gasta energía y guarda con E en estación. |
| `defeated` | Derrota real: salud cero en 1P o ambos derribados a la vez en 2P. Espera restauración y exactamente una vida menos. |
| `N2boss` | Avanza normalmente a N2, neutraliza al Guardián, recoge 2001/2002/2003 y resuelve N2-R1. |
| `N3boss` | Avanza a N3, consigue Viento del jefe Z1, recoge 3001/3002/3003 y resuelve C3. |
| `final` | Resuelve las DOS fases ambientales de NEXUS y la salida; captura Final con las nueve partes instaladas. |

**Por confirmar:** compatibilidad del paso `boss` («verifica Empuje/Gravedad») con el posterior requisito de granada antes de la tercera parte; las fuentes no detallan esa secuencia jugable. También faltan rutas/soluciones de jefes, bancos, N2-R1, C3 y NEXUS. Si impiden seguir el orden, conserva el intento para Claude; no recojas la tercera antes de tiempo ni omitas la marca.

**PASA:** un único recorrido continuo N1→N2→N3→Final con todos esos hitos y resultado PASA. **FALLA:** menú/game over entre medias, campaña nueva, teletransporte, falta de granada/derrota/partes o marca ausente. T1 sintético automático no sustituye este recorrido.

## Ficha 7 — FPS b: acciones y cuerpos en movimiento

**Tiempo mínimo por comando:** 13 min 30 s, más preparar los tres niveles; tres repeticiones por nivel.

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Levels N1,N2,N3 -Load b -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSb-1P
```

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Levels N1,N2,N3 -Load b -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSb-H
```

```powershell
.\tools\Run-D058FPS.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Levels N1,N2,N3 -Load b -Warmup 30 -OutputDirectory QA_Salida/D-058/B8b/FPSb-C
```

1. Resuelve el jefe y prepara un circuito de acciones sobre cuerpos con cápsulas normales suficientes. Circuito y controles de habilidades: **por confirmar**. Este lanzador no genera energía infinita ni cápsulas sintéticas.
2. Ante `Prepara la carga; Enter inicia 30 s de calentamiento y 60 s de medición. Después enfoca Offline/Host/Client`, pulsa Enter sin texto y enfoca el rol indicado durante los 90 s completos.
3. Mantén gasto confirmado y cuerpos en movimiento en los seis tramos de diez segundos. No cambies escena ni vuelvas a consola. Repite ante cada nueva pregunta.

**PASA:** tres repeticiones válidas por nivel/rol, media ≥60 FPS, foco y carga sostenida. **FALLA:** cualquier ventana sin gasto/movimiento, sin foco o por debajo del umbral, aunque otras repeticiones pasen. No mezcles las ventanas de b y c.

## Ficha 8 — Camuflaje: esconderse, romperlo y ser capturado

**Tiempo orientativo:** 10–20 min por modo/operador para los tres niveles; depende de encontrar escondite y enemigo adecuados.

```powershell
.\tools\Run-D058Camuflaje.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 1P -Levels N1,N2,N3 -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-1P
```

```powershell
.\tools\Run-D058Camuflaje.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Levels N1,N2,N3 -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-H
```

```powershell
.\tools\Run-D058Camuflaje.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Levels N1,N2,N3 -OutputDirectory QA_Salida/D-058/B8b/Camuflaje-C
```

| Paso | Qué hacer | Respuesta a consola |
|---|---|---|
| `hidden` | Entra lento en un escondite y espera Camuflado al menos 1 s. Compañero fuera. | Enter tras verlo. |
| `exit` | Cuando se anuncie la captura automática, sal del volumen: debe pasar a Expuesto/Outside. | Ninguna; mantén el foco del juego. |
| `hiddenAgain` | Regresa despacio y espera Camuflado. | Enter. |
| `sprint` | Tras el anuncio automático, corre dentro: debe romperse el camuflaje. Tecla de correr: **por confirmar**. | Ninguna. |
| `hiddenFire` | Vuelve a Camuflado y selecciona 0 para disparo inicial. | Enter. |
| `fire` | Tras el anuncio automático, dispara con 0 seleccionado: Expuesto durante el bloqueo de 1 s. Botón de disparo: **por confirmar**. | Ninguna. |
| `chase` | Deja que un Centinela persiga al operador. | Enter con persecución activa. |
| `chaseHidden` | Entra lento y vuelve a Camuflado sin perder la misma persecución. | Enter. |
| `near` | Camuflado, espera enemigo en rango de captura, sin gracia y con salud suficiente. Cómo identificar rango/gracia: **por confirmar**. | Enter. |
| `caught` | Tras el anuncio automático, espera captura real: baja la salud mientras sigues camuflado. | Ninguna. |

Repite la secuencia al abrir cada nivel. **PASA:** todos los cambios y la captura real validados en cada nivel/rol. **FALLA:** camuflaje no se rompe, persecución/captura incorrectas o marca ausente. Si el escondite impide una captura próxima real, anota el objeto/nivel para Claude; no lo des por aprobado.

## Bloque 2P: cómo manejar las ventanas

Ejecuta ahora las variantes 2P de las fichas anteriores que correspondan a tu agenda, y las fichas 9 y 10. **Host** es quien crea la partida; **Client** es el compañero. Cada comando abre como máximo dos juegos en el mismo PC y organiza la sala, en región `sa`; no debes crear otra sala a mano. `-Operator Host` o `Client` indica quién realiza la acción bajo prueba. Si no puedes distinguir las ventanas, la identificación visual está **por confirmar con Claude** antes de actuar.

Fuera de FPS, cambia de ventana para jugar con el rol necesario y vuelve a PowerShell solo para las preguntas. Durante FPS, conserva siempre el foco del rol medido; el otro no requiere acciones simultáneas. Una prueba que exija ambos derribados debe mostrar ese estado realmente, aunque controles las ventanas por turnos. Estos resultados **no acreditan dos equipos ni una demostración entre dos laptops**.

## Ficha 9 — Q4a: impedir entrada durante fases cerradas (solo 2P)

**Tiempo orientativo:** 10–20 min o más; las ventanas de admisión son breves y puede requerir repetir.

```powershell
.\tools\Run-D058Q4a.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -OutputDirectory QA_Salida/D-058/B8b/Q4a
```

Empiezas con el host solo. **No hay preguntas Read-Host ni debes pulsar Enter**: lee el aviso `Provoca ... en el host` y actúa cuando aparezca, en este orden:

1. `closedVictory`: juega N1, resuelve el jefe y activa la salida para entrar en el aviso de victoria.
2. `closedLoading`: provoca una carga real. Ruta precisa para encadenarla después de la prueba anterior: **por confirmar**.
3. `closedRestore`: provoca una restauración real del host; por ejemplo, derrota real y recuperación. Cómo encadenarla en esta partida: **por confirmar**.
4. `closedGameOver`: agota las vidas del host mediante derrotas reales hasta game over. Pasos concretos y retorno tras las fases anteriores: **por confirmar**.

En cada fase el lanzador intenta unir un cliente automáticamente. Observa su rechazo explícito y que no llegue a jugar; el lanzador cierra ese intento antes del siguiente. No intentes conectarlo tú ni alargues artificialmente una fase.

**PASA:** cuatro rechazos explícitos, sin avatar del cliente y con host todavía cerrado al observar cada rechazo. **FALLA:** se une durante fase cerrada, falta rechazo o llega tarde. Un timeout o perder la fase por tardanza de conexión es **SIN EVIDENCIA / FALLA**; conserva el intento y repite con carpeta nueva si procede. No hace falta repetir por separado con `Operator Client`: los cuatro intentos ya están incluidos.

## Ficha 10 — Q4b: entrada tardía tras restaurar S1 (solo 2P)

**Tiempo orientativo:** 5–10 min por pasada. Aunque ponga Client, el historial de guardado/restauración siempre pertenece al host.

```powershell
.\tools\Run-D058Q4b.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Host -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q4b-H
```

```powershell
.\tools\Run-D058Q4b.ps1 -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Client -Levels N2 -OutputDirectory QA_Salida/D-058/B8b/Q4b-C
```

1. En `saved`, con el host solo, llega a S1, modifica progreso/partes/energía y guarda con E. Espera Guardado y pulsa Enter. Ruta a S1: **por confirmar**.
2. En `restored`, provoca una derrota real del host y espera restauración en esa S1. **No camines ni gires al reaparecer**. Pulsa Enter para capturar.
3. El lanzador abre al cliente y captura `joined` automáticamente. Deja ambos quietos: comprueba aparición separada, ancla/estado compartidos, equipo y recursos correctos.

**PASA:** entrada tardía replica inventario, lógica, salud segura, energía por rol y poses de S1 sin solapamientos, y el validador aprueba. **FALLA:** aparece al inicio en vez de S1, estado divergente o poses inválidas. Esta preparación N2 es sintética; no sustituye T1.

## Registro para entregar a Claude

Anota PASA solo si el resultado de la carpeta lo dice **y** no observaste un fallo. Si el juego falla aunque el JSON pase, marca FALLA y descríbelo. Usa «SIN EVIDENCIA» si no se ejecutó o se interrumpió; añade la carpeta exacta si cambiaste el sufijo. Para FPS/Camuflaje, detalla niveles y repeticiones en observaciones. El resumen de una familia no pasa mientras falte un caso requerido.

| Escenario / cobertura | 1P: PASA/FALLA/SIN EVIDENCIA | 2P Host: PASA/FALLA/SIN EVIDENCIA | 2P Client: PASA/FALLA/SIN EVIDENCIA | Observación y carpeta |
|---|---|---|---|---|
| Q3 early | | | | |
| Q3 edge | | | | |
| Q3 late | | | | |
| Q5a aviso | | | | |
| Q5a carga | | | | |
| FPS c N1, 3 repeticiones | | | | |
| FPS c N2, 3 repeticiones | | | | |
| FPS c N3, 3 repeticiones | | | | |
| Q2 | | | | |
| Q6a S1 N2 | | | | |
| T1 continuo | | | | |
| FPS b N1, 3 repeticiones | | | | |
| FPS b N2, 3 repeticiones | | | | |
| FPS b N3, 3 repeticiones | | | | |
| Camuflaje N1 | | | | |
| Camuflaje N2 | | | | |
| Camuflaje N3 | | | | |
| Q4a victoria/carga/restauración/game over (anotar cada una) | No aplica | | Incluido en Host | |
| Q4b S1 N2 | No aplica | | | |

**Pendientes adicionales de la QA mínima:** si no hay evidencia aparte de recursos agotados/recuperación sin bloqueo, derribo individual, R completo, regresión del laboratorio, ZIP extraído o dos equipos, déjalos expresamente SIN EVIDENCIA. La cobertura concreta y los pasos de laboratorio/ZIP no están detallados en los lanzadores consultados: **por confirmar con Claude**. Esta guía no acredita por sí sola el cierre de D-058.

## Lo que Claude corre solo: no lo repitas manualmente

B8e automatiza estos **11 casos**, que PASAN en Player (tanda `auto_07`). Claude conserva/revisa su evidencia y el humo aparte. B8h intentó automatizar Q6a y Q4b, pero en N2 la aparición sembrada queda cerrada por `Umbral_Aparicion` y las partes están ocultas o detrás de `Barrera_Magnetismo`, así que **las fichas 5 y 10 siguen siendo manuales**, igual que Q4a (motivos en `docs/QA/D-058/B8h_AUTO_INFORME.md`).

| Trabajo de Claude | Cobertura |
|---|---|
| Q5b con `-Auto` | Dos pasadas 2P; guardado previo del cliente, guardado del host, corte del host y vuelta limpia del cliente al menú conservando sus slots. |
| Q6b con `-Auto` | 1P, host y cliente: diez campañas y salidas normales por caso, recursos/censo/suscripciones y desmontaje. |
| T1 con `-Auto -Preparation Synthetic` | N2/N3 en 1P, host y cliente: seis casos de acción con gasto y movimiento. No sustituye T1 continuo. |
| Humo | N1–N3 en 1P/2P; arranque/perfil. No sustituye jugabilidad ni dos equipos. |

Comandos para Claude, cada uno de una línea; no forman parte de tu sesión manual:

```powershell
.\tools\Run-D058Q5b.ps1 -Auto -Build Builds/D058-B8h/Fracture.exe -Mode 2P -Operator Both -Levels N1 -OutputDirectory QA_Salida/D-058/B8e/Q5b-auto-01
```

```powershell
.\tools\Run-D058Q6b.ps1 -Auto -Build Builds/D058-B8h/Fracture.exe -Mode All -Operator Both -Levels N1 -OutputDirectory QA_Salida/D-058/B8e/Q6b-auto-01
```

```powershell
.\tools\Run-D058T1.ps1 -Auto -Build Builds/D058-B8h/Fracture.exe -Preparation Synthetic -Levels N2,N3 -Mode All -Operator Both -OutputDirectory QA_Salida/D-058/B8e/T1-sint-auto-01
```

```powershell
.\tools\Run-D058Humo.ps1 -Build Builds/D058-B8h/Fracture.exe -Levels N1,N2,N3 -Seconds 25 -Region sa -OutputDirectory QA_Salida/D-058/B8b/Humo-01
```

Claude puede revalidar carpetas con `-ValidateOnly` sin volver a abrir el juego. No uses `-Auto` en las fichas guiadas: no las convierte en automáticas.
