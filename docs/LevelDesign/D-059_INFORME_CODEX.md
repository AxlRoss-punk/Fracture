# D-059 — Informe de implementación

Base y HEAD: `b5309dcf28fe38f5b91bb2d5c3140731bf4ea278`, rama `codex/D059-alerta`. Cambios sin commit, solo en este worktree. **En revisión — No verificado en Unity.**

Implementado «Codex + acudir»: cercanía horizontal ≤6 / salida >7 m de un pendiente asignado; pulso de 6 s a ≤10 m por transición autoritativa pendiente→activado; alcance ×1,15 y persecución ×1,10 sin acumular. Cada pulso nuevo válido renueva el vencimiento; una revisión duplicada no lo renueva. `InvestigateAt` entrega un destino de navegación al cerebro, busca al llegar durante `SearchDuration` y vuelve a patrullar. Conserva Chase y las interrupciones; no difiere la convocatoria de un actor bloqueado. Se contempla la activación justo al vencer el aturdimiento. Camuflaje recibe primero el alcance de alerta; proximidad, FOV, demora, captura y velocidad de Patrol/Search conservan sus reglas.

Archivos modificados:

- `Assets/01_Scripts/AI/SentinelData.cs`: balance y validación, apagado por defecto.
- `Assets/01_Scripts/AI/SentinelBrain.cs`: `InvestigateAt(Vector3)`.
- `Assets/01_Scripts/AI/SentinelSensor.cs`: alcance de alerta antes de `EffectiveRange`.
- `Assets/01_Scripts/AI/SentinelController.cs`: estado por instancia, fuentes asignadas, percepción, velocidad y limpieza.
- `Assets/01_Scripts/Composition/OfflineSimulationDriver.cs`: relevo de eventos/snapshots antes de acciones y percepción.
- `Assets/01_Scripts/Networking/Fusion/NetSentinel.cs`: relevo exclusivo de autoridad, copia de asignación de escena y liberación de listeners.
- `Assets/Tests/EditMode/SentinelDataTests.cs`: lista de defaults ampliada junto con sus valores esperados; finitos y límites.

Archivos nuevos: `Assets/01_Scripts/AI/SentinelAlertRules.cs`, `Assets/Tests/EditMode/SentinelAlertRulesTests.cs` y este informe. Los scripts nuevos necesitan importación y `.meta` de Claude.

Leídos sin cambios: `MissionObjectives.cs`, `Stabilizer.cs`, `SentinelDetectionRules.cs`, `OfflineCamouflageAdapter.cs`. Se consume `MissionObjectives.ObjectiveStateChanged` mediante el relevo existente de `MissionDirector`; `Stabilizer.Present` no dispara nada. La restauración se distingue porque publica snapshot sin transición; una época nueva también limpia los pulsos. Se conserva el orden existente evento→snapshot.

API y cableado para Claude:

- En `SentinelData`: `_alertEnabled` (false); `_alertEnterRadius` (6), `_alertExitRadius` (7), `_alertPulseRadius` (10), `_alertPulseSeconds` (6), `_alertRangeMultiplier` (1.15), `_alertChaseMultiplier` (1.10). Activar solo los perfiles elegidos. Radios: `0 < enter < exit <= pulse`; duración positiva; multiplicadores ≥1; todos finitos.
- En cada `SentinelController`: `_watchedStabilizers`, inicialmente vacío. Arrastrar los **componentes Stabilizer** de su encuentro, con ObjectiveId válidos, distintos y presentes en la misión. El campo es `MonoBehaviour[]` validado mediante `IInteractable`: AI solo referencia Contracts/Physics, por lo que no necesita modificar assemblies. Mantener vacía la lista del jefe `Centinela_Z1`.
- Configurar esa lista en las plantillas Offline de escena. En Fusion, el host la copia una vez al aparecer buscando la plantilla por `EntityId` dentro de la escena del layout, incluidas las inactivas. Requiere una única plantilla Offline por ese ID; los actores con `NetSentinel` se excluyen de la búsqueda. Un ID ambiguo rechaza la configuración. No se amplió el alcance a `NetWorldLayout.cs`.
- Los adaptadores ya reenvían `ObserveAlertObjective(change, step)` y `ObserveAlertSnapshot(snapshot)`; `ClearAlerts()` limpia al liberar composición, desactivar, reconfigurar y restaurar. No hay componente nuevo que añadir al conductor.

Confirmación de red: `State` ya replica Search y `NetworkTransform` presenta el movimiento resultante. **El destino no existe como propiedad Networked separada en esta base**: lo mantiene el cerebro del host; los proxies no navegan ni necesitan simular ese destino. No se añadieron RPC ni reproducción histórica para entradas tardías.

Evidencia: revisión completa del diff y `git diff --check` sin hallazgos; comprobación de referencias de assemblies y de whitespace/conflictos en los scripts nuevos. Pruebas escritas para 6/7/10 m, histéresis por fuente, vencimiento exacto a 50/10/60 Hz, duplicados/renovaciones, aislamiento, datos inválidos, deshabilitación, jefe/lista vacía, viaje lógico→espera→Patrol, Chase e interrupciones, camuflaje, restauración/época nueva y copia de plantilla Fusion. **No se compiló ni se ejecutaron pruebas**; no se operó Unity ni se tocaron escenas, prefabs, assets o registros de avance.

Pendientes y riesgos: Claude debe compilar, ejecutar EditMode (incluidos Brain/Sensor/Data existentes) y observar navegación real y humo 1P/host+cliente/entrada tardía, con restauración y R completo. EditMode acredita el destino y la espera lógica; no demuestra una trayectoria NavMesh ni equivalencia física. Verificar rutas accesibles al estabilizador, IDs únicos y asignaciones del mismo encuentro/planta; estas referencias delimitan el alcance horizontal. Repetir la regresión A/B y camuflaje con el balance C1 antes de habilitar los perfiles de entrega.
