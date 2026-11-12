# Guía — prueba en dos equipos (F3-07)

**Objetivo (checklist F3-07):** evidencia real de una partida entre dos clientes en equipos distintos, con la latencia anotada.
**Duración:** unos 15 minutos. **Necesitas:** este equipo (el *host*, con Unity) y un segundo equipo con Windows 64 bits e internet (el *cliente*), mejor en otra red (datos del móvil o casa de un amigo). Ningún App ID se pega en el segundo equipo: el programa ya lo lleva.

## 1. Preparar el cliente (segundo equipo)
1. Copia `Builds/Fracture_F3-07_cliente.zip` (69 MB) al segundo equipo y descomprímelo en una carpeta.
2. Haz doble clic en `Fracture.exe`. Windows puede avisar de que el editor es desconocido: «Más información → Ejecutar de todos modos» (es el programa de prueba que construimos).
3. Verás el panel «FRACTURE · Sala cooperativa». No pulses nada todavía.

## 2. Crear la sala (este equipo, host)
1. En Unity abre `Assets/00_Scenes/Sala_Prueba_Red.unity` y pulsa ▶ Play.
2. En el panel deja el nombre `fracture-sala-1` (o pon uno nuevo) y pulsa **Crear sala (host)**. Tarda 1–2 minutos: espera a ver «Playing · Host … jugadores 1/2».

## 3. Unirse (segundo equipo)
1. Escribe **el mismo nombre de sala** y pulsa **Unirse**. Espera a «Playing · Client … 2/2».
2. Si sale `SessionNotFound`, el host aún no terminó de crear la sala: espera y reintenta. `RoomFull`: la sala ya tiene 2 jugadores.

## 4. Qué probar (5 minutos, anota Sí/No y lo raro que veas)
Controles: **WASD** mover · **Shift** correr · **Espacio** saltar · **botón derecho + ratón** girar · **F** usar habilidad · **1** Empuje / **2** Gravedad · **E** (mantener) activar · **R** (mantener 1,5 s checkpoint, 4 s reiniciar).

| # | Prueba | Resultado esperado | Sí/No |
|---|---|---|---|
| 1 | Cada jugador ve moverse al otro (cápsula azul = host, naranja = cliente) | Movimiento fluido sin saltos grandes | |
| 2 | Uno empuja una caja con F (tecla 1) | Ambos ven la caja moverse al mismo sitio | |
| 3 | Uno eleva una caja con la gravedad (tecla 2) | La caja sube y vuelve a caer en ambos | |
| 4 | Mantener E junto a un estabilizador (suroeste y sureste) | Progreso → activado, visto por los dos | |
| 5 | Con los dos activados, llegar a la salida norte | Victoria en ambos | |
| 6 | Dejar que el Centinela atrape a un jugador | Derribo (gris) y reaparición en el checkpoint, visto por ambos | |
| 7 | Mantener R 4 s | La misión se reinicia para ambos | |
| 8 | Un jugador cierra el programa y vuelve a entrar | Entra como jugador nuevo y ve la misión en curso | |

## 5. Latencia y registros
- El panel muestra **«Latencia»**: RTT actual, mínimo, medio y máximo en ms y el tipo de conexión (Direct / Relay). Anota esas cifras a los 2 minutos de jugar y al final.
- Cada instancia escribe líneas `[Latencia]` cada 5 s en su registro: en el cliente, `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Fracture\Player.log`; en el host, la consola de Unity (filtra por «Latencia»).
- Copia ambos registros a `docs/QA/F3/evidencias/` (o pásamelos) para el acta.

## 6. Qué devolverme
1. La tabla del punto 4 con Sí/No y observaciones. 2. Las cifras de latencia (host y cliente). 3. Los dos registros. 4. Si algo fue mal: qué hiciste justo antes y qué viste.
Con eso cerramos F3-07 y la fase F3.
