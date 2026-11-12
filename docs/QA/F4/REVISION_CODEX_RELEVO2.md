# Relevo 2 — Revisión de R-01, F4-03, F4-05 y R-02 a R-04

2026-11-12. Revisión estática, antes de corregir: rama `codex/F4-relevo2`, worktree limpio, HEAD `b7f0d66c48400d2abf1b909e13f28d5ae6e1030e`. Commits solicitados: `8f54b975355f17f34f0bf50f80a04047edabeb0f`, `ec642fb2397590ccd15d350bc5f0b5eeed0c2c48`, `ad711b248022914c1ac026b6f4f3f014e1c8e70e` y `b7f0d66c48400d2abf1b909e13f28d5ae6e1030e`. Padre del primero: `c9b6326c68f90ba42cca262fd5f6c21a714d86e9`. Se revisaron sus diffs de scripts y el contexto actual, sin atribuirles los commits intermedios. Las líneas siguientes corresponden a ese HEAD, antes de los ajustes del relevo.

## Hallazgos numerados por gravedad

### R2-01 — Alta — El HUD cambia el esquema de red respecto del paquete anterior

**Ubicación:** `Assets/01_Scripts/Networking/Fusion/NetAbilities.cs:30`, `Assets/01_Scripts/Networking/Fusion/NetLife.cs:33`, `Assets/01_Scripts/Networking/Fusion/NetMissionState.cs:21` (commit `b7f0d66`).

**Escenario:** el ejecutable de F4-04/F4-05 precede a este commit. Se añaden seis propiedades de habilidades, cuatro de vida y una de misión; además, `GravityReadyTick` queda después de los campos nuevos. El código nuevo ya no tiene el mismo esquema que ese ejecutable. Esto contradice la restricción de `RELEVO_CODEX.md` de conservar `[Networked]` para la prueba entre equipos. Los logs de host Editor + cliente build no identifican por sí solos el esquema/hash de ambos participantes. No se afirma que una conexión concreta haya fallado: falta certificar qué binarios se usaron.

**Sugerencia:** Claude debe identificar el commit y hash de cada binario, revisar el weaving y generar/distribuir un paquete común antes de certificar el nuevo HUD. Pregunta pendiente: ¿se autoriza sustituir el paquete previo por otro con este esquema, o se requiere compatibilidad con aquel? No revertir ni añadir propiedades unilateralmente.

**Estado:** anotado, sin corrección; exige resolver la compatibilidad y preparar/verificar la build fuera de este relevo.

### R2-02 — Media — Una ventana iniciada sin foco puede declararse válida

**Ubicación:** `Assets/01_Scripts/UI/FpsProbe.cs:48`, `:58`, `:81` (commit `ad711b2`).

**Escenario:** el proceso pierde el foco durante el calentamiento o arranca en segundo plano. El callback solo cuenta pérdidas mientras `_measuring`; si el foco ya era falso al empezar la captura y no cambia, `_focusLosses` queda a cero y el resumen escribe `valida=si`. No satisface el foco estricto del plan F4-05. Los CSV existentes no guardan el foco por frame, por lo que este escenario no se puede descartar retrospectivamente solo con ellos.

**Sugerencia:** registrar el foco al abrir la ventana y comprobarlo durante las muestras; invalidar si empezó o permaneció sin foco, conservando los datos y distinguiendo ese estado de las transiciones de pérdida.

**Estado:** corregido localmente en `FpsProbe`: se conserva foco inicial y se observa foco durante cada muestra/callback; `valida=no` si faltó. Repetir la prueba en Player iniciando sin foco y perdiéndolo durante la captura.

### R2-03 — Media — La sonda mezcla escenas y solo etiqueta la escena final

**Ubicación:** `Assets/01_Scripts/UI/FpsProbe.cs:40`, `:62`, `:77` (commit `ad711b2`).

**Escenario:** la conexión tarda más que el calentamiento, o durante los 60 s se vuelve al menú por F10 o pérdida del host. La sonda persistente suma frames de menú y misión/sala, pero exporta solo el nombre de la escena al terminar y puede declarar la ventana válida. Así se puede atribuir al gameplay una medición de otra carga.

**Sugerencia:** conservar la escena inicial y detectar cambios de escena activa durante la ventana; marcarla inválida y registrar el cambio. No descartar frames ni continuar presentando la serie como una sola escena.

**Estado:** corregido localmente en `FpsProbe`: suscripción a cambios de escena activa durante captura, invalidez y exportación de escena inicial/número de cambios. Desuscripción al deshabilitar. Falta prueba de transición en Player.

### R2-04 — Media — El foco y la retícula pueden sobrevivir al bloqueo de acciones

**Ubicación:** `Assets/01_Scripts/Networking/Fusion/NetAbilities.cs:43`, `:118`; consumidor `Assets/01_Scripts/Networking/Fusion/NetHud.cs:110` y `:120` (commit `b7f0d66`).

**Escenario:** al derribar al jugador, `InteractionService.SetActive(false)` borra `CurrentFocus`, pero los campos replicados conservan el objetivo/progreso anterior hasta otra simulación con input. La consulta de retícula sigue ejecutándose aunque el servicio esté inactivo. Tras victoria, el retorno temprano conserva indefinidamente el último foco/retícula. El HUD puede seguir invitando a mantener E o mostrando objetivo válido cuando las acciones están bloqueadas.

**Sugerencia:** limpiar los campos de presentación al desactivar la vida y antes del retorno por victoria; consultar el objetivo solo con el servicio activo. Conservar el último resultado real de habilidad y el bloqueo de gameplay existente.

**Estado:** corregido localmente en `NetAbilities`, sin cambiar propiedades `[Networked]`. Limpieza al desactivar vida y en victoria incluso sin input, y consulta de retícula condicionada al servicio activo. Probar derribo mientras se mantiene E, ausencia de input, victoria y posterior reinicio en ambos roles.

### R2-05 — Media — Volver al checkpoint en un mismo tick no reproduce reaparición

**Ubicación:** `Assets/01_Scripts/Networking/Fusion/NetFeedbackAudio.cs:57` (commit `ec642fb`; `LifeGeneration` disponible en `b7f0d66`).

**Escenario:** al soltar R entre 1,5 y 4 s, `NetLife.ResolveAfterTick` llama a `PlayerLife.RequestCheckpoint` y `TryRespawn` en el mismo paso si hay pose libre. `Downed` termina falso, igual que en el snapshot anterior; el audio solo observa ese booleano y pierde la reaparición. Offline sí recibe `PlayerRespawned`. Un intervalo sin snapshots también puede ocultar un ciclo completo de derribo/reaparición.

**Sugerencia:** además de la transición derribado → activo, detectar una generación de vida nueva que ya esté activa; mantener el baseline de entrada/reinicio para evitar sonidos históricos. No inventar un sonido de derribo para el checkpoint manual.

**Estado:** corregido localmente en `NetFeedbackAudio` con `LifeGeneration` existente, actualizando también el baseline de entrada/reinicio. Pendiente de escuchar/verificar en Player, también con reaparición bloqueada y entrada tardía.

### R2-06 — Media — El HUD/audio de red siguen consultando la escena cada frame

**Ubicación:** `Assets/01_Scripts/Networking/Fusion/NetHud.cs:87`, `:135`, `Assets/01_Scripts/Networking/Fusion/NetFeedbackAudio.cs:39` (persistencia de R-05 anterior, ampliada por estos cambios).

**Escenario:** el HUD busca globalmente la misión y reconstruye toda la presentación por `Update`; el audio deduce eventos de diferencias de snapshots. Incumple la comunicación por eventos de AGENTS/CONTRATOS y pierde transiciones intermedias no recibidas, aunque los valores finales sean correctos. No hay evidencia para cuantificar una caída de FPS por estas búsquedas.

**Sugerencia:** acordar un adaptador de presentación con entrega inicial, eventos de cambios confirmados y desvinculación por sesión; conservar render continuo únicamente donde lo necesite reloj/distancia. Pregunta: ¿se asigna este refactor y qué garantías se exigen para eventos transitorios entre snapshots? No introducir transporte nuevo ni cambiar arquitectura en este relevo.

**Estado:** anotado; requiere una solución acordada, no un arreglo local inequívoco.

### R2-07 — Baja — Duraciones no finitas pueden dejar la captura abierta indefinidamente

**Ubicación:** `Assets/01_Scripts/UI/FpsProbe.cs:34`, `:38`, `:64` (commit `ad711b2`).

**Escenario:** `-fracture-fps NaN` o `Infinity` puede superar la guarda `window <= 0`; la comparación de fin nunca se cumple y la lista crece mientras el proceso siga abierto. Un calentamiento infinito tampoco termina. Los argumentos válidos del acta no activan este caso.

**Sugerencia:** validar valores finitos y positivos y explicar el rechazo en el log. Añadir casos de argumentos inválidos cuando se asigne su corrección.

**Estado:** anotado, sin corregir por el límite del usuario a hallazgos altos/medios.

### R2-08 — Baja — El buzón aún acepta roles ajenos a Host/Client

**Ubicación:** `Assets/01_Scripts/Contracts/SessionLaunch.cs:32` (preexistente, R-07 de la revisión anterior; el commit `8f54b97` solo añade avisos).

**Escenario:** `Set((SessionRole)99, "sala")` se consume como válido y el consumidor toma la rama de cliente. Los botones y argumentos actuales solo producen Host/Client.

**Sugerencia:** validar explícitamente ambos roles si se asigna esta corrección. `Notice` y su consumo único no muestran este defecto.

**Estado:** arrastre identificado, sin corregir por severidad y sin presentarlo como regresión de estos commits.

## Cobertura y límites

- **R-01 / menú / SessionLaunch:** el gateway cierra el runner antes de publicar `Inactive`; el nuevo consumidor carga el menú con aviso, y `_qaArgsUsed` evita relanzar el argumento automático al regresar. Sin otro fallo claro en el diff. Se requieren cierre normal/abrupto, retorno durante conexión, cursor y consumo único en Player.
- **ProvisionalSounds:** ocho cues, caché de clips y emisor 2D persistente. La ruta batch actualiza contadores pero no reproduce audio; esos contadores no prueban audibilidad. Se aislará la generación de muestras para probarla sin dispositivo de audio, manteniendo fórmulas/duraciones. Mezcla, volumen, latencia y coste de creación inicial siguen sin escuchar/medir.
- **OfflineFeedbackAudio:** suscripción/desuscripción a habilidad, vida y misión revisadas junto con la inicialización del conductor en `Awake`; sin fallo alto/medio adicional demostrable en el flujo actual. El tipo de sonido se deduce de la selección de entrada, porque `ActionResult` no incluye la habilidad: sigue siendo una dependencia a vigilar si cambia el conductor.
- **NetHud / NetAbilities / NetLife / NetMissionState:** el tiempo procede del director y los estados de gracia/bloqueo y datos de recarga ya tienen origen real. R-02/R-03 anteriores están atendidos por inspección, sujetos a build/esquema coherentes y pruebas. R-04 tiene el caso residual R2-04. No se cambió física ni autoridad.
- **FpsProbe / F4-05:** método `Update` + `unscaledDeltaTime` distinto del callback de render de F2, reconocido en el acta; no certifica equivalencia. Ventanas b/c y cliente con foco propio siguen pendientes. Ver propuesta separada.

## Cambios y evidencia del relevo

Cuatro hallazgos medios corregidos: R2-02 a R2-05, con comentarios de origen. R2-01/R2-06 quedan pendientes de la aclaración indicada; R2-07/R2-08, sin corregir por el límite de severidad. Se aisló además la síntesis privada de muestras en `ProvisionalSounds` sin cambiar sus ocho fórmulas, amplitudes, duraciones, caché ni emisor, para cumplir las pruebas sin audio. No se modificaron `NetHud`, `NetLife`, `NetMissionState`, `MainMenuController`, `SessionLaunch`, `SessionDebugMenu` ni `OfflineFeedbackAudio`.

- `SessionLaunchTests`: ocho casos nuevos de avisos (vacío, consumo único, nulo/vacío que borran, sustitución e independencia respecto de la solicitud). Limpieza de ambos buzones por caso.
- `ProvisionalSoundsTests.cs`: dieciséis casos nuevos, dos por cue: duración/muestras, valores finitos, señal no silenciosa, amplitud limitada, extremos suaves, determinismo y contadores de reproducción intactos. Solo invocan generación privada por reflexión; no crean `AudioClip` ni llaman a `Play`.
- Sin cambios en `.asmdef`. El archivo nuevo necesita que Claude importe/versione su `.meta` antes de integrar.
- Roslyn/.NET 10.0.401 con referencias reales locales de Unity 6000.5.6f1 y Fusion: **nueve ensamblados de scripts y `Fracture.Tests.EditMode` compilan**, sin weaving. Advertencias CS0649 de campos serializados y CS0618 de búsquedas obsoletas; no demuestran referencias rotas en escenas.
- Ejecutor externo de NUnit: **95/95 casos puros, cero fallos**: SessionLaunch 21, SessionSnapshot 40, MissionSession 18 y ProvisionalSounds 16. De esos casos, 24 se añaden en este relevo. No equivale al Test Runner/EditMode ejecutado dentro de Unity.
- Evidencia local ignorada en `Temp/F4-relevo2-check/`: `Compile.ps1`, respuestas de Roslyn, ensamblados, `compile.log`, `PureRunner.cs` y `pure-results.log`. Se reutilizó el arnés del primer relevo cambiando su carpeta de salida y añadiendo el fixture de sonidos. Invocación de compilación mediante scriptblock con sustitución local de `$PSScriptRoot`, sin modificar la política de PowerShell. Ejecución: `dotnet Temp/F4-relevo2-check/PureRunner.dll`.
- El primer intento del ejecutor dio 87 aprobados/8 fallos de carga por faltar `UnityEngine.AudioModule.dll` administrada junto al ejecutor; se conserva en `pure-results-initial.log`. Copiar esa referencia local al directorio temporal resolvió los ocho casos sin cambiar el producto ni crear/reproducir audio.

No se ejecutó Unity, weaving, audio, red, build ni medición FPS. Los ajustes de foco/escena y las transiciones reales de HUD/audio solo tienen revisión estática/compilación externa: Claude debe repetir los escenarios de R2-02 a R2-05 en Player y ejecutar todos los EditMode. No requieren conexiones nuevas de Inspector; el esquema `[Networked]` permanece idéntico al HEAD recibido. La carga FPS b/c solo se propone en [PROPUESTA_FPS_BC.md](PROPUESTA_FPS_BC.md).

**En revisión — No verificado en Unity.** No autoriza integración ni modifica estados de checklist/PROGRESO. Sin commit, push, cambio/creación de ramas ni operación del Editor; solo cambios en este worktree.
