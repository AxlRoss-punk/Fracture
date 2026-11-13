using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CoopReentryObjectivesTests
    {
        [Test]
        public void LeavingDiscardsOnlyOwnHoldAndNewLifeGenerationOneCanInteract()
        {
            var p1 = new PlayerId(1); var p2 = new PlayerId(2);
            var first = new ObjectiveId(1); var second = new ObjectiveId(2);
            var mission = new MissionObjectives(first, second, 1f);
            mission.TryInteract(first, new ValidatedInteraction(p1, 9, new SimulationStep(1, 0.1f, 1), true));
            mission.TryInteract(first, new ValidatedInteraction(p2, 3, new SimulationStep(1, 0.1f, 1), true));
            mission.UnregisterPlayer(p2);
            Assert.That(mission.GetState(first, p2).Progress, Is.Zero);
            Assert.That(mission.GetState(first, p1).Progress, Is.GreaterThan(0));
            var result = mission.TryInteract(first, new ValidatedInteraction(p2, 1, new SimulationStep(2, 0.1f, 1.1), true));
            Assert.That(result.Reason, Is.EqualTo(InteractionReason.InProgress));
        }

        [Test]
        public void LeavingDoesNotUndoAnActivatedObjectiveOrItsExit()
        {
            var player = new PlayerId(2); var first = new ObjectiveId(1); var second = new ObjectiveId(2);
            var mission = new MissionObjectives(first, second, 0f);
            var interaction = new ValidatedInteraction(player, 1, new SimulationStep(1, 0.02f, 1), true);
            mission.TryInteract(first, interaction); mission.TryInteract(second, interaction);
            mission.UnregisterPlayer(player); mission.UnregisterPlayer(player);
            Assert.That(mission.Snapshot.ActivatedCount, Is.EqualTo(2));
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
        }
    }
}
