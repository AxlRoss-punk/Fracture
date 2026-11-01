# F0-01 — Revisión del GDD y confirmación de alcance

**Fecha:** 2026-11-01 · **Responsable:** DIR (Claude) · **Revisión cruzada:** Codex
**Documentos revisados:** `FRACTURE_Reality_Warfare_GDD_v1.0.docx`, `FRACTURE_MVP_Especificacion_v1.0.docx`, `MVP.md`, `CHECKLIST_MVP.md` / `.docx`, `DECISIONES.md`, `RESPONSABLES.md`, `PROGRESO.md`.
**Resultado:** el alcance del MVP se confirma sin cambios. Se detectaron ambigüedades que no cambian el alcance, pero deben resolverse antes de las tareas indicadas (sección 5).

## 1. Identidad del producto (GDD v1.0)
- FPS 3D en primera persona para PC Windows, teclado y mouse. Motor Unity, C#, red con Photon Fusion 2.
- Principio de diseño: **«Disparas al mundo, no al enemigo»**. Las herramientas modifican el entorno; no restan puntos de vida directamente.
- Seis pilares: combate indirecto, manipulación física, libertad creativa, cooperación sin obligar a jugar acompañado, enemigos con vulnerabilidades físicas, progresión y rejugabilidad.
- Reglas de viabilidad (GDD 4.6): solo objetos/superficies marcados son modificables, efectos temporales con límites, objetivos que nunca quedan bloqueados, reinicio ante estados imposibles, sin simulación física total ni destrucción completa.

## 2. Alcance del MVP confirmado (D-002)
| Área | Incluido en el MVP | Tarea |
|---|---|---|
| Jugador | Caminar (WASD), mirar (mouse), saltar, correr, seleccionar habilidad, interactuar | F1-01, F1-02 |
| Habilidades | Empuje cinético y alteración de gravedad, por apuntado, sobre objetos permitidos, con alcance, duración y enfriamiento | F1-03 a F1-06 |
| Física | Gravedad por `Rigidbody`/zona (sin tocar `Physics.gravity` global), capas y masas controladas, recuperación de objetos perdidos | F1-04, F1-05 |
| Enemigo | Un Centinela: patrulla, detecta, persigue; se neutraliza con colisión/caída, sin daño directo | F2-01, F2-02 |
| Escenario | Un laboratorio de primitivas: 2 plataformas, 3–5 objetos manipulables, área de caída controlada, rutas alternativas | F0-05, F2-06 |
| Misión | Activar 2 estabilizadores y llegar a la salida; victoria, fallo y reinicio desde checkpoint | F2-04, F2-05 |
| Diseño de encuentro | Al menos un encuentro con 2 soluciones, válido en solo y coop | F2-03 |
| Modos | 1 jugador offline y cooperativo online de 2 con Photon Fusion 2 (Host Mode candidato) | F3-01 a F3-07 |
| Interfaz | Menú Solo / Crear sesión / Unirse / Salir; HUD con retícula, habilidad, recarga, objetivo y compañero | F4-01, F4-02 |
| Entrega | Build de Windows que arranca sin el Editor | F4-04 |

**Regla solo/coop:** todo obstáculo obligatorio es completable por una persona de forma secuencial; en coop, las acciones simultáneas facilitan pero no son requisito.

**Cierre del MVP:** los 10 criterios de aceptación de `MVP.md` demostrados con fecha, prueba real, evidencia y commit, incluyendo la misión repetida con 2 clientes online.

## 3. Exclusiones confirmadas
| Excluido del MVP | Dónde queda | Fuente |
|---|---|---|
| Fricción y corrientes de viento | F5-01, F5-02 | MVP §9, D-003 |
| 5 niveles de campaña, Guardián, Anulador, jefe NEXUS | F5-03 a F5-08 | D-003 |
| Menú «Continuar» y «Configuración», guardado de progreso | Campaña (GDD 10.1, 12) | Subconjunto MVP §7 |
| Ajuste moderado de parámetros según número de jugadores (GDD 5.3) | Opcional, sin compromiso: el GDD lo permite, no lo exige | GDD 5.3 («se podrán ajustar») |
| 3–4 jugadores, tres dificultades, armas/mapas extra, clases, tienda, procedural | No comprometido | D-004, prompt maestro |
| Mundo abierto, PvP, destrucción física universal o construcción libre, gran sistema RPG, muchas clases o personalización extensa, numerosas armas y habilidades secundarias | Fuera del alcance inicial; solo se valorarían tras estabilizar la jugabilidad principal | GDD 13.2 |

## 4. Coherencia entre documentos
| Verificación | Resultado |
|---|---|
| Total de tareas (F0 6 + F1 7 + F2 7 + F3 7 + F4 7 + F5 9) | 43 ✔, coincide con el resumen del checklist |
| IDs y estados de `CHECKLIST_MVP.md` frente a `CHECKLIST_MVP.docx` | Coincidían al iniciar F0-01 ✔. Durante la tarea, F0-01 estuvo `En curso` solo en Markdown; ambos se sincronizan al cierre |
| Criterios de aceptación de `MVP.md` frente a la especificación Word | Mismos 10 criterios ✔ |
| Plan del GDD (fase 1 = «una habilidad») frente al MVP (2 habilidades) | El MVP amplía la fase 1; no contradice el compromiso (D-002) ✔ |
| Exclusiones del MVP frente a GDD 13 | Coherentes ✔ |

## 5. Ambigüedades detectadas (no cambian el alcance)
Registradas como propuestas pendientes en `DECISIONES.md`; requieren aprobación antes de la tarea indicada.

| ID | Ambigüedad | Evidencia | Bloquea | Propuesta |
|---|---|---|---|---|
| P-001 | **No está definida la condición de fallo.** El GDD dice que el Centinela «persigue o ataca», el MVP pide «fallo y reintento», pero no existe vida del jugador ni qué pasa si el Centinela lo alcanza. | GDD 6, 10.2 («estado del jugador»); MVP §Mecánicas; F2-05 | F2-01, F2-05 **Fallo** = el jugador queda **derribado** (lo alcanza el Centinela o cae al vacío); sin barra de vida. **Reintento** = ese jugador reaparece en el último checkpoint alcanzado. **Estado conservado:** estabilizadores ya activados. **Estado restaurado:** objetos de misión fuera de zona vuelven a su posición inicial y el Centinela vuelve a su patrulla si estaba persiguiendo al derribado. En coop cada jugador reaparece por separado y el host aplica la restauración, de modo que ambos clientes ven el mismo estado; no hay reinicio global de la misión. |
| P-002 | **No está claro si el Centinela es un objetivo válido de las habilidades.** El GDD permite empujar «objetos o enemigos» y desestabilizarlos con gravedad; el MVP habla solo de «objetos físicos permitidos». | GDD 4.4; MVP §Mecánicas; F1-03, F2-02 | F1-03, F2-02 | El Centinela **sí** es objetivo válido del empuje y la gravedad (solución directa), además de recibir objetos lanzados (solución indirecta). Esto da las 2 soluciones de F2-03 de forma natural. |
| P-003 | **Correr** figura en GDD 4.2 y `MVP.md`, pero F1-01 solo dice «caminar, mirar, saltar». | GDD 4.2; MVP §Mecánicas; F1-01 | F1-01 | Incluir correr en F1-01 (corrección de redacción, no de alcance). |
| P-004 | **Desconexión en coop sin regla.** `MVP.md` pide probar la desconexión de un cliente, pero no define el resultado. | MVP §Pruebas prácticas; F3-03, F3-07 | F3-02 | Si se va el cliente, el host continúa solo; si se va el host, el cliente vuelve al menú con aviso. Confirmar en F3-02 según Host Mode. |
| P-005 | **Contexto académico: la materia es Realidad Virtual, pero el GDD define un FPS de PC con teclado y mouse, no VR.** | GDD portada («Materia: Realidad Virtual»), 1.2, 4.2 | Ninguna tarea (riesgo de proyecto) | Confirmar con el docente que un FPS no VR es válido. Si exigiera VR, el cambio afectaría controles, interfaz y red, y debe decidirse **antes** de F1-01. |

## 6. Conclusión
El alcance del MVP queda confirmado tal como lo definen GDD v1.0, D-002, D-003 y D-004. No se propone ningún cambio de alcance. Las 5 ambigüedades quedan como propuestas pendientes de aprobación; ninguna bloquea F0-02 ni F0-06.
