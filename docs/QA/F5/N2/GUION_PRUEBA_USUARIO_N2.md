# F5-2.g — Prueba manual del usuario: N2 «Campo Magnético» (guion corto)

Estado: **listo para el usuario (F5-2.g), sin ejecutar**. Se hace al cierre de N2 (F5-2.g), después de las corridas automáticas de F5-2.e/f. Cubre lo que solo puede comprobarse con el arma real, el teclado y el ratón. Sin guía previa en la Parte 1.

**Paquete:** `Builds/F5-08b-cq/Fracture.exe` (2026-11-25; añade el Guardián de F5-08.b, D-048, a lo anterior). Sustituye a `Builds/F5-2b-sil` (silueta de D-047), que a su vez sustituyó a `Builds/F5-2ef-g` (F5-2.e/f cerrados en automático el 2026-11-23; `docs/QA/F5/N2/F5-2ef_EVIDENCIA.md`). El respaldo del MVP no se toca.
**Teclas:** 1 empuje · 2 gravedad · 3 magnetismo + · 4 magnetismo − · clic izquierdo aplica · clic derecho retira la carga apuntada · Backspace reinicia el magnetismo (con 3/4 seleccionado) · R reinicio individual.

## Parte 1 — Individual, sin ayuda (≈10–15 min)
Menú → Individual → Continuar o Nueva partida hasta N2. Jugar hasta la salida.

| # | Pregunta | Respuesta |
|---|---|---|
| M1 | ¿Terminaste N2? (si No, dónde te quedaste) | |
| M2 | Duración aproximada (min) | |
| M3 | ¿Entendiste sin ayuda que la compuerta necesita gravedad **y** carga − en la misma caja? | |
| M4 | ¿El aviso «Suspende la pieza con Gravedad» u otros avisos se entendieron? | |
| M5 | ¿Quedaste bloqueado (caja atascada, compuerta que no abre, caída sin volver)? ¿Backspace o R lo resolvieron? | |

## Parte 2 — Individual, comprobaciones dirigidas (≈10 min)
| # | Acción | ¿Pasó lo esperado? |
|---|---|---|
| M6 | 3 + clic en una caja, 4 + clic en otra cercana: se atraen. Mismo signo en ambas: se repelen | |
| M6b | Con 3 o 4 seleccionado, apunta a una caja METAL: se ilumina (silueta). Apunta a una caja normal, a una pared o al vacío: no se ilumina (D-047) | |
| M7 | Pon 2 cargas +; intenta una tercera: se rechaza con aviso. Clic derecho en una: la plaza vuelve | |
| M8 | Deja una caja cargada 30 s: la carga sigue (no caduca) | |
| M9 | Carga (+ o −) directa al Centinela: queda inmóvil ~4 s con el signo visible y luego sigue buscando | |
| M10 | Con el Centinela adherido: empújalo (1) o aplícale gravedad (2): se suelta antes y la plaza vuelve | |
| M11 | Recién soltado, vuelve a cargarlo enseguida: no se adhiere (inmunidad ~2 s); después sí | |
| M12 | Con el Centinela adherido, lánzale una caja o hazlo caer al foso: queda neutralizado | |
| M13 | Empuja al Centinela y cárgalo en el aire: ¿cómo queda y qué pasa al soltarse? (describir) | |
| M14 | Las dos vías de la compuerta: caja baja (M4) y caja alta lateral (M5) | |
| M14b | Con la compuerta G abierta, ¿el Centinela de Z3 pasa por ella? Después de cerrarla (Backspace), ¿deja de pasar? | |
| M14c | Con el Centinela adherido, quítale el suelo de debajo si encuentras cómo (caída al foso o borde): ¿cae o queda colgado al soltarse? (describir) | |
| M21 | **Guardián (F5-08.b):** antes de abrir la compuerta G, el Centinela grande con armadura de Z3 está quieto y no te persigue. Al abrirla por primera vez, empieza a patrullar y a perseguir | |
| M22 | Empuja (1) al Guardián y luego al Centinela normal: el Guardián se desplaza menos y el empuje solo no lo neutraliza | |
| M23 | Lánzale la caja de Z3 (`Caja_06`, junto a él) con fuerza: queda neutralizado. Después, ¿lo atraviesas caminando y tus disparos pasan a través de él? | |
| M24 | Cárgalo (3/4): queda inmóvil ~4 s como el Centinela normal; con empuje o gravedad se suelta antes | |
| M25 | ¿El Guardián se distingue a simple vista del Centinela normal? ¿Te pareció justo o frustrante? (describir) | |

## Parte 3 — Cooperativo en dos laptops (≈10–15 min)
Laptop A: Cooperativo → Crear. Laptop B: Cooperativo → Unirse.

| # | Acción / pregunta | Respuesta |
|---|---|---|
| M15 | Uno aplica gravedad y el otro la carga −: la compuerta abre en las dos | |
| M16 | Los dos cargan a la vez con una sola plaza libre: solo entra una, y ambos ven lo mismo | |
| M16b | **B (cliente)** con 3 o 4 apunta a una caja METAL: B ve la silueta; sobre una caja normal o una pared, no. A no ve la silueta de lo que apunta B (D-047; el arnés automático no pudo acreditarlo en el Cliente) | |
| M16c | Uno carga + una caja METAL y el otro − otra cercana: se atraen y se unen; **en las dos laptops** las etiquetas muestran «· UNIDO» y se leen (no quedan tapadas al juntarse). UNIDO en red no tiene evidencia automática | |
| M16d | Guardián en cooperativo: uno lanza `Caja_06` y el otro observa; los dos ven al Guardián neutralizado en el mismo sitio | |
| M17 | B sale con cargas puestas (o con el Centinela adherido) y vuelve a entrar: ve el estado actual | |
| M18 | Con B fuera, A termina N2 solo | |
| M19 | ¿Algo se vio distinto en cada laptop (signos, cajas, Centinela, compuerta, HUD)? | |
| M20 | Tirones, saltos o retraso notable (Sí/No; dónde) | |

Devolver la tabla rellena y, si hubo algo raro, el `Player.log` de las dos laptops.
