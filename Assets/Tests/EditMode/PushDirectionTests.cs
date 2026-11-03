using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class PushDirectionTests
    {
        [TestCase(3f, 0f, 4f)]
        [TestCase(-3f, 0f, -4f)]
        [TestCase(0f, 4f, 3f)]
        [TestCase(0f, 1f, 0f)]
        public void HorizontalOrUpward_PreservesNormalizedAim(float x, float y, float z)
        {
            Vector3 aim = new Vector3(x, y, z);
            AssertVector(PushRules.ImpulseDirection(aim), aim.normalized);
        }

        [TestCase(24f)]
        [TestCase(80f)]
        public void Downward_FlattensToUnitHorizontalWithSameHeading(float degrees)
        {
            Vector3 heading = new Vector3(-3f, 0f, 4f).normalized;
            Vector3 aim = heading * Mathf.Cos(degrees * Mathf.Deg2Rad)
                + Vector3.down * Mathf.Sin(degrees * Mathf.Deg2Rad);
            AssertVector(PushRules.ImpulseDirection(aim), heading);
        }

        [TestCase(85f)]
        [TestCase(90f)]
        public void NearlyVerticalDownward_PreservesNormalizedAim(float degrees)
        {
            Vector3 aim = Vector3.forward * Mathf.Cos(degrees * Mathf.Deg2Rad)
                + Vector3.down * Mathf.Sin(degrees * Mathf.Deg2Rad);
            AssertVector(PushRules.ImpulseDirection(aim), aim.normalized);
        }

        [TestCase(0.099f, false)]
        [TestCase(0.101f, true)]
        public void HorizontalThreshold_UsesNormalizedAim(float horizontal, bool flatten)
        {
            Vector3 aim = new Vector3(0f, -Mathf.Sqrt(1f - horizontal * horizontal), horizontal);
            AssertVector(PushRules.ImpulseDirection(aim * 10f), flatten ? Vector3.forward : aim);
        }

        [TestCase(1e-30f)]
        [TestCase(1e30f)]
        public void FiniteNonzeroAim_NormalizesWithoutUnderflowOrOverflow(float scale)
        {
            AssertVector(PushRules.ImpulseDirection(new Vector3(0f, -0.4f, 0.92f) * scale),
                Vector3.forward);
        }

        [TestCase(0f, 0f, 0f)]
        [TestCase(float.NaN, 0f, 1f)]
        [TestCase(1f, float.NaN, 0f)]
        [TestCase(0f, 1f, float.NaN)]
        [TestCase(float.PositiveInfinity, 0f, 1f)]
        [TestCase(0f, float.NegativeInfinity, 1f)]
        [TestCase(0f, 1f, float.PositiveInfinity)]
        public void ZeroOrNonfiniteAim_ReturnsZero(float x, float y, float z)
        {
            Assert.That(PushRules.ImpulseDirection(new Vector3(x, y, z)), Is.EqualTo(Vector3.zero));
        }

        internal static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.0001f));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.0001f));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(0.0001f));
        }
    }

    public sealed class PushDirectionBodyTests
    {
        private GameObject _box, _worldObject;
        private Rigidbody _body;
        private ManipulableBody _target;
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;
        private SimulationMode _previousMode;
        private int _accepted;

        [SetUp]
        public void SetUp()
        {
            _previousMode = UnityEngine.Physics.simulationMode;
            UnityEngine.Physics.simulationMode = SimulationMode.Script;
            _registry = new ManipulationRegistry();
            _worldObject = new GameObject("World");
            _world = _worldObject.AddComponent<RaycastManipulationWorld>();
            typeof(RaycastManipulationWorld).GetField("_targetLayers",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_world, (LayerMask)1);
            _world.Initialize(_registry);
            _box = new GameObject("Box");
            _box.transform.position = new Vector3(1234f, 2345f, 3456f);
            _box.AddComponent<BoxCollider>();
            _body = _box.AddComponent<Rigidbody>();
            _body.mass = 10f;
            _body.useGravity = false;
            _body.linearDamping = 0f;
            _target = _box.AddComponent<ManipulableBody>();
            _accepted = 0;
            _target.ManipulationAccepted += kind =>
            {
                Assert.That(kind, Is.EqualTo(ManipulationCapabilities.Push));
                Assert.That(_body.linearVelocity.magnitude, Is.GreaterThan(0f));
                ++_accepted;
            };
            UnityEngine.Physics.SyncTransforms();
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

        private ManipulationResult Push(ulong sequence = 1)
        {
            Vector3 aim = new Vector3(0f, -0.4f, 0.92f).normalized;
            var query = new TargetQuery(_body.position - aim * 4f, aim, 10f,
                ManipulationCapabilities.Push);
            // El rayo inclinado debe seguir seleccionando la caja aunque el impulso sea horizontal.
            TargetQueryResult hit = _world.Query(query);
            Assert.That(hit.IsValid, Is.True);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), sequence, 1),
                hit.TargetId, query, hit.Point, 80f, 12f, 80f, 0);
            return _world.Apply(manipulation);
        }

        [Test]
        public void DownwardAim_FromRest_GivesEightMetersPerSecondHorizontally()
        {
            Assert.That(Push().Accepted, Is.True);
            PushDirectionTests.AssertVector(_body.linearVelocity, new Vector3(0f, 0f, 8f));
            Assert.That(_accepted, Is.EqualTo(1));
        }

        [Test]
        public void DownwardAim_PreservesExistingFallVelocityBelowSpeedLimit()
        {
            _body.linearVelocity = new Vector3(0f, -3f, 0f);
            Assert.That(Push().Accepted, Is.True);
            PushDirectionTests.AssertVector(_body.linearVelocity, new Vector3(0f, -3f, 8f));
            Assert.That(_accepted, Is.EqualTo(1));
        }

        [Test]
        public void DownwardAim_RepeatedPushesStillClampFullVelocityToTwelve()
        {
            _body.linearVelocity = new Vector3(0f, -3f, 0f);
            Assert.That(Push().Accepted, Is.True);
            Assert.That(Push(2).Accepted, Is.True);
            PushDirectionTests.AssertVector(_body.linearVelocity,
                new Vector3(0f, -3f, 16f).normalized * 12f);
            Assert.That(_body.linearVelocity.magnitude, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(_accepted, Is.EqualTo(2));
        }
    }
}
