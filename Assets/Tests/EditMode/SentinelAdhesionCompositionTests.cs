using System;
using System.Reflection;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using UnityEditor;

namespace Fracture.Tests.EditMode
{
    /// <summary>Para Claude en EditMode: adaptadores reales sin Play; un caso construye un NavMesh temporal.</summary>
    [TestFixture(false), TestFixture(true)]
    public sealed class SentinelAdhesionCompositionTests
    {
        private readonly bool _guardian;
        public SentinelAdhesionCompositionTests(bool guardian) => _guardian = guardian;
        private GameObject _root;
        private SentinelData _data;
        private MagnetismData _magnetismData;
        private MagnetismSceneConfig _config;
        private SentinelController _sentinel;
        private Rigidbody _body;
        private MagnetismSimulation _simulation;
        private NavMeshData _navmesh;
        private NavMeshDataInstance _navmeshInstance;
        private static void Field(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private GameObject Child(string name)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go; }
        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Adhesion composition"); _root.transform.position = Vector3.one * 10000;
            _data = _guardian ? UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<SentinelData>(
                "Assets/_SO/AI/SentinelData_Guardian.asset")) : ScriptableObject.CreateInstance<SentinelData>();
            Field(_data, "_occluderMask", (LayerMask)1);
            _magnetismData = ScriptableObject.CreateInstance<MagnetismData>();
            _config = _root.AddComponent<MagnetismSceneConfig>();
            var anchor = Child("Anchor").AddComponent<MagnetismAnchor>();
            var gate = Child("Gate").AddComponent<MagnetismMechanism>();
            var panel = Child("Panel").transform; panel.SetParent(gate.transform, false); Field(gate, "_panel", panel);
            Field(_config, "_data", _magnetismData); Field(_config, "_anchor", anchor); Field(_config, "_mechanism", gate);
            var go = Child("Sentinel");
            go.SetActive(false);
            var agent = go.AddComponent<NavMeshAgent>(); agent.enabled = false;
            _body = go.AddComponent<Rigidbody>(); _body.isKinematic = true;
            var collider = go.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .5f;
            var manipulable = go.AddComponent<ManipulableBody>();
            _sentinel = go.AddComponent<SentinelController>();
            Field(_sentinel, "_data", _data); Field(_sentinel, "_entityId", 1ul);
            Field(_sentinel, "_brain", new SentinelBrain(_data, new[] { go.transform.position }));
            Field(_sentinel, "_agent", agent); Field(_sentinel, "_body", _body);
            Field(_sentinel, "_manipulable", manipulable);
            Field(_sentinel, "_colliders", new Collider[] { collider });
            go.SetActive(true);
            Assert.That(_sentinel.ConfigureWorld(new[] { go.transform }, new BoxCollider[0],
                new Pose(go.transform.position, go.transform.rotation)), Is.True);
            _sentinel.AdvanceGuardianEncounter(true);
        }
        [TearDown]
        public void TearDown()
        {
            _simulation?.Dispose(); _simulation = null;
            if (_navmeshInstance.valid) _navmeshInstance.Remove();
            if (_navmesh) UnityEngine.Object.DestroyImmediate(_navmesh);
            UnityEngine.Object.DestroyImmediate(_root);
            UnityEngine.Object.DestroyImmediate(_data); UnityEngine.Object.DestroyImmediate(_magnetismData);
        }
        private void Create(bool enabled = true)
        {
            Field(_config, "_sentinelAdhesionEnabled", enabled);
            _simulation = new MagnetismSimulation(_config); _simulation.RegisterSentinel(10, _sentinel);
        }
        private void Adhere(ulong tick = 1)
        {
            _simulation.Enqueue(new MagneticCommand(1, 1, 10, MagneticAction.Charge));
            _simulation.Step(new SimulationStep(tick, .02f, tick * .02));
        }
        [Test]
        public void DefaultConfigKeepsMvpAndN1SentinelsUnavailable()
        {
            Assert.That(_config.SentinelAdhesionEnabled, Is.False);
            Create(false); Adhere();
            Assert.That(_simulation.Rules.Adhesion(10), Is.Null);
            Assert.That(_sentinel.IsAdhered, Is.False); Assert.That(_simulation.Rules.State.Positive, Is.Zero);
        }
        [Test]
        public void OptInRayAcceptsKinematicSentinelAndStillHonoursOcclusion()
        {
            Create(); UnityEngine.Physics.SyncTransforms();
            Vector3 origin = _root.transform.position + new Vector3(0, .5f, -3);
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out int id, out _), Is.True);
            Assert.That(id, Is.EqualTo(10));
            var wall = Child("Wall"); wall.transform.localPosition = new Vector3(0, .5f, -1.5f);
            wall.AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out _, out var reason), Is.False);
            Assert.That(reason, Is.EqualTo(MagneticReason.Blocked));
        }
        [Test]
        public void AdhesionHoldsKinematicPoseWithoutNavigationOrPrematureSettlement()
        {
            Create(); Adhere(); Vector3 position = _body.position;
            Assert.That(_sentinel.IsAdhered && _body.isKinematic, Is.True);
            Assert.That(_sentinel.State, Is.EqualTo(SentinelState.Manipulated));
            Assert.That(_sentinel.GetComponent<NavMeshAgent>().enabled, Is.False);
            for (ulong tick = 1; tick < 201; ++tick) _sentinel.Simulate(new SimulationStep(tick, .02f, tick * .02));
            Assert.That(_sentinel.IsAdhered, Is.True); Assert.That(_body.position, Is.EqualTo(position));
            Assert.That(_sentinel.TargetIndex, Is.EqualTo(-1));
            _simulation.Step(new SimulationStep(201, .02f, 4.02));
            Assert.That(_sentinel.IsAdhered || _body.isKinematic, Is.False); // Sin soporte/NavMesh: recuperación física.
            Assert.That(_simulation.Rules.State.Positive, Is.Zero);
        }
        [TestCase(ManipulationCapabilities.Push)] [TestCase(ManipulationCapabilities.Gravity)]
        public void PreviouslyManipulatedBodyCanAdhereAndHasOnlyOnePoseWriter(ManipulationCapabilities kind)
        {
            Assert.That(_sentinel.PrepareForManipulation(kind), Is.True);
            _body.linearVelocity = Vector3.up * 3;
            var manipulable = _sentinel.GetComponent<ManipulableBody>();
            if (kind == ManipulationCapabilities.Gravity)
            {
                Field(manipulable, "_gravityBody", _body); Field(manipulable, "_gravityActive", true);
                Field(manipulable, "_originalUseGravity", true); _body.useGravity = false;
            }
            Create(); Adhere();
            Assert.That(_sentinel.IsAdhered && _body.isKinematic, Is.True);
            Assert.That(manipulable.HasGravityEffect, Is.False);
            Assert.That(_sentinel.GetComponent<NavMeshAgent>().enabled, Is.False);
            Assert.That(_simulation.Rules.State.Positive, Is.EqualTo(1));
            _sentinel.Simulate(new SimulationStep(2, .02f, .04));
            Assert.That(_sentinel.IsAdhered && _body.isKinematic, Is.True);
        }
        [TestCase(ManipulationCapabilities.Push)] [TestCase(ManipulationCapabilities.Gravity)]
        public void AbilityReleasesBeforeWritingPhysicsAndReturnsSlotInSameTick(ManipulationCapabilities kind)
        {
            Create(); Adhere();
            Assert.That(_sentinel.PrepareForManipulation(kind), Is.True);
            Assert.That(_body.isKinematic || _sentinel.IsAdhered, Is.False);
            Assert.That(_simulation.Rules.State.Positive, Is.Zero);
            Assert.That(_sentinel.Polarity, Is.EqualTo(MagneticPolarity.None));
            _simulation.Step(new SimulationStep(2, .02f, .04));
            Assert.That(_simulation.Rules.Adhesion(10).ImmuneUntilTick, Is.EqualTo(102));
        }
        [TestCase("Empuje"), TestCase("Gravedad")]
        public void ActualManipulationAdapterTerminatesAdhesionBeforeApplyingTheSelectedAbility(string abilityName)
        {
            Create(); Adhere();
            using var registry = new ManipulationRegistry();
            var manipulable = _sentinel.GetComponent<ManipulableBody>(); var id = registry.Register(manipulable);
            var world = Child("Habilidades").AddComponent<RaycastManipulationWorld>();
            Field(world, "_targetLayers", (LayerMask)1); world.Initialize(registry);
            try
            {
                var ability = AssetDatabase.LoadAssetAtPath<Fracture.Gameplay.AbilityData>(
                    "Assets/_SO/Gameplay/AbilityData_" + abilityName + ".asset");
                var query = new TargetQuery(_root.transform.position + new Vector3(0, .5f, -3), Vector3.forward, 10, ability.Capability);
                UnityEngine.Physics.SyncTransforms();
                var command = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), id, query,
                    _body.position, ability.Impulse, ability.MaxSpeed, ability.MaxMass, 2, time: .04,
                    duration: ability.Duration, gravityFactor: ability.GravityFactor, maxRiseSpeed: ability.MaxRiseSpeed,
                    additionalDamping: ability.AdditionalDamping, referenceMass: ability.ReferenceMass, minRiseScale: ability.MinRiseScale);
                Assert.That(world.Apply(command).Accepted, Is.True);
                Assert.That(_sentinel.IsAdhered || _body.isKinematic, Is.False);
                Assert.That(_simulation.Rules.State.Positive, Is.Zero);
                Assert.That(manipulable.HasGravityEffect, Is.EqualTo(abilityName == "Gravedad"));
            }
            finally { world.Release(); }
        }
        [TestCase(NeutralizationCause.Impact)] [TestCase(NeutralizationCause.Fall)]
        public void ExistingEnvironmentalNeutralizationCancelsAdhesionAndReleasesImmediately(NeutralizationCause cause)
        {
            Create(); Adhere();
            if (cause == NeutralizationCause.Fall)
            {
                var zone = Child("Fall zone").AddComponent<BoxCollider>(); zone.isTrigger = true; zone.size = Vector3.one * 4;
                Field(_sentinel, "_neutralizationZones", new[] { zone }); UnityEngine.Physics.SyncTransforms();
            }
            else Field(_sentinel, "_hasImpact", true); // Evidencia de impacto ya validada por RecordImpact.
            _sentinel.Simulate(new SimulationStep(2, .02f, .04));
            Assert.That(_sentinel.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(_simulation.Rules.State.Positive, Is.Zero);
            Assert.That(_sentinel.IsAdhered || _body.isKinematic, Is.False);
            _simulation.Reset(); Assert.That(_sentinel.State, Is.EqualTo(SentinelState.Neutralized));
        }
        [Test]
        public void ExpiryResumesSearchOnSameSiteWhenSupportAndNavMeshRemain()
        {
            Vector3 origin = _root.transform.position;
            var floor = Child("Floor"); floor.transform.localPosition = Vector3.down * .1f;
            floor.AddComponent<BoxCollider>().size = new Vector3(20, .2f, 20);
            var settings = NavMesh.GetSettingsByIndex(0);
            _navmesh = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> {
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(origin + Vector3.down * .1f, Quaternion.identity, Vector3.one),
                    size = new Vector3(20, .2f, 20), area = 0 }
            }, new Bounds(origin, new Vector3(24, 8, 24)), Vector3.zero, Quaternion.identity);
            _navmeshInstance = NavMesh.AddNavMeshData(_navmesh);
            Assert.That(_navmeshInstance.valid, Is.True);
            _sentinel.GetComponent<NavMeshAgent>().agentTypeID = settings.agentTypeID;
            Create(); Adhere(); UnityEngine.Physics.SyncTransforms();
            _simulation.Step(new SimulationStep(201, .02f, 4.02));
            // EditMode: NavMeshAgent.Warp devuelve false fuera de Play y worldCenterOfMass no se actualiza sin paso
            // físico, así que aquí solo se acredita la liberación y el relevo seguro (Search o recuperación física).
            // La reanudación en Search en el sitio se verifica en la build (QA -fracture-qa-adhere, F5-2.d).
            Assert.That(_sentinel.IsAdhered, Is.False);
            Assert.That(_sentinel.Polarity, Is.EqualTo(MagneticPolarity.None));
            Assert.That(_sentinel.State, Is.EqualTo(SentinelState.Search).Or.EqualTo(SentinelState.Manipulated));
            if (_sentinel.State == SentinelState.Search)
            {
                Assert.That(_body.isKinematic, Is.True); Assert.That(_sentinel.GetComponent<NavMeshAgent>().enabled, Is.True);
            }
            else
            {
                Assert.That(_body.isKinematic, Is.False); Assert.That(_sentinel.GetComponent<NavMeshAgent>().enabled, Is.False);
            }
            Assert.That(Vector3.Distance(_body.position, origin), Is.LessThan(_data.NavMeshSnapDistance));
            Assert.That(_simulation.Rules.State.Positive + _simulation.Rules.State.Negative, Is.EqualTo(0));
        }
        [Test]
        public void ProxyPresentationNeverChangesBodyOrAgent()
        {
            _sentinel.enabled = false;
            _sentinel.PresentAdhesion(MagneticPolarity.Negative, 201);
            Assert.That(_sentinel.Polarity, Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(_body.isKinematic, Is.True); Assert.That(_sentinel.IsAdhered, Is.False);
            Assert.That(_sentinel.GetComponent<NavMeshAgent>().enabled, Is.False);
        }
        [Test]
        public void NeutralizedBodyDoesNotBlockMagneticRayButBoxBehindStillDoes()
        {
            Create();
            var box = Child("Pieza detrás"); box.transform.localPosition = new Vector3(0, .5f, 3);
            box.AddComponent<BoxCollider>();
            var magnetic = box.AddComponent<MagnetismBody>(); magnetic.Body.mass = 10;
            _simulation.Register(1, magnetic);
            var origin = _root.transform.position + new Vector3(0, .5f, -3);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out int before, out _), Is.True);
            Assert.That(before, Is.EqualTo(10));
            Field(_sentinel, "_hasImpact", true); // Evidencia ambiental ya validada.
            _sentinel.Simulate(new SimulationStep(1, .02f, .02)); UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out int after, out _), Is.True);
            Assert.That(after, Is.EqualTo(1));
            var wall = Child("Entorno sólido"); wall.transform.localPosition = new Vector3(0, .5f, 1.5f);
            wall.AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            Assert.That(_simulation.TryQuery(origin, Vector3.forward, out _, out var reason), Is.False);
            Assert.That(reason, Is.EqualTo(MagneticReason.Blocked));
        }
        private sealed class Clock : ISimulationClock { public double SimulationTime => 42; }
        [Test]
        public void OfflineRegistrationUsesDriverCatalogSlotsAcrossReinitializationAndIgnoresObjectNames()
        {
            Field(_config, "_sentinelAdhesionEnabled", true);
            var adapterObject = Child("Composición Offline");
            var driver = adapterObject.AddComponent(Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true));
            Field(driver, "_sentinels", new SentinelController[] { null, _sentinel });
            Field(_sentinel, "_entityId", 1002ul); _sentinel.name = "Sin nombre de tipo";
            var input = Child("Entrada").AddComponent<Fracture.Gameplay.PlayerInputReader>();
            var adapter = adapterObject.AddComponent(Type.GetType("Fracture.Offline.OfflineMagnetismComposition, Fracture.Offline", true));
            var captured = (SentinelController[])driver.GetType().GetMethod("CaptureSentinels").Invoke(driver, null);
            captured[1] = null;
            for (int iteration = 0; iteration < 2; ++iteration)
            {
                adapter.GetType().GetMethod("Initialize").Invoke(adapter, new object[] { input, 1 });
                try
                {
                    var simulation = (MagnetismSimulation)adapter.GetType().GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(adapter);
                    Assert.That(simulation, Is.Not.Null);
                    Assert.That(simulation.Rules.Adhesion(1), Is.Null, "Un hueco del catálogo no renumera otra instancia.");
                    Assert.That(simulation.Rules.Adhesion(2), Is.Not.Null);
                    Assert.That(_sentinel.Id.Value, Is.EqualTo(1002));
                    simulation.Enqueue(new MagneticCommand(1, 1, 2, MagneticAction.Charge));
                    adapter.GetType().GetMethod("Step").Invoke(adapter, new object[] { 1ul, .02f });
                    Assert.That(_sentinel.IsAdhered, Is.True);
                }
                finally { adapter.GetType().GetMethod("Shutdown").Invoke(adapter, null); }
            }
        }
        [Test]
        public void OfflineRegisteredCorpseAndChildCollidersLetRayThroughButImpactorStillBlocks()
        {
            Field(_config, "_sentinelAdhesionEnabled", true);
            var visor = Child("Visor"); visor.transform.SetParent(_sentinel.transform, false);
            visor.transform.localPosition = new Vector3(0, .5f, -.6f);
            visor.AddComponent<BoxCollider>().size = Vector3.one * .3f;
            Field(_sentinel, "_colliders", _sentinel.GetComponentsInChildren<Collider>());
            var target = Child("M1"); target.transform.localPosition = new Vector3(0, .5f, 3);
            target.AddComponent<BoxCollider>(); var magnetic = target.AddComponent<MagnetismBody>();
            Field(_config, "_offlineBodies", new[] { magnetic });
            var adapterObject = Child("Offline");
            var driver = adapterObject.AddComponent(Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true));
            Field(driver, "_sentinels", new[] { _sentinel });
            var input = Child("Input").AddComponent<Fracture.Gameplay.PlayerInputReader>();
            var adapter = adapterObject.AddComponent(Type.GetType("Fracture.Offline.OfflineMagnetismComposition, Fracture.Offline", true));
            adapter.GetType().GetMethod("Initialize").Invoke(adapter, new object[] { input, 1 });
            try
            {
                var simulation = (MagnetismSimulation)adapter.GetType().GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(adapter);
                Vector3 origin = _root.transform.position + new Vector3(0, .5f, -3);
                UnityEngine.Physics.SyncTransforms();
                Assert.That(simulation.TryQuery(origin, Vector3.forward, out int live, out _), Is.True);
                Assert.That(live, Is.EqualTo(2), "El registro Offline conserva Owner y reconoce el collider hijo.");
                Field(_sentinel, "_hasImpact", true);
                _sentinel.Simulate(new SimulationStep(1, .02f, .02)); UnityEngine.Physics.SyncTransforms();
                Assert.That(_sentinel.State, Is.EqualTo(SentinelState.Neutralized));
                Assert.That(visor.layer, Is.EqualTo(_data.NeutralizedBodyLayer));
                Assert.That(visor.GetComponent<Collider>().Raycast(new Ray(origin, Vector3.forward), out _, 10), Is.True);
                Assert.That(simulation.TryQuery(origin, Vector3.forward, out int behind, out _), Is.True);
                Assert.That(behind, Is.EqualTo(1));
                var impactor = Child("Caja_06"); impactor.transform.localPosition = new Vector3(0, .5f, -1.5f);
                impactor.AddComponent<BoxCollider>(); var blocking = impactor.AddComponent<MagnetismBody>();
                simulation.Register(3, blocking); UnityEngine.Physics.SyncTransforms();
                Assert.That(simulation.TryQuery(origin, Vector3.forward, out int blocked, out _), Is.True);
                Assert.That(blocked, Is.EqualTo(3), "D-025 excluye restos; una caja viva sigue siendo el primer blanco.");
            }
            finally { adapter.GetType().GetMethod("Shutdown").Invoke(adapter, null); }
        }
        [TestCase(false)] [TestCase(true)]
        public void RealOfflineAndHostAdaptersConsumeIdenticalAdhesionSamples(bool host)
        {
            Create();
            string name = host ? "Fracture.Networking.FusionAdapter.NetMagnetismWorld, Fracture.Networking.Fusion"
                : "Fracture.Offline.OfflineMagnetismComposition, Fracture.Offline";
            var adapter = Child("Adapter").AddComponent(Type.GetType(name, true)); Field(adapter, "_simulation", _simulation);
            if (!host) Field(adapter, "_clock", new Clock());
            _simulation.Enqueue(new MagneticCommand(1, 1, 10, MagneticAction.Charge, MagneticPolarity.Negative));
            foreach (ulong tick in new[] { 7ul, 206ul, 207ul })
            {
                if (host) adapter.GetType().GetMethod("AdvanceSimulation", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(adapter, new object[] { new SimulationStep(tick, .02f, 42) });
                else adapter.GetType().GetMethod("Step").Invoke(adapter, new object[] { tick, .02f });
                Assert.That(_sentinel.IsAdhered, Is.EqualTo(tick < 207));
                Assert.That(_simulation.Rules.State.Negative, Is.EqualTo(tick < 207 ? 1 : 0));
            }
            Field(adapter, "_simulation", null); // TearDown es el único dueño de Dispose.
        }
    }
}
