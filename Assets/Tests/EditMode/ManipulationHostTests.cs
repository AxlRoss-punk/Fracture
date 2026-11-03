using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    // Se agrega antes de registrar el cuerpo para comprobar la captura del host en Bind.
    public sealed class TestManipulationHost : MonoBehaviour, IManipulationHost
    {
        public bool Accept = true;
        public bool MakeDynamic = true;
        public int Calls;
        public ManipulationCapabilities Kind;
        public bool PrepareForManipulation(ManipulationCapabilities kind)
        {
            ++Calls;
            Kind = kind;
            if (Accept && MakeDynamic) GetComponent<Rigidbody>().isKinematic = false;
            return Accept;
        }
    }

    public sealed class ManipulationHostTests
    {
        private GameObject _box, _worldObject;
        private Rigidbody _body;
        private ManipulableBody _target;
        private RaycastManipulationWorld _world;
        private ManipulationRegistry _registry;
        private SimulationMode _previousMode;
        private int _accepted;
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);

        [SetUp]
        public void SetUp()
        {
            _previousMode = UnityEngine.Physics.simulationMode;
            UnityEngine.Physics.simulationMode = SimulationMode.Script;
            _registry = new ManipulationRegistry();
            _worldObject = new GameObject("World");
            _world = _worldObject.AddComponent<RaycastManipulationWorld>();
            Set(_world, "_targetLayers", (LayerMask)1);
            _world.Initialize(_registry);
            _box = new GameObject("Kinematic body");
            _box.transform.position = Origin + Vector3.forward * 4f;
            _box.AddComponent<BoxCollider>();
            _body = _box.AddComponent<Rigidbody>();
            _body.mass = 10f;
            _body.isKinematic = true;
            _target = _box.AddComponent<ManipulableBody>();
            _target.ManipulationAccepted += kind =>
            {
                ++_accepted;
                Assert.That(_body.isKinematic, Is.False);
                if (kind == ManipulationCapabilities.Push)
                    Assert.That(_body.linearVelocity.z, Is.EqualTo(8f).Within(0.0001f));
                else Assert.That(_target.HasGravityEffect, Is.True);
            };
            _accepted = 0;
            UnityEngine.Physics.SyncTransforms();
        }

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private ManipulationResult Apply(ManipulationCapabilities kind)
        {
            var query = new TargetQuery(Origin, Vector3.forward, 10f, kind);
            EntityId id = _registry.Register(_target);
            var command = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), id,
                query, _body.position, 80f, 12f, 80f, 0, duration: 5f,
                gravityFactor: -0.15f, maxRiseSpeed: 0.5f, additionalDamping: 0.1f);
            return _world.Apply(command);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                _registry?.Dispose();
                if (_box) Object.DestroyImmediate(_box);
                if (_worldObject) Object.DestroyImmediate(_worldObject);
                UnityEngine.Physics.SyncTransforms();
            }
            finally { UnityEngine.Physics.simulationMode = _previousMode; }
        }

        [TestCase(ManipulationCapabilities.Push)]
        [TestCase(ManipulationCapabilities.Gravity)]
        public void KinematicWithoutHostIsUnavailable(ManipulationCapabilities kind)
        {
            Assert.That(Apply(kind).Reason, Is.EqualTo(ActionReason.UnavailableBody));
            Assert.That(_accepted, Is.Zero);
        }

        [TestCase(ManipulationCapabilities.Push)]
        [TestCase(ManipulationCapabilities.Gravity)]
        public void DynamicBodyDoesNotAskHostForAnotherTransition(ManipulationCapabilities kind)
        {
            var host = _box.AddComponent<TestManipulationHost>();
            host.Accept = false;
            _body.isKinematic = false;
            Assert.That(Apply(kind).Accepted, Is.True);
            Assert.That(host.Calls, Is.Zero);
            Assert.That(_accepted, Is.EqualTo(1));
        }

        [TestCase(ManipulationCapabilities.Push)]
        [TestCase(ManipulationCapabilities.Gravity)]
        public void PreparingHostRunsOnceBeforeApplicationAndNotification(ManipulationCapabilities kind)
        {
            var host = _box.AddComponent<TestManipulationHost>();
            int notifications = 0;
            _target.ManipulationAccepted += acceptedKind =>
            {
                ++notifications;
                Assert.That(acceptedKind, Is.EqualTo(kind));
                Assert.That(host.Calls, Is.EqualTo(1));
            };
            Assert.That(Apply(kind).Accepted, Is.True);
            Assert.That(host.Kind, Is.EqualTo(kind));
            Assert.That(host.Calls, Is.EqualTo(1));
            Assert.That(_accepted, Is.EqualTo(1));
            Assert.That(notifications, Is.EqualTo(1));
        }

        [TestCase(ManipulationCapabilities.Push, false)]
        [TestCase(ManipulationCapabilities.Gravity, false)]
        [TestCase(ManipulationCapabilities.Push, true)]
        [TestCase(ManipulationCapabilities.Gravity, true)]
        public void RejectionOrStillKinematicIsUnavailable(ManipulationCapabilities kind, bool accept)
        {
            var host = _box.AddComponent<TestManipulationHost>();
            host.Accept = accept;
            host.MakeDynamic = false;
            Assert.That(Apply(kind).Reason, Is.EqualTo(ActionReason.UnavailableBody));
            Assert.That(host.Calls, Is.EqualTo(1));
            Assert.That(_accepted, Is.Zero);
            Assert.That(_target.HasGravityEffect, Is.False);
        }

        [TestCase(ManipulationCapabilities.Push, false)]
        [TestCase(ManipulationCapabilities.Gravity, false)]
        [TestCase(ManipulationCapabilities.Push, true)]
        [TestCase(ManipulationCapabilities.Gravity, true)]
        public void InvalidMassOrCapabilityNeverCallsHost(ManipulationCapabilities kind, bool missingCapability)
        {
            var host = _box.AddComponent<TestManipulationHost>();
            if (missingCapability) Set(_target, "_capabilities", ManipulationCapabilities.None);
            else _body.mass = 81f;
            Assert.That(Apply(kind).Reason, Is.EqualTo(missingCapability
                ? ActionReason.MissingCapability : ActionReason.ExcessiveMass));
            Assert.That(host.Calls, Is.Zero);
            Assert.That(_body.isKinematic, Is.True);
            Assert.That(_accepted, Is.Zero);
        }
    }
}
