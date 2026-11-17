# F5-MAG — montaje y QA del prototipo

Base: `51646930dbf1b389f6751aa63c93d043c928695a`, rama `codex/F5-MAG-prototipo`.
**En revisión — No verificado en Unity.** Codex entrega código sin commit. Claude importa, revisa, monta y prueba en Unity 6000.5.6f1 / Fusion 2.1.4 antes de integrar. D-036 (4–8), D-039 (2, 11), D-041 (1, 5).

Actualización F5-fix1: la base actual `b77a1ba` ya contiene el banco montado en **`Assets/00_Scenes/Pruebas/Sandbox_Magnetismo.unity`**, copia de Mision_Laboratorio. Las instrucciones de montaje siguientes son históricas; no volver a montarlo en `Sandbox_Laboratorio`. Anclaje `+ (0;1;-9)`, compuerta `(-3,5;0;-12)`, aparición host `(3;0;-14)` / cliente `(5;0;-14)`, cajas por `NetWorldLayout` y prefab `Caja_Red_MAG_Sandbox`. Las correcciones se entregan en `codex/F5-fix1`, sin commit, escenas ni assets modificados.

## Banco de red sin teclado (F5-fix1; ejecutar por Claude)

Rehacer la build en `Builds/F5-fix1/Fracture.exe` e incluir el banco, el menú y los prefabs MAG actuales. No usar el ejecutable b77a1ba para probar código nuevo. Importar los `.cs` nuevos con sus `.meta`; no hacen falta componentes ni referencias nuevas. Ejecutar desde la raíz del proyecto, con directorio de evidencia nuevo:

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Start-CoopLab.ps1')))) `
  -Build ./Builds/F5-fix1/Fracture.exe -JoinDelay 6 -Seconds 45 `
  -HostArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-nosentinel','-fracture-automag','banco-host','-fracture-automag-prepare') `
  -ClientArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-automag','banco-cliente') `
  -OutputDirectory ./QA_Salida/MAG/F5-fix1-r1

Select-String -Path ./QA_Salida/MAG/F5-fix1-r1/host.log,./QA_Salida/MAG/F5-fix1-r1/client.log -Pattern '\[Magnetismo\]'
```

`Start-CoopLab` añade `-fracture-report` a ambos procesos y guarda logs/manifiesto; no requiere foco. El flag QA existente `-fracture-nosentinel` evita crear la amenaza del laboratorio copiado; no cambia IA ni el montaje. Quitar `-Seconds 45` y usar `-Seconds 0 -Visible` solo para inspección interactiva. Los guiones originales `banco-host`/`banco-cliente` arman su reloj al tener avatar, mundo magnético y dos jugadores; los nuevos guiones de F5-MAG-tardia arrancan sin esperar al compañero. Puede existir desfase de llegada entre procesos, por eso las acciones están separadas varios segundos.

`-fracture-automag-prepare` solo actúa en el host y exige `-fracture-automag`: mueve **una vez** la caja de `CatalogId=1` a `(0;0,5;-6,5)` (delante del imán: detrás, su colisionador decorativo bloquea la atracción), tras registrarse su pose original para reinicio; pone sus velocidades a cero y emite `[Magnetismo] QA_PREP ... preparacion_artificial`. Distancia al anclaje ≈2,5 m. Las otras cajas conservan sus poses de escena. Es un microcaso preparado: no demuestra transporte natural desde los 6+ m iniciales. Sin ese flag, el mismo tiro no se reorienta a la caja original lejana. El cliente nunca coloca cajas ni aplica fuerzas.

Los ángulos son yaw/pitch absolutos (pitch positivo mira abajo); ojos a 1,6 m sobre los pies. La secuencia pasa por `IScriptedPlayerInput → PlayerInputReader → NetInputMapper → NetAbilities → NetMagnetismWorld`, con deduplicación de polls y bloqueo normal por vida/victoria. No se llama a cargar/capturar/retirar/reiniciar directamente.

| Tiempo local | Operador / entrada | Pose y apuntado fijo | Resultado que hay que observar |
|---|---|---|---|
| 0–3 s | Ambos seleccionan `+`; host se aproxima por movimiento normal y ambos seleccionan `−` a los 3 s | Host converge desde `(3;0;-14)` a `(3;0;-10)`, yaw=0 durante la aproximación. Cliente permanece `(5;0;-14)` | Selección +/− por el lector; ningún disparo previo |
| 4 s | Cliente carga `−` | Caja preparada `(0;0,5;-6,5)`; yaw=−33,690°, pitch=6,96° | `Accepted`, cuerpo negativo; después `unido=True`, mundo `-=1`, mecanismo/puerta abiertos en ambos logs |
| 10 s | Host carga una segunda `−` | Caja de catálogo 4 `(6,5;0,75;-2)`; yaw=23,629°, pitch=5,56° | `Accepted`, `-=2`. Está fuera del campo del anclaje; no se fuerza su movimiento |
| 12 s | Host intenta la tercera `−` | Caja de catálogo 3 `(4,5;0,5;-1,7)`; yaw=10,244°, pitch=7,43° | `ChargeLimit` y `-=2`; esa caja continúa neutra |
| 14 s | Host pulsa retirada | Caja capturada `(0;1;-9)`; yaw=−71,565°, pitch=10,743° | `Accepted`, cuerpo libre/neutro, `-=1`, mecanismo cerrado en ambos |
| 17 s | Host pulsa reinicio magnético | Mismos ángulos; el reinicio no requiere objetivo | `Accepted`, `+=0`, `-=0`, `unido=0`, mecanismo cerrado; cajas recuperadas a poses registradas |

Si el host no llega a la pose en 3 s, un rayo queda obstruido o la caja no captura, conservar el fallo; no corregir automáticamente signos, fuerza, IA o resultados. Los logs `[Magnetismo]` publican mundo (recuentos/cupo/cuerpo unido/mecanismo/puerta/pendientes), cuerpo (ID/catálogo/polaridad/unión) y resultados por versión. Las versiones del resultado también se ven en los avatares remotos del cliente con `-fracture-report`. Comparar **la secuencia de estados**, no los tiempos de Render; no hay logs por frame ni tráfico adicional sin QA. No existe un comparador MAG que certifique automáticamente el banco: adjuntar logs y capturas de ambos roles.

La seguridad de poses ya no usa `Collider.bounds` del cuerpo propio. Usa geometría local y matrices; rechaza con resultado ocupado las jerarquías con cizallamiento (escala no uniforme + hijo rotado no ortogonal), incluso sin ocupantes. Esas jerarquías pueden dejar captura/recuperación pendientes: normalizar su montaje en el Editor. El banco actual con escala uniforme conserva su configuración. No se cambia el balance observado; véase [informe y comandos](../F5_FIX1.md).

## Entrada tardía, desconexión y sesión nueva (F5-MAG-tardia)

Base `0e8b0a9bbf39f2d09d2d2d9eba7ed0ab337933e1`, rama `codex/F5-MAG-tardia`, sin commit. **En revisión — No verificado en Unity.** Rehacer la build en `Builds/F5-MAG-tardia/Fracture.exe`, en ambos roles con los mismos scripts. Claude importa el nuevo `MagnetismQaOptions.cs` y versiona su `.meta`; no hay componentes, escenas, prefabs ni referencias nuevas que conectar. Ejecutar los siguientes comandos desde la raíz del proyecto con directorios de evidencia nuevos. Son cuatro ejecuciones independientes.

Los tiempos siguientes son **segundos del reloj automag desde que hay avatar local y mundo configurado**, nunca desde la apertura del ejecutable. El reloj no se detiene al salir el compañero. Los guiones de host comprueban que el runner es servidor y los de cliente que sea cliente. Las opciones inválidas registran error y no instalan un guion parcial. Sin `-fracture-automag`, no se instala entrada ni se automatiza el ciclo de sesión; MVP, N1 y laboratorio conservan su ruta habitual.

### A. Cliente llega después de cargar y capturar

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Start-CoopLab.ps1')))) `
  -Build ./Builds/F5-MAG-tardia/Fracture.exe -JoinDelay 25 -Seconds 70 `
  -HostArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-nosentinel','-fracture-automag','banco-host-solo','-fracture-automag-prepare') `
  -ClientArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-automag','banco-cliente-tardio') `
  -OutputDirectory ./QA_Salida/MAG/F5-MAG-tardia/entrada-r1
```

| Hito | Entrada y resultado esperado en `[Magnetismo]` |
|---|---|
| Host, sin cliente | `automag=banco-host-solo inicio ... participantes=1`. Camina a `(3;0;-10)` durante 0–3 s. A los 4 s dispara `−` a catálogo 1 preparado: yaw −40,601°, pitch 13,420°. `host resultado ... motivo=Accepted`; después catálogo 1 `polaridad=Negative unido=True`, `mundo +=0 -=1 ... unido=<ID> mecanismo=True abierta=True`. |
| Host, 10 s | Dispara `+` a catálogo 4 `(6,5;0,75;-2)`, yaw 23,629°, pitch 5,56°: `Accepted`; `+=1 -=1 cupo=2`, misma unión y compuerta abierta. Esta caja queda fuera del campo del anclaje y de la capturada. No hay retirada/reinicio mientras no haya llegado un compañero. |
| Entrada del cliente | `host QA_SNAPSHOT participantes=2` conserva `+=1 -=1` y el ID unido; los logs iniciales de mundo/cuerpos del cliente deben mostrar ese mismo estado, signos y catálogos. `cierre_pendiente=False recuperacion_pendiente=False`. No exigir que el cliente haya visto los estados intermedios anteriores a conectarse. El ID de `unido` debe corresponder al cuerpo catálogo 1 en ambos. |
| Cliente, 0–3 y 8 s | Camina a `(5;0;-10)`; a los 8 s pulsa retirada sobre catálogo 4, yaw 10,620°, pitch 5,962°. El **host** resuelve `resultado jugador=<cliente> ... motivo=Accepted`; ambos pasan a `+=0 -=1`, catálogo 4 `None/False`, catálogo 1 sigue `Negative/True`, mecanismo y puerta abiertos. No se usa RPC QA ni se carga/retira directamente en el cliente. |
| Host, 18 y 22 s desde detectar al compañero | Retira la pieza capturada (yaw −71,565°, pitch 10,743°) y luego pulsa reinicio magnético. Ambos `Accepted`: recuentos 0, unión 0, mecanismo/puerta cerrados, ambos pendientes `False`, cuerpos recuperados. |

La llegada se detecta por un segundo avatar válido del mismo runner, no por una suposición de 25 s exactos. Comparar las transiciones y las versiones por jugador; los instantes de Render y el orden entre líneas de mundo/cuerpo pueden diferir.

### B. Salida del cliente con una pieza capturada

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Start-CoopLab.ps1')))) `
  -Build ./Builds/F5-MAG-tardia/Fracture.exe -JoinDelay 6 -Seconds 45 `
  -HostArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-nosentinel','-fracture-automag','banco-host-desconexion','-fracture-automag-prepare') `
  -ClientArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-automag','banco-cliente-observador','-fracture-automag-quit','12') `
  -OutputDirectory ./QA_Salida/MAG/F5-MAG-tardia/desconexion-r1
```

El host prepara `−` a los 4 s y `+` a los 10 s como en A. El observador camina y no envía acciones magnéticas. A sus 12 s, `-fracture-automag-quit 12` cierra **la sesión**, mediante el mismo `RequestLeaveAsync` que la salida normal. No mata el ejecutable: el panel de sesión queda inactivo, lo que permite que `Start-CoopLab` mantenga vivo al host hasta el límite `-Seconds`. Este guion prueba salida ordenada, no caída de proceso ni timeout de transporte. El cierre solo se emite una vez y requiere guion cliente.

Esperar en cliente `QA_SNAPSHOT antes_salida_local` con `+=1 -=1`, unión y puerta abiertos; `QA_SESSION salida_solicitada`; `[Sesión] Closing`/`Inactive`; `QA_SESSION cerrada mundos_anteriores=0 cuerpos_anteriores=0`. En host: `QA_SNAPSHOT salida_jugador=...` y luego `QA_SNAPSHOT participantes=1`, ambos conservando cargas y unión. A los **6 s desde detectar que salió** retira catálogo 1: `Accepted`, `+=1 -=0 unido=0 mecanismo=False abierta=False`. A los **10 s desde la salida** pulsa reinicio: `Accepted`, `+=0 -=0 unido=0`, todos los cuerpos `None/False`, poses iniciales recuperadas y pendientes `False`. Debe seguir `Playing` con un jugador. No esperar logs del cliente después de cerrar su runner ni exigir una reentrada.

### C. Recibir pendientes ya existentes al entrar

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Start-CoopLab.ps1')))) `
  -Build ./Builds/F5-MAG-tardia/Fracture.exe -JoinDelay 25 -Seconds 55 `
  -HostArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-nosentinel','-fracture-automag','banco-host-pendientes','-fracture-automag-prepare') `
  -ClientArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-automag','banco-cliente-observador') `
  -OutputDirectory ./QA_Salida/MAG/F5-MAG-tardia/pendientes-r1
```

Este es un **microcaso con preparación artificial declarada**. Además de recolocar catálogo 1, el host crea dos colliders de 0,2 m, sin render ni estado de red: uno en la pose original registrada de catálogo 1 y otro en el centro del panel cerrado. Se anuncian como `QA_PREP ocupante=recuperacion/cierre ... preparacion_artificial`. Son ocupantes externos a la recuperación; no se modifica `GateClosePending`, `RecoveryPending`, los signos ni la simulación para producir el resultado.

El host carga `−` a los 4 s y debe capturar/abrir; no carga `+`. A los 16 s pulsa reinicio por el input normal: `Accepted`, cargas/unión 0, mecanismo inactivo, **puerta todavía abierta**, `cierre_pendiente=True recuperacion_pendiente=True`. Al entrar, el cliente debe mostrar esos mismos valores y cuerpos neutros/libres. No son simultáneos con una pieza unida: el reinicio libera la captura antes de esperar las poses seguras. A los 12 s desde detectar al compañero, el host desactiva y destruye exclusivamente los dos ocupantes QA (`QA_PREP ocupantes_liberados`); los pasos normales posteriores recuperan cuerpos y cierran la puerta. Ambos logs deben converger a `abierta=False cierre_pendiente=False recuperacion_pendiente=False` sin otra acción de reinicio. Los ocupantes también se limpian en Dispose. Esto comprueba replicación y resolución de pendientes; no demuestra una ruta natural para provocarlos jugando.

### D. Sesión nueva en el mismo proceso host

```powershell
& ([scriptblock]::Create([IO.File]::ReadAllText((Join-Path $PWD 'tools/Start-CoopLab.ps1')))) `
  -Build ./Builds/F5-MAG-tardia/Fracture.exe -JoinDelay 6 -Seconds 45 `
  -HostArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-nosentinel','-fracture-automag','banco-host-solo','-fracture-automag-prepare','-fracture-automag-new-session','20') `
  -ClientArguments @('-fracture-scene','Sandbox_Magnetismo','-fracture-automag','banco-cliente-observador','-fracture-automag-quit','8') `
  -OutputDirectory ./QA_Salida/MAG/F5-MAG-tardia/sesion-nueva-r1
```

El cliente sale a sus 8 s. A los 20 s del host, antes de su limpieza prevista por A, el host debe conservar `+=1 -=1` y la captura en `QA_SNAPSHOT antes_sesion_nueva`. Sigue `QA_SESSION nueva_solicitada`, cierre normal y `QA_SESSION cerrada mundos_anteriores=0 cuerpos_anteriores=0`. Tras un frame para concluir Destroy, aparece `QA_SESSION nueva_inicio automag_desactivado`: se crea otro runner Host con una sala nueva (nombre anterior truncado a 34 caracteres + `-mag2`, para evitar la liberación asíncrona del nombre en Photon). No se reutilizan runner, callbacks, reloj, preparación ni entrada QA anteriores.

Tras el segundo `[Sesión] Playing`, exigir nuevo mundo `+=0 -=0 cupo=2 unido=0 mecanismo=False abierta=False cierre_pendiente=False recuperacion_pendiente=False`; los cinco catálogos deben aparecer `polaridad=None unido=False`. No comparar IDs entre sesiones, pueden reciclarse. No debe haber nuevos disparos automag ni otra preparación. El cliente permanece fuera; no se prueba reentrada ni nueva conexión 2P en este proceso. Si el cliente sale muy tarde y el host lo desconecta al cerrar, conservar ese log y repetir: no sustituye el caso B. Este ciclo usa la misma escena, como salir y crear desde el panel; no prueba descargar/reabrir una escena.

### Evidencia, pruebas y límites

```powershell
Get-ChildItem ./QA_Salida/MAG/F5-MAG-tardia -Filter *.log -Recurse | `
  Select-String -Encoding UTF8 -Pattern '\[Magnetismo\]|\[Sesión\]'
```

`QA_SNAPSHOT` toma estado completo al cambiar participantes o antes de cerrar, aunque no haya variación magnética; `QA_CUERPO` añade catálogo/ID, signo, unión, vencimiento (0 = persistente) y posición. Complementar con las líneas habituales de mundo/cuerpo y resultados de ambos roles: una foto durante el spawn puede preceder al registro de todos los cuerpos. No hay nuevos logs, colliders ni acciones de sesión sin los argumentos correspondientes. Un `ChargeLimit`, `NoTarget`, `Blocked`, falta de captura, falta de un catálogo o pendientes que no se resuelven es fallo que conservar, no corregir mediante cambios de estado QA.

Verificación realizada por Codex: compilación C# externa de los nueve ensamblados del proyecto y `Fracture.Tests.EditMode`, sin errores; arnés .NET de lógica pura **257/257**, incluidas 27 pruebas de `MagnetismQaSequenceTests` (22 nuevas) y regresión de reglas/input. Evidencia local no versionada: `Temp/F5-MAG-tardia-check/compile.log`, `pure-results.log`. No ejecuta Unity, weaving, PhysX ni runners reales. Las dos nuevas pruebas de componentes, `DisposingCapturedSessionClearsPresentationAndNewSessionAcceptsLowerTicks` y `StatePublishesBothPendingFlagsAndClearsThemAfterPhysicalOccupantsLeave`, están compiladas y pendientes de EditMode en Unity, junto con la suite completa. Los seis bloques PowerShell del documento pasan análisis sintáctico, sin ejecutar sus comandos. No se identificó por inspección un defecto de replicación que justifique cambiar las reglas de producción; la validación de A–D y la ausencia de regresión observada quedan para Claude/QA. Adjuntar `run.json`, logs y capturas reales antes de marcar completado.

## Comportamiento propuesto para revisión de Claude

| Acción/dato | Prototipo |
|---|---|
| Selección | `1` empuje y `2` gravedad conservados; `3` magnetismo positivo; `4` negativo. Ambos signos por jugador. |
| Disparo | Clic izquierdo pone/cambia signo. Repetir el mismo signo no retira ni consume otra plaza. |
| Retirada | Clic derecho apuntando a una caja cargada, con magnetismo seleccionado. Cualquiera retira cargas del equipo. |
| Reinicio | Retroceso con magnetismo seleccionado: quita todas las cargas, libera el anclaje, cierra la compuerta y recupera las cajas a sus poses iniciales. No reinicia misión, jugador ni reloj. R mantiene su función del MVP. |
| Cupo | Dos positivas y dos negativas **por mundo/equipo**. Cambiar a un signo lleno se rechaza conservando la carga anterior. El HUD explica el rechazo. |
| Simultáneos | El host recoge intenciones y consulta rayos desde las poses finales del tick en `AfterTick`. Orden de resolución: PlayerId ascendente, secuencia ascendente; desempates por acción, objeto y signo. Con una plaza libre gana el menor PlayerId. Si ambos cambian una misma caja, el último comando válido de ese orden determina el signo final. Un reinicio válido tiene prioridad sobre todos los disparos de ese tick; esos disparos se rechazan y consumen su secuencia. |
| Fuerza | Opuestos atraen, iguales repelen. Fuerza lineal decreciente con distancia, cero desde el radio máximo. Cada pareja se visita una vez (`i < j`) y cada caja tiene una pareja adicional con el anclaje. Campos atraviesan geometría; disparos y cuerpos respetan oclusión/colisiones. |
| Mecanismo | Una caja opuesta al imán, dentro del radio y velocidad de captura y con pose de unión libre, se fija cinemáticamente en el punto de anclaje y abre una compuerta. Una sola pieza unida; desempate por ID de cuerpo ascendente. Retirar, cambiar signo o reiniciar libera la pieza y desactiva el mecanismo. |
| Recuperación segura | Si hay ocupantes externos en las poses iniciales, se liberan las cargas inmediatamente y se espera a que queden libres para recuperar las cajas juntas. Si alguien ocupa la compuerta, permanece abierta hasta poder cerrar; el HUD avisa. La captura tampoco introduce una caja en una pose ocupada. |
| Gravedad combinada | La caja conserva gravedad mientras viaja. Una caja capturada queda cinemática: `ManipulableBody` cancela su gravedad temporal por su comportamiento existente. Para empujar/aplicar gravedad a una pieza unida, retirar primero la carga. No se cambia el código ni el balance de gravedad del MVP. |
| Duración | Persistente: HUD/etiquetas muestran `∞`; vencimiento de red siempre 0. El asset reserva 12 s como alternativa **desactivada**, sin interruptor para habilitarla todavía. |

Valores iniciales de `MagnetismData`: alcance de disparo **10 m**, radio de campo **8 m**, fuerza por pareja **300 N**, fuerza acumulada máxima **450 N/cuerpo**, velocidad máxima **6 m/s**, cupo **2/signo**, captura a **0,65 m** y **≤6 m/s**. El adaptador también limita `Rigidbody.maxLinearVelocity` mientras hay carga y restaura su valor original al retirarla. Son valores de prototipo, pendientes de balance observado; no son cambios de reglas del MVP.

## Montaje común (solo Claude, solo Sandbox)

La escena actual `Assets/00_Scenes/Sandbox_Laboratorio.unity` conserva una composición antigua individual (`Jugador`, `Sistemas_Offline`); no presupone que ya exista la composición de red del laboratorio. Hacer el montaje en esta escena. No guardar modificaciones en `Mision_Laboratorio`, `Campana/N1_Experimento`, prefabs originales ni assets del MVP.

1. Importar los scripts y versionar sus `.meta` junto a cada `.cs` al integrar. Los asmdef existentes ya cubren las carpetas nuevas: Contracts → Gameplay/Physics/UI → Offline/Fusion. No hay dependencias nuevas ni asmdef modificados. Comprobar el weaving de `Fracture.Networking.Fusion`, ya registrado por el MVP.
2. Reunir jugador individual, `Sistemas_Offline`, cajas y Centinela individual bajo una raíz `Composicion_Offline`. Mantener `Entorno` y NavMesh comunes fuera de ella. Para este banco, desactivar el Centinela y dejar las referencias de misión/vida offline todas vacías, como admite el driver actual; no dejar una configuración parcial. Mantener la recuperación espacial de las cajas y su volumen del mundo de manipulación. Añadir una raíz vacía `Composicion_Red` para el siguiente apartado.
3. Crear `Selector_Modo` con el `ModeCompositionSelector` existente y asignar ambas raíces; guardarlas **inactivas**. Solo el selector activa una antes de Awake/OnEnable. Mantener el HUD común fuera de ambas raíces y un único `HudPresenter` del MVP.
4. Crear un asset **nuevo** con `Create > Fracture > Magnetism Data`, por ejemplo `Assets/_SO/Physics/Magnetism_Sandbox.asset`. Dejar los valores de arriba. Crear fuera de ambas raíces `Magnetismo_Sandbox` con `MagnetismSceneConfig`, activo; asignar ese asset, anclaje y mecanismo. `Ray Layers` debe incluir cajas, paredes, suelo y jugadores; inicialmente `Everything` (los rayos ignoran triggers).
5. Usar cinco cajas de prueba manipulables de 1 m, masa 25 kg, con colliders sólidos y `ManipulableBody` válidos para empuje/gravedad. Pueden ser copias locales de las cajas existentes; evitar duplicados físicos superpuestos. Añadir `MagnetismBody` a esas cinco cajas, ninguna al Centinela. Asignarlas en orden a `MagnetismSceneConfig.Offline Bodies` y a `OfflineTargetComposition.Initial Bodies`. Ejemplo en una zona libre: `(-3;0,5;4)`, `(-1;0,5;4)`, `(1;0,5;4)`, `(3;0,5;4)`, `(5;0,5;4)`. Adaptar el conjunto al suelo libre real del Sandbox si allí hay obstáculos.
6. Crear `Anclaje_MAG` con `MagnetismAnchor`, signo `Positive`, por ejemplo en `(0;2;9)`. Su Transform es **el centro final de la caja**, no el centro de la geometría visible del imán. Dejar espacio para la mayor caja, sin jugador, suelo ni sólidos en la pose de captura. Colocar un cubo decorativo del imán detrás (p. ej. `(0;2;10,2)`), sin Rigidbody dinámico y fuera del volumen de unión. No mover ni cambiar el signo del anclaje durante la partida.
7. Crear `Compuerta_MAG` con `MagnetismMechanism` y un hijo `Panel`, cubo con BoxCollider sin Rigidbody. Asignar `Panel`; offset local de apertura `(0;3;0)`. Ejemplo: panel de `(2;2;0,3)` centrado en `(6;1;9)`, con un **rodeo lateral permanente** y suelo fijo. No colocar jugadores ni apoyos obligatorios sobre el panel o la caja capturada. No añadir NavMeshObstacle en este banco sin sincronizarlo aparte.
8. Añadir etiquetas TMP de mundo, visibles y sin colliders, a cada caja y al imán: `MagnetismSignView` con `Source` = `MagnetismBody`/`MagnetismAnchor`, `Label` = etiqueta; `Fixed Anchor` solo en el imán. Neutral muestra `METAL ○`, cargado muestra signo/color y persistencia, y capturado `UNIDO`. Elegir tamaños/posición legibles desde 10 m; comprobar glifos `−`, `○`, `∞` y `·` en la fuente del proyecto. El indicador es independiente del resaltado y del brillo de gravedad; no sustituye materiales compartidos.
9. En el Canvas común añadir un TMP uGUI `Estado_MAG` de tamaño no nulo (p. ej. 900×90 a 1280×720, esquina inferior izquierda sobre los controles, tamaño 18, sin Raycast Target), con `MagnetismHudView` y su referencia `Text`. Evitar superponerlo a mensajes existentes. En el **mismo GameObject que tiene `OfflineSimulationDriver`** (`Jugador` en el Sandbox actual), añadir `OfflineMagnetismComposition`, asignando esta vista. El driver lo inicializa, entrega las intenciones y avanza el mundo una sola vez por paso. No añadir otro FixedUpdate para magnetismo.

## Composición Fusion mínima del banco

No exige copiar la misión del MVP a Sandbox. El banco puede usar el mundo sin misión que ya admiten `NetAbilities` y el gateway: sin estabilizadores, Centinela ni coordinador de misión, R no reinicia ese banco; Retroceso sí reinicia magnetismo. Si Claude prefiere una composición completa de misión copiada **localmente**, el evento de reinicio común de `NetMissionWorld` también limpia magnetismo, sin cambiar el progreso del MVP.

| Objeto nuevo/local | Componentes y referencias |
|---|---|
| `Composicion_Red/Mundo_Red` | `RaycastManipulationWorld` con oclusores/objetivos y volumen del Sandbox; `NetPhysicsWorld.World` a ese componente. `Layout` vacío para el banco mínimo (usar posiciones explícitas del gateway). |
| `Composicion_Red/Entrada_Red` | `PlayerInputReader` configurado con las mismas referencias a acciones y datos de movimiento que el individual, sin motor ni escritor físico local. |
| `Composicion_Red/Sesion` | `FusionSessionGateway` + `SessionDebugMenu`. `Player Prefab` = `Avatar_Red` existente; `Input` = `Entrada_Red`; `Layout` vacío, igual que `NetPhysicsWorld`. `Spawn Origin` = pies en suelo seguro, p. ej. `(0;0;0)`, con espacio para las dos cápsulas. `Sentinel Prefab` vacío. `Box Positions` = las cinco poses de arriba. |
| `Assets/02_Prefabs/…/Caja_Red_MAG_Sandbox.prefab` (copia nueva de `Manipulables/Caja_Red`) | Conservar `NetworkObject`, `NetworkTransform`, `NetManipulableBody`, `ManipulableBody`, `NetGravityState` y cuerpo/collider de red actuales; añadir `MagnetismBody`, `NetMagnetismBody` y etiqueta/signo como en offline. Escala 1, masa 25 kg y mismos datos/material físico que las cajas offline del banco. Asignar esta copia a `Gateway.Box Prefab`. Los clientes siguen siendo cinemáticos y sin simulación de cajas. |
| `Assets/02_Prefabs/…/Estado_MAG_Sandbox.prefab` (nuevo) | `NetworkObject` + **un** `NetMagnetismWorld`. Sin `NetworkTransform`: no tiene pose jugable. Asignar a `Gateway.Mission State Prefab`, que el host ya crea una vez por sesión, aunque este banco no tenga misión. No añadir otro mundo a la escena. |
| `Composicion_Red/Presentacion_MAG` | `NetMagnetismPresentation.Input` = lector de `Entrada_Red`; `Hud` = vista común `Estado_MAG`. Busca el mundo y avatar de su runner, entrega snapshots/resultados por eventos y limpia sus enlaces al salir. |
| `Composicion_Red/HUD_Red` | Para mantener también las casillas/retícula existentes: `NetHud.Presenter` al `HudPresenter` común. Las referencias de briefing, objetivos y compañero pueden quedar vacías en el banco mínimo. `OfflineHudComposition` debe quedar dentro de la raíz offline. |

Verificar que ambos prefabs nuevos figuran en la tabla de prefabs de Fusion. Rehacer **ambas builds** con los scripts/prefabs nuevos: `NetAbilities` tiene nuevas propiedades `[Networked]`. No mezclar ejecutables anteriores. No se cambia ni se copia ningún App ID. El mundo resuelve la configuración a través de la escena de `NetPhysicsWorld` (los prefabs pueden residir en la escena interna del runner).

El montaje automático se omite: el Sandbox de esta base aún no tiene ambas raíces y hacen falta referencias de entrada, máscaras, prefabs nuevos, tabla de Fusion y una zona físicamente segura. Esas conexiones requieren inspección de Claude en el Editor; no se guardan escenas ni assets desde este diff.

## Prueba corta 1P

1. Arrancar Sandbox en Offline; comprobar movimiento, `1` empuje y `2` gravedad como antes. Seleccionar `3` y `4`: cambia signo y el HUD muestra `+ 0/2 − 0/2`. Cargar dos cajas cercanas con signos opuestos y ver atracción; reiniciar, repetir con signos iguales y ver repulsión. Alejarlas más de 8 m: sin fuerza entre esa pareja.
2. Cargar dos cajas positivas: tercera positiva rechazada con aviso y recuento intacto. Hacer lo mismo con negativas. Clic derecho libera una plaza; cambiar de signo no borra el anterior si el signo nuevo está lleno. Esperar >15 s: ninguna carga vence.
3. Reiniciar; elevar una caja con `2` y luego cargarla negativa con `4` cerca del imán positivo. Ver atracción, etiqueta `UNIDO`, caja fija y compuerta abierta. Retirar carga: libera caja/cierra puerta. Retroceso restaura cajas, cargas y mecanismo. Comprobar también que se puede repetir todo el ciclo.
4. Ocupar una pose inicial y pulsar Retroceso: cargas libres, aviso de recuperación pendiente; salir de esa pose y verificar recuperación sin superposición. Ocupar el paso de la compuerta al retirar la caja: cierre pendiente; despejarlo y verificar cierre. Ocupar el punto de anclaje: no debe capturar encima del ocupante. Mantener siempre el rodeo y suelo seguros.

## Prueba corta host/cliente

1. Incluir Sandbox en una build de QA independiente, conservando el build de respaldo. Desde el menú existente se puede usar `-fracture-scene Sandbox_Laboratorio -fracture-host mag-f5` y, en otro proceso, `-fracture-scene Sandbox_Laboratorio -fracture-join mag-f5`; individual: `-fracture-scene Sandbox_Laboratorio -fracture-individual`. Las tres rutas ya existen. En el Editor Claude puede seleccionar la raíz Network antes de Play y usar `SessionDebugMenu`; nunca dejar ambas raíces activas.
2. Verificar cinco cajas, un solo mundo, `3/4` en ambos jugadores y mismos signos/recuentos/poses/compuerta en ambas pantallas. Con una plaza libre disparar simultáneamente desde ambos: resultado autoritativo estable y un aviso de límite; nunca tres cargas del mismo signo. Dos disparos sobre la misma caja: resultado conforme al orden definido arriba. Ambos pueden retirar la carga del otro y ambos pueden reiniciar.
3. Capturar una pieza desde el cliente; comprobar apertura y retirada en ambos. Reiniciar mientras el otro dispara: el disparo del tick del reinicio queda rechazado, el siguiente funciona. Repetir reinicio/carga varias veces para detectar deduplicación o secuencias mal reiniciadas. Comprobar límites de velocidad y que el cliente no recibe doble fuerza.
4. Salir cliente con una pieza capturada: el host conserva cargas/mecanismo y puede resolver solo. Reentrar: recibe signos, cupos y mecanismo actuales (incluido cierre/recuperación pendiente). Salir y crear otra sesión: sin cargas ni enlaces de la anterior. Si se monta la misión completa, probar además R 4 s y carga nueva después del reinicio común.

Guardar capturas de ambos roles y logs en esta carpeta, con base/HEAD, build y fecha. No marcar PASA sin observarlo.

## Regresión y evidencia de código

- Ejecutar los **1063 EditMode existentes más los nuevos** y los **11 PlayMode existentes**, conservar XML y consola. Los tres archivos nuevos suman 61 casos: 41 de reglas, 7 de entrada y 13 de composición/PhysX/vista. Los tests de red pura existentes conservan su asmdef y código.
- Ejecutar la regresión de `Mision_Laboratorio` y `Campana/N1_Experimento` en 1P y 2P: sin `MagnetismSceneConfig`, `3/4`, clic derecho y Retroceso no seleccionan ni ejecutan magnetismo; no hay texto nuevo ni cambio de empuje/gravedad/R. No añadir a esas escenas los componentes, etiquetas o prefabs del banco.
- Validación fuera de Unity por Codex: compilación C# de los nueve assemblies de juego y los tres assemblies de pruebas contra assemblies instalados de Unity 6000.5.6f1/Fusion 2.1.4 y referencias de paquetes ya compiladas, sin abrir Editor, sin weaving y sin build de Unity. Runner .NET: **173/173 pruebas puras** (48 nuevas de magnetismo y 125 de regresión). Las 13 nuevas pruebas de composición, todos los recorridos y la suite completa de Unity quedan pendientes de Claude. Logs locales ignorados en `Temp/F5-MAG-check/compile-final.log` y `pure-results.log`; no equivalen a evidencia de PlayMode ni de red real.

Riesgos por validar: balance con rozamiento y masas reales, legibilidad de etiquetas, orden de captura/publicación de poses de Fusion, cierre/recuperación con cápsulas reales, y carga de CPU/contactos. La regla es determinista con iguales muestras/ticks; **PhysX no se simula en clientes ni se presupone determinista entre máquinas**. Cambiar el anclaje o balance durante una sesión no está soportado por el prototipo.

## Inventario del diff

| Estado | Archivos |
|---|---|
| Nuevos, Contracts | `Assets/01_Scripts/Contracts/MagnetismState.cs` |
| Nuevos, Physics | `Assets/01_Scripts/Physics/MagnetismSettings.cs`, `MagnetismData.cs`, `MagnetismRules.cs`, `MagnetismSimulation.cs`, `MagnetismBody.cs`, `MagnetismAnchor.cs`, `MagnetismMechanism.cs`, `MagnetismSceneConfig.cs`, `MagnetismPoseSafety.cs` |
| Nuevos, Composition | `Assets/01_Scripts/Composition/OfflineMagnetismComposition.cs` |
| Nuevos, Fusion | `Assets/01_Scripts/Networking/Fusion/NetMagnetismWorld.cs`, `NetMagnetismBody.cs`, `NetMagnetismPresentation.cs` |
| Nuevos, UI | `Assets/01_Scripts/UI/MagnetismHudView.cs`, `MagnetismSignView.cs` |
| Nuevos, pruebas | `Assets/Tests/EditMode/MagnetismRulesTests.cs`, `MagnetismInputTests.cs`, `MagnetismCompositionTests.cs` |
| Nuevos, documentación | `docs/QA/F5/MAG/MONTAJE_SANDBOX.md` |
| Modificados, Contracts | `Assets/01_Scripts/Contracts/AbilityKind.cs`, `PlayerInputFrame.cs` |
| Modificados, Gameplay | `Assets/01_Scripts/Gameplay/AbilitySelection.cs`, `PlayerInputReader.cs`, `LocalTargetSelector.cs` |
| Modificados, Composition | `Assets/01_Scripts/Composition/OfflineSimulationDriver.cs`, `OfflineTargetComposition.cs` |
| Modificados, Fusion | `Assets/01_Scripts/Networking/Fusion/NetAbilities.cs`, `NetPlayerInput.cs`, `NetInputMapper.cs`, `PlayerSyncCallbacks.cs` |

Sin commits, escenas, prefabs, assets, `.meta`, asmdef, configuración de paquetes, registros de avance ni documentos de decisiones modificados por Codex.
