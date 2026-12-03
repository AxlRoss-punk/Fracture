using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Vida individual de autoridad; no consulta la escena ni altera recargas.</summary>
    public sealed class PlayerLife
    {
        private readonly PlayerId _player;
        private readonly float _downedDuration, _graceDuration;
        private double _respawnAt, _graceUntil;
        private bool _blocked;
        public PlayerLifeState State { get; private set; } = PlayerLifeState.Active;
        public ulong Generation { get; private set; } = 1;
        public PlayerLifeSnapshot Snapshot => new PlayerLifeSnapshot(_player, State, Generation, _respawnAt, _graceUntil, _blocked);
        public event Action<PlayerLifeSnapshot> SnapshotChanged;
        public event Action<PlayerDowned> PlayerDowned;
        public event Action<PlayerRespawned> PlayerRespawned;

        public PlayerLife(PlayerId player, float downedDuration, float graceDuration)
        {
            if (!player.IsValid || !PlayerLifeData.ValidDuration(downedDuration) || !PlayerLifeData.ValidDuration(graceDuration))
                throw new ArgumentException("Jugador o duraciones de vida inválidos.");
            _player = player;
            _downedDuration = downedDuration;
            _graceDuration = graceDuration;
        }

        public bool IsCurrentGeneration(ulong generation) => State == PlayerLifeState.Active && generation == Generation;
        public bool HasGrace(double now) => State == PlayerLifeState.Active && now < _graceUntil;
        /// <summary>Una conexión nueva del mismo rol no reutiliza la generación de su avatar retirado.</summary>
        public void InvalidateGeneration(ulong floor)
        { Generation = checked(Math.Max(Generation, floor) + 1); SnapshotChanged?.Invoke(Snapshot); }
        /// <summary>B4 aplica tras colocar una pose libre; conserva el balance de gracia del SO de vida.</summary>
        public void RestoreSafe(double now)
        {
            if (!double.IsFinite(now) || now < 0) throw new ArgumentException("Reloj de restauración inválido.");
            Generation = checked(Generation + 1); State = PlayerLifeState.Active;
            _blocked = false; _respawnAt = 0; _graceUntil = now + _graceDuration;
            SnapshotChanged?.Invoke(Snapshot);
        }
        public bool CanRespawn(in SimulationStep step) => State == PlayerLifeState.Downed && step.Time + 0.000001d >= _respawnAt;

        public bool TryDown(PlayerDownedCause cause, in SimulationStep step)
        {
            if (State != PlayerLifeState.Active || (cause == PlayerDownedCause.Sentinel && HasGrace(step.Time))) return false;
            if (cause != PlayerDownedCause.Sentinel && cause != PlayerDownedCause.Fall) return false;
            BeginRespawn(step.Time + _downedDuration);
            PlayerDowned?.Invoke(new PlayerDowned(_player, cause, Generation, step));
            return true;
        }

        /// <summary>R solicita recolocación inmediata sin inventar un derribo por caída o Centinela.</summary>
        public void RequestCheckpoint(in SimulationStep step)
        {
            if (State == PlayerLifeState.Active) BeginRespawn(step.Time);
            else if (step.Time < _respawnAt)
            { _respawnAt = step.Time; SnapshotChanged?.Invoke(Snapshot); }
        }

        /// <summary>B5: R corto solo recoloca una vida activa; nunca adelanta el derribo.</summary>
        public bool RequestActiveCheckpoint(in SimulationStep step)
        {
            if (State != PlayerLifeState.Active) return false;
            RequestCheckpoint(step); return true;
        }

        private void BeginRespawn(double when)
        {
            Generation = checked(Generation + 1);
            State = PlayerLifeState.Downed;
            _respawnAt = when;
            _graceUntil = 0d;
            _blocked = false;
            SnapshotChanged?.Invoke(Snapshot);
        }

        public void SetRespawnBlocked(bool blocked)
        {
            if (State != PlayerLifeState.Downed || _blocked == blocked) return;
            _blocked = blocked;
            SnapshotChanged?.Invoke(Snapshot);
        }

        /// <summary>Solo después de colocar una pose libre. Una recuperación obsoleta no reactiva otra vida.</summary>
        public bool TryRespawn(CheckpointId checkpoint, ulong generation, in SimulationStep step)
        {
            if (!checkpoint.IsValid || generation != Generation || !CanRespawn(step)) return false;
            Generation = checked(Generation + 1);
            State = PlayerLifeState.Active;
            _blocked = false;
            _respawnAt = 0d;
            _graceUntil = step.Time + _graceDuration;
            SnapshotChanged?.Invoke(Snapshot);
            PlayerRespawned?.Invoke(new PlayerRespawned(_player, checkpoint, Generation, step));
            return true;
        }
    }
}
