using Fusion;
using UnityEngine;

namespace Fracture.QA
{
    [DefaultExecutionOrder(-99)]
    public sealed class WindQaAfterProbe : SimulationBehaviour, IAfterTick
    {
        public WindQaRuntime Owner;
        public void AfterTick() { if (Owner) Owner.AfterWind(); }
    }
}
