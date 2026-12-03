using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>El sobre Fusion autentica al host y al perfil; esta réplica valida orden y coherencia de las máscaras.</summary>
    public sealed class EnergyWorldReplica
    {
        private readonly ulong _run;
        private readonly EnergyObjectDefinition[] _catalog;
        private bool _hasSnapshot;
        public ulong Epoch { get; private set; }
        public EnergyWorldSnapshot Snapshot { get; private set; }
        public EnergyWorldReplica(ulong run, EnergyObjectDefinition[] catalog)
        {
            if (run == 0) throw new ArgumentException("Partida ausente.");
            EnergyPickupRules.ValidateCatalog(catalog); _run = run; _catalog = (EnergyObjectDefinition[])catalog.Clone();
        }
        public bool TryApply(ulong run, ulong epoch, EnergyWorldSnapshot snapshot)
        {
            if (run != _run || epoch == 0 || epoch < Epoch || (_hasSnapshot && epoch == Epoch
                && (snapshot.Revision <= Snapshot.Revision || (snapshot.Broken & Snapshot.Broken) != Snapshot.Broken
                    || (snapshot.Collected & Snapshot.Collected) != Snapshot.Collected))) return false;
            try { EnergyPickupRules.ValidateSnapshot(_catalog, snapshot); }
            catch (ArgumentException) { return false; }
            Epoch = epoch; Snapshot = snapshot; _hasSnapshot = true; return true;
        }
    }
}
