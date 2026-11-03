using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class KineticPushTests
    {
        private readonly List<Object> _created = new List<Object>();
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);
        private SimulationMode _previousMode;
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;
        private Rigidbody _body;
        private AbilityData _data;
        private AbilityService _service;

        [SetUp]
        public void SetUp()
        {
            _previousMode = UnityEngine.Physics.simulationMode;
            UnityEngine.Physics.simulationMode = SimulationMode.Script;
            _registry = new ManipulationRegistry();
            _world = Create("World", 0).AddComponent<RaycastManipulationWorld>();
            SetField(_world, "_targetLayers", (LayerMask)1);
            _world.Initialize(_registry);
            GameObject box = Create("Box", 4);
            box.AddComponent<BoxCollider>();
            _body = box.AddComponent<Rigidbody>();
            _body.useGravity = false;
            _body.linearDamping = 0;
            _body.mass = 10;
            box.AddComponent<ManipulableBody>();
            _data = ScriptableObject.CreateInstance<AbilityData>();
            _created.Add(_data);
            _service = new AbilityService(new PlayerId(1), _world, _data);
            UnityEngine.Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = _created.Count - 1; i >= 0; --i)
                    if (_created[i]) Object.DestroyImmediate(_created[i]);
                _created.Clear();
                _registry?.Dispose();
                UnityEngine.Physics.SyncTransforms();
            }
            finally { UnityEngine.Physics.simulationMode = _previousMode; }
        }

        private GameObject Create(string name, float distance)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = Origin + Vector3.forward * distance;
            return go;
        }

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private ValidatedManipulation Prepare(ulong sequence = 1, float maxSpeed = 12)
        {
            var query = new TargetQuery(Origin, Vector3.forward, 10, ManipulationCapabilities.Push);
            TargetQueryResult target = _world.Query(query);
            Assert.That(target.IsValid, Is.True);
            return new ValidatedManipulation(new CommandId(new PlayerId(1), sequence, 1), target.TargetId,
                query, target.Point, 80, maxSpeed, 80, 0);
        }

        private ActionResult Use(ulong sequence, double time)
        {
            UnityEngine.Physics.SyncTransforms();
            var request = new AbilityRequest(new CommandId(new PlayerId(1), sequence, 1),
                AbilityKind.Push, Vector3.forward);
            return _service.Simulate(request, Origin, Vector3.forward,
                new SimulationStep((ulong)(time * 100), 0.02f, time));
        }

        [TestCase(10f)]
        [TestCase(25f)]
        [TestCase(60f)]
        public void Impulse_ChangesVelocityByImpulseOverMass(float mass)
        {
            _body.mass = mass;
            Assert.That(Use(1, 0).Accepted, Is.True);
            UnityEngine.Physics.Simulate(0.02f);
            Assert.That(_body.linearVelocity.z, Is.EqualTo(80f / mass).Within(0.0001f));
        }

        [Test]
        public void SpeedLimit_AppliesToFullVelocity_AndTwoPushesBeforePhysics()
        {
            _body.linearVelocity = new Vector3(9, 0, 8);
            Assert.That(_world.Apply(Prepare()).Accepted, Is.True);
            Assert.That(_body.linearVelocity.magnitude, Is.EqualTo(12).Within(0.0001f));
            Assert.That(_world.Apply(Prepare(2)).Accepted, Is.True);
            UnityEngine.Physics.Simulate(0.02f);
            Assert.That(_body.linearVelocity.magnitude, Is.EqualTo(12).Within(0.0001f));
        }

        [Test]
        public void DuplicateAndEarlierCommands_DoNotAddSecondRealImpulse()
        {
            Assert.That(Use(5, 0).Accepted, Is.True);
            Assert.That(Use(5, 1).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(4, 1).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            UnityEngine.Physics.Simulate(0.02f);
            Assert.That(_body.linearVelocity.z, Is.EqualTo(8).Within(0.0001f));
        }

        [Test]
        public void WallInsertedAfterQuery_BlocksAtApply()
        {
            ValidatedManipulation manipulation = Prepare();
            Create("Wall", 2).AddComponent<BoxCollider>();
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_world.Apply(manipulation).Reason, Is.EqualTo(ActionReason.Blocked));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void TargetMovesOutOfRangeAfterQuery_RejectsAtApply()
        {
            ValidatedManipulation manipulation = Prepare();
            _body.position = Origin + Vector3.forward * 20;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_world.Apply(manipulation).Reason, Is.EqualTo(ActionReason.OutOfRange));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void MissingCapability_RejectsAtApply()
        {
            ValidatedManipulation manipulation = Prepare();
            SetField(_body.GetComponent<ManipulableBody>(), "_capabilities", ManipulationCapabilities.Gravity);
            Assert.That(_world.Apply(manipulation).Reason, Is.EqualTo(ActionReason.MissingCapability));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void ExcessiveMass_RejectsWithoutCooldown_ThenAcceptsLighterBody()
        {
            _body.mass = 81;
            Assert.That(Use(1, 0).Reason, Is.EqualTo(ActionReason.ExcessiveMass));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(_service.State.ReadyAt, Is.Zero);
            _body.mass = 80;
            Assert.That(Use(2, 0).Accepted, Is.True);
        }

        [Test]
        public void KinematicBody_IsRejectedWithoutWritingVelocity()
        {
            _body.isKinematic = true;
            Assert.That(Use(1, 0).Reason, Is.EqualTo(ActionReason.UnavailableBody));
            Assert.That(_service.State.ReadyAt, Is.Zero);
        }

        [Test]
        public void ReregisteredTarget_InvalidatesPreparedIdentity()
        {
            ValidatedManipulation manipulation = Prepare();
            _registry.Unregister(_body.GetComponent<ManipulableBody>());
            Assert.That(_world.Apply(manipulation).Reason, Is.EqualTo(ActionReason.Invalid));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void PushAgainstWall_CollidesInsteadOfPassingThrough()
        {
            // La integración debe usar CCD en las cajas rápidas, como en esta prueba física.
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            GameObject wall = Create("Wall", 5);
            wall.AddComponent<BoxCollider>();
            UnityEngine.Physics.SyncTransforms();
            Assert.That(Use(1, 0).Accepted, Is.True);
            for (int i = 0; i < 20; ++i)
                UnityEngine.Physics.Simulate(0.02f);
            Assert.That(_body.position.z, Is.LessThanOrEqualTo(Origin.z + 4.05f));
        }
    }
}
