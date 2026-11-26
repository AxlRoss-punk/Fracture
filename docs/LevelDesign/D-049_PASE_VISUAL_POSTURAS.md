# D-049 — Pase visual e historia hasta el 3-dic (modifica D-037): posturas

**Aprobada por el usuario el 2026-11-26** («Sí, apruebo», con las condiciones de Codex). Contexto:
- El docente valora la calidad gráfica, la historia de campaña y la jugabilidad.
- **No permite modelos 3D de terceros**, pero recomienda Tripo Studio, una IA de texto o imagen a 3D. El usuario tiene el plan gratuito, con 200 créditos.
- Blender no está instalado y el piloto de D-037 nunca se hizo.
- La suscripción de Codex caduca el 3-dic.
- Lo funcional está cerrado: FPS b/c PASA, F5-08.b Completado, T7 y D1 aceptados.

## Postura de Claude
1. **Claude:**
   - guía de estilo y paleta por nivel;
   - decoración de N1–N3 con primitivas y ProBuilder, sin tocar colisiones ni física;
   - materiales propios, iluminación y posprocesado URP;
   - importación y montaje;
   - regresión automática tras cada cambio.
2. **Usuario:** genera en Tripo el Centinela, el Guardián y el NEXUS.
   - Los dos robots son **flotantes, sin piernas**, para no necesitar animación de locomoción.
   - El NEXUS es un núcleo decorativo.
   - Claude los monta como malla visual hija de los actores existentes, sin cambiar colliders ni datos.
3. **Codex, hasta el 3-dic:**
   - VFX por código de las habilidades y de NEXUS;
   - textos de historia de campaña (intro, transiciones entre niveles y final), que Claude monta como pantallas;
   - revisión.
4. **Blender:** descartado, salvo para ajustar mallas.
5. **Orden:** pase visual hasta el 2-dic; la demostración F5-09 del usuario se hace con la build final, después del 3-dic.

## Postura de Codex (`QA_Salida/Codex/visual/POSTURA_reparto.md`; 26 489 tokens, esfuerzo medium)
De acuerdo con modificar D-037, con condiciones:
1. **ProBuilder es opcional.**
   - Se prueba la instalación y la build en un cambio aislado; si complica el proyecto, se sigue con primitivas.
   - La decoración no tapa rutas, objetivos ni líneas de visión.
2. **Tripo es un piloto, no una dependencia de la entrega.**
   - Primero el Centinela completo; después se deciden el Guardián y el NEXUS.
   - Se exigen silueta compatible con el collider, escala correcta y coste medido.
   - Si una malla requiere mucha reparación, se usa una carcasa de primitivas.
3. **Codex trabaja en entregas pequeñas.**
   - Primero, textos breves (incidente, progresión, desenlace en N3) y una señal mínima por habilidad; después, adornos de NEXUS.
   - Los VFX usan presentación compartida y adaptadores mínimos para Offline y Fusion.
   - Nada de código entregado el mismo 3-dic.
4. **Blender queda descartado también como rescate.** Si un modelo sale mal, se regenera o se sustituye.
5. **Producción cerrada el 1-dic.**
   - El 2-dic queda para integración, regresión y revisión final de Codex.
   - Desde el 3-dic: solo correcciones y la build final para F5-09.

**Riesgos:**
- **Red (alto):** los VFX muestran solo acciones confirmadas, sin duplicarse por predicción ni aplicar física. Las fases de NEXUS deben verse en el cliente y al recuperar la partida.
- **Rendimiento (medio/alto):** repetir la medida de FPS en build 1P/2P tras el pase visual.
- **Regresión (alto):** además de la automática, un recorrido observado por cada lote visual. Las pantallas narrativas no bloquean al compañero ni pausan la red.
- **Reglas falsas (alto):** nada de polaridades, masas, rieles o corrientes inexistentes, ni destellos de «daño directo».

**Recorte:** se mantiene el orden de CHECKLIST_F5 (líneas 76–82). Primero sale la decoración adicional, incluida la sustitución visual del Guardián; nunca las pruebas, las habilidades, la combinación obligatoria, las dos fases de NEXUS ni el desenlace.

## Consolidación
Claude acepta las cinco condiciones de Codex; no quedan desacuerdos. Tareas: F5-10.a–f en `docs/CHECKLIST_F5.md`.
