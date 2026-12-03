# D-055-N2 — Entrega de nave industrial de bobinas

Estado: **En revisión — No verificado en Unity**. Rama `codex/D055-n2-visual`, base comprobada `f230509b1d1c8a21e3f464abf2bf47140aa90199`. Todo se ha escrito en `.worktrees/codex-blender`; no se ha abierto Unity ni instalado nada.

## Resultado y diferencia respecto al piloto

El kit sustituye el protagonismo de las cuatro piezas pequeñas D-054 por una envolvente de acero oscuro, pilastras delgadas, cerchas, cubierta y dos grúas puente. Tres familias protagonistas: torres murales de dos grandes devanados circulares, puentes de grúa y bobinas suspendidas. Las torres son relieves de 14 cm, de 3,4 × 5,8 m: no son cilindros de pie invadiendo el paso. Las bobinas suspendidas tienen apoyos hasta la cubierta, están enteramente por encima de 4,5 m y permiten reconocer N2 sobre las coberturas de Z2.

Se conserva la receta del exportador del piloto, pero se corrige explícitamente el origen a cero. El generador usa mallas propias con sólo las ranuras de material utilizadas. No modifica `n2_utileria.py`, `vista_previa.py` ni los cuatro FBX antiguos. El lote nuevo propone sustituir las 28 instancias del piloto; el colocador sólo borra su propio grupo `Blender_N2`. Si las antiguas están en otro grupo, Claude debe retirarlas manualmente. Las pasarelas y bobinas horizontales anteriores al piloto se conservan como contexto.

El suelo industrial es una **propuesta de material sobre el suelo existente**, no una malla nueva: gris laminado mate, metalicidad 0,55, suavidad 0,22. Los tabiques siguen siendo los de juego; no se añade ninguna puerta aparente sobre ellos. No se han cambiado colisiones, rutas ni reglas.

## Archivos nuevos

- `tools/blender/n2_nave.py`: genera ocho FBX, JSON, maqueta, `.blend`, cinco cámaras y renders. Comentarios en español.
- `tools/blender/n2_validar.py`: reimporta los FBX y comprueba escala, origen, dimensiones, triángulos, normales y volúmenes excluidos.
- `Assets/06_Models/Blender/N2/N2_D055_{Chapa,Pilastra,TorreBobina,Cercha,GruaPuente,Caseton,Luminaria,BobinaSuspendida}.fbx`.
- `Assets/06_Models/Blender/N2/colocacion_N2.json`: 123 entradas, mapa `materiales`, propuestas `envolvente` y `luces`.
- `Assets/Editor/D055/ColocadorBlender.cs`: ventana de menú y método público con argumento de ruta.
- Este informe, `docs/LevelDesign/D-055_N2_ENTREGA_CODEX.md`.
- Evidencias: `QA_Salida/Codex/D-055/geometria_N2.json`, `validacion_fbx_N2.json`, `blender_generacion.log`, `blender_validacion.log`, `compilacion_colocador.log` y los cinco PNG de abajo.
- Fuente local reproducible: `tools/blender/_blend/D055_N2_nave.blend`, ignorada por Git. La DLL de compilación está en `_blend/validacion_colocador/`, también ignorada y fuera de Assets.

No se han modificado `.unity`, `.prefab`, `.asset`, `.meta`, `ProjectSettings`, `Packages`, CHECKLIST ni PROGRESO.

## Presupuesto medido del manifiesto nuevo

| FBX (prefijo `N2_D055_`) | Triángulos por pieza | Instancias | Triángulos colocados |
|---|---:|---:|---:|
| Chapa | 228 | 22 | 5 016 |
| Pilastra | 180 | 26 | 4 680 |
| TorreBobina | 8 232 | 6 | 49 392 |
| Cercha | 624 | 4 | 2 496 |
| GruaPuente | 616 | 2 | 1 232 |
| Caseton | 60 | 54 | 3 240 |
| Luminaria | 60 | 6 | 360 |
| BobinaSuspendida | 2 156 | 3 | 6 468 |
| **Total** | **12 156 únicos** | **123** | **72 884 / 150 000** |

Es el coste con todas las repeticiones, sin contar proxies de la maqueta. No es una auditoría de la escena Unity actual. Cada repetición referencia el mismo FBX; no hay duplicados de exportación por instancia.

## Renders observados e iteraciones

Todos en `QA_Salida/Codex/D-055/renders/`, 1440 × 900, Cycles 32 muestras y denoising:

| PNG | Cámara Unity | Dirección |
|---|---|---|
| `01_entrada_Z2.png` | (0, 1.7, 19) | +Z exacta |
| `02_centro_Z2.png` | (-3, 1.7, 28) | +Z exacta |
| `03_entrada_Z3.png` | (0, 1.7, 39) | +Z exacta |
| `04_general_alta.png` | (27, 34, 9) | Hacia (0, 0, 37), corte arquitectónico |
| `05_paso_Z2.png` | (5.8, 1.7, 32.5) | Hacia (10, 2.9, 35), detalle suplementario |

La vista alta oculta exclusivamente cubierta y pared/revestimiento este; las vistas de ojos mantienen todo. Conversión geométrica: Unity `(x,y,z)` → Blender `(x,-z,y)`, giro Y Unity → giro Z Blender. FBX con `axis_forward=-Z`, `axis_up=Y`, metros. Como esta conversión conserva la lateralidad Blender y Unity presenta X derecha al mirar +Z, el compositor refleja horizontalmente los PNG; no se refleja geometría exportada ni se desplazan cámaras. La orientación final del FBX en Unity sigue pendiente de verificación de Claude.

Se miraron las cinco capturas D-054 y varias tandas de renders propios. La primera torre de paquetes rectos se leía como rejilla: se cambió por dos devanados circulares. Se redujo la intensidad/saturación del baño cálido y se añadieron bobinas altas tras comprobar que las coberturas dominaban las dos cámaras Z2. Se revisaron las normales de cada componente cerrado y se eliminaron ranuras de material vacías. Los PNG finales mantienen las obstrucciones existentes, sin esconder tabiques para mejorar artificialmente el encuadre.

## Evidencia comprobada

1. Blender **4.5.10 LTS** ejecutó generación y render sin interfaz; salida correcta. Se usó `--python-exit-code 1` en la generación y validación finales.
2. Reimportación de los ocho FBX: **PASA**. Igual número de triángulos que la malla fuente, origen cero, error de límites menor de 0,1 mm, todas las primitivas cerradas con volumen firmado positivo (normales exteriores).
3. Los vértices transformados de las 123 instancias quedan en z ≥ 18,5 y z ≤ 56; toda decoración baja está dentro de la banda mural de 15 cm. Comprobación adicional de AABB contra los dos haces, imán, salida, receptor y rampa: sin intersección.
4. `ColocadorBlender.cs` compiló externamente con Roslyn SDK **10.0.401**, `UNITY_EDITOR`, referencias netstandard 2.1 y bibliotecas locales de Unity **6000.5.6f1**: **salida 0, sin errores ni advertencias**. Evidencia y SHA256 de la fuente en `compilacion_colocador.log`. Esto no ejecuta el colocador ni sustituye compilación/importación observadas en Unity.
5. Se revisó el contenido completo de los nuevos scripts, el esquema del JSON y los cambios posteriores. No se ejecutaron Editor, EditMode, humo, recorridos 1P/2P ni mediciones FPS: corresponden a Claude/QA.

Guía auxiliar usada: `unity:using-unity` → `craft-game-floors`, referencias `art-direction.md`, `scene-lighting.md`, `visual-scorecard.md`. Se aplica la paleta del proyecto y la limitación expresa de no operar Unity; se omiten sus verificaciones de Editor y recetas que cambian decisiones del proyecto. Autoevaluación acotada de maqueta: paleta 3/5 (cobre requiere contraste URP), uniformidad ambiental 3/5, profundidad de luz 3/5, siluetas industriales 3/5. HUD, personajes y feedback: fuera de la maqueta, sin puntuación.

## Aplicación por Claude

1. Importar los nuevos FBX y el `.cs`, versionando sus `.meta` generados por Unity. Abrir la escena N2 (el colocador requiere nombre que contenga `N2`), fuera de Play/Prefab Mode.
2. Menú **FRACTURE/D-055/Aplicar manifiesto**, argumento `Assets/06_Models/Blender/N2/colocacion_N2.json`. Alternativa desde otra herramienta de Editor: `Fracture.Editor.D055.ColocadorBlender.AplicarManifiesto(rutaJson)`.
3. El script valida primero entradas, ficheros, mallas y presupuesto; crea/actualiza URP/Lit bajo `Assets/06_Models/Blender/Materiales/`, remapea nombres `MB_*` en cada importador y verifica las ranuras efectivas. La geometría se instancia bajo `Decoracion_F5-10/Blender_N2`, capa Default, BatchingStatic, sin colliders ni Rigidbody. Rechaza pivote z < 18,5 y también límites de malla fuera de Z2/Z3. La raíz visual debe tener escala global uno; no modifica su transform.
4. El grupo anterior sólo se sustituye tras crear el nuevo. La operación de escena admite Deshacer y revierte si falla durante la colocación; los materiales/remapeos de assets permanecen. No guarda la escena automáticamente. Escribe `QA_Salida/Codex/D-055/aplicacion_N2.txt` con piezas y triángulos.
5. **Envolvente y luces no se aplican por código.** Revisar las rutas propuestas del JSON, clonar materiales y asignar sólo a renderers íntegramente fuera de Z1. Si suelo o pared es una única malla que también cubre Z1, omitirla en este encargo: no recolorear un material compartido. El revestimiento FBX ya cubre los laterales Z2/Z3. No tocar señales, imán, rejillas o foso.
6. Propuesta de luz: seis cenitales 3500 K en x ±8, z 24/34/48, y 5,6; punto URP intensidad inicial 3, alcance 10 m, sin sombras. Reutilizar como máximo una direccional; no sumar otra. Niebla lineal opcional `#414247`, inicio 32 m, fin 115 m. Son valores iniciales de URP, no una conversión de los W de Blender. No aplicar cambios globales de direccional, ambiente, niebla o Volume si perjudican Z1/D-053.
7. Revisar 1 m/1 unidad, orientación, escala y asignación URP; después EditMode, humo, recorrido observado 1P/2P y FPS b/c. Guardar la escena sólo tras revisar composición y legibilidad.

## Riesgos y pendientes concretos

- Desde (0,1.7,19), `Muro_Cobertura` ocupa buena parte del encuadre; desde (-3,1.7,28), `Pantalla_Puesto` casi toda la mitad inferior. Las bobinas suspendidas aportan identidad en la franja superior, pero no es posible mostrar toda la nave desde esos puntos sin alterar la geometría de juego. No se ha alterado.
- El cobre `#9A5A2E` es mate y no emisivo, pero sus reflejos bajo luz cálida se aproximan al naranja. Validar separación tonal frente a objetivos reales, con exposición/bloom URP; reducir intensidad/temperatura de posprocesado si hace falta, manteniendo la señal de juego.
- Las torres son relieves por la regla de paso: no tendrán la silueta lateral de un cilindro de pie. Los volúmenes completos están en la franja alta.
- La maqueta usa dimensiones facilitadas. Espesor de tabiques, altura de Cobertura_Z3, pendiente de rampa y zigzag exacto del foso son aproximaciones donde faltan datos; no hay enemigos, rejillas reales ni HUD. La geometría nueva no invade la cota de juego, pero las líneas de visión definitivas necesitan Unity.
- Suelo, recoloración de tabiques, retirada de acentos decorativos naranjas antiguos y luz siguen siendo aplicaciones manuales de Claude. Los renders son propuesta de composición, con AgX/Cycles y sin niebla; no una promesa de equivalencia con URP/ACES.
- El esquema de materiales del colocador declara los siete `MB_N2_*` como campos para cumplir JsonUtility sin dependencias; para otros niveles hay que ampliar el catálogo y las guardas de nivel.

## Git y tokens

Se intentó `git add` de los archivos nuevos: **falló** porque el sandbox no puede crear `D:/RV/Fracture/.git/worktrees/codex-blender/index.lock` (`Permission denied`). No se hizo commit. La primera inspección de estado también encontró bloqueo en el almacenamiento compartido LFS; no se desactivaron filtros al añadir binarios. Claude deberá añadir los archivos desde su sesión con permisos, usando LFS para FBX y `git add -f` para estas evidencias concretas de QA (carpeta ignorada), sin incluir otros archivos previos de QA. `_blend/` se mantiene ignorado.

Tokens: esta sesión no expone un contador verificable de consumo ni saldo. No se declara una cifra estimada como medida; el consumo debe tomarse del lanzador/cliente. Se ha limitado la lectura de contexto a AGENTS, los cuatro archivos del encargo, capturas, guías de skill obligatorias y los nuevos archivos/evidencias.

## Reproducción

Desde este worktree, en PowerShell:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b --factory-startup --python-exit-code 1 -P tools/blender/n2_nave.py
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b --factory-startup --python-exit-code 1 -P tools/blender/n2_validar.py
```

Para exportar/guardar maqueta sin renderizar: añadir `-- --solo-exportar` a la primera invocación. No requiere MCP, red ni paquetes externos.
