# D-039 — Posturas de Claude y Codex (alcance 100 %: MVP + 3 niveles)

Contexto: 2026-11-14, D-015 modo 4; posturas redactadas por separado (Codex con `tools/codex.sh write`). Codex: tomo el estado actualizado del usuario (MVP casi cerrado, coop en dos laptops, RTT 24 ms, Fusion 2.1.4); esta propuesta cambia el plazo de D-027/D-035/D-036 y plantea adelantar D-038.

## Postura de Codex

1. **Viabilidad: posible como campaña compacta, con riesgo alto; no prometería el 100 % del diseño amplio en 26 días.** Faltan dos físicas, progresión, mecanismos, jefe y pruebas 1P/2P. El cuello de botella será integrar y probar en Unity. Recomiendo condicionar el compromiso al mínimo siguiente y al calendario; N4/N5 y fricción siguen fuera.

- **N1 «El Experimento»: sí, laboratorio ampliado**, derivado en escena de campaña conservando la referencia del MVP. Reutilizar geometría, cajas, Centinela, fosos, checkpoints, estabilizadores, HUD, audio y recuperación; añadir contexto y salida hacia N2. Dos o tres sectores cortos, 1–2 encuentros y ruta obligatoria probada solo con empuje; gravedad disponible para alternativas. Evitar mecanismos nuevos aquí. Cambia expresamente el «escenario nuevo» de CAMPANA_F5.
- **N2 «Campo Magnético»:** enseñanza breve de atracción/repulsión y un encuentro obligatorio gravedad+magnetismo; ambos signos por jugador. Cajas, anclaje fijo y un mecanismo; dos cargas por signo compartidas, retirada visible y fuerzas/velocidades limitadas (D-036). Probar que empuje solo no evita la combinación; ofrecer variantes que la conserven. Recuperación local de piezas inaccesibles; grúas, rieles y plataformas transportadoras aplazados.
- **N3 «Acceso al Núcleo»:** enseñanza de viento sobre objetos, un encuentro combinado y arena final. **NEXUS mínimo: dos fases ambientales**: abrir una defensa colocando una pieza mediante magnetismo; elevar otra y desviarla con viento sobre el mecanismo del núcleo. Peligros anunciados, fase replicada, recuperación y desenlace. Reutilizar mecanismos y Centinelas; neutralización ambiental, sin daño directo. Secuencias viables por una persona, con duraciones suficientes.
- **Recorte adicional propuesto:** aplazar Guardián/Anulador/Recolector requiere aprobación expresa en D-039: D-035/D-036 no lo autorizan. Si se mantienen, presupuestarlos y revisar viabilidad.
- **Aceptación común:** menú→N1→N2→N3→final en 1P/2P, transiciones autoritativas, checkpoints y progreso mínimo para reanudar al inicio del último nivel alcanzado. Conservar F5-N.a–g, varias soluciones y recuperación. Extender mínimamente la misión actual de dos objetivos, evitando una reescritura general.

2. **Adelantaría D-038 después de F4-06/F4-07 y del respaldo, antes de las habilidades nuevas.** Cambio mi recomendación anterior porque la campaña multiplica el mantenimiento de dos composiciones. Prueba aislada de una jornada el 16-nov; decisión y adaptación hasta el 18-nov como máximo, manteniendo Fusion 2.1.4.

- Una composición Single/Host/Client permitiría implementar magnetismo/viento una vez. Componentes Fusion en Single son aceptables si pasan la prueba offline; habilidades exclusivas del cooperativo incumplirían el encargo. D-034 ya comparte escena: se ahorran adaptadores y simulaciones divergentes, no mapas.
- Aceptación: laboratorio completo desde menú sin Internet ni App ID de servicio; input, cámara, física, recuperación, R y victoria equivalentes, sin fuerzas duplicadas; diez ciclos de entrada/salida limpios, rendimiento comparado y regresión Host/Client en dos laptops. No retirar Offline antes de validarlo; la prueba corta no sustituye la regresión.
- Si falla el 18-nov: conservar Offline + Host/Client, compartir lógica pura con adaptadores pequeños y revisar coste/calendario. Ambas habilidades deben funcionar también offline. La limpieza del código antiguo puede esperar; mantener un solo escritor físico activo.

3. **Arte y Blender (D-037):** primitivas y módulos existentes; ProBuilder si ya está disponible. Diferenciar niveles con distribución, materiales, iluminación y señales. Piloto opcional después de F4-06: media jornada conjunta para un prop estático; Codex entrega geometría/exportación y Claude valida importación. Si falla o retrasa integración, aplazarlo. Personajes con rig y escenarios completos de Blender quedan después de la entrega.

4. **Calendario propuesto; reservar desde ahora las sesiones humanas en dos laptops.**

| Fechas | Resultado exigible y control |
|---|---|
| 14–20 nov | F4-06/F4-07 y respaldo; Single 16–18; N1 terminable y prototipo magnético en 1P/2P. **Control 20-nov:** ejecución observada; si falta, recortes y reestimación. |
| 21–27 nov | N2, combinación obligatoria, transición N1→N2 y progreso/reentrada; viento funcionando en ambos modos. **Control 27-nov:** recorrido y recuperación sin bloqueos. |
| 28 nov–3 dic | N3/NEXUS; recorrido menú→final en 1P y dos laptops. **3-dic: congelación de contenido**; si falta una física o el final, presentar decisión de fecha/alcance. |
| 4–9 dic; entrega 10-dic | Defectos, regresión, rendimiento, demo humana, revisión y paquete final. Candidato identificado el 9; entrega el 10. |

**Orden de recorte:** Blender/decoración/cinemáticas/música adicional → salas opcionales → variedad enemiga y mecanismos nuevos → repeticiones del jefe, conservando dos fases. Respetar la aprobación indicada para enemigos. Mantener pruebas, recuperación, 1P/2P, cuatro habilidades, gravedad+magnetismo obligatorio y NEXUS/desenlace. Si falla incluso ese mínimo, renegociar fecha o alcance: el MVP de respaldo no equivale al 100 % pedido.

5. **Respaldo:** Claude rehace el .zip del MVP, prueba el paquete extraído en ambos equipos y registra commit, SHA-256, guía y acta. Conservar copia sin sobrescribir y revisión de recuperación; campaña en rama separada, con integraciones pequeñas revisadas y probadas. Cada cambio de simulación exige regresión del laboratorio. El paquete final de campaña tendrá otro nombre; el respaldo permanece identificado como MVP.

6. **Reparto:** Codex: C#, pruebas, diseño/campaña y piloto Blender asignados; Claude: Editor, escenas/prefabs/datos, importación, NavMesh, integración, builds, pruebas observadas y registros. Mientras Claude monta un nivel, Codex prepara el siguiente mecanismo con contratos acordados; archivos separados y máximo dos bloques pendientes de integrar (D-027). Integración diaria, revisión cruzada y lotes semanales; pruebas humanas agrupadas.

Base: AGENTS.md y fuentes obligatorias, CAMPANA_F5, P-016/P-017 y D-037_POSTURAS. DECISIONES llega a D-036 y CAMPANA_F5 aún muestra cinco niveles; prevalece el estado actualizado del encargo. Claude sincronizará registros tras la aprobación. Propuesta independiente, sin pruebas ejecutadas ni acceso a Unity.

## Postura de Claude

- **Viable solo con un alcance mínimo por nivel y sin margen para nada más.** Quedan 26 días. Lo que de verdad es nuevo es el magnetismo, el viento, NEXUS y dos mapas; el resto (empuje, gravedad, Centinela, estabilizadores, checkpoints, HUD, menú y red) ya existe y está validado.
- **N1 = el laboratorio actual, ampliado.** «El Experimento» ya es empuje con gravedad disponible: se rebautiza `Mision_Laboratorio` como N1, se añade 1 encuentro más y la transición al N2. Sin mapa nuevo.
- **N2 y N3 con el mismo molde:** una escena con 3 encuentros, 2 objetivos, una salida, checkpoints y 1–2 Centinelas, todo de bloques (ProBuilder o primitivas) con los materiales actuales. Magnetismo con el prototipo acotado de D-036 (cajas, un anclaje fijo, un mecanismo, 2 cargas por signo). Viento como zonas o ventiladores que empujan. **NEXUS simplificado:** un núcleo con 2–3 fases ambientales que se resuelven con las físicas, sin una IA de jefe compleja.
- **Adelantar D-038 (Single) a la semana del 15 al 20 de noviembre.** Con dos composiciones hay que adaptar sus integraciones y probar ambos modos, aunque el mapa y parte de la lógica ya se comparten; unificarlas es lo que más tiempo ahorra. Mismos criterios de la prueba corta y el individual offline se conserva hasta validarlo. Si la prueba corta falla, las habilidades nuevas se hacen solo en red y el individual de N2/N3 corre como host sin cliente.
- **Arte:** Blender (D-037) no está en el camino crítico. El piloto se hace solo si cabe en media jornada; si no, todo con bloques y los modelos quedan como pulido opcional al final.
- **Calendario:** 15–20 nov: F4-06, el .zip del MVP, prueba de Single, prototipo del magnetismo (Codex). 21–27 nov: N2 jugable en 1P/2P y prototipo del viento. **Punto de control 27-nov:** N2 terminable en coop; si no se cumple, N3 se reduce a 2 encuentros más NEXUS. 28 nov–4 dic: N3 y NEXUS, transiciones entre niveles y menú de selección. 5–9 dic: pruebas manuales en lote y solo corrección de defectos.
- **Orden de recorte:** modelos de Blender, decoración, encuentros opcionales, variedad de enemigos (sin Recolector), cantidad de encuentros por nivel. No se recortan: los 3 niveles terminables en 1P y 2P, las pruebas ni la recuperación.
- **Respaldo:** el .zip del MVP validado se cierra esta semana y se conserva como entrega mínima. La campaña va en ramas propias y solo entra a `main` lo revisado y probado, para no romper el MVP.
- **Reparto (D-037):** Codex escribe el magnetismo, el viento, NEXUS y sus pruebas, y redacta el diseño de los encuentros de N2/N3; Claude construye las escenas, integra, prueba y hace las builds. Las pruebas manuales en lote se hacen al cierre de cada nivel, no solo al final.

## Resolución (usuario, 2026-11-14)
Se aprobó la propuesta consolidada (D-039 en `docs/DECISIONES.md`). Diferencias resueltas: N1 como escena derivada, sin tocar la del MVP (Codex); Single con la prueba del 16 al 18-nov (Codex, al que Claude también llegaba); congelación de contenido el 3-dic (Codex); enemigos: primero el usuario eligió «solo el Centinela» y ese mismo día lo rectificó: **se intenta integrar todos** (Guardián, Anulador y Recolector), como objetivo recortable después de Blender, la decoración y las salas opcionales. Si Single falla, se adopta la alternativa de Codex: conservar Offline + Host/Client con lógica pura compartida y las habilidades nuevas disponibles en el individual; se descarta el host sin cliente como sustituto del individual.
