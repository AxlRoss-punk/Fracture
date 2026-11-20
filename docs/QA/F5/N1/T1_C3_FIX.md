# F5 — QA T1/C3 (fix9o) y rechazo esperado QA-N1b
Base: `150e953e6dfff27d3641148fe4bfbea8c7eb9dd9`; rama `codex/F5-QA-T1fix`. Sin commit.
Estado: En revisión — No verificado en Unity. C3 no se declara determinista ni resuelto.

Causa comprobada en CampaignQ2 q2_2/q2_3/q2_4/q2_5, HostExit:
- `target=C1;logical_target=C3` es la C3 correcta: C1 identifica el catálogo, no la zona.
- Los cuatro consumos usan yaw=0 y Push aceptado; no demuestran impacto sobre otra caja.
- q2_2 despeja con min.z=44,98235; q2_3 con min.z=47,32912. q2_4/q2_5 se asientan con centro z≈45,38 y giro, sin despeje completo.
- La variación aparece después del impulso; su origen físico exacto requiere reproducción en Unity.

Cambio acotado: revalidación de C3 por identidad de sesión, visibilidad y rayo reconstruido como la entrada de NetAbilities hasta emitir el único flanco.
Una oclusión nueva cierra la ventana; conserva el tiro pendiente y el plazo total de 21 s, incluso si se reabre varias veces.
Si hay bloqueo, el guion permite caminar a `(0;0;42,5)` antes de reorientar; no camina solo porque la caja siga moviéndose. Si continúa bloqueado, aborta.
`route_window` añade identidad de catálogo/lógica, ojo, dirección, visibilidad y tipo de observación (raycast autoritativo/geometría proxy).
Esta protección no corrige por sí sola el atasco posterior a un impacto correcto. Se conserva un único Push de C3; no se altera ningún criterio.
Archivos C#: `Contracts/EquivalenceContinuousRoute.cs`, `Contracts/EquivalenceSequence.cs`, `QA/EquivalenceWorld.cs` y `Assets/Tests/EditMode/EquivalenceContinuousRouteTests.cs`.

QA-N1b: `tools/N1b.Common.ps1` excluye únicamente los mensajes completos GameClosed/32764 (excepción, callback y StartGame) de T7-victoria/Cliente, en log y CSV; exige también rol Cliente en CSV.
`tools/Test-N1bTools.ps1` comprueba roles/ensayos distintos, códigos/motivos distintos, excepciones añadidas y errores ajenos en los mismos archivos.
Evidencia externa: 11 assemblies compilados sin errores; 115 casos puros correctos (14 nuevos), un barrido con Bounds nativo pendiente; 44 comprobaciones PowerShell y 16 NUnit QA-N1b correctas.
Relectura de QA-N1b-r1: 62 archivos, cero errores tras el filtro; logs-sin-errores PASA. Solo T7-rechazo-reinicio permanece SIN EVIDENCIA. Originales conservados.
Arneses y evidencia de verificación: `Temp/F5-QA-T1fix/`; `git diff --check` correcto. Advertencias externas de APIs obsoletas existentes.
Claude/QA: sin conexiones nuevas ni metadatos nuevos; ejecutar EditMode y repetir Q2/Offline/Cliente con física real. Aislar el atasco antes de cerrar T1; esta tarea no lo certifica.
