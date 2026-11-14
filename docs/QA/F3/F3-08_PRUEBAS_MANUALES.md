# Hoja de pruebas manuales — cooperativo en el laboratorio (F3-08b/c/d, F3-07)

**2026-11-12 · Preparada por Claude.** Sustituye a la tabla de `GUIA_PRUEBA_DOS_EQUIPOS.md`, cuyos controles ya no valen (el cooperativo usa ahora los del individual). Cierra F3-08b/c/d («En pruebas») y aporta la evidencia de F3-07.
**Build:** `Builds/F3-08/Fracture.exe` (commit `915f6f0`). Para el segundo equipo: `Builds/Fracture_F3-08_cliente.zip`. **Los dos equipos deben usar esta misma build**: las anteriores no son compatibles.
**Duración:** parte A ≈ 15 min (un solo PC); parte B ≈ 15 min (dos equipos).

**Controles (iguales en individual y cooperativo):** WASD mover · Shift correr · Espacio saltar · ratón mirar · **clic** usar habilidad · **1** Empuje / **2** Gravedad · **E** mantener: activar · **R** mantener 1,5 s = checkpoint, 4 s = reiniciar misión · **Esc** o **F1** panel de sala (latencia y «Volver al menú») · **F10** menú.

## Parte A — un solo PC, dos ventanas
1. Abre `Builds/F3-08/Fracture.exe` **dos veces**. Cada ventana recibe teclado y ratón solo cuando tiene el foco: haz clic en ella antes de jugar.
2. Ventana 1: Menú → **Cooperativo** → escribe un nombre de sala → **Crear sala**. Espera a estar dentro del laboratorio.
3. Ventana 2: Menú → **Cooperativo** → el **mismo nombre** → **Unirse**.

| # | Prueba | Resultado esperado | Sí/No |
|---|---|---|---|
| A1 | Comparar las dos ventanas con una partida individual | Mismo mapa, HUD (aviso inicial, controles, objetivo, balizas), cámara y controles; el cliente aparece en A o B, sin solaparse | Sí |
| A2 | Mirar con el ratón sin pulsar botones; usar con clic; Esc y volver | Mira sin botón derecho; Esc libera el cursor y no dispara; al volver, sin movimientos fantasma | Sí |
| A3 | Apuntar a una caja y al Centinela | Se resaltan solo en la ventana de quien apunta; el visor del Centinela cambia de color al perseguir/buscar | Sí |
| A4 | **Entrada tardía:** cierra la ventana 2. En la 1, mueve una caja y elévala con la gravedad (2 + clic); mientras flota, vuelve a abrir el juego y únete | El que entra ve la caja en su sitio actual, flotando con el brillo violeta, y la ve caer a la vez que el host; aparece en el inicio | Sí |
| A5 | Con un estabilizador ya activado, vuelve a entrar | No reaparece el aviso inicial; el objetivo muestra 1/2 | Sí |
| A6 | **R 1,5–4 s** (soltar antes de 4 s) en cada ventana | Solo ese jugador vuelve a su checkpoint; cajas, misión y compañero siguen igual | Sí |
| A7 | **R 4 s** en el cliente, y otra vez en el host | Ambos ven el aviso mientras se mantiene; todo vuelve al inicio (cajas, Centinela, estabilizadores, salida cerrada) y los dos aparecen en el inicio | Sí |
| A8 | Mantener R sin soltar después del reinicio | No encadena reinicios | Sí |
| A9 | Los dos pulsan R 4 s a la vez | Un solo reinicio | Sí |
| A10 | Ganar (2 estabilizadores + salida) y pulsar R | Victoria en ambos; R reinicia para los dos | Sí |
| A11 | Intentar unirse justo durante la victoria o un reinicio | No entra (o entra después), sin avatar fantasma | Sí |
| A12 | Neutralizar el Centinela empujándolo al foso o con una caja | Lo ven las dos ventanas | Sí |
| A13 | Cliente: Esc → Volver al menú; luego Cooperativo → Unirse otra vez | El host sigue; el cliente vuelve como jugador nuevo en el inicio | Sí |
| A14 | Host: F10 (o Esc → Volver al menú) | El cliente vuelve al menú con un aviso | Sí |
| A15 | En cada ventana: menú → Individual → F10 → Cooperativo → menú | Cada modo arranca bien; el cursor funciona en el menú; no se reabre una sala vieja | Sí |
| A16 | Durante toda la prueba | Sonidos al usar habilidades, activar y ganar; nada suena «de golpe» al entrar o reiniciar | Omitida (audio a cargo del usuario) |

## Parte B — dos equipos (F3-07)
1. Copia `Builds/Fracture_F3-08_cliente.zip` al segundo equipo (mejor en otra red), descomprímelo y abre `Fracture.exe` («Más información → Ejecutar de todos modos» si Windows avisa).
2. En este equipo abre `Builds/F3-08/Fracture.exe` → Cooperativo → **Crear sala**; en el otro, el mismo nombre → **Unirse**.
3. Repite **A1, A4, A7, A10, A13 y A14** y anota la **latencia** del panel (Esc o F1) a los 2 minutos y al final.

| # | Prueba | Sí/No | Observaciones |
|---|---|---|---|
| B1 | A1 en dos equipos | Sí | Cubierta por A1–A15 en dos laptops |
| B2 | A4 en dos equipos | Sí | Cubierta por A1–A15 en dos laptops |
| B3 | A7 en dos equipos | Sí | Cubierta por A1–A15 en dos laptops |
| B4 | A10 en dos equipos | Sí | Cubierta por A1–A15 en dos laptops |
| B5 | A13 y A14 en dos equipos | Sí | Cubierta por A1–A15 en dos laptops |
| B6 | Latencia (RTT medio/máx., Direct o Relay) | — | RTT medio 24 ms, mín 7, máx 46, Direct (53 muestras del host; reentrada: medio 25, máx 32); `docs/QA/F3/evidencias/F3-07_latencia_dos_laptops_2026-11-14.txt` |

## Qué devolverme
1. Las dos tablas con Sí/No y lo raro que veas (qué hiciste justo antes).
2. La latencia de la parte B.
3. Los registros: `%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log` de cada equipo; cópialo antes de volver a abrir el juego, porque se sobrescribe. En la parte A las dos ventanas comparten ese archivo, así que basta con anotar los fallos.

Con esto se cierran F3-08b/c/d, F3-07 y la parte cooperativa de F4-06.

## Resultado (2026-11-14, prueba del usuario)
A1–A15: **Sí, las 15**, hechas con dos laptops (host `Builds/F3-08`, cliente `Fracture_F3-08_cliente.zip`), un jugador en cada equipo. A16 omitida (audio a cargo del usuario). B1–B5 cubiertas por esa partida; B6 sacada del `Player.log` del host: RTT medio 24 ms, mín 7, máx 46, Direct (53 muestras del host; reentrada: medio 25, máx 32). Sin fallos, así que no se pidió `Player.log`.
