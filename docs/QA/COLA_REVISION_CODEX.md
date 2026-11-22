# Cola de revisión pendiente de Codex

El usuario autorizó el 2026-11-22 seguir avanzando sin Codex hasta que recupere la cuota (2026-11-25 20:48). Todo lo de esta lista está **solo en `claude/F5-N1`**, sin push, y **no entra en `main` sin la revisión de Codex**. Codex la revisa en un encargo nuevo con los archivos nombrados (D-043).

| Commit | Archivos | Qué cambia | Riesgo | Esfuerzo sugerido |
|---|---|---|---|---|
| `bfaf483` | `Assets/00_Scenes/Campana/N2_CampoMagnetico.unity` | `NavMeshObstacle` (caja, tallado, `carveOnlyStationary=0`) en `Compuerta_MAG/Panel`: los Centinelas cruzaban G cerrada | Medio: escena de campaña y NavMesh en Offline/host | high |
| `bfaf483` | `tools/N2Qa.Common.ps1`, `tools/N2Qa.Cases.ps1`, `tools/Run-QaN2.ps1` | Ruta To-C1 al puesto seguro con S1 en Z3 (preparación registrada), comprobación de C1 en el mismo tick, `$p.Handle`, `Rows-N2 -Event` | Bajo: solo QA | medium |
| `bfaf483` | `Assets/01_Scripts/QA/N2QaRuntime.cs` | Puntería y selección de habilidad desde que se arma la orden; diagnóstico `aim` | Bajo: solo con `-fracture-qa-n2` | medium |
| `6ced478` | arnés QA N2 de Codex (cortado por cuota) | Integrado sin su informe; Codex debe confirmar que el encargo AT quedó completo | Medio | high |
| (este commit, 22-nov) | `Assets/01_Scripts/Composition/OfflineMagnetismComposition.cs` | Registro de cajas y Centinelas con `enabled && activeInHierarchy` en vez de `isActiveAndEnabled` (dependía del orden de `OnEnable`; en 1P se perdían cajas) | **Alto: juego 1P, todas las escenas con magnetismo (banco, N2)** | high |
| (este commit, 22-nov) | `docs/QA/F5/N2/F5-2ef_EVIDENCIA.md`, `GUION_PRUEBA_USUARIO_N2.md` | Evidencia y guion manual | Registro | medium (lote) |
