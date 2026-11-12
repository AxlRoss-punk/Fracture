# F4-01 — Menú simple (individual / cooperativo / salir)

**2026-11-12 · Claude (Editor) · estado: En pruebas** (navegación verificada en el Editor; falta comprobarla en el ejecutable, F4-04, y con teclado y ratón reales).

**Qué hay:** escena `Menu_Principal` (primera del build) con `MainMenuController` (`Fracture.UI`): interfaz uGUI + TextMeshPro construida en código, sin assets externos, con la paleta del GDD (azul eléctrico y violeta sobre negro). Botones **Individual**, **Cooperativo (2 jugadores)** y **Salir**; el panel cooperativo pide el nombre de la sala (validado con `SessionRequest`) y ofrece **Crear sala (host)**, **Unirse a la sala** y **Volver**. `SessionLaunch` (Contracts) lleva la petición del menú a la escena cooperativa, que la consume al arrancar y crea o se une a la sala. En la sala, «Volver al menú» cierra la sesión y regresa. En la misión individual, **F10** vuelve al menú (provisional hasta el menú de pausa; no se usa Esc porque libera el cursor).

| Prueba (Editor, Play) | Resultado |
|---|---|
| El menú se dibuja | Título, subtítulo y tres botones (`F4-01_menu_principal.png`) |
| Cooperativo → panel de sala → Volver | Cambia de panel; vuelve al principal |
| Nombre de sala vacío o en blanco | Crear y Unirse quedan desactivados; con nombre válido, activos |
| Individual | Carga `Mision_Laboratorio` (conductor offline y atajo F10 presentes, consola limpia) |
| Cooperativo → Crear | Carga `Sala_Prueba_Red`; el host queda en `Playing` en la sala elegida (`fracture-qa-f401`) |
| Volver al menú desde la sala | Sesión cerrada, 0 conexiones vivas, de vuelta en `Menu_Principal` |
| EditMode | 858/858 |

**Límites:** los botones se pulsaron por código (`onClick`), no con el ratón; «Salir» no se ejercitó (en el Editor detiene Play); el menú de pausa, opciones y audio siguen pendientes (F4-03); `MainMenuPresentation` (Codex) no se usó: el menú actual es más simple y no depende de `ISessionGateway`; la escena cooperativa es la sala de pruebas (arena con la misma misión), no `Mision_Laboratorio`: decidido (D-033): el cooperativo del MVP se juega en `Sala_Prueba_Red`; unificar con el laboratorio queda aplazado a si sobra tiempo; el ejecutable empaquetado para F3-07 es anterior al menú (arranca directo en la sala) y sigue siendo válido para esa prueba.
