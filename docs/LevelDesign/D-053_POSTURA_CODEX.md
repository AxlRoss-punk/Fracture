# D-053 (propuesta v2) — Postura de Codex

Encargo de revisión independiente (3-dic, CODEX_EFFORT=high, 50 437 tokens). Sustituye a la postura sobre la v1. Texto sin cambios:

**Mi postura: aprobaría el desbloqueo progresivo y retos distintos por pieza, pero no la v2 tal como está.** Cuatro variantes de subir usando cajas añaden altura, aunque repiten la misma solución y concentran el riesgo en la física.

- **Viabilidad antes del 8-dic:** razonable para recorridos sobre geometría fija y manipulación de objetos desde suelo firme; no comprometería apilamiento obligatorio ni transporte del jugador sobre cuerpos. D-052 amplía el plazo, pero mantiene las pruebas y el orden de recorte de D-051 ([DECISIONES.md:75](/D:/RV/Fracture/docs/DECISIONES.md:75)). Reservaría 7–8 dic para validación y correcciones.

- **Alta — A “no requerida” cambia más que el momento de concesión.** En [DeviceAssemblyState.cs:146](/D:/RV/Fracture/Assets/01_Scripts/Contracts/DeviceAssemblyState.cs:146), solo las piezas `Required` cuentan para ensamblar. Con A opcional y B requerida, la regla produce:

  | Piezas aceptadas | Empuje | Gravedad | Ensamblado |
  |---|---|---|---|
  | Ninguna | No | No | No |
  | A | Sí | No | No |
  | B | No | Sí | Sí |
  | A+B | Sí | Sí | Sí |

  **A sola sí concede Empuje; B sola permite ensamblar sin A.** Un salto imprevisto o recoger B desde abajo expondría esa diferencia. La geometría puede ordenar el recorrido, pero no sustituye una dependencia en las reglas.

- **Media — HUD y mensajes:** [DeviceAssemblyState.cs:174](/D:/RV/Fracture/Assets/01_Scripts/Contracts/DeviceAssemblyState.cs:174) devolvería B como primera requerida pendiente desde el inicio. Si el HUD utiliza ese método, orientaría hacia una pieza cuyo reto necesita A. Además, A conserva el mensaje “Dispositivo ensamblado: Empuje y Gravedad” ([DeviceAssemblyData.cs:49](/D:/RV/Fracture/Assets/01_Scripts/Gameplay/DeviceAssemblyData.cs:49)). No aceptaría “solo ajustar textos” sin comprobar objetivos, permisos y presentación del arma parcial.

- **Preferencia de reglas:** conservar ambas piezas requeridas y separar “concede su habilidad inmediatamente” de “necesaria para ensamblar”. Es un cambio de código y datos que habría que dimensionar; expresa correctamente la intención y conserva A como objetivo pendiente.

- **Herencia, R completo y entrada tardía:** `InitialPieces` incluye piezas anteriores heredables aunque sean opcionales ([DeviceAssemblyState.cs:103](/D:/RV/Fracture/Assets/01_Scripts/Contracts/DeviceAssemblyState.cs:103)); A puede seguir heredándose. La foto de estado también permite calcular Empuje con A sola. **Estos archivos no demuestran que HUD, reinicio y adaptadores Fusion consuman correctamente ese estado parcial.** Debe verificarse que R completo retire A/B en N1, conserve lo heredado en N2/N3 y que quien entre después de A reciba Empuje sin Gravedad. Catálogos iguales en ambas builds: cambiar `Required` también cambia la firma.

- **Alta — recuperación prometida incorrectamente:** la v2 afirma que las cajas vuelven si se atascan, pero [F5-N1_DISENO.md:96](/D:/RV/Fracture/docs/LevelDesign/F5-N1_DISENO.md:96) especifica que `BodyRecovery` no detecta atascos interiores ni recupera por R corto. Una caja imprescindible puede bloquear el reto. Exigiría acceso para dispararle desde varias caras y ninguna posición interior irrecuperable.

- **Alta — cajas como suelo en Fusion:** pararse cuando “ya está quieta” reduce movimiento, pero no garantiza estabilidad del contacto del cliente. Otro jugador puede empujarla o aplicar gravedad mientras alguien salta. Es un riesgo pendiente de prueba, no un fallo demostrado aquí. Mi criterio para esta entrega: pies sobre apoyos estáticos; cuerpos dinámicos como herramientas.

- **Alta — N3:** atraer una caja no equivale a colocarla y sostenerla encima de otra. La propuesta tampoco establece qué fija la primera ni cómo evita vuelcos. Descartaría el apilamiento obligatorio. La alternativa de Claude sigue teniendo ese riesgo si las cajas forman los peldaños; sería segura cuando los peldaños fueran fijos y los objetos solo despejaran el recorrido.

**Propuestas propias, con una acción distinta por pieza:**

- **N1/A — recorrido de observación:** A visible en un puesto elevado; acceso por escalones anchos, cruce diagonal y descenso corto. Dos cambios de altura y una elección de ruta, sin convertir el primer minuto en cuatro saltos de precisión.
- **N1/B — cambiar el ángulo de tiro:** una caja ocupa un tramo de acceso a una escalera fija. Desde un primer puesto se desplaza hasta un ensanche; desde un segundo ángulo se termina de apartar. El reto es entender dirección y posición, con consecuencia visible, y después recorrer lo liberado.
- **N2 — elevar para liberar:** una caja queda retenida por un reborde bajo; gravedad permite superarlo y empuje sacarla hacia una bandeja amplia, abriendo el acceso a la pasarela del núcleo. El jugador nunca necesita montar la caja.
- **N3 — atraer fuera del paso:** un cuerpo obstruye una rampa fija y otro descansa en una cuna lateral. Cargas opuestas atraen el primero hacia la cuna; un reborde hace útil elevarlo antes. Geometría que admita desplazamiento amplio, sin exigir encaje exacto. Tras recoger viento, conservar el ensayo existente para probar la recompensa.

Las alturas deben comprobarse con ambas cápsulas, espacio para la cabeza y alcance de E: `_jumpHeight: 1.2` no basta para garantizar dificultad ni impedir recoger desde abajo ([PlayerMovementData_Default.asset:18](/D:/RV/Fracture/Assets/_SO/Gameplay/PlayerMovementData_Default.asset:18)).

**QA pendiente:** el prólogo dispone de 45 s y aproxima a las piezas con destino `y=0` ([EquivalenceDevicePrologue.cs:12](/D:/RV/Fracture/Assets/01_Scripts/Contracts/EquivalenceDevicePrologue.cs:12), [línea 61](/D:/RV/Fracture/Assets/01_Scripts/Contracts/EquivalenceDevicePrologue.cs:61)). Hay que adaptar su preparación; teletransportar sirve para preparar equivalencia, pero no valida el recorrido.

Sin archivos modificados ni pruebas ejecutadas. Claude debe conectar geometría y datos equivalentes en Offline/Fusion y observar cada solución en solitario, host y cliente, incluyendo reinicio, entrada tardía y manipulación simultánea.
---

## Postura de Codex sobre la v3 (3-dic, CODEX_EFFORT=high, 56 768 tokens). Texto sin cambios:

**Mi postura: apoyaría una v3 con más acción, pero reduciría N3 y haría que cada pieza plantee una decisión distinta.** Viable antes del 8-dic si reutiliza patrullas y geometría estática; no daría por viable la activación adicional por proximidad sin código.

- **Alcance:** D-042 aprobó dos Centinelas en N1, en Z2/Z3; permite aprovechar soporte multi-instancia, pero no aprueba automáticamente amenazas en Z1. D-053 cambiaría expresamente la zona inicial segura de D-051. D-052 amplía el plazo, mantiene exclusiones y recortes: el orden «N3 → N2 → N1» debe distinguir retos nuevos de sistemas ya comprometidos.

- **Alta — S2 no es reutilizable “tal cual”.** [OfflineNexusComposition.cs:49](/D:/RV/Fracture/Assets/01_Scripts/Composition/OfflineNexusComposition.cs:49) y [NetNexusWorld.cs:92](/D:/RV/Fracture/Assets/01_Scripts/Networking/Fusion/NetNexusWorld.cs:92) subordinan su activación al encuentro NEXUS, su acceso y el cruce de G. Trasladarla a la rampa puede adelantar una defensa obligatoria de D-046; duplicarla exige otra instancia y coordinación. **Mantendría S2 en NEXUS y usaría una patrulla ya activa para el núcleo.** La emboscada nueva también choca con el backlog de D-051.

- **Alta — inicio y entrada tardía:** antes de A no hay herramientas ofensivas; exigir evasión es razonable únicamente con cobertura, lectura clara y retirada posible. Aparición inicial, incorporación tardía y checkpoint necesitan protección espacial frente a una patrulla que puede haberse desplazado. Aparecer lejos de su posición inicial no basta.

- **Alta — derribo junto a la pieza:** conservar lo recogido permite conseguirla mediante una carrera suicida. Si eso completa el objetivo, neutralizar al Centinela sigue siendo opcional. Debe aceptarse como solución o diseñarse un acceso que requiera manipulación; exigir además una neutralización validada sería otra regla de código.

- **Media — NavMesh:** comprobar conexión real entre patrulla, persecución y retorno, especialmente con escaleras y cajas bloqueando pasos. [SentinelController.cs:511](/D:/RV/Fracture/Assets/01_Scripts/AI/SentinelController.cs:511) valida referencias de patrulla, no transitabilidad. Una plataforma inaccesible puede convertir la presión en tiro seguro permanente.

- **Media — neutralización y bloqueo:** un foso poco profundo no garantiza neutralización: se comprueba entrar en un volumen configurado ([SentinelController.cs:235](/D:/RV/Fracture/Assets/01_Scripts/AI/SentinelController.cs:235)). El cuerpo neutralizado continúa bajo física; dejar espacio para que cuerpo y caja no bloqueen escalera, pieza ni recuperación.

- **Alta — Fusion:** probar recogida y derribo simultáneos, manipulación del mismo cuerpo por ambos jugadores y entrada tras A o tras neutralizar al guardia. La autoridad debe resolver permisos, impactos y activación. El soporte multi-instancia no demuestra que estas nuevas disposiciones funcionen en cliente.

**Temporizador:** peor como solución principal para esta entrega. Añade inicio, vencimiento, consecuencia, reinicio, HUD y estado para entrada tardía; además penaliza experimentar con física. Podría resultar más sencillo que ampliar navegación, pero no sustituye el encuentro: puede producir solamente una carrera. Preferiría presión espacial del Centinela; una contrarreloj breve sería una propuesta posterior, con fallo local recuperable.

**Mis alternativas, usando las habilidades disponibles antes de cada recompensa:**

- **A — cruzar y escapar:** patrulla visible, dos cruces cortos separados por cobertura y dos rutas estáticas: corta expuesta o larga con mejores escondites. A concede Empuje; la retirada permite usarlo inmediatamente. Más participación y menos espera pasiva.
- **B — preparar una intercepción:** caja protegida en un lateral, patrulla cruzando una línea de tiro y acceso bloqueado desde otro ángulo. Primero acertar al guardia; después reposicionarse para despejar. No confiaría toda la solución a un único disparo irrecuperable.
- **N2 — escoger cuándo exponerse:** elevar la caja retenida y empujarla desde un segundo puesto mientras el guardia puede rodear la cobertura. Permitir neutralizar primero o despejar bajo persecución: precisión y movimiento, sin necesitar todavía magnetismo.
- **N3 — inmovilizar para preparar:** usar la adhesión magnética existente para ganar una ventana, recolocar el bloque y neutralizar mediante impacto ambiental; también permitir resolver sin adhesión. La ventana temporal ya forma parte de la mecánica. Sin segundo guardia activado ni viento antes de recogerlo.

**Plazo:** N1 como prueba completa el 4-dic; N2/N3 hasta el 6; 7–8 para correcciones y regresión. Preferiría tres retos distintos bien probados a cuatro recogidas custodiadas por el mismo patrón.

Sin archivos modificados ni pruebas ejecutadas; postura basada en las fuentes indicadas y cuatro scripts. Claude debe conectar y verificar recorridos, patrullas y recuperación en Offline, host y cliente.