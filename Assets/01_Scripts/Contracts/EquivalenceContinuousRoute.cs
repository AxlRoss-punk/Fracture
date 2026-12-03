using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.QA
{
    /// <summary>Recorrido T1 por suelo y puertas de N1. Solo calcula intención; no mueve cuerpos.
    /// Los segundos originales de cada etapa empiezan al llegar, con esperas acotadas aparte.</summary>
    public sealed class EquivalenceContinuousRoute
    {
        public const double TravelLimit = 12;
        // Espera QA en el refugio, anterior a C1. Cubre dos vueltas nominales de S3;
        // no cambia la velocidad, percepción ni los tiempos de espera del Centinela.
        public const double C1DepartureLimit = 32;

        /// <summary>Sincroniza la salida con la fase observada en q456_c9, al terminar el
        /// prólogo: S3 sube por el lateral este hacia (5,15). La posición sola también
        /// coincidiría al regresar o parado en una esquina. Nunca mueve/reinicia la IA.</summary>
        public static bool C1DepartureWindow(Vector3 position, Vector3 forward, Vector3 velocity, SentinelState state)
        {
            if (state != SentinelState.Patrol || !float.IsFinite(position.x) || !float.IsFinite(position.y)
                || !float.IsFinite(position.z) || !float.IsFinite(forward.x) || !float.IsFinite(forward.y)
                || !float.IsFinite(forward.z) || !float.IsFinite(velocity.x) || !float.IsFinite(velocity.y)
                || !float.IsFinite(velocity.z)) return false;
            forward.y = velocity.y = 0;
            return Mathf.Abs(position.x - 5) <= .05f && Mathf.Abs(position.y) <= .2f
                && position.z >= 14.55f && position.z <= 14.75f
                && forward.normalized.z > .99f && velocity.z > .1f && velocity.normalized.z > .99f;
        }
        // El tiro de S1 debe contactar antes de que la caja apoyada pierda momento/empiece a volcar.
        // Es una ventana del guion QA, no un cambio de fuerza, fricción ni umbral del Centinela.
        public const float ImpactFlightLimit = .25f;
        public const float ImpactContactMargin = .3f;
        /// <summary>La caja debe salir completamente del estrechamiento hacia el ensanche norte.
        /// Medida del paso QA de N1; no es un umbral de habilidad ni de impacto.</summary>
        public static bool C3Cleared(Bounds box)
            => float.IsFinite(box.min.z + box.max.z + box.center.x + box.min.y)
                && box.min.z > 44.8f && box.max.z < 48.75f
                && Mathf.Abs(box.center.x) < 6 && box.min.y >= -.1f;

        /// <summary>Esperar al sur del paso este antes de cruzar la línea z=47.
        /// S2 debe estar en la fila norte y alejarse al oeste: la distancia sola también abre
        /// en la fila sur y deja a S2 regresar mientras el operador rodea el pedestal.
        /// observationAge permite comprobar snapshots retrasados; no es reloj de patrulla.
        /// Es una autorización de salida, no inmunidad: Chase/Search y derribo son fallos reales.</summary>
        public static bool S2CrossingWindow(Vector3 sentinel, Vector3 velocity, SentinelState state, float observationAge = 0)
        {
            if (!float.IsFinite(sentinel.x + sentinel.y + sentinel.z + velocity.x + velocity.y + velocity.z + observationAge)
                || observationAge < 0) return false;
            if (state == SentinelState.Neutralized) return true;
            if (state != SentinelState.Patrol) return false;
            sentinel.y = velocity.y = 0;
            Vector3 observed = sentinel + velocity * observationAge;
            return observed.z >= 51.2f && observed.z <= 51.8f
                && observed.x >= 5f && observed.x <= 5.5f
                && velocity.sqrMagnitude > .01f && velocity.normalized.x < -.9f;
        }

        public static bool S2Detected(SentinelState state) => state == SentinelState.Chase || state == SentinelState.Search;
        // Once llegadas, salida con S3, aproximación a S1 y cruce de S2. No es balance.
        public const double ExtraBudget = 11 * TravelLimit + C1DepartureLimit + EquivalenceSequence.SentinelWaitLimit + 21;
        private int _stage = -1, _waypoint;
        private Vector3[] _route;
        private double _settledSince = double.NaN;
        public Vector3 Destination => _route[_waypoint];
        public int Waypoint => _waypoint;
        public bool Jump { get; private set; }

        public static Vector3[] Waypoints(string stage)
        {
            switch (stage)
            {
                // Rodear Pantalla_Centro por el oeste y apuntar al norte desde el hueco entre pantalla y umbral.
                case "C1": return new[] { new Vector3(-2.6f, 0, 7.5f), new Vector3(-2.6f, 0, 9.8f), EquivalenceSequence.FirstBoxFeet };
                // D-053: el acceso oeste cruza SalaB y un umbral. Saltar el umbral central
                // por entrada normal, apoyar sobre él y salir al norte antes de ir al portal oeste.
                case "rodeo_Z1": return new[] { new Vector3(0, 0, 9.8f), new Vector3(0, .9f, 10.9f),
                    new Vector3(0, 0, 13.4f), new Vector3(-9.75f, 0, 13.4f), new Vector3(-9.75f, 0, 16) };
                // Pasar al sur de Pantalla_Z2 (empieza en z=20.5).
                case "Z2": return new[] { new Vector3(-9.75f, 0, 19) };
                // La aproximación expuesta pertenece al tiro, no a los cuatro segundos de Z2.
                // Rodear el extremo oeste y pasar al carril al NORTE del muro (z máximo 22,3).
                // Entre muro y caja (z mínimo 23,5), z=22,9 deja 0,60 m a cada sólido:
                // caben ambas cápsulas con el margen existente. C3 está en x=-0,25;
                // AimPoint dirige el tiro hacia la desviación oeste observada de S1.
                case "C2_impacto": return new[] { new Vector3(-1.7f, 0, 19), new Vector3(-1.7f, 0, 22.9f), new Vector3(-.25f, 0, 22.9f) };
                // Deshacer el acceso antes de volver al sur: la diagonal directa corta el muro.
                case "rodeo_Z2": return new[] { new Vector3(-1.7f, 0, 22.9f), new Vector3(-1.7f, 0, 19), new Vector3(-9.75f, 0, 19), new Vector3(-9.75f, 0, 34) };
                case "A": return new[] { new Vector3(-6, 0, 34) };
                // El volumen CP1 cubre el ancho del nivel. Se cruza por el portal central,
                // sin intentar subir diagonalmente el bloque Refugio_CP1 de un metro.
                case "CP1": return new[] { new Vector3(-7.5f, 0, 34), new Vector3(-7.5f, 0, 36.5f), new Vector3(0, 0, 36.5f), new Vector3(0, 0, 41) };
                case "C3": return new[] { new Vector3(0, 0, 41) };
                // C3 queda en el ensanche; no volver a empujar ni caminar contra la caja detenida.
                // El rodeo este llega al sur de la patrulla; B espera aquí antes de cruzar z=47.
                case "rodeo_Z3": return new[] { new Vector3(8.25f, 0, 41), new Vector3(8.25f, 0, 43) };
                // Entrar a B por el norte sin atravesar su pedestal ni seguir la fila de S2.
                case "B": return new[] { new Vector3(8.25f, 0, 52.8f), new Vector3(0, 0, 52.8f), new Vector3(0, 0, 50.8f) };
                case "salida": return new[] { new Vector3(0, 0, 54.8f) };
                default: throw new ArgumentException("Etapa fuera de T1 continuo", nameof(stage));
            }
        }

        /// <summary>La llegada final exige altura y 0,25 s asentado. Repetir el mismo tick es inocuo.</summary>
        public bool Observe(int index, string stage, Vector3 feet, in SimulationStep step)
        {
            if (_stage != index)
            {
                _stage = index; _waypoint = 0; _route = Waypoints(stage); _settledSince = double.NaN;
            }
            Vector3 delta = Destination - feet;
            // C1 puede dejar Caja_02 bajo el punto (0,0,13.4). Es un paso de tránsito:
            // permitir salir al oeste desde encima evita detenerse esperando un suelo ocupado.
            // 1,8 m cubren la diagonal del cubo de 1 m y la piel de ambas cápsulas.
            // Solo aquí: el umbral, los demás apoyos y la llegada final conservan su altura.
            while (_waypoint < _route.Length - 1 && Horizontal(delta) <= .12f
                && (Math.Abs(delta.y) <= .18f || (stage == "rodeo_Z1" && _waypoint == 2 && feet.y >= 0 && feet.y <= 1.8f)))
                delta = _route[++_waypoint] - feet;
            // Mantener el botón al despegar evita depender del poll de entrada de Fusion.
            // Al ganar altura se suelta; nunca genera un segundo flanco mientras permanece pulsado.
            Jump = stage == "rodeo_Z1" && _waypoint == 1 && feet.y < .3f;
            bool arrived = _waypoint == _route.Length - 1 && Horizontal(delta) <= .08f && Math.Abs(delta.y) <= .18f;
            if (!arrived) _settledSince = double.NaN;
            else if (double.IsNaN(_settledSince)) _settledSince = step.Time;
            return arrived && step.Time - _settledSince + 1e-7 >= .25;
        }

        public static float Horizontal(Vector3 delta) => new Vector2(delta.x, delta.z).magnitude;

        /// <summary>Identidad de sesión, no etiqueta C1..C5 del catálogo. Una caja delante,
        /// geometría o un rayo sin resultado nunca autorizan el flanco de C3 en autoridad.
        /// El cliente no tiene identidad física fiable en sus proxies: solo espera a S2;
        /// la selección y aceptación de la habilidad siguen resolviéndose en el host.</summary>
        public static bool C3AimReady(EntityId expected, EntityId hit, bool visible, bool settled, bool authority = true)
            => !authority || (expected.IsValid && hit == expected && visible && settled);

        public static bool C3NeedsApproach(EntityId expected, EntityId hit, bool visible, bool authority = true)
            => authority && expected.IsValid && (!visible || hit != expected);

        /// <summary>Ventana QA del empuje de C3: S2 fuera del corredor de la caja y del
        /// ensanche inmediato. Solo pose observada; no presupone una fase por el reloj.
        /// Los bordes pertenecen al corredor para no autorizar un contacto tangente.</summary>
        public static bool S2OutsideC3Corridor(Vector3 position)
            => float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z)
                && (Mathf.Abs(position.x) > 2 || position.z < 44 || position.z > 49);

        // Paso de aproximación del guion si la línea desde z=41 está tapada. Sigue al sur
        // de la caja natural (borde z=44); no altera ningún cuerpo ni el plan Teleport.
        public static Vector3 C3Approach => new Vector3(0, 0, 42.5f);

        // El empuje sigue la mirada (D-023 aplana solo la componente descendente).
        public static Vector3 AimPoint(string stage, Bounds box, Vector3? eye = null)
            // fix9d: S1 evita la caja hacia el oeste (vx≈-0,8), no sigue x=0.
            // Apuntar dentro de la cara sur, hacia su extremo oeste, dirige el impulso
            // al cruce real. Se conservan vuelo, margen y pose de llegada del guion.
            => stage == "C2_impacto"
                ? box.center + new Vector3(-box.extents.x * .875f, 0, -box.extents.z)
                // El paso de C3 deja solo 30 cm a cada lado. La deriva de llegada (incluso
                // submilimétrica) no debe añadir componente lateral al impulso: el roce
                // asimétrico hace girar la caja y devuelve su AABB al paso tras el rebote.
                // Apuntar en el mismo meridiano del ojo mantiene el empuje hacia el norte.
                : stage == "C3" && eye.HasValue ? new Vector3(eye.Value.x, box.center.y, box.center.z)
                // El centro bajo de C1 queda oculto por el umbral de 0,9 m. Su cara superior
                // sigue visible, sin modificar alcance ni dirección horizontal del empuje.
                : stage == "C1" ? box.center + Vector3.up * box.extents.y * .5f
                : box.center;

        /// <summary>Abortar antes de entrar en alcance, incluyendo el tiempo pendiente de tiro
        /// y un paso de consumo. No altera el alcance ni la velocidad de la IA.</summary>
        public static bool ImpactUnavailable(Vector3 sentinel, Vector3 velocity, SentinelState state,
            Vector3 feet, float catchDistance, float pendingShot, float deltaTime)
        {
            if (state != SentinelState.Chase) return false;
            Vector3 offset = sentinel - feet; offset.y = velocity.y = 0;
            float horizon = Mathf.Max(0, pendingShot) + deltaTime * 2;
            float time = velocity.sqrMagnitude > .001f
                ? Mathf.Clamp(-Vector3.Dot(offset, velocity) / velocity.sqrMagnitude, 0, horizon) : 0;
            return (offset + velocity * time).magnitude <= catchDistance;
        }
        // S1 se aleja por el lado este. Hay tiempo para rodear el extremo sur de la pantalla
        // y detenerse antes de que vuelva por x=0. Después puede detectar y perseguir normalmente.
        public static bool DepartureWindow(Vector3 position, Vector3 forward, SentinelState state)
            => state == SentinelState.Patrol && position.x >= 3.8f && position.x <= 4.2f
                && position.z >= 28 && position.z <= 29 && forward.z > .9f;
        public static Vector2 Steering(Vector3 feet, Vector3 destination)
        {
            float distance = Horizontal(destination - feet);
            // Aproximación lenta: evita oscilación, deriva y cortar una esquina al cambiar de etapa.
            return distance <= .04f ? Vector2.zero : Vector2.up * Mathf.Clamp01(distance * 1.5f);
        }

        /// <summary>Intercepción de una caja en su pose real. Admite atraer a S1 como un jugador;
        /// no exige Patrol ni una caja trasladada por QA. Se comprueban dos velocidades de cruce.</summary>
        public static bool Intercepts(Vector3 sentinel, Vector3 velocity, SentinelState state,
            Vector3 box, Vector3 feet, float speed, float corridor, float lead, float maxFlight = 1.25f)
            => TryIntercept(sentinel, velocity, state, box, feet, speed, corridor, lead, maxFlight, out _);

        public static bool TryIntercept(Vector3 sentinel, Vector3 velocity, SentinelState state,
            Vector3 box, Vector3 feet, float speed, float corridor, float lead, float maxFlight, out Vector3 end,
            Vector3? aimPoint = null, float contactMargin = 0)
        {
            var check = CheckIntercept(sentinel, velocity, state, box, feet, speed, corridor, lead, maxFlight, aimPoint, contactMargin);
            end = check.End;
            return check.Reason == "ready";
        }

        /// <summary>Primer filtro y valores del mismo cálculo usado por TryIntercept; sin física ni logs.</summary>
        public readonly struct ImpactCheck
        {
            public readonly string Reason;
            public readonly float Distance, Lateral, Flight, Fraction, Allowed;
            public readonly Vector3 End;
            public ImpactCheck(string reason, float distance, Vector3 end, float lateral = 0,
                float flight = 0, float fraction = 0, float allowed = 0)
            { Reason = reason; Distance = distance; End = end; Lateral = lateral; Flight = flight; Fraction = fraction; Allowed = allowed; }
        }

        public static ImpactCheck CheckIntercept(Vector3 sentinel, Vector3 velocity, SentinelState state,
            Vector3 box, Vector3 feet, float speed, float corridor, float lead, float maxFlight,
            Vector3? aimPoint = null, float contactMargin = 0)
        {
            float distance = Horizontal(sentinel - feet);
            if (!float.IsFinite(sentinel.x + sentinel.y + sentinel.z + velocity.x + velocity.y + velocity.z
                + box.x + box.y + box.z + feet.x + feet.y + feet.z + speed + corridor + lead + maxFlight + contactMargin)
                || speed <= 0 || corridor <= 0 || lead < 0 || maxFlight <= 0 || contactMargin < 0 || contactMargin >= corridor
                || (state != SentinelState.Patrol && state != SentinelState.Chase && state != SentinelState.Search))
                return new ImpactCheck("invalid_data", distance, box);
            Vector3 ray = (aimPoint ?? box) - feet; ray.y = 0;
            if (!float.IsFinite(ray.x + ray.z) || ray.sqrMagnitude < .001f || ray.magnitude > 8)
                return new ImpactCheck("aim", distance, box);
            if (distance < 3) return new ImpactCheck("distance", distance, box);
            ray.Normalize(); velocity.y = 0;
            Vector3 offset = sentinel + velocity * lead - box; offset.y = 0;
            Vector3 end = box;
            ImpactCheck result = default;
            for (float fraction = 1; fraction >= .5f; fraction -= .5f)
            {
                Vector3 relative = velocity - ray * (speed * fraction);
                if (relative.sqrMagnitude < .001f) return new ImpactCheck("relative_speed", distance, end);
                float time = -Vector3.Dot(offset, relative) / relative.sqrMagnitude;
                float allowed = contactMargin > 0 ? corridor - contactMargin : corridor * .85f;
                float lateral = (offset + relative * time).magnitude;
                Vector3 candidate = box + ray * (speed * fraction * time);
                string reason = time < 0 ? "past" : time > maxFlight ? "flight" : lateral > allowed ? "lateral" : "ready";
                result = new ImpactCheck(reason, distance, candidate, lateral, time, fraction, allowed);
                if (reason != "ready") return result;
                if ((candidate - box).sqrMagnitude > (end - box).sqrMagnitude) end = candidate;
            }
            return new ImpactCheck("ready", distance, end, result.Lateral, result.Flight, result.Fraction, result.Allowed);
        }
    }
}
