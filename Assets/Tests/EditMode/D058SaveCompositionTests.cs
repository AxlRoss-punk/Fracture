using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Compilación externa posible; ejecución requiere Unity, PhysX y ciclo de componentes reales.</summary>
    public sealed class D058SaveCompositionTests
    {
        private GameObject _root;
        private SafeRestoreProfileData _profile;
        private SaveStationData _data;
        private SaveStation _station;
        private InteractionService _service;
        private CampaignRuntimePorts _scope;
        private Vector3 _origin;
        private static void Set(object o, string field, object value)
            => o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);
        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Estación D058 prueba"); _root.transform.position = Vector3.one * 10000;
            _origin = _root.transform.position;
            _profile = ScriptableObject.CreateInstance<SafeRestoreProfileData>();
            Set(_profile, "_id", "safe"); Set(_profile, "_level", LevelId.N1);
            Set(_profile, "_playerPoseIds", new ulong[] { 1, 2, 3 });
            _data = ScriptableObject.CreateInstance<SaveStationData>();
            Set(_data, "_stationId", 58010UL); Set(_data, "_stationName", "N1_S0"); Set(_data, "_restoreProfile", _profile);
            var button = new GameObject("N1_S0"); button.transform.SetParent(_root.transform, false);
            button.transform.localPosition = new Vector3(0, 0, 2.75f); button.AddComponent<BoxCollider>();
            _station = button.AddComponent<SaveStation>(); Set(_station, "_data", _data);
            var world = _root.AddComponent<RaycastInteractionWorld>();
            _scope = new CampaignRuntimePorts(new CampaignFeatureProfile("D058.1", CampaignSystems.ManualSaves,
                new[] { new CampaignCatalogStamp("parts", 1), new CampaignCatalogStamp("recipes", 1),
                    new CampaignCatalogStamp("shared-rules", 1) }), 10);
            _station.Bind(10, 1, () => _scope.AdmissionOpen);
            _service = new InteractionService(new PlayerId(1), world, 10); _service.BindCampaign(_scope);
            UnityEngine.Physics.SyncTransforms();
        }
        [TearDown] public void TearDown()
        { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); Object.DestroyImmediate(_profile); }
        private void Tick(ulong tick, bool held = true)
        {
            var input = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, interactHeld: held);
            var step = new SimulationStep(tick, .02f, tick * .02d);
            var context = _scope.Context(new CommandId(new PlayerId(1), tick + 1, _service.Generation),
                _station.ActionTargetId, _station.ActionTargetGeneration);
            _service.SimulateCampaign(input, _service.Generation, _origin, Vector3.forward, step, context);
        }
        [Test] public void RealFirstSolidNeedsOneSecondAndOnlyQueuesIntentWithoutTeleport()
        {
            Vector3 before = _station.transform.position;
            for (ulong tick = 0; tick < 50; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty); Tick(50);
            Assert.That(_station.Drain().Length, Is.EqualTo(1));
            for (ulong tick = 51; tick < 120; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty); Assert.That(_station.transform.position, Is.EqualTo(before));
        }
        [Test] public void OccluderAndReleaseCancelHold()
        {
            for (ulong tick = 0; tick < 40; ++tick) Tick(tick);
            var wall = new GameObject("Pared"); wall.transform.SetParent(_root.transform, false);
            wall.transform.localPosition = Vector3.forward; wall.AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            Tick(40); Object.DestroyImmediate(wall); UnityEngine.Physics.SyncTransforms();
            Tick(41); Tick(42, false);
            for (ulong tick = 43; tick < 93; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty); Tick(93); Assert.That(_station.Drain().Length, Is.EqualTo(1));
        }
        [Test] public void MissingAuthoritySamplesCannotCompleteAnIsolatedHold()
        {
            Tick(0); Tick(100); Assert.That(_station.Drain(), Is.Empty);
            for (ulong tick = 101; tick < 150; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty); Tick(150); Assert.That(_station.Drain().Length, Is.EqualTo(1));
        }
        [Test] public void StationOwnRangeIsCheckedEvenWhenInteractionServiceHasLongerRange()
        {
            _station.transform.localPosition += Vector3.forward; UnityEngine.Physics.SyncTransforms();
            for (ulong tick = 0; tick < 100; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty);
        }
        [Test] public void EpochInvalidationRejectsOldFocusAndDoesNotPublishAnIntent()
        {
            Tick(0); _scope.InvalidateWorld(2);
            for (ulong tick = 1; tick < 100; ++tick) Tick(tick);
            Assert.That(_station.Drain(), Is.Empty);
        }
        [Test] public void DisabledManualSavesDoesNotRequireNewConfigurationInOfflineAdapter()
        {
            var actor = new GameObject("Legacy"); actor.transform.SetParent(_root.transform); actor.SetActive(false);
            var driverType = Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true);
            var adapterType = Type.GetType("Fracture.Offline.OfflineSaveAdapter, Fracture.Offline", true);
            var driver = actor.AddComponent(driverType); var adapter = actor.AddComponent(adapterType);
            Assert.DoesNotThrow(() => adapterType.GetMethod("Initialize").Invoke(adapter, new object[] { driver }));
        }
        [Test] public void BothAdaptersRejectPreparationWithoutAPlanInsteadOfDereferencingIt()
        {
            foreach (string name in new[] { "Fracture.Offline.OfflineSaveAdapter, Fracture.Offline",
                "Fracture.Networking.FusionAdapter.NetSaveAdapter, Fracture.Networking.Fusion" })
            {
                var actor = new GameObject("Sin plan"); actor.transform.SetParent(_root.transform); actor.SetActive(false);
                var type = Type.GetType(name, true); var adapter = actor.AddComponent(type);
                var arguments = new object[] { default(CampaignRestoreRequest), null };
                Assert.That(type.GetMethod("PrepareRestore").Invoke(adapter, arguments), Is.False);
            }
        }
        [Test] public void RestoredAnchorMapsItsOwnThreeStaticCandidatesAndRejectsAnotherSceneStation()
        {
            var config = _root.AddComponent<CampaignSaveSceneConfig>(); Set(config, "_stations", new[] { _station });
            var poses = new CampaignSaveSceneConfig.PlayerPose[3];
            for (int i = 0; i < 3; ++i)
            {
                var candidate = new GameObject("Pose " + i); candidate.transform.SetParent(_root.transform, false);
                candidate.transform.localPosition = new Vector3(i * 2, 0, 10);
                poses[i] = new CampaignSaveSceneConfig.PlayerPose { Id = (ulong)i + 1, Pose = candidate.transform };
            }
            Set(config, "_playerPoses", poses);
            var captured = config.CapturePlayerPoses(_data.StationId);
            for (int i = 0; i < 3; ++i) Assert.That(captured[i].position, Is.EqualTo(poses[i].Pose.position));
            Assert.Throws<ArgumentException>(() => config.CapturePlayerPoses(999));
        }
        [TestCase(82UL), TestCase(84UL)]
        public void RestoreCapturedReceiverRebuildsPiecePolarityPoseAndGateWithoutAccessEvent(ulong capturedItem)
        {
            var magneticData = ScriptableObject.CreateInstance<MagnetismData>();
            var config = _root.AddComponent<MagnetismSceneConfig>(); Set(config, "_data", magneticData);
            var anchorObject = new GameObject("Ancla"); anchorObject.transform.SetParent(_root.transform, false);
            anchorObject.transform.localPosition = Vector3.right * 10;
            var anchor = anchorObject.AddComponent<MagnetismAnchor>(); Set(config, "_anchor", anchor);
            var gateObject = new GameObject("Compuerta"); gateObject.transform.SetParent(_root.transform, false);
            var gate = gateObject.AddComponent<MagnetismMechanism>(); Set(config, "_mechanism", gate);
            var panel = new GameObject("Panel"); panel.transform.SetParent(gateObject.transform, false); Set(gate, "_panel", panel.transform);
            var box = new GameObject("Pieza"); box.transform.SetParent(_root.transform, false); box.transform.localPosition = Vector3.left * 5;
            box.AddComponent<BoxCollider>(); var body = box.AddComponent<MagnetismBody>();
            var secondBox = new GameObject("Otra pieza"); secondBox.transform.SetParent(_root.transform, false);
            secondBox.transform.localPosition = Vector3.left * 7; secondBox.AddComponent<BoxCollider>();
            var secondBody = secondBox.AddComponent<MagnetismBody>();
            var binding = anchorObject.AddComponent<MagnetismSaveBinding>();
            Set(binding, "_mechanismId", 80UL); Set(binding, "_poseId", 83UL);
            Set(binding, "_items", new[] { new MagnetismSaveBinding.Item { Id = 82, Template = body },
                new MagnetismSaveBinding.Item { Id = 84, Template = secondBody } });
            Set(binding, "_capturedPose", anchorObject.transform);
            using (var simulation = new MagnetismSimulation(config))
            {
                simulation.Register(1, body); simulation.Register(2, secondBody);
                binding.Bind(simulation, template => template); UnityEngine.Physics.SyncTransforms();
                var captured = new CampaignMechanismState(80, 1, capturedItem, -1, 83); int access = 0;
                simulation.Rules.AccessValidated += _ => ++access;
                Assert.That(binding.CanRestore(captured), Is.True); binding.Restore(captured);
                var restoredBody = capturedItem == 82 ? body : secondBody;
                Assert.That(restoredBody.IsLatched, Is.True); Assert.That(restoredBody.Polarity, Is.EqualTo(MagneticPolarity.Negative));
                Assert.That(restoredBody.Body.position, Is.EqualTo(anchorObject.transform.position)); Assert.That(gate.IsOpen, Is.True);
                Assert.That((capturedItem == 82 ? secondBody : body).IsLatched, Is.False);
                Assert.That(binding.TryCapture(out var restored), Is.True); Assert.That(restored.Matches(captured), Is.True);
                Assert.That(access, Is.Zero);
            }
            Object.DestroyImmediate(magneticData);
        }
    }
}
