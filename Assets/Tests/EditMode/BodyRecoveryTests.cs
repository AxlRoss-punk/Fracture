using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class BodyRecoveryTests
    {
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);
        private readonly List<Object> _created = new List<Object>();
        private readonly List<BodyRecovered> _events = new List<BodyRecovered>();
        private SimulationMode _previousMode;
        private ManipulationRegistry _registry;
        private RaycastManipulationWorld _world;
        private ManipulableData _data;
        private ManipulableBody _target;
        private Rigidbody _body;
        private BoxCollider _volume;
        private EntityId _id;

        [SetUp]
        public void SetUp()
        {
            _previousMode = UnityEngine.Physics.simulationMode;
            UnityEngine.Physics.simulationMode = SimulationMode.Script;
            _events.Clear();
            _registry = new ManipulationRegistry();
            _world = Create("World", Vector3.zero).AddComponent<RaycastManipulationWorld>();
            _volume = Create("Volume", Vector3.up * 3).AddComponent<BoxCollider>();
            _volume.size = new Vector3(30, 8, 30);
            _volume.isTrigger = true;
            SetField(_world, "_playableVolume", _volume);
            SetField(_world, "_targetLayers", (LayerMask)1);
            _data = ScriptableObject.CreateInstance<ManipulableData>();
            _created.Add(_data);
            GameObject box = Create("Box", Vector3.zero);
            box.AddComponent<BoxCollider>();
            _body = box.AddComponent<Rigidbody>();
            _body.useGravity = false;
            _body.linearDamping = 0.03f;
            _body.mass = 25;
            _target = box.AddComponent<ManipulableBody>();
            SetField(_target, "_data", _data);
            UnityEngine.Physics.SyncTransforms();
            _id = _registry.Register(_target);
            _world.Initialize(_registry);
            _world.BodyRecovered += _events.Add;
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                _world.BodyRecovered -= _events.Add;
                _world.Release();
                _registry.Dispose();
                for (int i = _created.Count - 1; i >= 0; --i)
                    if (_created[i]) Object.DestroyImmediate(_created[i]);
                _created.Clear();
                UnityEngine.Physics.SyncTransforms();
            }
            finally { UnityEngine.Physics.simulationMode = _previousMode; }
        }

        private GameObject Create(string name, Vector3 offset)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = Origin + offset;
            return go;
        }

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(target, value);

        private void Move(Vector3 offset)
        {
            _body.position = Origin + offset;
            _body.transform.position = _body.position;
            UnityEngine.Physics.SyncTransforms();
        }

        private void Step(ulong tick, double time, bool simulatePhysics = false)
        {
            _world.Simulate(new SimulationStep(tick, 0.02f, time));
            if (simulatePhysics) UnityEngine.Physics.Simulate(0.02f);
        }

        private void Float()
        {
            var query = new TargetQuery(_body.position - Vector3.forward * 4,
                Vector3.forward, 10, ManipulationCapabilities.Gravity);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1),
                _id, query, _body.position, 0, 0, 100, 0, 0, 5, -0.15f, 0.5f, 0.1f);
            Assert.That(_world.Apply(manipulation).Accepted, Is.True);
        }

        [TestCase(16f, 0f, 0f, RecoveryReason.OutsideSides)]
        [TestCase(-16f, 0f, 0f, RecoveryReason.OutsideSides)]
        [TestCase(0f, 0f, 16f, RecoveryReason.OutsideSides)]
        [TestCase(0f, 0f, -16f, RecoveryReason.OutsideSides)]
        [TestCase(0f, -2f, 0f, RecoveryReason.BelowVolume)]
        public void Outside_RecoversOnlyAfterFullDelay(float x, float y, float z, RecoveryReason reason)
        {
            Vector3 offset = new Vector3(x, y, z);
            Move(offset);
            Step(0, 0);
            Step(49, 0.98);
            Assert.That(_body.position, Is.EqualTo(Origin + offset));
            Assert.That(_events, Is.Empty);
            Step(50, 1);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_target.Id, Is.EqualTo(_id));
            Assert.That(_events.Count, Is.EqualTo(1));
            Assert.That(_events[0].EntityId, Is.EqualTo(_id));
            Assert.That(_events[0].Reason, Is.EqualTo(reason));
            Assert.That(_events[0].Tick, Is.EqualTo(50));
        }

        [Test]
        public void Ceiling_CancelsGravityWithoutTeleport_ThenFalls()
        {
            _body.useGravity = true;
            Float();
            Move(Vector3.up * 8);
            Vector3 position = _body.position;
            Step(0, 0);
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_body.position, Is.EqualTo(position));
            Assert.That(_body.useGravity, Is.True);
            Assert.That(_body.linearDamping, Is.EqualTo(0.03f));
            Step(50, 1, true);
            Assert.That(_body.position.y, Is.LessThan(position.y));
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void Recovery_ResetsVelocitiesEffectsAndRotation_PreservesIdentityAndMass()
        {
            Float();
            Move(Vector3.right * 16);
            _body.rotation = Quaternion.Euler(20, 40, 60);
            _body.transform.rotation = _body.rotation;
            _body.linearVelocity = new Vector3(2, 3, 4);
            _body.angularVelocity = Vector3.one;
            Step(0, 0);
            Step(50, 1);
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(_body.angularVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(_body.rotation, Quaternion.identity), Is.LessThan(0.001f));
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_target.GravityExpiresAt, Is.Zero);
            Assert.That(_body.useGravity, Is.False);
            Assert.That(_body.linearDamping, Is.EqualTo(0.03f));
            Assert.That(_target.Id, Is.EqualTo(_id));
            Assert.That(_body.mass, Is.EqualTo(25));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OccupiedPose_PostponesAndRetries_AlsoChecksChildCollider(bool childCollider)
        {
            if (childCollider)
            {
                GameObject child = Create("Child", Vector3.right * 2);
                child.transform.SetParent(_body.transform, true);
                child.AddComponent<BoxCollider>();
            }
            BoxCollider blocker = Create("Blocker", childCollider ? Vector3.right * 2 : Vector3.zero)
                .AddComponent<BoxCollider>();
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events, Is.Empty);
            Assert.That(_body.position, Is.EqualTo(Origin + Vector3.right * 16));
            blocker.enabled = false;
            Step(51, 1.02);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [Test]
        public void TriggersAndOwnColliders_DoNotBlockPose()
        {
            Create("Trigger", Vector3.zero).AddComponent<BoxCollider>().isTrigger = true;
            // La caja actual todavía se solapa con su propia pose original al salir del volumen movido.
            _volume.center = new Vector3(-15.1f, 0, 0);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [Test]
        public void InsideVolume_DoesNotTouchPoseOrVelocities()
        {
            _body.linearVelocity = Vector3.right;
            _body.angularVelocity = Vector3.up;
            Step(0, 0);
            Step(100, 2);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.right));
            Assert.That(_body.angularVelocity, Is.EqualTo(Vector3.up));
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void Reentry_ResetsDelay()
        {
            Move(Vector3.right * 16);
            Step(0, 0);
            Move(Vector3.zero);
            Step(25, 0.5);
            Move(Vector3.right * 16);
            Step(26, 0.52);
            Step(50, 1);
            Assert.That(_events, Is.Empty);
            Step(76, 1.52);
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [Test]
        public void DuplicateTick_DoesNotRecoverTwice_EvenIfMovedOutsideAgain()
        {
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Move(Vector3.right * 16);
            Step(50, 1);
            Step(49, 0.98);
            Assert.That(_events.Count, Is.EqualTo(1));
            Step(51, 1.02);
            Step(100, 2);
            Assert.That(_events.Count, Is.EqualTo(1));
            Step(102, 2.04);
            Assert.That(_events.Count, Is.EqualTo(2));
        }

        [Test]
        public void RegisterAgain_DoesNotRecaptureLostPose()
        {
            Move(Vector3.right * 16);
            Assert.That(_registry.Register(_target), Is.EqualTo(_id));
            Step(0, 0);
            Step(50, 1);
            Assert.That(_body.position, Is.EqualTo(Origin));
        }

        [TestCase("data")]
        [TestCase("volume")]
        public void MissingConfiguration_PreservesF104Behaviour(string missing)
        {
            if (missing == "data") SetField(_target, "_data", null);
            else SetField(_world, "_playableVolume", null);
            Float();
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_target.HasGravityEffect, Is.True);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void ConfiguredDelayAndCapabilities_AreReadWithoutChangingAsset()
        {
            SetField(_data, "_recoveryDelay", 2f);
            SetField(_data, "_capabilities", ManipulationCapabilities.Push);
            Assert.That(_target.Capabilities, Is.EqualTo(ManipulationCapabilities.Push));
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events, Is.Empty);
            Step(100, 2);
            Assert.That(_events.Count, Is.EqualTo(1));
            Assert.That(_data.RecoveryDelay, Is.EqualTo(2f));
        }

        [Test]
        public void ReappliedGravityAboveCeiling_IsCancelledOnNextStep()
        {
            Move(Vector3.up * 8);
            Float();
            Step(0, 0);
            Assert.That(_target.HasGravityEffect, Is.False);
            Float();
            Step(1, 0.02);
            Assert.That(_target.HasGravityEffect, Is.False);
            Assert.That(_body.position, Is.EqualTo(Origin + Vector3.up * 8));
        }

        [Test]
        public void CeilingPolicy_CanKeepEffectWithoutTeleport()
        {
            SetField(_data, "_ceilingPolicy", CeilingPolicy.KeepEffect);
            Float();
            Move(Vector3.up * 8);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_target.HasGravityEffect, Is.True);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void NewBoxPenetratingOneCentimetre_PostponesUntilRemoved()
        {
            BoxCollider blocker = Create("Blocker", Vector3.right * 0.99f).AddComponent<BoxCollider>();
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events, Is.Empty);
            Assert.That(_body.position, Is.EqualTo(Origin + Vector3.right * 16));
            blocker.enabled = false;
            UnityEngine.Physics.SyncTransforms();
            Step(51, 1.02);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OriginalShallowContact_AllowsRecovery(bool exactContact)
        {
            Create("Floor", Vector3.down * (exactContact ? 1f : 0.99f))
                .AddComponent<BoxCollider>();
            RegisterWithCurrentContacts();
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReplacedOrMovedSupport_DoesNotRetainTolerance(bool replace)
        {
            BoxCollider support = Create("Support", Vector3.down).AddComponent<BoxCollider>();
            RegisterWithCurrentContacts();
            Move(Vector3.right * 16);
            if (replace)
            {
                Object.DestroyImmediate(support);
                support = Create("Replacement", Vector3.down * 0.99f).AddComponent<BoxCollider>();
            }
            else
                support.transform.position += Vector3.up * 0.01f;
            UnityEngine.Physics.SyncTransforms();
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events, Is.Empty);
            Assert.That(_body.position, Is.EqualTo(Origin + Vector3.right * 16));
            support.enabled = false;
            UnityEngine.Physics.SyncTransforms();
            Step(51, 1.02);
            Assert.That(_body.position, Is.EqualTo(Origin));
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        private void RegisterWithCurrentContacts()
        {
            // El apoyo debe existir al capturar la pose inicial, no aparecer después del registro.
            _registry.Unregister(_target);
            UnityEngine.Physics.SyncTransforms();
            _id = _registry.Register(_target);
        }

        [Test]
        public void FloorContactAndNearbyNonOverlappingCollider_DoNotBlockRecovery()
        {
            Create("Floor", Vector3.down).AddComponent<BoxCollider>().size = new Vector3(30, 1, 30);
            // Está dentro de la esfera de consulta, pero fuera de la caja: exige comprobar la forma real.
            Create("Near", new Vector3(0.6f, 0.6f, 0f)).AddComponent<BoxCollider>()
                .size = Vector3.one * 0.1f;
            RegisterWithCurrentContacts();
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events.Count, Is.EqualTo(1));
        }

        [Test]
        public void SimultaneousRecoveries_DoNotOverlapAtSameOriginalPose()
        {
            GameObject second = Create("Second", Vector3.zero);
            second.AddComponent<BoxCollider>();
            Rigidbody other = second.AddComponent<Rigidbody>();
            other.useGravity = false;
            ManipulableBody target = second.AddComponent<ManipulableBody>();
            SetField(target, "_data", _data);
            _registry.Register(target);
            second.transform.position = Origin + Vector3.left * 16;
            other.position = second.transform.position;
            Move(Vector3.right * 16);
            Step(0, 0);
            Step(50, 1);
            Assert.That(_events.Count, Is.EqualTo(1));
            Assert.That(Vector3.Distance(_body.position, other.position), Is.GreaterThan(1));
        }

        [Test]
        public void RecoveryEvent_CanUnregisterBodyWithoutInvalidatingStep()
        {
            _world.BodyRecovered += recovered => _registry.Unregister(_target);
            Move(Vector3.right * 16);
            Step(0, 0);
            Assert.DoesNotThrow(() => Step(50, 1));
            Assert.That(_events.Count, Is.EqualTo(1));
        }
    }
}
