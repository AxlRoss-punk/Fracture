using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class MultipleAbilitiesTests
    {
        private sealed class Target : IManipulable
        {
            public EntityId Id => new EntityId(1);
            public ManipulationCapabilities Capabilities => ManipulationCapabilities.Push | ManipulationCapabilities.Gravity;
        }

        private sealed class World : IManipulationWorld
        {
            public TargetQuery LastQuery;
            public ValidatedManipulation LastApplication;
            public ActionReason ApplyReason = ActionReason.Accepted;
            public int Applications;
            public TargetQueryResult Query(in TargetQuery query)
            {
                LastQuery = query;
                return new TargetQueryResult(TargetQueryReason.Valid, new Target());
            }
            public ManipulationResult Apply(in ValidatedManipulation manipulation)
            {
                LastApplication = manipulation;
                ++Applications;
                return new ManipulationResult(ApplyReason);
            }
        }

        private AbilityData _push, _gravity;
        private World _world;
        private AbilityService _service;

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            _push = ScriptableObject.CreateInstance<AbilityData>();
            _gravity = ScriptableObject.CreateInstance<AbilityData>();
            SetField(_gravity, "_capability", ManipulationCapabilities.Gravity);
            SetField(_gravity, "_cooldown", 1.5f);
            SetField(_gravity, "_maxMass", 100f);
            _world = new World();
            _service = new AbilityService(new PlayerId(1), _world, _push, _gravity);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_push);
            Object.DestroyImmediate(_gravity);
        }

        private ActionResult Use(AbilityKind kind, ulong sequence, double time, ulong generation = 1)
            => _service.Simulate(new AbilityRequest(new CommandId(new PlayerId(1), sequence, generation),
                kind, Vector3.forward), Vector3.zero, Vector3.forward,
                new SimulationStep((ulong)(time * 50), 0.02f, time));

        [Test]
        public void Cooldowns_AreIndependent_AndEmitTheAffectedAbility()
        {
            var states = new List<AbilityState>();
            _service.AbilityStateChanged += states.Add;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            Assert.That(Use(AbilityKind.Push, 2, 0).Accepted, Is.True);
            Assert.That(Use(AbilityKind.Gravity, 3, 0.6).Reason, Is.EqualTo(ActionReason.Cooldown));
            Assert.That(Use(AbilityKind.Push, 4, _push.Cooldown).Accepted, Is.True);
            Assert.That(_service.GetState(AbilityKind.Gravity).ReadyAt, Is.EqualTo(1.5));
            Assert.That(Use(AbilityKind.Gravity, 5, 1.5).Accepted, Is.True);
            Assert.That(states.Count, Is.EqualTo(4));
            Assert.That(states[0].Kind, Is.EqualTo(AbilityKind.Gravity));
            Assert.That(states[1].Kind, Is.EqualTo(AbilityKind.Push));
            Assert.That(states[3].ReadyAt, Is.EqualTo(3));
        }

        [Test]
        public void DuplicateSequence_CannotSwitchAbilityToApplyTwice()
        {
            Assert.That(Use(AbilityKind.Push, 1, 0).Accepted, Is.True);
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(_world.Applications, Is.EqualTo(1));
            Assert.That(_service.GetState(AbilityKind.Gravity).ReadyAt, Is.Zero);
        }

        [Test]
        public void RejectedGravity_DoesNotConsumeEitherCooldown_AndCannotBeRetried()
        {
            _world.ApplyReason = ActionReason.ExcessiveMass;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Reason, Is.EqualTo(ActionReason.ExcessiveMass));
            _world.ApplyReason = ActionReason.Accepted;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(_service.GetState(AbilityKind.Push).ReadyAt, Is.Zero);
            Assert.That(_service.GetState(AbilityKind.Gravity).ReadyAt, Is.Zero);
            Assert.That(Use(AbilityKind.Gravity, 2, 0).Accepted, Is.True);
        }

        [Test]
        public void Gravity_UsesAuthoritativeCatalog_AndSimulationTime()
        {
            SetField(_gravity, "_range", 7f);
            SetField(_gravity, "_referenceMass", 30f);
            SetField(_gravity, "_minRiseScale", 0.4f);
            Assert.That(Use(AbilityKind.Gravity, 1, 3).Accepted, Is.True);
            Assert.That(_world.LastQuery.RequiredCapabilities, Is.EqualTo(ManipulationCapabilities.Gravity));
            Assert.That(_world.LastQuery.Range, Is.EqualTo(7));
            Assert.That(_world.LastApplication.Time, Is.EqualTo(3));
            Assert.That(_world.LastApplication.Duration, Is.EqualTo(5));
            Assert.That(_world.LastApplication.GravityFactor, Is.EqualTo(-0.15f));
            Assert.That(_world.LastApplication.MaxRiseSpeed, Is.EqualTo(1.5f));
            Assert.That(_world.LastApplication.MaxMass, Is.EqualTo(100));
            Assert.That(_world.LastApplication.ReferenceMass, Is.EqualTo(30f));
            Assert.That(_world.LastApplication.MinRiseScale, Is.EqualTo(0.4f));
        }

        [Test]
        public void Lifecycle_PublishesBothStates_PreservesCooldowns_RejectsOldGeneration()
        {
            Use(AbilityKind.Push, 1, 0);
            Use(AbilityKind.Gravity, 2, 0);
            var states = new List<AbilityState>();
            _service.AbilityStateChanged += states.Add;
            _service.SetActive(false);
            _service.SetActive(true);
            Assert.That(states.Count, Is.EqualTo(4));
            Assert.That(_service.GetState(AbilityKind.Gravity).ReadyAt, Is.EqualTo(1.5));
            Assert.That(_service.GetState(AbilityKind.Push).ReadyAt, Is.EqualTo(_push.Cooldown));
            Assert.That(Use(AbilityKind.Gravity, 3, 2).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(AbilityKind.Gravity, 3, 2, _service.Generation).Accepted, Is.True);
        }

        [TestCase("_duration", 0f)]
        [TestCase("_gravityFactor", float.NaN)]
        [TestCase("_maxRiseSpeed", 0f)]
        [TestCase("_additionalDamping", -1f)]
        [TestCase("_referenceMass", 0f)]
        [TestCase("_referenceMass", -1f)]
        [TestCase("_referenceMass", float.NaN)]
        [TestCase("_referenceMass", float.PositiveInfinity)]
        [TestCase("_referenceMass", float.NegativeInfinity)]
        [TestCase("_minRiseScale", 0f)]
        [TestCase("_minRiseScale", -1f)]
        [TestCase("_minRiseScale", float.NaN)]
        [TestCase("_minRiseScale", float.PositiveInfinity)]
        [TestCase("_minRiseScale", float.NegativeInfinity)]
        [TestCase("_minRiseScale", 1.01f)]
        public void InvalidGravityBalance_IsRejected(string field, float value)
        {
            SetField(_gravity, field, value);
            Assert.That(_gravity.IsValid, Is.False);
            Assert.Throws<System.ArgumentException>(() => new AbilityService(new PlayerId(1), _world, _push, _gravity));
        }

        [Test]
        public void DuplicateCatalogKinds_AreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new AbilityService(new PlayerId(1), _world, _push, _push));
        }

        [Test]
        public void Push_IgnoresGravityOnlyMassBalance()
        {
            SetField(_push, "_referenceMass", float.NaN);
            SetField(_push, "_minRiseScale", 0f);
            Assert.That(_push.IsValid, Is.True);
            Assert.That(Use(AbilityKind.Push, 1, 0).Accepted, Is.True);
        }

        [Test]
        public void Selection_PreviousIsPush_NextIsGravity_WithoutCycling_EmitsOnlyChanges()
        {
            var selection = new AbilitySelection();
            var changes = new List<AbilityKind>();
            selection.SelectedAbilityChanged += changes.Add;
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SelectPrevious();
            selection.SelectNext();
            selection.SelectNext();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            var frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0,
                true, 1, selection.Selected);
            Assert.That(frame.SelectedAbility, Is.EqualTo(AbilityKind.Gravity));
            Assert.That(Use(frame.SelectedAbility, frame.AbilitySequence, 0).Accepted, Is.True);
            selection.SelectPrevious();
            selection.SelectPrevious();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            Assert.That(changes, Is.EqualTo(new[] { AbilityKind.Gravity, AbilityKind.Push }));
        }

        [Test]
        public void Selector_ChangesRangeAndCapabilityWithSelection()
        {
            var go = new GameObject("Selector");
            try
            {
                LocalTargetSelector selector = go.AddComponent<LocalTargetSelector>();
                SetField(_push, "_range", 4f);
                selector.Initialize(_world, go.transform, _push);
                selector.RefreshSelection();
                Assert.That(_world.LastQuery.Range, Is.EqualTo(4));
                Assert.That(_world.LastQuery.RequiredCapabilities, Is.EqualTo(ManipulationCapabilities.Push));
                selector.SetAbility(_gravity);
                selector.RefreshSelection();
                Assert.That(_world.LastQuery.Range, Is.EqualTo(10));
                Assert.That(_world.LastQuery.RequiredCapabilities, Is.EqualTo(ManipulationCapabilities.Gravity));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
