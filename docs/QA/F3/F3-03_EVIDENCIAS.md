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

## F3-04 — Jugadores y entrada sincronizados (2026-11-12, Claude; En pruebas)
`PlayerSyncCallbacks` (spawn/despawn por jugador, captura de entrada con el Input System), `NetPlayerInput` (INetworkInput) y `NetPlayer` (avatar con NetworkCharacterController; el host aplica la entrada y replica la pose), prefab `Avatar_Red`. El ensamblado `Fracture.Networking.Fusion` quedó registrado en `AssembliesToWeave` de `NetworkProjectConfig`. Es una prueba de sincronización con el controlador de Fusion: integrar `FpsMotor` y las habilidades es F3-05/F3-06.
| Prueba | Resultado |
|---|---|
| Host (Editor) + cliente (build, `-fracture-autowalk`) en la sala `fracture-qa-f304d` | Cada lado crea su avatar local y ve el remoto (`evidencias/03_F3-04_cliente.log`) |
| Movimiento del cliente visto en el host | Avatar del jugador 2: z 57,01 → 70,37 en ~2 s; sigue hasta salirse del suelo de 40 m y cae (esperado); el avatar del host quieto en (-1,5; 1,08; 0) |
| Cliente llega antes de que el host cree la sala | `SessionNotFound` correcto (sala inexistente probada) |
| EditMode | 856/856, consola sin errores |
**No verificado:** que el cliente vea moverse al host (el host no se movió), entrada real con teclado y ratón (solo `-fracture-autowalk`), desincronización bajo latencia, salto, dos equipos distintos.

**Revisión de Codex de F3-04 (D-019): 6 hallazgos aplicados** — el host sigue simulando con intención neutra si falta o es inválida la entrada (la gravedad no se detiene); el yaw se aplica después de `Move` y se acota a 0–360°; el salto usa flanco (`WasPressed`) y no estado mantenido; el ratón se acumula en cada actualización del Input System; el nacimiento elige una plaza libre (cápsula sin solapar). Reprobado con host (Editor) y cliente (build, `-fracture-autowalk`): avatar del cliente z 36,7 en el host con orientación 0°; avatar del host quieto en (-1,5; 1,08; 0); EditMode 856/856 (`evidencias/04_F3-04_cliente_corregido.log`). Sin verificar aún: el cliente viendo moverse al host y entrada real de teclado/ratón.
