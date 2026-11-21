using Fusion;
using UnityEngine;

namespace Fracture.QA
{
    [DefaultExecutionOrder(-101)]
    public sealed class WindQaBeforeProbe : SimulationBehaviour, IAfterTick
    {
        public WindQaRuntime Owner;
        public void AfterTick() { if (Owner) Owner.BeforeWind(); }
    }
}
