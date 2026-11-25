# CD — F5-2.b: criterios y continuidad del recorrido

Base: `70e096c6a6b9e63ddc6956c8765435ce79c7636c`, rama `codex/F5-2b-senales3`. Sin commit.
**En revisión — No verificado en Unity.** Cambios solo en el arnés PowerShell y este informe.

Se leyeron `D:/RV/Fracture/QA_Salida/F5-2b/S-3/{variantes,comprobaciones}.csv`, los cinco `events.jsonl` y los 44 pares `senales/*.json/png` de todos los roles (build `Builds/F5-1fg3`, `70e096c`). Se confirman 264 comprobaciones PASA y las interrupciones por criterio; los cinco momentos finales faltan en todas las variantes.

- **Duración:** primer/último frame visible con `wall`, contrastado con `duration` y vencimiento de la fuente local, tolerancia ±0,3 s. Se conservan texto/color, adhesión, desaparición y ausencia de neutralización. `StateTick` puede detenerse y recuperarse en el proxy; no mide el tiempo de presentación. Los huecos entre muestras visibles se registran como `hueco_max_s`; si abarcan un cambio de visibilidad, siguen siendo FALLA.
- **Legibilidad:** texto/color y visibilidad tienen comprobaciones separadas. Releer `S-Senales-Offline/Offline/senales/negativa.json` acredita `− · ∞` y azul, y conserva FALLA de legibilidad con `negativa.png`: las cajas están juntas y el cartel de misión tapa sus etiquetas. `occluded` procede de un raycast físico y no detecta por sí solo la superposición del cartel; la captura requiere revisión visual.
- **Continuidad:** todos los criterios del caso S se acumulan sin interrumpir, incluida la silueta con su causa y las capturas inválidas que sí llegaron. El resultado agregado conserva FALLA/SIN EVIDENCIA. Las órdenes rechazadas/no ejecutadas, procesos caídos y timeouts de ejecución mantienen la interrupción; la ausencia del aviso HUD es un criterio. Los demás casos mantienen su política anterior.

Reevaluación de duración sobre las trazas existentes, sin ejecutar Players:

| Variante | Proceso | Visible (s) | hueco_max_s | Duración CD |
|---|---|---:|---:|---|
| Senales-Host | Host | 3,941677 | 0,567074 | PASA |
| Senales-Host | Cliente | 3,947933 | 0,530351 | PASA |
| Senales-Cliente | Host | 3,952875 | 0,582018 | PASA |
| Senales-Cliente | Cliente | 3,939275 | 0,560662 | PASA |

**Atribución de huecos:** los ocho intervalos >0,3 s contienen 9–37 eventos `tick` por intervalo y ninguna captura `signals-capture`. En Senales-Cliente se repiten aproximadamente cada 1,5–1,6 s. No coinciden con las capturas PNG, por lo que los registros no sostienen atribuirlos a `EncodeToPNG`. Tampoco hay tiempos individuales de lectura/serialización/escritura para atribuirlos al JSON propio. La causa precisa queda sin demostrar; no se cambió la instrumentación C# para presumirla.

Archivos modificados: `tools/N2Qa.Signals.ps1`, `tools/N2Qa.Common.ps1`, `tools/Test-QaN2Harness.ps1` y este informe. `N2QaSignals.cs` y `N2QaRuntime.cs` se leyeron y no necesitan cambios. Sin cambios de juego, red, reglas, escenas ni prefabs.

Verificación externa:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Compile-N1b.ps1 -OutputDirectory QA_Salida/F5-2b/cd-compile-r1
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Test-QaN2Harness.ps1 -OutputDirectory QA_Salida/F5-2b/cd-harness-r5
git -c filter.lfs.process= -c filter.lfs.required=false diff --check
```

**11 assemblies compilados; 147 comprobaciones sintéticas PASA; diff sin errores de whitespace.** Las sintéticas verifican duración con huecos interiores, cambios de visibilidad, reloj de proxy, errores observados y los 15 momentos × cinco roles/variantes bajo cuatro escenarios de fallo; también conservan las interrupciones de ejecución. Evidencia: `QA_Salida/F5-2b/cd-compile-r1/compilacion.log`, `cd-harness-r5/pruebas-puras.json`, `cd-harness-r5.log` y `cd-evidencia/{lectura.json,duracion-recalculada.json,negativa-recalculada.csv}`. Se conservan intentos anteriores: r1 falló por un proceso simulado incompleto; r2/r3 por un filtro de prueba que también contaba `persiste-negativa`; r4 pasó 145 pruebas antes de añadir las dos del aviso HUD. No fueron fallos del Player.

**Pendiente para Claude/QA:** repetir S con los scripts CD; como el C# no cambió, puede usarse la misma build `Builds/F5-1fg3`. Verificar físicamente los 15 momentos y revisar los 75 PNG previstos, conservando los hallazgos de silueta/legibilidad. No hay conexiones nuevas que realizar en el Editor. La compilación externa no ejecuta weaving ni pruebas del Editor.

## Antecedente CC — corrección del arnés de señales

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
