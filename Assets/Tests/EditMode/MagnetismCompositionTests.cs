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
            _simulation.Step(tick, 0.02f);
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
            _simulation.Step(2, 0.02f);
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
            _simulation.Step(2, 0.02f);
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
            _simulation.Step(3, .02f);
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
            _simulation.Unregister(1); _simulation.Step(2, 0.02f);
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
            _simulation.Step(2, 0.02f);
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
