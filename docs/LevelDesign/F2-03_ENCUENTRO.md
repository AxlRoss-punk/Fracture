# F2-03 — Encuentro del Centinela (escena `Mision_Laboratorio`)

**Criterio del checklist:** al menos dos soluciones diferentes, probadas sin guion rígido.
**Diseño:** Claude (D-021), con opinión independiente de Codex (D-015). Las dos posturas coinciden en lo esencial; las diferencias se anotan abajo. Texto literal de ambas en `F2-03_POSTURAS.md`.
**Escena:** `Assets/00_Scenes/Mision_Laboratorio.unity`, copia del laboratorio con NavMesh propio. `Sandbox_Laboratorio` queda como banco de pruebas y regresiones (propuesta de ambos).

## Principios
- «Disparas al mundo, no al enemigo»: el Centinela solo se neutraliza por **caída** o **impacto** ambiental (F2-02); nada de daño directo.
- **Sin guion:** no hay disparadores, secuencias ni objetos obligatorios. Las soluciones salen de la física, la patrulla y la colocación de objetos.
- **Neutralizar no es obligatorio:** el muro bajo y las cajas permiten pasar sin ser visto. El objetivo (F2-04) no depende de neutralizarlo.
- El jugador empieza fuera de la vista del Centinela (todos los puntos de patrulla a más de 12 m del inicio).

## Disposición
| Elemento | Posición | Función |
|---|---|---|
| Inicio del jugador (A / B) | (3; −14) / (5; −14) | Sureste, fuera de la vista |
| Patrulla P0 | (−7,5; −4,6) | Bajo el borde noreste de `Plataforma_Oeste` (2 m, con rampa) |
| Patrulla P1 | (0; 2) | Borde sur del foso; el Centinela espera 1 s mirando hacia allí |
| Patrulla P2 | (7,5; 0) | Este; cierra el circuito |
| `Muro_Cobertura` | (0; −3) | Cobertura entre el inicio y el circuito |
| Caja_01 (10 kg) | sobre `Plataforma_Oeste` (−7,3; 2,5; −6,3) | Lanzar o dejar caer sobre P0 |
| Caja_02 / Caja_03 (10 kg) | (−4,6; −5,0) / (4,5; −1,7), a ~1,7–1,8 m del recorrido real de la patrulla (`74c955d`; Caja_03 se acercó de 2,4 a 1,7 m tras las variaciones, porque a 2,4 m la caja frenaba antes de tocarlo; la primera colocación junto al muro, (−2,2; −5,2) / (2,4; −5,6), quedaba a 3,1–4,5 m y se descartó por distancia y rozamiento) | Lanzar desde el suelo |
| Caja_04 (25 kg) | (6,5; −2) | Junto a P2; obstáculo y proyectil pesado (requiere más precisión) |
| Caja_Grande (60 kg) | (10; 6) | Cobertura al este del foso |
| Foso | centro-norte | Zona de neutralización por caída |
| Objetivo / estabilizadores | norte (F2-04) | El jugador debe cruzar la franja de patrulla |

## Comportamiento del Centinela relevante
- **No esquiva objetos en movimiento:** la evasión de obstáculos del `NavMeshAgent` está desactivada en el prefab. Venía activada por defecto y es la causa probable (no medida) de que las cajas lanzadas lo rozaran sin tocarlo; sin ella la separación bajó de 0,23 a 0,11 m en condiciones parecidas, no idénticas (el disparo ocurrió con el Centinela en x = 4,84 y x = 5,12). Las cajas quietas las sigue rodeando porque recortan el NavMesh; una caja recién detenida tarda 0,5 s en recortarlo (ver la regresión en `docs/QA/F2/F2-03_EVIDENCIAS.md`).

## Soluciones
1. **Foso (caída):** cuando el Centinela espera en P1, gravedad y después empuje hacia el norte. Flota, deriva y cae al foso.
2. **Impacto desde el suelo:** empujar Caja_02 o Caja_03 contra el Centinela cuando pasa cerca del muro. Requiere D-023: antes, empujar una caja apoyada casi no la movía. Alternativa sin depender de D-023: hacer flotar la caja y empujarla (ya verificado en F2-02).
3. **Impacto desde la plataforma:** subir por la rampa y empujar Caja_01 sobre el Centinela cuando pasa o espera en P0.
4. **Sin neutralizar:** avanzar con el muro y las cajas como cobertura.

Las soluciones 1 y 2 son las que Codex propuso por su cuenta (caída e impacto alrededor del borde sur del foso, con el muro como cobertura). La 3 la añade Claude. Codex sugirió dejar `Plataforma_Este` como espacio opcional mientras no tenga acceso probado: sigue sin acceso.

## Verificación
- Claude: cada solución reproducida en Play desde el estado inicial de la escena, con el evento de neutralización y su causa (Fall/Impact) registrados, y con variaciones de posición o momento (no un único guion).
- Usuario: prueba manual de al menos dos soluciones distintas.
- Pendiente de F2-07: confirmar el balance (B-2 y velocidades del Centinela) con la misión completa.
