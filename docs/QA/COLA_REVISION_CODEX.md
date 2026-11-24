# Cola de revisión pendiente de Codex

El usuario autorizó el 2026-11-22 seguir avanzando sin Codex hasta que recupere la cuota (2026-11-25 20:48). Todo lo de esta lista está **solo en `claude/F5-N1`**, sin push, y **no entra en `main` sin la revisión de Codex**. Codex la revisa en un encargo nuevo con los archivos nombrados (D-043).

| Commit | Archivos | Qué cambia | Riesgo | Esfuerzo sugerido |
|---|---|---|---|---|
| `bfaf483` | `Assets/00_Scenes/Campana/N2_CampoMagnetico.unity` | `NavMeshObstacle` (caja, tallado, `carveOnlyStationary=0`) en `Compuerta_MAG/Panel`: los Centinelas cruzaban G cerrada | Medio: escena de campaña y NavMesh en Offline/host | high |
| `bfaf483` | `tools/N2Qa.Common.ps1`, `tools/N2Qa.Cases.ps1`, `tools/Run-QaN2.ps1` | Ruta To-C1 al puesto seguro con S1 en Z3 (preparación registrada), comprobación de C1 en el mismo tick, `$p.Handle`, `Rows-N2 -Event` | Bajo: solo QA | medium |
| `bfaf483` | `Assets/01_Scripts/QA/N2QaRuntime.cs` | Puntería y selección de habilidad desde que se arma la orden; diagnóstico `aim` | Bajo: solo con `-fracture-qa-n2` | medium |
| `6ced478` | arnés QA N2 de Codex (cortado por cuota) | Integrado sin su informe; Codex debe confirmar que el encargo AT quedó completo | Medio | high |
| `c7f3876` (22-nov) | `Assets/01_Scripts/Composition/OfflineMagnetismComposition.cs` | Registro de cajas y Centinelas con `enabled && activeInHierarchy` en vez de `isActiveAndEnabled` (dependía del orden de `OnEnable`; en 1P se perdían cajas) | **Alto: juego 1P, todas las escenas con magnetismo (banco, N2)** | high |
| `c7f3876` (22-nov) | `docs/QA/F5/N2/F5-2ef_EVIDENCIA.md`, `GUION_PRUEBA_USUARIO_N2.md` | Evidencia y guion manual | Registro | medium (lote) |
| `897e0d4` (23-nov) | `tools/N2Qa.Common.ps1`, `tools/N2Qa.Cases.ps1`, `tools/Run-QaN2.ps1`, `tools/Test-QaN2Harness.ps1` | Arnés 2P: `Converge-N2` incremental, estado medido por tick, F3 reordenado, espera de pose en el cliente, reintento ante `GameNotFound`; montajes E2/E7 impacto/E8 borde | Bajo: solo QA | Revisión 2: NO APROBADO (3 bloqueantes); corregidos en `27a33e3`, revisión 3: **APROBADO** |

## Revisión 1 de Codex (2026-11-23, `QA_Salida/F5-2ef/codex_rev1/stdout.log`, 53.189 tokens, esfuerzo high)
- `c7f3876`: **APROBADO**. No bloqueante: las cajas y Centinelas inactivos al iniciar no se registran si se activan después (limitación previa, no introducida aquí).
- `bfaf483` (escena y `N2QaRuntime.cs`): **APROBADO**. No bloqueante: el rayo `aim` es diagnóstico, no la consulta del arma. Queda observar el tránsito con G abierta y el bloqueo tras cerrarla (Offline y host).
- `6ced478`: **NO APROBADO** para cerrar el encargo AT: convergencia 2P, F3, E2, E7 y E8 borde sin evidencia, y expectativas de F1/F5. Lo corrige `897e0d4` (revisión 2).
| `27a33e3` (23-nov) | `tools/N2Qa.Common.ps1`, `tools/N2Qa.Cases.ps1`, `tools/Run-QaN2.ps1` | Correcciones a la revisión 2: `Converge-N2` solo omite al cliente diferido de F3; el empuje debe liberar antes del vencimiento; `GameNotFound` sin otras excepciones; historia persistente | Bajo: solo QA | **APROBADO** (revisión 3) |

## Revisiones 2 y 3 de Codex (2026-11-23)
- Revisión 2 de `897e0d4` (`QA_Salida/F5-2ef/codex_rev2/informe.md`, 84.679 tokens, high): **NO APROBADO**. Bloqueantes: `Converge-N2` se saltaba en silencio a un cliente no listo; el empuje no distinguía la interrupción del vencimiento; el reintento `GameNotFound` podía archivar otra excepción. No bloqueante: historia perdida entre llamadas.
- Revisión 3 de `27a33e3` (`QA_Salida/F5-2ef/codex_rev3/informe.md`, 36.813 tokens, medium): **APROBADO**, sin hallazgos. Queda repetir las variantes en Players (corrida `u_All`).
| `861985b` (23-nov) | `FusionSessionGateway.cs`, `Fracture.Networking.Fusion.asmdef`, `QaRegionArgumentTests.cs`, `tools/*QaN2*.ps1` | `-fracture-region` solo QA (copia de los ajustes de Photon con región fija; sin el argumento no cambia nada); E3/E4/E7 gravedad por tick | Medio: código de red, inactivo sin el argumento | **APROBADO CON CAMBIOS** (revisión 4, xhigh, 72.152 tokens); el cambio pedido está en `434af83` |
| `434af83` (23-nov) | `tools/Run-QaN2.ps1` | `-Region` sensible a mayúsculas (cambio pedido por la revisión 4) | Bajo: solo QA | Trivial; se revisa en lote con los registros |
| `5ddf1b7` (23-nov) | `tools/N2Qa.Cases.ps1` (F3) y registros de cierre | Carga de S1 justo tras `RequestJoin`; F5-2.e/f Completado | Bajo: QA y registros | **APROBADO** (revisión 5, medium, 61.218 tokens; recuerda que E8 sin soporte sigue FALLA, pendiente de la prueba manual) |

**Estado de la cola (2026-11-23):** todo revisado por Codex y **integrado en `main`** por avance rápido (`20eb393..82a7a9d`) con la aprobación del usuario; sin subir. F5-2.g (prueba manual) sigue pendiente.
