# Campaña F5 — estructura por nivel (P1, D-031)

Plantilla común y mapa de niveles. Las tareas por nivel viven aquí (D-030: el checklist conserva una fila por nivel). Cada nivel se desglosa en detalle **al llegar a él**; los niveles 1 y 2 son los siguientes en detallarse (pendiente). P1 es progresivo: el MVP (F0–F4) se entrega primero.

## Reglas de campaña (instrucción de niveles, 2026-11-11)
1. Identidad visual, ambiental y jugable propia por nivel.
2. Una mecánica física principal por nivel; las habilidades previas siguen disponibles.
3. Desafíos con combinaciones de habilidades y varias soluciones.
4. Todos los niveles se completan en solitario y en cooperativo de 2, y su física se sincroniza online.
5. Reutilizar el sistema físico principal; sin sistemas independientes por nivel.
6. Sin bloqueos permanentes ni rutas imposibles.
7. Escenarios, biomas, físicas o habilidades fuera del GDD son P2 (`docs/BACKLOG_P2.md`).

## Mapa
| Nivel | Nombre | Física principal | Fila del checklist |
|---|---|---|---|
| 1 | El Experimento (escenario Laboratorio; distinto de `Mision_Laboratorio` del MVP) | Empuje cinético | F5-03 |
| 2 | Gravedad Rota | Manipulación gravitacional | F5-04 |
| 3 | Superficies Inestables | Alteración de fricción (F5-01) | F5-05 |
| 4 | Caos Dimensional | Viento (F5-02) y combinación | F5-06 |
| 5 | El Núcleo | Las cuatro físicas y NEXUS | F5-07 |

## Subtareas por nivel (N = número de nivel; estado y evidencia en PROGRESO)
| ID | Contenido | Responsable típico |
|---|---|---|
| F5-N.a | Escenario y ambientación | DES |
| F5-N.b | Física predominante | GMP |
| F5-N.c | Objetivos y obstáculos | DES |
| F5-N.d | Enemigos e interacciones | AIA |
| F5-N.e | Pruebas individuales | QA |
| F5-N.f | Pruebas cooperativas (2 participantes) | QA / NET |
| F5-N.g | Validación de funcionamiento | QA |

## Detalle activo
### Nivel 1 — El Experimento (F5-1.a–g)
Parte de `Mision_Laboratorio` (MVP). **Pregunta abierta P-014:** el GDD centra el nivel 2 en la gravedad pero no prohíbe usarla antes; el MVP ya la incluye. No se retira nada del MVP. Pendiente decidir solo cómo se presenta la progresión en P1.

### Nivel 2 — Gravedad Rota (F5-2.a–g)
Depende de F5-03. Detalle al iniciarlo.
