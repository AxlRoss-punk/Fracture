# D-060 (propuesta) — Rayo pulsado del Guardián y escudo holográfico: postura de Claude

Fecha: 2026-12-05. Origen: feedback C1 del usuario (04-dic), grupo B; el usuario pidió abrir D-060 el 05-dic. Redactada antes de leer la postura de Codex. **Nada de esto está aprobado.**

## 0. Hecho que cambia el análisis
En C1 se dijo que el grupo B chocaba con «los enemigos no dañan, solo atrapan». Con el perfil D-058 eso ya no es exacto: el jugador tiene salud (100), y la captura del Centinela quita 25 con 1,25 s de intervalo y 1 s de invulnerabilidad (`PlayerHealthRules.Capture`). El pilar «sin daño directo» de D-058 (1) se refiere a que **el jugador no daña a los enemigos**. Un rayo que quite salud al jugador es otra fuente de daño del mismo tipo que la captura, no una ruptura del pilar. Aun así es una **mecánica nueva** y una desviación del GDD (los Centinelas solo atrapan por contacto), así que necesita esta decisión.

## 1. Postura: a favor, solo en versión mínima, por datos y con corte el 7-dic
Se puede antes de la congelación del 8-dic **solo** si:
- se limita al **Guardián** (el «Centinela grande» del feedback, N2) y queda **desactivado por defecto** en `SentinelData` (los demás Centinelas, el laboratorio del MVP y los bancos de QA no cambian);
- reutiliza la salud, la energía y las cápsulas de D-058 sin sistemas nuevos de recursos;
- el 7-dic a las 20:00 la regresión (EditMode completo, humo N1–N3 1P/2P, T1, Q5b, Q6b) está en PASA. Si no, se apaga por datos y se entrega sin él. El escudo, sin rayo, no aporta nada: se apagan juntos.

Si el usuario prefiere no arriesgar la congelación, la alternativa sensata es dejarlo para después de la entrega. Riesgo estimado: alto (dos mecánicas nuevas con red, HUD y entrada en tres días, con D-058 recién cerrado).

## 2. Rayo pulsado (Guardián)
- **Ciclo** (datos): con objetivo visible a ≤ 12 m, **aviso de 1,0 s** (el ojo se ilumina y se dibuja una línea fina de puntería que sigue al jugador), **la línea se congela** y salen **3 pulsos de 0,15 s separados 0,35 s** en esa dirección; después **4 s de recarga**. Se esquiva moviéndose de lado tras el congelado.
- **Efecto:** cada pulso que alcanza al jugador quita **15** de salud con una causa nueva `Beam` (la invulnerabilidad de 1 s hace que una ráfaga quite como mucho 15–30). Empuje horizontal leve (2 m/s) para que se note. No mata de un golpe con salud llena.
- **Bloqueos:** el rayo se corta con la geometría y con las piezas físicas (raycast con la máscara de visión); cubrirse detrás de una caja también sirve, lo que encaja con «disparas al mundo».
- **Límites:** no dispara mientras está aturdido, adherido, neutralizado o persiguiendo a < 2 m (ahí manda la captura); no dispara en la gracia de reaparición ni a jugadores caídos. Sin daño a otros Centinelas ni a piezas.
- **Autoridad:** regla pura `SentinelBeamRules` (estado aviso/ráfaga/recarga por tick) compartida Offline/Fusion; en Fusion el host decide impactos; el proxy solo presenta la línea y los pulsos a partir del estado replicado.

## 3. Escudo holográfico (jugador)
- **Entrada:** mantener **Q** (libre en el Input System y en las lecturas directas). Mientras está alzado: arco frontal de 100°, velocidad de movimiento ×0,6 y no se puede disparar ni usar habilidades. Solo bloquea el **rayo**; **no** bloquea la captura, los fosos ni el contacto (no rompe el combate ambiental).
- **Durabilidad:** 3 cargas por jugador (datos). Cada pulso bloqueado gasta 1. A 0 se rompe y no se puede alzar.
- **Reparación:** cada **cápsula de energía** recogida repara 1 carga además de su energía (sin objeto nuevo). Reaparecer en una estación o en R restaura el escudo completo. Sin regeneración pasiva.
- **Disponibilidad:** desde N2 (cuando aparece el Guardián). En N1 la tecla no hace nada y el HUD no lo muestra.
- **HUD:** tres segmentos junto a la salud; rótulo de una línea la primera vez: «Mantén Q para el escudo».
- **Red:** bit de entrada `Shield` en el input de Fusion; durabilidad y alzado por jugador en el estado replicado del host. Regla pura `PlayerShieldRules` compartida; en Offline la consulta el adaptador.

## 4. Qué no debe hacer
- No da al jugador forma de dañar enemigos; no cambia las neutralizaciones.
- No cambia los tiempos de los Centinelas normales, la ruta obligatoria ni los bancos de QA (desactivado por defecto).
- No convierte el combate con el Guardián en obligatorio: se puede evitar o cubrirse con piezas.
- No añade guardado nuevo: la durabilidad no se persiste (se restaura al reaparecer); evita otra cascada de firmas.

## 5. Archivos y pruebas
`SentinelData.cs` (+bloque de rayo), `SentinelBeamRules.cs` (nuevo), `SentinelController.cs`/`NetSentinel.cs` (cableado y presentación), `PlayerShieldRules.cs` + `PlayerShieldData.cs` (nuevos), `PlayerDamageCause.Beam`, adaptador Offline y `NetPlayer`/input Fusion, `EnergyPickupRules` (evento de reparación), HUD, `SentinelData_Guardian_D058.asset`. Codex escribe el código; Claude cablea escenas, HUD y QA.
EditMode: ciclo aviso→ráfaga→recarga por tick; congelado de la línea; corte por geometría; sin disparo en estados excluidos; daño `Beam` con invulnerabilidad; escudo bloquea solo frontal y solo `Beam`; durabilidad, rotura y reparación por cápsula; restauración al reaparecer; paridad Offline/Fusion de ambas reglas; desactivado por defecto = sin efecto. Player: humo N2 1P/2P con el Guardián disparando, más la batería completa.
