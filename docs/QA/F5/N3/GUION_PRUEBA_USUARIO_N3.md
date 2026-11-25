# F5-3.g — Prueba manual del usuario: N3 «Acceso al Núcleo» (guion corto)

Estado: **listo para el usuario (F5-3.g), sin ejecutar**. Se hace al cierre de N3, después de la regresión automática y de la validación en el ejecutable (`docs/QA/F5/N3/F5-3g_EVIDENCIA.md`). Cubre lo que solo puede comprobarse con el teclado, el ratón y dos laptops. Sin guía previa en la Parte 1. Revisado por Codex (BR, 7 cambios aplicados).

**Paquete:** `Builds/F5-3g/Fracture.exe` (commit `31bc4b0`). El respaldo del MVP no se toca.
**Teclas:** 1 empuje · 2 gravedad · 3 magnetismo + · 4 magnetismo − · 5 viento · clic izquierdo aplica · clic derecho retira la carga apuntada · **Retroceso (Backspace), con 3 o 4 seleccionado**: reinicia el magnetismo y devuelve las piezas a su origen, sin borrar hitos (tras un lanzamiento con viento, pulsa antes 3 o 4) · R mantenida: reinicio completo (borra los hitos).

**Entrar en N3:**
- Por la campaña: Menú → Individual → Continuar (si ya terminaste N2) o Nueva partida hasta N3.
- Atajo (no guarda progreso): abrir una terminal en la carpeta del paquete y ejecutar `Fracture.exe -fracture-scene N3_AccesoNucleo`. Individual y Cooperativo cargan N3 directamente.

## Parte 1 — Individual, sin ayuda (≈15–20 min)
Jugar N3 hasta la salida sin leer el resto del guion.

| # | Pregunta | Respuesta |
|---|---|---|
| N1 | ¿Terminaste N3? (si No, dónde te quedaste) | |
| N2 | Duración aproximada (min) | |
| N3 | ¿Entendiste sin ayuda que el receptor necesita una pieza con carga − **empujada con viento** hacia él para abrir el acceso? | |
| N4 | ¿Entendiste las rejillas (una pieza de 25 kg o más, quieta sobre la placa)? | |
| N5 | ¿Entendiste la fase 2 (lanzar una pieza contra la banda alta del núcleo, dos veces)? ¿Encontraste la pasarela con la caja de reserva? | |
| N6 | ¿Los avisos de NEXUS (persianas, contrapeso, pantalla, activación del Centinela) se veían 2 s antes y se entendían? | |
| N7 | ¿Quedaste bloqueado (pieza atascada, rejilla que no sella, caída sin volver)? ¿Retroceso o R lo resolvieron? | |

## Parte 2 — Individual, comprobaciones dirigidas (≈15 min)
Empezar una partida nueva de N3 (atajo o Individual) y seguir el orden de la tabla: algunas pruebas necesitan que todavía no se haya hecho la siguiente.

| # | Acción | ¿Pasó lo esperado? |
|---|---|---|
| N8 | Sobre un carril cian (deslizante), 5 + clic en la caja de 10 kg y después en una de 25 kg: las dos arrancan con el mismo empuje (el viento acelera igual sea cual sea la masa). En suelo normal una caja apoyada puede no moverse | |
| N9 | Carga − en una caja y llévala al receptor **sin** viento: no la captura y aparece «Impulsa la pieza con Viento». Con viento hacia el receptor: «Acceso habilitado» y la compuerta se abre | |
| N10 | Al cruzar la compuerta: aviso y el Centinela del pasillo este se activa (una sola vez) | |
| N11 | Deja que el Centinela te derribe: reapareces en el refugio (CP2) y sigues | |
| N12 | Haz caer al Centinela en el foso noreste (gravedad + empuje): queda neutralizado | |
| N13 | Contrapeso K (fase 1): cada cierto tiempo, con aviso, sube y cae en su franja. Las habilidades no le afectan y no cuenta para ningún hito | |
| N14 | Pon la caja de 10 kg sobre una placa: «Demasiado ligera para sellar». Una de 25 kg o más, apoyada, con el centro dentro de la placa y quieta 1 s: la rejilla se sella | |
| N15 | Las persianas avisan antes de cerrarse y nunca se cierran sobre una caja ni sobre ti | |
| N16 | Al sellar las dos rejillas sube una pantalla en el pasillo norte del núcleo. Si te pones en su sitio durante la subida, se para y vuelve abajo; puedes seguir el nivel igualmente | |
| N17 | Tras sellar las dos rejillas, pulsa 3 o 4 y Retroceso: las cajas vuelven a su origen y «Refrigeración sellada» se conserva. En fase 2, K se desplaza por su raíl (con aviso) | |
| N18 | Mantén R: se borran los hitos y todo vuelve al inicio, sin errores. Repite el nivel hasta la fase 2 | |
| N19 | Antes de «NEXUS detenido», entra en la salida: no da la victoria | |
| N20 | Desde la pasarela, gravedad a la caja de reserva y viento hacia el núcleo: impacto 1/2; 3 o 4, Retroceso y repetir: 2/2, «NEXUS detenido» y «Salida — abierta». Entra en la salida: «Misión completada» | |
| N21 | Por la campaña: al ganar N3 aparece la pantalla final de la campaña (no se carga otro nivel) | |

## Parte 3 — Cooperativo en dos laptops (≈15–20 min)
Laptop A: Cooperativo → Crear. Laptop B: Cooperativo → Unirse (con el atajo, las dos con `-fracture-scene N3_AccesoNucleo`). Seguir el orden: la salida y la reentrada van antes de la victoria.

| # | Acción / pregunta | Respuesta |
|---|---|---|
| N22 | Uno carga − la caja y el otro le da viento hacia el receptor: el acceso se abre en las dos | |
| N23 | Sellad cada uno una rejilla: las dos laptops ven los mismos sellos y la fase 2 | |
| N24 | B sale a mitad del nivel y vuelve a entrar: ve los hitos, sellos y piezas actuales | |
| N25 | **B (cliente)** sube a la pasarela y hace los dos impactos (con 3/4 + Retroceso entre ambos): cabe junto a la caja y los impactos cuentan en las dos laptops | |
| N26 | Victoria: entra uno en la salida y las dos laptops muestran «Misión completada» | |
| N27 | Partida nueva: con B fuera desde el principio o a mitad, A termina N3 solo | |
| N28 | ¿Algo se vio distinto en cada laptop (cajas, persianas, contrapeso, pantalla, Centinela, núcleo, HUD)? | |
| N29 | Tirones, saltos o retraso notable (Sí/No; dónde). Pasos estrechos para el compañero (Sí/No; dónde) | |

Devolver la tabla rellena y, si hubo algo raro, el `Player.log` de las dos laptops (`%USERPROFILE%\AppData\LocalLow\AxlRoss\FRACTURE\Player.log`).

Nota conocida: en red el avatar es algo más ancho que en individual (radio 0,5 frente a 0,35), así que algunos huecos entre cajas y paredes son más justos para el compañero (hallazgo 1 de `F5-3f_2P.md`). Si en N29 aparece algún paso imposible, anotar dónde.
