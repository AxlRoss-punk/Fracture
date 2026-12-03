using UnityEngine;

namespace Fracture.Contracts
{
    public enum WindReason
    {
        Invalid, Accepted, Unavailable, NoTarget, Blocked, OutOfRange, NotAffectable,
        ExcessiveMass, Captured, InvalidDirection, Cooldown, PlayerLimit, TeamLimit,
        Duplicate, Obsolete, ResetInProgress, InsufficientResource
    }

    /// <summary>Intención ya consultada por autoridad; las épocas impiden reutilizar una vida o pieza.</summary>
    public readonly struct WindCommand
    {
        public readonly int Player, Target;
        public readonly ulong Sequence, Epoch, PlayerGeneration, TargetEpoch;
        public readonly Vector3 Direction;
        public readonly WindReason QueryReason;
        public readonly CampaignActionContext Context;
        public WindCommand(int player, ulong sequence, ulong epoch, ulong playerGeneration,
            int target, ulong targetEpoch, Vector3 direction, WindReason queryReason = WindReason.Accepted, CampaignActionContext context = default)
        {
            Player = player; Sequence = sequence; Epoch = epoch; PlayerGeneration = playerGeneration;
            Target = target; TargetEpoch = targetEpoch; Direction = direction; QueryReason = queryReason; Context = context;
        }
    }

    public readonly struct WindResolution
    {
        public readonly WindCommand Command;
        public readonly WindReason Reason;
        public WindResolution(WindCommand command, WindReason reason) { Command = command; Reason = reason; }
    }

    /// <summary>Intervalo [StartTick, EndTick). Identidad del efecto = Epoch + Effect.</summary>
    public readonly struct WindCurrentSnapshot
    {
        public readonly ulong Effect, Epoch, TargetEpoch, StartTick, EndTick;
        public readonly int Player, Target;
        public readonly Vector3 Direction;
        public WindCurrentSnapshot(ulong effect, ulong epoch, int player, int target, ulong targetEpoch,
            Vector3 direction, ulong startTick, ulong endTick)
        {
            Effect = effect; Epoch = epoch; Player = player; Target = target; TargetEpoch = targetEpoch;
            Direction = direction; StartTick = startTick; EndTick = endTick;
        }
    }

    /// <summary>Presentación local o replicable: solo tiempo restante, nunca reproduce fuerzas históricas.</summary>
    public readonly struct WindPlayerSnapshot
    {
        public readonly int Player, ActiveCurrents, TeamCapacity;
        public readonly ulong Epoch, Tick, ReadyTick;
        public readonly float StepSeconds, CooldownSeconds;
        public WindPlayerSnapshot(int player, ulong epoch, ulong tick, ulong readyTick, float stepSeconds,
            float cooldownSeconds, int activeCurrents, int teamCapacity)
        {
            Player = player; Epoch = epoch; Tick = tick; ReadyTick = readyTick; StepSeconds = stepSeconds;
            CooldownSeconds = cooldownSeconds; ActiveCurrents = activeCurrents; TeamCapacity = teamCapacity;
        }
    }
}
