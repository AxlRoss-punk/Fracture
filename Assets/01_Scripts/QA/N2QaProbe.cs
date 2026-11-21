using Fusion;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    // Antes de habilidades (-100): solo leer inputs. Después de IA: foto del estado resuelto.
    [DefaultExecutionOrder(-101)]
    public sealed class N2QaProbe : SimulationBehaviour, IAfterTick
    {
        public N2QaRuntime Owner;
        public void AfterTick() { if (Owner && Runner.IsForward) Owner.NetworkBefore(); }
    }
}
