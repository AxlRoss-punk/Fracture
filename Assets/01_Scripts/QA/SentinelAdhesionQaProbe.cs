using Fusion;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    [DefaultExecutionOrder(200)]
    public sealed class SentinelAdhesionQaProbe : SimulationBehaviour, IAfterTick
    {
        public SentinelAdhesionQaRuntime Owner;
        public void AfterTick()
        {
            if (Owner && Runner.IsForward)
                Owner.AfterStep(new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime,
                    (double)Runner.Tick.Raw * Runner.DeltaTime));
        }
    }
}
