using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Estado de sesión puro. Cada jugador acumula su propio intervalo continuo.</summary>
    public sealed class HoldActivation
    {
        private sealed class Hold
        {
            public ulong Generation, Tick;
            public double StartedAt, LastTime;
            public float Progress;
        }
        private readonly Dictionary<PlayerId, Hold> _players = new Dictionary<PlayerId, Hold>();
        private readonly double _duration;
        private bool _closed;
        private ulong _closedTick;
        public bool IsActivated { get; private set; }
        public float VisibleProgress
        {
            get
            {
                if (IsActivated) return 1f;
                float progress = 0f;
                foreach (Hold hold in _players.Values) progress = Math.Max(progress, hold.Progress);
                return progress;
            }
        }

        public HoldActivation(float duration)
        {
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0f)
                throw new ArgumentOutOfRangeException(nameof(duration));
            _duration = duration;
        }

        public float GetProgress(PlayerId player) => IsActivated ? 1f
            : _players.TryGetValue(player, out Hold hold) ? hold.Progress : 0f;

        public void Restore(bool activated)
        { _players.Clear(); IsActivated = activated; _closed = false; _closedTick = 0; }

        public InteractionReason TryInteract(in ValidatedInteraction interaction)
        {
            SimulationStep step = interaction.Step;
            if (!interaction.Player.IsValid || interaction.Generation == 0 || step.DeltaTime <= 0f)
                return InteractionReason.Invalid;
            if (_closed && step.Tick <= _closedTick) return InteractionReason.Obsolete;
            if (!_players.TryGetValue(interaction.Player, out Hold hold))
            {
                hold = new Hold { Generation = interaction.Generation, Tick = step.Tick,
                    StartedAt = step.Time, LastTime = step.Time };
                _players.Add(interaction.Player, hold);
            }
            else
            {
                if (interaction.Generation < hold.Generation || step.Tick < hold.Tick
                    || step.Time < hold.LastTime)
                    return InteractionReason.Obsolete;
                if (interaction.Generation == hold.Generation && step.Tick == hold.Tick)
                {
                    // Un duplicado no añade delta; soltar en este paso sí cancela su intervalo.
                    if (!interaction.Held) hold.Progress = 0f;
                    return IsActivated ? InteractionReason.AlreadyActive
                        : !interaction.Held ? InteractionReason.Interrupted : InteractionReason.Obsolete;
                }
                bool continuous = interaction.Generation == hold.Generation
                    && step.Tick - hold.Tick == 1 && hold.Progress > 0f;
                if (!continuous) hold.StartedAt = step.Time;
                hold.Generation = interaction.Generation;
                hold.Tick = step.Tick;
                hold.LastTime = step.Time;
            }
            if (IsActivated) return InteractionReason.AlreadyActive;
            if (!interaction.Held)
            {
                hold.Progress = 0f;
                return InteractionReason.Interrupted;
            }
            double elapsed = step.Time + step.DeltaTime - hold.StartedAt;
            // Tolerancia de redondeo del delta float (50 pasos de 0,02 s deben completar 1 s).
            if (_duration == 0d || elapsed + 0.0000001d >= _duration)
            {
                IsActivated = true;
                return InteractionReason.Activated;
            }
            hold.Progress = (float)Math.Max(0d, Math.Min(1d, elapsed / _duration));
            return InteractionReason.InProgress;
        }

        public void CancelPlayer(PlayerId player, ulong generation)
        {
            if (_players.TryGetValue(player, out Hold hold) && hold.Generation == generation)
                hold.Progress = 0f;
        }

        public void UnregisterPlayer(PlayerId player) => _players.Remove(player);

        /// <summary>Llamar una vez DESPUÉS de todos los jugadores, incluso si ninguno interactúa.</summary>
        public void EndStep(in SimulationStep step)
        {
            if (step.DeltaTime <= 0f) throw new ArgumentException("Paso sin inicializar.", nameof(step));
            if (_closed && step.Tick <= _closedTick) return;
            _closed = true;
            _closedTick = step.Tick;
            foreach (Hold hold in _players.Values)
                if (hold.Tick != step.Tick) hold.Progress = 0f;
        }
    }
}
