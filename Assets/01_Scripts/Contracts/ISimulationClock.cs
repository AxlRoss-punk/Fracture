namespace Fracture.Contracts
{
    /// <summary>Lectura del tiempo del conductor, sin acceso a la lógica de habilidades.</summary>
    public interface ISimulationClock
    {
        double SimulationTime { get; }
    }
}
