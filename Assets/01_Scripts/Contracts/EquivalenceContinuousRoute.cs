using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Recorrido T1 por suelo y puertas de N1. Solo calcula intención; no mueve cuerpos.
    /// Los segundos originales de cada etapa empiezan al llegar, con esperas acotadas aparte.</summary>
    public sealed class EquivalenceContinuousRoute
    {
        public const double TravelLimit = 12;
        // El tiro de S1 debe contactar antes de que la caja apoyada pierda momento/empiece a volcar.
        // Es una ventana del guion QA, no un cambio de fuerza, fricción ni umbral del Centinela.
        public const float ImpactFlightLimit = .25f;
        public const float ImpactContactMargin = .3f;
        // C3 admite hasta dos empujes. Si el primero neutraliza por Impact real, termina;
        // si no, renovar tras la recarga y un contacto viable, sin cambiar datos de juego.
        public const int C3PushCount = 2;

        /// <summary>Preparar C3 antes del cruce, por fase observada, no por reloj absoluto.
        /// El primer contacto debe ser frontal: el roce con S2 aún al oeste expulsa la caja
        /// al este y deja de ser una preparación reproducible sobre el suelo de N1.
        /// Si se llega tarde (caso cliente fix9e), esperar la siguiente vuelta completa.</summary>
        public static bool C3PreparationWindow(Vector3 sentinel, Vector3 velocity, Vector3 box, float lead)
        {
            velocity.y = 0;
            if (!float.IsFinite(velocity.sqrMagnitude + sentinel.x + sentinel.z + box.x + box.z + lead)
                || velocity.sqrMagnitude < .01f || lead < 0) return false;
            Vector3 offset = sentinel + velocity * lead - box; offset.y = 0;
            float along = Vector3.Dot(offset, velocity.normalized);
            return along >= -1.15f && along <= -1f;
        }

        /// <summary>C3 prepara un vuelo de hasta dos pulsos: el primero NO tiene que interceptar a S2.
        /// Conserva la fase de preparación y barre hasta el plano de cruce, incluyendo el segundo
        /// impulso. CheckIntercept exige que un único impulso contacte a velocidad plena Y media;
        /// intersectar ese filtro con esta fase dejaba solo unos 8 cm de ventana en la build Host.</summary>
        public static ImpactCheck CheckC3Preparation(Vector3 sentinel, Vector3 velocity, Vector3 box, Vector3 feet, float lead)
        {
            float distance = Horizontal(sentinel - feet);
            if (!float.IsFinite(sentinel.x + sentinel.y + sentinel.z + velocity.x + velocity.y + velocity.z
                + box.x + box.y + box.z + feet.x + feet.y + feet.z + lead))
                return new ImpactCheck("invalid_data", distance, box);
            Vector3 ray = box - feet; ray.y = 0;
            if (!float.IsFinite(ray.sqrMagnitude) || ray.sqrMagnitude < .001f || ray.magnitude > 8)
                return new ImpactCheck("aim", distance, box);
            if (distance < 3) return new ImpactCheck("distance", distance, box);
            if (!C3PreparationWindow(sentinel, velocity, box, lead))
                return new ImpactCheck("preparation_phase", distance, box);
            ray.Normalize();
            Vector3 crossing = sentinel + velocity * lead - box; crossing.y = 0;
            return new ImpactCheck("ready", distance, box + ray * Mathf.Max(0, Vector3.Dot(crossing, ray)));
        }
        // Once llegadas, aproximación a S1 y tiro a S2. No es tiempo de balance.
        public const double ExtraBudget = 11 * TravelLimit + EquivalenceSequence.SentinelWaitLimit + 21;
        private int _stage = -1, _waypoint;
        private Vector3[] _route;
        private double _settledSince = double.NaN;
        public Vector3 Destination => _route[_waypoint];
        public int Waypoint => _waypoint;

        public static Vector3[] Waypoints(string stage)
        {
            switch (stage)
            {
                case "C1": return new[] { new Vector3(0, 0, 9) };
                // Z1_Paso: -9.5..-7; Z1Z2: -11..-8.5. Nunca usar el borde -8.5.
                case "rodeo_Z1": return new[] { new Vector3(-8.25f, 0, 9), new Vector3(-8.25f, 0, 15), new Vector3(-9.75f, 0, 16) };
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
                case "C3": case "rodeo_Z3": return new[] { new Vector3(0, 0, 41) };
                // La caja de la puerta se dispara contra S2 antes de cruzar. Rodear el pedestal B.
                case "B": return new[] { new Vector3(0, 0, 46), new Vector3(-2, 0, 46), new Vector3(-2, 0, 50.8f), new Vector3(0, 0, 50.8f) };
                case "salida": return new[] { new Vector3(0, 0, 54.8f) };
                default: throw new ArgumentException("Etapa fuera de T1 continuo", nameof(stage));
            }
        }

        /// <summary>La llegada exige altura y 0,25 s asentado. Repetir el mismo tick es inocuo.</summary>
        public bool Observe(int index, string stage, Vector3 feet, in SimulationStep step)
        {
            if (_stage != index)
            {
                _stage = index; _waypoint = 0; _route = Waypoints(stage); _settledSince = double.NaN;
            }
            Vector3 delta = Destination - feet;
            while (_waypoint < _route.Length - 1 && Horizontal(delta) <= .12f && Math.Abs(delta.y) <= .18f)
                delta = _route[++_waypoint] - feet;
            bool arrived = _waypoint == _route.Length - 1 && Horizontal(delta) <= .08f && Math.Abs(delta.y) <= .18f;
            if (!arrived) _settledSince = double.NaN;
            else if (double.IsNaN(_settledSince)) _settledSince = step.Time;
            return arrived && step.Time - _settledSince + 1e-7 >= .25;
        }

        public static float Horizontal(Vector3 delta) => new Vector2(delta.x, delta.z).magnitude;
        // El empuje sigue la mirada (D-023 aplana solo la componente descendente).
        public static Vector3 AimPoint(string stage, Bounds box)
            // fix9d: S1 evita la caja hacia el oeste (vx≈-0,8), no sigue x=0.
            // Apuntar dentro de la cara sur, hacia su extremo oeste, dirige el impulso
            // al cruce real. Se conservan vuelo, margen y pose de llegada del guion.
            => stage == "C2_impacto"
                ? box.center + new Vector3(-box.extents.x * .875f, 0, -box.extents.z)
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
