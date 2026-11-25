# CA — F5-2.g / F5-3.g: FPS b/c por escena

**En revisión — No verificado en Unity.** Rama `codex/F5-FPS-N2N3`, base/HEAD `4516eab`; cambios sin commit. No se ejecutó el juego, Unity, weaving ni una build. Las mediciones anteriores de `QA_Salida/F5-3g/l_FPS_sinEditor` siguen sin acreditar b/c.

Archivos: nuevos `Assets/01_Scripts/QA/N1bSceneBanks.cs` y este informe; modificados `Assets/01_Scripts/QA/N1bRunner.cs`, `Assets/01_Scripts/QA/EquivalenceWorld.cs`, `tools/Medir-FPS-Carga-N1.ps1`, `tools/N1b.Common.ps1` y `tools/Test-N1bTools.ps1`. Sin modificaciones de reglas, Networking/Fusion, escenas, prefabs, assets ni registros de avance.

## Comportamiento y bancos

`-Scene N1|N2|N3` en el medidor y `Start-N1b`, con N1 por defecto. Se conservan `-Region`, `Test-N1bEditorOpen` y las poses/cadencia anteriores de N1. El manifest identifica escena y región. La build publica `loadTarget`; el lanzador usa ese objetivo para ambos procesos.

La tabla QA reúne identidad, tamaño de catálogo, caja, operador, borde, caída y preparación. N2/N3 usan etiquetas por índice de `NetWorldLayout`, comprobando nombre y pose original de la plantilla; se rechaza un catálogo distinto. N1 mantiene sus etiquetas por zona. N3 enlaza sus diez cajas, sin sobrescribir etiquetas por las posiciones de N1.

| Escena | Objetivo estable / pose original | Banco b: caja / pies del operador |
|---|---|---|
| N2_CampoMagnetico | Catálogo 1, `Caja_01`, `(2,.5,10)`; 5 cajas | `(2,.55,10)` / `(2,0,13)` |
| N3_AccesoNucleo | Catálogo 1, `Caja_W1_10`, `(-3,.5,9)`; 10 cajas | `(-3,.55,9)` / `(-3,0,12)` |

Ambas escenas conservan la geometría del foso Z2: suelo este con borde en x=10; caja c en `(8,.55,33.75)`, entera sobre `Suelo_Z2_Norte`, y operador en `(8,0,35.2)` con empuje hacia −z (Claude, 25-nov: en 9,7 caía sola antes del empuje y en x=11,6 la cápsula de red de 0,5 m invadía `Pared_Este`, Codex BX) y caída del jugador desde `(8,0,30)`. `Zona_Caida` está centrada en `(8,-5,30)`, tamaño `(4,5,6)`. `VolumenJugable`, centro `(0,3,28)` y tamaño `(24,8,57)`, tiene mínimo y=-1: la caja sale por debajo y el recuperador habitual la devuelve a su pose original. El jugador conserva el checkpoint inicial; no se atraviesan los volúmenes de checkpoints del oeste/Z3 ni se fuerza su reaparición. Se le aplican las reglas habituales de caída y selección de pose libre.

S1 patrulla Z2 y puede alcanzar el banco. En N2/N3, antes del calentamiento, `prepare_load` coloca al operador cuatro metros al oeste de la pose observada de S1, solicita **empuje por la entrada normal** y exige aceptación sobre S1 con cuerpo dinámico. Entonces registra `qa_body_place` de S1 en `(8,-4,30)` y `qa_teleport` del operador al inicio `(-2,0,3)`. Solo termina al observar `neutralized_cause(S1,Fall)` del juego; rechazo o ausencia de causa abortan. No llama neutralización directamente ni desactiva componentes. S1 queda en el foso antes de medir y su neutralización preparatoria no cuenta como carga c.

S2 permanece en Z3, tras el tabique/compuerta de z=38: no se activan objetivos ni magnetismo para abrirla. En N3 tampoco se cruza el acceso a NEXUS; S2 conserva la inactividad inicial del encuentro. Los montajes y trayectorias están en Z1/Z2, sin viento solicitado, polaridad ni captura magnética. No se alteran esos sistemas. Esta es una carga QA con S1 neutralizado y NEXUS sin activar; no representa rendimiento de combate completo ni de las fases ambientales del jefe.

Cada corrida exige 60 s, foco válido del rol medido, escena pedida, errores cero de todos los procesos y `loadVerdict=PASA` de la autoridad. Los seis tramos de 10 s siguen exigiendo entrada consumida y gravedad+empuje efectivos para b, o empuje+recuperación de la caja+caída `Fall`+reaparición para c. Solo la autoridad coloca/aplica física y cuenta efectos; el cliente solicita habilidades normalmente. Un solo rol tiene ventana visible y sonda FPS; el acompañante está oculto. No se añade umbral FPS.

## Comandos de medición para Claude/QA

Desde la raíz del proyecto, definir `$build` como ruta absoluta del ejecutable Windows **reconstruido con este diff** y `$region` como región Photon fija del entorno QA. Cerrar el Editor; conservar origen/hash de la build completa y usar carpetas nuevas. Ejecutar secuencialmente:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Medir-FPS-Carga-N1.ps1 -Exe $build -Scene N2 -Load All -Role All -Repetitions 3 -Warmup 30 -Region $region -OutputDirectory .\QA_Salida\F5-2g\FPS_BC_N2_r1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Medir-FPS-Carga-N1.ps1 -Exe $build -Scene N3 -Load All -Role All -Repetitions 3 -Warmup 30 -Region $region -OutputDirectory .\QA_Salida\F5-3g\FPS_BC_N3_r1
```

Cada comando cubre Offline, Host y Cliente, b/c, tres repeticiones: 18 ventanas. Para humo usar `-Repetitions 1 -Load c -Role Cliente` y otra carpeta. Conservar manifest, `*.launch.json`, CSV/log de ambos roles, `window.json`, CSV por frame, resumen y veredictos. No cambiar foco durante la corrida. Un rechazo conserva evidencia y requiere corregir/repetir; nunca acredita la ventana.

## Verificación externa

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Compile-N1b.ps1 -ReferenceProject D:\RV\Fracture -OutputDirectory .\Temp\F5-FPS-N2N3-compile-r2
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-N1bTools.ps1 -OutputDirectory .\Temp\F5-FPS-N2N3-tools-r4
git diff --check
```

Resultado: **11 assemblies compilados; 16 casos NUnit puros y una comprobación C# de tabla, todos aprobados; 110 comprobaciones PowerShell aprobadas; diff sin errores de espacio**. Las comprobaciones nuevas cubren selector/default/rechazo de escenas, resúmenes con escena o foco incorrectos, lanzamiento de los nueve pares escena/rol sin crear procesos reales, región, Editor frente a Hub, tabla C# y catálogo/identidad/poses leídos de los dos YAML. Evidencia en `Temp/F5-FPS-N2N3-compile-r2/compilacion.log`, `Temp/F5-FPS-N2N3-tools-r4/pure-tests.log` y `Temp/F5-FPS-N2N3-tools-r4.log`. Los fixtures y resultados externos no son evidencia FPS ni la suite EditMode ejecutada en Unity.

Pendiente de Claude: revisar e importar el nuevo script con su `.meta`, ejecutar EditMode, construir con weaving e incluir las tres escenas de campaña; verificar los montajes y la preparación de S1 en ejecutable y correr las mediciones. No hay componentes nuevos que conectar en el Editor: el arnés sigue arrancando exclusivamente con `-fracture-n1b`. Hasta observar las ventanas válidas, F5-2.g/F5-3.g permanecen pendientes.

## CE — F5-3.g: enlace de N3 y diagnóstico de Bind (25-nov-2026)

**En revisión — No verificado en Unity.** Rama `codex/F5-FPS-N3bind`, base/HEAD `c4ec771`; sin commit. Modificados únicamente `N1bRunner.cs`, `EquivalenceWorld.cs`, `N1bSceneBanks.cs` en `Assets/01_Scripts/QA/` y este informe.

Causa localizada por lectura: `EquivalenceWorld.Bind` exigía dos `Stabilizer` activos en todas las escenas. En `N3_AccesoNucleo.unity`, `Estabilizador_Oeste` y `Estabilizador_Este` tienen `m_IsActive: 0`; `MissionDirector` declara `_stabilizers: []` y dos `_milestoneSources`. La búsqueda activa devuelve cero y el enlace retorna `false` antes de enlazar S1/S2. La captura también asumía que existían A/B. No corresponde activar esos objetos heredados para medir N3.

Evidencia examinada: `D:/RV/Fracture/QA_Salida/F5-1fg/e_FPS_carga_N3/T12b-Offline-1/Offline.csv` y `.log`, y `T12b-Host-1/Host.csv` y `.log`. Solo contienen boot/state (más session en Host), sin bound/abort ni excepciones. El último estado conserva `ready=false`, `tick=0`, `players=0`; **Host sí registra 10 cuerpos, 2 centinelas, 1 avatar y 1 misión**. El log Host muestra simulación hasta tick 7175. Los ceros del reloj/jugadores del arnés no prueban que el juego esté detenido; Offline cuenta cuerpos de red, por eso `bodies=0` tampoco demuestra falta de cajas.

Corrección: el banco QA de N3 exige cero estabilizadores; N1/N2 y laboratorio conservan dos. No se crean etiquetas A/B para objetos inexistentes ni se emiten sus observaciones/eventos como estabilizadores; se conserva la observación de victoria, cajas, S1/S2, vida y habilidades. Permanecen las diez cajas y sus validaciones de identidad/catálogo. Los rechazos de enlace publican `bind_wait` con motivo y detalle (incluidos conteos esperados/reales y rol); las excepciones publican `harness_error` con etapa, mensaje y traza, incluidas las `IOException` que antes podían llegar al catch silencioso de Update. Se deduplica por escena y motivo entre candidatos; las excepciones incrementan `errors`. Los candidatos fallidos se desuscriben y desechan, también si falla la conexión posterior al mundo. Esta instrumentación CSV se ejecuta desde N1bRunner, activado con `-fracture-n1b`.

Verificación externa, desde este worktree:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./tools/Compile-N1b.ps1 -OutputDirectory QA_Salida/F5-1fg/codex-CE-compile
powershell -NoProfile -ExecutionPolicy Bypass -File ./tools/Test-N1bTools.ps1 -OutputDirectory QA_Salida/F5-1fg/codex-CE-tools
git diff --check
```

Resultado: **11 assemblies compilados, 110 comprobaciones PowerShell y 17 casos C# puros aprobados (16 NUnit y la tabla); diff sin errores de espacio**. Salidas nuevas bajo `D:/RV/Fracture/.worktrees/codex/QA_Salida/F5-1fg/`: `codex-CE-compile/compilacion.log` y `codex-CE-tools/pure-tests.log`. La compilación conserva advertencias de obsolescencia de búsquedas Unity. Estas verificaciones no ejecutan Bind dentro de Unity ni acreditan FPS.

Pendiente de Claude/QA: reconstruir con weaving y comprobar `bound`/`ready=true` en N3 Offline y Host/Cliente, preparar S1 y repetir las 18 ventanas b/c en una carpeta nueva, conservando cualquier `bind_wait`/`harness_error`. No hay scripts nuevos, GUID ni conexiones de Editor que añadir; no se modificaron reglas, red de juego, escenas ni prefabs. F5-3.g sigue pendiente de evidencia observada.
