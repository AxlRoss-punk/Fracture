# D-056-N2 — Entrega, iteración 2

Estado: **En revisión — No verificado en Unity**. Base `19666b7`, rama `codex/D055-n2-visual`, worktree `.worktrees/codex-blender`. Este informe sustituye el resumen de iteración 1; su historial permanece en Git.

## Resultado y límites

**114.610 triángulos colocados, 73.084 únicos, 69 instancias de 25 FBX propios**. Dentro del objetivo 60.000–120.000 y del máximo 150.000. El coste corresponde sólo al kit, no a toda la escena Unity.

- **Z2:** magnetita gris parda, placas rugosas pequeñas, hierro mate y óxido apagado. Seis racimos de estalactitas y tres crestas centrales suspendidas rompen la silueta alta.
- **Z3:** facetas grandes azul gris oscuro, bóveda convergente y seis racimos de hojas minerales orientados hacia el portal. Sin azul eléctrico, cian ni mineral emisivo.
- **Perímetro:** ocho contrafuertes, cuatro formaciones de esquina y seis grupos de bloques caídos. Sólo en las franjas de z listadas en el manifiesto, dentro de x ±11,4..12. Se conservan las trece exclusiones; no se declara libre el resto de la sala. Las formaciones sobresalen menos de 0,6 m. Los bloques se entierran 0,10 m y terminan a 0,38 m sobre el suelo.
- **Tabiques:** seis pieles independientes, con ambas caras y canto superior. Los cantos laterales también se revisten cuando no tocan una exclusión. Relieve superficial hasta 72 mm y distancia máxima al contorno original menor de 80 mm, también en diagonal. Las placas tienen relieve convexo y colores asociados al volumen, sin bandas regulares.
- **Fractura z38:** cara parda hacia Z2, cara fría hacia Z3 y costura alta oscura. El extremo de G_Tabique junto al imán, x ±1,5..2,1, queda sin piel. El canto este de Pantalla_Puesto queda sin piel porque toca la rampa M5.

Sin cambios en colliders, rutas, geometría física ni archivos de Unity. No se reviste Z1Z2_A/C y todos los vértices tienen z ≥18,5. Las seis pieles siguen el contorno de cobertura existente; su forma rectangular no se ha desplazado ni ocultado en los renders.

## Materiales y luz que debe aplicar Claude

El JSON contiene once MB_*, con color, metalicidad, suavidad y rugosidad explícitas. Rugosidad = 1 − suavidad. Principales tonos:

| Ambiente | Material (prefijo MB_N2_) | Color | Rugosidad |
|---|---|---|---:|
| Z2 | RocaOscura | #242323 | 0,96 |
| Z2 | Magnetita | #3C3530 | 0,91 |
| Z2 | Cresta | #665547 | 0,84 |
| Z2 | HierroMate | #785641 | 0,93 |
| Z3 | FacetaSombra | #242B36 | 0,88 |
| Z3 | Faceta | #3B4654 | 0,72 |
| Z3 | FacetaClara | #5F6978 | 0,62 |

Cuatro luces puntuales por zona, rango inicial 14 m, sombras activas; sin direccional nueva. Coordenadas Unity:

| Zona | Color | Intensidad URP inicial | Potencia por punto en Cycles | Posiciones |
|---|---|---:|---:|---|
| Z2 | #E5D5C1 | 2,8 | 1.400 W | (3;4,2;19,6), (−2,5;4,9;28), (−8;5,6;32,8), (7;5,8;35,2) |
| Z3 | #DBDEE5 | 3,0 | 1.600 W | (−8;5,8;41,5), (8;6,1;44), (−6;6,2;51,5), (6;5,8;53) |

Los renders usan exactamente estas posiciones, colores y potencias. W Cycles e intensidad URP no son equivalentes; Claude debe calibrar exposición e intensidad en la escena real. Mundo Cycles neutro tenue, fuerza 0,35; AgX Medium High Contrast, exposición +0,7. El relleno frontal de Z2 permite leer las pieles sin añadir más puntos.

Niebla propuesta: Z2 Linear #403832, inicio 25 m, fin 115 m; Z3 Linear #343D4C, inicio 29 m, fin 125 m. La maqueta aproxima la veladura con volumen local de densidad 0,002/m por cámara mineral, no exportado. La niebla Linear de RenderSettings exige resolver el cambio por posición de cámara preservando Z1, u omitirla; no basta con dos volúmenes de postprocesado. Referencias consultadas: [RenderSettings.fogColor](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/rendersettings/fogcolor), [Volumes URP](https://docs.unity.com/en-us/engine/6000.5/manual/post-processing-and-full-screen-effects/urp/volumes-landing-page/volumes) y [Bloom URP](https://docs.unity.com/en-us/engine/6000.5/manual/post-processing-and-full-screen-effects/urp/effect-list/bloom).

## Renders y evidencia

`QA_Salida/Codex/D-056/renders/`, Cycles 32 muestras, denoising, 1440×900. Se conservan las cinco cámaras y se añade 06:

| PNG | Posición Unity | Destino Unity | Lente |
|---|---|---|---:|
| 01_entrada_Z2 | (0;1,7;19) | (0;1,7;39) | 20 mm |
| 02_centro_Z2 | (−3;1,7;28) | (−3;1,7;48) | 20 mm |
| 03_entrada_Z3 | (0;1,7;39) | (0;1,7;56) | 20 mm |
| 04_general_alta | (27;34;9) | (0;0;37) | 38 mm |
| 05_paso_Z2 | (5,8;1,7;32,5) | (10;2,9;35) | 22 mm |
| 06_camara_Z3 | (−3;1,7;44) | (−3;1,7;64), mirando +Z | 20 mm |

Más `03b_portal_abierto_diagnostico.png`, ocultando sólo el proxy de compuerta. Los seis oficiales conservan sus oclusores de juego. 04 es el mismo corte de maqueta: oculta techo, colgantes, envolvente este y niebla para mostrar el recorrido; no es una vista de juego. Se mantiene la reflexión horizontal del PNG heredada de D-055, nunca del FBX.

Se iteraron siluetas, material de las pieles y luces. Se corrigieron bandas repetidas, parches demasiado contrastados y frentes excesivamente oscuros; el relieve sigue la misma partición mineral que su color. Las vistas a altura de ojos presentan colgantes, crestas y superficies facetadas en la zona alta. 01/02 siguen limitadas por las coberturas existentes; no demuestran una vista despejada de toda la caverna.

Validación Blender 4.5.10 LTS: reimportación de los 25 FBX, triángulos, escala/origen, mallas cerradas y normales exteriores; portal de dos triángulos con UV0 y orientación conservadas. Cada triángulo transformado se contrasta con las trece exclusiones y las bandas autorizadas. Se comprueban seis pieles, tres tonos/rugosidades por ambiente, cuatro puntos por zona y presupuesto. **17 casos negativos rechazados**, incluidos invasión de Z1, rampa, imán, haz, cobertura, exceso mural, altura y esquina de piel >80 mm.

Evidencias: `geometria_N2.json`, `validacion_fbx_N2.json` (SHA256 de manifiesto y FBX), `blender_generacion.log`, `blender_validacion.log`, `blender_renders_final.log` y los siete PNG. El log de compilación del colocador de iteración 1 es histórico: no certifica esta iteración. No se han ejecutado Unity, importación Unity, Play/EditMode, recorrido 1P/2P ni FPS.

## Archivos e integración

Modificados: `tools/blender/n2_caverna.py`, `tools/blender/n2_validar.py`, `Assets/06_Models/Blender/N2/colocacion_N2.json`, los diez FBX D-056 originales y este informe. Añadidos quince FBX D-056: Colgantes{Magnetita,Facetas}, Contrafuerte{Magnetita,Facetas}, Bloques{Magnetita,Facetas}, Esquina{Magnetita,Facetas}, CrestaMagnetita y Piel_{Muro_Cobertura,Pantalla_Z2,Pantalla_Puesto,G_Tabique_Oeste,G_Tabique_Este,Cobertura_Z3}. Se reutiliza la fábrica D-055 por importación, sin editar ni releer sus fuentes.

**El colocador de iteración 1 no admite este lote.** Claude debe ampliar su catálogo de FBX/grupos y sus guardas según `n2_validar.py`, o colocar manualmente las 69 entradas del JSON. El encargo sólo autoriza los scripts Blender y manifiestos, así que `ColocadorBlender.cs` permanece intacto. Grupos nuevos: colgantes, formaciones_murales, bloques_suelo, piel_tabique. Conservar las guardas de techo/muro/portal anteriores para las piezas antiguas, sin ampliar indiscriminadamente la banda de todos los objetos.

Claude aplica: importar FBX y versionar sus .meta; reemplazar sólo la decoración Blender_N2; remapear los once materiales; desactivar Generate Colliders y asegurar ausencia de Collider/Rigidbody en las instancias; aplicar luz, suelo y niebla según el JSON. Mantener tabiques originales, señales, columnas de luz, imán, bandeja, rampa y compuerta. Comprobar rótulos reales: la maqueta no contiene todos sus renderers y la señal roja de compuerta sigue siendo aproximada. Si un rótulo queda dentro de los 80 mm de piel, recortar únicamente esa piel antes de integrar. Validar recorrido/visibilidad 1P y 2P y rendimiento en Unity.

Sin commit ni push. Git LFS no puede escribir en el almacén compartido `.git/lfs` bajo los permisos de esta sesión; los FBX quedan disponibles en el worktree. Claude debe incorporarlos mediante LFS desde su sesión. QA_Salida está ignorado: versionar explícitamente sólo las evidencias finales si corresponde. Fuente local reproducible ignorada: `tools/blender/_blend/D056_N2_caverna.blend`.

Skill usada: unity:using-unity → craft-game-floors; referencias art-direction, scene-lighting y visual-scorecard. La dirección del encargo sustituye las recetas genéricas; se omiten las operaciones de Editor. Evaluación acotada de maqueta: palette discipline: 3/5 — pardo frente a azul gris, señales reservadas; style uniformity: 3/5 — paredes y pieles minerales, contexto industrial de juego aún visible; lighting depth: 3/5 — sombras y relleno por zona. Personajes, HUD y feedback fuera del encargo, sin puntuación.

## Reproducción

```powershell
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b --factory-startup --python-exit-code 1 -P tools/blender/n2_caverna.py
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b --factory-startup --python-exit-code 1 -P tools/blender/n2_validar.py
```

`-- --solo-exportar` omite renders; `-- --vistas '01,03,06'` selecciona cámaras. Una tanda parcial no sustituye la entrega completa.
