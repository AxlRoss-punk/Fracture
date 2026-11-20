# F5-08.a — Automatización Q2
2026-11-20 · Base/HEAD `b26c5e4` · `codex/F5-08a-qa-campana` · Sin commit.
**En revisión — No verificado en Unity.** No se ejecutó Editor, build nueva ni Photon.

CLI: `-fracture-qa-campaign new|continue|join <sala> -fracture-qa-progress-key fracture.qa.campaign.<caso>`.
La clave es obligatoria, restringida al espacio QA y prioritaria frente al inspector.
El menú consume una vez después de `CampaignLaunch.Clear()` y llama a TryHostCampaign/TryJoinCampaign.
Mezclar las rutas anteriores, duplicar opciones u omitir valores falla sin abrir sesión ni leer producción.
Menú, Offline y Fusion resuelven la misma clave durante el proceso, también tras consumir la llegada.
La clave de producción y el formato de progreso permanecen iguales.

`tools/Run-CampaignQ2.ps1 -Build <Fracture.exe>` ejecuta dos pasadas independientes:
Host T1/Cliente Quieto y Host Quieto/Cliente T1; cada rol alcanza la salida como operador en su pasada.
Reutiliza T1 continuo de fix9o, sin teleport ni modificar física, objetivos o balance.
El observador N1 se desconecta al anunciar Loading y no intenta reiniciar el guion en N2.
Sala y claves nuevas por pasada/rol; logs, CSV, argumentos, PIDs, SHA-256 del exe y veredicto en QA_Salida.
El guion rechaza otros destinos, incluido Temp; preserva evidencia y cierra solo los procesos que creó.
Valida runner/sala/PlayerRef estables por proceso, pareja y RunId comunes, época/operación y aviso común.
Exige un despacho host al vencer, ningún despacho cliente, un callback N2 por rol y N2 Playing listo.
Exige guardado por rol con claves distintas y lectura local N2 tras Flush; monitor de errores hasta el cierre.
`-ExitRole Host|Client` selecciona una pasada; `-Visible` muestra ventanas.
`-Campaign continue -HostProgressKey <clave> -ClientProgressKey <otra>` requiere progreso host preparado.
`-ValidateOnly -OutputDirectory <carpeta>` revalida logs sin lanzar procesos.

Modificados: UI/{MainMenuController,CampaignProgressStore}, Composition/{CampaignMenuComposition,OfflineCampaignAdapter},
Networking/Fusion/{FusionCampaignAdapter,FusionSessionGateway}, Contracts/{SessionLaunch,EquivalenceArguments}, QA/EquivalenceRunner.
Nuevos: Contracts/CampaignQaCommandLine.cs, QA/CampaignQaLogMonitor.cs, Tests/EditMode/CampaignQaCommandLineTests.cs y guion/informe.
Las rutas de runtime anteriores parten de Assets/01_Scripts; Tests parte de Assets.

Evidencia externa en `QA_Salida/F5-08a-Q2-check/`: ocho ensamblados compilados, 0 errores,
144 avisos CS0649/CS0618; EditMode compilado, sin weaving. NUnit puro: 38/38; sondas CLI/fábrica: 5/5.
Validador PowerShell real: 28/28 casos sintéticos, incluidos cambios de identidad, duplicados, errores y logs truncados.
Sintaxis PowerShell y `git diff --check`: correctos. Los logs sintéticos no acreditan Q2 nativo.
Claude: importar/versionar los tres .cs nuevos con sus .meta; ningún enlace nuevo de escena/prefab.
Pendiente: suite EditMode en Unity, reconstruir ambos Players y ejecutar Q2 real; después repetir en dos equipos.
