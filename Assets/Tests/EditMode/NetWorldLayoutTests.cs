using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools.Utils;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetWorldLayoutTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);
        private static readonly float[] Masses = { 10, 10, 10, 25, 60 };
        private static readonly float[] Scales = { 1, 1, 1, 1.5f, 2 };
        private GameObject _root, _templates;
        private Component _layout, _world;
        private ManipulableBody[] _bodies;
        private ManipulableData _data;
        private SentinelData _sentinelData, _otherSentinelData;
        private BoxCollider _volume, _pit;
        private Transform[] _patrol;

        private static Type NetType(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, PrivateInstance).SetValue(target, value);
        private static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method).Invoke(target, args);
        private static T Property<T>(object target, string property) => (T)target.GetType().GetProperty(property).GetValue(target);
        private static T Entry<T>(object entry, string field) => (T)entry.GetType().GetField(field).GetValue(entry);

        private GameObject Child(string name, bool active = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            go.SetActive(active);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Disposición de prueba");
            _templates = Child("Offline", false);
            _layout = Child("Red").AddComponent(NetType("NetWorldLayout"));
            _data = ScriptableObject.CreateInstance<ManipulableData>();
            _bodies = new ManipulableBody[5];
            for (int i = 0; i < _bodies.Length; ++i)
            {
                var go = Child("Caja " + i, false);
                go.transform.SetParent(_templates.transform);
                go.transform.SetPositionAndRotation(Origin + new Vector3(i * 3, i, 4), Quaternion.Euler(0, i * 10, 0));
                go.transform.localScale = Vector3.one * Scales[i];
                go.AddComponent<BoxCollider>();
                go.AddComponent<Rigidbody>().mass = Masses[i];
                _bodies[i] = go.AddComponent<ManipulableBody>();
                Assert.That(_bodies[i].ConfigureData(_data), Is.True);
            }
            Set(_layout, "_bodyTemplates", _bodies);
            Transform sentinel = Child("Plantilla Centinela", false).transform;
            sentinel.SetParent(_templates.transform);
            sentinel.SetPositionAndRotation(Origin + new Vector3(-7.5f, 0, -4.6f), Quaternion.Euler(0, 49, 0));
            Set(_layout, "_sentinelTemplate", sentinel);
            _patrol = new[] { Child("P0").transform, Child("P1").transform, Child("P2").transform };
            for (int i = 0; i < _patrol.Length; ++i) _patrol[i].position = Origin + Vector3.forward * i * 3;
            Set(_layout, "_patrolPoints", _patrol);
            _volume = Child("Volumen").AddComponent<BoxCollider>();
            _volume.transform.position = Origin;
            _volume.size = new Vector3(30, 30, 30);
            _volume.isTrigger = true;
            _pit = Child("Foso").AddComponent<BoxCollider>();
            _pit.transform.position = Origin + new Vector3(0, -5, 6);
            _pit.size = new Vector3(5, 2, 4);
            _pit.isTrigger = true;
            Set(_layout, "_playableVolume", _volume);
            Set(_layout, "_neutralizationZones", new[] { _pit });
            Set(_layout, "_fallZones", new[] { _pit });
            Set(_layout, "_spawnPoints", new[] { Child("A").transform, Child("B").transform, Child("C").transform });
            UnityEngine.Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_world) _world.GetType().GetMethod("OnDisable", PrivateInstance).Invoke(_world, null);
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_data);
            if (_sentinelData) Object.DestroyImmediate(_sentinelData);
            if (_otherSentinelData) Object.DestroyImmediate(_otherSentinelData);
            UnityEngine.Physics.SyncTransforms();
        }

        private object Body(int index)
        {
            object[] args = { index, null };
            Assert.That((bool)Call(_layout, "TryGetBody", args), Is.True);
            return args[1];
        }

        private ManipulableBody Target()
        {
            var go = Child("Instancia");
            go.transform.position = Origin + new Vector3(-10, 10, -10);
            go.AddComponent<BoxCollider>();
            go.AddComponent<Rigidbody>().useGravity = false;
            return go.AddComponent<ManipulableBody>();
        }

        [Test]
        public void InactiveTemplatesYieldFiveEntriesWithTheirPoseScaleMassAndData()
        {
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True);
            Assert.That(Property<int>(_layout, "BodyCount"), Is.EqualTo(5));
            for (int i = 0; i < 5; ++i)
            {
                object entry = Body(i);
                Assert.That(Entry<float>(entry, "Mass"), Is.EqualTo(Masses[i]));
                Assert.That(Entry<Vector3>(entry, "Scale"), Is.EqualTo(Vector3.one * Scales[i]).Using(Vector3EqualityComparer.Instance));
                Assert.That(Entry<ManipulableData>(entry, "Data"), Is.SameAs(_data));
                Pose pose = Entry<Pose>(entry, "Pose");
                Assert.That(pose.position, Is.EqualTo(_bodies[i].transform.position));
                Assert.That(pose.rotation, Is.EqualTo(_bodies[i].transform.rotation));
            }
        }

        [Test]
        public void CatalogCapturesTemplateMaterialAndMagneticEligibilityAndAppliesMaterialEvenWhenNull()
        {
            var material = new PhysicsMaterial("Deslizador de prueba");
            try
            {
                _bodies[1].GetComponent<Collider>().sharedMaterial = material;
                _bodies[2].gameObject.AddComponent<MagnetismBody>();
                Assert.That(Entry<PhysicsMaterial>(Body(1), "Material"), Is.SameAs(material));
                Assert.That(Entry<PhysicsMaterial>(Body(0), "Material"), Is.Null);
                Assert.That(Entry<bool>(Body(2), "Magnetic"), Is.True);
                Assert.That(Entry<bool>(Body(1), "Magnetic"), Is.False);
                ManipulableBody target = Target();
                Assert.That((bool)Call(_layout, "TryApplyBody", 1, target), Is.True);
                Assert.That(target.GetComponent<Collider>().sharedMaterial, Is.SameAs(material));
                // Plantilla sin material: se asigna null aunque la instancia trajera otro.
                ManipulableBody other = Target();
                other.GetComponent<Collider>().sharedMaterial = material;
                Assert.That((bool)Call(_layout, "TryApplyBody", 0, other), Is.True);
                Assert.That(other.GetComponent<Collider>().sharedMaterial, Is.Null);
            }
            finally { Object.DestroyImmediate(material); }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void SameIndexAppliesSameConfigurationToLateOrRecreatedInstances(int index)
        {
            foreach (ManipulableBody target in new[] { Target(), Target() })
            {
                Vector3 replicatedPosition = target.transform.position;
                Assert.That((bool)Call(_layout, "TryApplyBody", index, target), Is.True);
                Assert.That(target.transform.position, Is.EqualTo(replicatedPosition), "La entrada tardía conserva la pose viva replicada.");
                Assert.That(target.transform.localScale, Is.EqualTo(Vector3.one * Scales[index]).Using(Vector3EqualityComparer.Instance));
                Assert.That(target.GetComponent<Rigidbody>().mass, Is.EqualTo(Masses[index]));
                Assert.That(target.Data, Is.SameAs(_data));
            }
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void InvalidIndexLeavesTargetUntouched(int index)
        {
            ManipulableBody target = Target();
            Assert.That((bool)Call(_layout, "TryApplyBody", index, target), Is.False);
            Assert.That(target.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(target.GetComponent<Rigidbody>().mass, Is.EqualTo(1f));
            Assert.That(target.Data, Is.Null);
        }

        [Test]
        public void CatalogKeepsInitialDesignForRestartAndCannotReconfigureARegisteredBody()
        {
            Pose original = Entry<Pose>(Body(4), "Pose");
            _bodies[4].transform.position += Vector3.right * 10;
            _bodies[4].transform.localScale = Vector3.one;
            _bodies[4].GetComponent<Rigidbody>().mass = 1;
            Assert.That(Entry<Pose>(Body(4), "Pose").position, Is.EqualTo(original.position));
            Assert.That(Entry<float>(Body(4), "Mass"), Is.EqualTo(60));
            Assert.That(Entry<Vector3>(Body(4), "Scale"), Is.EqualTo(Vector3.one * 2).Using(Vector3EqualityComparer.Instance));
            var target = Target();
            using var registry = new ManipulationRegistry();
            registry.Register(target);
            Assert.That((bool)Call(_layout, "TryApplyBody", 4, target), Is.False);
            Assert.That(target.Data, Is.Null);
        }

        [TestCase(0), TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
        public void RetiringGravityAdapterClearsEffectAndRecreatedBodyKeepsCatalogScaleAndMass(int index)
        {
            ManipulableBody target = Target();
            Assert.That((bool)Call(_layout, "TryApplyBody", index, target), Is.True);
            Rigidbody body = target.GetComponent<Rigidbody>();
            body.useGravity = true;
            body.linearDamping = 0.25f;
            var raycast = Child("Raycast de reinicio").AddComponent<RaycastManipulationWorld>();
            // Un mundo nuevo no tiene capas de objetivo (0 por defecto): sin esto el rayo nunca reconoce la caja.
            typeof(RaycastManipulationWorld).GetField("_targetLayers", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(raycast, (LayerMask)~0);
            using var registry = new ManipulationRegistry();
            raycast.Initialize(registry);
            var id = registry.Register(target);
            UnityEngine.Physics.SyncTransforms();
            var query = new TargetQuery(target.transform.position - Vector3.forward * 5, Vector3.forward, 10, ManipulationCapabilities.Gravity);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), id, query,
                target.transform.position, 80, 12, 80, 1, time: 50, duration: 5,
                gravityFactor: -0.15f, maxRiseSpeed: 0.5f, additionalDamping: 0.1f);
            Assert.That(raycast.Apply(manipulation).Accepted, Is.True);
            Assert.That(target.GravityState.IsActive, Is.True);
            Component adapter = target.gameObject.AddComponent(NetType("NetGravityState"));
            Set(adapter, "_body", target);
            adapter.GetType().GetMethod("Despawned").Invoke(adapter, new object[] { null, false });
            Assert.That(target.HasGravityEffect, Is.False);
            Assert.That(target.GravityExpiresAt, Is.Zero);
            Assert.That(body.useGravity, Is.True);
            Assert.That(body.linearDamping, Is.EqualTo(0.25f));
            Assert.That(((IGravityStateSource)adapter).GravityState.IsActive, Is.False);
            registry.Unregister(target);
            ManipulableBody recreated = Target();
            Assert.That((bool)Call(_layout, "TryApplyBody", index, recreated), Is.True);
            Assert.That(recreated.HasGravityEffect, Is.False);
            Assert.That(recreated.transform.localScale, Is.EqualTo(Vector3.one * Scales[index]).Using(Vector3EqualityComparer.Instance));
            Assert.That(recreated.GetComponent<Rigidbody>().mass, Is.EqualTo(Masses[index]));
            raycast.Release();
        }

        [Test]
        public void MissingOrDuplicateSourceMakesLayoutIncomplete()
        {
            _bodies[4] = _bodies[0];
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.False);
            _bodies[4] = null;
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.False);
        }

        private RaycastManipulationWorld ConfigureWorld()
        {
            GameObject go = Child("Mundo físico", false);
            var raycast = go.AddComponent<RaycastManipulationWorld>();
            _world = go.AddComponent(NetType("NetPhysicsWorld"));
            Set(_world, "_world", raycast);
            Set(_world, "_layout", _layout);
            _world.GetType().GetMethod("OnEnable", PrivateInstance).Invoke(_world, null);
            return raycast;
        }

        [Test]
        public void PhysicsWorldPassesRealFallZonesAndExplicitVolumeToRulesAndRecovery()
        {
            var raycast = ConfigureWorld();
            var decoy = _world.gameObject.AddComponent<BoxCollider>();
            decoy.size = Vector3.one;
            Assert.That(raycast.GetType().GetField("_playableVolume", PrivateInstance).GetValue(raycast), Is.SameAs(_volume));
            Assert.That(Property<Bounds>(_world, "PlayableBounds"), Is.EqualTo(_volume.bounds));
            Assert.That((bool)Call(_world, "HasFallen", _pit.bounds.center, -10000f), Is.True, "Foso dentro del volumen y sobre la altura mínima.");
            Assert.That((bool)Call(_world, "HasFallen", Origin, -10000f), Is.False);
            Assert.That((bool)Call(_world, "HasFallen", Origin + Vector3.right * 16, -10000f), Is.True);
            _pit.transform.position += Vector3.right * 10;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(Property<Bounds[]>(_world, "FallBounds")[0], Is.EqualTo(_pit.bounds));
        }

        private SentinelController Sentinel()
        {
            SentinelController controller = CreateSentinel(1000);
            Assert.That((bool)Call(_layout, "ConfigureSentinel", controller), Is.True);
            return controller;
        }

        private SentinelController CreateSentinel(ulong id)
        {
            GameObject go = Child("Centinela", false);
            go.transform.position = Origin + Vector3.forward * 4;
            go.layer = 10;
            go.AddComponent<NavMeshAgent>().enabled = false;
            go.AddComponent<Rigidbody>().mass = 60;
            go.AddComponent<BoxCollider>();
            go.AddComponent<ManipulableBody>(); // Sin datos de recuperación de cajas, igual que el prefab.
            var controller = go.AddComponent<SentinelController>();
            if (!_sentinelData) _sentinelData = ScriptableObject.CreateInstance<SentinelData>();
            Set(_sentinelData, "_occluderMask", (LayerMask)1);
            Set(controller, "_data", _sentinelData);
            Set(controller, "_entityId", id);
            Set(controller, "_patrolPoints", _patrol);
            Set(controller, "_neutralizationZones", new[] { _pit });
            go.SetActive(true);
            controller.GetType().GetMethod("Awake", PrivateInstance).Invoke(controller, null);
            return controller;
        }

        private object SentinelEntry(int index, Component layout = null)
        {
            object[] args = { index, null };
            Assert.That((bool)Call(layout ? layout : _layout, "TryGetSentinel", args), Is.True);
            return args[1];
        }

        [Test] public void OptionalVisualCatalogPreservesIdsAndSelectsOnlyItsVariant()
        {
            var regular = CreateSentinel(1000); var rival = CreateSentinel(1004);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            visual.SetParent(rival.transform, false);
            Set(_layout, "_sentinelTemplates", new[] { regular, rival });
            Set(_layout, "_sentinelVisualTemplates", new[] { null, visual });
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True);
            Assert.That(Entry<Transform>(SentinelEntry(0), "Visual"), Is.Null, "El Centinela regular conserva su prefab.");
            Assert.That(Entry<Transform>(SentinelEntry(1), "Visual"), Is.SameAs(visual));
            Assert.That(Entry<Fracture.Contracts.EntityId>(SentinelEntry(1), "Id"), Is.EqualTo(new Fracture.Contracts.EntityId(1004)));
            Assert.That(Entry<SentinelData>(SentinelEntry(1), "Data"), Is.SameAs(_sentinelData));
        }

        [Test] public void VisualCatalogRejectsWrongLengthAndVisualFromAnotherActor()
        {
            var one = CreateSentinel(1000); var two = CreateSentinel(1001);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube).transform; visual.SetParent(one.transform, false);
            Set(_layout, "_sentinelTemplates", new[] { one, two });
            Set(_layout, "_sentinelVisualTemplates", new[] { visual });
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.False);
            Set(_layout, "_sentinelVisualTemplates", new[] { null, visual });
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.False, "La malla debe pertenecer a la plantilla de ese índice.");
            Set(_layout, "_sentinelVisualTemplates", Array.Empty<Transform>());
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True, "El catálogo visual vacío mantiene Legacy.");
        }

        private List<Pose> SentinelSpawns(Component layout, bool suppress = false)
        {
            var callbacks = Activator.CreateInstance(NetType("PlayerSyncCallbacks"), new object[]
                { null, Vector3.zero, null, null, null, Origin, null, layout, null });
            try
            {
                Set(callbacks, "_noSentinel", suppress);
                var poses = new List<Pose>();
                Action<int, Pose> spawn = (catalogId, pose) =>
                {
                    Assert.That(catalogId, Is.EqualTo(poses.Count + 1));
                    poses.Add(pose);
                };
                callbacks.GetType().GetMethod("ForEachSentinelSpawn", PrivateInstance).Invoke(callbacks, new object[] { spawn });
                return poses;
            }
            finally { ((IDisposable)callbacks).Dispose(); }
        }

        [TestCase(0), TestCase(1), TestCase(2)]
        public void OrderedSentinelTemplatesSupportZeroOneAndTwo(int count)
        {
            Set(_layout, "_sentinelTemplate", null);
            var templates = new SentinelController[count];
            for (int i = 0; i < count; ++i)
            {
                templates[i] = CreateSentinel((ulong)(1000 + i));
                templates[i].transform.position = Origin + Vector3.right * (i * 4);
            }
            Set(_layout, "_sentinelTemplates", templates);
            if (count == 0)
            {
                Set(_layout, "_patrolPoints", null);
                Set(_layout, "_neutralizationZones", null);
            }
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True);
            Assert.That(Property<int>(_layout, "SentinelCount"), Is.EqualTo(count));
            Assert.That(Body(0), Is.Not.Null, "Capturar cajas también debe permitir cero Centinelas.");
            List<Pose> spawns = SentinelSpawns(_layout);
            Assert.That(spawns.Count, Is.EqualTo(count));
            for (int i = 0; i < count; ++i)
            {
                Assert.That(Entry<Fracture.Contracts.EntityId>(SentinelEntry(i), "Id"), Is.EqualTo(templates[i].Id));
                Assert.That(Entry<Pose>(SentinelEntry(i), "Pose").position, Is.EqualTo(templates[i].transform.position));
                Assert.That(spawns[i], Is.EqualTo(Entry<Pose>(SentinelEntry(i), "Pose")));
            }
            Assert.That((bool)Call(_layout, "TryGetSentinel", new object[] { count, null }), Is.False);
            Assert.That((bool)Call(_layout, "TryGetSentinel", new object[] { -1, null }), Is.False);
        }

        [TestCase(false), TestCase(true)]
        public void EmptyListUsesLegacyPosePatrolAndIdentityWithoutSceneMigration(bool nullList)
        {
            if (nullList) Set(_layout, "_sentinelTemplates", null);
            Assert.That(Property<int>(_layout, "SentinelCount"), Is.EqualTo(1));
            object entry = SentinelEntry(0);
            Assert.That(Entry<Pose>(entry, "Pose"), Is.EqualTo(Property<Pose>(_layout, "SentinelPose")));
            SentinelController target = Sentinel();
            Assert.That(target.Id.Value, Is.EqualTo(1000));
            Assert.That(target.CapturePatrolPoints(), Is.EqualTo(_patrol));
            Assert.That(SentinelSpawns(_layout), Is.EqualTo(new[] { Entry<Pose>(entry, "Pose") }));
        }

        [Test]
        public void NoLayoutKeepsLegacyGatewayPosition()
        {
            List<Pose> spawns = SentinelSpawns(null);
            Assert.That(spawns.Count, Is.EqualTo(1));
            Assert.That(spawns[0].position, Is.EqualTo(Origin));
            Assert.That(spawns[0].rotation, Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void NoSentinelQAFlagSuppressesAllNetworkSpawnsIncludingLegacyFallback()
        {
            Set(_layout, "_sentinelTemplates", new[] { CreateSentinel(1000), CreateSentinel(1001) });
            Assert.That(SentinelSpawns(_layout, true), Is.Empty);
            Assert.That(SentinelSpawns(null, true), Is.Empty);
        }

        [Test]
        public void NewListOverridesLegacyAndKeepsIndependentPatrolDataAndIdentityOnBothPeers()
        {
            SentinelController first = CreateSentinel(1001), second = CreateSentinel(1000);
            first.transform.position = Origin + Vector3.left * 5;
            second.transform.position = Origin + Vector3.right * 5;
            Transform[] secondPatrol = { Child("Patrulla Z3").transform };
            Set(second, "_patrolPoints", secondPatrol);
            Set(second, "_neutralizationZones", Array.Empty<BoxCollider>());
            _otherSentinelData = ScriptableObject.CreateInstance<SentinelData>();
            Set(_otherSentinelData, "_occluderMask", (LayerMask)1);
            Set(_otherSentinelData, "_chaseSpeed", 4.5f);
            Set(second, "_data", _otherSentinelData);
            Set(_layout, "_sentinelTemplates", new[] { first, second });
            Set(_layout, "_patrolPoints", null);
            Set(_layout, "_neutralizationZones", null);
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True, "La lista reemplaza los campos antiguos completos.");
            // Otro catálogo, como en un cliente que carga la misma escena al entrar tarde.
            Component peer = Child("Disposición cliente").AddComponent(NetType("NetWorldLayout"));
            foreach (FieldInfo field in _layout.GetType().GetFields(PrivateInstance))
                if (field.IsDefined(typeof(SerializeField), false)) field.SetValue(peer, field.GetValue(_layout));
            foreach (Component layout in new[] { _layout, peer })
            {
                Assert.That(Property<int>(layout, "SentinelCount"), Is.EqualTo(2));
                for (int i = 0; i < 2; ++i)
                {
                    var target = CreateSentinel(9999);
                    Vector3 replicatedPose = target.transform.position;
                    Assert.That((bool)Call(layout, "TryApplySentinel", i, target), Is.True);
                    Assert.That(target.Id, Is.EqualTo(i == 0 ? first.Id : second.Id), "El orden de IDs no se ordena numéricamente.");
                    Assert.That(target.CapturePatrolPoints(), Is.EqualTo(i == 0 ? _patrol : secondPatrol));
                    Assert.That(target.Data, Is.SameAs(i == 0 ? _sentinelData : _otherSentinelData));
                    Assert.That(target.CaptureNeutralizationZones(), Is.EqualTo(i == 0 ? new[] { _pit } : Array.Empty<BoxCollider>()));
                    Assert.That(target.transform.position, Is.EqualTo(replicatedPose), "Nunca restaurar la pose al entrar tarde.");
                }
            }
            Assert.That(Entry<Pose>(SentinelEntry(1), "Pose"), Is.EqualTo(Entry<Pose>(SentinelEntry(1, peer), "Pose")));
        }

        [TestCase("duplicate"), TestCase("identity"), TestCase("null"), TestCase("patrol"), TestCase("data")]
        public void InvalidSentinelListIsRejectedInsteadOfSpawningAmbiguousInstances(string invalid)
        {
            SentinelController first = CreateSentinel(1000), second = CreateSentinel(1001);
            var templates = new[] { first, second };
            if (invalid == "duplicate") templates[1] = first;
            if (invalid == "identity") Set(second, "_entityId", 1000UL);
            if (invalid == "null") templates[1] = null;
            if (invalid == "patrol") Set(second, "_patrolPoints", null);
            if (invalid == "data") Set(second, "_data", null);
            Set(_layout, "_sentinelTemplates", templates);
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.False);
        }

        [Test]
        public void NeutralizationAndForgettingAreIndependentAndRecreationUsesBothInitialPoses()
        {
            SentinelController first = CreateSentinel(1000), second = CreateSentinel(1001);
            first.transform.SetPositionAndRotation(Origin + Vector3.left * 4, Quaternion.Euler(0, 30, 0));
            second.transform.SetPositionAndRotation(Origin + Vector3.right * 4, Quaternion.Euler(0, 150, 0));
            Set(_layout, "_sentinelTemplates", new[] { first, second });
            Pose[] initial = { Entry<Pose>(SentinelEntry(0), "Pose"), Entry<Pose>(SentinelEntry(1), "Pose") };
            // Como el host en NetSentinel.Spawned: la plantilla de escena configura cada instancia y crea su cerebro.
            Assert.That((bool)Call(_layout, "TryApplySentinel", 0, first), Is.True);
            Assert.That((bool)Call(_layout, "TryApplySentinel", 1, second), Is.True);
            Fracture.Contracts.EntityId neutralizedId = default;
            first.Neutralized += change => neutralizedId = change.Sentinel;
            first.transform.position = _pit.bounds.center; // SyncTransforms copia el Transform al cuerpo: moverlo a él
            UnityEngine.Physics.SyncTransforms();
            first.Simulate(new SimulationStep(1, 0.02f, 0.02));
            Assert.That(first.State, Is.EqualTo(SentinelState.Neutralized), "tras la caída");
            Assert.That(neutralizedId, Is.EqualTo(first.Id));
            Assert.That(second.State, Is.EqualTo(SentinelState.Patrol));
            foreach (var sentinel in new[] { first, second })
                sentinel.ForgetTarget(_root.transform, new SimulationStep(2, 0.02f, 0.04));
            Assert.That(first.State, Is.EqualTo(SentinelState.Neutralized), "D-018: olvidar al derribado no resucita al neutralizado.");
            Assert.That(second.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            second.transform.position += Vector3.forward * 10;
            Assert.That(SentinelSpawns(_layout), Is.EqualTo(initial), "El reinicio selecciona ambas poses iniciales, sin omitir al neutralizado.");
            // D-028: SpawnWorld recrea todos; la entrada tardía solo aplica configuración, sin moverlos.
            for (int i = 0; i < 2; ++i)
            {
                Pose spawn = Entry<Pose>(SentinelEntry(i), "Pose");
                Assert.That(spawn, Is.EqualTo(initial[i]));
                SentinelController recreated = CreateSentinel(9999);
                recreated.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                Assert.That((bool)Call(_layout, "TryApplySentinel", i, recreated), Is.True);
                Assert.That(recreated.Id.Value, Is.EqualTo((ulong)(1000 + i)));
                Assert.That(recreated.State, Is.EqualTo(SentinelState.Patrol));
                Assert.That(recreated.transform.position, Is.EqualTo(initial[i].position));
                Assert.That(recreated.transform.rotation, Is.EqualTo(initial[i].rotation));
                Assert.That(recreated.GetComponent<Rigidbody>().isKinematic, Is.True);
            }
        }

        [Test]
        public void ScenePatrolInitialPoseAndPitReplacePrefabDesignAndNeutralizeByFall()
        {
            var sentinel = Sentinel();
            Assert.That(sentinel.GetType().GetField("_patrolPoints", PrivateInstance).GetValue(sentinel), Is.EqualTo(_patrol));
            Assert.That(sentinel.GetType().GetField("_initialPosition", PrivateInstance).GetValue(sentinel),
                Is.EqualTo(Property<Pose>(_layout, "SentinelPose").position));
            NeutralizationCause? cause = null;
            sentinel.Neutralized += change => cause = change.Cause;
            sentinel.GetComponent<Rigidbody>().position = _pit.bounds.center;
            UnityEngine.Physics.SyncTransforms();
            sentinel.Simulate(new SimulationStep(1, 0.02f, 0.02));
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(cause, Is.EqualTo(NeutralizationCause.Fall));
        }

        [TestCase(ManipulationCapabilities.Push)]
        [TestCase(ManipulationCapabilities.Gravity)]
        public void RegisteredSentinelCanBeManipulatedThroughLayerTen(ManipulationCapabilities kind)
        {
            var sentinel = Sentinel();
            GameObject go = Child("Raycast");
            var raycast = go.AddComponent<RaycastManipulationWorld>();
            Set(raycast, "_targetLayers", (LayerMask)(1 << 10));
            using var registry = new ManipulationRegistry();
            raycast.Initialize(registry);
            var id = registry.Register(sentinel.GetComponent<ManipulableBody>());
            UnityEngine.Physics.SyncTransforms();
            var query = new TargetQuery(Origin, Vector3.forward, 10, kind);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), id, query,
                sentinel.transform.position, 80, 12, 80, 0, duration: 5,
                gravityFactor: -0.15f, maxRiseSpeed: 0.5f, additionalDamping: 0.1f);
            Assert.That(raycast.Apply(manipulation).Accepted, Is.True);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Manipulated));
            Assert.That(sentinel.GetComponent<Rigidbody>().isKinematic, Is.False);
            raycast.Release();
        }

        [Test]
        public void AppendedGuardianKeepsS1S2AndTransfersTypeMassScaleAndStableIdentityToHostAndLateProxy()
        {
            var first = CreateSentinel(1000); var second = CreateSentinel(1001); var guardian = CreateSentinel(1002);
            _otherSentinelData = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<SentinelData>(
                "Assets/_SO/AI/SentinelData_Guardian.asset"));
            Set(guardian, "_data", _otherSentinelData);
            guardian.transform.SetPositionAndRotation(new Vector3(9, 0, 44), Quaternion.Euler(0, 180, 0));
            guardian.transform.localScale = Vector3.one * 1.1f;
            Set(_layout, "_sentinelTemplates", new[] { first, second, guardian });
            Assert.That(Property<bool>(_layout, "IsComplete"), Is.True);
            object entry = SentinelEntry(2);
            Assert.That(Entry<float>(entry, "Mass"), Is.EqualTo(80), "El perfil se captura incluso sin Awake Offline.");
            Assert.That(Property<SentinelKind>(entry, "Kind"), Is.EqualTo(SentinelKind.Guardian));
            Pose initial = Entry<Pose>(entry, "Pose");
            guardian.transform.position += Vector3.forward * 8; guardian.GetComponent<Rigidbody>().mass = 1;
            Assert.That(SentinelSpawns(_layout).Count, Is.EqualTo(3));
            Assert.That(SentinelSpawns(_layout)[2], Is.EqualTo(initial), "Reiniciar reutiliza la pose de catálogo.");
            for (int i = 0; i < 2; ++i)
            {
                Assert.That(Entry<Fracture.Contracts.EntityId>(SentinelEntry(i), "Id").Value, Is.EqualTo((ulong)(1000 + i)));
                Assert.That(Entry<SentinelData>(SentinelEntry(i), "Data"), Is.SameAs(_sentinelData));
                Assert.That(Entry<float>(SentinelEntry(i), "Mass"), Is.EqualTo(60));
            }
            foreach (bool proxy in new[] { false, true })
            {
                var target = CreateSentinel(9999);
                Vector3 replicatedPosition = target.transform.position;
                if (proxy) { target.enabled = false; target.GetComponent<Rigidbody>().detectCollisions = false; }
                Assert.That((bool)Call(_layout, "TryApplySentinel", 2, target), Is.True);
                Assert.That(target.Id.Value, Is.EqualTo(1002)); Assert.That(target.Data.Kind, Is.EqualTo(SentinelKind.Guardian));
                Assert.That(target.GetComponent<Rigidbody>().mass, Is.EqualTo(80));
                Assert.That(target.transform.localScale, Is.EqualTo(Vector3.one * 1.1f));
                Assert.That(target.transform.position, Is.EqualTo(replicatedPosition), "La configuración no rebobina un proxy tardío.");
                Assert.That(target.GetComponent<Rigidbody>().isKinematic, Is.True);
                if (proxy)
                {
                    Assert.That(target.enabled || target.GetComponent<NavMeshAgent>().enabled
                        || target.GetComponent<Rigidbody>().detectCollisions, Is.False);
                }
            }
        }
    }
}
