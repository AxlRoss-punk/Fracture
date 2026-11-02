namespace Fracture.Contracts
{
    /// <summary>Lectura del objetivo. No concede permisos ni permite aplicar fuerzas.</summary>
    public interface IManipulable
    {
        EntityId Id { get; }
        ManipulationCapabilities Capabilities { get; }
    }
}
