using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>A/B original o colección A8. No conoce escena, reloj global ni assets.</summary>
    public sealed class MissionObjectives
    {
        private readonly ObjectiveId _firstId, _secondId;
        private readonly HoldActivation _first, _second;
        private ulong _revision;
        private ulong _lastTick;
        private bool _completed;
        private readonly MissionMilestone[] _milestones;
        private readonly bool[] _activated;
        private readonly List<ValidatedMilestone> _pendingMilestones = new List<ValidatedMilestone>();
        public ulong Epoch { get; private set; } = 1;
        public void Complete() => _completed = true;
        public event Action<ObjectiveStateChanged> ObjectiveStateChanged;
        public event Action<MissionSnapshot> SnapshotChanged;
        public MissionSnapshot Snapshot
        {
            get
            {
                if (_milestones == null) return new MissionSnapshot(State(_firstId, _first), State(_secondId, _second), _revision, epoch: Epoch);
                var states = new ObjectiveSnapshot[_milestones.Length];
                for (int i = 0; i < states.Length; ++i) states[i] = new ObjectiveSnapshot(_milestones[i], _activated[i]);
                return new MissionSnapshot(states, _revision, Epoch);
            }
        }

        public MissionObjectives(MissionMilestone[] milestones, ulong epoch = 1)
        {
            if (!MissionMilestone.IsValid(milestones) || epoch == 0) throw new ArgumentException("Colección A8 inválida.");
            _milestones = (MissionMilestone[])milestones.Clone();
            _activated = new bool[milestones.Length]; Epoch = epoch;
        }

        /// <summary>No encola eventos prematuros: la fuente debe validar después de la dependencia, en esta época.</summary>
        public bool TryValidate(in ValidatedMilestone signal)
        {
            if (_milestones == null || _completed || signal.Epoch != Epoch || signal.Tick < _lastTick) return false;
            int index = IndexOf(signal.Id);
            if (index < 0 || _activated[index] || _milestones[index].Source != signal.Source) return false;
            ObjectiveId dependency = _milestones[index].Dependency;
            if (dependency.IsValid && !_activated[IndexOf(dependency)]) return false;
            var previous = new ObjectiveSnapshot(_milestones[index], false);
            _activated[index] = true; _lastTick = signal.Tick;
            PublishIfChanged(previous, new ObjectiveSnapshot(_milestones[index], true), signal.Tick);
            return true;
        }

        /// <summary>Las fuentes se muestrean antes; la publicación espera al arbitraje de R del conductor.</summary>
        public bool QueueValidated(in ValidatedMilestone signal)
        {
            if (_milestones == null || _completed || signal.Epoch != Epoch || signal.Tick < _lastTick) return false;
            int index = IndexOf(signal.Id);
            if (index < 0 || _activated[index] || _milestones[index].Source != signal.Source) return false;
            foreach (var pending in _pendingMilestones) if (pending.Id == signal.Id) return false;
            _pendingMilestones.Add(signal); // Como máximo una entrada por ID: límite A8 de ocho.
            return true;
        }

        public void FlushValidated(in SimulationStep step, bool restarting = false)
        {
            if (_pendingMilestones.Count == 0) return;
            var pending = _pendingMilestones.ToArray();
            _pendingMilestones.Clear();
            if (restarting) return;
            foreach (var signal in pending) if (signal.Tick == step.Tick) TryValidate(signal);
        }

        public void ResetCollection(ulong epoch)
        {
            if (_milestones == null || epoch <= Epoch) throw new ArgumentException("El reinicio requiere una época nueva de colección.");
            Epoch = epoch; Array.Clear(_activated, 0, _activated.Length);
            _pendingMilestones.Clear();
            _revision = _lastTick = 0; _completed = false;
            SnapshotChanged?.Invoke(Snapshot);
        }

        private int IndexOf(ObjectiveId id)
        {
            for (int i = 0; i < _milestones.Length; ++i) if (_milestones[i].Id == id) return i;
            return -1;
        }

        public bool CanRestore(ulong[] activated)
        {
            if (activated == null) return false;
            var ids = new HashSet<ulong>(activated);
            if (ids.Count != activated.Length) return false;
            if (_milestones == null) return ids.Count <= 2 && ids.IsSubsetOf(new[] { _firstId.Value, _secondId.Value });
            foreach (ulong id in ids)
            {
                int index = IndexOf(new ObjectiveId(id));
                if (index < 0 || (_milestones[index].Dependency.IsValid && !ids.Contains(_milestones[index].Dependency.Value))) return false;
            }
            return true;
        }
        /// <summary>Publica una foto, sin simular E ni emitir ObjectiveStateChanged históricos.</summary>
        public void Restore(ulong[] activated)
        {
            if (!CanRestore(activated)) throw new ArgumentException("Objetivos persistentes incompatibles.");
            var ids = new HashSet<ulong>(activated); _pendingMilestones.Clear(); _completed = false; _lastTick = 0;
            if (_milestones == null) { _first.Restore(ids.Contains(_firstId.Value)); _second.Restore(ids.Contains(_secondId.Value)); }
            else for (int i = 0; i < _activated.Length; ++i) _activated[i] = ids.Contains(_milestones[i].Id.Value);
            _revision = checked(_revision + 1); SnapshotChanged?.Invoke(Snapshot);
        }

        public MissionObjectives(ObjectiveId first, ObjectiveId second, float holdDuration, ulong epoch = 1)
        {
            if (!first.IsValid || !second.IsValid || first == second)
                throw new ArgumentException("La misión requiere dos ObjectiveId válidos y distintos.");
            _firstId = first;
            _secondId = second;
            _first = new HoldActivation(holdDuration);
            _second = new HoldActivation(holdDuration);
            if (epoch == 0) throw new ArgumentException("Época inválida.");
            Epoch = epoch;
        }

        public ObjectiveSnapshot GetState(ObjectiveId id, PlayerId player)
        {
            if (_milestones != null)
            {
                int index = IndexOf(id);
                return index < 0 ? default : new ObjectiveSnapshot(_milestones[index], _activated[index]);
            }
            HoldActivation hold = Find(id);
            return hold == null ? default : new ObjectiveSnapshot(id, hold.IsActivated, hold.GetProgress(player));
        }

        public InteractionResult TryInteract(ObjectiveId id, in ValidatedInteraction interaction)
        {
            if (_completed) return new InteractionResult(id, InteractionReason.InactivePlayer);
            HoldActivation hold = Find(id);
            if (hold == null) return new InteractionResult(id, InteractionReason.UnknownObjective);
            ObjectiveSnapshot previous = State(id, hold);
            InteractionReason reason = hold.TryInteract(interaction);
            if (reason != InteractionReason.Invalid && reason != InteractionReason.Obsolete)
                _lastTick = Math.Max(_lastTick, interaction.Step.Tick);
            PublishIfChanged(previous, State(id, hold), interaction.Step.Tick);
            return new InteractionResult(id, reason, hold.GetProgress(interaction.Player));
        }

        public void CancelInteraction(ObjectiveId id, PlayerId player, ulong generation)
        {
            if (_completed) return;
            HoldActivation hold = Find(id);
            if (hold == null) return;
            ObjectiveSnapshot previous = State(id, hold);
            hold.CancelPlayer(player, generation);
            PublishIfChanged(previous, State(id, hold), _lastTick);
        }

        public void UnregisterPlayer(PlayerId player)
        {
            if (_milestones != null) return;
            ObjectiveSnapshot first = State(_firstId, _first), second = State(_secondId, _second);
            _first.UnregisterPlayer(player);
            _second.UnregisterPlayer(player);
            PublishIfChanged(first, State(_firstId, _first), _lastTick);
            PublishIfChanged(second, State(_secondId, _second), _lastTick);
        }

        public void EndStep(in SimulationStep step)
        {
            if (_completed) return;
            _lastTick = Math.Max(_lastTick, step.Tick);
            if (_milestones != null) return;
            EndObjective(_firstId, _first, step);
            EndObjective(_secondId, _second, step);
        }

        private void EndObjective(ObjectiveId id, HoldActivation hold, in SimulationStep step)
        {
            ObjectiveSnapshot previous = State(id, hold);
            hold.EndStep(step);
            PublishIfChanged(previous, State(id, hold), step.Tick);
        }

        private HoldActivation Find(ObjectiveId id) => id == _firstId ? _first : id == _secondId ? _second : null;
        private static ObjectiveSnapshot State(ObjectiveId id, HoldActivation hold)
            => new ObjectiveSnapshot(id, hold.IsActivated, hold.VisibleProgress);

        private void PublishIfChanged(ObjectiveSnapshot previous, ObjectiveSnapshot current, ulong tick)
        {
            if (previous.IsActivated == current.IsActivated && previous.Progress == current.Progress) return;
            _revision = checked(_revision + 1);
            ObjectiveStateChanged?.Invoke(new ObjectiveStateChanged(previous, current, tick, _revision));
            SnapshotChanged?.Invoke(Snapshot);
        }
    }
}
