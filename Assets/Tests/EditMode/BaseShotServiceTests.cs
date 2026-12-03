using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class BaseShotServiceTests
    {
        private sealed class World : IBaseShotWorld
        {
            public bool IsConfigured => true;
            public int Shots;
            public BaseShotResult Fire(Vector3 origin, Vector3 direction, in BaseShotSettings settings, in CampaignActionContext context, in SimulationStep step)
            { ++Shots; return new BaseShotResult(BaseShotReason.Accepted, origin + direction * settings.Range, true); }
        }
        private static CampaignRuntimePorts Scope() => new CampaignRuntimePorts(D058TestData.Profile(CampaignSystems.BossPermissions), 1);
        private static CampaignActionContext Context(ulong sequence, ulong epoch = 1, ulong generation = 1)
            => new CampaignActionContext(1, epoch, new CommandId(new PlayerId(1), sequence, generation));
        private static BaseShotService Service(CampaignRuntimePorts scope, World world)
            => new BaseShotService(scope, new PlayerId(1), world, new BaseShotSettings(12, .4f, 3, 15, 1.5f));
        [Test] public void StartsWithoutPhysicsPermissionsAndNeverUsesTheEnergyBudget()
        {
            // El puerto por defecto rechaza gastos cuando Energy está activo y B2 aún no lo conectó.
            var scope = new CampaignRuntimePorts(D058TestData.Profile(CampaignSystems.BossPermissions | CampaignSystems.Energy), 1);
            var world = new World(); var service = Service(scope, world);
            Assert.That(scope.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.None));
            Assert.That(service.Fire(Context(1), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(0, .02f, 0)).Accepted, Is.True);
            Assert.That(world.Shots, Is.EqualTo(1));
        }
        [Test] public void DuplicateAndCooldownRequestsDoNotFireAndCooldownDoesNotQueueShots()
        {
            var scope = Scope(); var world = new World(); var service = Service(scope, world);
            service.Fire(Context(1), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(0, .02f, 0));
            Assert.That(service.Fire(Context(1), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, .02)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            Assert.That(service.Fire(Context(2), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, .02)).Reason, Is.EqualTo(BaseShotReason.Cooldown));
            Assert.That(service.Fire(Context(2), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(20, .02f, .4)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            Assert.That(service.Fire(Context(3), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(20, .02f, .4)).Accepted, Is.True);
            Assert.That(world.Shots, Is.EqualTo(2));
        }
        [Test] public void InvalidatedWorldAndOldLifeCannotFire()
        {
            var scope = Scope(); var world = new World(); var service = Service(scope, world);
            Assert.That(service.Fire(Context(1), 2, true, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, .02)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            scope.InvalidateWorld(2);
            Assert.That(service.Fire(Context(1, 2), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, .02)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            scope.ResumeAfterRestore();
            Assert.That(service.Fire(Context(1), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(1, .02f, .02)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            Assert.That(world.Shots, Is.Zero);
        }
        [Test] public void BaseSelectionIsExplicitAndLegacySelectionIsUnchanged()
        {
            var selection = new AbilitySelection(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.Select(AbilityKind.BaseShot); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SetPermissionPolicy(new AbilityPermissionPolicy(new AbilityPermissionSnapshot(0, 1)));
            selection.SetBaseShotAvailable(true); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.BaseShot));
            selection.SetPermissionPolicy(new AbilityPermissionPolicy(new AbilityPermissionSnapshot((AbilityPermissionMask)3, 2)));
            selection.Select(AbilityKind.Gravity); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            selection.Select(AbilityKind.BaseShot); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.BaseShot));
        }
        [Test] public void AnOlderTickCannotApplyANewerSequenceEvenWithLaterTime()
        {
            var world = new World(); var service = Service(Scope(), world);
            service.Fire(Context(1), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(20, .02f, 1));
            Assert.That(service.Fire(Context(2), 1, true, Vector3.zero, Vector3.forward, new SimulationStep(19, .02f, 2)).Reason, Is.EqualTo(BaseShotReason.Obsolete));
            Assert.That(world.Shots, Is.EqualTo(1));
        }
    }
}
