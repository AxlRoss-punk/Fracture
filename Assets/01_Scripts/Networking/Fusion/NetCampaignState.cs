using System;
using Fracture.Contracts;
using Fusion;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Estado durable de la sala; solo el host escribe y los clientes presentan snapshots.</summary>
    public sealed class NetCampaignState : NetworkBehaviour
    {
        public static NetCampaignState Current { get; private set; }
        [Networked] public NetworkString<_64> RunId { get; set; }
        [Networked] public CampaignState Phase { get; set; }
        [Networked] public LevelId CurrentLevel { get; set; }
        [Networked] public LevelId TargetLevel { get; set; }
        [Networked] public ulong Epoch { get; set; }
        [Networked] public ulong TransitionId { get; set; }
        [Networked] public int DeadlineTick { get; set; }
        [Networked] public NetworkBool CanRestart { get; set; }
        [Networked] public NetworkBool WritesProgress { get; set; }
        [Networked] public NetworkString<_128> Message { get; set; }
        public override void Spawned()
        {
            Current = this;
            Runner.MakeDontDestroyOnLoad(gameObject);
            FusionCampaignAdapter.ForRunner(Runner)?.Attach(this);
        }
        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority && !Runner.IsResimulation)
                FusionCampaignAdapter.ForRunner(Runner)?.HostTick(this);
        }
        internal void Publish(CampaignSnapshot snapshot, bool writesProgress)
        {
            if (!HasStateAuthority) return;
            RunId = snapshot.RunId.ToString("N"); Phase = snapshot.State;
            CurrentLevel = snapshot.Current.Id; TargetLevel = snapshot.Target.Id;
            Epoch = snapshot.Epoch; TransitionId = snapshot.OperationId;
            DeadlineTick = snapshot.CountdownUntil > 0 ? (int)Math.Ceiling(snapshot.CountdownUntil / Runner.DeltaTime) : 0;
            CanRestart = snapshot.CanRestart; WritesProgress = writesProgress; Message = snapshot.Message ?? string.Empty;
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        { if (Current == this) Current = null; }
    }
}
