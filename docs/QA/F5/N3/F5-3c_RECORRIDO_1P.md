# F5-3.c/d — recorrido N3 1P en el Editor: VICTORIA (2026-11-24, Claude)

Método: Play Offline con entrada guionizada por un títere en memoria (`DispatchProxy` sobre `IScriptedPlayerInput`). Va por la misma ruta que el teclado y no es código del proyecto. Copia en `Titere.cs.txt`; esta versión añade las órdenes `cerca`, `junto` y `z`. Historial anterior y defectos D2–D7 en `recorrido_1P_parcial.md`.

**Resultado: dos recorridos completos con victoria y sin intervenciones de QA.** EditMode 2102/2102 con la escena final.

| Recorrido | Datos de escena | Tiempo de misión | Capturas |
|---|---|---|---|
| A | Paquete D2–D7 + carriles + D8 (P2 en x 6, placas con material por defecto) | 07:24 | `victoria_1P.png`, `victoria_1P_hud.txt` |
| B | Lo anterior + P2 en x 5,5 + placas con μ 0,12 (definitivo) | 02:11 | `victoria_1P_final.png`, `victoria_1P_final_hud.txt` |

## Pasos (recorrido B; A igual salvo donde se indica)
1. **Hito 1** (C3): VA con carga − y viento desde 5 m → «Acceso habilitado» 1/3. PASA a la primera (8 veces en el día).
2. **G y S2**: al cruzar G aparece el aviso «Activación de S2». S2 patrulla el pasillo este (D8).
3. **RE** (Rejillas 1/2):
   - cuatro empujes al norte por el carril (x 5,5);
   - después, viento al este con la persiana abierta: P2 entra a 3,9 m/s y se para en (8,55; 47,56), contra el fondo y dentro de la placa.
   - S2 derriba una vez al jugador; reaparece en CP2 y sigue.
4. **RO** (Refrigeración sellada, Fase 2):
   - dos empujes al norte y dos al oeste por los carriles de RO;
   - viento en diagonal hacia (-8,2; 48) por la abertura sur. P1 entra y sella.
5. **F2**: desde el tablero, gravedad sobre P5 y viento hacia el centro del núcleo (rumbo 110,9°). Impacto 1/2 («NEXUS aturdido»); Retroceso, que devuelve P5 a su origen y conserva los sellos; mismo lanzamiento: impacto 2/2. «NEXUS detenido», «Salida — abierta».
6. **Salida**: la barandilla norte del tablero cierra el paso directo (según el §0.4). Se baja por la rampa y se rodea por el oeste: **«Misión completada — 02:11»**.

## D8 (patrulla de S2 en el pasillo este), pruebas pedidas por Codex en BL
| Prueba | Resultado |
|---|---|
| NavMesh P0↔P1 | `PathComplete`, 11 m, en los dos sentidos |
| Patrulla | Dos ciclos completos sin atasco |
| Detección, persecución, derribo y vuelta | Detecta desde el pasillo (a 6,4 m del jugador). Derribo con reaparición en CP2, y S2 vuelve a su línea; observado 4 veces |
| Caída al foso NE con habilidades | Gravedad sobre S2 en (10,75; 50,4) y empuje 3 s después: cae al fondo (y -8) y queda **Neutralized** |
| Jugador cae al foso NE | Reaparece en CP2 |
| Bloqueo tras neutralización | Recorrido A: S2 neutralizado por impacto de P2 en el carril de RE; rodó a x 7,1..8 y dejó libre el paso; RE se completó |
| Tres sellados RE con S2 activo | **3/3**: repetición 1 (P2 en x 6, acabó de entrar empujada por S2 en la persecución), 2 y 3 (P2 en x 5,5, solo empujes y viento, centro en x 7,0 y 7,02: justo) |

## Ajustes de datos derivados (sin código; pendientes de revisión de Codex BN)
- **P2 a x 5,5.**
  - Desde x 6, P2 ocupa hasta x 6,75 y, empujada al norte, choca con la esquina sur de la bahía RE (x 6,5) y se para. Observado en la repetición 1.
  - Con x 5,5 sube recta.
- **Placas con `Suelo_N3_Deslizante` (μ 0,12).**
  - Con el material por defecto, la pieza que entraba con viento se inclinaba en el borde de la placa y quedaba con el centro en x 7,0–7,02, al límite.
  - Con μ 0,12 llega al fondo de la bahía y sella con margen (recorrido B, en RE y en RO).
  - El sensor no cambia.

## Observaciones menores
- La salida está justo detrás de la barandilla norte del tablero; hay que bajar por la rampa y rodear por el oeste (unos 25 m). Es coherente con el §0.4 y no bloquea.
- S2 presiona mucho la zona de RE desde el pasillo: varios derribos por intento. Es jugable con reaparición en CP2.
- La barra inferior del HUD solo muestra «1 Empuje · 2 Gravedad»; el magnetismo y el viento aparecen en el panel izquierdo. Pendiente de revisar en la pasada de HUD (fuera de este alcance).

## Pendiente
- 2P Host/Cliente (recomendado xhigh): patrulla, derribos, sellos, impactos y reinicio, alternando operador.
- Build Settings y CampaignData N2→N3.
