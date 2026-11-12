using System;
using Fracture.Contracts;

namespace Fracture.Physics
{
    /// <summary>Estado de presentación; no concede acceso a la física del cuerpo.</summary>
    public interface IGravityStateSource : ISimulationClock
    {
        GravityEffectState GravityState { get; }
        event Action<GravityEffectState> GravityStateChanged;
    }
}
