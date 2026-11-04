# F2-03 — Posturas independientes de Claude y Codex (D-015)

Transcripción literal de las dos opiniones escritas por separado el 2026-11-03, antes de decidir el diseño y D-023. Ninguna leyó la otra.

---

# Postura de Claude (escrita antes de leer la de Codex) — F2-03 y B-1

## B-1: componente vertical del empuje
**Recomiendo descartar solo la componente hacia abajo** (y = max(0, y)) **y renormalizar**:
- Apuntar a una caja en el suelo es lo natural en un FPS; hoy el empuje «no hace nada» (0,02 m), lo que ya confundió al usuario en F1 con la caja grande.
- Con el cambio: 10 kg sale a 8 m/s y desliza ~5 m; 25 kg ~0,9 m; 60 kg ~0,15 m (sigue necesitando gravedad, como el Centinela de 60 kg). El peso sigue importando.
- Se conserva el empuje hacia arriba (apuntar alto levanta) y la combinación gravedad + empuje sigue siendo más potente (sin rozamiento).
- Riesgos: renormalizar da todo el impulso en horizontal aunque se apunte muy abajo (empujar casi a los pies) → aceptable, el impulso está acotado por 80 N·s y 12 m/s. Cajas apiladas: empujar la de arriba hacia abajo ya no la hunde en la de abajo (mejor). Red: es una transformación determinista de la dirección en la autoridad, sin efecto en la réplica.
- Cambia una recomendación previa de F1-03 → nueva entrada en DECISIONES con las dos posturas.

## Encuentro (F2-03)
- **Escena nueva** `00_Scenes/Mision_Laboratorio.unity` (copia del laboratorio), para no romper `Sandbox_Laboratorio`, que es el banco de pruebas de F1-07/F2-01/F2-02. F2-04/F2-05/F2-06 trabajan sobre la escena de misión.
- El jugador entra por el sur; el objetivo (F2-04) queda al norte. El Centinela patrulla un circuito que pasa **junto al foso** y **bajo el borde de Plataforma_Oeste**.
- Soluciones ambientales (sin guion: ningún disparador, solo física):
  1. **Foso:** gravedad al Centinela + empuje hacia el foso cuando pasa por su borde.
  2. **Impacto desde el suelo:** empujar una caja de 10 kg contra el Centinela (requiere B-1) o lanzarla flotando.
  3. **Caída de caja desde la plataforma:** cajas ligeras en el borde de Plataforma_Oeste, sobre su ruta; empujarlas cuando pasa por debajo (≈ 2 m de caída → ≈ 5–6 m/s × 10 kg ≥ 40 N·s).
  4. (No neutralizar) **sigilo:** cobertura con el muro y las cajas para pasar sin ser visto. No cuenta como una de las dos, pero el encuentro no debe obligar a neutralizar.
- Verificación: cada solución reproducida al menos una vez en Play por Claude y por el usuario en la prueba manual.

---

# Postura de Codex (revisión en solo lectura, apartado 2)

**(a) Recomiendo descartar la componente descendente y renormalizar**, conservando íntegra la dirección cuando apunta horizontalmente o hacia arriba. Revisaría así mi recomendación de F1-03 ante la evidencia actual: apuntar normalmente a una caja del suelo debería producir un desplazamiento útil y previsible.

| Alternativa | Ventaja | Coste |
|---|---|---|
| Conservar toda la vertical | Mayor control espacial; permite presionar o lanzar objetos hacia abajo | El apuntado habitual puede gastar el empuje contra el suelo |
| Descartar descenso, renormalizar | Impulso horizontal consistente desde la altura de los ojos | Elimina el empuje descendente y aumenta la componente horizontal respecto al comportamiento actual |
| Descartar descenso, sin renormalizar | Conserva la componente horizontal original | La potencia sigue dependiendo mucho del ángulo; mirar casi verticalmente produce poco movimiento |

Precauciones concretas:

- **Cajas apiladas:** la superior podrá deslizarse lateralmente sin recibir presión adicional hacia abajo. Debe probarse que no salga despedida de manera excesiva.
- **Empuje ascendente:** conservarlo permite lanzar desde posiciones bajas o aprovechar desniveles. Se pierde la posibilidad de acelerar deliberadamente una caída.
- **Dirección casi vertical hacia abajo:** tratar el vector resultante casi nulo explícitamente; no inventar una dirección horizontal.
- **Apuntado:** mantener el raycast original y transformar únicamente la dirección física del impulso, para que la retícula siga seleccionando el objeto correcto.
- **Coop y red:** el host realiza la transformación y aplica cada comando una sola vez, manteniendo el límite de 12 m/s incluso con empujes simultáneos.
- **Balance:** esto no elimina el rozamiento ni garantiza resolver B-1. Una caja de 60 kg continúa recibiendo solo **1,33 m/s** por empuje desde reposo; gravedad conserva utilidad para transportar peso y recorrer distancias.

Antes de aprobar el cambio, compararía suelo, pila y objeto flotando con idénticas posiciones y apuntado. Es una modificación visible de la habilidad que debe decidirse expresamente.

**(b) Propongo un encuentro alrededor del borde sur del foso**, con el muro bajo como cobertura y espacio lateral para colocarse respecto a la patrulla norte–centro:

1. **Impacto con objeto:** una caja de 10 kg accesible cerca del muro. El jugador puede elevarla y lanzarla contra el Centinela; necesita al menos **4 m/s normales al contacto** para alcanzar 40 N·s. La rampa y Plataforma_Oeste ofrecen otra posición para preparar o dirigir el lanzamiento.
2. **Caída al foso:** atraer al Centinela cerca de un borde, rodearlo y combinar gravedad con empuje hacia el hueco. Situaría oportunidades a aproximadamente 1–2 m del borde, sujetas a prueba, para que un solo jugador pueda completar la secuencia.

Son resultados ambientales distintos: **Impact** y **Fall**. No exigiría activar disparadores, una caja concreta ni una secuencia de patrulla exacta. Plataforma_Este quedaría como espacio opcional hasta disponer de acceso probado.

Crearía **una escena de misión en `Assets/00_Scenes/`, partiendo de una copia del laboratorio**. Mantendría `Sandbox_Laboratorio` para regresiones y balance. Claude debe conservar las conexiones existentes y preparar la colocación del encuentro en el Editor.

F2-03 solo quedaría validado después de completar ambas soluciones desde el mismo estado inicial, en solitario y con variaciones de posición o momento, registrando causa y evento. En coop, repartir gravedad y empuje debe facilitar esas mismas soluciones.
