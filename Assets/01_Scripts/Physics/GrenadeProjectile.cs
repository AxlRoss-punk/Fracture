using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Proyectil sin Rigidbody/collider: solo la autoridad integra y barre. Nunca es un impacto neutralizante.</summary>
    public sealed class GrenadeProjectile : IGrenadePhysics
    {
        private readonly GrenadeSettings _settings;
        private readonly int _layers;
        private readonly Bounds _bounds;
        private readonly Func<ManipulableBody, bool> _owns;
        private readonly Func<MagnetismBody, MagneticPolarity, bool> _magnetic;
        private readonly Func<WindBody, PlayerId, Vector3, SimulationStep, bool> _wind;
        private readonly Func<WindBody, bool> _windAccepts;
        public GrenadeProjectile(GrenadeSettings settings, int layers, Bounds bounds, Func<ManipulableBody, bool> owns,
            Func<MagnetismBody, MagneticPolarity, bool> magnetic, Func<WindBody, PlayerId, Vector3, SimulationStep, bool> wind,
            Func<WindBody, bool> windAccepts = null)
        { _settings = settings; _layers = layers; _bounds = bounds; _owns = owns; _magnetic = magnetic; _wind = wind; _windAccepts = windAccepts; }
        public bool TryExit(Vector3 origin, Vector3 forward, out Vector3 position)
        {
            position = default;
            if (!float.IsFinite(origin.sqrMagnitude) || !float.IsFinite(forward.sqrMagnitude) || forward.sqrMagnitude < .000001f) return false;
            var direction = forward.normalized; position = origin + direction * _settings.ExitDistance;
            return _bounds.Contains(position) && !UnityEngine.Physics.CheckSphere(origin, _settings.ProjectileRadius, _layers, QueryTriggerInteraction.Ignore)
                && !UnityEngine.Physics.SphereCast(origin, _settings.ProjectileRadius, direction, out _, _settings.ExitDistance,
                    _layers, QueryTriggerInteraction.Ignore)
                && !UnityEngine.Physics.CheckSphere(position, _settings.ProjectileRadius, _layers, QueryTriggerInteraction.Ignore);
        }
        public GrenadeFlight Advance(GrenadeFlight flight, in SimulationStep step, out bool lost)
        {
            var next = GrenadeRules.Advance(flight, UnityEngine.Physics.gravity, step.DeltaTime);
            Vector3 delta = next.Position - flight.Position;
            if (delta.sqrMagnitude > .000001f && UnityEngine.Physics.SphereCast(flight.Position, _settings.ProjectileRadius,
                delta.normalized, out var hit, delta.magnitude, _layers, QueryTriggerInteraction.Ignore))
                next = flight.Move(flight.Position + delta.normalized * Mathf.Max(0, hit.distance - .001f), Vector3.zero);
            lost = !_bounds.Contains(next.Position); return next;
        }
        public string Explode(GrenadeFlight flight, in SimulationStep step)
        {
            var bodies = new Dictionary<ulong, ManipulableBody>(); var samples = new List<GrenadeCandidate>();
            foreach (var collider in UnityEngine.Physics.OverlapSphere(flight.Position, _settings.Radius, _layers, QueryTriggerInteraction.Ignore))
            {
                var body = collider.attachedRigidbody ? collider.attachedRigidbody.GetComponent<ManipulableBody>() : null;
                if (!body || !body.isActiveAndEnabled || !body.Id.IsValid || !_owns(body) || bodies.ContainsKey(body.Id.Value)) continue;
                bool actor = body.GetComponentInParent<IStunnable>() != null || body.GetComponentInParent<IPlayerMotor>() != null;
                var rb = body.GetComponent<Rigidbody>(); var metal = body.GetComponent<MagnetismBody>(); var wind = body.GetComponent<WindBody>();
                bool eligible = flight.Ability == AbilityKind.Push ? (body.Capabilities & ManipulationCapabilities.Push) != 0
                    : flight.Ability == AbilityKind.Gravity ? (body.Capabilities & ManipulationCapabilities.Gravity) != 0
                    : flight.Ability == AbilityKind.Magnetism ? metal && metal.IsAvailable : wind && wind.IsAvailable && (_windAccepts == null || _windAccepts(wind));
                bodies.Add(body.Id.Value, body);
                samples.Add(new GrenadeCandidate(body.Id.Value, (rb.worldCenterOfMass - flight.Position).sqrMagnitude,
                    rb.mass, actor, metal, wind, eligible));
            }
            int affected = 0; bool limit = false;
            foreach (ulong id in GrenadeAreaRules.Select(samples, flight.Ability, _settings))
            {
                var body = bodies[id];
                if (flight.Ability == AbilityKind.Magnetism)
                { if (_magnetic != null && _magnetic(body.GetComponent<MagnetismBody>(), flight.Polarity)) ++affected; else limit = true; continue; }
                if (flight.Ability == AbilityKind.Wind)
                { if (_wind != null && _wind(body.GetComponent<WindBody>(), flight.Player, flight.Direction, step)) ++affected; else limit = true; continue; }
                Vector3 radial = body.GetComponent<Rigidbody>().worldCenterOfMass - flight.Position; radial.y = 0;
                if (radial.sqrMagnitude < .000001f) radial = Vector3.forward;
                var capability = flight.Ability == AbilityKind.Push ? ManipulationCapabilities.Push : ManipulationCapabilities.Gravity;
                var query = new TargetQuery(flight.Position, radial, _settings.Radius, capability);
                var manipulation = new ValidatedManipulation(new CommandId(flight.Player, flight.Generation, 1), body.Id,
                    query, body.transform.position, _settings.Impulse, _settings.MaxSpeed,
                    flight.Ability == AbilityKind.Push ? _settings.PushMass : _settings.GravityMass, step.Tick, step.Time,
                    _settings.GravitySeconds, _settings.GravityFactor, _settings.RiseSpeed, _settings.Damping, _settings.ReferenceMass, _settings.MinRiseScale);
                var result = flight.Ability == AbilityKind.Push ? body.ApplyPush(manipulation) : body.ApplyGravity(manipulation);
                if (result.Accepted) ++affected;
            }
            return limit ? "Granada: cupo ocupado o cuerpo no admisible" : "Granada: " + affected + " cuerpos afectados";
        }
    }
}
