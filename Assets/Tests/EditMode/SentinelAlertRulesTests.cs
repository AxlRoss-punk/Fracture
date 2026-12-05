using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelAlertRulesTests
    {
        private static readonly ObjectiveId A = new ObjectiveId(1), B = new ObjectiveId(2);
        private static readonly SentinelPerception Hidden = new SentinelPerception(-1, default, false);
        private static SentinelAlertSettings Settings(bool enabled = true)
            => new SentinelAlertSettings(enabled, 6, 7, 10, 6, 1.15f, 1.10f);
        private static SimulationStep Step(ulong tick, float delta = .02f)
            => new SimulationStep(tick, delta, tick * (double)delta);
        private static ObjectiveStateChanged Activation(ObjectiveId id, ulong tick, ulong revision = 1)
            => new ObjectiveStateChanged(new ObjectiveSnapshot(id, false, .5f),
                new ObjectiveSnapshot(id, true, 1), tick, revision);
        private static SentinelAlertSource[] Sources(float distance, bool pending = true)
            => new[] { new SentinelAlertSource(A, new Vector3(distance, 100, 0), pending) };

        [TestCase(6f, true), TestCase(6.001f, false)]
        public void EntryAtSixMetresIsInclusiveAndHorizontal(float distance, bool alert)
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A });
            rules.Step(Vector3.zero, Sources(distance), Step(0));
            Assert.That(rules.IsAlert, Is.EqualTo(alert));
        }

        [Test]
        public void HysteresisExitsOnlyBeyondSevenAndIsIndependentForEachSource()
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A, B });
            rules.Step(Vector3.zero, Sources(6), Step(0));
            rules.Step(Vector3.zero, Sources(7), Step(1));
            Assert.That(rules.IsAlert, Is.True);
            rules.Step(Vector3.zero, new[] { new SentinelAlertSource(B, Vector3.right * 6.5f, true) }, Step(2));
            Assert.That(rules.IsAlert, Is.False, "B no hereda la histéresis de A");
            rules.Step(Vector3.zero, Sources(6), Step(3));
            rules.Step(Vector3.zero, Sources(7.001f), Step(4));
            Assert.That(rules.IsAlert, Is.False);
            rules.Step(Vector3.zero, Sources(6.5f), Step(5));
            Assert.That(rules.IsAlert, Is.False);
            rules.Step(Vector3.zero, Sources(6), Step(6));
            Assert.That(rules.IsAlert, Is.True);
            rules.Step(Vector3.zero, Sources(6, false), Step(7));
            Assert.That(rules.IsAlert, Is.False, "Solo los pendientes generan cercanía");
        }

        [TestCase(10f, true), TestCase(10.001f, false)]
        public void ActivationRadiusAtTenMetresIsInclusive(float distance, bool received)
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A });
            Assert.That(rules.TryPulse(Activation(A, 3), Vector3.zero, new Vector3(distance, 30, 0), Step(3)),
                Is.EqualTo(received));
            Assert.That(rules.IsAlert, Is.EqualTo(received));
        }

        [TestCase(.02f, 300ul), TestCase(.1f, 60ul), TestCase(1f / 60f, 360ul)]
        public void PulseExpiresExactlyAtTheBoundaryAcrossSimulationSteps(float delta, ulong duration)
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A });
            Assert.That(rules.TryPulse(Activation(A, 9), Vector3.zero, Vector3.zero, Step(9, delta)), Is.True);
            Assert.That(rules.PulseExpiresTick, Is.EqualTo(9 + duration));
            for (ulong tick = 9; tick < 9 + duration; ++tick)
            {
                rules.Step(Vector3.zero, Sources(0, false), Step(tick, delta));
                Assert.That(rules.IsAlert, Is.True, "tick " + tick);
            }
            rules.Step(Vector3.zero, Sources(0, false), Step(9 + duration, delta));
            Assert.That(rules.IsAlert, Is.False);
            Assert.That(rules.RangeMultiplier, Is.EqualTo(1f));
            Assert.That(rules.ChaseMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void DuplicateAndRepeatedPulsesNeverStackAndNewRevisionOnlyRenews()
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A, B });
            rules.Step(Vector3.zero, Sources(0), Step(0));
            Assert.That(rules.TryPulse(Activation(A, 0), Vector3.zero, Vector3.zero, Step(0)), Is.True);
            Assert.That(rules.TryPulse(Activation(A, 100), Vector3.zero, Vector3.zero, Step(100)), Is.False);
            Assert.That(rules.PulseExpiresTick, Is.EqualTo(300));
            Assert.That(rules.TryPulse(Activation(B, 100, 2), Vector3.zero, Vector3.zero, Step(100)), Is.True);
            Assert.That(rules.TryPulse(Activation(A, 200, 3), Vector3.zero, Vector3.zero, Step(200)), Is.True);
            Assert.That(rules.PulseExpiresTick, Is.EqualTo(500));
            Assert.That(rules.RangeMultiplier, Is.EqualTo(1.15f));
            Assert.That(rules.ChaseMultiplier, Is.EqualTo(1.10f));
            rules.Step(Vector3.zero, Sources(0, false), Step(500));
            Assert.That(rules.IsAlert, Is.False);
        }

        [Test]
        public void UnassignedProgressCancellationAndStaleEventsDoNotPulse()
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A });
            Assert.That(rules.TryPulse(Activation(B, 0), Vector3.zero, Vector3.zero, Step(0)), Is.False);
            var progress = new ObjectiveStateChanged(new ObjectiveSnapshot(A, false, 0),
                new ObjectiveSnapshot(A, false, .5f), 0, 1);
            Assert.That(rules.TryPulse(progress, Vector3.zero, Vector3.zero, Step(0)), Is.False);
            var cancel = new ObjectiveStateChanged(progress.Current, progress.Previous, 0, 2);
            Assert.That(rules.TryPulse(cancel, Vector3.zero, Vector3.zero, Step(0)), Is.False);
            rules.Step(Vector3.zero, Sources(20), Step(5));
            Assert.That(rules.TryPulse(Activation(A, 4), Vector3.zero, Vector3.zero, Step(4)), Is.False);
            Assert.That(rules.TryPulse(Activation(A, 4), Vector3.zero, Vector3.zero, Step(5)), Is.False);
            Assert.That(rules.IsAlert, Is.False);
        }

        [Test]
        public void DistantActivationCannotBeReplayedAfterApproaching()
        {
            var rules = new SentinelAlertRules(Settings(), new[] { A });
            Assert.That(rules.TryPulse(Activation(A, 0), Vector3.zero, Vector3.right * 11, Step(0)), Is.False);
            Assert.That(rules.TryPulse(Activation(A, 1), Vector3.zero, Vector3.zero, Step(1)), Is.False);
        }

        [Test]
        public void DisabledAndEmptyAssignmentKeepBaselineEvenWithPulsesAndProximity()
        {
            foreach (var rules in new[] { new SentinelAlertRules(Settings(false), new[] { A }),
                new SentinelAlertRules(Settings(), Array.Empty<ObjectiveId>()) })
            {
                rules.Step(Vector3.zero, Sources(0), Step(0));
                Assert.That(rules.TryPulse(Activation(A, 0), Vector3.zero, Vector3.zero, Step(0)), Is.False);
                Assert.That(rules.IsAlert, Is.False);
                Assert.That(rules.RangeMultiplier, Is.EqualTo(1f));
                Assert.That(rules.ChaseMultiplier, Is.EqualTo(1f));
            }
        }

        [Test]
        public void InstancesAreIsolatedAndEqualInputsGiveEqualResults()
        {
            var offline = new SentinelAlertRules(Settings(), new[] { A });
            var host = new SentinelAlertRules(Settings(), new[] { A });
            var untouched = new SentinelAlertRules(Settings(), new[] { A });
            foreach (var rules in new[] { offline, host })
            {
                rules.Step(Vector3.zero, Sources(6), Step(0));
                rules.TryPulse(Activation(A, 1), Vector3.zero, Vector3.zero, Step(1));
                rules.Step(Vector3.zero, Sources(0, false), Step(300));
            }
            Assert.That(offline.PulseExpiresTick, Is.EqualTo(host.PulseExpiresTick));
            Assert.That(offline.RangeMultiplier, Is.EqualTo(host.RangeMultiplier));
            Assert.That(untouched.IsAlert, Is.False);
            offline.Clear();
            Assert.That(offline.IsAlert, Is.False);
            Assert.That(offline.PulseExpiresTick, Is.Zero);
            Assert.That(host.IsAlert, Is.True);
            offline.Step(Vector3.zero, Sources(6.5f), Step(0));
            Assert.That(offline.IsAlert, Is.False, "Clear borra también la histéresis y el reloj anterior");
            Assert.That(offline.TryPulse(Activation(A, 0), Vector3.zero, Vector3.zero, Step(0)), Is.True);
        }

        [Test]
        public void InvalidSettingsAndAssignmentsAreRejected()
        {
            foreach (var settings in new[] { default(SentinelAlertSettings),
                new SentinelAlertSettings(true, 6, 6, 10, 6, 1.15f, 1.1f),
                new SentinelAlertSettings(true, 6, 7, 6, 6, 1.15f, 1.1f),
                new SentinelAlertSettings(true, 6, 7, 10, 0, 1.15f, 1.1f),
                new SentinelAlertSettings(true, 6, 7, 10, 6, float.NaN, 1.1f) })
                Assert.Throws<ArgumentException>(() => new SentinelAlertRules(settings, new[] { A }));
            Assert.Throws<ArgumentException>(() => new SentinelAlertRules(Settings(), new[] { A, A }));
            Assert.Throws<ArgumentException>(() => new SentinelAlertRules(Settings(), new[] { default(ObjectiveId) }));
            Assert.Throws<ArgumentNullException>(() => new SentinelAlertRules(Settings(), null));
        }

        internal static void Field(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        [Test]
        public void InvestigationHasDestinationThenWaitsAtArrivalBeforePatrolling()
        {
            var data = ScriptableObject.CreateInstance<SentinelData>();
            try
            {
                Field(data, "_occluderMask", (LayerMask)1);
                var brain = new SentinelBrain(data, new[] { Vector3.left * 10 });
                Vector3 terminal = Vector3.right * 9;
                Assert.That(brain.InvestigateAt(terminal), Is.True);
                Assert.That(brain.HasDestination, Is.True);
                Assert.That(brain.Destination, Is.EqualTo(terminal));
                Assert.That(brain.TrackedTargetIndex, Is.EqualTo(-1));
                brain.Step(Hidden, Vector3.zero, Step(0, 2f));
                brain.Step(Hidden, Vector3.right * 4, Step(1, 2f));
                Assert.That(brain.HasDestination, Is.True, "No espera ni vence la búsqueda durante el viaje");
                brain.Step(Hidden, terminal, Step(2, 1f));
                Assert.That(brain.HasDestination, Is.False);
                brain.Step(Hidden, terminal, Step(3, 1f));
                Assert.That(brain.State, Is.EqualTo(SentinelState.Search));
                brain.Step(Hidden, terminal, Step(4, 1f));
                Assert.That(brain.State, Is.EqualTo(SentinelState.Patrol));
                Assert.That(brain.HasDestination, Is.True);
                Assert.That(brain.Destination, Is.EqualTo(Vector3.left * 10));
                brain.Step(new SentinelPerception(0, terminal, true), Vector3.zero, Step(5));
                Assert.That(brain.InvestigateAt(Vector3.left), Is.False);
                Assert.That(brain.State, Is.EqualTo(SentinelState.Chase));
                Assert.That(brain.TargetIndex, Is.Zero);
                Assert.That(brain.Destination, Is.EqualTo(terminal));
            }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void SensorAppliesAlertBeforeCamouflageAndPreservesProximityDelayAndChaseExemption()
        {
            var data = ScriptableObject.CreateInstance<SentinelData>();
            var target = new GameObject("Alert camouflage target");
            try
            {
                Field(data, "_occluderMask", (LayerMask)1);
                Vector3 origin = Vector3.one * 10000;
                target.transform.position = origin + Vector3.forward * 6.5f;
                var effects = new Dictionary<Transform, CamouflageEffect> { [target.transform] = new CamouflageEffect(.5f, 2f) };
                var targets = new[] { target.transform };
                UnityEngine.Physics.SyncTransforms();
                Assert.That(SentinelSensor.Sense(origin, Vector3.forward, targets, data,
                    camouflage: effects).VisibleTarget, Is.EqualTo(-1));
                var alert = SentinelSensor.Sense(origin, Vector3.forward, targets, data,
                    camouflage: effects, alertRangeMultiplier: 1.15f);
                Assert.That(alert.VisibleTarget, Is.Zero);
                Assert.That(alert.DetectionMultiplier, Is.EqualTo(2f));
                Assert.That(alert.InProximity, Is.False);
                Assert.That(SentinelDetectionRules.EffectiveRange(12f * 1.15f, 2.5f, .01f), Is.EqualTo(2.5f));
                target.transform.position = origin + Vector3.forward * 12.5f;
                Assert.That(SentinelSensor.Sense(origin, Vector3.forward, targets, data, camouflage: effects,
                    exempt: target.transform, alertRangeMultiplier: 1.15f).VisibleTarget, Is.Zero);
                Assert.That(data.DetectionRange, Is.EqualTo(12f));
            }
            finally { Object.DestroyImmediate(target); Object.DestroyImmediate(data); }
        }
    }

    /// <summary>Enlace real MissionObjectives→MissionDirector→Controller; sin abrir escenas ni depender de assets.</summary>
    public sealed class SentinelAlertCompositionTests
    {
        private GameObject _root;
        private SentinelData _data;
        private SentinelController _controller;
        private SentinelBrain _brain;
        private MissionDirector _director;
        private MissionObjectives _objectives;
        private Stabilizer _stabilizer;
        private readonly ObjectiveId _a = new ObjectiveId(1), _b = new ObjectiveId(2);
        private static void Field(object target, string name, object value) => SentinelAlertRulesTests.Field(target, name, value);
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02d);
        private GameObject Child(string name)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go; }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("D059 composition"); _root.transform.position = Vector3.one * 10000;
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Field(_data, "_occluderMask", (LayerMask)1); Field(_data, "_alertEnabled", true);
            _stabilizer = Child("Stabilizer A").AddComponent<Stabilizer>();
            Field(_stabilizer, "_objectiveId", _a); _stabilizer.transform.localPosition = Vector3.right * 8;
            _director = Child("Mission").AddComponent<MissionDirector>();
            AttachObjectives(new MissionObjectives(_a, _b, .06f));
            var actor = Child("Sentinel"); actor.SetActive(false);
            var agent = actor.AddComponent<NavMeshAgent>(); agent.enabled = false;
            var body = actor.AddComponent<Rigidbody>(); body.isKinematic = true;
            _controller = actor.AddComponent<SentinelController>();
            Field(_controller, "_data", _data); Field(_controller, "_entityId", 10ul);
            Field(_controller, "_patrolPoints", new[] { _root.transform });
            Field(_controller, "_agent", agent); Field(_controller, "_body", body);
            Field(_controller, "_colliders", Array.Empty<Collider>());
            actor.SetActive(true);
            _brain = new SentinelBrain(_data, new[] { _root.transform.position + Vector3.left * 10 });
            Field(_controller, "_brain", _brain);
            Assert.That(_controller.ConfigureAlertStabilizers(new[] { _stabilizer }), Is.True);
            _director.ObjectiveStateChanged += change => _controller.ObserveAlertObjective(change, Step(change.Tick));
            _director.SnapshotChanged += snapshot => _controller.ObserveAlertSnapshot(snapshot);
            _controller.ObserveAlertSnapshot(_director.Snapshot);
        }

        // Replica únicamente el enlace de eventos de Initialize; no sustituye reglas ni simula interacciones falsas.
        private void AttachObjectives(MissionObjectives objectives)
        {
            _objectives = objectives; Field(_director, "_objectives", objectives);
            objectives.ObjectiveStateChanged += (Action<ObjectiveStateChanged>)Delegate.CreateDelegate(
                typeof(Action<ObjectiveStateChanged>), _director, "OnObjectiveChanged");
            objectives.SnapshotChanged += (Action<MissionSnapshot>)Delegate.CreateDelegate(
                typeof(Action<MissionSnapshot>), _director, "OnSnapshotChanged");
        }

        [TearDown]
        public void TearDown()
        { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }

        private void Interact(ulong tick, bool held = true)
            => _objectives.TryInteract(_a, new ValidatedInteraction(new PlayerId(1), 1, Step(tick), held));
        private void Activate(ulong tick = 0)
        { Interact(tick); Interact(tick + 1); Interact(tick + 2); }

        [Test]
        public void OnlyRealActivationInvestigatesAndRepeatedInteractionDoesNotRenew()
        {
            // Present no es una señal de autoridad, aunque llegue a pintar el terminal de verde.
            _stabilizer.Present(new ObjectiveSnapshot(_a, true, 1));
            Interact(0);
            Assert.That(_controller.IsAlert, Is.False);
            _objectives.CancelInteraction(_a, new PlayerId(1), 1);
            Assert.That(_controller.IsAlert, Is.False);
            Activate(1);
            Assert.That(_controller.IsAlert, Is.True);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.HasDestination, Is.True);
            Assert.That(_brain.Destination, Is.EqualTo(_stabilizer.transform.position));
            _controller.Simulate(Step(302));
            Assert.That(_controller.IsAlert, Is.True);
            Interact(302);
            _controller.Simulate(Step(303));
            Assert.That(_controller.IsAlert, Is.False);
        }

        [TestCase("chase"), TestCase("stunned"), TestCase("adhered"), TestCase("manipulated"), TestCase("neutralized")]
        public void PulseNeverInterruptsProtectedStates(string state)
        {
            if (state == "chase")
                _brain.Step(new SentinelPerception(0, _root.transform.position + Vector3.forward, true),
                    _root.transform.position, Step(0));
            else if (state == "stunned")
            {
                _controller.ConfigureCampaignStun(1, 1);
                var stun = new SentinelStunRules(_data.StunSeconds, _data.StunImmunitySeconds);
                stun.TryStun(Step(0), false); Field(_controller, "_stun", stun);
            }
            else Field(_controller, "_" + state, true);
            SentinelState previous = _brain.State;
            Vector3 destination = _brain.Destination;
            Activate();
            Assert.That(_brain.State, Is.EqualTo(previous));
            Assert.That(_brain.Destination, Is.EqualTo(destination));
            Assert.That(_controller.IsAlert, Is.EqualTo(state != "neutralized"));
            if (state == "chase") Assert.That(_brain.TargetIndex, Is.Zero);
        }

        [TestCase(false), TestCase(true)]
        public void DisabledOrBossWithEmptyListRetainsBaseline(bool boss)
        {
            if (boss) Assert.That(_controller.ConfigureAlertStabilizers(Array.Empty<Stabilizer>()), Is.True);
            else { Field(_data, "_alertEnabled", false); _controller.ClearAlerts(); }
            _controller.ObserveAlertSnapshot(_director.Snapshot);
            Activate();
            _controller.Simulate(Step(3));
            Assert.That(_controller.IsAlert, Is.False);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
        }

        [Test]
        public void RestoreClearsPulseWithoutHistoricalEventsAndCanGenerateANewActivation()
        {
            Activate(); Assert.That(_controller.IsAlert, Is.True);
            _objectives.Restore(new[] { _a.Value });
            Assert.That(_controller.IsAlert, Is.False);
            _controller.Simulate(Step(3)); Assert.That(_controller.IsAlert, Is.False);
            _objectives.Restore(Array.Empty<ulong>());
            Assert.That(_controller.IsAlert, Is.False);
            Activate(4); Assert.That(_controller.IsAlert, Is.True);
            Field(_controller, "_initialRotation", Quaternion.identity); // El montaje de prueba no pasa por InitializeNavigation.
            _controller.RestoreNeutralizedSilently(); Assert.That(_controller.IsAlert, Is.False);
        }

        [Test]
        public void PulseAtStunExpiryKeepsInvestigationDestinationOnNextSimulation()
        {
            var stun = new SentinelStunRules(.04f, 0);
            stun.TryStun(Step(0), false);
            Field(_controller, "_stun", stun); Field(_controller, "_stunFromNavigation", true);
            Activate(); // La activación real llega en tick 2, exactamente al vencer.
            _controller.Simulate(Step(2));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.HasDestination, Is.True);
            Assert.That(_brain.Destination, Is.EqualTo(_stabilizer.transform.position));
        }

        [Test]
        public void FullRestartEpochClearsPulseAndRebindDoesNotReplayActivatedSnapshots()
        {
            Activate(); Assert.That(_controller.IsAlert, Is.True);
            AttachObjectives(new MissionObjectives(_a, _b, .06f, epoch: 2));
            typeof(MissionDirector).GetMethod("OnSnapshotChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_director, new object[] { _objectives.Snapshot });
            Assert.That(_controller.IsAlert, Is.False);
            Activate(3); Assert.That(_controller.IsAlert, Is.True);
            _controller.ClearAlerts();
            _controller.ObserveAlertSnapshot(_director.Snapshot);
            Assert.That(_controller.IsAlert, Is.False);
        }

        [Test]
        public void FusionResolvesInactiveSceneTemplateByIdentityAndCopiesEmptyBossAssignment()
        {
            // Sin referencia directa a la assembly Fusion, como SentinelVisualPresentationTests.
            Type layoutType = Type.GetType("Fracture.Networking.FusionAdapter.NetWorldLayout, Fracture.Networking.Fusion", true);
            Type netType = Type.GetType("Fracture.Networking.FusionAdapter.NetSentinel, Fracture.Networking.Fusion", true);
            var layout = Child("Layout").AddComponent(layoutType);
            var go = Child("Offline template"); go.SetActive(false);
            var template = go.AddComponent<SentinelController>();
            Field(template, "_entityId", 10ul);
            Assert.That(template.ConfigureAlertStabilizers(new[] { _stabilizer }), Is.True);
            MethodInfo resolve = netType.GetMethod("ConfigureSceneAlerts", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(resolve.Invoke(null, new object[] { layout, _controller }), Is.EqualTo(true));
            _controller.ObserveAlertSnapshot(_director.Snapshot);
            Activate();
            Assert.That(_controller.IsAlert, Is.True);
            Assert.That(_brain.Destination, Is.EqualTo(_stabilizer.transform.position));
            Assert.That(template.ConfigureAlertStabilizers(Array.Empty<Stabilizer>()), Is.True);
            Assert.That(resolve.Invoke(null, new object[] { layout, _controller }), Is.EqualTo(true));
            Assert.That(_controller.CaptureWatchedStabilizers(), Is.Empty);
            _controller.ObserveAlertSnapshot(_director.Snapshot);
            Assert.That(_controller.IsAlert, Is.False);
            var duplicate = Child("Duplicate Offline ID"); duplicate.SetActive(false);
            Field(duplicate.AddComponent<SentinelController>(), "_entityId", 10ul);
            Assert.That(resolve.Invoke(null, new object[] { layout, _controller }), Is.EqualTo(false));
        }
    }
}
