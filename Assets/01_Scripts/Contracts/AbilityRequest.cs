using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Intención sin parámetros físicos ni resultado concedido por el cliente.</summary>
    public readonly struct AbilityRequest
    {
        public CommandId Command { get; }
        public AbilityKind Kind { get; }
        public Vector3 AimDirection { get; }
        public EntityId SuggestedTarget { get; }
        public CampaignActionContext Context { get; }
        public AbilityRequest(CommandId command, AbilityKind kind, Vector3 aimDirection,
            EntityId suggestedTarget = default, CampaignActionContext context = default)
        {
            Command = command;
            Kind = kind;
            AimDirection = aimDirection;
            SuggestedTarget = suggestedTarget;
            Context = context;
        }
    }
}
