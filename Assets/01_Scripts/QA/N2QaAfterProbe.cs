using Fusion;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    [DefaultExecutionOrder(200)]
    public sealed class N2QaAfterProbe : SimulationBehaviour, IAfterTick
    {
        public N2QaRuntime Owner;
        public void AfterTick()
        {
            if (Owner && Runner.IsForward) Owner.AfterStep(new SimulationStep((ulong)Runner.Tick.Raw,
                Runner.DeltaTime, Runner.Tick.Raw * (double)Runner.DeltaTime));
        }
    }
}
