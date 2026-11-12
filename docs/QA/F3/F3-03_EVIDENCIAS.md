# F3-03 — Sala de 2 jugadores (evidencias)

**2026-11-12 · Claude (Editor) · estado: En pruebas (Codex revisó; falta prueba entre dos equipos, lote F3-A).**
Adaptador `FusionSessionGateway` (implementa `ISessionGateway`, Host Mode, 2 plazas) y menú de prueba IMGUI `SessionDebugMenu` en la escena `Sala_Prueba_Red`. Argumentos de QA: `-fracture-host <sala>` y `-fracture-join <sala>`.

| Prueba | Resultado |
|---|---|
| Host en el Editor (Photon Cloud, región `sa`, SDK 2.1.4) | `Creating` → `Playing`, 1/2 jugadores |
| Cliente (build Windows de desarrollo) se une por nombre | Mismo nombre de sala; cliente `Playing · Client · 2/2`; host `2/2`; conexión directa |
| Cierre del cliente | Host vuelve a 1/2 y sigue en `Playing` (D-014) |
| Revisión de Codex (D-019): 4 hallazgos aplicados | Runner en GameObject propio (Shutdown ya no destruye el gateway), cierre único e idempotente, cancelación desde el evento inicial, motivos de fin ajustados |
| Salir y volver a crear sala | Gateway sobrevive; `Inactive` (motivo Cancelled) y nueva sala hasta `Playing` |
| Host sale con el cliente conectado | Cliente: `Closing` → `Inactive` y puede reintentar (D-014). Motivo registrado `ConnectionLost` (se esperaba `HostLeft`): se añadió un registro de la causa de Fusion para afinarlo; `evidencias/02_...log` |
| Compilación, EditMode | Sin errores; 856/856 (con el adaptador y las correcciones) |

Evidencia: `evidencias/01_F3-03_cliente.log` (registro del cliente). Instancias en el mismo equipo; la prueba entre dos equipos queda para el lote manual (F3-A).
**No verificado:** sala llena (3.º jugador), sala inexistente, motivo exacto `HostLeft` al salir el host, reconexión, `RequestLeave` desde el menú (probado solo por código/Fusion); sin pruebas EditMode del adaptador (depende de Fusion).
