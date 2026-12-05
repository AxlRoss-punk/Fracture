# D-060 (propuesta) — Rayo pulsado del Guardián y escudo holográfico: postura de Codex

Fecha: 2026-12-05. Postura independiente (solo lectura; esfuerzo medium; 49 129 tokens). Encargo en QA_Salida/D-060/encargo_postura.txt.

**1. Postura: en contra de comprometer ambos antes del 8-dic.**
Quedan tres días y el cambio atraviesa combate, recursos, HUD, input, guardado y dos composiciones. Recomiendo posponerlo tras la entrega.
D-059 deja expresamente C1-B en backlog: D-060 tendría que sustituir esa disposición. D-058 aceptó riesgo para su alcance, no automáticamente para esta ampliación.
No contradice «disparas al mundo»: el enemigo puede dañar al jugador; el escudo no debe reflejar daño ni neutralizar enemigos.
Si se aprueba pese al riesgo, propongo este mínimo; cifras iniciales de balance, no valores ya aprobados.

**2. Rayo mínimo.**

- Solo el Guardián de N2, identificado por configuración; no todos los Centinelas grandes.
- Ciclo: aviso visual y sonoro de **1,2 s**, dos pulsos instantáneos separados **1,25 s**, recarga de **3 s** desde el segundo.
- Al comenzar el aviso fija una dirección hacia el objetivo visible; ambos pulsos conservan esa dirección. El Guardián permanece inmóvil durante aviso y pulsos.
- Alcance **8 m**, sin aumentar detección ni recibir multiplicadores de D-059; cobertura sólida y objetos físicos bloquean el rayo.
- Cada pulso causa **25 de salud**, una resolución por pulso; respeta el segundo de invulnerabilidad y la gracia existentes. Sin empuje ni daño al entorno.
- Se esquiva desplazándose lateralmente fuera de la línea anunciada o buscando cobertura; nunca sigue al jugador durante la descarga.
- Solo inicia en `Chase`, con objetivo disponible y visible. Cancela ante pérdida del objetivo, aturdimiento, manipulación, adhesión, caída, neutralización, encuentro inactivo o misión terminada.
- Tras cancelar, exige recarga y aviso nuevos; no dispara inmediatamente al recuperarse. Durante aviso y descarga, su captura queda suspendida.

**3. Escudo mínimo.**

- **Mantener Q** para activar; soltar desactiva. Disponible desde N1 en el perfil nuevo, también para quien entra tarde.
- Protección personal omnidireccional contra el rayo exclusivamente. No bloquea captura, contacto ambiental ni vacío; debe indicarlo el tutorial.
- Durabilidad **100**; cada pulso válido absorbe **25**, sin daño residual a salud. A cero se rompe y se desactiva.
- Cada cápsula existente repara **25**, además de su energía habitual; sin regeneración pasiva ni nuevos tipos de power-up.
- Recoger si energía **o** durabilidad admiten recarga; consumir una sola cápsula en una operación autoritativa. Ambos llenos: no consumir.
- Penalización: mientras protege, no permite disparar, lanzar granadas ni activar habilidades; conserva movimiento y esquiva. Sin drenaje adicional de energía.
- HUD por eventos: barra independiente, indicación «Q: escudo contra láser», estado activo/roto y confirmación de reparación; holograma que permita ver.

**4. Autoridad, red y guardado.**

- Reglas puras compartidas `GuardianBeamRules` y `PlayerShieldRules`; balance en ScriptableObjects, estado por instancia.
- Offline ejecuta localmente; Fusion resuelve exclusivamente en host tras movimiento/habilidades y neutralización, antes de aplicar consecuencias de salud.
- Canal común de impactos: validar gracia, cadencia e invulnerabilidad **antes** de descontar escudo; un bloqueo consume el pulso y aplica la misma protección temporal.
- No reutilizar sin ajuste `PlayerDamageCause.Sentinel`: hoy agrupa la captura por jugador. Añadir causa de rayo manteniendo intacta la captura de 25/1,25 s.
- Replicar fase, tick de inicio/vencimiento, origen/dirección fijados e identificador de descarga; escudo activo, durabilidad, generación y revisión. Clientes presentan; no calculan daño.
- Input Fusion: botón mantenido `ButtonShield`, siguiente índice disponible **15**; conservar validaciones de vida/época. Sin input válido, bajar escudo; una muestra obsoleta no lo reactiva.
- **No persistir** durabilidad ni fase del rayo. Al reconstruir mundo, reaparecer o cargar: escudo lleno e inactivo y rayo con recarga inicial; documentar esta concesión.
- No añadir campos a snapshots persistentes ni alterar `PlayerHealthSettings.CombineSignature` para alojar el escudo. Aun así, verificar compatibilidad del perfil: nuevos datos pueden afectar firmas externas no inspeccionadas.

**5. QA y corte.**

- Riesgos principales: daño duplicado captura/rayo, reparación con energía llena, consumo simultáneo en 2P, Q retenida tras menús/reaparición y avisos tardíos frente al host.
- Humo: N1–N3 Offline y host/cliente; Guardián vencible con herramientas disponibles **antes** de obtener Magnetismo; ninguna dependencia del escudo para progresar.
- Reejecutar **T1, Q5b y Q6b** completos con sus criterios vigentes; no deduzco sus pasos porque no están entre las fuentes autorizadas.
- Añadir cobertura observada de latencia, entrada tardía, desconexión, muerte, carga y reinicio; comprobar también alerta, camuflaje y aturdimiento de C1-A.
- Corte propuesto: integración completa y humo en ambas composiciones el **6-dic**; regresión y revisión cerradas el **7-dic**.
- Si falla cualquier puerta, desactivar **ambas mecánicas** por datos y repetir humo antes del 8-dic. Si queda una regresión estructural, revertir el bloque aislado; conservar D-058 y C1-A.

**6. Archivos y pruebas propuestas.**

- Modificar: `SentinelData.cs`, `SentinelController.cs`, `PlayerHealthRules.cs`, `PlayerHealthSnapshot.cs` —causa de daño—, `EnergyPickupRules.cs`, `NetSentinel.cs`, `NetPlayerInput.cs` y `NetPlayerResources.cs`.
- Crear: reglas de rayo/escudo, datos y snapshot propios del escudo, adaptadores de presentación y pruebas en `Assets/Tests/`.
- También requerirá puntos de composición Offline/Fusion, captura de Q, recepción de impactos, carga y HUD: sus archivos exactos quedan pendientes de inspección autorizada.
- Mantendría sin cambios `SentinelBrain`, `SentinelCatchRules`, `GuardianEncounterRules`, `EnergyRules` y `PlayerHealthData`, salvo necesidad demostrada.
- EditMode: límites temporales/rango, cancelaciones, dirección fija, unicidad de pulso, captura/rayo e invulnerabilidad, rotura/reparación, cápsulas con recursos llenos, concurrencia, entradas obsoletas y reinicios.
- Claude conectaría perfiles, origen del rayo, máscaras, HUD, holograma y prefabs de red en Editor.

Solo lectura: ningún archivo modificado, ninguna prueba ejecutada y ninguna consulta a la postura de Claude.