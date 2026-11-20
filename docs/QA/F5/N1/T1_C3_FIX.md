# F5 — QA T1/C3: esperar el corredor libre de S2
Base del diff: `04efde4`; rama `codex/F5-QA-T1fix`. Sin commit nuevo.
Antecedente comunicado por Claude: integración `1fd8939`, EditMode 1618/1618 y build `Builds/F5-lote2127g`.
Estado del diff actual: En revisión — No verificado en Unity.

Causa: S2 cruza la trayectoria de C3 y detiene la caja; la revalidación del rayo hasta la caja no detectaba ese obstáculo posterior.
CSV leídos: `QA_Salida/CampaignQ2/t1fix_h1..3/HostExit/equiv_q2_Host.csv`, sin modificar originales.

- h1 PASA: tiro t=49,59375, S2=(6;50,45047); C3 acaba en z=47,84705, min.z=47,32912.
- h2 FALLA: tiro t=60,28125, S2=(-1,22206;47); h3 FALLA: tiro t=60,453125, S2=(-1,33853;47).
- `target=C1;logical_target=C3` sigue identificando la caja correcta; el catálogo no está ordenado por zona.

Cambio: antes del único flanco de C3 se exige S2 observado fuera del corredor: `|x| > 2 || z < 44 || z > 49`.
Los bordes x=±2/z=44/z=49 se consideran ocupados; NaN e infinitos bloquean la autorización.
El host lee la posición viva mediante ObserveSentinel; el cliente usa su pose observada. No se deduce la patrulla del reloj.
Se combina esta condición con identidad, visibilidad, rayo reconstruido y reposo de C3; se revalida hasta emitir el flanco.
S2 dentro del corredor cierra la ventana y congela solo el reloj del guion. No activa la aproximación reservada para un rayo bloqueado.
Se conserva el plazo total existente de 21 s, sin reiniciarlo al reabrir la ventana; si vence, `timeout_tiro_continuo:C3`.
Las transiciones `route_window` incluyen `s2_x`, `s2_z`, `s2_corredor_libre` y `espera_s`, además del diagnóstico previo.
Se conservan física, patrullas, balance, un único Push, objetivos y criterios del comparador y del despeje.

Archivos modificados: `Contracts/EquivalenceContinuousRoute.cs`, `QA/EquivalenceWorld.cs`, `Assets/Tests/EditMode/EquivalenceContinuousRouteTests.cs` y este informe.
Pruebas nuevas: 19 casos puros (poses h1/h2/h3, bordes, datos inválidos y espera sin movimiento seguida de un único Push a 50/64 Hz).
Verificación externa: 11 assemblies compilados sin errores; 134 casos puros correctos; un barrido con Bounds nativo reservado para Unity.
`git diff --check` correcto; advertencias externas de APIs obsoletas existentes. Evidencia: `Temp/F5-QA-T1fix/`.
QA-N1b permanece como en `04efde4`: filtro exacto T7-victoria/Cliente; en la verificación anterior, 44 PowerShell y 16 NUnit correctas y logs-sin-errores PASA.
Claude/QA: ejecutar EditMode y repetir Q2 Host/Cliente y T1 Offline con build nueva; comprobar espera, un Push y despeje persistente. Sin conexiones ni metadatos nuevos.
Corrección cliente sobre `28c548c`, rama `codex/F5-QA-T1fix`, sin commit: leído `QA_Salida/CampaignQ2/s2wait_full/ClientExit/equiv_q2_Cliente.csv` de `Builds/F5-lote2127h`.
ClientExit espera de t=59,921875 a 80,921875 con visible=1/settled=1/S2 libre; como el proxy asigna hit=expected, el bloqueo apunta a expected.IsValid y la etiqueta C5 no demuestra una selección geométrica distinta.
Cliente: identidad/visibilidad/reposo proxy no cierran la ventana ni activan aproximación; se conserva la espera observada de S2 y se registra `aim_observation=proxy_s2_only`. Host/Offline mantienen la revalidación; física y criterios intactos.
Verificación externa: 11 assemblies, 0 errores; 140 casos puros correctos (6 nuevos de cliente), 1 barrido nativo reservado para Unity; `git diff --check` correcto. Evidencia: `Temp/F5-QA-T1fix/client-compile/` y `client-pure/`.
En revisión — No verificado en Unity: Claude/QA debe ejecutar EditMode y repetir Q2 Host/Cliente y T1 Offline con build nueva; sin conexiones nuevas en Editor ni cambios de metadatos.
