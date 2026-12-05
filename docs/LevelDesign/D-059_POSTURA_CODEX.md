# D-059 (propuesta) — Alerta de los Centinelas: postura de Codex

Fecha: 2026-12-05. Postura independiente (solo lectura; esfuerzo medium; 43 264 tokens). Encargo en QA_Salida/D-059/encargo_postura.txt.

1. **A favor de A4 antes del 8-dic, con alcance limitado y condicionado a QA.** La base ya separa cerebro, sensor y autoridad; permite añadir una alerta como modificador temporal, sin otro estado de navegación. El riesgo principal es acumularla con A2/A3 y dificultar demasiado los estabilizadores en 1P. Aprobaría los valores como hipótesis inicial, pendientes de prueba.

2. **Diseño mínimo propuesto**
   - **Cercanía:** alerta cuando el **Centinela** esté a ≤6 m de un estabilizador pendiente asignado al encuentro; sale a >7 m para evitar oscilaciones. Distancia horizontal, dentro del mismo encuentro, sin afectar otras plantas o salas.
   - **Activación:** la transición autoritativa de pendiente a activado genera un pulso de **6 s** para Centinelas asignados situados a ≤10 m. No se dispara por empezar, cancelar o repetir una interacción.
   - Varios estabilizadores no acumulan multiplicadores; otro pulso válido solo renueva el vencimiento.
   - **Efectos:** alcance visual ×**1,15** y velocidad de persecución ×**1,10**. Patrulla/búsqueda ×1; FOV ×1; proximidad ×1; demora de detección ×1.
   - Sobre A3, la persecución quedaría en **5,5/5,72/6,05 m/s**, por debajo de los 7 m/s de carrera.
   - `SentinelData`: habilitación —desactivada por defecto—, radios 6/7/10 m, duración 6 s y ambos multiplicadores. Validar valores finitos, radios ordenados y duración positiva.
   - **Regla pura compartida** con entradas de posición, activación y `SimulationStep`; acumuladores por Centinela, nunca escritos en el ScriptableObject. Offline la alimenta su conductor; Fusion, exclusivamente el host.
   - La alerta es independiente de Patrol/Chase/Search: no cambia destinos ni concede conocimiento del jugador.

3. **Límites obligatorios**
   - Sin guardia inmóvil, reunión automática junto al terminal, refuerzos, bloqueo de rutas ni modificación de NavMesh.
   - Sin ampliar captura, ignorar paredes, detectar automáticamente al activar o cancelar aturdimiento, adhesión y neutralización.
   - **Camuflaje:** aplicar primero el alcance de alerta y después `EffectiveRange`, conservando el suelo de proximidad y la demora adicional. Mantener la excepción actual para el objetivo ya perseguido.
   - **Centinela_Z1 jefe:** excluir explícitamente por configuración del encuentro; `SentinelKind` solo distingue Sentinel/Guardian y no identifica ese jefe. Preservar su trampa y la progresión D-058.
   - A/B deben poder completarse en 1P sin cooperación ni habilidades todavía bloqueadas. Si fallan, reducir/desactivar A4 antes de congelar.

4. **QA automática y aceptación**
   - T1/T12a pueden perder sus ventanas por detección anticipada y persecución más rápida. No he leído esas rutas: no afirmo conocer sus pasos concretos.
   - Ejecutarlas con A2/A3 fijados, comparando A4 apagado/encendido; registrar estabilizador, causa, tick de inicio/vencimiento y parámetros efectivos.
   - Repetir humo 1P y host+cliente: A/B, cancelación/reintento, aturdimiento, muerte, restauración y entrada tardía. La restauración limpia pulsos; no reproduce activaciones antiguas.
   - Equivalencia: mismas entradas producen mismos modificadores y vencimientos. La trayectoria NavMesh requiere prueba observada; EditMode no demuestra equivalencia física.
   - No resolver fallos retirando enemigos del humo o ampliando esperas sin verificar que la ruta continúa siendo viable.

5. **Archivos y pruebas propuestas**
   - Añadir `AI/SentinelAlertRules.cs`; modificar `SentinelData.cs`, `SentinelController.cs` y `SentinelSensor.cs`. Mantendría `SentinelBrain.cs` y `SentinelDetectionRules.cs` intactos pasando parámetros efectivos al sensor/controlador.
   - Conectar el evento autoritativo de misión mediante adaptadores mínimos Offline/Fusion; `NetSentinel.cs` recibiría la entrada antes de `Simulate`. La ubicación exacta del enlace Offline queda pendiente: no estaba entre los archivos autorizados.
   - `Stabilizer.Present` solo presenta colores: **no usarlo como disparador**, pues puede repetirse o ejecutarse en proxies.
   - EditMode: límites 6/7/10 m, vencimiento exacto, eventos duplicados, no acumulación, aislamiento entre instancias, datos inválidos, deshabilitación, exclusión del jefe, restauración y composición con camuflaje.
   - Claude configura perfiles y asociaciones en Editor y verifica ambas composiciones.

**Solo lectura: ningún archivo modificado ni prueba ejecutada. Postura independiente; no consulté la de Claude.**