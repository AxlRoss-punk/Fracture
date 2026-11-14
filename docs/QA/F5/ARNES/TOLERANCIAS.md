# QA-ARN — tolerancias y lectura de evidencia

Declaradas antes de medir N1; base `5164693`, D-040 y D-041 §5. No heredar el límite p95 110 % ni los límites de memoria de la prueba de migración Single. No hay umbral FPS de campaña aprobado.

| Comprobación | Regla |
|---|---|
| Integridad | Mismo run y escena N1; roles reales Offline/Host/Cliente; guiones reconocidos; CSV completo con run_start/run_end; secuencia única, tiempos finitos/monótonos, dt>0 y FPS=1/dt; entrada sin duplicados por tick/actor |
| Fin | Duración coincide con catálogo C# (T1 51; T2 59; T3 73,5; T4 43; T5 36; T6 19,3; T10 34,2; T12 60 s; Quieto compañero+1); margen final 0,1 s |
| Estado limpio | Primera época: A/B a cero, sin victoria, cinco cajas y dos Centinelas no neutralizados |
| Eventos Offline↔Host/Cliente | Misma secuencia ordenada de objetivo/victoria/neutralización/derribo/gravedad/reinicio, valores e identidades iguales; tiempo ±máx(0,05 s; dos pasos máximos) |
| Eventos Host↔Cliente | Identidades/orden iguales; observación hasta 0,5 s + tolerancia de dos pasos, usando tick×dt compartido, no relojes locales de guion |
| Confirmaciones | Usos/resultados, causas, checkpoint y recuperaciones se comparan aparte de snapshots; faltante no se reconstruye como éxito |
| Poses finales | Última pose al menos 0,5 s antes del cierre común; estabilidad ≤0,02 m en ≥0,25 s; X/Z ±0,1 m; Y ±0,05 m. Sin asentamiento o muestras: SIN EVIDENCIA. No se exige trayectoria idéntica |
| FPS | CSV por frame, promedio=N/Σdt, p95=elemento ceil(0,95×N)-1 del dt ordenado; informar foco, duración y pausas, sin convertir FPS en un umbral de juego |
| T12 | Cada ventana local a/b/c dura 60 s; cobertura ≥59,5 s con foco en todos sus frames y suma dt coherente. b exige diez aceptaciones por habilidad y activación/restauración de gravedad; c cuatro recuperaciones confirmadas, cuatro acciones aceptadas y cuatro derribos/reapariciones |
| Preparación artificial | Cualquier qa_teleport/qa_body_place impide aprobar recorrido continuo; no impide evaluar por separado eventos de un ensayo preparado |

La comparación Offline↔2P evalúa un operador con compañero Quieto. Si ambos actúan, la carga, IA y eventos pueden diferir legítimamente: guardar ese ensayo como cooperación/carga mixta y comparar contra una referencia adecuada. `local`/`peer` se resuelve por el guion operador de cada cabecera, sin renombrar roles. Los CSV pueden contener más observación que la ventana del operador; revisar desfase de arranque y estado al cerrar. Un FAIL de secuencia requiere revisión de la evidencia, no corrección automática de reglas del juego.

Los errores de ejecución, victoria sin A+B, victoria con todos los jugadores observados derribados, aceptación de habilidades después de victoria, orden A/B contrario a T2, datos completos fuera de tolerancia y eventos extra incoherentes son FALLA. CSV ausente, inválido, truncado, aborto, falta de hitos/causas, poses móviles y falta de foco son SIN EVIDENCIA. Si el cliente pierde transiciones entre snapshots, el faltante se señala como SIN EVIDENCIA; las confirmaciones del relé permiten revisar qué ocurrió realmente.

**CONOCIDA se limita a diferencias medidas**, no exime un escenario entero. El comparador reconoce exactamente altura de cápsula 1,8→2 m, radio 0,35→0,5 m y offset vertical de pies +0,1±0,05 m entre Offline y red. Una cápsula de 3 m o una desviación horizontal no quedan exentas. Host↔Cliente no hereda estas excepciones.

Las demás diferencias de D-041 §5 se conservan y se investigan con CSV/acta: rayos del Centinela desde raíz+0,9/+1,6 m (raíz central en red), gracia de 3 s tras R completo en red frente a vida Offline nueva, integración de gravedad durante derribo/victoria, orden vidas/R/misión y consulta de poses libres. No hay una exención general programada para ellas: sin ensayo que delimite magnitud y causa permanecen SIN EVIDENCIA; una ruta imposible sigue siendo un bloqueo. No cambiar estas reglas ni ampliar tolerancias para conseguir PASA.

Se generan filas independientes por métrica y par, incluidas filas pendientes para T7/T8/T9/T11, bordes simultáneos y usuario. Para combinar resultados se usa FALLA > SIN EVIDENCIA > CONOCIDA > PASA. No se aprueba una prueba completa por tener filas PASA. El comparador procesa una repetición; Claude debe conservar y revisar tres repeticiones independientes por guion/rol, además de las actas manuales. Una fixture sintética del comparador o una ejecución .NET con stubs no es evidencia de Play ni del build.
