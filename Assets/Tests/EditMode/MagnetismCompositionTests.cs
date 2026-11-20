using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Tests.EditMode
{
    /// <summary>Pruebas con objetos/consultas PhysX para ejecutar en EditMode por Claude.</summary>
    public sealed class MagnetismCompositionTests
    {
        private Scene _scene;
        private GameObject _root;
        private MagnetismData _data;
        private MagnetismSceneConfig _config;
        private MagnetismAnchor _anchor;
        private MagnetismMechanism _mechanism;
        private Transform _panel;
        private MagnetismSimulation _simulation;
        private Behaviour _hostPhysics;

        [SetUp]
        public void SetUp()
        {
            // El Test Runner de EditMode trabaja en una escena sin título: una escena aditiva
            // no se puede crear ahí. Escena vacía propia (el runner restaura la original al terminar).
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("F5-MAG test");
            SceneManager.MoveGameObjectToScene(_root, _scene);
            // Evita colisiones con la escena que estuviera abierta al lanzar el Test Runner.
            _root.transform.position = new Vector3(10000, 0, 10000);
            _data = ScriptableObject.CreateInstance<MagnetismData>();
            _anchor = Child("Anchor").AddComponent<MagnetismAnchor>();
            _anchor.transform.localPosition = new Vector3(0, 1, 3);
            _mechanism = Child("Gate").AddComponent<MagnetismMechanism>();
            _mechanism.transform.localPosition = new Vector3(5, 0, 0);
            _panel = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _panel.SetParent(_mechanism.transform, false);
            _panel.localPosition = Vector3.up;
            Field(_mechanism, "_panel", _panel);
            _config = _root.AddComponent<MagnetismSceneConfig>();
            Field(_config, "_data", _data); Field(_config, "_anchor", _anchor); Field(_config, "_mechanism", _mechanism);
        }
        [TearDown]
        public void TearDown()
        {
            _simulation?.Dispose(); _simulation = null;
            if (_hostPhysics)
            {
                _hostPhysics.enabled = false;
                // EditMode puede omitir callbacks de MonoBehaviour sin ExecuteAlways.
                if (_hostPhysics.GetType().GetField("_registry", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_hostPhysics) != null)
                    _hostPhysics.GetType().GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_hostPhysics, null);
                _hostPhysics = null;
            }
            Object.DestroyImmediate(_root); Object.DestroyImmediate(_data);
        }
        private GameObject Child(string name)
        {
            var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go;
        }
        private MagnetismBody Box(Vector3 local)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(_root.transform, false); go.transform.localPosition = local;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 25;
            go.AddComponent<ManipulableBody>();
            return go.AddComponent<MagnetismBody>();
        }
        private static void Field(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private void CreateSimulation(MagnetismBody body)
        {
            UnityEngine.Physics.SyncTransforms();
            _simulation = new MagnetismSimulation(_config); _simulation.Register(1, body);
        }
        private void Send(ulong tick, MagneticAction action, MagneticPolarity sign = MagneticPolarity.Negative)
        {
            _simulation.Enqueue(new MagneticCommand(1, tick, 1, action, sign));
            _simulation.Step(new SimulationStep(tick, 0.02f, 0d));
        }

        [Test]
        public void SceneAvailabilityRequiresOneValidActiveConfig()
        {
            Assert.That(MagnetismSceneConfig.FindFor(_scene), Is.SameAs(_config));
            _config.enabled = false;
            var selection = new AbilitySelection();
            selection.SetMagnetismAvailable(MagnetismSceneConfig.FindFor(_scene) != null);
            selection.SelectMagnetism();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            _config.enabled = true;
            Field(_config, "_data", null);
            Assert.That(MagnetismSceneConfig.FindFor(_scene), Is.Null);
        }
        [Test]
        public void MissingConfigAndAmbiguousConfigsFailClosed()
        {
            var second = Child("Second config").AddComponent<MagnetismSceneConfig>();
            Field(second, "_data", _data); Field(second, "_anchor", _anchor); Field(second, "_mechanism", _mechanism);
            Assert.That(MagnetismSceneConfig.FindFor(_scene), Is.Null);
            Object.DestroyImmediate(second); Object.DestroyImmediate(_config);
            Assert.That(MagnetismSceneConfig.FindFor(_scene), Is.Null);
        }
        [Test]
        public void InitialAssetValuesAreSharedAndExpiryIsDisabled()
        {
            var s = _data.Settings;
            Assert.That(s.Radius, Is.EqualTo(8)); Assert.That(s.Range, Is.EqualTo(10));
            Assert.That(s.PairForce, Is.EqualTo(300)); Assert.That(s.MaxForce, Is.EqualTo(450));
            Assert.That(s.MaxSpeed, Is.EqualTo(6)); Assert.That(s.ChargesPerSign, Is.EqualTo(2));
            Assert.That(_data.ExpirationEnabled, Is.False); Assert.That(_data.AlternativeDurationSeconds, Is.EqualTo(12));
            Assert.That(_config.CaptureRequiresAlteredGravity, Is.False);
        }
        [Test]
        public void SceneGravityRequirementReachesSharedSimulationAndResetKeepsIt()
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Send(1, MagneticAction.Charge);
            Assert.That(box.IsLatched || box.Body.isKinematic || _mechanism.IsOpen, Is.False);
            Assert.That(_simulation.Rules.State.Negative, Is.EqualTo(1));
            Send(2, MagneticAction.Reset);
            Send(3, MagneticAction.Charge);
            Assert.That(box.IsLatched || _mechanism.IsActive, Is.False);
        }

        private sealed class TestClock : ISimulationClock
        {
            public double SimulationTime { get; set; }
        }
        private static System.Type Adapter(string name, string assembly)
            => System.Type.GetType(name + ", " + assembly, true);
        private Component OfflineComposition(double time)
        {
            var composition = _root.AddComponent(Adapter("Fracture.Offline.OfflineMagnetismComposition", "Fracture.Offline"));
            Field(composition, "_simulation", _simulation);
            Field(composition, "_clock", new TestClock { SimulationTime = time });
            return composition;
        }
        private Component HostComposition(MagnetismBody box)
        {
            // Sin Runner ni referencias Fusion nuevas en el asmdef. Ejercita la fase autoritativa
            // que AfterTick llama tras validar autoridad, comandos y avance del runner.
            var physical = Child("Host physics"); physical.SetActive(false);
            var world = physical.AddComponent<RaycastManipulationWorld>();
            var physics = physical.AddComponent(Adapter("Fracture.Networking.FusionAdapter.NetPhysicsWorld", "Fracture.Networking.Fusion"));
            _hostPhysics = (Behaviour)physics;
            Field(physics, "_world", world);
            physical.SetActive(true);
            if (physics.GetType().GetField("_registry", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(physics) == null)
                physics.GetType().GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(physics, null);
            physics.GetType().GetMethod("Register").Invoke(physics, new object[] { box.GetComponent<ManipulableBody>() });
            var composition = _root.AddComponent(Adapter("Fracture.Networking.FusionAdapter.NetMagnetismWorld", "Fracture.Networking.Fusion"));
            Field(composition, "_simulation", _simulation);
            return composition;
        }
        private static void SeedGravity(MagnetismBody box, double expiresAt = 10d)
        {
            // Snapshot físico de un efecto aceptado, sin depender de AbilityService ni sus datos.
            var body = box.GetComponent<ManipulableBody>();
            Field(body, "_gravityBody", box.Body); Field(body, "_gravityActive", true);
            Field(body, "_gravityExpiresAt", expiresAt); Field(body, "_gravityDuration", 5f);
            Field(body, "_originalUseGravity", box.Body.useGravity);
            Field(body, "_originalDamping", box.Body.linearDamping);
            Field(body, "_gravityFactor", -1f); Field(body, "_maxRiseSpeed", 100f);
            box.Body.useGravity = false;
        }
        private static void SimulateGravity(MagnetismBody box, SimulationStep step)
            => typeof(ManipulableBody).GetMethod("Simulate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(box.GetComponent<ManipulableBody>(), new object[] { step });
        private static void AdvanceAdapter(Component composition, bool host, SimulationStep step)
        {
            if (host)
                composition.GetType().GetMethod("AdvanceSimulation", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(composition, new object[] { step });
            else composition.GetType().GetMethod("Step").Invoke(composition, new object[] { step.Tick, step.DeltaTime });
        }

        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void OfflineAndHostCaptureOnlyWithGravityOnCandidate(bool host, bool active)
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = host ? HostComposition(box) : OfflineComposition(9.98d);
            if (active) SeedGravity(box);
            // Tick y reloj deliberadamente independientes: tick * delta daría 0,14, no 9,98.
            var step = new SimulationStep(7, .02f, 9.98d);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            if (!host) SimulateGravity(box, step); // orden de OfflineSimulationDriver.AdvanceWorld
            AdvanceAdapter(composition, host, step);
            Assert.That(box.IsLatched && box.Body.isKinematic && _mechanism.IsOpen, Is.EqualTo(active));
            Assert.That(_simulation.Rules.State.LatchedBody, Is.EqualTo(active ? 1 : 0));
        }

        [TestCase(false, 9.98d, true)] [TestCase(false, 10d, false)] [TestCase(false, 10.02d, false)]
        [TestCase(true, 9.98d, true)] [TestCase(true, 10d, false)] [TestCase(true, 10.02d, false)]
        public void BothAdaptersExpireGravityAtExactSimulationTime(bool host, double time, bool captures)
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = host ? HostComposition(box) : OfflineComposition(time);
            SeedGravity(box);
            var step = new SimulationStep(7, .02f, time);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            if (!host) SimulateGravity(box, step);
            AdvanceAdapter(composition, host, step);
            Assert.That(box.IsLatched, Is.EqualTo(captures));
            Assert.That(box.GetComponent<ManipulableBody>().GravityState.IsActive, Is.EqualTo(captures));
        }

        [TestCase(false)] [TestCase(true)]
        public void GravityIntegrationPrecedesCaptureSpeedCheckInBothAdapters(bool host)
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = host ? HostComposition(box) : OfflineComposition(9d);
            SeedGravity(box);
            box.Body.linearVelocity = Vector3.up * (_data.Settings.CaptureSpeed - .01f);
            var step = new SimulationStep(7, .02f, 9d);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            if (!host) SimulateGravity(box, step);
            AdvanceAdapter(composition, host, step);
            Assert.That(box.IsLatched || _mechanism.IsActive, Is.False);
            Assert.That(box.GetComponent<ManipulableBody>().GravityState.IsActive, Is.True);
        }

        [Test]
        public void HostDoesNotIntegrateGravityAgainIfPhysicsAlreadyAdvancedTick()
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = HostComposition(box); SeedGravity(box);
            float gravityDelta = UnityEngine.Physics.gravity.magnitude * .02f;
            box.Body.linearVelocity = -UnityEngine.Physics.gravity.normalized * (_data.Settings.CaptureSpeed - gravityDelta * 1.5f);
            var step = new SimulationStep(7, .02f, 9d);
            var physicsType = Adapter("Fracture.Networking.FusionAdapter.NetPhysicsWorld", "Fracture.Networking.Fusion");
            object physics = physicsType.GetProperty("Instance").GetValue(null);
            physicsType.GetMethod("StepOnce").Invoke(physics, new object[] { step.Tick, step.DeltaTime, step.Time });
            Assert.That(box.Body.linearVelocity.magnitude, Is.LessThan(_data.Settings.CaptureSpeed));
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            AdvanceAdapter(composition, true, step);
            Assert.That(box.IsLatched, Is.True); // una segunda integración superaría CaptureSpeed
        }

        [TestCase(false)] [TestCase(true)]
        public void BothAdaptersKeepValidLatchAfterKinematicGravityCleanup(bool host)
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = host ? HostComposition(box) : OfflineComposition(9d);
            SeedGravity(box);
            var first = new SimulationStep(7, .02f, 9d);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            if (!host) SimulateGravity(box, first);
            AdvanceAdapter(composition, host, first);
            Assert.That(box.IsLatched, Is.True);
            var next = new SimulationStep(8, .02f, 9.02d);
            if (!host)
            {
                var clock = (TestClock)composition.GetType().GetField("_clock", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(composition);
                clock.SimulationTime = next.Time;
                SimulateGravity(box, next);
            }
            AdvanceAdapter(composition, host, next);
            Assert.That(box.GetComponent<ManipulableBody>().GravityState.IsActive, Is.False);
            Assert.That(box.IsLatched && box.Body.isKinematic && _mechanism.IsOpen, Is.True);
        }

        [TestCase(false)] [TestCase(true)]
        public void BothAdaptersKeepLegacyCaptureWhenRequirementIsDisabled(bool host)
        {
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            Component composition = host ? HostComposition(box) : OfflineComposition(10d);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            AdvanceAdapter(composition, host, new SimulationStep(7, .02f, 10d));
            Assert.That(box.IsLatched && _mechanism.IsOpen, Is.True);
        }

        [Test]
        public void SharedSamplerRejectsExpiredFlagEvenBeforeGravityCleanup()
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box); SeedGravity(box);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            _simulation.Step(new SimulationStep(7, .02f, 10d));
            Assert.That(box.GetComponent<ManipulableBody>().GravityState.IsActive, Is.True);
            Assert.That(box.IsLatched || _mechanism.IsActive, Is.False);
        }

        [Test]
        public void LegacyStepCannotGuessGravityClockOrConsumePendingCharge()
        {
            Field(_config, "_captureRequiresAlteredGravity", true);
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box); SeedGravity(box);
            _simulation.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            Assert.Throws<System.InvalidOperationException>(() => _simulation.Step(7, .02f));
            Assert.That(_simulation.Rules.State.Negative, Is.Zero);
            _simulation.Step(new SimulationStep(7, .02f, 9.98d));
            Assert.That(box.IsLatched, Is.True);
        }
        [Test]
        public void QueryHonoursMetalOptInRangeAndFirstSolidOccluder()
        {
            var box = Box(new Vector3(0, 1, 4)); CreateSimulation(box);
            Vector3 origin = _root.transform.position + Vector3.up;
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out int id, out _), Is.True);
            Assert.That(id, Is.EqualTo(1));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform, false); wall.transform.localPosition = new Vector3(0, 1, 2);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out _, out var reason), Is.False);
            Assert.That(reason, Is.EqualTo(MagneticReason.Blocked));
            Object.DestroyImmediate(wall);
            box.Body.position = _root.transform.position + new Vector3(0, 1, 20); UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out _, out reason), Is.False);
            Assert.That(reason, Is.EqualTo(MagneticReason.OutOfRange));
        }
        [Test]
        public void UnregisteredMetalCannotBeCharged()
        {
            Box(new Vector3(0, 1, 4));
            _simulation = new MagnetismSimulation(_config); UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(_root.transform.position + Vector3.up, Vector3.forward, out _, out var reason), Is.False);
            Assert.That(reason, Is.EqualTo(MagneticReason.NotMetal));
        }
        [Test]
        public void SimulationCapturesOpensGateThenRemovalReleasesBoth()
        {
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box);
            float originalSpeedLimit = box.Body.maxLinearVelocity;
            Send(1, MagneticAction.Charge);
            Assert.That(box.IsLatched, Is.True); Assert.That(box.Body.isKinematic, Is.True);
            Assert.That(box.Body.position, Is.EqualTo(_anchor.transform.position));
            Assert.That(_mechanism.IsActive, Is.True); Assert.That(_mechanism.IsOpen, Is.True);
            Assert.That(box.Body.maxLinearVelocity, Is.LessThanOrEqualTo(_data.Settings.MaxSpeed));
            Send(2, MagneticAction.Remove);
            Assert.That(box.IsLatched, Is.False); Assert.That(box.Body.isKinematic, Is.False);
            Assert.That(_mechanism.IsActive, Is.False); Assert.That(_mechanism.IsOpen, Is.False);
            Assert.That(box.Polarity, Is.EqualTo(MagneticPolarity.None));
            Assert.That(box.Body.maxLinearVelocity, Is.EqualTo(originalSpeedLimit));
        }
        [Test]
        public void ResetRestoresPosesAndSlotsWithoutWaitingForDuration()
        {
            var box = Box(new Vector3(0, 1, 1)); CreateSimulation(box);
            Vector3 initial = box.Body.position;
            Send(1, MagneticAction.Charge);
            box.Body.position = _anchor.transform.position;
            _simulation.Step(new SimulationStep(2, 0.02f, 0d));
            Assert.That(_mechanism.IsActive, Is.True);
            Send(3, MagneticAction.Reset);
            Assert.That(box.Body.position, Is.EqualTo(initial));
            Assert.That(box.Body.isKinematic, Is.False); Assert.That(_mechanism.IsActive, Is.False);
            Assert.That(_simulation.Rules.State.Negative, Is.Zero); Assert.That(_simulation.RecoveryPending, Is.False);
            Send(4, MagneticAction.Charge); // secuencia nueva tras reinicio
            Assert.That(_simulation.Rules.State.Negative, Is.EqualTo(1));
        }
        [Test]
        public void GateWaitsForOccupiedClosingPoseAndThenCloses()
        {
            _mechanism.Present(true);
            var blocker = Box(new Vector3(5, 1, 0)); UnityEngine.Physics.SyncTransforms();
            _mechanism.Present(false);
            Assert.That(_mechanism.IsOpen, Is.True); Assert.That(_mechanism.ClosePending, Is.True);
            blocker.Body.position += Vector3.right * 5; UnityEngine.Physics.SyncTransforms();
            _mechanism.Present(false);
            Assert.That(_mechanism.IsOpen, Is.False); Assert.That(_mechanism.ClosePending, Is.False);
        }
        [Test]
        public void RecoveryWaitsForExternalOccupantButAlreadyReleasesCharges()
        {
            var box = Box(new Vector3(0, 1, 1)); CreateSimulation(box);
            Vector3 initial = box.Body.position;
            box.Body.position += Vector3.right * 3;
            var blocker = Box(new Vector3(0, 1, 1)); UnityEngine.Physics.SyncTransforms();
            Send(1, MagneticAction.Reset);
            Assert.That(_simulation.RecoveryPending, Is.True);
            Assert.That(box.Body.position, Is.Not.EqualTo(initial)); Assert.That(_simulation.Rules.State.Positive, Is.Zero);
            blocker.Body.position += Vector3.left * 3;
            _simulation.Step(new SimulationStep(2, 0.02f, 0d));
            Assert.That(_simulation.RecoveryPending, Is.False); Assert.That(box.Body.position, Is.EqualTo(initial));
        }
        [Test]
        public void StatePublishesBothPendingFlagsAndClearsThemAfterPhysicalOccupantsLeave()
        {
            var box = Box(new Vector3(0, 1, 1)); CreateSimulation(box);
            Vector3 initial = box.Body.position;
            box.Body.position = _anchor.transform.position;
            Send(1, MagneticAction.Charge);
            Assert.That(box.IsLatched && _mechanism.IsOpen, Is.True);
            var recoveryBlocker = Box(new Vector3(0, 1, 1));
            var closingBlocker = Box(new Vector3(5, 1, 0));
            MagnetismState snapshot = default;
            _simulation.StateChanged += state => snapshot = state;
            Send(2, MagneticAction.Reset);
            Assert.That(snapshot.Positive + snapshot.Negative + snapshot.LatchedBody, Is.Zero);
            Assert.That(snapshot.RecoveryPending && snapshot.GateClosePending, Is.True);
            Assert.That(_mechanism.IsActive, Is.False); Assert.That(_mechanism.IsOpen, Is.True);
            recoveryBlocker.Body.position += Vector3.left * 5;
            closingBlocker.Body.position += Vector3.right * 5;
            _simulation.Step(new SimulationStep(3, .02f, 0d));
            Assert.That(snapshot.RecoveryPending || snapshot.GateClosePending || _mechanism.IsOpen, Is.False);
            Assert.That(box.Body.position, Is.EqualTo(initial));
        }
        [Test]
        public void ReplicatedPresentationNeverEnablesClientPhysics()
        {
            var box = Box(Vector3.up); box.Body.isKinematic = true;
            box.Present(MagneticPolarity.Negative, true);
            box.Present(MagneticPolarity.None, false);
            Assert.That(box.Body.isKinematic, Is.True); Assert.That(box.IsLatched, Is.False);
        }
        [Test]
        public void UnregisterReleasesLatchAndReturnsTeamSlot()
        {
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box); Send(1, MagneticAction.Charge);
            _simulation.Unregister(1); _simulation.Step(new SimulationStep(2, 0.02f, 0d));
            Assert.That(box.Body.isKinematic, Is.False); Assert.That(_simulation.Rules.State.Negative, Is.Zero);
            Assert.That(_mechanism.IsActive, Is.False);
        }
        [Test]
        public void DisposingCapturedSessionClearsPresentationAndNewSessionAcceptsLowerTicks()
        {
            var box = Box(new Vector3(0, 1, 3)); CreateSimulation(box); Send(100, MagneticAction.Charge);
            Assert.That(box.IsLatched && _mechanism.IsOpen, Is.True);
            _simulation.Dispose();
            Assert.That(box.IsLatched || box.IsAttached || box.Body.isKinematic || _mechanism.IsOpen, Is.False);
            Assert.That(box.Polarity, Is.EqualTo(MagneticPolarity.None));
            _simulation = new MagnetismSimulation(_config); _simulation.Register(1, box);
            Assert.That(_simulation.Rules.State.Positive + _simulation.Rules.State.Negative + _simulation.Rules.State.LatchedBody, Is.Zero);
            Assert.That(_simulation.RecoveryPending, Is.False);
            Send(1, MagneticAction.Charge);
            Assert.That(box.IsLatched, Is.True); Assert.That(_simulation.Rules.State.Negative, Is.EqualTo(1));
        }
        [Test]
        public void CaptureWaitsWhileDockPoseIsOccupied()
        {
            var box = Box(new Vector3(0, 1, 2.5f)); CreateSimulation(box);
            var blocker = Box(new Vector3(0, 1, 3)); UnityEngine.Physics.SyncTransforms();
            Send(1, MagneticAction.Charge);
            Assert.That(box.IsLatched, Is.False); Assert.That(_mechanism.IsActive, Is.False);
            blocker.Body.position += Vector3.right * 5; UnityEngine.Physics.SyncTransforms();
            _simulation.Step(new SimulationStep(2, 0.02f, 0d));
            Assert.That(box.IsLatched, Is.True); Assert.That(_mechanism.IsActive, Is.True);
        }
        [Test]
        public void HudIsEmptyWhenUnavailableAndReportsBothTeamCountsWhenEnabled()
        {
            var label = Child("HUD").AddComponent<TMPro.TextMeshProUGUI>();
            var hud = label.gameObject.AddComponent<MagnetismHudView>(); Field(hud, "_text", label);
            hud.SetState(new MagnetismState(1, 2, 2, 0)); hud.SetAvailable(false);
            Assert.That(label.text, Is.Empty);
            hud.SetAvailable(true); hud.SetSelection(AbilityKind.Magnetism, MagneticPolarity.Negative);
            Assert.That(label.text, Does.Contain("MAGNETISMO −"));
            Assert.That(label.text, Does.Contain("+ 1/2")); Assert.That(label.text, Does.Contain("− 2/2"));
            hud.ShowResult(MagneticReason.ChargeLimit); Assert.That(label.text, Does.Contain("equipo"));
        }
    }
}
