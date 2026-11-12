# F4-02 — HUD (retícula, habilidad, recarga, objetivo, compañero)

**2026-11-12 · Claude (Editor) · estado: En pruebas** (datos verificados en 1 jugador y en cooperativo; falta la prueba manual con teclado y ratón reales y la revisión de Codex).

**Qué hay:** el HUD del MVP (`HudPresenter` con retícula, dos habilidades con selección y recarga, objetivo «Estabilizadores n/2», aviso de salida, estado y R) copiado a `Sala_Prueba_Red` y alimentado por `NetHud` con el estado replicado: misión (`NetMissionState`), vida y R (`NetLife`), recargas (`NetAbilities.PushReadyTick`/`GravityReadyTick`, replicadas por el host) y la habilidad elegida (1 Empuje / 2 Gravedad). **Panel nuevo del compañero** (arriba a la derecha): jugador, estado (activo / DERRIBADO), distancia en metros y, si mantiene R, cuánto lleva (D-028). En la misión individual el HUD ya existía (F2-05/F2-06); el panel de pruebas de la sala se oculta al jugar (F1 lo muestra).

| Prueba | Resultado |
|---|---|
| Host (Editor) con un cliente conectado | HUD visible: «Estabilizadores 0/2», retícula, «1 Empuje» seleccionado y «2 Gravedad», «Salida — cerrada» y «Compañero (jugador 2) · activo · 3 m» (`F4-02_hud_host.png`) |
| Cliente (build, entrando por el menú con `-fracture-join`) | El panel del compañero se actualiza en vivo («Compañero (jugador 1) activo · 7 m … 29 m … 3 m») (`F4-02_cliente_hud.log`) |
| Recarga replicada | El host lee `PushReadyTick` del cliente tras su disparo (tick 49121, 0,6 s de recarga después del uso) (`F4-02_cliente_hud_autofire.log`) |
| EditMode | 858/858, consola limpia |

**No verificado:** captura de pantalla del HUD del cliente (solo registros), la barra de recarga en vivo (solo el dato), el aviso de derribo y de R del compañero en pantalla, el resultado de cada habilidad («Empuje aplicado», «En recarga»…) y la guía de objetivo en 3D en el cliente (el HUD del MVP los tiene en el modo individual; en red solo se alimentó lo anterior), retícula que cambia de color según el objetivo apuntado, aviso de interacción (E) y aviso inicial de misión en la sala; HUD con 2 jugadores humanos.
