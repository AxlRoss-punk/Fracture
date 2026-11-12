# P-016 — Postura de Codex: campaña de 3 niveles + 2 opcionales (2026-11-12, solo lectura)

1. **Sí, apoyo reducir P1 a tres niveles comprometidos y dos opcionales**, con una campaña que termine en el tercero. Reduce escenarios, ambientación y recorridos que producir y probar. **Dos mapas menos no equivalen a un 40 % menos de trabajo**: habilidades, enemigos, misiones y sincronización siguen teniendo coste.

2. **Qué se pierde y qué conservaría.** Recortar literalmente los actuales niveles 4 y 5 elimina la presentación del viento y deja NEXUS y el desenlace fuera del compromiso: **riesgo alto**, visible en [CAMPANA_F5.md](/D:/RV/Fracture/docs/LevelDesign/CAMPANA_F5.md:20). Recomiendo redistribuirlos:

   | Nivel comprometido | Física principal y progresión |
   |---|---|
   | 1 — El Experimento | Empuje. Gravedad disponible, sin exigirla: conservar D-032. |
   | 2 — Gravedad Rota | Gravedad obligatoria; introducir fricción en un sector breve posterior. |
   | 3 — Acceso al Núcleo y NEXUS | Viento como física principal; después, combinaciones de las cuatro y cierre ambiental contra NEXUS. |

   Se conservan **cuatro habilidades y una física predominante por nivel**; se pierde el nivel dedicado a fricción, parte de la variedad ambiental y espacio para practicar antes del final. La progresión necesitaría secuencias de enseñanza y aplicación dentro de cada nivel.
   
   Respecto de **§2.1**, conservaría los seis pilares: combate indirecto, las cuatro físicas, soluciones creativas, cooperación compatible con solitario, enemigos/jefe ambientales y progresión/rejugabilidad. Los dos últimos necesitan especial cuidado al comprimir. **Aplazar viento sería otro recorte**, que modifica expresamente el pilar 2 y requiere aprobación adicional; P-015 no debería implicarlo automáticamente.

3. **Alternativas.** Recomiendo **tres niveles contenidos + dos ampliaciones opcionales**, manteniendo habilidades y desenlace. Tres niveles más largos pueden conservar casi todo el trabajo y empeorar los reintentos. Cinco niveles cortos favorecen la enseñanza gradual, pero mantienen cinco escenarios, transiciones y validaciones. Las ampliaciones se evaluarían después de cerrar y probar los tres, sin reservarles contenido necesario para entender o terminar la historia.

4. **Cambios documentales, si se aprueba:**

   - **CAMPANA_F5.md:** nuevo mapa, redistribución anterior, NEXUS obligatorio en el tercero, objetivos y cierre propios; mantener las siete subtareas y pruebas 1P/2P. Reubicar explícitamente Guardián y Anulador.
   - **Checklist F5:** conservar IDs y trazabilidad. F5-01/02 siguen comprometidas; F5-03/04/05 describen los tres niveles, incorporando NEXUS en F5-05. F5-06/07 pasan a ampliaciones opcionales redefinidas; F5-08 ajusta progresión/enemigos; F5-09 exige tres niveles completos y deja de depender de los opcionales. Actualizar dependencias de fricción y viento.
   - **GDD:** **sí requiere una versión nueva aprobada, por ejemplo v1.1**, conservando v1.0. Cambian compromisos explícitos de §§1.2, 5.1, 7, 13, 14 y 16; revisar §9. Con mi recomendación, §2.1 y las cuatro habilidades permanecen.
   - Registrar la decisión que ajuste D-031; conservar D-032. En BACKLOG_P2 distinguir estas ampliaciones procedentes del GDD de B2-10, que describe contenido ajeno al GDD.

5. **No afecta al MVP P0 ni a la entrega del 2026-12-10:** siguen siendo F0–F4, empuje + gravedad, Centinela, una misión y modos individual/cooperativo de dos. P1 empieza después del MVP, conforme a D-027/D-031.

Solo lectura: revisé AGENTS.md y los documentos solicitados, incluido el GDD extraído en memoria. **No modifiqué archivos ni ejecuté Unity.**