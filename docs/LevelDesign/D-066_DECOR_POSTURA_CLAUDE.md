# D-066 — Decoración de escenarios con Tripo (postura de Claude)

Fecha: 2026-12-08. Pedido del usuario: «ahora que tenemos Tripo podemos mejorar escenas con el MCP, sin exagerar» y «Sí, abre D-066».

## Contexto
- Hoy es la congelación de contenido (D-052, 8-dic) y la entrega es el 10-dic. Cualquier cambio en las escenas debe ser reversible y no tocar el juego.
- Ya hay modelos Tripo integrados sin cambiar el juego: los enemigos v2 (00a211e, F5-12.s). Son FBX en `Assets/06_Models/Tripo/`, guardados con LFS.
- La memoria de estilo apunta a hormigón y metal oscuros, luz fría y acentos teal y rojo.

## Propuesta
1. **Solo decoración.** No se tocan objetos de juego: cajas y bloques manipulables, imanes, piezas del dispositivo, estabilizadores, compuertas, Centinelas, NEXUS, colliders de suelo y pared, NavMesh ni volúmenes. Tampoco cambian reglas, datos, catálogos, red, número de actores ni contratos de QA.
2. **Catálogo corto y reutilizado.** Cinco modelos Tripo en versión de pocos polígonos (smart low poly, ≤ 8k triángulos cada uno), en materiales oscuros sin emisión fuerte, para que no compitan con los colores reservados: violeta de fractura, naranja de objetivos, rojo de compuertas y azul de lo manipulable.
   - Consola de laboratorio (N1).
   - Rack de servidores (N1 y N3).
   - Tuberías con válvula (N2 y N3).
   - Contenedor o barril industrial (N2).
   - Mazo de cables de suelo (los tres niveles).
3. **Colocación prudente.** Entre 8 y 15 instancias por nivel, pegadas a paredes, en esquinas o en fondos visibles fuera de las rutas, saltos y zonas de empuje.
   - **Sin collider, Rigidbody ni scripts.** Nada puede chocar con ellas, así que no alteran la física ni la red.
   - **Fuera del alcance del jugador.** Se colocan donde no se puede llegar ni atravesarlas a la vista: detrás de barandillas, sobre plataformas inaccesibles, en nichos de pared o en el techo.
4. **Escenas.** Solo `Campana/D058/N1–N3`, que son las de la entrega en 1P y 2P. Al ser objetos estáticos de la escena sin NetworkObject, se ven igual en host y cliente.
5. **Salida segura.** Todo cuelga de una raíz `Decor_D066` por escena. Apagarla devuelve la escena exactamente a como estaba. Corte: 9-dic a las 12:00; si no está en verde, se apaga y la entrega sale sin decoración.
6. **Pruebas antes de integrar.**
   - EditMode nueva: bajo `Decor_D066` no hay Collider, Rigidbody, MonoBehaviour ni NetworkObject, todo es estático y se cumple el presupuesto de triángulos (≤ 120k por nivel).
   - Ninguna instancia invade las rutas: no se solapa con el volumen de juego de los objetos manipulables ni con los puntos de aparición, comprobado con los bounds frente a esos objetos.
   - Batería EditMode completa, FPS sin caída en N1–N3 y humo en Player 6/6 (1P y 2P).
   - Capturas para el usuario.
   - Revisión D-061 con APROBADO antes de `main`.
7. **Créditos de Tripo.** Antes de generar se da una estimación; se generan los cinco modelos una sola vez y se elige sin iterar.

## Fuera de alcance
Posproceso (bloom, color, AO), cel-shading, iluminación nueva, el pase de Blender aparcado (D-054..D-057), el héroe C2 y cualquier modelo que sustituya a un objeto de juego.

## Riesgos
- Perder legibilidad, por ruido visual cerca de los objetos manipulables. Mitigación: distancia mínima a ellos y materiales oscuros.
- Peso de la build y del LFS: unos 5 FBX y sus texturas, de 10 a 20 MB.
- Tiempo: unas 4 o 6 horas, a un día de la entrega.
