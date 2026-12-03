**Recomiendo cerrar D-053 y reforzar su jugabilidad; el conjunto ampliado de D-058 debe ir al backlog.** Buscar, ensamblar, gastar y recuperar herramientas puede formar un buen bucle, pero cambia progresión, recursos y recuperación a la vez. D-053 aún necesita cerrar su regresión; D-052 permite contenido aprobado hasta el **8-dic**, sin ampliar automáticamente el alcance.

Esta postura sustituye íntegramente mi ronda 1. No he leído la postura de Claude sobre D-058. **O/F** indican coste y riesgo relativos en Offline/Fusion 2P, incluyendo integración y pruebas.

1. **Más rivales y personajes de Tripo.**  
   Son compatibles si se neutralizan mediante el entorno. Una malla disponible no aporta IA, navegación ni encuentros probados. D-048 recortó Anulador/Recolector y D-051 excluyó enemigos nuevos.  
   **O/F:** sustitución visual bajo/medio; conductas o actores adicionales alto/alto. Antes del 8 admitiría únicamente variantes visuales sobre actores existentes, reconocibles y verificadas. No aumentaría cantidades ni añadiría comportamientos.

2. **Escondites y camuflaje.**  
   Encajan con el pilar y con las rutas de D-053. Ahora priorizaría coberturas físicas existentes, interrupción de visión y retirada viable; decoración sin colisión no constituye cobertura.  
   **O/F:** validar recorridos bajo-medio/medio; invisibilidad, agacharse o camuflaje nuevo medio/alto. Estos sistemas van al backlog. Los pases visuales no autorizan cambiar colisiones o navegación.

3. **Puntos de guardado a los que hay que llegar.**  
   Hay dos funciones distintas. Los checkpoints actuales registran la llegada de cada jugador y sirven para reaparecer durante la sesión. El guardado persistente conserva únicamente el último nivel alcanzado: [CampaignProgress.cs:63](/D:/RV/Fracture/Assets/01_Scripts/Missions/CampaignProgress.cs:63). «Continuar» vuelve a su inicio, conforme a D-039 p.5. D-051 conserva piezas tras derribo/checkpoint y reinicia las actuales con R completo.  
   Guardar dentro del nivel es compatible con el pilar, pero amplía ese contrato. Hay que definir qué conserva de objetivos, piezas, enemigos y recursos, y cómo restaura los objetos sin bloqueos. No exige guardar cada movimiento físico: puede restaurar configuraciones seguras.  
   **O/F:** señalar checkpoints existentes bajo/bajo-medio; persistencia interna alto/muy alto, por progreso común, checkpoints individuales y reanudación cooperativa. Antes del 8: claridad de los actuales. Guardado nuevo: backlog.

4. **Un arma por física, con tres partes; inventario.**  
   Las herramientas ambientales respetan el pilar. El diseño actual es un dispositivo común: A concede Empuje, B completa Gravedad y los núcleos posteriores añaden Magnetismo/Viento; las habilidades anteriores se heredan. Véase [DeviceAssemblyData.cs:49](/D:/RV/Fracture/Assets/01_Scripts/Gameplay/DeviceAssemblyData.cs:49).  
   Tres piezas por arma no son solo cambiar una cantidad: D-053/B exige Empuje antes de obtener Gravedad. Además, hay cuatro físicas y tres niveles; fabricar cuatro armas completas supondría doce piezas, si cada una requiere tres. El ensamblaje actual se resuelve por nivel, sin recetas independientes.  
   **O/F:** alto/muy alto: dependencias, propiedad, equipamiento, HUD, herencia y reinicios. Backlog. Antes del 8 conservaría el dispositivo y sus emisores diferenciados. Un inventario independiente también queda fuera.

5. **Carga agotable y búsqueda de recargas.**  
   Compatible con el pilar; aporta decisiones. Los enfriamientos actuales y los cupos magnéticos simultáneos **no equivalen a energía consumible**: el uso acumulado sigue siendo ilimitado.  
   Requiere controlar todos los caminos de activación, cobrar una sola vez por acción aceptada y definir recursos tras derribo, checkpoint, R y Continuar. En Fusion, el host valida gasto y recogida; ambos jugadores deben recibir el estado correcto.  
   **O/F:** medio-alto/alto. Backlog. Recomiendo recargas accesibles sin la habilidad agotada y una recuperación mínima garantizada. Neutralizar ambientalmente puede dar una bonificación; no debe ser la única fuente. Destruir objetos añade destrucción, recompensas y restauración nuevas.

6. **Granada de emergencia con dos de tres piezas.**  
   Puede tener función propia sin daño directo: por ejemplo, un **pulso radial sobre objetos manipulables que despeje una retirada**. La explosión no debe quitar salud ni neutralizar automáticamente enemigos.  
   D-051 no incluye recetas ni lanzamiento del dispositivo. Hay que decidir si fabricar la granada retrasa el arma, qué ocurre con las piezas empleadas y cómo se evita perder una habilidad necesaria para alcanzar la tercera. Recuperar un checkpoint tampoco debe duplicar granadas.  
   **O/F:** alto/muy alto: receta, lanzamiento, efecto físico, uso único, concurrencia y recuperación. Backlog. No la añadiría como excepción apresurada al sistema actual.

7. **Piezas recuperables que reaparecen en otra posición.**  
   Compatible con el pilar, pero cambia directamente D-051/D-053. Hoy una pieza aceptada no se vuelve a recoger: [DeviceAssemblyRules.cs:39](/D:/RV/Fracture/Assets/01_Scripts/Gameplay/DeviceAssemblyRules.cs:39) rechaza duplicados; R completo restaura las del nivel actual.  
   Hace falta distinguir pieza disponible, ensamblada, desplegada y recuperable. Sin esa regla, pueden multiplicarse granadas o desaparecer permisos imprescindibles. Recomiendo posiciones alternativas predefinidas, alcanzables y validadas; en Fusion las elige el host y las replica. Ni derribarse ni reconectarse debe generar copias.  
   **O/F:** medio-alto/alto, mayor al combinarlo con recetas y guardado. Backlog. Debe conservarse una ruta de recuperación sin consumir el recurso que falta.

8. **Vida, retroceso considerable y game over.**  
   La salud del jugador es compatible con el pilar. Sustituye, sin embargo, el derribo sin barra de D-011 y afecta la conservación de piezas y progreso.  
   **O/F:** alto/muy alto: daño por contacto, invulnerabilidad, muerte simultánea, vidas personales/comunes y reaparición. Volver a N1 requiere decidir si borra o conserva Continuar. Backlog. Para esta entrega mantendría derribo, checkpoints y recuperación actuales.

9. **Arma inicial de balas con daño leve.**  
   Quitar salud al enemigo contradice el pilar, aunque el daño sea pequeño. Propongo presentación de disparo cinético que actúe sobre cuerpos autorizados; neutralización por impacto ambiental o caída.  
   **O/F:** presentación del Empuje bajo/bajo-medio; balística nueva medio/alto. Antes del 8, únicamente presentación tras obtener A: darla desde el inicio invalida el reto sin arma de D-053/A.

10. **Jefe por nivel que entregue habilidades.**  
    Compatible si es ambiental, pero entregar Magnetismo al final de N2 o Viento al final de N3 bloquearía encuentros anteriores que los requieren.  
    **O/F:** alto/muy alto. Backlog. Conservaría recompensas por retos, los desbloqueos actuales y NEXUS como jefe final con dos fases.

11. **Dificultad creciente.**  
    Sí, mediante encuentros y datos existentes: observar y empujar en N1; combinar Gravedad/Magnetismo en N2; Viento, combinación y NEXUS en N3.  
    **O/F:** bajo-medio/medio. Antes del 8, ajustes pequeños y observados, manteniendo soluciones en solitario. No endurecer simultáneamente enemigos, recursos y checkpoints.

**Paquete recomendado, por prioridad:**

- Cerrar D-053: permisos, recogidas, barrera obligatoria de N1/B, reinicios, concurrencia y entrada tardía.
- Validar coberturas, retirada, claridad de checkpoints y dificultad con reglas actuales.
- Admitir pulido visual solo si alcanza revisión y regresión.
- Después del 10-dic: definir guardado/recuperación; prototipar energía; después armas y recetas, granada y recuperación de piezas. Salud/game over y enemigos nuevos, en bloques posteriores.

**No tocaría:** las composiciones Offline/Fusion de D-041, la recuperación con R, conservación actual de piezas tras derribo, cuatro habilidades, combinación obligatoria de N2, C3, NEXUS/desenlace, respaldo del MVP ni tiempo de pruebas.

**Preguntas al usuario:**

- ¿Aceptas mantener todas las herramientas sin daño directo?
- ¿El guardado debe permitir cerrar y continuar dentro del nivel? ¿Basta con que llegue un compañero?
- ¿Las armas anteriores se conservan? ¿N1 contiene dos armas de tres piezas?
- ¿La energía será personal o común?
- ¿La granada emplea temporalmente las mismas piezas y retrasa el arma? ¿Cuándo reaparecen?
- ¿Game over vuelve al último guardado o borra la campaña?

Lectura y revisión estática sobre `46222c7`. Sin archivos modificados ni pruebas nuevas en Unity.