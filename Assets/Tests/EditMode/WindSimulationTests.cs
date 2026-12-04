using System;
using System.Linq;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class WindTestActor : MonoBehaviour, IManipulationHost
    { public bool PrepareForManipulation(ManipulationCapabilities kind) => false; }

    /// <summary>Consultas y escritura real de Rigidbody; ejecución EditMode pendiente de Claude.</summary>
    public sealed class WindSimulationTests
    {
        private Scene _scene;
        private GameObject _root;
        private WindData _data;
        private ManipulableData _bodyData;
        private WindSceneConfig _config;
        private ManipulationRegistry _registry;
        private WindSimulation _simulation;
        private MagnetismSimulation _magnetic;
        private MagnetismData _magneticData;
        private Vector3 Origin => _root.transform.position + Vector3.up;
        private static void Field(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private GameObject Child(string name, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = position; return go;
        }
        private WindBody Box(Vector3 position, bool register = true)
        {
            var go = Child("Pieza", position); go.AddComponent<BoxCollider>();
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 25; rb.useGravity = false;
            var manipulable = go.AddComponent<ManipulableBody>(); Field(manipulable, "_data", _bodyData);
            var wind = go.AddComponent<WindBody>();
            if (register) _registry.Register(manipulable);
            return wind;
        }
        private void Create(WindBody body)
        {
            _simulation = new WindSimulation(_config); _simulation.Register(1, body);
            _simulation.Rules.SetPlayerGeneration(1, 1); _simulation.Rules.SetPlayerGeneration(2, 1);
            UnityEngine.Physics.SyncTransforms();
        }
        private void Enqueue(ulong sequence = 1, int player = 1, Vector3? direction = null)
            => _simulation.Enqueue(player, sequence, _simulation.Rules.Epoch, 1, Origin, direction ?? Vector3.forward);
        private WindReason Query(Vector3? origin = null, Vector3? forward = null)
        { _simulation.TryQuery(origin ?? Origin, forward ?? Vector3.forward, out _, out _, out var reason); return reason; }
        private void Move(WindBody body, Vector3 localPosition)
        {
            body.Body.position = _root.transform.position + localPosition;
            body.transform.position = body.Body.position; UnityEngine.Physics.SyncTransforms();
        }
        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("F5-02 viento"); _root.transform.position = new Vector3(10000, 0, 10000);
            _data = ScriptableObject.CreateInstance<WindData>(); _bodyData = ScriptableObject.CreateInstance<ManipulableData>();
            _registry = new ManipulationRegistry(); _config = _root.AddComponent<WindSceneConfig>(); Field(_config, "_data", _data);
        }
        [TearDown]
        public void TearDown()
        {
            _magnetic?.Dispose(); _magnetic = null; _simulation?.Dispose(); _simulation = null;
            _registry.Dispose(); Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); Object.DestroyImmediate(_bodyData);
            if (_magneticData) Object.DestroyImmediate(_magneticData);
        }
        [Test]
        public void GrenadeAdmissionRequiresRegistrationAndMaxMass()
        {
            var valid = Box(new Vector3(0, 1, 4)); Create(valid);
            var unregistered = Box(new Vector3(0, 1, 2));
            var heavy = Box(new Vector3(1, 1, 3)); heavy.Body.mass = 100; _simulation.Register(2, heavy);
            Assert.That(_simulation.AcceptsGrenade(valid), Is.True);
            Assert.That(_simulation.AcceptsGrenade(unregistered), Is.False, "un WindBody fuera del censo no consume la selección única");
            Assert.That(_simulation.AcceptsGrenade(heavy), Is.False, "masa por encima de MaxMass");
        }
        [Test]
        public void DataContainsApprovedAccelerationBalanceAndBindingAndInvalidValuesFailClosed()
        {
            var s = _data.Settings;
            Assert.That(s.Range, Is.EqualTo(10)); Assert.That(s.MaxMass, Is.EqualTo(80)); Assert.That(s.Acceleration, Is.EqualTo(8));
            Assert.That(s.Duration, Is.EqualTo(3)); Assert.That(s.Cooldown, Is.EqualTo(4)); Assert.That(s.MaxAcceleration, Is.EqualTo(16));
            Assert.That(s.MaxHorizontalSpeed, Is.EqualTo(6)); Assert.That(s.CurrentsPerPlayer, Is.EqualTo(1));
            Assert.That(s.TeamCapacity, Is.EqualTo(2)); Assert.That(s.SelectionBinding, Is.EqualTo("<Keyboard>/5"));
            Field(_data, "_acceleration", float.NaN); Assert.That(_data.IsValid, Is.False);
            Assert.That(WindSceneConfig.FindFor(_scene), Is.Null);
        }
        [Test]
        public void LegacyForceFieldsCannotBeReinterpretedAsAcceleration()
        {
            JsonUtility.FromJsonOverwrite("{\"_force\":120,\"_maxForce\":240}", _data);
            Assert.That(_data.Settings.Acceleration, Is.EqualTo(8));
            Assert.That(_data.Settings.MaxAcceleration, Is.EqualTo(16));
        }
        [Test]
        public void SandboxAssetExplicitlyStoresTheRevisedAccelerationBalance()
        {
            var data = UnityEditor.AssetDatabase.LoadAssetAtPath<WindData>("Assets/_SO/Physics/Wind_Sandbox.asset");
            Assert.That(data, Is.Not.Null);
            var serialized = new UnityEditor.SerializedObject(data);
            Assert.That(serialized.FindProperty("_acceleration").floatValue, Is.EqualTo(8));
            Assert.That(serialized.FindProperty("_maxAcceleration").floatValue, Is.EqualTo(16));
            Assert.That(serialized.FindProperty("_force"), Is.Null);
            Assert.That(serialized.FindProperty("_maxForce"), Is.Null);
        }
        [Test]
        public void ConfigurationIsRequiredUniqueAndRejectsInvalidOrDuplicatedCatalogs()
        {
            Assert.That(WindSceneConfig.FindFor(_scene), Is.SameAs(_config));
            var other = Child("Otra configuración", Vector3.zero).AddComponent<WindSceneConfig>();
            Assert.That(WindSceneConfig.FindFor(_scene), Is.Null);
            other.enabled = false; var body = Box(Vector3.up * 2);
            Field(_config, "_offlineBodies", new[] { body, body }); Assert.That(_config.IsConfigured, Is.False);
            Field(_config, "_offlineBodies", new[] { body }); Assert.That(_config.IsConfigured, Is.True);
            _config.enabled = false; Assert.That(WindSceneConfig.FindFor(_scene), Is.Null);
            Assert.Throws<ArgumentException>(() => new WindSimulation(_config));
        }
        [Test]
        public void FirstSolidOccludesButTriggersDoNotAndRangeIsChecked()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body);
            Assert.That(Query(), Is.EqualTo(WindReason.Accepted));
            var wall = Child("Pared", new Vector3(0, 1, 2)).AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            Assert.That(Query(), Is.EqualTo(WindReason.Blocked));
            wall.isTrigger = true; UnityEngine.Physics.SyncTransforms(); Assert.That(Query(), Is.EqualTo(WindReason.Accepted));
            Move(body, new Vector3(0, 1, 20)); Assert.That(Query(), Is.EqualTo(WindReason.OutOfRange));
            Move(body, new Vector3(0, 1, 10.5f)); Assert.That(Query(), Is.EqualTo(WindReason.Accepted));
        }
        [Test]
        public void OptInAndBothRegistrationsAreRequiredAndActorsAreExcluded()
        {
            var body = Box(new Vector3(0, 1, 4), false); Create(body);
            Assert.That(Query(), Is.EqualTo(WindReason.NotAffectable));
            _registry.Register(body.Manipulable); Assert.That(Query(), Is.EqualTo(WindReason.Accepted));
            body.gameObject.AddComponent<WindTestActor>(); Assert.That(Query(), Is.EqualTo(WindReason.NotAffectable));
        }
        [Test]
        public void UnregisteredWindAndOrdinaryManipulableAreNotTargets()
        {
            var body = Box(new Vector3(0, 1, 4));
            _simulation = new WindSimulation(_config); UnityEngine.Physics.SyncTransforms();
            Assert.That(Query(), Is.EqualTo(WindReason.NotAffectable));
            Object.DestroyImmediate(body); Assert.That(Query(), Is.EqualTo(WindReason.NotAffectable));
        }
        [Test]
        public void RejectsInvalidDirectionKinematicAndExcessiveMassWithoutChangingBody()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body);
            Assert.That(Query(forward: Vector3.up), Is.EqualTo(WindReason.InvalidDirection));
            body.Body.mass = 81; Assert.That(Query(), Is.EqualTo(WindReason.ExcessiveMass));
            body.Body.mass = 25; body.Body.isKinematic = true;
            Enqueue(); _simulation.Step(0, .02f);
            Assert.That(body.Body.isKinematic, Is.True); Assert.That(_simulation.Rules.Currents, Is.Empty);
            Assert.That(_simulation.Rules.PlayerState(1).ReadyTick, Is.Zero);
        }
        [TestCase(10f)] [TestCase(25f)] [TestCase(60f)] [TestCase(80f)]
        public void MultipleCollidersStillIntegrateOneAccelerationDeltaForEveryAllowedMass(float mass)
        {
            var body = Box(new Vector3(0, 1, 4));
            Child("Collider hijo", Vector3.zero).transform.SetParent(body.transform, false);
            body.transform.GetChild(0).gameObject.AddComponent<SphereCollider>();
            Create(body); body.Body.mass = mass; body.Body.linearVelocity = new Vector3(0, -7, 0);
            Enqueue(); Assert.That(_simulation.Step(0, .02f), Is.True);
            Assert.That(body.Body.linearVelocity.z, Is.EqualTo(.16f).Within(.00001));
            Assert.That(body.Body.linearVelocity.y, Is.EqualTo(-7));
            Vector3 velocity = body.Body.linearVelocity;
            Assert.That(_simulation.Step(0, .02f), Is.False); Assert.That(body.Body.linearVelocity, Is.EqualTo(velocity));
            _simulation.Step(1, .02f); Assert.That(body.Body.linearVelocity.z, Is.EqualTo(.32f).Within(.00001));
        }
        [Test]
        public void QueryIsRevalidatedAtStepAndRejectedCommandCannotLaterBecomeAccepted()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); Enqueue();
            var wall = Child("Pared nueva", new Vector3(0, 1, 2)).AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            WindReason result = default; _simulation.Resolved += r => result = r.Reason;
            _simulation.Step(0, .02f); Assert.That(result, Is.EqualTo(WindReason.Blocked));
            Object.DestroyImmediate(wall); UnityEngine.Physics.SyncTransforms(); Enqueue(); _simulation.Step(1, .02f);
            Assert.That(result, Is.EqualTo(WindReason.Duplicate)); Assert.That(_simulation.Rules.Currents, Is.Empty);
            Assert.That(body.Body.linearVelocity, Is.EqualTo(Vector3.zero));
        }
        [Test]
        public void ReturnInvalidatesQueuedIntentAndCancelsBeforeThePoseIsRestored()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); Enqueue(); body.BeginReturn();
            Move(body, new Vector3(0, 1, 4)); body.EndReturn();
            WindReason result = default; _simulation.Resolved += r => result = r.Reason; _simulation.Step(0, .02f);
            Assert.That(result, Is.EqualTo(WindReason.Obsolete)); Assert.That(_simulation.Rules.Currents, Is.Empty);
        }
        [Test]
        public void BodyRecoveryCancelsBeforeTeleportAndDoesNotPullTheRestoredPieceAgain()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); Enqueue(); _simulation.Step(0, .02f);
            Vector3 initial = body.Body.position;
            Move(body, new Vector3(20, 1, 4));
            Vector3 whenCancelled = Vector3.zero; body.Invalidated += () => whenCancelled = body.Body.position;
            var bounds = new Bounds(_root.transform.position, Vector3.one * 10);
            _registry.Simulate(new SimulationStep(1, .02f, 0), bounds);
            _registry.Simulate(new SimulationStep(51, .02f, 1), bounds);
            Assert.That(whenCancelled.x, Is.EqualTo(_root.transform.position.x + 20));
            Assert.That(body.Body.position, Is.EqualTo(initial)); Assert.That(_simulation.Rules.Currents, Is.Empty);
            _simulation.Step(51, .02f); Assert.That(body.Body.linearVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(_simulation.Rules.PlayerState(1).ReadyTick, Is.EqualTo(200));
        }
        private MagnetismBody ConfigureMagnetism(WindBody body)
        {
            var metal = body.gameObject.AddComponent<MagnetismBody>();
            var anchor = Child("Anclaje", new Vector3(0, 1, 4)).AddComponent<MagnetismAnchor>();
            var mechanism = Child("Compuerta", new Vector3(10, 0, 0)).AddComponent<MagnetismMechanism>();
            var panel = Child("Panel", Vector3.zero); panel.transform.SetParent(mechanism.transform, false);
            panel.transform.localPosition = Vector3.up; panel.AddComponent<BoxCollider>(); Field(mechanism, "_panel", panel.transform);
            _magneticData = ScriptableObject.CreateInstance<MagnetismData>();
            var config = Child("Magnetismo", Vector3.zero).AddComponent<MagnetismSceneConfig>();
            Field(config, "_data", _magneticData); Field(config, "_anchor", anchor); Field(config, "_mechanism", mechanism);
            _magnetic = new MagnetismSimulation(config); _magnetic.Register(1, metal); return metal;
        }
        [Test]
        public void ActualMagneticCaptureCancelsAndRemovalDoesNotReviveWind()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); var metal = ConfigureMagnetism(body);
            Enqueue(); _simulation.Step(0, .02f);
            _magnetic.Enqueue(new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative));
            _magnetic.Step(0, .02f);
            Assert.That(metal.IsLatched, Is.True); Assert.That(_simulation.Rules.Currents, Is.Empty);
            Assert.That(Query(), Is.EqualTo(WindReason.Captured));
            _magnetic.Enqueue(new MagneticCommand(1, 2, 1, MagneticAction.Remove)); _magnetic.Step(1, .02f);
            _simulation.Step(1, .02f); Assert.That(body.Body.isKinematic, Is.False);
            Assert.That(body.Body.linearVelocity, Is.EqualTo(Vector3.zero)); Assert.That(_simulation.Rules.Currents, Is.Empty);
        }
        [Test]
        public void MagneticResetCancelsEvenWhileReturnPoseIsOccupied()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); ConfigureMagnetism(body);
            Enqueue(); _simulation.Step(0, .02f); Move(body, new Vector3(2, 1, 4));
            var blocker = Box(new Vector3(0, 1, 4)); _magnetic.Reset();
            Assert.That(_magnetic.RecoveryPending, Is.True); Assert.That(body.ReturnPending, Is.True);
            Assert.That(_simulation.Rules.Currents, Is.Empty); Assert.That(Query(forward: new Vector3(2, 0, 4)), Is.EqualTo(WindReason.ResetInProgress));
            Move(blocker, new Vector3(5, 1, 0)); _magnetic.Step(1, .02f);
            Assert.That(body.ReturnPending, Is.False); Assert.That(_magnetic.RecoveryPending, Is.False);
            _simulation.Step(1, .02f); Assert.That(body.Body.linearVelocity, Is.EqualTo(Vector3.zero));
        }
        [Test]
        public void ReusingCatalogIdForDifferentBodyCannotAcceptQueuedOldCommand()
        {
            var old = Box(new Vector3(0, 1, 4)); Create(old); Enqueue(); _simulation.Unregister(1);
            Move(old, new Vector3(4, 1, 4)); var replacement = Box(new Vector3(0, 1, 4)); _simulation.Register(1, replacement);
            WindReason result = default; _simulation.Resolved += r => result = r.Reason;
            _simulation.Step(0, .02f); Assert.That(result, Is.EqualTo(WindReason.Obsolete));
            Assert.That(replacement.Body.linearVelocity, Is.EqualTo(Vector3.zero));
        }
        [Test]
        public void UnregisterDisableResetAndDisposeLeaveNoCurrentsOrVelocityRestoration()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body); Enqueue(); _simulation.Step(0, .02f);
            Vector3 velocity = body.Body.linearVelocity; body.enabled = false;
            // Los callbacks de MonoBehaviour se invocan expresamente en EditMode, como en el arnés existente.
            typeof(WindBody).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(body, null);
            Assert.That(_simulation.Rules.Currents, Is.Empty); Assert.That(body.Body.linearVelocity, Is.EqualTo(velocity));
            body.enabled = true; _simulation.Reset(2); _simulation.Rules.SetPlayerGeneration(1, 1);
            Enqueue(); _simulation.Step(0, .02f); Assert.That(_simulation.Rules.Currents.Length, Is.EqualTo(1));
            _simulation.Dispose(); Assert.That(_simulation.Rules.Currents, Is.Empty);
            _simulation = new WindSimulation(_config); _simulation.Register(1, body); _simulation.Rules.SetPlayerGeneration(1, 1);
            Enqueue(); Assert.That(_simulation.Step(0, .02f), Is.True);
        }
        [Test]
        public void RegisterRejectsAmbiguityAndDataChangeClosesExistingSimulation()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body);
            _simulation.Register(1, body);
            Assert.Throws<ArgumentException>(() => _simulation.Register(2, body));
            Assert.Throws<ArgumentException>(() => _simulation.Register(1, Box(new Vector3(4, 1, 4))));
            Enqueue(); _simulation.Step(0, .02f); Field(_data, "_acceleration", 9f);
            Assert.That(_simulation.IsAvailable, Is.False); Assert.That(_simulation.Step(1, .02f), Is.False);
            Assert.That(_simulation.Rules.Currents, Is.Empty);
        }
        [Test]
        public void InvalidOriginOrAimDoesNotEnterPhysicsOrSpendCooldown()
        {
            var body = Box(new Vector3(0, 1, 4)); Create(body);
            Assert.That(Query(origin: new Vector3(float.NaN, 0, 0)), Is.EqualTo(WindReason.Invalid));
            Assert.That(Query(forward: Vector3.zero), Is.EqualTo(WindReason.InvalidDirection));
            Assert.That(Query(forward: new Vector3(float.PositiveInfinity, 0, 0)), Is.EqualTo(WindReason.InvalidDirection));
            Enqueue(direction: Vector3.up); _simulation.Step(0, .02f);
            Assert.That(_simulation.Rules.PlayerState(1).ReadyTick, Is.Zero);
            Assert.That(body.Body.linearVelocity, Is.EqualTo(Vector3.zero));
        }
    }
}
