using Fusion;
using Fracture.Contracts;

namespace Fracture.QA
{
    /// <summary>Añadido como global únicamente con QA activo. Sin escrituras ni observación de resimulación.</summary>
    public sealed class EquivalenceFusionProbe : SimulationBehaviour, IBeforeTick, IAfterTick
    {
        private SimulationStep Step => new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime,
            (double)Runner.Tick.Raw * Runner.DeltaTime);
        public void BeforeTick()
        {
            if (Runner && !Runner.IsResimulation) SimulationInstrumentation.Observer?.BeforeStep(Step);
        }
        public void AfterTick()
        {
            // Host se observa tras Publish del coordinador; aquí solo snapshots del cliente.
            if (Runner && !Runner.IsServer && !Runner.IsResimulation) SimulationInstrumentation.Observer?.AfterStep(Step);
        }
    }
}
