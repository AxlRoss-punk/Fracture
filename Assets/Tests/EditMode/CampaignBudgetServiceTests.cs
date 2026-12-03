using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignBudgetServiceTests
    {
        private sealed class Target : IManipulable
        { public EntityId Id => new EntityId(7); public ManipulationCapabilities Capabilities => ManipulationCapabilities.Push; }
        private sealed class World : IManipulationWorld
        {
            public ActionReason Reason = ActionReason.Accepted;
            public bool Throws;
            public int Applications;
            public TargetQueryResult Query(in TargetQuery query) => new TargetQueryResult(TargetQueryReason.Valid, new Target());
            public ManipulationResult Apply(in ValidatedManipulation manipulation)
            { ++Applications; if (Throws) throw new InvalidOperationException(); return new ManipulationResult(Reason); }
        }
        private sealed class Budget : IActionBudget
        {
            public bool Available = true;
            public int Reservations, Commits, Cancels;
            public bool TryReserve(in CampaignActionContext context, AbilityKind ability, out ActionBudgetReservation reservation)
            { ++Reservations; reservation = Available ? new ActionBudgetReservation(1, context) : default; return Available; }
            public void Commit(in ActionBudgetReservation reservation) => ++Commits;
            public void Cancel(in ActionBudgetReservation reservation) => ++Cancels;
            public void Invalidate(ulong runId, ulong epoch) { }
        }
        private AbilityData _data;
        private World _world;
        private Budget _budget;
        private CampaignRuntimePorts _ports;
        private AbilityService _service;
        [SetUp] public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<AbilityData>(); _world = new World(); _budget = new Budget();
            _ports = new CampaignRuntimePorts(D058TestData.Profile(), 10);
            var permissions = new D058PermissionSource(); permissions.Set(AbilityPermissionMask.Push);
            _ports.BindPermissions(permissions); _ports.BindBudget(_budget);
            _service = new AbilityService(new PlayerId(1), _world, _data); _service.BindCampaign(_ports);
        }
        [TearDown] public void TearDown() { _service.BindCampaign(null); UnityEngine.Object.DestroyImmediate(_data); }
        private ActionResult Use(ulong sequence = 1, CampaignActionContext? context = null)
        {
            var id = new CommandId(new PlayerId(1), sequence, _service.Generation);
            var request = new AbilityRequest(id, AbilityKind.Push, Vector3.forward, context: context ?? _ports.Context(id));
            return _service.Simulate(request, Vector3.zero, Vector3.forward, new SimulationStep(sequence, .02f, sequence));
        }
        [Test]
        public void AcceptedActionCommitsOnceAndDuplicateDoesNotReserveAgain()
        {
            Assert.That(Use().Accepted, Is.True); Assert.That(Use().Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(_budget.Reservations, Is.EqualTo(1)); Assert.That(_budget.Commits, Is.EqualTo(1));
            Assert.That(_budget.Cancels, Is.Zero); Assert.That(_world.Applications, Is.EqualTo(1));
        }
        [TestCase(false)] [TestCase(true)]
        public void WorldRejectionOrExceptionCancelsTheReservationWithoutCooldown(bool throws)
        {
            _world.Reason = ActionReason.ExcessiveMass; _world.Throws = throws;
            if (throws) Assert.Throws<InvalidOperationException>(() => Use());
            else Assert.That(Use().Reason, Is.EqualTo(ActionReason.ExcessiveMass));
            Assert.That(_budget.Cancels, Is.EqualTo(1)); Assert.That(_budget.Commits, Is.Zero);
            Assert.That(_service.State.ReadyAt, Is.Zero);
        }
        [Test]
        public void InsufficientResourcesDoNotApplyConsumeCooldownOrBecomeAValidRetry()
        {
            _budget.Available = false; Assert.That(Use().Reason, Is.EqualTo(ActionReason.InsufficientResource));
            Assert.That(_world.Applications, Is.Zero); Assert.That(_service.State.ReadyAt, Is.Zero);
            _budget.Available = true; Assert.That(Use().Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
        }
        [Test]
        public void OldEpochLifeOrMissingContextNeverReserveOrApply()
        {
            var id = new CommandId(new PlayerId(1), 1, 1);
            var context = _ports.Context(id); _ports.InvalidateWorld(2); _ports.ResumeAfterRestore();
            Assert.That(Use(context: context).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(context: default(CampaignActionContext)).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            _service.SetActive(false); _service.SetActive(true);
            Assert.That(Use(context: new CampaignActionContext(10, 2, id)).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(_budget.Reservations, Is.Zero); Assert.That(_world.Applications, Is.Zero);
        }
        [Test]
        public void LegacyPiecePublicationCannotOverrideExplicitD058PermissionSource()
        {
            _ports.BindPermissions(null); _service.SetDevicePermissions(DeviceAssemblySnapshot.Unrestricted);
            Assert.That(Use().Reason, Is.EqualTo(ActionReason.AbilityLocked)); Assert.That(_budget.Reservations, Is.Zero);
        }
    }
}
