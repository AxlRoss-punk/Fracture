namespace Fracture.Contracts
{
    /// <summary>Consultas y escritura física conducidas por la autoridad de sesión.</summary>
    public interface IManipulationWorld
    {
        TargetQueryResult Query(in TargetQuery query);
        ManipulationResult Apply(in ValidatedManipulation manipulation);
    }
}
