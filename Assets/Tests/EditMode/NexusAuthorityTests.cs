using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Contratos de componentes: requieren Unity. Las cuatro suites Nexus restantes son puras.</summary>
    public sealed class NexusAuthorityTests
    {
        private GameObject _root;
        private NexusData _data;
        private NexusEncounter _source;
        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<NexusData>(); _root = new GameObject("NEXUS contrato");
            _source = _root.AddComponent<NexusEncounter>();
            typeof(NexusEncounter).GetField("_data", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_source, _data);
        }
        [TearDown]
        public void TearDown()
        { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }
        [Test]
        public void OnlyOneCompositionOwnsRulesAndProxiesCannotWriteWhileItOwnsThem()
        {
            object offline = new object(), fusion = new object();
            Assert.That(_data.IsValid, Is.True); Assert.That(_source.SourceId, Is.EqualTo(new ObjectiveSourceId(2)));
            Assert.That(_source.Acquire(offline, .25f), Is.True); Assert.That(_source.Acquire(fusion, .25f), Is.False);
            Assert.That(_source.Step(fusion, 1, new NexusSafety(access: true), null, null, Vector3.zero), Is.False);
            var h = new NexusTestHarness(); h.F2(); Assert.That(_source.Present(h.State), Is.False);
            _source.Release(fusion); Assert.That(_source.Acquire(fusion, .25f), Is.False);
            _source.Release(offline); Assert.That(_source.Acquire(fusion, .25f), Is.True);
        }
        [Test]
        public void ReplicatedTransitionPresentsOnceWithoutEmittingMilestonesOrOwningRules()
        {
            int milestones = 0, presentations = 0;
            _source.MilestoneValidated += _ => milestones++;
            _source.SnapshotChanged += _ => presentations++;
            var h = new NexusTestHarness(); h.SealBoth();
            Assert.That(_source.Present(h.State), Is.True); Assert.That(_source.Present(h.State), Is.False);
            Assert.That(milestones, Is.Zero); Assert.That(presentations, Is.EqualTo(1));
        }
        [Test]
        public void AuthoritativeMissionEpochClearsPresentationAndAllRulesTogether()
        {
            var writer = new object(); _source.Acquire(writer, .25f); _source.BeginMissionEpoch(1);
            _source.Step(writer, 1, new NexusSafety(access: true, crossedGate: true), null, null, _data.Settings.CounterweightRest);
            Assert.That(_source.Snapshot.DefenceAction, Is.EqualTo(NexusAction.Warning));
            _source.BeginMissionEpoch(2);
            Assert.That(_source.Snapshot.Epoch, Is.EqualTo(2));
            Assert.That(_source.Snapshot.Started, Is.False); Assert.That(_source.Snapshot.DefenceAction, Is.EqualTo(NexusAction.Rest));
        }
        [Test]
        public void ReleasingN3PhysicsOwnershipRestoresThePreviousModeForOtherLevels()
        {
            SimulationMode previous = UnityEngine.Physics.simulationMode;
            using (var clock = new NexusPhysicsClock(_root.scene))
            {
                Assert.That(UnityEngine.Physics.simulationMode, Is.EqualTo(SimulationMode.Script));
                Assert.Throws<System.InvalidOperationException>(() => new NexusPhysicsClock(_root.scene));
            }
            Assert.That(UnityEngine.Physics.simulationMode, Is.EqualTo(previous));
        }
    }
}
