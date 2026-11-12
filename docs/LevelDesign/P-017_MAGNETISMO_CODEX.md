# P-017 — Postura de Codex: magnetismo en el nivel 2 (2026-11-12, solo lectura)

**Apoyo P-017 con cambios: aporta identidad al nivel 2, pero añade un sistema nuevo y exige revisar compromisos del GDD.**

1. **Encaje y decisiones.** El magnetismo permite relaciones entre objetos, transporte y trampas que diferencian la fundición del laboratorio. Refuerza manipulación, creatividad y combate ambiental; conservaría patio → ensamblaje → generador.
   En §2.1 cambian las físicas enumeradas: mantener empuje, gravedad, fricción y viento más magnetismo significa **cinco**, aunque algunas sean secundarias. Requiere aprobación según D-031.
   También modifica [D-032](/D:/RV/Fracture/docs/DECISIONES.md:35): conservar gravedad desde N1 respeta una parte; retirar su enseñanza y exigencia en N2 sustituye otra. Debe quedar explícito.

2. **Riesgos principales de la propuesta.**

   - **Media — Legibilidad:** color solo resulta insuficiente. Mostrar signo, silueta de objeto afectable, duración y relación activa; distinguir metal decorativo, metal manipulable e imanes fijos.
   - **Media — Solapamiento:** repeler una caja hacia delante reproduce el empuje. La diferencia debe estar en preparar relaciones persistentes y atraer desde otro punto, con varias soluciones por encuentro.
   - **Alta — Solitario/cooperativo:** una polaridad exclusiva por jugador contradice las capacidades básicas compartidas del GDD §3.1 y amenaza la continuidad tras desconexión. Ambos deberían poder usar ambos signos; repartirse funciones sería voluntario.
   - **Alta — Bloqueos:** caducidad, anulación o sustitución de una carga pueden retirar el puente bajo el jugador. Añadir apoyos seguros, recuperación local y reinicio del mecanismo. [BodyRecovery.cs:83](/D:/RV/Fracture/Assets/01_Scripts/Physics/BodyRecovery.cs:83) recupera por límites espaciales; no detecta piezas inaccesibles dentro del mapa.
   - **Alta — Estabilidad/rendimiento:** fuerza creciente sin saturación favorece oscilaciones y velocidades excesivas. Limitar radio, fuerza acumulada y velocidad; calcular cada pareja una vez. Acotar también imanes ambientales y medir contactos físicos, además del número de parejas.
   - **Alta — Red:** «solo sincronizar la carga» necesita precisión. Mantener poses replicadas y añadir polaridad, vencimiento por tick y estados de mecanismos; resolver cambios simultáneos en el host. El cliente actual es cinemático ([NetManipulableBody.cs:30](/D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/NetManipulableBody.cs:30)); Fusion replica propiedades desde la autoridad. [Documentación oficial](https://doc.photonengine.com/fusion/v2/manual/network-behaviour).

3. **Cambiaría el concepto así.**

   - Empezaría con cajas, un anclaje fijo y un mecanismo; dejaría grúa, rieles y cerraduras para después de validar esa interacción.
   - Probaría **dos cargas por signo compartidas por el equipo**, con retirada explícita y aviso al alcanzar el límite. Los 10–15 segundos quedarían como hipótesis de balance.
   - Las placas levitantes tendrían guía y amortiguación: dos cargas iguales no garantizan una plataforma estable ni transportable.
   - El Recolector sería una variante del Anulador, con pulsos anunciados y ventanas aprovechables; nunca podría cancelar permanentemente su propia solución ambiental.
   - Adherir un Centinela sería inmovilización temporal. La neutralización definitiva necesita evidencia ambiental; el código actual contempla caída e impacto ([SentinelController.cs:91](/D:/RV/Fracture/Assets/01_Scripts/AI/SentinelController.cs:91)).
   - La extensión requiere contratos, selección, datos y presentación: [AbilityData.cs:34](/D:/RV/Fracture/Assets/01_Scripts/Gameplay/AbilityData.cs:34) solo admite empuje/gravedad. Reutilizaría la infraestructura con una responsabilidad magnética separada.

4. **Gravedad y fricción.** Mantendría gravedad secundaria desde N1, con enseñanza opcional breve y usos útiles en N2/N3; comprobaría que no sustituye sistemáticamente las relaciones magnéticas.
   Prefiero **fricción en contenido opcional**. Introducir viento, fricción y NEXUS en N3 concentra demasiado aprendizaje. Así P1 tendría cuatro habilidades: empuje, gravedad, magnetismo y viento.

5. **Documentación y alcance.** Tras aprobación: GDD v1.1 debe recoger P-016/P-017, las nuevas físicas, progresión, enemigos y aceptación; conservar v1.0 como referencia histórica.
   [CAMPANA_F5](/D:/RV/Fracture/docs/LevelDesign/CAMPANA_F5.md:49): reemplazar N2, actualizar el mapa y sus siete subtareas, incluyendo pruebas de caducidad, cargas simultáneas, desconexión, entrada tardía y recuperación.
   [Checklist](/D:/RV/Fracture/docs/CHECKLIST_MVP.md:55): F5-01 conservaría trazabilidad de fricción aplazada; magnetismo necesita tarea técnica propia y dependencia explícita de F5-04, renombrada «Campo Magnético». Ajustar las dependencias del viento y el cierre con NEXUS según P-016.
   [BACKLOG](/D:/RV/Fracture/docs/BACKLOG_P2.md:19): registrar P-017 y sus elementos aplazados; promover a P1 únicamente lo aprobado.

**P-017 no modifica el MVP P0:** conserva empuje y gravedad, sus criterios y pruebas. Lectura sobre `6d40772`; ningún archivo modificado, sin ejecución en Unity. La viabilidad y el balance del magnetismo quedan pendientes de prototipo y pruebas de Claude/QA.