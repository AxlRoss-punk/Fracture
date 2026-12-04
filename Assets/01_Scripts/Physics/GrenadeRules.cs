using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    public static class GrenadeRules
    {
        public static GrenadeFlight Advance(GrenadeFlight flight, Vector3 gravity, float delta)
        {
            if (!flight.Active || !float.IsFinite(delta) || delta <= 0 || !float.IsFinite(gravity.sqrMagnitude))
                throw new ArgumentException("Paso de proyectil inválido.");
            return flight.Move(flight.Position + flight.Velocity * delta + gravity * (.5f * delta * delta), flight.Velocity + gravity * delta);
        }
    }
}
