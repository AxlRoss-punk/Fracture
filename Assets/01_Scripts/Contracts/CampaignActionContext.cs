using System;

namespace Fracture.Contracts
{
    /// <summary>Objetivos que pueden reaparecer (partes, cápsulas, trampas): el rayo valida ambos valores.</summary>
    public interface ICampaignActionTarget
    {
        EntityId ActionTargetId { get; }
        ulong ActionTargetGeneration { get; }
    }
    /// <summary>Intención capturada en una foto concreta; nunca reconstruirla con una época nueva al recibirla.</summary>
    public readonly struct CampaignActionContext : IEquatable<CampaignActionContext>
    {
        public ulong RunId { get; }
        public ulong WorldEpoch { get; }
        public CommandId Command { get; }
        public EntityId Target { get; }
        public ulong TargetGeneration { get; }
        public bool IsValid => RunId != 0 && WorldEpoch != 0 && Command.IsValid
            && (Target.IsValid ? TargetGeneration != 0 : TargetGeneration == 0);
        public CampaignActionContext(ulong runId, ulong worldEpoch, CommandId command,
            EntityId target = default, ulong targetGeneration = 0)
        { RunId = runId; WorldEpoch = worldEpoch; Command = command; Target = target; TargetGeneration = targetGeneration; }
        /// <summary>Identidad compacta estable del RunId de CampaignFlow; cero queda reservado al laboratorio sin llegada.</summary>
        public static ulong RunKey(Guid runId)
        {
            if (runId == Guid.Empty) return 0;
            ulong hash = 14695981039346656037UL;
            foreach (byte value in runId.ToByteArray()) hash = unchecked((hash ^ value) * 1099511628211UL);
            return hash == 0 ? 1 : hash;
        }
        public bool Matches(ulong runId, ulong epoch, PlayerId player, ulong generation,
            EntityId target = default, ulong targetGeneration = 0)
            => IsValid && RunId == runId && WorldEpoch == epoch && Command.Player == player
                && Command.Generation == generation && Target == target && TargetGeneration == targetGeneration;
        public bool Equals(CampaignActionContext other) => RunId == other.RunId && WorldEpoch == other.WorldEpoch
            && Command == other.Command && Target == other.Target && TargetGeneration == other.TargetGeneration;
        public override bool Equals(object obj) => obj is CampaignActionContext other && Equals(other);
        public override int GetHashCode() => RunId.GetHashCode() ^ WorldEpoch.GetHashCode() ^ Command.GetHashCode()
            ^ Target.GetHashCode() ^ TargetGeneration.GetHashCode();
    }
}
