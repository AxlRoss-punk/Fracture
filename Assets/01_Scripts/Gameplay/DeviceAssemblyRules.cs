using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Progreso del equipo. No consulta Unity, escenas, red, guardado ni entrada.</summary>
    public sealed class DeviceAssemblyRules : IDeviceAssemblyStateSource
    {
        private readonly Dictionary<PlayerId, (ulong Generation, bool Active)> _players
            = new Dictionary<PlayerId, (ulong, bool)>();
        public DeviceAssemblySnapshot Snapshot { get; private set; }
        public event Action<DeviceAssemblySnapshot> SnapshotChanged;
        public DeviceAssemblyRules(DeviceAssemblyCatalog catalog, LevelId level, ulong epoch, bool blockingEnabled = true)
        {
            if (epoch == 0 || (blockingEnabled && (catalog == null || !catalog.HasLevel(level))))
                throw new ArgumentException("Dispositivo sin catálogo/nivel/época válidos.");
            Snapshot = new DeviceAssemblySnapshot(catalog, level, epoch, blockingEnabled,
                catalog?.InitialPieces(level));
        }
        /// <summary>Entrada tardía/vida: registrar no cambia ni publica el progreso común.</summary>
        public void ObservePlayer(PlayerId player, ulong generation, bool active)
        {
            if (!player.IsValid || generation == 0) throw new ArgumentException("Jugador/generación inválidos.");
            if (_players.TryGetValue(player, out var old) && generation < old.Generation) return;
            _players[player] = (generation, active);
        }
        public void RemovePlayer(PlayerId player) => _players.Remove(player);
        public DevicePickupReason TryCollect(in DevicePickupRequest request)
        {
            if (!Snapshot.BlockingEnabled) return DevicePickupReason.Unavailable;
            if (request.Intent.Epoch != Snapshot.Epoch) return DevicePickupReason.Obsolete;
            if (!_players.TryGetValue(request.Player, out var player)) return DevicePickupReason.Invalid;
            if (request.Generation != player.Generation) return DevicePickupReason.Obsolete;
            if (!player.Active) return DevicePickupReason.Inactive;
            var piece = Snapshot.Catalog.Find(request.Intent.PieceId);
            if (piece == null) return DevicePickupReason.Invalid;
            if (piece.Level != Snapshot.Level) return DevicePickupReason.WrongLevel;
            if (Snapshot.HasPiece(piece.Id)) return DevicePickupReason.Duplicate;
            var accepted = new ulong[Snapshot.Count + 1];
            for (int i = 0; i < Snapshot.Count; ++i) accepted[i] = Snapshot[i];
            accepted[accepted.Length - 1] = piece.Id;
            Snapshot = new DeviceAssemblySnapshot(Snapshot.Catalog, Snapshot.Level, Snapshot.Epoch, true, accepted);
            SnapshotChanged?.Invoke(Snapshot);
            return DevicePickupReason.Accepted;
        }
        /// <summary>Solo R completo. Derribo y checkpoint únicamente actualizan la generación del jugador.</summary>
        public void RestartLevel(ulong epoch)
        {
            if (epoch <= Snapshot.Epoch) throw new ArgumentException("El reinicio requiere una época nueva.");
            Snapshot = new DeviceAssemblySnapshot(Snapshot.Catalog, Snapshot.Level, epoch, Snapshot.BlockingEnabled,
                Snapshot.Catalog?.InitialPieces(Snapshot.Level));
            _players.Clear();
            SnapshotChanged?.Invoke(Snapshot);
        }
    }
}
