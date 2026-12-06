# Prueba manual D-063 (microrrobots, energía, empuje y escalera de N1)

Usa el ZIP indicado en PROGRESO (F5-12.p). Extráelo en una carpeta nueva y abre `Fracture.exe`, primero en 1P (Nueva partida) y después en 2P (dos PC, host y cliente). Para cada punto, anota PASA/FALLA y una captura si falla.

## 1. Emboscada de microrrobots (N1, N2, N3)
| # | Paso | Esperado |
|---|------|----------|
| 1.1 | N1: al empezar, mira hacia el foso (a la derecha). | Tres robots pequeños quietos, con el visor tenue, junto a la pared este del foso. Están dormidos. Era el «Centinela inmóvil» de la captura 3. |
| 1.2 | Sube la escalera de la repisa (Reto_1003) y recoge `Parte_1003` con E. | Aviso «¡Emboscada!». Los tres despiertan, avanzan hacia el pie de la repisa y, al verte de frente, cada uno se detiene y muestra la línea de aviso durante 1,2 s antes de disparar. |
| 1.3 | Mantén Q encarando el rayo. | El escudo bloquea el pulso y gasta una carga. Sin escudo, cada pulso quita 8 de salud. |
| 1.4 | Deja que un microrrobot llegue a tocarte. | No te captura. Solo hace daño con el rayo. |
| 1.5 | Empuja un microrrobot al foso o golpéalo con una caja. | Queda neutralizado (visor negro) y da energía (+20). |
| 1.6 | Repite en N2 (`Parte_2003`) y N3 (`Parte_3003`). | El mismo comportamiento, con 3 robots. |
| 1.7 | 2P: el cliente recoge la parte. | Los dos jugadores ven el aviso y el rayo. El escudo del cliente bloquea. |

## 2. Escalera de N1 (bug del Centinela atascado)
| # | Paso | Esperado |
|---|------|----------|
| 2.1 | Tras despertar la emboscada de N1, quédate en la repisa. | Ningún robot intenta atravesar la repisa ni se queda pegado a la escalera. Se colocan delante (mirador) o te persiguen por los peldaños. |
| 2.2 | Haz que un Centinela te persiga junto a la repisa o la escalera. | Rodea los muros; no se queda trabado. |

## 3. Empuje y golpe de cajón
| # | Paso | Esperado |
|---|------|----------|
| 3.1 | Empuja (1) una caja de 10 kg dos veces seguidas. | Sale despedida, pero el segundo empuje ya no la acelera hasta 12 m/s (tope de 8 m/s). |
| 3.2 | Empuja una caja grande (25 kg) contra un Centinela a 1–2 m. | Llega con más fuerza que antes (4 m/s) y lo neutraliza. |
| 3.3 | Empuja un Centinela normal. | Se desplaza como antes (unos 1,3 m/s); no vuela. |
| 3.4 | Haz flotar (2) una caja o un Centinela y empújalo. | Avanza y se frena en pocos metros; ya no cruza la sala. |

## 4. Energía
| # | Paso | Esperado |
|---|------|----------|
| 4.1 | Gasta energía por debajo de 40 y espera sin usar físicas. | Tras unos 8 s sube muy despacio (unos 7,5 por minuto) y se detiene en 40. |
| 4.2 | Recoge una cápsula. | +25 al instante. Es la forma principal de recargar. |

## 5. Regresión rápida
- N1 → N2 → N3 completos en 1P (jefes, estabilizadores y salidas).
- El rayo de los jefes 1002 sigue igual (aviso de 1,2 s, solo de frente y sin disparar en la sala inicial).

## 6. Resistencia de carrera (D-064)
| # | Paso | Esperado |
|---|------|----------|
| 6.1 | Mantén Shift corriendo en línea recta. | A los ~5 s la barra bajo la mira se vacía, se pone roja y pasas a caminar aunque sigas con Shift. |
| 6.2 | Sigue caminando con Shift pulsado. | No vuelves a correr hasta que la barra recupera ~30 % (unos 5 s caminando). |
| 6.3 | Agótate y quédate completamente quieto. | Tras ~1 s, la barra se llena en unos 4 s (mucho más rápido que caminando). |
| 6.4 | Corre y salta seguido. | Saltar no da carrera gratis: en el aire sigue gastando y no recarga. |
| 6.5 | Con la barra llena. | La barra no se ve. |
| 6.6 | Cae al foso o deja que te neutralicen y reaparece. | Vuelves con la resistencia llena. |
| 6.7 | 2P: el cliente corre hasta agotarse. | Su barra baja igual que en 1P y su avatar pasa a caminar sin tirones visibles. |
