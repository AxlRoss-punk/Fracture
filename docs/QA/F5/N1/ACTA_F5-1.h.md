# Acta F5-1.h — Prueba manual del usuario: N1 «El Experimento»

**Fecha:** 2026-11-19 · **Build:** `Builds/F5-fix9o` (código `8bdcc9e`; `main` = `d97d5df`). La laptop B usó `Builds/Fracture_F5-fix9o_cliente.zip` · **Guion:** `GUION_PRUEBA_USUARIO_N1.md` · **Ejecuta:** usuario · **Acta:** Claude
**Estado:** Partes 1–4 hechas. **Aprobada.**

## Parte 1 — Individual, sin guía
| # | Respuesta del usuario |
|---|---|
| U1 | Sí, terminó el nivel. |
| U2 | 02:18 (≈2 min 18 s, valor anotado por el usuario). |
| U3 | No: «es intuitivo». |
| U4 | No hubo bloqueos. |
| U5 | Sí: neutralizó a los Centinelas golpeándolos con las cajas. Ninguno resultó injusto. |
| U6 | Sí: usó la gravedad para llevar a los Centinelas al foso. |

## Parte 2 — Cooperativo en dos laptops (Host + Cliente, con reentrada de B)
| # | Respuesta del usuario |
|---|---|
| U7 | Sí, los dos terminaron el nivel. |
| U8 | No: nada se vio distinto entre las dos laptops. |
| U9 | Sí: la reentrada de B funcionó y B vio el estado actual. |
| U10 | No hubo tirones, saltos de posición ni retraso notable. |

## Parte 3 — Teclas reales del magnetismo (banco `Sandbox_Magnetismo`, fuera de N1)
| # | Respuesta del usuario |
|---|---|
| U11 | Sí a todo: las teclas 3 y 4 cambian la polaridad y el HUD lo muestra. |
| U12 | Dos cajas con carga + se repelen; si una es −, se atraen. Una caja cargada con − frente al imán + quedó capturada y la compuerta se abrió; al retirar la carga se cerró. **PASA.** |
| U13 | **PASA.** El cupo de 2 por signo funciona: la 3.ª carga del mismo signo se rechaza con aviso y pide retirar una. Solo 3 de las 5 cajas aceptan carga; las otras 2 muestran «No es metal manipulable» (`MagneticReason.NotMetal`). Por eso nunca puede haber más de 3 cajas cargadas en el banco: es un rasgo del diseño del banco, no un fallo del cupo. |
| U14 | Sí: el clic derecho retira la carga apuntada. |
| U15 | Todo bien: Retroceso reinicia el magnetismo y ninguna tecla hizo algo inesperado. |

## Parte 4 — FPS con el Editor cerrado (`tools/Medir-FPS-N1.ps1`, 2026-11-19 15:40)
Ventana de 60 s tras 30 s de calentamiento, 1280×720, sin vsync. Las tres corridas son válidas, sin pérdidas de foco. 2P en dos procesos del mismo equipo. Evidencia en `QA_Salida/FPS/20261119_154004/`.

| Rol | FPS medio | FPS mín | Peor frame | p99 | Frames > 20 ms | Errores | Referencia del MVP (F4-05) |
|---|---|---|---|---|---|---|---|
| Individual N1 | **981,1** | 61,0 | 16,39 ms | 1,56 ms | 0 | 0 | 927,1 |
| Host 2P N1 | **846,8** | 76,7 | 13,04 ms | 5,54 ms | 0 | 0 | 788,6 |
| Cliente 2P N1 | **870,3** | 65,5 | 15,27 ms | 3,03 ms | 0 | 0 | 710,9 |

- Latencia, medida en el host: RTT medio 7 ms (máx. 33) en la corrida del host y 24 ms (máx. 31) en la del cliente, conexión Direct.
- El log del cliente imprime `RTT 0 · conexión None`. Corrección tras la revisión de Codex (19-nov): el cliente **sí** mide su RTT, pero también añade una fila espuria para el jugador del host, y `GetPlayerConnectionType` solo es válido en el servidor. Es solo instrumentación, sin efecto en el juego (se corrige en `NetLatencyReport`).
- El tirón de ~0,5 s/s que se veía con el Editor abierto **no aparece** con el Editor cerrado (0 frames > 20 ms). **Medición en reposo**: no activa la carga sintética T12b/T12c, así que no acredita T12 (revisión de Codex, 19-nov). F5-1.g vuelve a En pruebas hasta medir b/c bajo carga con el Editor cerrado.

## Conclusión
- N1 se entiende sin guía y se completa en 1P y en 2P, sin bloqueos ni diferencias visibles entre laptops.
- Los Centinelas se neutralizaron con el entorno, tanto por impacto de caja como con gravedad y caída al foso, como pide el diseño.
- La reentrada de B con el estado actual queda cubierta por la prueba manual (U9). Es una **cobertura parcial** de T7/T8: faltan la salida del host, los estados concretos y el rechazo durante la victoria o el reinicio. T9 es el empuje simultáneo y no está cubierto (revisión de Codex, 19-nov). F5-1.f vuelve a En pruebas.
- Observación: la duración en 1P (≈2,3 min) es corta. Se registra como dato para el balance de la campaña, no como defecto.
- El banco del magnetismo pasa con teclado real (U11–U15).
- FPS válidos en reposo en los 3 roles, por encima de las cifras del MVP (b/c bajo carga, pendientes).
- No se reportaron defectos.
- **Veredicto: F5-1.h APROBADA** (prueba manual del usuario; las pruebas automáticas pendientes de F5-1.f/g no la invalidan). Queda abierta, sin bloquear, la FALLA de equivalencia Offline↔red de T1, que el usuario clasificó el 2026-11-19.
