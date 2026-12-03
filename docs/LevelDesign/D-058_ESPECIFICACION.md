**D-058 — Especificación técnica de implementación, propuesta para revisión**

Base inspeccionada: `46222c795e906b5114bf458833abbeb07d4ca519`. Leídos AGENTS.md, las fuentes de diseño, los tres documentos indicados y el código de progresión, habilidades, vida, IA, misión, HUD y QA afectado.

**No he modificado archivos ni ejecutado Unity, builds o pruebas.** Los valores nuevos de este documento son valores iniciales de balance. Las concreciones sobre R, guardado cooperativo y recetas completan lo que el marco todavía no define; no se presentan como decisiones literales anteriores del usuario.

**1. Contrato resultante y correcciones al marco**

| Tema | Especificación |
|---|---|
| Inicio | Dispositivo base funcional con disparo aturdidor. No concede ninguna de las cuatro físicas. |
| Jefe de N1 | `Centinela_Z1`, antes de cualquier paso obligatorio que necesite Empuje. Se vence mediante una trampa de impacto activada con E, sin físicas desbloqueadas. |
| Recompensa de N1 | Empuje **y** Gravedad para todo el equipo. |
| Jefe de N2 | Guardián trasladado antes de N2-R1. Se vence con las físicas heredadas de N1. Concede Magnetismo. |
| Jefe de N3 | Centinela de Z1 incorporado por D-053, antes de C3. Se vence con Empuje, Gravedad y Magnetismo. Concede Viento. |
| NEXUS | Conserva sus dos fases ambientales y el desenlace. No concede una física necesaria para terminar N3. |
| Armas | Tres especializadas: cinético-gravitatoria, magnética y de viento. **Nueve partes en total**. La primera arma tiene dos modos; no se introducen doce partes ni se elimina una física. |
| Permisos | Los concede el jefe. Recoger o gastar partes no los revoca. |
| Inventario | Armas, partes y granada comunes al equipo; selección de arma y energía personales. |
| Granada | Dos partes reservadas temporalmente; una unidad común preparada. Las partes vuelven después de consumirla, con nueva generación y otra ubicación válida. |
| Vida | Salud personal; tres vidas compartidas de campaña. Derribo individual en 2P conserva la recuperación actual mientras quede un compañero activo. |
| Guardado | Estaciones manuales. Un jugador activo puede guardar el progreso común. El anfitrión conserva el guardado cooperativo. |
| Continuar | Recupera la última estación y su configuración segura; usa el contador de vidas actualizado, nunca el antiguo de esa estación. |
| Respaldo | D-053 cerrado y empaquetado por separado. D-058 no sobrescribe ese paquete. |

Estas reglas sustituyen, para el perfil D-058, las partes incompatibles de D-011, D-028, D-044, D-048 y D-051/D-053. Claude debe registrar las sustituciones concretas al integrar.

Hay dos incompatibilidades comprobadas que impiden aplicar el marco solo mediante assets:

- El permiso actual procede de las piezas y se hereda automáticamente por nivel: [DeviceAssemblyState.cs](/D:/RV/Fracture/Assets/01_Scripts/Contracts/DeviceAssemblyState.cs:106). En D-058 deben separarse permisos, partes y armas.
- El Guardián actual se libera al activar el receptor: [SentinelController.cs](/D:/RV/Fracture/Assets/01_Scripts/AI/SentinelController.cs:40). No puede conceder Magnetismo después de un encuentro que ya lo exige.

**2. Estructura compartida y límites de integración**

Se conserva D-041: Offline y Fusion Host Mode, con reglas compartidas y un único escritor de física.

Los contratos nuevos viven en `Assets/01_Scripts/Contracts/`:

| Archivo propuesto | Contenido |
|---|---|
| `CampaignActionContext.cs` | RunId, época de mundo, generación del jugador, secuencia e identidad/generación del objetivo. |
| `AbilityPermissionSnapshot.cs` | Máscara de físicas concedidas, revisión y origen del permiso. |
| `WeaponInventorySnapshot.cs` | Armas instaladas, estado de las nueve partes y granada común. |
| `PlayerResourceSnapshot.cs` | Salud, energía, selección y vencimientos personales. |
| `CampaignRunSnapshot.cs` | Vidas, fase de recuperación y referencia al último guardado. |
| `CampaignSaveRecord.cs` | DTO versionado del guardado y sus identificadores estables. |
| `IActionBudget.cs` | Reserva, confirmación y cancelación del gasto de una acción. |
| `ICampaignRestoreParticipant.cs` | Preparación y aplicación de una restauración completa. |
| `IStunnable.cs` | Aturdimiento temporal; ninguna operación de daño o neutralización. |

Los SO se convierten en valores inmutables al iniciar el dominio. Ninguna regla pura consulta escenas, `PlayerPrefs`, reloj global, teclado o Fusion.

`Gameplay` y `Physics` siguen comunicándose mediante contratos. Por ejemplo, Magnetismo recibe `IActionBudget`; no adquiere una referencia a `Fracture.Gameplay`. `Missions` no pasa a depender de Gameplay ni de AI.

Los conductores existentes siguen coordinando los pasos:

- Offline: `OfflineSimulationDriver` y `OfflineCampaignAdapter`.
- Fusion: `NetMissionState`, `NetMissionWorld` y `FusionCampaignAdapter`.

No se añade otro cargador de escenas ni un segundo coordinador que compita con `CampaignFlow`.

**Perfil y compatibilidad**

`CampaignFeatureData` tendrá inicialmente `Ruleset = D058`, versión de contenido `D058.1` y los sistemas activados explícitamente. El laboratorio del MVP y los bancos anteriores conservan el perfil existente.

Una escena marcada como D-058 con configuración incompleta debe bloquear su arranque con diagnóstico. La ausencia de configuración no puede conceder permisos ilimitados accidentalmente.

Cambiará el protocolo de entrada y de estado. Claude deberá reconstruir ambos Players e incrementar `NetworkContentVersion`. El token de conexión incluirá además la firma del perfil, las recetas y los datos compartidos relevantes.

**Orden autoritativo del paso**

1. Validar contexto, disponibilidad del jugador y peticiones de recuperación.
2. Si hay reinicio completo aceptado, cerrar admisión e invalidar las acciones pendientes.
3. Resolver acciones en orden estable por jugador y secuencia.
4. Avanzar efectos, física e IA; consumir neutralizaciones antes de comprobar capturas.
5. Resolver salud de **todos** los jugadores.
6. Decidir una sola recuperación colectiva si todos están derribados.
7. Confirmar objetivos, victoria y peticiones de guardado que sigan siendo válidas.
8. Publicar la foto final. Ejecutar E/S y cargas fuera de la simulación.

R completo gana frente a una victoria nueva del mismo paso. Una recuperación colectiva impide guardar o publicar concesiones de progreso que esa recuperación va a descartar.

**Replicación**

El estado persistente de juego se replica mediante propiedades `[Networked]`, con revisión explícita. Los RPC, si se usan para avisos transitorios, no transportan el único registro de una recompensa: una entrada tardía no recupera el historial de RPC. [Documentación de Photon sobre RPC](https://doc.photonengine.com/fusion/v2/manual/data-transfer/rpcs).

En Host Mode, el host mantiene la autoridad de estado y publica sus resultados; los clientes envían intención y presentan las fotos recibidas. [Documentación de Photon sobre autoridad y replicación](https://doc.photonengine.com/fusion/v2/manual/network-object).

**3. BLOQUE B0 — Respaldo, contratos y puntos de conexión**

**Dependencias:** ninguna. **Estimación:** Codex 4–6 h; Claude 3–4 h.

Claude identifica la build D-053 de respaldo, conserva ZIP, SHA-256, commit y evidencias. El HEAD inspeccionado incluye una integración cuyo mensaje declara pendiente su verificación en Unity; esta lectura no acredita que el respaldo esté ya cerrado.

Codex introduce los contratos anteriores y los puntos de conexión mínimos en entrada, servicios y conductores, manteniendo el comportamiento existente cuando D-058 está desactivado.

Datos iniciales de `CampaignFeatureData`:

- Perfil D-058 explícito por escena de campaña.
- Capacidades: nueve partes, tres armas especializadas, una granada común, dos jugadores y hasta ocho hitos.
- Revisión de contenido y firmas de catálogo.
- Ningún sistema se activa por detectar una malla o un nombre de GameObject.

**Offline/Fusion:** incorporar contexto de acciones y puertos de recursos, permisos y restauración. El host replica el perfil y su firma; una incompatibilidad impide jugar.

**HUD:** diagnóstico legible de contenido incompatible; sin mostrar datos internos al jugador durante una partida válida.

**Montaje de Claude:** SO del perfil, referencias en N1–N3, prefabs de red y versión de conexión. Importar y versionar `.meta` de scripts nuevos.

**EditMode:** perfil antiguo conserva permisos y recuperación; perfil D-058 incompleto falla cerrado; firmas estables ante reordenación; solicitudes de otra época o generación se rechazan.

**QA en build:** humo del laboratorio y N1–N3 en ambas composiciones antes de activar mecánicas nuevas. Este bloque no cambia todavía el recorrido D-053.

**4. BLOQUE B1 — Disparo inicial, jefes y desbloqueos**

**Dependencias:** B0. **Estimación:** Codex 10–14 h; Claude 8–11 h.

Reglas y archivos:

- `Gameplay/BaseShotService.cs`.
- `AI/SentinelStunRules.cs`.
- `Missions/BossUnlockRules.cs`, `BossUnlockData.cs`.
- `Physics/EnvironmentalTrapRules.cs`, `EnvironmentalTrap.cs`.
- Adaptadores nuevos `OfflineProgressionAdapter` y `NetProgressionAdapter`.

`BossUnlockRules` acepta una neutralización ambiental de la identidad configurada, una vez por época. No acepta desaparición del actor, desactivación del objeto ni un impacto del disparo inicial como recompensa.

`AbilityService`, selección, Magnetismo, Viento y los puntos de extensión pasan por la misma fuente de permisos. Los métodos actuales que reciben `DeviceAssemblySnapshot` conservan una adaptación para el perfil anterior.

**Disparo inicial**

Hitscan con presentación de bala; no requiere proyectiles físicos ni munición recargable.

| Dato | Valor inicial |
|---|---:|
| Alcance | 12 m |
| Intervalo entre disparos | 0,4 s |
| Coste energético | 0 |
| Aturdimiento de Centinela | 1,5 s |
| Inmunidad posterior | 2 s |
| Aturdimiento del Guardián | 0,75 s |
| Inmunidad posterior del Guardián | 3 s |
| Impulso sobre cuerpos ligeros | 3 N·s |
| Masa máxima para ese impulso | 15 kg |
| Velocidad máxima resultante | 1,5 m/s |

Los valores viven en `BaseShotData` y en el perfil de resistencia de cada actor.

Durante el aturdimiento no se navega ni captura. No se sustituye el estado físico de un actor manipulado ni se termina su adhesión. Los disparos durante un aturdimiento no lo prolongan. Neutralizado tiene prioridad sobre todos los controles temporales.

Al vencer el aturdimiento de un actor que estaba navegando, reanuda Search en su posición. NEXUS no admite aturdimiento del arma inicial.

**N1 sin físicas previas**

Se conserva `Centinela_Z1` como jefe y la barrera obligatoria de la sala B.

Claude monta dos puntos de caída de pesos sobre dos tramos visibles de su recorrido. Se reutiliza una caja existente y se añade otra al final del catálogo, sin desplazar identidades anteriores.

Cada peso tiene:

- `Rigidbody` de 10 kg y `ManipulableBody`.
- Posición armada aproximadamente 2,5 m sobre el corredor.
- Liberación mediante E desde una plataforma estática protegida.
- Caída física real; ningún script llama a `Neutralize`.
- Rearmado mediante E si falla el intento, condicionado a una pose libre.
- Restitución de gravedad y velocidades al rearmar.

La validación exige que el peso alcance el umbral real del Centinela. Con el perfil actual de 10 kg y 40 N·s se necesita al menos 4 m/s de velocidad normal de impacto; esto debe medirse en build.

Dos resoluciones: atraer al jefe bajo un peso y liberar en el momento adecuado, o aturdirlo bajo el otro y liberar. Ambas funcionan sin partes, energía ni físicas desbloqueadas.

Tras neutralizarlo, el equipo recibe Empuje y Gravedad. La caja caída puede utilizarse para el despeje posterior de B. Una trampa fallada siempre puede rearmarse.

**N2**

El Guardián conserva identidad y perfil pesado, pero pasa a Z1, antes del receptor. `SentinelData` incorporará una política de activación:

- `AfterReceptor`, predeterminada para el contenido anterior.
- `AtStart`, para el jefe D-058.

Se vence con una caja lanzada o mediante caída usando Empuje/Gravedad. No se exige Magnetismo. Su neutralización concede Magnetismo y abre el acceso al encuentro N2-R1.

**N3**

El Centinela de Z1 de D-053 concede Viento. Su acceso y neutralización solo requieren las físicas anteriores. S2 conserva su activación exclusiva de NEXUS.

**Offline/Fusion:** ambos adaptadores observan los mismos eventos de neutralización. El host replica máscara de jefes vencidos, permisos, revisión y aturdimientos con vencimiento por tick. Las trampas y sus cajas las simula exclusivamente la autoridad.

**HUD:** `BLOQUEADO — neutraliza al jefe`, aviso único de concesión, señal de aturdimiento y ayuda E de liberar/rearmar. Las entradas tardías reciben el estado sin reproducir recompensas antiguas.

**EditMode:** neutralización duplicada; actor equivocado; concesión al compañero y al recién llegado; restauración del jefe; aturdimiento sin acumulación; prioridad de adhesión/manipulación/neutralización; trampa rearmable y solicitudes obsoletas.

**QA en build:** resolver cada jefe en Offline, host operador y cliente operador; N1 con cero permisos; intento fallido y rearmado; dos recogidas/acciones simultáneas; R completo; entrada tardía antes y después de la recompensa.

**5. BLOQUE B2 — Energía, recargas y objetos frágiles**

**Dependencias:** B1. **Estimación:** Codex 8–12 h; Claude 5–7 h.

Reglas y archivos:

- `Gameplay/EnergyRules.cs`, `AbilityEconomyRules.cs`, `EnergyPickupRules.cs`.
- `Gameplay/EnergyData.cs`, `EnergyPickup.cs`.
- `Physics/BreakableRules.cs`, `BreakableProp.cs`.
- `Composition/OfflineResourceAdapter.cs`.
- `Networking/Fusion/NetPlayerResources.cs`, `NetResourceWorld.cs`.

**Datos iniciales**

| Dato | Valor |
|---|---:|
| Capacidad e inicio | 100 |
| Empuje | 10 |
| Gravedad | 20 |
| Carga magnética o adhesión aceptada | 15 |
| Viento | 25 |
| Retirar carga / Backspace | 0 |
| Cápsula | +25 |
| Neutralización ambiental | +20 por jugador presente |
| Demora de regeneración desde el último gasto | 3 s |
| Regeneración mínima | 5/s |
| Techo de esa regeneración | 40 |

El techo de 40 permite recuperar una combinación Magnetismo + Viento sin depender de una cápsula. Las demás combinaciones obligatorias también deben demostrarse desde ese presupuesto.

La regeneración funciona con el jugador activo; se suspende durante derribo, carga, recuperación colectiva y victoria.

**Cobro exacto**

El gasto no se añade únicamente a `AbilityService`: Magnetismo y Viento tienen caminos separados en `NetAbilities`.

Cada acción:

1. Valida contexto, permiso, selección, objetivo, recarga y cupo.
2. Reserva energía.
3. Aplica la operación.
4. Confirma el gasto si se acepta; lo cancela si se rechaza.

Una acción duplicada no cobra otra vez. Cambiar de signo cobra si cambia efectivamente la carga; repetir el mismo estado sin efecto no cobra. Los efectos activos no gastan energía por tick.

**Fuentes**

Cápsulas personales por recogida, validadas mediante E y rayo autoritativo. A energía completa no se consumen.

Cada objeto frágil tiene un ID estable y libera una cápsula de +25 una sola vez. Se rompe con un disparo inicial válido o un impacto ambiental de al menos 20 N·s. Su rotura no neutraliza enemigos.

La bonificación de neutralización no depende de atribuir un “último golpe”: cada jugador presente recibe +20 una vez. Entrar tarde no repite recompensas.

Backspace y la recuperación local de cajas no restauran cápsulas, objetos frágiles ni recompensas consumidas.

**Offline/Fusion:** reglas iguales; el host replica energía, revisión, objetos rotos y cápsulas disponibles/recogidas. Las recogidas simultáneas tienen un único ganador.

**HUD:** barra personal, coste de la acción seleccionada, `Energía insuficiente`, estado de regeneración y valor de la cápsula. Las ranuras distinguen permiso bloqueado, recarga y falta de energía.

**Montaje de Claude:** mínimo inicial por nivel de cuatro cápsulas sueltas y tres objetos frágiles, fuera de pasos obligatorios y alcanzables sin gastar energía. Una cápsula cerca de cada estación avanzada y una antes de cada combinación obligatoria.

**EditMode:** gasto al aceptar; rechazo sin gasto; reserva cancelada; dos órdenes en el mismo paso; regeneración independiente del framerate; recogida a capacidad; rotura y recompensa duplicadas; no regenerar derribado.

**QA en build:** agotar energía antes de B, N2-R1, C3 y NEXUS; esperar la regeneración y resolver. Cliente que recoge mientras dispara; último recurso recogido simultáneamente; reconexión sin rellenado gratuito.

**6. BLOQUE B3 — Tres partes, armas e inventario**

**Dependencias:** B1 y B2. **Estimación:** Codex 8–12 h; Claude 4–6 h.

Reglas y archivos:

- `Gameplay/WeaponAssemblyRules.cs`, `WeaponInventoryRules.cs`, `WeaponSelectionRules.cs`.
- `Gameplay/WeaponRecipeData.cs`, `WeaponProfileData.cs`, `WeaponPartPickup.cs`.
- Adaptadores `OfflineEquipmentAdapter` y `NetEquipmentAdapter`.
- Presentadores `InventoryPresentation` e `InventoryView`.

Se mantienen los IDs existentes y se añaden los restantes:

| Nivel | Partes | Arma |
|---|---|---|
| N1 | 1001, 1002, 1003 | Proyector cinético-gravitatorio |
| N2 | 2001, 2002, 2003 | Proyector magnético |
| N3 | 3001, 3002, 3003 | Proyector de viento |

Cada parte tiene estado y generación: `Available`, `Collected`, `ReservedForGrenade` o `Installed`.

Con tres partes libres y el permiso del jefe, el arma se instala automáticamente para ambos jugadores. Sus partes dejan de estar disponibles para recetas. No se desmonta un arma terminada para fabricar granadas.

**Mejora inicial:** consumo ×0,8: Empuje 8, Gravedad 16, Magnetismo 12 y Viento 20. Alcance, fuerza, duración, velocidades y cupos conservan los valores actuales. Así la mejora no obliga a rehacer las trayectorias de los encuentros.

Las transiciones llevan el inventario realmente obtenido. **No se conceden armas completas por entrar en N2/N3.** Se conservan también partes anteriores incompletas.

El estado actual de recogidas es monotónico y su réplica puede omitir cambios con igual cantidad: [NetMissionState.cs](/D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/NetMissionState.cs:100). El estado D-058 necesita `EquipmentRevision`; comparar época y cantidad resulta insuficiente para recetas y recuperación.

**Controles**

- `0`: disparo inicial.
- `1/2`: Empuje/Gravedad.
- `3/4`: Magnetismo positivo/negativo.
- `5`: Viento.
- La selección equipa la especializada correspondiente si está instalada; en caso contrario usa el modo del dispositivo base.
- `V`: alternar base/especializada para la física seleccionada.
- `Tab`: mostrar inventario.
- El inventario no pausa la simulación ni libera acciones sobre el mundo.

La autoridad valida arma y modo equipados. La mejora de consumo no depende de una selección únicamente local.

**Montaje de Claude**

- N1/1001: conservar las dos rutas elevadas de A; deja de conceder Empuje.
- N1/1002: conservar barrera del jefe y despeje de la escalera.
- N1/1003: reto de Gravedad en Z2 con un cuerpo que libera una escalera estática.
- N2/2001: conservar elevación y extracción del cuerpo retenido por el reborde.
- N2/2002: desplazamiento magnético hacia una cuna lateral.
- N2/2003: recorrido de Z3 con cobertura y despeje físico.
- N3/3001: conservar el reto de rampa de D-053.
- N3/3002: despeje con Viento antes de C3.
- N3/3003: apoyo estático de la antecámara, antes de las maniobras de NEXUS.

Ninguna parte especializada bloquea la campaña: la física básica del jefe basta para los encuentros obligatorios.

**Offline/Fusion:** inventario común, selección personal. El host replica las nueve identidades con estado, generación y ubicación; armas instaladas y selección de cada jugador.

**HUD:** tres armas con `0/3…3/3`, partes reservadas, granada común y arma personal seleccionada. Los avisos de piezas ya no anuncian concesiones de físicas.

**EditMode:** nueve IDs únicos; orden libre de recogida; receta incompleta; arma permanente; herencia real; generación antigua rechazada; réplica con igual cantidad y distinto estado; selección de arma no poseída.

**QA en build:** ensamblar cada arma desde ambos roles, entrada tardía con cero/dos/tres partes y transición con arma anterior incompleta. Comprobar el consumo 0,8 sin cambios en trayectorias.

**7. BLOQUE B4 — Estaciones, persistencia y restauración segura**

**Dependencias de desarrollo:** B0. **Activación completa:** B1–B3.  
**Estimación:** Codex 12–18 h; Claude 8–12 h.

Reglas y archivos:

- `Missions/SaveStationRules.cs`, `CampaignSaveRules.cs`, `CampaignRestoreRules.cs`.
- `Missions/SaveStationData.cs`, `SafeRestoreProfileData.cs`, `SaveStation.cs`.
- `UI/CampaignSaveStore.cs`.
- Adaptadores `OfflineSaveAdapter` y `NetSaveAdapter`.
- Cambios en menú, `CampaignFlow` y adaptadores de campaña.

El guardado actual solo conserva el mayor nivel alcanzado: [CampaignProgress.cs](/D:/RV/Fracture/Assets/01_Scripts/Missions/CampaignProgress.cs:10). No puede ampliarse añadiendo un ID de checkpoint a ese mismo texto.

**Activación**

E durante 1 s, a 2,5 m y con línea de visión. Basta un jugador activo. Guardar no teletransporta a nadie ni restaura el mundo en curso.

La foto se captura al final de un paso válido. Con granada en vuelo se rechaza temporalmente el guardado. N3 no permite guardar durante el enfrentamiento de NEXUS.

**Contenido persistente**

- Versión, campaña, RunId, revisión y firma de contenido.
- Nivel, estación y perfil de restauración.
- Permisos y jefes vencidos.
- Armas, nueve partes y granada preparada.
- Energía de los dos roles.
- Objetivos y mecanismos validados admitidos por el perfil.
- Enemigos neutralizados.
- Objetos frágiles, cápsulas y recompensas consumidas.
- Índices alternativos y ciclos de recuperación de partes.
- Contador vigente de vidas, separado de la foto de la estación.
- Indicador de campaña terminada.

No se guardan posiciones arbitrarias de cajas, velocidades, persecuciones, efectos temporales ni proyectiles.

**Almacenamiento**

Claves nuevas `fracture.campaign.save.v2.*`, separadas del progreso v1 y de las claves QA. Dos registros alternos con revisión y comprobación de integridad; se conserva el último registro válido.

`Guardado` aparece solo después de escribir, persistir y verificar la lectura. Un fallo deja el guardado anterior y muestra `No se pudo guardar`.

La E/S se hace fuera de `FixedUpdateNetwork` y fuera de resimulaciones. Las cargas usan las rutas asíncronas de los adaptadores actuales; `LoadScene` no acredita una llegada inmediata. [Documentación de Unity 6000.5](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/SceneManagement.SceneManager.LoadScene.html).

Una versión futura se protege contra sobrescritura. Un registro inválido no se transforma silenciosamente en una partida nueva.

**Cooperativo**

El host conserva el guardado común. El cliente ve estación, revisión y confirmación, pero no sobrescribe su campaña local al unirse a otra persona.

Roles persistentes: anfitrión y compañero. Los `PlayerRef` actuales solo identifican conexiones. Continuar en Offline utiliza los recursos del anfitrión; continuar en Fusion reserva los del compañero para cuando entre.

El menú debe decir: `Continuar campaña del anfitrión`. Esta concreción sustituye el guardado v1 por llegada de cada peer en D-058.

**Restauración**

Todos los tipos de recuperación completa pasan por la misma operación:

1. Cerrar admisión y bloquear acciones.
2. Crear una época nueva y cancelar órdenes, reservas, proyectiles y efectos anteriores.
3. Restaurar enemigos, cuerpos y mecanismos en poses canónicas.
4. Aplicar progreso lógico, inventario y recursos.
5. Elegir poses libres de jugadores y conceder gracia.
6. Publicar una foto coherente y confirmar disponibilidad.
7. Reabrir admisión.

`MissionDirector` y las reglas de mecanismos necesitan métodos explícitos de restauración lógica. No se simulan interacciones E falsas ni se reproducen eventos de neutralización para reconstruir un guardado.

En N2, guardar un receptor ya capturado exige restaurar su pieza, polaridad y pose canónica de captura. Poner únicamente el objetivo B a verdadero dejaría compuerta, mecanismo y física en estados distintos.

**Estaciones que monta Claude**

| Estación | Ubicación funcional |
|---|---|
| `N1_S0` | Refugio de aparición |
| `N1_S1` | Junto al checkpoint avanzado, antes de Z3 |
| `N2_S0` | Refugio de aparición |
| `N2_S1` | Puesto protegido de Z2, antes de cruzar G |
| `N3_S0` | Refugio de aparición |
| `N3_S1` | Puesto de observación anterior a C3 |

Cada estación tendrá tres poses estáticas alternativas. No comparten volumen con patrullas, cajas recuperables o recorridos de proyectiles.

N3_S1 conserva el progreso anterior a C3. Una derrota colectiva posterior repite C3 y NEXUS; el checkpoint individual de la antecámara sigue permitiendo recuperación individual en 2P.

**Migración v1**

Si solo existe progreso v1, Continuar comienza al inicio de su nivel:

- N2 hereda Empuje y Gravedad.
- N3 hereda además Magnetismo.
- Tres vidas y energía inicial.
- Ninguna arma especializada inventada.

La importación se identifica como tal y conserva el registro original. En partidas nuevas D-058, los permisos se transportan explícitamente.

**EditMode:** serialización y validación; corrupción; escritura fallida; versión futura; estación desconocida; vidas actuales frente a vidas antiguas; objetivos incompatibles; carga de otra época; restauración repetida; migración v1.

**QA en build:** cerrar y abrir después de cada estación; anfitrión que guarda estando el compañero lejos; cliente que entra después; guardado N2 con receptor capturado; fallo de escritura; restauración sin cajas duplicadas ni solapamientos.

**8. BLOQUE B5 — Salud, vidas, derribo, R y game over**

**Dependencias:** B4. **Estimación:** Codex 10–14 h; Claude 6–9 h.

Reglas y archivos:

- `Gameplay/PlayerHealthRules.cs`, `PlayerHealthData.cs`.
- `Missions/CampaignLivesRules.cs`, `CampaignRecoveryRules.cs`.
- `Gameplay/PlayerHazardVolume.cs`.
- Integración de `PlayerLife`, `NetLife`, ambos conductores y flujo de campaña.

`PlayerLife` conserva su responsabilidad de estado y generación. `PlayerHealthRules` decide cuándo la salud llega a cero. Se retiran del perfil D-058 las llamadas que derriban inmediatamente al detectar una captura.

| Dato | Valor inicial |
|---|---:|
| Salud máxima | 100 |
| Captura de Centinela | 25 |
| Intervalo de captura | 1,25 s |
| Invulnerabilidad después de daño | 1 s |
| Peligro de contacto | 25, intervalo 1 s |
| Vacío / fuera del volumen jugable | Letal |
| Derribo individual | 1,5 s |
| Salud tras reaparición individual 2P | 50 |
| Salud tras recuperación completa | 100 |
| Gracia de reaparición | 3 s |
| Vidas iniciales del equipo | 3 |

Sin regeneración pasiva de salud. Las cápsulas de energía no curan.

La captura conserva comprobaciones de estado, distancia, altura y oclusión. El aturdimiento impide capturar. Varios contactos del mismo paso no multiplican el daño fuera de la ventana admitida.

**Reglas de recuperación**

| Situación | Resultado |
|---|---|
| 1P llega a 0 | Una vida menos; restauración de la última estación. |
| Un jugador cae en 2P y queda otro activo | Reaparición individual tras 1,5 s, en su checkpoint, con 50 de salud y la misma energía. Sin perder vida común. |
| Ambos quedan derribados | Una sola pérdida de vida y recuperación común desde estación. |
| Se desconecta el único compañero activo | El host reevalúa el equipo y decide una sola recuperación. |
| Se agotan las vidas | Game over común; invalida la campaña avanzada como destino de Continuar. |

La decisión colectiva se toma después de evaluar todas las vidas y antes de reapariciones individuales. Se usa un `RecoveryId` para impedir dos pérdidas por muerte simultánea o callbacks repetidos.

Cada pérdida actualiza el contador durable fuera de la foto de estación. Cargar una estación antigua no repone vidas.

**R**

Para que R completo no permita evitar indefinidamente el sistema de vidas, esta especificación concreta:

- Soltar tras 1,5 s y antes de 4 s: recolocación individual, sin curar, recargar ni consumir vida. Conserva progreso.
- Con salud cero, R corto no reactiva al jugador ni adelanta la recuperación.
- Mantener 4 s: reinicio completo del **nivel actual**, consume una vida común y restaura la foto de entrada a ese nivel. Se pierden sus permisos, partes y armas obtenidos después de esa entrada; se conserva lo realmente heredado.
- El guardado manual permanece disponible, con el contador de vidas ya reducido.
- Si esa era la última vida, se ejecuta game over.
- Durante el aviso de victoria, pulsar R conserva la prioridad de reinicio y el mismo coste.
- Desde Loading no se acepta otra recuperación. Se exige soltar R al terminar.

El HUD debe avisar desde el inicio: `R 4 s — reiniciar nivel; consume una vida del equipo`.

**Game over**

El host publica un estado común de game over durante 5 s. Antes de permitir reanudar, deja persistida una campaña nueva de N1: tres vidas, disparo inicial y ningún permiso, arma o parte.

Después carga N1 mediante el flujo de campaña existente. Si se cierra la aplicación durante el aviso, Continuar conduce a esa nueva N1. El guardado avanzado anterior no vuelve a seleccionarse.

**Entrada tardía y reconexión**

- No se admiten durante recuperación colectiva, game over, victoria o Loading.
- El jugador nuevo recibe inventario y permisos comunes.
- Se mantiene el contador de recursos de su rol dentro de esa sesión; reconectar no rellena energía.
- La reconexión no recupera su checkpoint individual anterior.
- La aparición usa el ancla inicial de la sesión restaurada y una pose libre protegida.
- La generación nueva invalida disparos, E y R que estuvieran en vuelo.

**Offline/Fusion:** misma decisión de daño y recuperación. El host replica salud, energía, generaciones, derribo, vidas, causa y vencimiento de recuperación. Los proxies no ejecutan reapariciones.

**HUD:** salud personal, salud/derribo del compañero, vidas comunes, causa del daño, destino del retroceso y aviso de game over.

**Montaje de Claude:** peligros explícitos con datos; no convertir las acciones actuales de NEXUS en fuentes nuevas de daño. La dificultad procede de sus reglas existentes y de los peligros claramente montados.

**EditMode:** daño simultáneo; gracia; vacío; dos muertes en el mismo paso; desconexión; R y victoria; R mantenida entre cargas; vidas antiguas en guardado; game over repetido.

**QA en build:** matriz de la tabla anterior desde ambos roles, tres pérdidas consecutivas, cierre durante game over y Continuar. Recuperación de N2/N3 hacia una estación de un nivel anterior sin cambiar de runner innecesariamente.

**9. BLOQUE B6 — Granada y recuperación de partes**

**Dependencias:** B3 y B4; compatible con B5. **Estimación:** Codex 8–12 h; Claude 5–8 h.

Reglas y archivos:

- `Gameplay/GrenadeRecipeRules.cs`, `PartRecoveryRules.cs`.
- `Physics/GrenadeRules.cs`, `GrenadeAreaRules.cs`, `GrenadeProjectile.cs`.
- `Gameplay/GrenadeData.cs`, `PartRecoveryData.cs`.
- Adaptadores `OfflineGrenadeAdapter` y `NetGrenadeWorld`.

**Receta**

Con exactamente dos partes libres del nivel actual y su permiso ya concedido:

- `F` prepara una granada común y reserva esas dos partes.
- `F` otra vez la desmonta: devuelve las partes al inventario sin recolocarlas.
- `G` lanza la granada preparada.
- Recoger la tercera parte sigue permitido; para ensamblar con las tres hay que desmontar la granada o gastarla y recuperar las otras dos.
- Al cambiar de nivel, una granada preparada se desmonta automáticamente. No se dejan partes pendientes de reaparecer en una escena descargada.

No requiere energía. Las dos partes reservadas impiden fabricar otra simultáneamente.

**Lanzamiento**

Velocidad inicial 8 m/s más 2 m/s vertical; mecha de 1 s; radio de efecto 4 m. Integración y barrido de colisión en la autoridad. El proyectil no cuenta como cuerpo manipulable ni como impacto neutralizante.

Se consume al aceptar el lanzamiento, después de comprobar que la salida está libre. Una explosión sin objetivos válidos también consume el uso y devuelve las partes.

| Carga | Efecto inicial |
|---|---|
| Empuje | Hasta cuatro cuerpos, 60 N·s radiales horizontales, máximo 6 m/s y 80 kg. |
| Gravedad | Hasta cuatro cuerpos, duración 2,5 s, máximo 100 kg. |
| Magnetismo | Aplica el signo seleccionado a candidatos metálicos, respetando las plazas libres del cupo existente. |
| Viento | Selecciona un cuerpo admisible en el área y aplica una corriente normal de 3 s, respetando cupos personal y común. |

N1 permite elegir Empuje o Gravedad al preparar; N2 usa Magnetismo; N3 Viento.

Las cuatro cargas excluyen jugadores y actores enemigos. Pueden provocar neutralización mediante cuerpos del entorno. Viento y Magnetismo conservan sus requisitos de captura; no generan hitos por “haber explotado cerca”.

**Recuperación de partes**

Después de la explosión, salida del proyectil del mapa o cancelación terminal válida:

- Las dos partes pasan a `Available`.
- Incrementan su generación y ciclo de recuperación.
- Reaparecen en otro banco de posiciones.
- Una sola identidad de parte existe en cada momento.

Claude define al menos tres bancos por parte y segmento accesible. El host elige un banco distinto del anterior entre los que correspondan al estado de puertas y al lado accesible del jugador.

Si el volumen está ocupado, la aparición espera. Debe existir una alternativa segura alcanzable sin granada ni consumo energético; no puede quedar detrás de G cerrada en N2.

Se guardan banco y ciclo. Una restauración no vuelve a sortear posiciones. Los clientes reciben la elección del host.

**Offline/Fusion:** misma receta y selector puro; host replica estado de granada, proyectil, vencimiento, partes y ubicaciones. Una pulsación simultánea de G produce un lanzamiento.

**HUD:** `2 partes → F preparar granada`, carga elegida, unidad común, partes reservadas y aviso de recuperación. Avisar si el cupo de Magnetismo/Viento está ocupado.

**Montaje de Claude:** un prefab visual de granada y bancos alternativos en N1–N3, validados en ambos lados de las compuertas. Ningún banco utiliza cajas móviles como suelo.

**EditMode:** doble fabricación; doble lanzamiento; recoger tercera parte; desmontaje; proyectil perdido; recuperación duplicada; banco inaccesible; generación antigua; restauración con granada preparada.

**QA en build:** fabricar desde un rol y lanzar desde el otro; cambiar de nivel; desconectar al lanzador; lanzar con energía cero; fallar todos los efectos; recuperar ambas partes y ensamblar. Probar cada carga y los cupos llenos.

**10. BLOQUE B7 — Camuflaje, rivales Tripo y dificultad**

**Dependencias:** B1. **Estimación:** Codex 6–9 h; Claude 5–8 h.

Reglas y archivos:

- `Gameplay/CamouflageRules.cs`, `CamouflageData.cs`, `CamouflageVolume.cs`.
- `AI/SentinelDetectionRules.cs`.
- Integración en `SentinelSensor`, `SentinelBrain` y `SentinelController`.
- Adaptadores `OfflineCamouflageAdapter` y `NetCamouflageAdapter`.

**Camuflaje**

| Dato | Valor inicial |
|---|---:|
| Tiempo dentro del volumen | 1 s |
| Velocidad máxima para activarlo | 2 m/s |
| Multiplicador de alcance visual | 0,5 |
| Multiplicador del tiempo de detección | 2 |
| Bloqueo después de disparar | 1 s |

Salir, correr o disparar rompe el camuflaje. No anula proximidad, captura, oclusión ni una persecución ya establecida.

El sensor calcula el alcance por objetivo, nunca modificando globalmente el `SentinelData`. El alcance reducido no baja del radio de proximidad. El cerebro necesita recibir el multiplicador de detección del candidato; hoy captura un único tiempo en su constructor.

Las coberturas físicas siguen siendo necesarias. El volumen no convierte al jugador en “no disponible”, porque eso borraría indebidamente su relación con la IA.

**Rivales**

Los modelos M3/M4 encontrados en `_TripoRevision` todavía requieren importación y evaluación de Claude. Se usan como variantes de los comportamientos existentes; no se inventan pulsos de Anulador o Recolector a partir de su aspecto.

Montaje inicial:

- N1: tres actores actuales; el de Z1 pasa a jefe.
- N2: Guardián adelantado y un rival adicional M3 en Z2: cinco actores.
- N3: jefe de Z1, S1, S2 de NEXUS y un rival adicional M4 en Z2: cuatro actores.
- Identidades nuevas al final de los catálogos.
- Máximo objetivo: dos amenazas simultáneas por zona, con retirada posible.

Perfiles regulares iniciales:

| Nivel | Patrulla | Persecución | Alcance | Detección |
|---|---:|---:|---:|---:|
| N1 | 2,5 m/s | 3,8 m/s | 12 m | 0,3 s |
| N2 | 2,6 m/s | 4 m/s | 12 m | 0,3 s |
| N3 | 2,8 m/s | 4,2 m/s | 13 m | 0,25 s |

Se conserva inicialmente el umbral ambiental de neutralización de 40 N·s. El Guardián mantiene sus valores pesados actuales.

**Offline/Fusion:** la autoridad calcula el camuflaje desde poses y movimiento reales. Replica estado por jugador y revisión. Los clientes no alteran el sensor. Las variantes siguen la creación de actores de `NetWorldLayout`.

**HUD:** `Camuflado` y `Expuesto`, sin afirmar invisibilidad. Identificación visual coherente de jefe y variante.

**Montaje de Claude:** dos escondites útiles por nivel, con colisión y rutas de salida; mallas Tripo como hijos visuales del actor validado; ajustar NavMesh por los cambios jugables autorizados.

**EditMode:** entrar/salir; sprint y disparo; límites inclusivos; dos objetivos con distinto camuflaje; proximidad; persecución existente; inmunidad de aparición; perfiles válidos.

**QA en build:** esconderse desde ambos roles, comprobar que el enemigo cercano sigue capturando y que una persecución no desaparece instantáneamente. Recorrer las rutas con los actores adicionales y medir FPS.

**11. BLOQUE B8 — Adaptación de QA y cierre**

**Dependencias:** todos los bloques que permanezcan en la candidata.  
**Estimación:** Codex 5–8 h; Claude 8–12 h.

No se cambian los validadores para aceptar automáticamente el comportamiento nuevo. Se versionan por perfil y se conserva la validación D-053 del respaldo.

| Ruta | Qué deja de ser válido | Adaptación |
|---|---|---|
| **Q2** | Esperar guardado v1 por llegada en ambos peers; prólogo de permisos por piezas. | Prólogo de jefe D-058. Verificar transición autoritativa y transporte de estado. Guardado solo al activar estación; host escribe y cliente confirma revisión recibida. |
| **Q4a** | Solo conoce cierres durante victoria/carga. | Añadir rechazo durante restauración y game over; ningún avatar parcialmente admitido. |
| **Q4b** | Presupone checkpoint Inicio y recursos iniciales. | Verificar ancla de entrada de la sesión restaurada, permisos, inventario y recursos correctos. |
| **Q5a** | Exige progreso N2 persistido al llegar. | Sin estación activada puede seguir guardado N1. La llegada y el guardado pasan a ser evidencias distintas. |
| **Q5b** | Salida del host y menú. | Conservarlo; añadir que el cliente no sustituye su guardado local con una foto incompleta. |
| **Q6a** | Continuar produce un N2 limpio desde su inicio. | Activar estación avanzada, modificar mundo/energía/partes, cerrar y verificar la restauración canónica declarada. |
| **Q6b** | Censo anterior de objetos persistentes. | Diez ciclos incluyendo estado de campaña, recursos, guardado y suscripciones; convergencia al censo declarado del perfil. |
| **Q3** | Reinicios sin coste y repetición de ensayos sobre el mismo contador. | Mantener pruebas early/edge/late; comprobar una pérdida de vida y aislar cada ensayo para no provocar game over incidental. |
| **T1** | Recoger 1001/1002 concede Empuje/Gravedad. | Nuevo prólogo real de jefe. Las piezas pasan a progreso de arma. |
| **Humo** | Ausencia de errores sin comprobar nuevos sistemas. | Exigir perfil listo, autoridades correctas, estado inicial y réplica coherente. Sigue sin certificar jugabilidad. |
| **FPS b** | Activaciones sostenidas sin coste energético. | Aprovisionamiento QA explícito con cápsulas e interacciones normales, o carga natural medida con sus aceptaciones reales. |
| **FPS c** | Repetir caídas indefinidamente sin agotar vidas. | Separar estrés físico con R corto de mediciones de derrota, restauración y game over. |

**T1 necesita dos evidencias distintas**

El prólogo actual ya declara teletransporte artificial y no valida D-053: [EquivalenceDevicePrologue.cs](/D:/RV/Fracture/Assets/01_Scripts/Contracts/EquivalenceDevicePrologue.cs:7).

Se mantienen:

- **Recorrido continuo D-058:** sin teletransporte, permisos inyectados ni barrera desactivada. Usa disparo inicial, trampa, concesión del jefe y avance normal.
- **Preparación sintética para regresión:** puede cargar una configuración QA declarada. No acredita el jefe, la búsqueda de partes ni la campaña completa.

El recorrido de aceptación D-058 añade las nueve partes, una granada y recuperación, guardado y al menos una derrota colectiva. No basta con completar T1 después de preparar permisos artificialmente.

**FPS**

Conservar tres repeticiones, calentamiento y ventanas de 60 s con foco por rol.

Para sostener la misma carga física de b, el banco calcula de antemano las cápsulas necesarias según las acciones previstas. Cada cápsula usa las reglas normales y un ID único; el informe identifica el suministro como sintético.

En c:

- Mantener expulsión/recuperación de cuerpos.
- Usar R corto para el estrés repetido de recolocación.
- Medir por separado derrotas reales, carga de estación y game over, sin mezclarlos con una ventana que el cambio de escena invalida.
- Conservar c antiguo sobre el respaldo para comparación histórica.

Registrar acciones aceptadas, efectos efectivos, foco, frames y errores. Una ventana sin carga no pasa por tener muchos FPS. Las cifras anteriores no certifican D-058 ni conservan automáticamente el antiguo “85/0”.

**Pruebas EditMode adicionales**

Archivos propuestos:

- `D058ActionContextTests`.
- `D058ProgressionTests`.
- `D058EnergyAdmissionTests`.
- `D058EquipmentReplicaTests`.
- `D058SaveRestoreTests`.
- `D058TeamRecoveryTests`.
- `D058GrenadeRecoveryTests`.
- `D058CamouflageTests`.
- `D058QaContractTests`.

Casos transversales obligatorios: revisiones fuera de orden, cambios con igual cantidad de partes, órdenes anteriores a una recuperación, recogida/fabricación/lanzamiento simultáneos y restauraciones repetidas.

Los tests estructurales afectados se sustituyen con cobertura equivalente. No se convierten fallos nuevos en CONOCIDA ni se eliminan comprobaciones porque cambió el censo.

**QA mínima de candidata**

- Menú → N1 → N2 → N3 → final en Offline.
- Mismo recorrido con host operador y cliente operador.
- Cada jefe antes de su física necesaria.
- N2-R1, C3 y las dos fases de NEXUS.
- Recursos agotados y recuperación sin bloqueo.
- Guardar, cerrar, Continuar y entrada tardía.
- Derribo individual, muerte simultánea, R corto/completo y game over.
- Regresión del laboratorio.
- Humo, FPS y ejecución del ZIP extraído.

Las pruebas de dos procesos en una máquina no se presentan como pruebas de dos equipos. Lo que quede sin ejecutar permanece **SIN EVIDENCIA**, conforme al riesgo aceptado por el usuario.

**12. Dependencias y trabajo paralelo**

Orden de integración:

`B0 → B1 → B2 → B3 → B4 → B5`

Además:

- B6 requiere B3/B4.
- B7 requiere B1.
- B8 cierra el conjunto conservado.
- B4 puede desarrollarse desde B0; sus integraciones se activan cuando existan los estados que restaura.

Máximo dos bloques Codex activos y dos terminados pendientes de integrar. Ningún tercer bloque puede aumentar esa cola.

| Trabajo paralelo permitido | Restricción de archivos |
|---|---|
| B1 + reglas/codec de B4 | B4 trabaja en archivos nuevos de guardado; no toca conductores compartidos todavía. |
| B2 + reglas/vistas de B3 | B3 no modifica `AbilityService`, `NetAbilities` ni entrada hasta integrar B2. |
| Integración B4 + B7 | B7 posee AI/camuflaje; B4 posee campaña/guardado/menú. |
| B5 + B6 | B5 posee vida/recuperación; B6 usa los contratos de acción y restauración ya fijados. |
| Correcciones de juego + autoría de QA | Se congelan fuentes y se crea una build identificada antes de ejecutar QA. |

Las modificaciones a entrada, `OfflineSimulationDriver`, `NetAbilities`, `NetMissionState` y réplicas se aplican **secuencialmente**, con base actualizada antes de la siguiente delegación. Un parche pendiente sobre esos archivos no se deja en otro bloque concurrente.

**13. Calendario propuesto, 3–9 de diciembre**

| Fecha | Codex, máximo dos bloques | Claude |
|---|---|---|
| **3 dic** | B0; iniciar dominio/codec B4 tras fijar contratos. | Cerrar y preservar D-053; SO del perfil y preparación de estaciones. |
| **4 dic** | B1; continuar B4 en archivos nuevos. | Trampas N1, adelanto del Guardián, jefe N3 y primeras pruebas de permisos. |
| **5 dic** | B2; B3 en archivos independientes. | Energía/recargas, prefabs de armas y prueba de los encuentros con presupuesto limitado. |
| **6 dic** | Enlace B3/B4; B7. | Guardado/restauración N1–N3, inventario, camuflaje y variantes. |
| **7 dic** | B5 y B6. | Salud/vidas/R; granada, bancos alternativos y recorrido completo provisional. |
| **8 dic** | Correcciones y B8; nada nuevo después del corte. | Matriz de recuperación, regresión, FPS y cierre de contenido. |
| **9 dic** | Correcciones de candidata y revisión del diff añadido. | Build final, ZIP extraído, demostración y relación exacta de pruebas pendientes. |

**Estimación total:** Codex **71–105 h**; Claude **52–77 h**, antes de un margen aproximado del 15 %.

El cuello de botella es Claude: entre montaje, revisión y QA son aproximadamente 7,5–11 horas diarias durante esos siete días, sin margen. Con contingencia sube a unas 8,5–13 horas. **El calendario es de máxima presión y no garantiza completar todo antes del 10.** No incluye producción visual adicional de Blender.

Control del 7-dic por la noche: debe existir al menos un recorrido completo con guardado, derrota y restauración en ambas composiciones. Si todavía faltan sistemas conectados, el 8 se consume recortando e integrando, no añadiendo contenido.

**14. Orden de recorte al 8-dic**

Cada recorte exige una configuración coherente y revisión de su diff; no consiste en apagar componentes aislados.

1. **Detalle visual, animaciones y producción adicional de Blender.**
2. **Actores adicionales y endurecimiento de B7.** Conservar actores anteriores y coberturas ya verificadas; retirar después camuflaje si tampoco está probado.
3. **B6 completo:** granada y recuperación de partes. Desmontar reservas pendientes; quedan las armas de tres partes.
4. **B5 completo:** salud, vidas y game over. Restaurar derribo/R anteriores; no dejar pérdidas de vida sin restauración fiable.
5. **B3**, si inventario/recetas siguen fallando. Los permisos por jefe continúan independientes.
6. **B4**, solo después de retirar lo que dependa de su recuperación. Volver al contrato explícito de Continuar al inicio del nivel; no fingir guardado por estación.
7. **B2**, si el presupuesto energético bloquea encuentros o su cobro no es consistente.
8. **Retirada completa de D-058 y entrega del respaldo D-053 cerrado.**

No se entrega salud/vidas con restauración incompleta, ni granada con partes duplicables, ni jefes que conceden tarde una física obligatoria. Si la configuración recortada no supera su recorrido y recuperación, se usa el paquete D-053 conservado.

**15. Informe para integración**

Archivos creados o modificados en esta tarea: **ninguno**.

La propuesta requiere código nuevo y cambios coordinados en permisos, entrada, servicios de habilidades, vida, campaña, réplicas, HUD y arneses. Claude debe montar SO, escenas, prefabs, modelos, colliders, NavMesh, bancos de recuperación y versiones de red; importar los scripts con sus `.meta`; ejecutar las pruebas y registrar base/HEAD y evidencias.

Estado de esta especificación: **propuesta técnica completa sobre lectura estática; no verificada en Unity**.