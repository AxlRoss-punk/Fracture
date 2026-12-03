using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class EnvironmentalTrapInteractionTests
    {
        private sealed class Target : IPressInteractable, ICampaignActionTarget
        {
            public ObjectiveId Id => new ObjectiveId(50);
            public string DisplayName => "Trampa";
            public EntityId ActionTargetId => new EntityId(50);
            public ulong ActionTargetGeneration { get; private set; } = 1;
            public int Activations;
            public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, false, 0);
            public InteractionResult TryInteract(in ValidatedInteraction input)
            { ++Activations; ++ActionTargetGeneration; return new InteractionResult(Id, InteractionReason.Activated); }
            public void CancelInteraction(PlayerId player, ulong generation) { }
        }
        private sealed class World : IInteractionWorld
        {
            public readonly Target Target = new Target();
            public InteractionQueryResult Query(in InteractionQuery query) => new InteractionQueryResult(InteractionQueryReason.Valid, Target, Vector3.zero, 1f);
        }
        private static InteractionResult Use(InteractionService service, CampaignRuntimePorts scope, ulong tick, bool held, ulong targetGeneration)
        {
            var input = new PlayerInputFrame(default, 0, 0, false, false, 0, interactHeld: held);
            var context = scope.Context(new CommandId(service.Player, tick, service.Generation), new EntityId(50), targetGeneration);
            return service.SimulateCampaign(input, service.Generation, Vector3.zero, Vector3.forward, new SimulationStep(tick, .02f, tick * .02), context);
        }
        [Test] public void LosingSimultaneousOperatorCannotRearmByHoldingEAfterReceivingTheNewGeneration()
        {
            var scope = new CampaignRuntimePorts(D058TestData.Profile(CampaignSystems.BossPermissions), 1); var world = new World();
            var first = new InteractionService(new PlayerId(1), world, 3f); var second = new InteractionService(new PlayerId(2), world, 3f);
            first.BindCampaign(scope); second.BindCampaign(scope);
            Use(first, scope, 1, false, 1); Use(second, scope, 1, false, 1);
            Assert.That(Use(first, scope, 2, true, 1).Reason, Is.EqualTo(InteractionReason.Activated));
            Assert.That(Use(second, scope, 2, true, 1).Reason, Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(Use(second, scope, 3, true, 2).Reason, Is.EqualTo(InteractionReason.Interrupted));
            Assert.That(world.Target.Activations, Is.EqualTo(1));
            Use(second, scope, 4, false, 2);
            Assert.That(Use(second, scope, 5, true, 2).Reason, Is.EqualTo(InteractionReason.Activated));
            Assert.That(world.Target.Activations, Is.EqualTo(2));
        }
        [Test] public void SpawningWithEHeldRequiresReleaseBeforeAnInstantAction()
        {
            var scope = new CampaignRuntimePorts(D058TestData.Profile(CampaignSystems.BossPermissions), 1); var world = new World();
            var service = new InteractionService(new PlayerId(1), world, 3f); service.BindCampaign(scope);
            Assert.That(Use(service, scope, 1, true, 1).Reason, Is.EqualTo(InteractionReason.Interrupted)); Assert.That(world.Target.Activations, Is.Zero);
            Use(service, scope, 2, false, 1);
            Assert.That(Use(service, scope, 3, true, 1).Reason, Is.EqualTo(InteractionReason.Activated));
        }
    }
}
