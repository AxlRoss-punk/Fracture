# D-062 — Emboscada al recoger una parte (postura de Claude)

Fecha: 2026-12-05. Estado: **aprobada por el usuario como D-062 (versión consolidada; ver `docs/DECISIONES.md`).**

**Petición del usuario** (prueba manual de 9ca0386): «me gustó la idea de que, en cuanto coges el objeto, salgan estos mini robots y te ataquen». En la consulta eligió «emboscada, pero con esos micro robots que se ven en la captura (parecen robots aspiradoras modernos)».

El robot de la captura es el Centinela actual: el modelo Tripo de esfera azul, el mismo en N1–N3.

## Propuesta

1. **Una emboscada por nivel**, en una parte cuyo reto no tenga ya al jefe:
   - N1 `Parte_1003` (este, z ≈ 37);
   - N2 y N3: la parte con el acceso más despejado y alejada de la aparición, que se elige al montarla.
   Con 3 actores nuevos en total se mantiene el riesgo acotado antes del 8-dic.
2. **El robot es el mismo Centinela** (modelo, captura de 25 cada 1,25 s y aturdimiento), **sin rayo**, con un perfil `SentinelData_Emboscada_D058` copiado del Centinela regular del nivel. No hay enemigo, modelo ni escala nuevos.
3. **Dormido junto a la parte**, en una «base de carga» visible:
   - el emisivo queda tenue; no debe confundirse con el negro de neutralizado;
   - no percibe ni captura (`SetEncounterActive(false)`, el mismo mecanismo que S2 en N3);
   - conserva la colisión y la neutralización ambiental, así que neutralizarlo antes cuenta.
4. **Despierta en la transición efectiva de «parte no recogida» a «recogida»**, que es un evento autoritativo:
   - pasa a activo (`SetEncounterActive(true)`);
   - recibe un pulso de alerta D-059 en la posición de la parte: busca allí y persigue si ve a alguien.
   Recoger otra parte, repetir o cancelar no lo vuelve a disparar.
5. **Recuperación sin estado nuevo:**
   - el estado dormido o despierto se deriva del inventario de partes replicado: dormido si la parte de su ranura no está recogida;
   - al restaurar una estación, reaparecer o aplicar R completo, vuelve a su base y queda dormido o activo según la foto restaurada;
   - un robot neutralizado sigue neutralizado (igual que S2).
6. **Seguridad:**
   - la base queda fuera de `BeamSafeZone`, de la aparición y de las rutas de recuperación;
   - la retirada siempre es posible;
   - en 2P despierta para los dos, y la autoridad es el host.
7. **Reglas compartidas Offline/Fusion (D-041):** un adaptador mínimo en cada composición; sin estado de red nuevo, porque se deriva del equipamiento. Hay actores nuevos, así que se sube la versión de red a B7.11 y se actualizan los recuentos de actores del QA (N1 3→4, N2 5→6, N3 4→5).
8. **Pruebas:**
   - EditMode: reglas puras de dormido/despierto/restauración y validación de escena (base, ranura y perfil);
   - Player: humo, T1, Q5b, Q6b y QBeam en PASA, más un escenario corto de emboscada si cabe;
   - prueba manual del usuario.
9. **Calendario y recorte:**
   - 6-dic: N1 completo y pruebas;
   - 7-dic: N2 y N3 y regresión (corte de D-060, 20:00);
   - 8-dic: congelación.
   Si algo no queda validado, se recorta N3 → N2 → se entrega solo N1; sin validar, no entra.
