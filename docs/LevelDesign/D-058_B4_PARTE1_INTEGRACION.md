# D-058 B4, parte 1: dominio, formato y almacenamiento

Base: `089e6fc`, rama `codex/D058-B4`, worktree `.worktrees/codex-arn`.
Estado: **En revisión — No verificado en Unity**.
Sin commit: `git add` no pudo crear `D:/RV/Fracture/.git/worktrees/codex-arn/index.lock` por permisos. Los 15 archivos enumerados siguen nuevos y sin stage; ningún archivo previamente versionado fue modificado.
Encargo: §1, §2, §7 y §12 de `D-058_ESPECIFICACION.md`, leída desde el proyecto principal porque no está en esta base; informe B0 `QA_Salida/Codex/D-058/B0b.md`.

Se añaden exclusivamente archivos nuevos. No hay cambios en conductores, entrada, réplicas, escenas, prefabs, assets, paquetes, registros ni archivos `.meta`.

## Archivos

Rutas relativas a `Assets/01_Scripts/` salvo las indicadas:

| Área | Archivos nuevos |
|---|---|
| Contracts | `CampaignPersistentState.cs`, `CampaignSaveDocument.cs`, `CampaignSaveCodec.cs` |
| Missions | `CampaignSaveContent.cs`, `CampaignSaveRules.cs`, `SaveStationRules.cs`, `CampaignRestoreRules.cs` |
| UI | `CampaignSaveStore.cs`, `CampaignFileSlotStorage.cs` |
| Assets/Tests/EditMode | `CampaignSaveTestData.cs`, `CampaignSaveCodecTests.cs`, `CampaignSaveRulesTests.cs`, `SaveStationRulesTests.cs`, `CampaignSaveStoreTests.cs` |
| docs/LevelDesign | Este informe |

## Contratos

- `CampaignStationSnapshot`: foto inmutable con revisión propia, campaña, contenido, firma, nivel, estación y perfil; permisos y jefes; inventario, nueve partes, granada preparada; energía de ambos roles; objetivos y mecanismos canónicos; enemigos, frágiles, cápsulas y recompensas consumidas; alternativa y ciclo de cada parte; procedencia de importación y campaña terminada. Los arrays se copian y las identidades se ordenan.
- `LaunchRunId` conserva el `Guid` que necesita `CampaignLaunchContext`. `RunId` conserva la clave numérica B0. El constructor exige `CampaignActionContext.RunKey(LaunchRunId) == RunId`; no se intenta invertir el hash al continuar.
- `CampaignSaveDocument`, versión **2**: revisión de almacenamiento, foto de estación y `CampaignRunSnapshot` vigente. Una pérdida de vida puede crear otro documento con la misma foto y una revisión mayor. Las vidas no forman parte de `CampaignStationSnapshot`.
- El `CampaignSaveRecord` original de B0 sigue intacto, con su versión contractual 1. No es el formato v1 de progreso ni el formato binario v2. `Station.ToRestoreRecord` adapta al puerto B0, asignando identidades y generaciones de la sesión actual. La salud segura la aporta el adaptador; selección inicial base y ausencia de relojes/efectos antiguos. Offline usa energía del anfitrión y conserva sin consumir la reserva del compañero.
- `CampaignSaveContent` y `CampaignSafeRestoreProfile` son valores puros para ambas composiciones. Reciben datos convertidos de SO; no consultan escena, reloj, teclado, PlayerPrefs ni Fusion. Cada estación tiene tres IDs de poses de jugador, un nivel y listas cerradas de progreso admisible.
- `CampaignSavedObjectiveRule` expresa prerrequisitos, exclusiones y mecanismos requeridos. Un objetivo de receptor capturado debe incluir ID del mecanismo, estado, pieza, polaridad y pose canónica. Se rechaza tanto el objetivo sin captura como la captura sin objetivo o con cualquier campo distinto.
- El catálogo identifica los jefes y su nivel/concesión, las nueve partes, su arma y las ubicaciones alternativas ordenadas. Se comprueban permisos frente a jefes, armas frente a sus tres partes instaladas, reservas de granada, límites de recursos y correspondencia de ubicaciones/alternativas. Las ubicaciones de partes no se ordenan: su índice tiene significado persistente.

## Captura y confirmación

1. Crear una `SaveStationRules` por estación y época, con identidad/generación del objetivo; valores del futuro SO: **1 s y 2,5 m**.
2. El adaptador autoritativo llama `Advance` en cada paso, incluso al soltar E, apartar la mira, perder visión o caer derribado. Pasa tiempo de simulación, generación actual del jugador y resultados del rayo/distancia de autoridad. Las muestras deben ser consecutivas del conductor: dos timestamps aislados no demuestran continuidad de entrada.
3. La regla mantiene pulsaciones independientes para hasta dos jugadores y produce una intención por pulsación completa. El compañero puede estar lejos. Secuencias duplicadas, tiempos anteriores y contextos de otras épocas no avanzan la pulsación. Apartar la mira o cambiar la generación del objetivo corta el tiempo acumulado. Al desconectar, retirar el jugador; al cambiar de época, crear reglas nuevas.
4. Al final del paso, **después** de neutralizaciones, salud, recuperación y victoria, construir la foto completa y llamar `CampaignSaveRules.CanCapture`. Se vuelve a comprobar actor/generación, época, vidas y revisión vigentes, admisión, granada en vuelo, NEXUS y reinicio completo. Una foto nueva de estación lleva la revisión del nuevo documento; un documento de solo actualización de vidas conserva la revisión anterior de estación. Una recuperación colectiva/reinicio impide capturar ese paso.
5. Encolar la foto inmutable para E/S fuera de la simulación. Un único escritor serial conserva el orden de revisiones de estación y vidas. El contador de vidas y la foto se reúnen con el estado vigente; no reutilizar un documento antiguo para actualizar únicamente el mensaje de guardado.
6. `CampaignSaveStore.TrySave` valida el contenido, escribe/persiste y comprueba los bytes leídos. Solo su resultado confirmado permite mostrar **Guardado** y replicar la revisión confirmada. Un fallo devuelve **No se pudo guardar**. Guardar nunca mueve jugadores ni restaura el mundo actual.

## Almacenamiento y fallos

- Prefijo nuevo `fracture.campaign.save.v2.`; slots `0` y `1`. Para QA, proporcionar otro prefijo que comience por ese espacio, por ejemplo `fracture.campaign.save.v2.qa.D058B4.` y un directorio dedicado. No se consulta ni escribe la clave v1 ni las claves QA anteriores.
- Binario determinista con cabecera, versión, longitud y SHA-256 sobre cabecera/payload. Strings UTF-8 y tablas tienen límites; se rechazan duplicados, datos truncados, bytes sobrantes y valores no válidos. SHA-256 detecta corrupción accidental; no autentica ediciones deliberadas.
- Se lee y valida cada slot; se elige la revisión mayor. Un slot dañado permite recuperar el otro con diagnóstico explícito. Dos payloads distintos con la misma revisión bloquean el guardado. Si no queda ninguno válido, el estado es `Corrupt`, nunca `Missing`.
- Una cabecera futura reconocible en cualquiera de los slots protege **ambos** contra sobrescritura, aunque haya otro slot válido. Un error de lectura tampoco se interpreta como ausencia ni autoriza escritura.
- La autoridad Offline/host crea el almacén con permiso de escritura. El cliente no debe crear un escritor sobre su campaña local; el permiso `isLocalAuthority=false` también impide escribir/importar. El dominio no infiere autoridad de un `PlayerRef`.
- El backend de archivos recibe un directorio dedicado dentro de `Application.persistentDataPath` desde la composición. Escribe temporal en el mismo directorio, hace `Flush(true)`, verifica sus bytes y publica con `File.Move` inicial o `File.Replace` del slot anterior. Nunca borra primero el destino. Los temporales abandonados no se consideran registros. No hay fallback de replace a delete+move.
- El slot seleccionado como último válido nunca es el destino de la escritura siguiente. Fallos previos a publicación dejan el registro anterior intacto. Un backend defectuoso que publica bytes incompletos falla la lectura/verificación y conserva el otro slot.
- Límite explícito de confirmación: si la publicación atómica ya terminó y **la lectura final** falla, no se emite Guardado y el slot anterior sigue intacto. Una lectura posterior puede descubrir que el nuevo registro también era válido. Ese resultado incierto de E/S no implica rollback físico garantizado. La resistencia a corte eléctrico/errores reales del sistema de archivos requiere QA en el equipo de entrega.
- El contrato exige un solo escritor por directorio/prefijo. El lock ordena operaciones de una instancia; no es un protocolo entre procesos.

## Migración v1

Solo cuando `Load().Status == Missing`, interpretar el texto original mediante `CampaignSaveRules.TryImportV1(raw, nuevoGuid, saveId, ...)` y publicar mediante `CampaignSaveStore.TryImportV1`. Esta segunda operación vuelve a exigir que ambos slots v2 estén ausentes. Conservar íntegra la clave v1, incluso al fallar la importación.

Formato reconocido: `1|campaña|N1/N2/N3`, sensible al identificador exacto de campaña y nivel. Se empieza en el perfil S0 del nivel; vidas iniciales del catálogo (3), energía inicial (100), nueve partes disponibles, ninguna arma ni granada inventadas, permisos heredados según §7. La importación conserva `ImportedLevel`; cambiar después de nivel no concede nuevas físicas por haber sido importada. Una versión v1 futura o un nivel no admitido no se convierten en partida nueva.

## Restauración: enganches para parte 2

1. Construir un `CampaignRestoreRules` por partida. Validar documento antes de cargar. Al continuar, recuperar el `LaunchRunId` original y el contador `document.Run`; durante la partida usar el contador vivo, aunque el documento de la estación todavía contenga más vidas. El contador usado para planificar no puede tener época/revisión anterior al persistido. Si el proceso se cerró durante una recuperación, el adaptador de Continuar entra en `Preparing` con las mismas vidas/época/revisión persistidas y solicita la operación completa; no reanuda una aplicación a medias.
2. `TryPlan` valida intención de la época/generación vigente y la identidad de partida/estación. Produce una vez un plan para `WorldEpoch + 1`, con las **vidas vigentes**. Rechaza GameOver, otra partida, repetición de plan y desbordamientos. La foto puede proceder de una época histórica; la intención nunca se adapta de una época antigua a la actual.
3. Antes de preparar, entregar `plan.Station` a los adaptadores participantes que necesitan objetivos, mecanismos y mundo persistente; B0 solo transporta el DTO básico. Esa preparación no muta mundo ni publica concesiones. Registrar todos esos participantes en los puertos B0 existentes.
4. Usar `CampaignRuntimePorts.PrepareRestore(plan.Request, ...)`: cierra admisión e invalida la época antes de preparar participantes. Si una preparación falla, mantener cerrado y reintentar **el mismo plan** mediante B0, sin emitir otro plan ni otra época. Si Apply falla, mantener cerrado.
5. La carga sigue en los adaptadores/cargadores asíncronos existentes. `plan.Arrival(operationId)` conserva identidad, nivel y época nueva, exige soltar R y desactiva el guardado v1 por llegada. Acreditar llegada real de escena, misión y avatares; nunca tratar LoadScene como restauración instantánea. El `operationId` lo asigna el coordinador existente.
6. Los participantes de la parte 2 deben restaurar explícitamente enemigos, cuerpos, trampas, receptor, polaridad y poses canónicas; después progreso lógico, inventario, recursos y consumos. Sin E falsas ni reproducción de recompensas/neutralizaciones. Cancelar proyectiles, órdenes, reservas y efectos previos mediante los puertos existentes.
7. Resolver poses libres y sin solapamiento para ambos jugadores entre los tres candidatos estáticos, conceder gracia según los datos de vida y publicar una foto coherente. Solo entonces `ResumeAfterRestore`. El plan entrega IDs candidatos; no comprueba geometría ni teletransporta.

Pendientes concretos: `SaveStationData`, `SafeRestoreProfileData`, componente `SaveStation`, `OfflineSaveAdapter`, `NetSaveAdapter`, acceso desde menú/CampaignFlow y adaptadores, cola/avisos de E/S y réplica autoritativa de estación/revisión/confirmación. No están implementados en esta parte para respetar el paralelo con B1.

## Montaje y QA de Claude

- Importar los 14 `.cs` nuevos, generar/versionar sus `.meta` y ejecutar EditMode real antes de integrar.
- Crear perfiles/catálogos desde los datos de B1–B3, usando la firma real del perfil B0. No activar B4 completo con fuentes/participantes incompletos. IDs y semántica del contenido deben entrar en las firmas compartidas.
- Montar `N1_S0/S1`, `N2_S0/S1` y `N3_S0/S1`, con tres poses alternativas únicas y libres. Excluir C3 y NEXUS del perfil de N3_S1. Configurar la captura completa del receptor N2.
- En D-058, reemplazar la ruta de guardado por llegada v1 para todos los peers. Mostrar en menú **Continuar campaña del anfitrión**. El cliente consume fotos replicadas; no escribe su campaña local al unirse.
- B5 debe persistir cada modificación autoritativa de vidas con revisión creciente y la misma foto de estación. Si esa E/S falla, diagnosticar y no fingir que el contador ya quedó persistido. B6 aportará generaciones/ciclos/alternativas y estado preparado; nunca guardar granada en vuelo.
- La validación de inventario de esta parte comprueba estructura, partes instaladas, dos reservas y permisos. Al enlazar B3/B6, añadir también la validación de la receta concreta contra su catálogo real; este bloque no inventa recetas ni configura catálogos de escena.
- QA observado pendiente: cerrar/abrir en las seis estaciones, anfitrión con compañero distante, entrada tardía y reserva de energía, N2 capturado, fallo real de disco, N3_S1, recuperación/reinicio/derrota en 1P/2P, ausencia de cajas duplicadas/solapamientos y confirmación solo después de E/S.

## Evidencia local

Compilación externa con Roslyn y referencias Unity 6000.5.6f1/Photon existentes, sin abrir el Editor: **13 ensamblados, cero errores, 117 advertencias preexistentes**. Evidencia local en `Temp/D058-B4/compilacion.log`; respuestas de compilación y runner en ese mismo directorio.

Las suites se escriben como EditMode NUnit, pero aquí se ejecutan fuera de Unity mediante el runner puro: **308 casos pasaron, cero fallos; 55 casos nuevos de B4 y 253 de regresión**. Cubren serialización/validación, corrupción byte a byte y truncados, errores de escritura/lectura, protección futura, estación desconocida, receptor/objetivos incompatibles, vidas vigentes, época obsoleta, restauración repetida, migración e identidad de llegada. También hay prueba de escritura/reemplazo con el backend real de archivos en `Temp/`. Evidencia: `Temp/D058-B4/pruebas-puras.log`. Las 117 advertencias de compilación coinciden exactamente con las de B0. Esto no acredita PlayMode, weaving de Fusion ni QA en build.

Revisión estática de los archivos añadidos y comprobación de espacios finales, marcadores de conflicto y salto final: cero incidencias. `git diff --check` sin errores para los archivos versionados; los archivos nuevos se comprobaron además de forma explícita porque no fue posible añadirlos al índice.
