namespace Fracture.Contracts
{
    /// <summary>Puerto de consulta; la escritura autoritativa se incorporará en F1-03.</summary>
    public interface IManipulationWorld
    {
        TargetQueryResult Query(in TargetQuery query);
    }
}
