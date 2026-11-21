# F5-2.d — D-045, Centinela adherido
Base `44c78cb`; rama `codex/F5-2d-centinela`. Sin commit. **En revisión — No verificado en Unity.**

Archivos modificados/creados (rutas relativas a `Assets/01_Scripts/`, extensión `.cs`):
- `AI/`: SentinelController, SentinelData.
- `Physics/`: SentinelAdhesionRules (nuevo), ISentinelAdhesionTarget (nuevo), MagnetismRules, MagnetismSimulation, MagnetismSceneConfig.
- `Composition/`: OfflineMagnetismComposition; `Contracts/`: EquivalenceArguments, MagnetismState.
- `Networking/Fusion/`: NetMagnetismWorld, NetSentinel, PlayerSyncCallbacks.
- `QA/`: EquivalenceRunner, SentinelAdhesionQaRuntime y SentinelAdhesionQaProbe (estos dos nuevos).
- `UI/`: MagnetismSignView, MagnetismHudView.
- `Assets/Tests/EditMode/`: SentinelAdhesionRulesTests y SentinelAdhesionCompositionTests (nuevos), EquivalenceArgumentsTests, SentinelDataTests; este informe.

Decisiones: estado público `Manipulated` con bandera de adhesión propia; agente deshabilitado y cuerpo cinemático con pose autoritativa conservada frente a Render, también si ya estaba bajo física (cancela velocidad/gravedad previas). No entra en SimulateManipulated durante la adhesión: evita asentarse/reanudar antes de plazo. Empuje/gravedad posteriores sueltan antes de ceder el cuerpo dinámico; vencimiento/retirada reanudan Search en el sitio con soporte/NavMesh, o recuperación física si faltan. Nunca neutraliza por tiempo.
Regla pura por Centinela dentro del cupo magnético existente; 4 s + 2 s validados en SentinelData, conversión común SecondsToTicks; ningún signo repetido refresca. Excluido de fuerzas/receptor. Neutralización libera inmediatamente y prevalece sobre reset magnético; R completo reconstruye el mundo.
Fusion: magnetismo después del viento y antes de IA/capturas; host arbitra, vence y publica estado/signo/Adhered/AdhesionExpiresTick/StateTick. Spawned presenta el snapshot vigente al entrar tarde; proxies no ejecutan adhesión ni física.
Referencia física consultada: [Unity 6000.5, Rigidbody.isKinematic](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/rigidbody/iskinematic).

Evidencia: compilación externa de los 11 ensamblados con referencias Unity/Fusion existentes; 133/133 casos puros en .NET (regresión magnética, N2-R1, adhesión y CLI). Logs: `Temp/F5-2d-compile/compilacion.log`, `Temp/F5-2d-pure/results.log`; `git diff --check` limpio.
Pendiente de Claude: importación, weaving Fusion, EditMode completo, build, QA real Offline/Host/Cliente, entrada tardía y regresión laboratorio/N1/N2-R1. No se abrió Unity ni se ejecutaron PhysX/NavMesh/Runner.

Montaje en N2 (Claude):
- En su MagnetismSceneConfig común: activar `_sentinelAdhesionEnabled`; conservar `_captureRequiresAlteredGravity`, anclaje, mecanismo, cajas y RayLayers incluyendo capa Centinela y oclusores. Dejar adhesión desactivada en las otras escenas.
- SentinelData de las plantillas N2: asignar explícitamente `_adhesionSeconds=4`, `_adhesionImmunitySeconds=2`; el catálogo Fusion conserva estos mismos datos.
- Conservar SentinelController/ManipulableBody/Rigidbody/NavMeshAgent; NO añadir MagnetismBody ni NetMagnetismBody al Centinela. Registro Offline automático por escena y Fusion por NetSentinel; sin referencias nuevas de registro en escena.
- En cada Centinela Offline y prefab Fusion: añadir/reutilizar TMP sobre la cabeza y MagnetismSignView, `_source=SentinelController`, `_label=TMP`, `_sentinel=true`, `_fixedAnchor=false`. Muestra signo e INMÓVIL; al soltarse se oculta. Sin audio.
- Reutilizar SentinelStatePresenter/visor actual (Manipulated claro, Neutralized oscuro); en prefab Fusion mantener `_externalPresentation=true`. Importar/versionar los `.meta` nuevos antes de conectar vistas; actualizar prefab/tabla Fusion mediante el flujo habitual de Claude.

QA sugerida, desde la carpeta de la build nueva, una pareja de procesos por pasada:
```powershell
.\Fracture.exe -fracture-individual -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "+" -logFile adh_1p.log
.\Fracture.exe -fracture-host QA_ADH_H -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "+" -logFile adh_host.log
.\Fracture.exe -fracture-join QA_ADH_H -fracture-scene N2_CampoMagnetico -fracture-qa-adhere observe -logFile adh_cliente_observa.log
.\Fracture.exe -fracture-host QA_ADH_C -fracture-scene N2_CampoMagnetico -fracture-qa-adhere observe -logFile adh_host_observa.log
.\Fracture.exe -fracture-join QA_ADH_C -fracture-scene N2_CampoMagnetico -fracture-qa-adhere "-" -logFile adh_cliente.log
```
Solo EquivalenceArguments habilita el caso; camina por (-4,12)→(-4,20), apunta al primer Centinela y fija disparo en InputTick armado+50 al obtener alcance/visión. Toda petición pasa por PlayerInputReader/entrada normal; no coloca cuerpos. Timeout 90 s = SIN EVIDENCIA; la ruta necesita validación en build.
`[QA-ADH]` registra tick autoritativo, tick observado, estado, signo, vencimiento, plazas y pose (cliente: render interpolado). Ocho segundos tras disparar termina el registro; `done` solo confirma observaciones, no certifica QA. Sin `-logFile`, aparece en Player.log. Repetir ambos signos y entrada tardía con `observe`; Claude valida duración exacta, pose fija, Search y cupo liberado.
