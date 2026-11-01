# MVP — ESPECIFICACIÓN OPERATIVA

**Estado:** diseñado; aún no implementado ni ejecutado.

## Propósito
Validar «Disparas al mundo, no al enemigo», con una misión corta en FPS 3D, jugable en PC **sin conexión por 1 persona** y online **en cooperación de 2 jugadores**.

## Escena vertical slice
Laboratorio experimental pequeño montado con primitivas Unity (sin necesidad de comprar assets). Dos plataformas, 3–5 objetos manipulables, un área de caída controlada y rutas alternativas. **Una misión:** recuperar/activar dos estabilizadores y llegar a la salida.

## Mecánicas de MVP
- FPS: WASD, mouse, salto, correr, selección de habilidad, interacción.
- Empuje cinético: raycast sobre objetos permitidos, aplica fuerza con enfriamiento y límites.
- Gravedad: anula/reduce temporalmente gravedad de un rigidbody o zona pequeña, restaura estado.
- Un Centinela: patrulla, detecta y persigue, puede ser neutralizado con caída/colisión ambiental; no necesita armas de daño directo.
- Objetivos y victoria: interactuar con dos estabilizadores; checkpoint o reinicio si se pierde un objeto necesario.
- Pantalla inicial: Solo / Crear sesión / Unirse / Salir. HUD: retícula, habilidad seleccionada, recarga y objetivo.
- Multiplayer: Photon Fusion 2 con topología **Host Mode candidata**, confirmada después del diagnóstico; jugador host con autoridad sobre elementos compartidos; IA, objetivos y objetos sincronizados.

## Restricciones
- Diseñar todas las interacciones obligatorias para ser completables con 1 persona.
- En 2 personas, las combinaciones simultáneas facilitan las acciones, sin exigir exclusivamente dos jugadores.
- No añadir los modos Fácil/Medio/Infernal ni soporte 4 jugadores al MVP/GDD oficial.
- No construir ahora cinco niveles ni los cuatro poderes: eso corresponde a F5.
- Ningún sistema físico debe alterar indiscriminadamente toda la escena; objetos interactuables limitados por capa/componente.

## Criterios de aceptación (deben demostrarse)
1. Se inicia una partida solo y se completa la misión desde el menú hasta la pantalla final.
2. Personaje FPS puede caminar, mirar, saltar e interactuar sin errores bloqueantes.
3. Empuje y gravedad funcionan en al menos tres objetos interactivos.
4. Enemigo puede neutralizarse indirectamente y no requiere daño directo.
5. El mismo obstáculo permite al menos dos soluciones verificadas.
6. Dos instancias clientes se conectan, cada una controla su propio avatar y comparten misión.
7. El resultado de empuje/gravedad, IA y objetivos coincide en ambos clientes.
8. Reiniciar el objetivo no produce estado imposible o juego bloqueado.
9. Build Windows puede iniciarse y completar el flujo con una guía breve.
10. Cada criterio registra: fecha, prueba real, evidencia y archivo/commit.

## Pruebas prácticas
- Solo: mover caja, neutralizar Centinela y activar 2 estabilizadores.
- Coop: jugador A empuja mientras jugador B altera gravedad; verificar autoridad sin doble fuerza.
- Red: probar dos instancias, conexión y desconexión de cliente, reintento y victoria sincronizada.
- Robustez: caja expulsada del mapa y recuperación; activar poderes fuera de alcance o durante cooldown.
- Calidad: consola sin errores bloqueantes; FPS a medir en equipo real, no inventar cifras.

## Entregables que Claude debe generar durante la implementación
Proyecto Unity compilable, scene sandbox, scripts C# organizados, instrucciones de arranque, build Windows si herramientas disponibles, pruebas, checklist actualizado, progreso y registro de decisiones.
