# F5-1.h — Prueba manual del usuario: N1 «El Experimento» (guion corto)

Estado: **preparado, sin ejecutar**. Se hace al cierre de N1, después de F5-1.g (build de N1 y recorridos automáticos). Sin guía previa: el objetivo es ver si el nivel se entiende solo.

**Paquete:** `Builds/F5-N1/` (o el .zip que indique PROGRESO al cerrar F5-1.g). El respaldo del MVP no se toca.

## Parte 1 — Individual (≈10–15 min)
1. Menú → Individual. Jugar N1 hasta la salida **sin que nadie explique nada**.
2. Anotar al terminar:

| # | Pregunta | Respuesta |
|---|---|---|
| U1 | ¿Terminaste el nivel? (Sí/No; si No, dónde te quedaste) | |
| U2 | Duración aproximada (min) | |
| U3 | ¿En algún momento no supiste qué hacer o adónde ir? ¿Dónde? | |
| U4 | ¿Quedaste bloqueado sin poder seguir (caja atascada, salida que no abre, caída sin volver)? | |
| U5 | ¿Pudiste con los dos Centinelas usando el entorno? ¿Alguno resultó injusto? | |
| U6 | ¿Usaste la gravedad? ¿Para qué? | |

## Parte 2 — Cooperativo en dos laptops (≈10–15 min)
1. Laptop A: Cooperativo → Crear. Laptop B: Cooperativo → Unirse (como en A1–A15).
2. Jugar N1 juntos hasta la salida. Probar una vez a mitad de partida que B sale y vuelve a entrar.

| # | Pregunta | Respuesta |
|---|---|---|
| U7 | ¿Terminaron el nivel los dos? | |
| U8 | ¿Algo se vio distinto en cada laptop (cajas, Centinela, objetivos, HUD)? | |
| U9 | ¿La reentrada de B funcionó y vio el estado actual? | |
| U10 | Tirones, saltos de posición o retraso notable (Sí/No; dónde) | |

## Parte 3 — Teclas reales del magnetismo (≈5 min, un equipo)
Banco de pruebas (no es parte de N1; el magnetismo es de N2). En PowerShell, desde la carpeta de la build:
`.\Fracture.exe -fracture-individual -fracture-scene Sandbox_Magnetismo`
(retirar con clic derecho y reiniciar con Retroceso solo funcionan con el magnetismo seleccionado: 3 o 4).

Teclas: **3** = polaridad +, **4** = polaridad −, **clic izquierdo** = cargar el objeto apuntado, **clic derecho** = retirar la carga apuntada, **Retroceso** = reiniciar el magnetismo. Cupo: 2 cargas por signo.

| # | Pregunta | Respuesta |
|---|---|---|
| U11 | ¿3 y 4 cambian la polaridad y el HUD lo muestra? | |
| U12 | ¿Clic izquierdo carga y la caja se mueve hacia el anclaje (o se aleja); al capturarse se abre la compuerta? | |
| U13 | ¿Una 3.ª carga del mismo signo se rechaza con aviso en el HUD? | |
| U14 | ¿Clic derecho retira la carga apuntada (la compuerta se cierra si suelta la pieza)? | |
| U15 | ¿Retroceso devuelve las cajas a su sitio? ¿Alguna tecla hizo algo inesperado (p. ej. con 1/2 seleccionadas)? | |

## Parte 4 — FPS con el Editor de Unity CERRADO (≈7 min, sin tocar nada)
Con el Editor abierto, incluso el respaldo del MVP da ~1 tirón de 0,5 s por segundo, así que la medición solo vale con Unity cerrado.
1. Cerrar el Editor de Unity (y, si se puede, navegador y otros programas pesados). Equipo enchufado.
2. En PowerShell, desde `D:\RV\Fracture`: `powershell -ExecutionPolicy Bypass -File .\tools\Medir-FPS-N1.ps1 -Exe <ruta de la build>`
3. No tocar teclado ni ratón: abre N1 en individual (~1,5 min), luego host y cliente 2P (~2 min cada uno). El script se niega a correr si Unity sigue abierto.
4. Devolver la carpeta `QA_Salida\FPS\<fecha>\` o el texto que imprime al final.

## Qué devolver
Las tablas (vale con «Todo Sí» y las excepciones), el resultado de la Parte 4 y, si es posible, el `Player.log` del host (`%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log`). Claude redacta el acta corta en `docs/QA/F5/N1/`.
