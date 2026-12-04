using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Memoria de la partida, sin conceder partes por nivel ni inventar otro guardado.</summary>
    public sealed class EquipmentCarry
    {
        private ulong _run;
        public WeaponInventorySnapshot Snapshot { get; private set; }
        public CampaignPartRecovery[] Recoveries { get; private set; }
        public void Enter(ulong run)
        { if (_run == run) return; _run = run; Snapshot = null; Recoveries = null; }
        public void Observe(WeaponInventorySnapshot snapshot) => Snapshot = snapshot;
        public void ObserveRecoveries(CampaignPartRecovery[] recoveries) => Recoveries = (CampaignPartRecovery[])recoveries.Clone();
    }
}
