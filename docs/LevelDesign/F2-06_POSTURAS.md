# F2-06 — Posturas independientes de diseño (D-015)

Cada agente redactó su postura sin ver la del otro (la de Claude se guardó fuera del repositorio hasta recibir la de Codex). La síntesis está en `F2-06_VERTICAL_SLICE.md`.

## Postura de Claude (2026-11-06, escrita antes de leer la de Codex)

**1. Qué le falta para jugarse de principio a fin sin conocerla**
- **Arranque con instrucciones:** al empezar, un aviso central de unos 8 s (o hasta que el jugador se mueva) con el objetivo y los controles: «Activa los 2 estabilizadores y llega a la salida · 1 Empuje · 2 Gravedad · Clic usar · E mantener · R volver». Desaparece solo; el objetivo sigue en la línea superior.
- **Saber adónde ir:** balizas verticales (columnas de luz finas y altas, sin colisión) sobre cada estabilizador y sobre la salida, visibles por encima de muros y plataformas. Naranja = pendiente, verde = activado; la de la salida, roja cerrada y verde abierta. Sin brújula ni flechas de HUD (eso sería F4).
- **Final:** ya existe («Misión completada», tiempo y R). Basta con comprobarlo de principio a fin.
- **Pequeños cierres de escena:** que nada de F1-07 (sandbox) quede en la misión sin función; revisar que la cámara de vista superior no estorbe; que el jugador empiece mirando hacia el laboratorio.

**2. Qué no hacer (es F4)**
Menú principal, pausa, opciones, sonidos, efectos y modelos nuevos, iluminación cuidada, build. Las balizas y el aviso son primitivas y texto, sin assets externos.

**3. Validación «de principio a fin en solitario»**
- Recorrido automático **sin teletransportes** desde el inicio: el arnés camina siguiendo una ruta del NavMesh con W y giro de cámara reales, usa E en los estabilizadores, con el Centinela activo, hasta la victoria. Al menos dos recorridos: uno esquivando al Centinela y otro neutralizándolo (por ejemplo, la solución 3 desde la plataforma, o el foso). Registrar tiempos, derribos y reintentos.
- Prueba manual del usuario: jugar de cero sin la guía y anotar dónde se pierde.
- Consola limpia; regresión de `Sandbox_Laboratorio`.

**4. Reparto**
- Codex (C#): vista del aviso de inicio (temporizada por el reloj de simulación, se oculta al moverse o a los N s, sin consultar servicios por frame) y presentador de baliza que siga el estado de un estabilizador o de la salida (eventos/snapshot, MaterialPropertyBlock).
- Claude (Unity): balizas en la escena, texto del HUD, orientación inicial del jugador, arnés del recorrido completo y evidencias.

**5. Riesgos**
- Balizas demasiado llamativas o que tapen al Centinela: finas, semitransparentes y sin colisión ni sombras.
- El recorrido automático necesita que Unity tenga el foco (teclas simuladas): pedir al usuario que lo deje en primer plano durante la prueba.
- Que la ruta del arnés atraviese la patrulla y el resultado dependa de la suerte: repetir y registrar también los derribos.

## Postura de Codex (2026-11-06, transcripción literal)

Mi postura: F2-06 debe asegurar que un jugador nuevo entienda y complete el recorrido con la información disponible dentro de la escena.

1. **Qué falta asegurar.** Inicio seguro, con la cámara orientada hacia una referencia útil: acceso, cobertura y señal hacia la rampa. Consigna visible: «Activa los dos estabilizadores y llega a la salida norte». Identificar **Oeste / Este / Salida** con rótulos y señales simples, conservando el orden libre. Complementar los colores con texto de estado: pendiente, activado, salida bloqueada o abierta. Reutilizar el HUD existente y hacer evidente que **2/2 abre la compuerta; cruzarla completa la misión**.

   Mostrar controles compactos: WASD, mouse, Shift, Espacio, 1/2, clic y mantener E. Explicar R: 1,5 s al checkpoint; 4 s reinicia todo. Comunicar que el Centinela derriba y que puede evitarse o neutralizarse mediante el entorno, sin imponer una solución. El final existente debe confirmar victoria, tiempo y R para repetir, sin ayudas anteriores superpuestas.

2. **Qué dejar fuera.** Menús, configuración, HUD definitivo, indicadores del compañero, audio, VFX, materiales nuevos, animaciones y build. La señalización textual mínima necesaria para orientarse pertenece a esta integración. Conservar las reglas y soluciones aprobadas; reservar el balance sistemático y la matriz de bloqueos para F2-07.

3. **Cómo validarlo.** Claude/QA inicia `Mision_Laboratorio` desde Play, con 0/2 y el Centinela patrullando. Una persona que desconozca el nivel juega sin instrucciones externas ni guía de soluciones. Recorre físicamente inicio, encuentro, ambos estabilizadores y salida, sin teletransportes del Editor, estados forzados ni R para saltarse trayectos.

   Registrar vídeo continuo, commit, tiempo hasta comprender objetivo y primer destino, tiempo total, dudas y derribos. Como referencia propuesta: orientación en unos 30 segundos y primera victoria en 5–10 minutos; son objetivos de diseño pendientes de medir.

   Éxito: descubre ambos objetivos, los activa, comprende la apertura, cruza y reconoce el final sin intervención. Repetir en orden inverso y con otra resolución del encuentro; incluir un recorrido dejando al Centinela activo. En un pase adicional, comprobar derribo, conservación del progreso y continuación hasta victoria. Pulsar R tras ganar debe restaurar el inicio completo.

4. **Reparto.** Claude coloca orientación inicial, rótulos, señales, textos, elementos del Canvas y referencias; importa scripts y verifica en Unity. Codex interviene únicamente si falta comportamiento C#: ayuda contextual, presentación de estados o limpieza de avisos al ganar/reiniciar, mediante eventos existentes. Si basta configurar elementos actuales, F2-06 puede resolverse sin código nuevo.

5. **Riesgos.** Señales que impongan un orden o revelen una única solución; dependencia exclusiva del color; cajas que obstruyan accesos; sobrecarga de texto; confusión entre las funciones de R. La guía manual enseña soluciones y A.3 conserva una indicación anterior al derribo: seguirla no demuestra orientación autónoma. F2-01..05 aún tienen prueba manual pendiente.

Base comprobada: `b4aac13`. Sin modificaciones ni pruebas en Unity; no consulté `F2-06_POSTURAS.md`.
