using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class AbilityServiceTests
    {
        private sealed class Target : IManipulable
        {
            public EntityId Id => new EntityId(7);
            public ManipulationCapabilities Capabilities => ManipulationCapabilities.Push;
        }

        private sealed class World : IManipulationWorld
        {
            public TargetQueryReason QueryReason = TargetQueryReason.Valid;
            public ActionReason ApplyReason = ActionReason.Accepted;
            public int Applications;
            public Vector3 Origin;
            public TargetQueryResult Query(in TargetQuery query)
            {
                Origin = query.Origin;
                return new TargetQueryResult(QueryReason, new Target());
            }
            public ManipulationResult Apply(in ValidatedManipulation manipulation)
            {
                ++Applications;
                return new ManipulationResult(ApplyReason);
            }
        }

        private AbilityData _data;
        private World _world;
        private AbilityService _service;
        private readonly PlayerId _player = new PlayerId(1);

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<AbilityData>();
            _world = new World();
            _service = new AbilityService(_player, _world, _data);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        private AbilityRequest Request(ulong sequence, ulong generation = 1)
            => new AbilityRequest(new CommandId(_player, sequence, generation), AbilityKind.Push,
                Vector3.forward, new EntityId(999));

        private ActionResult Use(ulong sequence, double time, ulong generation = 1)
            => _service.Simulate(Request(sequence, generation), Vector3.up, Vector3.forward,
                new SimulationStep((ulong)(time * 100), 0.02f, time));

        [Test]
        public void Cooldown_RejectsBeforeExpiry_AcceptsAtExpiry_RejectDoesNotExtendIt()
        {
            Assert.That(Use(1, 0).Accepted, Is.True);
            double readyAt = _service.State.ReadyAt;
            Assert.That(Use(2, readyAt - 0.01).Reason, Is.EqualTo(ActionReason.Cooldown));
            Assert.That(_service.State.ReadyAt, Is.EqualTo(readyAt));
            Assert.That(Use(3, readyAt).Accepted, Is.True);
            Assert.That(_world.Applications, Is.EqualTo(2));
        }

        [TestCase(5ul)]
        [TestCase(4ul)]
        public void DuplicateOrEarlierSequence_NeverAppliesTwice(ulong sequence)
        {
            Assert.That(Use(5, 0).Accepted, Is.True);
            Assert.That(Use(sequence, 2).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(_world.Applications, Is.EqualTo(1));
        }

        [Test]
        public void RejectedCommand_CannotBecomeValidOnRetry()
        {
            _world.QueryReason = TargetQueryReason.NoTarget;
            Assert.That(Use(1, 0).Reason, Is.EqualTo(ActionReason.NoTarget));
            _world.QueryReason = TargetQueryReason.Valid;
            Assert.That(Use(1, 1).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(2, 1).Accepted, Is.True);
            Assert.That(_world.Applications, Is.EqualTo(1));
        }

        [TestCase(TargetQueryReason.BlockedByGeometry, ActionReason.Blocked)]
        [TestCase(TargetQueryReason.OutOfRange, ActionReason.OutOfRange)]
        [TestCase(TargetQueryReason.MissingCapability, ActionReason.MissingCapability)]
        [TestCase(TargetQueryReason.NoTarget, ActionReason.NoTarget)]
        public void QueryRejection_DoesNotConsumeCooldown(TargetQueryReason queryReason, ActionReason expected)
        {
            _world.QueryReason = queryReason;
            Assert.That(Use(1, 0).Reason, Is.EqualTo(expected));
            Assert.That(_service.State.ReadyAt, Is.Zero);
            Assert.That(_world.Applications, Is.Zero);
            _world.QueryReason = TargetQueryReason.Valid;
            Assert.That(Use(2, 0).Accepted, Is.True);
        }

        [Test]
        public void ApplyRejection_DoesNotConsumeCooldown()
        {
            _world.ApplyReason = ActionReason.ExcessiveMass;
            Assert.That(Use(1, 0).Reason, Is.EqualTo(ActionReason.ExcessiveMass));
            Assert.That(_service.State.ReadyAt, Is.Zero);
            _world.ApplyReason = ActionReason.Accepted;
            Assert.That(Use(2, 0).Accepted, Is.True);
        }

        [Test]
        public void SuggestedTarget_IsNotPermission_UsesAuthoritativeOrigin()
        {
            ActionResult result = Use(1, 0);
            Assert.That(result.Accepted, Is.True);
            Assert.That(result.Target, Is.EqualTo(new EntityId(7)));
            Assert.That(_world.Origin, Is.EqualTo(Vector3.up));
        }

        [Test]
        public void ForeignPlayer_CannotConsumeLocalSequence_EqualSequencesAreIndependent()
        {
            var foreign = new AbilityRequest(new CommandId(new PlayerId(2), 100, 1),
                AbilityKind.Push, Vector3.forward);
            Assert.That(_service.Simulate(foreign, Vector3.zero, Vector3.forward,
                new SimulationStep(0, 0.02f, 0)).Reason, Is.EqualTo(ActionReason.Invalid));
            var other = new AbilityService(new PlayerId(2), _world, _data);
            var otherRequest = new AbilityRequest(new CommandId(new PlayerId(2), 1, 1),
                AbilityKind.Push, Vector3.forward);
            Assert.That(other.Simulate(otherRequest, Vector3.zero, Vector3.forward,
                new SimulationStep(0, 0.02f, 0)).Accepted, Is.True);
            Assert.That(Use(1, 0).Accepted, Is.True);
            Assert.That(_world.Applications, Is.EqualTo(2));
        }

        [Test]
        public void DownAndRespawn_InvalidatePendingCommands_PreserveCooldownAndSequence()
        {
            Assert.That(Use(1, 0).Accepted, Is.True);
            double readyAt = _service.State.ReadyAt;
            _service.SetActive(false);
            Assert.That(Use(2, 0.1, 1).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(2, 0.1, _service.Generation).Reason, Is.EqualTo(ActionReason.Downed));
            ulong downGeneration = _service.Generation;
            _service.SetActive(true);
            Assert.That(Use(3, 0.2, downGeneration).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(3, 0.2, _service.Generation).Reason, Is.EqualTo(ActionReason.Cooldown));
            Assert.That(_service.State.ReadyAt, Is.EqualTo(readyAt));
            Assert.That(Use(4, readyAt, _service.Generation).Accepted, Is.True);
        }

        [Test]
        public void Events_ResolveEveryRequest_StateChangesOnlyOnAcceptanceOrLifecycle()
        {
            var results = new List<ActionResult>();
            var states = new List<AbilityState>();
            _service.AbilityResolved += results.Add;
            _service.AbilityStateChanged += states.Add;
            Use(1, 0);
            Use(1, 1);
            _service.SetActive(false);
            _service.SetActive(true);
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(states.Count, Is.EqualTo(3));
            Assert.That(states[0].ReadyAt, Is.EqualTo(_data.Cooldown));
            Assert.That(states[1].IsActive, Is.False);
        }

        [Test]
        public void InvalidAim_RejectsWithoutApplyingOrConsumingCooldown()
        {
            ulong sequence = 0;
            foreach (Vector3 direction in new[] { Vector3.zero, Vector3.right,
                new Vector3(float.NaN, 0, 1), new Vector3(float.PositiveInfinity, 0, 1) })
            {
                var request = new AbilityRequest(new CommandId(_player, ++sequence, 1),
                    AbilityKind.Push, direction);
                Assert.That(_service.Simulate(request, Vector3.zero, Vector3.forward,
                    new SimulationStep(0, 0.02f, 0)).Reason, Is.EqualTo(ActionReason.Invalid));
            }
            Assert.That(_world.Applications, Is.Zero);
            Assert.That(_service.State.ReadyAt, Is.Zero);
        }

        [Test]
        public void BackwardStep_AndDefaultStep_RejectWithoutApplying()
        {
            Assert.That(Use(1, 1).Accepted, Is.True);
            Assert.That(Use(2, 0.9).Reason, Is.EqualTo(ActionReason.Invalid));
            Assert.That(_service.Simulate(Request(3), Vector3.zero, Vector3.forward,
                default).Reason, Is.EqualTo(ActionReason.Invalid));
            Assert.That(_world.Applications, Is.EqualTo(1));
        }

        [Test]
        public void CommandIdentity_IncludesPlayerSequenceAndLifeGeneration()
        {
            var original = new CommandId(new PlayerId(1), 5, 1);
            Assert.That(original, Is.EqualTo(new CommandId(new PlayerId(1), 5, 1)));
            Assert.That(original, Is.Not.EqualTo(new CommandId(new PlayerId(2), 5, 1)));
            Assert.That(original, Is.Not.EqualTo(new CommandId(new PlayerId(1), 6, 1)));
            Assert.That(original, Is.Not.EqualTo(new CommandId(new PlayerId(1), 5, 2)));
            Assert.That(default(CommandId).IsValid, Is.False);
        }

        [TestCase("_cooldown", -1f)]
        [TestCase("_impulse", 0f)]
        [TestCase("_maxSpeed", float.NaN)]
        [TestCase("_maxMass", float.PositiveInfinity)]
        public void InvalidBalance_IsRejectedAtConfiguration(string field, float value)
        {
            typeof(AbilityData).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, value);
            Assert.That(_data.IsValid, Is.False);
            Assert.Throws<System.ArgumentException>(() => new AbilityService(_player, _world, _data));
        }
    }
}
