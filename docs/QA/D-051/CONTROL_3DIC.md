# Control del 3-dic — D-051 (dispositivo, encuentros, historia)

Build candidata a congelación: **`Builds/F5-11c4`** (= `main`). Paquete listo para copiar: `Builds/Fracture_F5-11c4_control_f78bd93.zip` (46 MB; extraído arranca N1 1P/2P sin errores); descomprímelo en los dos equipos. Dos equipos con la **misma** build (host y cliente). Anota PASA/FALLA y una línea por fila.

## Dispositivo (obligatorio; si falla, se retira y el dispositivo vuelve a estar montado desde el inicio)

| # | Modo | Qué hacer | PASA si |
|---|---|---|---|
| 1 | 1P | N1: intenta usar 1/2 antes de recoger nada; recoge A y luego B (E) | Antes: ranuras BLOQUEADO y sin efecto. A: el arma muestra el armazón. B: aviso con los controles, destello y Empuje y Gravedad funcionan |
| 2 | 2P | Host recoge A y cliente recoge B (y al revés en otra partida) | Los dos ven lo mismo y ambos pueden usar 1/2 |
| 3 | 2P | Los dos pulsan E a la vez sobre la misma pieza | Se acepta una sola vez; sin avisos dobles |
| 4 | 2P | El cliente entra tarde con 0, 1 y 2 piezas recogidas | El HUD y el arma correctos; no repite el aviso ni el destello antiguos |
| 5 | 1P/2P | Te derriba el Centinela / R 1,5 s | Conservas piezas y habilidades |
| 6 | 1P/2P | R 4 s (reinicio completo), desde host y desde cliente | Las piezas del nivel vuelven a su pedestal y se pierden sus habilidades; las heredadas se conservan |
| 7 | 1P/2P | Llegar a N2 y N3 (y por Continuar) | N2: Empuje y Gravedad; el núcleo da Magnetismo (3/4). N3: hereda todo; el núcleo da Viento (5) |
| 8 | 2P | El cliente sale y vuelve a entrar | El progreso común se mantiene |

## Encuentros (b)

| # | Modo | Qué hacer | PASA si |
|---|---|---|---|
| 9 | 1P | N1 Z2: desde el sur, lanza Caja_03 contra el Centinela | Queda neutralizado y A es accesible |
| 10 | 1P | N1 Z2: Gravedad sobre el Centinela en el tramo este y empuje hacia el foso | Cae al foso; tú no caes |
| 11 | 1P | N1 Z2: rodea por el oeste sin neutralizarlo | Llegas a A y a Z3 sin derribo |
| 12 | 1P | N2 Z2: desde el puesto, Gravedad y carga negativa en la pieza inferior (M4) | Asciende, se captura y abre |
| 13 | 1P | N2 Z2: lo mismo con la pieza del apoyo lateral (M5) | Se captura y abre |
| 14 | 1P | N2 Z2: activa A y resuelve el receptor sin neutralizar | Sin encierro; Z3 accesible |
| 15 | 2P | El cliente ejecuta 9 y 13 mientras el host observa a cubierto | Mismo resultado en ambos |
| 15a | 1P | N1: tira Caja_03 al foso o déjala fuera del alcance | La caja se recupera y el encuentro sigue siendo resoluble (foso ya comprobado por Claude: PASA, vuelve a su sitio en 2 s) |
| 15b | 1P | N2: Backspace con alguien o algo encima del origen de una pieza | La recuperación espera y la pieza vuelve al despejarlo, sin solaparse (comprobado por Claude: PASA) |
| 15c | 1P/2P | N1 y N2: tras una persecución, aléjate | El Centinela vuelve a su patrulla completa (1P ya comprobado por Claude: PASA, `QA_Salida/F5/D051/patrulla_tras_persecucion.md`; falta 2P) |
| 15d | 1P | N2: entra en Z3, que G se cierre, y vuelve | No quedas encerrado. Claude: con G cerrada no hay vuelta a pie (Z3 queda sellada); la salida es mantener R (vuelve al checkpoint). **Decide si eso te vale** |
| 15e | 1P/2P | Desde el punto de observación de N1 (al sur del paso oeste) y de N2 (noroeste), con la cámara Offline y la de red | Se leen amenaza, recurso y destino (rótulo «Estabilizador Oeste»), sin que te detecten en patrulla normal |
| 15f | 2P | T1 continuo con el cliente recogiendo las piezas (Claude, con arnés) | HECHO: 22 PASA, 0 FALLA (`T1_prologo_inv_cont`) |

**Si falla cualquiera de las filas 9–15f, se corrige o se revierte la unidad (b) antes del cierre del 5-dic.**

## Historia (c)

| 16 | 1P/2P | Recorrido menú → N1 → N2 → N3 → final | Cada frase aparece una vez, legible, sin tapar avisos del dispositivo |

Sonidos: los ganchos existen (pieza recogida / ensamblado / núcleo instalado) pero sin clip; se asignan al final.

## Ya comprobado automáticamente por Claude (build F5-11c4, mismo PC)

T1 preparado y T12a 52 PASA/0 FALLA; cliente recolector T1 preparado 20/0 y continuo 22/0; Q2 campaña N1→N2 2P PASA (salida de host y de cliente); Q1/Q4/Q5/Q6 8/8 PASA (2 ciclos); humo N1–N3 1P/2P 0 errores; patrulla tras persecución N1/N2 1P PASA. Nada de esto sustituye la prueba con dos equipos.
