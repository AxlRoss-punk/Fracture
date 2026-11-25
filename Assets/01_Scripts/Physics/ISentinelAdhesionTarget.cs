using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Puerto del controlador: Physics no depende del assembly AI ni escribe su pose.</summary>
    public interface ISentinelAdhesionTarget
    {
        Rigidbody AdhesionBody { get; }
        bool IsAdhesionAvailable { get; }
        float AdhesionSeconds { get; }
        float AdhesionImmunitySeconds { get; }
        int NeutralizedBodyLayer { get; }
        bool IsAdhered { get; }
        event Action<AdhesionRelease> AdhesionInterrupted;
        void ApplyAdhesion(MagneticPolarity sign, ulong expiresTick, in SimulationStep step);
    }
}
