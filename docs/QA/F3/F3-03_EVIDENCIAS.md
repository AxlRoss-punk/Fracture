# F3-03 — Sala de 2 jugadores (evidencias)

**2026-11-12 · Claude (Editor) · estado: En revisión (pendiente de revisión de Codex, D-019).**
Adaptador `FusionSessionGateway` (implementa `ISessionGateway`, Host Mode, 2 plazas) y menú de prueba IMGUI `SessionDebugMenu` en la escena `Sala_Prueba_Red`. Argumentos de QA: `-fracture-host <sala>` y `-fracture-join <sala>`.

| Prueba | Resultado |
|---|---|
| Host en el Editor (Photon Cloud, región `sa`, SDK 2.1.4) | `Creating` → `Playing`, 1/2 jugadores |
| Cliente (build Windows de desarrollo) se une por nombre | Mismo nombre de sala; cliente `Playing · Client · 2/2`; host `2/2`; conexión directa |
| Cierre del cliente | Host vuelve a 1/2 y sigue en `Playing` (D-014) |
| Compilación, EditMode | Sin errores; 856/856 (antes de añadir el adaptador) |

Evidencia: `evidencias/01_F3-03_cliente.log` (registro del cliente). Instancias en el mismo equipo; la prueba entre dos equipos queda para el lote manual (F3-A).
**No verificado:** sala llena (3.º jugador), sala inexistente, salida del host con cliente conectado, reconexión, `RequestLeave` desde el menú (probado solo por código/Fusion); sin pruebas EditMode del adaptador (depende de Fusion).
