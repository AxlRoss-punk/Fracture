# CC — F5-2.b: corrección del arnés de señales

Base: `b1ba963cfccfde0569d6feb1cf9fcde29370a2dd`, rama `codex/F5-2b-senales2`. Sin commit.
**En revisión — No verificado en Unity.** Esta continuación corrige el arnés; falta una build nueva y repetir S.

## Diagnóstico de S-2

Se leyeron `D:/RV/Fracture/QA_Salida/F5-2b/S-2/{variantes,comprobaciones}.csv`, los cinco `events.jsonl`, `state.json` y `Player.log`, y los tres `senales/base-metal.json` disponibles. Las tres capturas registran `blackFraction=0`; no hay capturas en Senales-Cliente. No se generaron PNG nuevos.

- **Silueta: hallazgo del juego, conservado como FALLA.** Offline suprime el selector en `OfflineTargetComposition.cs:49` para Magnetism/Wind. En red, `PlayerSyncCallbacks.OnInput` transmite la selección; `NetAbilities.UpdateTarget` (`NetAbilities.cs:190–191`) devuelve `NoTarget/null` para ambas habilidades, y `NetHud.cs:151` limpia el resaltado. S-2 confirma objetivo vacío y cero slots en `Jugador`/`HUD_Red`, aunque el rayo toca M1. No se cambió esa decisión de diseño.
- **Lector de red:** cada captura de Host/Cliente contiene siete vistas offline inactivas sin identidad junto a ocho vistas activas con M1..M5, S1/S2 y A. Las etiquetas activas ya incluyen `METAL ○` y el CSV acredita M1 en ambos procesos; el defecto es la contaminación de la lectura por los templates, no ausencia de presentación. Ahora C# enumera presentadores habilitados de la escena y conserva solo identidades del catálogo local. Lee su TMP real, sin reconstruir texto desde el host ni eliminar la etiqueta vacía del Centinela. El lector PowerShell tolera duplicados inactivos, manteniendo el rechazo de dos vistas activas ambiguas.
- **Senales-Cliente: bloqueo del Host observador, antes de mover al Cliente.** El Host recibe `move id=1`, ruta `(2,3) → (2,6)`, en tick 656; se arma para 664 y termina en 4504, detenido en `(0.92,0.08,3)`. El Cliente permanece en `(2,0.08,3)` y solo recibe `finish`, sin orden de marcha. Los logs de ambos coinciden en esas poses. La ruta cruza la cápsula del compañero; no hay evidencia de fallo de entrada del Cliente ni de preparación exclusiva de autoridad. El observador pasa ahora por `(0,6) → (2,6)`; después se mueve el operador a `(0,6)`, usando la entrada normal.

## Archivos modificados

- `Assets/01_Scripts/QA/N2QaSignals.cs`: excluye presentadores inactivos y fuentes ajenas al catálogo local; conserva comprobaciones de cámara, visibilidad, material y texto.
- `tools/N2Qa.Signals.ps1`: lectura por identidad, ruta inicial y silueta como hallazgo no bloqueante con causa explícita. El recorrido continúa con signos/∞, persistencia, retirada, cupo, INMÓVIL/vencimiento, neutralización, imán fijo, UNIDO y separación.
- `tools/N2Qa.Common.ps1`, `tools/Run-QaN2.ps1`: opción explícita de comprobación no bloqueante y agregación final. Una FALLA observada sigue siendo FALLA aunque termine el recorrido o aparezca un timeout posterior; no se acredita como PASA.
- `tools/Test-QaN2Harness.ps1`: regresiones sintéticas de lector por rol, ambigüedad, agregación y recorrido completo (15 momentos × cinco roles/variantes), con separación de la cápsula del compañero en ambas rutas iniciales.
- Este informe. No se modificaron reglas, red de juego, escenas, prefabs, registros ni archivos N1b. `N2QaRuntime.cs` no necesitó cambios.

## Verificación ejecutada

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Compile-N1b.ps1 -OutputDirectory QA_Salida/F5-2b/cc-compile-r1
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Test-QaN2Harness.ps1 -OutputDirectory QA_Salida/F5-2b/cc-harness-r3 > QA_Salida/F5-2b/cc-harness-r3.log
git -c filter.lfs.process= -c filter.lfs.required=false diff --check
```

**11 assemblies compilados; 93 comprobaciones sintéticas PASA; diff sin errores de whitespace.** Evidencia local: `QA_Salida/F5-2b/cc-compile-r1/compilacion.log`, `cc-harness-r3/pruebas-puras.json` y `cc-harness-r3.log`. La compilación solo emite avisos CS0618 en archivos no modificados. Los intentos sintéticos r1/r2 se conservan: fallaron por dobles de prueba incompletos (`Shot-N2` y array de un rol), corregidos en r3. Los scripts conservan BOM UTF-8 para Windows PowerShell 5.1.

## Pendientes para Claude

Reconstruir el Player con este diff y ejecutar `tools/Run-QaN2.ps1 -Case S -Build <Player_nuevo.exe> -OutputDirectory <salida_nueva> -Region sa`; revisar los 75 PNG previstos y todos los criterios posteriores. La silueta seguirá FALLA con el diseño actual; el resto debe producir evidencia. Las pruebas sintéticas del lector ejercitan filas serializadas; la enumeración real de componentes/TMP y la ruta física corregida requieren esa ejecución. No hay conexiones nuevas de Editor ni scripts nuevos que necesiten `.meta`.

Se mantiene pendiente identificar una pieza de metal decorativo distinguible: el suelo solo acredita «no afectable». La compilación externa no ejecuta weaving ni pruebas del Editor. La decisión sobre resaltado en magnetismo queda para Claude y el usuario.
