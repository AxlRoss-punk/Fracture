# F4-04 — Build de Windows y escena inicial

**2026-11-12 · Claude (Editor) · estado: En pruebas** (arranca y funciona sin el Editor; falta la auditoría de FPS y errores de F4-05 y la prueba en otro equipo).

**Configuración:** escenas del build en este orden — `Menu_Principal` (inicial), `Mision_Laboratorio`, `Sala_Prueba_Red`, `Sandbox_Laboratorio`. Ejecutable final (no de desarrollo) de Windows 64 bits: `Builds/MVP/Fracture.exe` (105 MB; `Builds/` no se versiona). Paquete para llevar a otro equipo: `Builds/Fracture_MVP_Windows.zip` (39,9 MB; incluye el App ID, no compartir).

| Prueba | Resultado |
|---|---|
| Compilación final | Correcta, 0 errores, 8 advertencias del compilador |
| Arranque independiente del Editor (Unity cerrado a propósito) | El proceso queda vivo 25 s, sin excepciones ni errores en su registro (`inicio.log`) |
| Cooperativo sin Editor | Host = ejecutable final (`-fracture-host`, entra por el menú a la sala) y cliente = ejecutable de desarrollo: `Playing · Host … jugadores 2/2`; el cliente mide RTT de 5–17 ms (`F4-04_host_build_final.log`, `F4-04_cliente.log`) |
| EditMode | 883/883 |

**No verificado:** el menú dibujado en pantalla en el ejecutable (solo el registro: no se hizo captura), clic real en los botones del menú del ejecutable, «Salir» en el ejecutable, la misión individual en el ejecutable, rendimiento (F4-05), otro equipo sin Unity instalado, resolución y pantalla completa, y que `Player.log` no se llene de advertencias en una sesión larga.
