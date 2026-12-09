using System;

namespace Fracture.Contracts
{
    /// <summary>El transporte debe entregar una foto atómica con RunId, época y firma ya autenticados por el host.</summary>
    public sealed class WeaponInventoryReplica : IWeaponInventorySource
    {
        private readonly WeaponRecipeCatalog _catalog;
        public ulong RunId { get; }
        public ulong WorldEpoch { get; private set; }
        public WeaponInventorySnapshot Snapshot { get; private set; }
        public event Action<WeaponInventorySnapshot> SnapshotChanged;
        public WeaponInventoryReplica(WeaponRecipeCatalog catalog, ulong runId)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (runId == 0) throw new ArgumentException("Partida inválida.");
            RunId = runId;
        }
        public bool TryApply(ulong runId, ulong worldEpoch, WeaponInventorySnapshot snapshot)
        {
            if (runId != RunId || worldEpoch == 0 || worldEpoch < WorldEpoch
                || !WeaponInventoryValidation.IsValid(_catalog, snapshot)) return false;
            if (Snapshot != null && worldEpoch == WorldEpoch)
            {
                if (snapshot.EquipmentRevision <= Snapshot.EquipmentRevision
                    || ((snapshot.Weapons & Snapshot.Weapons) != Snapshot.Weapons
                        && snapshot.GrenadeGeneration <= Snapshot.GrenadeGeneration)) return false; // D-067: preparar granada desmonta
                var previous = Snapshot.Parts; var next = snapshot.Parts;
                for (int i = 0; i < next.Length; ++i) if (next[i].Generation < previous[i].Generation) return false;
            }
            Snapshot = snapshot; WorldEpoch = worldEpoch; SnapshotChanged?.Invoke(snapshot); return true;
        }
    }
}
