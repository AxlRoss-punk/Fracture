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
                case "C2_impacto": return new[] { new Vector3(-1.5f, 0, 19), new Vector3(-1.5f, 0, 20) };
                case "rodeo_Z2": return new[] { new Vector3(-1.5f, 0, 19), new Vector3(-9.75f, 0, 19), new Vector3(-9.75f, 0, 34) };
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
            Vector3 box, Vector3 feet, float speed, float corridor, float lead)
        {
            if (!float.IsFinite(sentinel.x + sentinel.y + sentinel.z + velocity.x + velocity.y + velocity.z
                + box.x + box.y + box.z + feet.x + feet.y + feet.z + speed + corridor + lead)
                || speed <= 0 || corridor <= 0 || lead < 0
                || (state != SentinelState.Patrol && state != SentinelState.Chase && state != SentinelState.Search)) return false;
            Vector3 ray = box - feet; ray.y = 0;
            if (ray.magnitude < 2 || ray.magnitude > 8 || Horizontal(sentinel - feet) < 3) return false;
            ray.Normalize(); velocity.y = 0;
            Vector3 offset = sentinel + velocity * lead - box; offset.y = 0;
            foreach (float fraction in new[] { 1f, .5f })
            {
                Vector3 relative = velocity - ray * (speed * fraction);
                if (relative.sqrMagnitude < .001f) return false;
                float time = -Vector3.Dot(offset, relative) / relative.sqrMagnitude;
                if (time < 0 || time > 1.25f || (offset + relative * time).magnitude > corridor * .85f) return false;
            }
            return true;
        }
    }
}
