# CB — F5-2.b: señales D-036.7

Base: `4516eab5f55df8a71cc6127cfad437b303ea932e`, rama `codex/F5-2b-senales`. Sin commit.
**En revisión — No verificado en Unity.** Se entrega el caso; quedan pendientes la ejecución del Player y sus PNG reales.

## Archivos

- `Assets/01_Scripts/QA/N2QaRuntime.cs`: órdenes QA de observación y captura, seguimiento del Centinela tras presentar cada frame.
- Nuevo `Assets/01_Scripts/QA/N2QaSignals.cs`: lectura local de etiquetas TMP, fuente magnética, color, cámara, visibilidad aproximada y TargetHighlighter/materiales. Sin escrituras de estado replicado.
- Nuevo `tools/N2Qa.Signals.ps1`: recorrido y validadores del caso `S`.
- `tools/Run-QaN2.ps1`, `tools/N2Qa.Common.ps1`: tres variantes, resumen por rol y ventanas visibles para S.
- `tools/Test-QaN2Harness.ps1`: pruebas sintéticas nuevas; scripts con BOM UTF-8 para los símbolos en Windows PowerShell 5.1.

## Criterios y evidencia prevista

`-Case S` ejecuta `Senales-Offline`, `Senales-Host` y `Senales-Cliente`. En cada variante 2P ambos procesos observan y capturan, incluido quien no dispara. Las acciones usan PlayerInputReader; las preparaciones existentes de poses se envían exclusivamente a autoridad.

Se validan `METAL ○`, `IMÁN FIJO + · ∞`, signos naranja/azul y persistencia tras esperar 4,5 s; retirada; `− · UNIDO` con relación local activa y restauración; `+ · INMÓVIL`, desaparición al vencer y contraste con neutralización por impacto de M3 sobre S2. El seguimiento del Centinela usa el reloj de su fuente local, muestras cada 0,05 s, tolerancia de 0,3 s y cobertura visible mínima de 3,3 s; rechaza huecos mayores de 0,3 s. La configuración sigue exigiendo duración de 4 s.

Se comprueba el objetivo local M1 y sus bloques de material resaltados, y ausencia de resaltado al apuntar al suelo no afectable. El HUD debe mostrar habilidad/signo y cupo compartido; el aviso de rechazo se exige al operador. Alternar operador permite comprobarlo en ambos roles sin atribuir al observador el rechazo de otro jugador.

Cada rol guarda 15 momentos en `<salida>/S-Senales-<operador>/<rol>/senales/<momento>.png` y `.json`: base-metal, no-afectable, positiva, negativa, persiste-positiva, persiste-negativa, retirada, cupo, duracion-adherido, duracion-vencido, antes-impacto, neutralizado, iman-fijo, unido y separado. Total previsto: 75 PNG. JSONL conserva las muestras, rol, ticks, etiquetas, HUD y cámara; las comprobaciones registran ruta y SHA256 del PNG.

## Verificación ejecutada

Desde este worktree:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Compile-N1b.ps1 -OutputDirectory QA_Salida/F5-2b/codex-compile-r3
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Test-QaN2Harness.ps1 -OutputDirectory QA_Salida/F5-2b/codex-harness-final > QA_Salida/F5-2b/codex-harness-final.log
git -c filter.lfs.process= -c filter.lfs.required=false diff --check
```

Resultado: **11 assemblies compilados**, **69 comprobaciones sintéticas PASA**, diff sin errores de whitespace. Evidencia: `QA_Salida/F5-2b/codex-compile-r3/compilacion.log`, `codex-harness-final/pruebas-puras.json` y `codex-harness-final.log`. Se conservan también las salidas anteriores, incluida `codex-compile`. La compilación externa no ejecuta weaving, build ni pruebas del Editor.

## Límites y entrega a Claude

- La escena permite identificar cinco cajas, el anclaje fijo y dos Centinelas con etiquetas. No se identificó una pieza distinguible como **metal decorativo** en las lecturas autorizadas; el suelo solo acredita el caso no afectable. Ese subcriterio queda pendiente, sin inventar piezas.
- No se arrancó Unity ni un Player. No hay capturas reales nuevas. No se ensayó ventana oculta: **no consta si sale negra**. S solicita `WindowStyle Normal` por proceso, conserva foco y proporción de píxeles oscuros; PNG ausente, cámara ambigua o imagen con ≥99 % de píxeles casi negros quedan SIN EVIDENCIA. Las ventanas deben mantenerse visibles, sin minimizar.
- Visibilidad automática usa proyección y raycast; legibilidad, glifos y aspecto final requieren revisar los PNG. La presentación actual del Centinela expresa duración mediante aparición/desaparición, sin contador numérico añadido.
- Claude debe importar el nuevo `.cs`, versionar su `.meta`, reconstruir el Player y ejecutar el comando siguiente con su ruta real. El arranque QA existente realiza la conexión; no requiere componentes nuevos en escena.
- `QA_Salida/F5-3g/codex/BV.txt` no existe aquí; se usaron los criterios transcritos en el encargo. No se tocaron archivos N1b*, escenas, prefabs, reglas, Networking/Fusion ni registros de avance.

Ejecución pendiente (sustituir la ruta del Player; salida nueva):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Run-QaN2.ps1 -Case S -Build "<Player reconstruido>\Fracture.exe" -OutputDirectory QA_Salida/F5-2b/CB-S-1 -Region sa
```
