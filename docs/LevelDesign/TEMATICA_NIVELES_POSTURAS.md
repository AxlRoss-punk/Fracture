# Temática visual por nivel — posturas (propuesta; sin implementar)

Pregunta del usuario (2026-11-20): ¿cada nivel tendrá una puesta en escena y una temática distintas, acordes a su física?
Estado: **propuesta pendiente de aprobación**. No cambia reglas, alcance ni datos de juego; solo dirección visual.

## Base del GDD v1.0
- §3: centro de investigación del futuro cercano; un experimento fallido abre fracturas dimensionales; NEXUS es la IA hostil.
- §4 (visión de cinco niveles): laboratorio parcialmente destruido → instalaciones gravitacionales → … → centro de NEXUS.
- §9: «las alteraciones físicas deben tener señales visuales claras sin saturar la pantalla».
- §11: ciencia ficción seria y estilizada, sin hiperrealismo; paleta de negros, grises, azul eléctrico y violeta, con colores de alerta para los peligros.
- D-039: los niveles comprometidos son N1 (empuje), N2 (magnetismo + gravedad) y N3 (viento + NEXUS). D-037: el modelado en Blender lo hace Codex.

## Postura de Claude
**Sí: un mismo complejo con tres zonas que se distinguen por su física.** La paleta base del GDD es común a los tres niveles. Cada nivel añade **un color de acento propio** y **un lenguaje de formas** que anticipa su mecánica, sin crear un estilo nuevo por nivel.

| Nivel | Escenario | Acento y luz | Formas y utilería que «enseñan» la física | Señal de la habilidad |
|---|---|---|---|---|
| N1 «El Experimento» | Laboratorio de pruebas dañado: banco de ensayo, paneles caídos, cristal roto | Azul eléctrico frío; luz de emergencia ámbar intermitente | Cajas de carga con marcas de masa (10/25/60 kg) y rieles de deslizamiento en el suelo: «esto se puede empujar» | Onda azul de empuje; huella breve sobre la caja |
| N2 «Campo Magnético» | Sala de bobinas e imanes industriales; pasarelas metálicas | Violeta sobre acero oscuro; zonas polarizadas con bandas | Bobinas, raíles magnéticos, placas con polaridad (+/−) y piezas metálicas mates frente a no metálicas: se ve qué responde al imán | Líneas de campo violeta tenues entre emisor y pieza; las piezas afectadas, con borde violeta |
| N3 «Acceso al Núcleo» | Conductos de ventilación y núcleo de NEXUS; espacio vertical | Blanco frío y cian; rojo de alerta en las fases de NEXUS | Turbinas, rejillas, cintas y polvo en suspensión que muestran la dirección del viento antes de usarla | Partículas finas en la dirección de la corriente; el núcleo se ilumina según la fase |

Criterios que propone Claude:
1. **Legibilidad antes que decoración** (GDD §9): cada nivel tiene una sola señal principal por habilidad, y los peligros siempre usan el color de alerta común.
2. **Las mismas reglas en 1P y 2P** (D-041): la escenografía es presentación local y no se sincroniza en red. Solo las señales que ya tienen estado (objetivos, NEXUS) usan los eventos existentes.
3. **Coste acotado antes de la congelación del 3 de diciembre:** se trabaja con materiales, luces, posprocesado por nivel (Volume), calcomanías y utilería modular reutilizable. Los modelos únicos son mínimos: el banco de ensayo, las bobinas y la turbina/núcleo.
4. **Orden de trabajo:** primero pasa la jugabilidad (QA de N1/N2) y después se hace el pase visual por nivel. Sigue la referencia de evidencia del proyecto: el QA no depende del arte.

Riesgos: un exceso de partículas o de posprocesado puede bajar el FPS (T12b/c sigue pendiente) y esconder las señales; también hay un riesgo de alcance si se piden modelos únicos.

## Postura de Codex
(2026-11-20, `CODEX_EFFORT=medium`, 29 034 tokens; transcrita sin editar)

Mi postura: **sí, tres zonas reconocibles del mismo complejo, cuya puesta en escena explique la física disponible**. La base citada del GDD respalda esa continuidad y la progresión hacia NEXUS; no exige tres estilos artísticos independientes.

Coincido con Claude en reutilizar arquitectura, mantener la paleta común y priorizar legibilidad. Discrepo en estos puntos:

- **El acento del nivel no debe identificar la habilidad.** Gravedad y las demás mecánicas conservan sus señales entre niveles. En N2 deben distinguirse gravedad, magnetismo y peligro mediante forma, movimiento e iconos, además del color. Violeta ambiental y borde violeta interactivo pueden confundirse.
- **La decoración puede prometer reglas inexistentes.** Marcas de 10/25/60 kg solo si representan masas reales; rieles, si existe movimiento restringido; signos ±, si hay polaridades implementadas. El aspecto metálico tampoco basta para identificar objetos manipulables.
- **“La escenografía no se sincroniza” necesita una condición:** solo lo puramente visual puede ser local. Todo elemento móvil con colisión o influencia jugable debe respetar la autoridad del host; sus señales deben reflejar el estado compartido.
- **QA previa al arte es una puerta de entrada, no la validación final.** Tras el pase visual hace falta comprobar otra vez lectura, colisiones y rendimiento en 1P y 2P.

Haría en Blender, bajo D-037, **una bobina modular reutilizable y una carcasa reconocible para NEXUS**. El banco de N1 saldría del kit común; turbinas y rejillas compartirían módulos. Evitaría maquinaria exclusiva por sala, cristal fracturado con física, destrucción adicional y cintas simuladas. El viento debe señalar su efecto sobre objetos sin sugerir que también desplaza jugadores.

Con congelación el **3 de diciembre**, D-037 asigna responsable, pero no elimina el coste de modelado, importación, colisionadores y revisión. Acotaría primero esos dos modelos; cualquier ampliación dependería del margen comprobado. Usaría iluminación mayormente horneada, emisivos y partículas escasas, sin volúmenes ni transparencias costosos como requisito de identidad.

Sin archivos modificados; propuesta pendiente de aprobación y validación en Unity.

## Síntesis para decidir (Claude)
Hay acuerdo en lo principal: un mismo complejo, tres zonas, la paleta común y la legibilidad primero. Claude **acepta las correcciones de Codex**:
1. El acento de cada nivel es ambiental. Cada habilidad mantiene su propia señal en todos los niveles, y en N2 se distingue también por forma, movimiento e icono.
2. La decoración solo muestra reglas reales: masas que existan, y nada de rieles ni de polaridad ± mientras no estén implementados.
3. Solo lo puramente visual es local; lo que tiene colisión o efecto jugable sigue la autoridad del host.
4. Tras el pase visual se repite la QA de lectura, colisiones y FPS en 1P y 2P.
5. Alcance: solo dos modelos únicos, una bobina modular y la carcasa de NEXUS. Luz mayormente horneada, emisivos y pocas partículas.


## Decisión del usuario
_Pendiente._ Si se aprueba, se crea un ID de pase visual por nivel en el checklist F5 (después de la QA de cada nivel) y se reparte entre Codex (Blender, D-037) y Claude (Editor).
