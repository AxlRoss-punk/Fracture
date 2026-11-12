using Fracture.Contracts;

namespace Fracture.Networking
{
    /// <summary>
    /// Sobre de entrada para una sesión concreta, incluso si se repite el nombre de sala.
    /// El adaptador del host asigna ExecutionTick; no confía en un tick del cliente.
    /// Payload debe ser una copia inmutable de la intención, nunca una autorización física.
    /// </summary>
    public readonly struct NetworkCommand<TCommand> where TCommand : struct
    {
        public ulong SessionId { get; }
        public ulong MissionEpoch { get; }
        public CommandId Id { get; }
        public ulong ExecutionTick { get; }
        public TCommand Payload { get; }
        public bool IsValid => SessionId != 0 && MissionEpoch != 0 && Id.IsValid;

        public NetworkCommand(ulong sessionId, ulong missionEpoch, CommandId id,
            ulong executionTick, TCommand payload)
        {
            SessionId = sessionId;
            MissionEpoch = missionEpoch;
            Id = id;
            ExecutionTick = executionTick;
            Payload = payload;
        }
    }
}
