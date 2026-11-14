# F4-05 — Auditoría de consola, FPS y asignaciones (acta)

**2026-11-12 · Claude (Editor y ejecutable) · estado: Completado el 2026-11-14** frente a su criterio del checklist («cero errores bloqueantes documentados»): revalidado con el .zip de respaldo en `ACTA_F4-06.md` (0 errores; FPS válidos con foco en individual 927,1, host 2P 788,6 y cliente 2P 710,9). Por **D-040** (aprobada por el usuario el 2026-11-14) las ventanas b/c de carga sintética del plan pasan a la regresión de la campaña (no hay arnés en el ejecutable; sin umbral de FPS aprobado); lo que sigue se conserva como antecedente (las tres auditorías hechas en este equipo; faltan las ventanas b/c de carga sintética, el cliente medido con foco propio y la prueba en otro equipo). Plan de referencia: `PLAN_F4-05_AUDITORIA.md` (Codex).

**Equipo y condiciones:** Intel Core i7-14700HX · NVIDIA GeForce RTX 5060 Laptop GPU · enchufado · Windows 11 · Unity 6000.5.6f1 · Fusion 2.1.4 · ejecutable **final** (no de desarrollo) `Builds/MVP/Fracture.exe`, ventana 1280×720, vSync 0, sin límite de FPS. Unity Editor abierto e inactivo durante la medición (consume algo de memoria; no se cerró para no perder la sesión de trabajo).

## 1. Asignaciones (referencias por escena del build)
Revisión reproducible por código (`execute_code` en el Editor) de todos los objetos **activos e inactivos** y de los campos de referencia de los componentes `Fracture.*`.

| Escena | Objetos | Scripts faltantes | Referencias rotas | Campos vacíos (clasificados) |
|---|---|---|---|---|
| `Menu_Principal` | 2 | 0 | 0 | 0 (la interfaz se crea al arrancar) |
| `Mision_Laboratorio` | 111 | 0 | 0 | 2, intencionales: `Checkpoint_Inicio._volume` (el inicio no se «alcanza») y `Centinela/ManipulableBody._data` (usa capacidades por defecto; no se recupera como una caja) |
| `Sala_Prueba_Red` | 70 | 0 | 0 | 1, intencional: `Checkpoint_Inicio._volume` |
| `Sandbox_Laboratorio` | 70 | 0 | 0 | 13, intencionales: escena de pruebas de F1 sin misión, vida ni HUD completo (el conductor acepta esos campos vacíos); el menú no la abre |

## 2. Consola
- Editor, compilación: 0 errores. EditMode **883/883**.
- Editor, recorrido menú → Individual → misión: **0 errores, 0 avisos**.
- Ejecutables (final y de desarrollo), arranque, misión individual y cooperativo: sin excepciones ni errores en sus registros (`fps/fps_individual.log`, `fps/fps_host.log`; F4-04).
- Avisos conocidos y clasificados (solo en el Editor, no bloqueantes): `ScriptableSingleton already exists` (ventanas del Hub de Fusion), `A ConnectionHandler should not be put into a scene` y `NetworkRunner started with no scene` (informativos de Fusion; la sala no usa escenas de red).

## 3. FPS (ejecutable final, ventanas de 60 s tras calentamiento)
Sonda `FpsProbe` (solo activa con `-fracture-fps`): registra `Time.unscaledDeltaTime` de cada frame (no el callback de render de F1/F2; diferencia de método documentada) y escribe CSV y resumen.

| Modo/rol | Ventana | N / s | FPS medios | Peor ms / FPS mín. | p99 ms | >20 ms / pérdidas de foco | Evidencia |
|---|---|---|---|---|---|---|---|
| Individual (`Mision_Laboratorio`, Centinela patrullando) | a | 44 018 / 60,0 | **733,6** | 12,13 / 82,5 | 7,67 | 0 / 0 | `fps/fps_individual_a.csv` |
| Host con 2 jugadores (`Sala_Prueba_Red`, cliente caminando) | a | 39 656 / 60,0 | **660,9** | 11,95 / 83,7 | 2,59 | 0 / 0 | `fps/fps_host_a.csv` |

Sin umbral de FPS aprobado: cifras informativas (no se declara «aprobado por superar 60 FPS»). Ningún frame superó 20 ms en ninguna ventana.

## Pendiente / no verificado
Ventanas b (empuje/gravedad cada 1,5 s) y c (expulsión de caja y derribo cada 2,5 s) en el ejecutable (la carga sintética del arnés de F2 vive en el Editor; falta portarla); el **cliente** medido con foco propio (en un mismo PC solo una ventana puede tener foco: requiere el segundo equipo); otro equipo y GPU; sesión larga; los hallazgos del relevo A1/A4 en partida humana.
