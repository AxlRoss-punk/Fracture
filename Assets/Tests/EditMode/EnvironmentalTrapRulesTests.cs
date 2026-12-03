using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EnvironmentalTrapRulesTests
    {
        private static ValidatedInteraction Input(ulong targetGeneration = 1, ulong epoch = 1, ulong player = 1, ulong generation = 1)
        {
            var command = new CommandId(new PlayerId(player), 1, generation);
            return new ValidatedInteraction(command.Player, generation, new SimulationStep(1, .02f, .02), true,
                context: new CampaignActionContext(1, epoch, command, new EntityId(50), targetGeneration));
        }
        [Test] public void MissedTrapCanAlwaysBeRearmedWhenPoseIsFreeAndEReleased()
        {
            var trap = new EnvironmentalTrapRules(1, 1, new EntityId(50));
            Assert.That(trap.TryActivate(Input(), true, true), Is.EqualTo(InteractionReason.Activated)); Assert.That(trap.Armed, Is.False);
            trap.Release(new PlayerId(1));
            Assert.That(trap.TryActivate(Input(2), true, false), Is.EqualTo(InteractionReason.Blocked)); Assert.That(trap.Generation, Is.EqualTo(2));
            trap.Release(new PlayerId(1));
            Assert.That(trap.TryActivate(Input(2), true, true), Is.EqualTo(InteractionReason.Activated)); Assert.That(trap.Armed, Is.True);
            trap.Release(new PlayerId(1));
            Assert.That(trap.TryActivate(Input(3), true, true), Is.EqualTo(InteractionReason.Activated)); Assert.That(trap.Armed, Is.False);
        }
        [Test] public void SimultaneousOperatorsAndHeldKeyCannotToggleTwice()
        {
            var trap = new EnvironmentalTrapRules(1, 1, new EntityId(50)); trap.TryActivate(Input(), true, true);
            Assert.That(trap.TryActivate(Input(player: 2), true, true), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(trap.TryActivate(Input(2), true, true), Is.EqualTo(InteractionReason.Interrupted));
            Assert.That(trap.Armed, Is.False); Assert.That(trap.Generation, Is.EqualTo(2));
        }
        [Test] public void OldWorldAndTargetGenerationsOrClosedAdmissionCannotActivate()
        {
            var trap = new EnvironmentalTrapRules(1, 2, new EntityId(50));
            Assert.That(trap.TryActivate(Input(), true, true), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(trap.TryActivate(Input(2, 2), true, true), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(trap.TryActivate(Input(1, 2), false, true), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(trap.Armed, Is.True);
        }
    }
}
