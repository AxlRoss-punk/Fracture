# D-062 — Emboscada de micro-robots al recoger una parte: postura de Codex (Claude de respaldo, D-061)

Escrita el 5-dic sin leer la postura de Claude. Lecturas: `SentinelController.SetEncounterActive`, `OfflineNexusComposition` y `NetNexusWorld` (S2), `WeaponInventorySnapshot` y los recuentos de actores del QA.

## Recomendación
**Sí antes de la entrega, pero acotada y con un punto de decisión explícito.** Una emboscada por nivel, con 2 robots cada una, en este orden de prioridad: N1 → N2 → N3. Se recorta por niveles si la regresión no está en verde a tiempo (ver «Recorte»).
- No cambia la regla del GDD («sin daño directo, solo entorno»): los robots son Centinelas normales que atrapan y se neutralizan con el entorno.
- Si el aspecto «micro» exige cambiar la escala o el colisionador, queda **fuera** de esta entrega. Cambiar la escala altera los umbrales de neutralización, el alcance de captura, la altura del ojo y la navegación. El usuario pidió «esos robots de la captura», que son los Centinelas actuales.

## Dónde
- Una parte por nivel que **no** esté en la ruta obligatoria ni en una sala de jefe, con espacio para huir y al menos un objeto del entorno a mano para neutralizarlos.
- **Descartadas:** 1002 (sala B con el jefe y el rayo; mezclar emboscada y rayo sería injusto) y 2001 (repisa de 2,2 m de A5; la subida con persecución provoca caídas y frustración).
- **Candidatas, por confirmar en la escena:** N1 1001 o 1003, N2 2002 o 2003, N3 la parte que no esté junto al acceso del jefe ni dentro del recinto de NEXUS.
- Los robots dormidos se colocan a **≥ 6 m** de la parte y **fuera de la línea de visión directa** desde ella. Así el jugador tiene unos 2 s de reacción, porque la persecución de C1 va a 5–5,5 m/s.

## El robot dormido y cuándo despierta
- Son instancias nuevas del prefab del Centinela con `SentinelData` de patrulla normal (no los perfiles de jefe), **sin rayo** (`BeamSettings.Enabled = false`), y con IDs de actor **añadidos al final del catálogo**, sin desplazar los que ya existen.
- **Dormido** = `SetEncounterActive(false)` desde el inicio. Se queda quieto, sin percepción ni captura, pero conserva la colisión y la neutralización ambiental. El jugador previsor puede tirarle algo encima antes de coger la parte, y recibe la recompensa de energía normal.
- **Despierta** cuando se cumple `estado de la parte X != Available` en `WeaponInventorySnapshot`: Collected, ReservedForGrenade o Installed. Es una **función pura del estado**, igual que S2 de N3 (`SetEncounterActive(_encounter.Snapshot.DefenceActivated)`), y no un evento.
  - Esto da gratis la restauración, la entrada tardía en 2P, el reinicio con R y el guardado.
  - Que una parte esté reservada o instalada no vuelve a dormirlos.
- Señal clara: mensaje breve en el HUD («¡Emboscada!») durante unos 2 s, derivado del mismo flanco de estado.
- Opcional y lo primero que se recorta: ojo atenuado mientras duermen.
- Regla pura nueva: `PartAmbushRules.IsAwake(WeaponInventorySnapshot, ulong partId)`, compartida por Offline y Fusion.

## Restauración y guardado
- **No se guarda nada nuevo:** el despertar sale de las partes, que ya se guardan y restauran.
- Al perder una vida, se restaura la estación. Si la parte vuelve a Available, los robots vuelven a dormir y a su pose inicial. Si ya estaba recogida, siguen despiertos desde su pose inicial.
- **Hay que verificar** que la restauración actual devuelve a los Centinelas a la pose de la estación y respeta los neutralizados (RewardedActors y el estado de neutralización). Si un neutralizado revive al restaurar, es el comportamiento que ya tienen los demás Centinelas y se acepta.
- R completo (época nueva) devuelve las partes al estado inicial, así que los robots se duermen.

## 2P y autoridad
- La decisión la toma **solo la autoridad**: Offline o el host de Fusion, a partir del inventario común (`NetEquipmentAdapter`) y no de la réplica del cliente.
- En Fusion, el enganche va donde `NetNexusWorld` llama a `SetEncounterActive`, o en un `NetPartAmbushWorld` mínimo. El cliente solo ve posiciones replicadas.
- En el despertar, los dos jugadores cuentan como objetivo, como en cualquier Centinela.
- El mensaje del HUD se deriva en cada máquina a partir de su réplica del inventario, sin RPC nuevo.

## Red y versión
- **Subir a D058.1-B7.11**: hay actores de red nuevos (NetworkObjects y catálogo de Centinelas) y cambia el recuento de actores por nivel.
- Actualizar el recuento de actores en `tools/D058Qa.Common.ps1:149` y `tools/Test-D058Qa.ps1:28` (por ejemplo N1 3→5, N2 5→7, N3 4→6), más las firmas o censos que dependan del catálogo.

## Pruebas
1. **Lógica pura** (EditMode): `IsAwake` para los 4 estados de la parte; las partes de otro nivel no despiertan; restaurar a Available vuelve a dormir.
2. **Escena** (EditMode, por nivel):
   - robots dormidos al empezar, colisionador sólido y neutralizables;
   - IDs únicos añadidos al final del catálogo, sin rayo;
   - distancia ≥ 6 m a la parte, sin línea de visión directa desde ella;
   - sobre el NavMesh y con camino hasta la parte;
   - la parte ligada existe y no es 1002 ni 2001.
3. **Composición:** el mismo veredicto en Offline y Fusion, con un adaptador mínimo cada uno (D-041).
4. **Player:** humo 6/6, T1, Q5b, Q6b y QBeam 3/3. **Riesgo:** los escenarios automáticos que recogen partes (T1, granadas, Q2) despertarían robots en mitad del guion. Hay que comprobar qué partes recogen y elegir para la emboscada otras distintas; si no es posible, ajustar el arnés.
5. FPS: una medición corta en N1 con la emboscada despierta.
6. Prueba manual del usuario: coger la parte, ver el aviso, huir o neutralizar, y morir y restaurar.

## Riesgos
- **Guiones de QA:** los escenarios automáticos que recogen partes despertarían a los robots (riesgo principal).
- **Firmas y recuentos:** cambian, y hay que revalidar toda la cadena de firmas.
- **Calendario:** el corte de D-060 es el 7-dic a las 20:00 y la congelación el 8-dic, con poco margen.
- **Dificultad:** 2 robots a 5 m/s pueden ser injustos sin un objeto a mano, y en 1P con poca salud tras el rayo.
- **NavMesh:** los robots nuevos aportan carving y zonas nuevas de la red de navegación.

## Recorte (decidir antes de empezar)
- El 6-dic a mediodía, con N1 completo en Offline y Fusion y su prueba en verde: seguir con N2.
- El 7-dic a las 12:00, con la regresión del Player en verde: seguir con N3. Si no, **N3 queda fuera** y se entrega N1 + N2.
- Si N1 no está en verde el 6-dic por la noche, se **cancela D-062** para esta entrega y pasa al backlog. La build actual no se toca.
- Orden de lo que se quita primero: ojo atenuado → N3 → N2 → todo.
