using System.Collections.Generic;

namespace Fracture.Contracts
{
    /// <summary>Reconstruye el conjunto vigente; no reproduce eventos de recogida para una entrada tardía.</summary>
    public sealed class DeviceAssemblyReplica
    {
        public DeviceAssemblySnapshot Snapshot { get; private set; }
        public void Clear() => Snapshot = default;
        public bool TryApply(DeviceAssemblyCatalog catalog, LevelId level, ulong epoch, bool blocking,
            ulong signature, ulong[] pieces)
        {
            if (epoch == 0 || epoch < Snapshot.Epoch || pieces == null || pieces.Length > DeviceAssemblyCatalog.Capacity)
                return false;
            if (blocking && (catalog == null || signature != catalog.Signature || !catalog.HasLevel(level))) return false;
            var seen = new HashSet<ulong>();
            foreach (ulong id in pieces)
            {
                if (id == 0 || !seen.Add(id)) return false;
                if (!blocking) continue;
                var piece = catalog.Find(id);
                if (piece == null || (piece.Level != level && !catalog.IsPrevious(piece.Level, level))) return false;
            }
            Snapshot = new DeviceAssemblySnapshot(catalog, level, epoch, blocking, pieces);
            return true;
        }
    }
}
