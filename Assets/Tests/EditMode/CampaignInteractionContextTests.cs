using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignInteractionContextTests
    {
        private sealed class Target : IInteractable, ICampaignActionTarget
        {
            public ObjectiveId Id => new ObjectiveId(1001);
            public EntityId ActionTargetId => new EntityId(1001);
            public ulong ActionTargetGeneration { get; set; } = 2;
            public string DisplayName => "Parte";
            public int Calls;
            public CampaignActionContext AcceptedContext;
            public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, false, 0);
            public InteractionResult TryInteract(in ValidatedInteraction interaction)
            { ++Calls; AcceptedContext = interaction.Context; return new InteractionResult(Id, InteractionReason.Activated); }
            public void CancelInteraction(PlayerId player, ulong generation) { }
        }
        private sealed class World : IInteractionWorld
        {
            public readonly Target Target = new Target();
            public InteractionQueryResult Query(in InteractionQuery query)
                => new InteractionQueryResult(InteractionQueryReason.Valid, Target, distance: 1);
        }
        [TestCase(2UL, true)] [TestCase(1UL, false)] [TestCase(0UL, false)]
        public void RegeneratedTargetRequiresTheGenerationActuallyObservedByTheRequester(ulong generation, bool accepted)
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 10); var world = new World();
            var service = new InteractionService(new PlayerId(1), world, 3); service.BindCampaign(ports);
            var context = ports.Context(new CommandId(service.Player, 1, service.Generation), new EntityId(1001), generation);
            var input = new PlayerInputFrame(default, 0, 0, false, false, 0, interactHeld: true);
            var result = service.SimulateCampaign(input, service.Generation, Vector3.zero, Vector3.forward,
                new SimulationStep(1, .02f, .02), context);
            Assert.That(result.Accepted, Is.EqualTo(accepted)); Assert.That(world.Target.Calls, Is.EqualTo(accepted ? 1 : 0));
            if (accepted) Assert.That(world.Target.AcceptedContext, Is.EqualTo(context));
        }
        [Test]
        public void RestoreInvalidatesHeldInteractionAndOldLegacyEntryCannotBypassScope()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 10); var world = new World();
            var service = new InteractionService(new PlayerId(1), world, 3); service.BindCampaign(ports);
            var context = ports.Context(new CommandId(service.Player, 1, service.Generation), new EntityId(1001), 2);
            ports.InvalidateWorld(2); ports.ResumeAfterRestore();
            var input = new PlayerInputFrame(default, 0, 0, false, false, 0, interactHeld: true);
            var step = new SimulationStep(1, .02f, .02);
            Assert.That(service.SimulateCampaign(input, service.Generation, Vector3.zero, Vector3.forward, step, context).Reason,
                Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(service.Simulate(input, service.Generation, Vector3.zero, Vector3.forward, step).Reason,
                Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(world.Target.Calls, Is.Zero);
            Assert.That(ports.Budget.TryReserve(context, AbilityKind.Push, out _), Is.False);
        }
    }
}
