using System;
using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Dos objetivos persistentes por sesión. No conoce escena, reloj global ni assets.</summary>
    public sealed class MissionObjectives
    {
        private readonly ObjectiveId _firstId, _secondId;
        private readonly HoldActivation _first, _second;
        private ulong _revision;
        private ulong _lastTick;
        private bool _completed;
        public void Complete() => _completed = true;
        public event Action<ObjectiveStateChanged> ObjectiveStateChanged;
        public event Action<MissionSnapshot> SnapshotChanged;
        public MissionSnapshot Snapshot => new MissionSnapshot(State(_firstId, _first),
            State(_secondId, _second), _revision);

        public MissionObjectives(ObjectiveId first, ObjectiveId second, float holdDuration)
        {
            if (!first.IsValid || !second.IsValid || first == second)
                throw new ArgumentException("La misión requiere dos ObjectiveId válidos y distintos.");
            _firstId = first;
            _secondId = second;
            _first = new HoldActivation(holdDuration);
            _second = new HoldActivation(holdDuration);
        }

        public ObjectiveSnapshot GetState(ObjectiveId id, PlayerId player)
        {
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
