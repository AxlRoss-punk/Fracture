# F4-06 — Acta de demostración del MVP

**Plantilla sin ejecutar.** Copiar a un acta fechada al realizar la demostración; no convertir los resultados de F1/F2 ni la inspección estática en pruebas de esta entrega. Fuente: [MVP](../../MVP.md), precisado por D-011..D-018 y D-024..D-029, D-033. F5/campaña ampliada no forma parte de este cierre.

## Identificación y preparación

| Campo | Valor por completar |
|---|---|
| Fecha, hora y zona | Pendiente |
| Ejecutores y observador | Pendiente |
| Commit exacto / diff local incluido | Pendiente |
| Paquete Windows / SHA-256 | Pendiente |
| Unity / Fusion / backend / API / calidad | Pendiente |
| Equipo 1: SO, CPU/GPU/RAM, resolución y rol | Pendiente |
| Equipo 2: SO, CPU/GPU/RAM, resolución y rol | Pendiente |
| Red de cada equipo, Direct/Relay y RTT (muestras/min/medio/máx.) | Pendiente |
| F4-04, F4-05 y revisión de sus correcciones | Enlazar actas y defectos abiertos |

- [ ] Paquete extraído fuera de la carpeta del proyecto, guía breve disponible y logs separados por proceso.
- [ ] Prueba individual sin conexión y prueba online en dos equipos con el mismo paquete. El antecedente de dos procesos en un PC se identifica por separado.
- [ ] Registrar vídeo o secuencia continua con menú inicial, recorrido y final; evidencias de ambos roles en 2P. Teclado y ratón humanos, sin argumentos de automatización para los criterios de jugabilidad.

## Guion observado

1. Individual: menú → misión; caminar/mirar/correr/saltar, probar poderes sobre tres objetos, resolver encuentro por dos métodos en intentos identificados, activar ambos estabilizadores y ganar. Mostrar HUD, reaparición/checkpoint, recuperación de caja perdida y reinicio; volver al menú e iniciar otra partida.
2. Cooperativo: crear y unirse; ambos controlan su avatar, combinan gravedad/empuje y observan cajas/IA/objetivos. Activar estabilizadores (también simultáneamente), completar con un jugador activo en la salida y ver victoria en ambos. Repetir derribo/reaparición y R común con aviso del compañero.
3. Robustez: cliente sale y host continúa; cliente vuelve como jugador nuevo con progreso común; cerrar host lleva al cliente al menú con aviso. Intentar unirse en victoria/reinicio; repetir una sala nueva. Probar Esc/Alt+Tab/retorno, Volver al menú y Salir del ejecutable.

## Criterios literales del MVP y evidencia

Estados por fila: **Aprobado / Fallido / No verificado**. Registrar el resultado real en 1P y 2P cuando aplique; «N/A» requiere justificarlo. Una evidencia debe identificar archivo y punto del vídeo/log, fecha, prueba y commit/build.

| # MVP | Criterio | Prueba 1P / 2P | Observado y estado | Fecha / evidencia / commit o archivo |
|---|---|---|---|---|
| 1 | Se inicia una partida solo y se completa la misión desde el menú hasta la pantalla final. | Recorrido individual continuo sin conexión | No verificado | Pendiente |
| 2 | Personaje FPS puede caminar, mirar, saltar e interactuar sin errores bloqueantes. | Ambos modos; incluir carrera, foco y entradas interrumpidas | No verificado | Pendiente |
| 3 | Empuje y gravedad funcionan en al menos tres objetos interactivos. | Identificar los tres objetos y ambos efectos; ambos roles en red | No verificado | Pendiente |
| 4 | Enemigo puede neutralizarse indirectamente y no requiere daño directo. | Caída e impacto ambiental con causa observada; repetir en red | No verificado | Pendiente |
| 5 | El mismo obstáculo permite al menos dos soluciones verificadas. | Mismo encuentro: solución A y B, con reinicio entre intentos | No verificado | Pendiente |
| 6 | Dos instancias clientes se conectan, cada una controla su propio avatar y comparten misión. | Host Mode: dos participantes/avatares en dos equipos | No verificado | Pendiente |
| 7 | El resultado de empuje/gravedad, IA y objetivos coincide en ambos clientes. | Registrar acciones, resultados y capturas/logs de ambos; sin fuerza duplicada | No verificado | Pendiente |
| 8 | Reiniciar el objetivo no produce estado imposible o juego bloqueado. | Recuperación, checkpoint individual, R común, poses ocupadas, victoria y segunda partida | No verificado | Pendiente |
| 9 | Build Windows puede iniciarse y completar el flujo con una guía breve. | Arranque del paquete sin Editor; menú, 1P, 2P y cierre | No verificado | Pendiente |
| 10 | Cada criterio registra: fecha, prueba real, evidencia y archivo/commit. | Auditoría de todas las filas anteriores | No verificado | Pendiente |

## Incidencias y decisión

| ID / severidad | Modo y pasos | Esperado / observado | Evidencia | Corrección / diff revisado / repetición | Estado |
|---|---|---|---|---|---|
| Pendiente | — | — | — | — | — |

Resultado global: **No verificado**. Criterios aprobados: ___/10. Fallidos: ___. Pendientes: ___. Limitaciones de la demostración: ___. No cerrar F4-06/F4-07 con criterios obligatorios fallidos o sin prueba real; Claude actualiza los registros después de la revisión.

| Responsabilidad | Nombre | Fecha | Firma o aceptación explícita | Evidencia de aceptación |
|---|---|---|---|---|
| Ejecución e integración (Claude/QA) | Pendiente | — | — | — |
| Prueba manual y aceptación (usuario) | Pendiente | — | — | — |
| Revisión del cambio y evidencias | Pendiente | — | — | Commit base/HEAD y resolución de hallazgos |

Estas casillas no representan firmas existentes ni aprobación de diseño. Adjuntar [auditoría F4-05](PLAN_F4-05_AUDITORIA.md) y revisión del diff final antes de solicitar el cierre del MVP.
