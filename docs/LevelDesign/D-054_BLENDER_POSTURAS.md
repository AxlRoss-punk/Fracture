# D-054 — Blender para el pase visual (modifica D-049 p. «Blender se descarta»): posturas

**Petición del usuario (2026-12-03):** «vamos a instalar blender y trabajar el aspecto visual con él».

Contexto:
- D-049 descartó Blender porque no estaba instalado, no había tiempo antes del 1-dic y el docente **no permite modelos 3D de terceros** (Tripo sí, por ser recomendado por él). Codex lo descartó también como rescate.
- D-052: congelación de contenido al **cierre del 8-dic**; 9-dic candidato y demostración F5-09; 10-dic entrega.
- La sesión D-053 (piezas del arma) modifica las zonas Z1 de N1–N3 y `Assets/02_Prefabs/Dispositivo/`.
- Estado visual: primitivas + desgaste D-050, Centinela/Guardián/NEXUS de Tripo (Centinela con 46 964 triángulos), dispositivo en primera persona con primitivas que gana piezas (D-051).

## Postura de Claude
1. **Sí a Blender, como herramienta propia, no como cambio de alcance.** Un modelo hecho por nosotros en Blender no es «de terceros»: cumple la regla del docente igual o mejor que Tripo. No cambia reglas, colisiones, física, red, datos ni fechas.
2. **Versión e instalación:** Blender **4.5 LTS** (`BlenderFoundation.Blender.LTS.4.5`, 4.5.10), por estabilidad del exportador FBX; 5.3 es más nueva pero sin ventaja para este uso. Es software global: la instala el usuario (o Claude con su permiso explícito) con `winget`, o se usa la versión portátil (.zip) en una carpeta de herramientas fuera de `Assets/`.
3. **Flujo por scripts, sin MCP:** Claude escribe modelos procedurales en Python (`blender -b -P tools/blender/<pieza>.py`), que exportan FBX a `Assets/06_Models/Blender/` con escala 1 = 1 m, eje Y arriba, sin cámaras ni luces, y materiales propios URP/Lit en Unity. Los scripts son texto: Codex los puede revisar y se pueden regenerar. Un MCP de Blender añade una dependencia de terceros y un proceso abierto más; no compensa con 5 días.
4. **Reglas de montaje (las de la guía F5-10 §4):** malla visual hija sin collider ni `Rigidbody`; colliders, masas y datos intactos; colores reservados respetados; triángulos medidos por pieza; FPS b/c en PASA en la build final.
5. **Prioridad propuesta (el usuario elige):**
   1. **Kit de utilería modular** (bobinas de N2, turbinas/conductos de N3, consolas y bancos de N1) que sustituya primitivas decorativas fuera de Z1 y fuera de rutas: más impacto por hora y riesgo bajo.
   2. **Dispositivo/arma en primera persona**: es lo que más se ve, pero se coordina con D-053 (piezas y recogibles); va después de que D-053 integre.
   3. **Centinela:** reducción de triángulos de la malla de Tripo (rescate permitido), sin rediseño.
   4. **NEXUS:** se queda con Tripo salvo petición del usuario.
6. **Calendario y recorte:** producción Blender hasta el 7-dic; el 8-dic solo regresión, FPS y build. Cada lote pasa EditMode, Play, build, humo 1P/2P y Codex APROBADO antes de `main`. Blender entra **primero** en el orden de recorte (antes que el pulido del arma de D-051 p. 8): si un lote no está verde el 7-dic, se descarta y queda lo actual.

## Postura de Codex (`QA_Salida/Codex/D-054/postura_codex.md`; 18 149 tokens, esfuerzo medium)
Estoy de acuerdo con recuperar Blender en D-054, con alcance acotado y reversible. D-049 respondía a otro calendario; D-052 amplía el margen, pero no justifica rehacer el arte ni ampliar funcionalidades.

- **Calendario:** primer piloto completo el 4-dic; producción e integración cerradas el 7-dic; reservar el 8-dic para regresión, rendimiento y build. Lote que no llegue verificado se retira. El 9-dic sigue siendo candidato y F5-09; el 10, entrega.
- **Regla del docente:** modelar geometría propia en Blender encaja con la prohibición de modelos de terceros; Blender no legitima descargar modelos ajenos. Conservar scripts y fuentes como evidencia de autoría. La aceptación académica no puede garantizarse solo con estos documentos.
- **Versión:** acepto **4.5 LTS** como versión fijada para todo el pase; no cambiar de versión durante la producción. Los documentos no demuestran que 4.5.10 sea necesaria ni que su exportador sea más estable: decidir por una exportación piloto comprobada.
- **Flujo:** prefiero Python reproducible por lotes frente a MCP. Primero validar una pieza hasta Unity: escala, orientación, normales, materiales y regeneración. Guardar fuentes fuera de `Assets/` y exportar FBX; instalación por el usuario o con autorización explícita.
- **D-053:** reservarle Z1 de N1–N3 y `Assets/02_Prefabs/Dispositivo/`. Se pueden preparar mallas aisladas, pero el montaje del arma espera a su integración y revisión; un único responsable modifica cada escena o prefab.
- **Rendimiento:** los 46 964 triángulos del Centinela justifican medir, no prueban por sí solos un problema. Vigilar también instancias, materiales, draw calls y sombras; comparar antes/después en build 1P/2P y mantener FPS b/c en PASA.
- **Montaje:** mallas visuales hijas, sin nuevos colliders ni `Rigidbody`; conservar física, red y datos. Respetar colores reservados, siluetas y lectura de rutas, objetivos y soluciones.
- **Validación:** revisión del cambio, EditMode, humo y recorrido observado 1P/2P por lote; comprobar en el arma ensamblaje y visibilidad de piezas. Reservar capacidad real de revisión después del 3-dic: D-049 solo la comprometía hasta esa fecha.

Propongo este orden:

1. **Piloto pequeño de utilería modular en N2**, fuera de Z1 y rutas; después extender a N3 y N1 solo si mejora claramente la imagen.
2. **Dispositivo en primera persona**, tras D-053, conservando anclajes, piezas y comportamiento.
3. **Optimización del Centinela**, adelantándola únicamente si las mediciones detectan un coste relevante.
4. **NEXUS y Guardián:** mantener sus modelos actuales; sin rediseños para esta entrega.

Acepto recortar primero los lotes nuevos de Blender, antes del pulido ya aprobado en D-051; nunca financiar el pase reduciendo pruebas o funcionalidad.


## Decisión del usuario
2026-12-03: «Sí, apruebo» (versión consolidada). Primer lote: utilería N2 (piloto). Versión: el usuario pide la más estable y sin riesgo.
