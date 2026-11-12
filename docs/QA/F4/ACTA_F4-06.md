# F4-06 — Acta de demostración del MVP

**2026-11-12 · Preparada por Claude · estado: En pruebas — pendiente de la demostración humana.** Basada en `PLANTILLA_ACTA_F4-06.md` (Codex). Regla de la plantilla: los criterios de jugabilidad se demuestran **con teclado y ratón humanos** y el cooperativo **en dos equipos**; las pruebas automáticas de F2–F4 cuentan como **antecedente**, no como resultado de esta demostración. Por eso cada criterio queda «Pendiente» hasta que el usuario haga el guion de abajo.

## Identificación

| Campo | Valor |
|---|---|
| Commit del paquete | `d7842c8` (rama `claude/F2-07-validacion`; sin integrar a `main`) |
| Paquete Windows | `Builds/Fracture_MVP_Windows.zip` (39,9 MB) · SHA-256 `C11A34993D1B249CD58C09309E3EEFD36A3B4F989BDF587E3146C0C688FB342B (reconstruido el 2026-11-12 con el relevo 2, commit 3a0a902)` |
| Ejecutable | `Fracture.exe` (build final, no de desarrollo) · SHA-256 `E0F2357D8E9DB65FC9F144E51124E3B366089DE2D8496979070510E2282C8596` |
| Motor / red | Unity 6000.5.6f1 · URP · Photon Fusion 2.1.4 (Host Mode, Photon Cloud) |
| Equipo 1 (host) | Windows 11 Home · i7-14700HX · RTX 5060 Laptop · 32 GB · 1280×720 ventana |
| Equipo 2 (cliente) | **Pendiente** (lo aporta el usuario) |
| Red y RTT | Mismo PC (referencia): Direct, 28 ms medio (F3-07). **Dos equipos: pendiente** |
| Actas previas | F4-04 (`F4-04_EVIDENCIAS.md`), F4-05 (`ACTA_F4-05.md`), F2-07 (`../F2/ACTA_F2-07.md`), F3 (`../F3/F3-03_EVIDENCIAS.md`) |

## Criterios del MVP

| # | Criterio | Antecedente ya verificado (automático o del usuario) | Demostración humana (esta acta) |
|---|---|---|---|
| 1 | Partida individual completa desde el menú hasta la pantalla final | F2-07 P-04: victoria sin teletransportes (`../F2/evidencias/26`) y M global del usuario; F4-01: menú → Individual carga la misión | **Pendiente** |
| 2 | Caminar, mirar, saltar e interactuar sin errores bloqueantes | F1-07 y F2-07 P-06 (controles); F4-05: consola sin errores | **Pendiente** (1P y 2P) |
| 3 | Empuje y gravedad en ≥ 3 objetos | F2-07 P-08; en red: empuje idéntico en host y cliente (caja z 4→7,35) y gravedad (F3-05) | **Pendiente** (ambos roles) |
| 4 | Enemigo neutralizable sin daño directo | F2-07 P-11 (caída e impacto); en red el Centinela se simula en el host (F3-06a) | **Pendiente** (neutralizar en red no verificado) |
| 5 | Mismo obstáculo con ≥ 2 soluciones | F2-07 P-11 (Fall e Impact) | **Pendiente** |
| 6 | Dos clientes conectados, cada uno con su avatar y misión común | F3-03/F3-04 (dos procesos en un PC); F4-04 con el ejecutable final como host | **Pendiente** (dos equipos) |
| 7 | Empuje/gravedad, IA y objetivos coinciden en ambos clientes | F3-05 (caja idéntica), F3-06a (Centinela idéntico), F3-06b (A, B, salida y victoria en ambos) | **Pendiente** (dos equipos) |
| 8 | Reiniciar no produce estados imposibles ni bloqueo | F2-07 P-05; F3-06c/d (derribo, reaparición, R, reinicio común, entrada tardía); relevo de Codex (sin duplicados tras reiniciar) | **Pendiente** |
| 9 | Build de Windows arranca y completa el flujo con una guía breve | F4-04: arranca sin Editor; cooperativo 2/2 con el ejecutable final como host | **Pendiente** (otro equipo, guía) |
| 10 | Cada criterio con fecha, prueba, evidencia y commit | Esta tabla y las actas enlazadas | Se cierra con la demostración |

## Guion de demostración para el usuario (≈ 25 min; teclado y ratón)
**Preparación:** descomprime el paquete en cada equipo, fuera de la carpeta del proyecto. Graba la pantalla de este equipo si puedes (Win+Alt+R). Los registros quedan en `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log` (cópialos antes de volver a abrir el juego).
1. **Individual (equipo 1, ≈ 10 min):** Menú → Individual. Camina, corre (Shift), salta, mira. Empuja y eleva tres cajas distintas (1/2 + clic). Neutraliza el Centinela de una forma (caída al foso o caja empujada contra él) y, tras R 4 s, de la otra. Deja que te atrape una vez y comprueba la reaparición. Activa los dos estabilizadores (E) y llega a la salida: pantalla de victoria. F10 vuelve al menú.
2. **Cooperativo (dos equipos, ≈ 12 min):** el host pulsa Cooperativo → Crear sala; el otro, Cooperativo → mismo nombre → Unirse. Cada uno mueve su avatar; uno eleva una caja y el otro la empuja; cada uno activa un estabilizador; uno llega a la salida: victoria en ambos. Mantén R 4 s: reinicio para los dos. Que el cliente cierre y vuelva a entrar (sigue la misión). Que el host cierre: el cliente vuelve al menú con aviso. Anota la latencia del panel (F1).
3. **Robustez (≈ 3 min):** Esc / Alt+Tab y volver (P-28); «Volver al menú» y «Salir».

**Qué devolverme:** para cada fila de la tabla, Aprobado / Fallido y lo que viste; la latencia; los dos `Player.log`; y si los sonidos se oyen bien.
