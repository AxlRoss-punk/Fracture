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
    public sealed class AlteredGravityTests
    {
        private readonly List<Object> _created = new List<Object>();
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);
        private SimulationMode _previousMode;
        private Vector3 _originalGlobalGravity;
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;
        private Rigidbody _body;
        private ManipulableBody _target;
        private AbilityData _gravity, _push;
        private AbilityService _service;

        [SetUp]
        public void SetUp()
        {
            _previousMode = UnityEngine.Physics.simulationMode;
            _originalGlobalGravity = UnityEngine.Physics.gravity;
            UnityEngine.Physics.simulationMode = SimulationMode.Script;
            _registry = new ManipulationRegistry();
            _world = Create("World", Origin).AddComponent<RaycastManipulationWorld>();
            SetField(_world, "_targetLayers", (LayerMask)1);
            _world.Initialize(_registry);
            GameObject box = Create("Box", Origin + Vector3.forward * 4);
            box.AddComponent<BoxCollider>();
            _body = box.AddComponent<Rigidbody>();
            _body.mass = 60;
            _body.linearDamping = 0.03f;
            _body.angularDamping = 0.17f;
            _target = box.AddComponent<ManipulableBody>();
            _gravity = ScriptableObject.CreateInstance<AbilityData>();
            _created.Add(_gravity);
            SetField(_gravity, "_capability", ManipulationCapabilities.Gravity);
            SetField(_gravity, "_cooldown", 1.5f);
            SetField(_gravity, "_maxMass", 100f);
            _push = ScriptableObject.CreateInstance<AbilityData>();
            _created.Add(_push);
            _service = new AbilityService(new PlayerId(1), _world, _push, _gravity);
            UnityEngine.Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                _registry?.Dispose();
                for (int i = _created.Count - 1; i >= 0; --i)
                    if (_created[i]) Object.DestroyImmediate(_created[i]);
                _created.Clear();
                UnityEngine.Physics.SyncTransforms();
                Assert.That(UnityEngine.Physics.gravity, Is.EqualTo(_originalGlobalGravity));
            }
            finally { UnityEngine.Physics.simulationMode = _previousMode; }
        }

        private GameObject Create(string name, Vector3 position)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = position;
            return go;
        }

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        // Como en TargetSelectionTests: EditMode no despacha estos callbacks sin ExecuteAlways.
        private static void CallLifecycle(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        private ActionResult Use(AbilityKind kind, ulong sequence, double time)
        {
            // El origen sigue al objetivo para probar reglas sin perder el rayo al elevarse.
            UnityEngine.Physics.SyncTransforms();
            return _service.Simulate(new AbilityRequest(new CommandId(new PlayerId(1), sequence, 1),
                kind, Vector3.forward), _body.position - Vector3.forward * 4, Vector3.forward,
                new SimulationStep((ulong)(time * 50), 0.02f, time));
        }

        private void Step(int tick)
        {
            _world.Simulate(new SimulationStep((ulong)tick, 0.02f, tick * 0.02d));
            UnityEngine.Physics.Simulate(0.02f);
        }

        private void AssertRestored(bool useGravity = true)
        {
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_body.useGravity, Is.EqualTo(useGravity));
            Assert.That(_body.linearDamping, Is.EqualTo(0.03f));
            Assert.That(_body.angularDamping, Is.EqualTo(0.17f));
            Assert.That(_body.mass, Is.EqualTo(60));
        }

        [Test]
        public void Gravity_RisesSmoothly_AndNeverExceedsRiseLimit()
        {
            float initialHeight = _body.position.y;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            Assert.That(_body.useGravity, Is.False);
            Assert.That(_body.linearDamping, Is.EqualTo(0.13f).Within(0.00001));
            for (int tick = 0; tick < 240; ++tick)
            {
                Step(tick);
                Assert.That(_body.linearVelocity.y, Is.InRange(0f, 1.5f * (25f / 60f) + 0.00001f));
                if (tick == 0)
                    Assert.That(_body.linearVelocity.y, Is.LessThan(0.1f));
            }
            Assert.That(_body.position.y, Is.GreaterThan(initialHeight + 1));
            Assert.That(_body.linearVelocity.y, Is.GreaterThan(0.6f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Expiry_RestoresExactOriginalConfiguration(bool useGravity)
        {
            _body.useGravity = useGravity;
            _body.constraints = RigidbodyConstraints.FreezeRotationX;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            _world.Simulate(new SimulationStep(249, 0.02f, 4.98));
            Assert.That(_target.HasGravityEffect, Is.True);
            _world.Simulate(new SimulationStep(250, 0.02f, 5));
            AssertRestored(useGravity);
            Assert.That(_body.constraints, Is.EqualTo(RigidbodyConstraints.FreezeRotationX));
            Assert.That(_body.interpolation, Is.EqualTo(RigidbodyInterpolation.Interpolate));
            Assert.That(_body.collisionDetectionMode, Is.EqualTo(CollisionDetectionMode.ContinuousDynamic));
            float velocity = _body.linearVelocity.y;
            UnityEngine.Physics.Simulate(0.02f);
            if (useGravity)
                Assert.That(_body.linearVelocity.y, Is.LessThan(velocity));
        }

        [Test]
        public void Reapply_RefreshesExpiry_WithoutAccumulatingDampingOrAcceleration()
        {
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            Assert.That(Use(AbilityKind.Gravity, 2, 2).Accepted, Is.True);
            Assert.That(_target.GravityExpiresAt, Is.EqualTo(7));
            Assert.That(_body.linearDamping, Is.EqualTo(0.13f).Within(0.00001));
            _world.Simulate(new SimulationStep(100, 0.02f, 2));
            Assert.That(_body.linearVelocity.y,
                Is.EqualTo(_originalGlobalGravity.y * -0.15f * (25f / 60f) * 0.02f).Within(0.00001));
            _world.Simulate(new SimulationStep(250, 0.02f, 5));
            Assert.That(_target.HasGravityEffect, Is.True);
            _world.Simulate(new SimulationStep(350, 0.02f, 7));
            AssertRestored();
        }

        [TestCase("component")]
        [TestCase("object")]
        [TestCase("destroy")]
        [TestCase("session")]
        [TestCase("release")]
        [TestCase("world")]
        [TestCase("unregister")]
        public void Interruption_RestoresOriginalState(string interruption)
        {
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            switch (interruption)
            {
                case "component":
                    _target.enabled = false;
                    CallLifecycle(_target, "OnDisable");
                    break;
                case "object":
                    _body.gameObject.SetActive(false);
                    CallLifecycle(_target, "OnDisable");
                    break;
                // Destruir solo el componente deja el Rigidbody observable.
                case "destroy":
                    CallLifecycle(_target, "OnDestroy");
                    Object.DestroyImmediate(_target);
                    break;
                case "session": _registry.Dispose(); break;
                case "release": _world.Release(); break;
                case "world":
                    _world.enabled = false;
                    CallLifecycle(_world, "OnDisable");
                    break;
                case "unregister": _registry.Unregister(_target); break;
            }
            Assert.That(_body.useGravity, Is.True);
            Assert.That(_body.linearDamping, Is.EqualTo(0.03f));
            if (_target)
                Assert.That(_target.HasGravityEffect, Is.False);
        }

        [Test]
        public void LaterEffect_CapturesNewOriginalState_AfterRestoration()
        {
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            _target.RestoreGravity();
            _body.useGravity = false;
            _body.linearDamping = 0.42f;
            Assert.That(Use(AbilityKind.Gravity, 2, 2).Accepted, Is.True);
            _target.RestoreGravity();
            _target.RestoreGravity();
            Assert.That(_body.useGravity, Is.False);
            Assert.That(_body.linearDamping, Is.EqualTo(0.42f));
        }

        [Test]
        public void RepeatedOrBackwardTick_DoesNotIntegrateTwice()
        {
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            var step = new SimulationStep(10, 0.02f, 0.2);
            _world.Simulate(step);
            Vector3 velocity = _body.linearVelocity;
            _world.Simulate(step);
            _world.Simulate(new SimulationStep(9, 0.02f, 0.18));
            _world.Simulate(default);
            Assert.That(_body.linearVelocity, Is.EqualTo(velocity));
        }

        [Test]
        public void HeavyFloatingBody_PushMovesFreelyAboveFloor_ThenFalls()
        {
            Create("Floor", Origin + new Vector3(0, -1, 4)).AddComponent<BoxCollider>()
                .size = new Vector3(30, 1, 30);
            _body.position = Origin + new Vector3(0, 0.01f, 4);
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            for (int tick = 0; tick < 60; ++tick) Step(tick);
            Assert.That(_body.useGravity, Is.False);
            Assert.That(_body.position.y, Is.GreaterThan(Origin.y + 0.3f));
            float z = _body.position.z;
            Assert.That(Use(AbilityKind.Push, 2, 1.2).Accepted, Is.True);
            Assert.That(_body.linearVelocity.z, Is.EqualTo(80f / 60f).Within(0.0001));
            for (int tick = 60; tick < 110; ++tick) Step(tick);
            Assert.That(_body.position.z - z, Is.GreaterThan(1f));
            for (int tick = 110; tick < 275; ++tick) Step(tick);
            AssertRestored();
            Assert.That(_body.linearVelocity.y, Is.LessThan(0));
        }

        [Test]
        public void UpwardPush_RespectsFloatingRiseLimit_WithoutRemovingHorizontalImpulse()
        {
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            Vector3 direction = new Vector3(0, 1, 1).normalized;
            Vector3 origin = _body.position - direction * 4;
            var query = new TargetQuery(origin, direction, 10, ManipulationCapabilities.Push);
            TargetQueryResult hit = _world.Query(query);
            Assert.That(_world.Apply(new ValidatedManipulation(new CommandId(new PlayerId(1), 2, 1),
                hit.TargetId, query, hit.Point, 800, 12, 80, 0)).Accepted, Is.True);
            Assert.That(_body.linearVelocity.y, Is.EqualTo(1.5f * (25f / 60f)).Within(0.00001));
            Assert.That(_body.linearVelocity.z, Is.GreaterThan(1));
        }

        [TestCase(101f, false, ActionReason.ExcessiveMass)]
        [TestCase(60f, true, ActionReason.UnavailableBody)]
        public void InvalidBody_DoesNotStartEffectOrCooldown(float mass, bool kinematic, ActionReason reason)
        {
            _body.mass = mass;
            _body.isKinematic = kinematic;
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Reason, Is.EqualTo(reason));
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_body.useGravity, Is.True);
            Assert.That(_service.GetState(AbilityKind.Gravity).ReadyAt, Is.Zero);
        }

        [Test]
        public void PreparedGravity_RevalidatesOcclusionAtApply()
        {
            var query = new TargetQuery(Origin, Vector3.forward, 10, ManipulationCapabilities.Gravity);
            TargetQueryResult hit = _world.Query(query);
            var prepared = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1),
                hit.TargetId, query, hit.Point, 0, 0, 100, 0, 0, 5, -0.15f, 1.5f, 0.1f);
            Create("Wall", Origin + Vector3.forward * 2).AddComponent<BoxCollider>();
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_world.Apply(prepared).Reason, Is.EqualTo(ActionReason.Blocked));
            Assert.That(_target.HasGravityEffect, Is.False);
        }

        [TestCase(10f, 25f, 0.25f, 1f)]
        [TestCase(25f, 25f, 0.25f, 1f)]
        [TestCase(60f, 25f, 0.25f, 25f / 60f)]
        [TestCase(100f, 25f, 0.4f, 0.4f)]
        [TestCase(100f, 10f, 0.25f, 0.25f)]
        public void MassScale_AppliesToAccelerationAndRiseLimit_ThenRestores(
            float mass, float referenceMass, float minRiseScale, float expectedScale)
        {
            _body.mass = mass;
            SetField(_gravity, "_referenceMass", referenceMass);
            SetField(_gravity, "_minRiseScale", minRiseScale);
            Assert.That(Use(AbilityKind.Gravity, 1, 0).Accepted, Is.True);
            Assert.That(_body.useGravity, Is.False);
            _world.Simulate(new SimulationStep(1, 0.02f, 0.02));
            Assert.That(_body.linearVelocity.y, Is.EqualTo(
                _originalGlobalGravity.y * _gravity.GravityFactor * expectedScale * 0.02f).Within(0.00001));
            // Una velocidad previa superior al límite también se recorta sin tocar el empuje horizontal.
            _body.linearVelocity = new Vector3(2f, 10f, 3f);
            _world.Simulate(new SimulationStep(2, 0.02f, 0.04));
            Assert.That(_body.linearVelocity.y,
                Is.EqualTo(_gravity.MaxRiseSpeed * expectedScale).Within(0.00001));
            Assert.That(_body.linearVelocity.x, Is.EqualTo(2f));
            Assert.That(_body.linearVelocity.z, Is.EqualTo(3f));
            _world.Simulate(new SimulationStep(250, 0.02f, 5));
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_body.useGravity, Is.True);
            Assert.That(_body.linearDamping, Is.EqualTo(0.03f));
            Assert.That(_body.angularDamping, Is.EqualTo(0.17f));
            Assert.That(_body.mass, Is.EqualTo(mass));
        }

        [TestCase(true, 0f)]
        [TestCase(true, -1f)]
        [TestCase(true, float.NaN)]
        [TestCase(true, float.PositiveInfinity)]
        [TestCase(true, float.NegativeInfinity)]
        [TestCase(false, 0f)]
        [TestCase(false, -1f)]
        [TestCase(false, float.NaN)]
        [TestCase(false, float.PositiveInfinity)]
        [TestCase(false, float.NegativeInfinity)]
        [TestCase(false, 1.01f)]
        public void PreparedGravity_RejectsInvalidMassBalance_BeforeChangingBody(bool reference, float value)
        {
            var query = new TargetQuery(Origin, Vector3.forward, 10, ManipulationCapabilities.Gravity);
            TargetQueryResult hit = _world.Query(query);
            var prepared = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1),
                hit.TargetId, query, hit.Point, 0, 0, 100, 0, 0, 5, -0.15f, 1.5f, 0.1f,
                reference ? value : 25f, reference ? 0.25f : value);
            Assert.That(_world.Apply(prepared).Reason, Is.EqualTo(ActionReason.Invalid));
            AssertRestored();
        }
    }
}
