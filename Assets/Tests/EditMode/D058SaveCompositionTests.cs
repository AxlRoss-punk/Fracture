using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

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
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private T Data<T>() where T : ScriptableObject
        { var data = ScriptableObject.CreateInstance<T>(); _assets.Add(data); return data; }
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
        {
            Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); Object.DestroyImmediate(_profile);
            foreach (var asset in _assets) Object.DestroyImmediate(asset); _assets.Clear();
        }
        private GameObject Child(string name)
        { var child = new GameObject(name); child.transform.SetParent(_root.transform, false); return child; }
        private MissionDirector CreateMission()
        {
            var first = Child("Estabilizador 1").AddComponent<Stabilizer>();
            var second = Child("Estabilizador 2").AddComponent<Stabilizer>();
            Set(first, "_objectiveId", new ObjectiveId(1)); Set(second, "_objectiveId", new ObjectiveId(2));
            Set(first, "_renderer", first.gameObject.AddComponent<MeshRenderer>());
            Set(second, "_renderer", second.gameObject.AddComponent<MeshRenderer>());
            var exit = Child("Salida").AddComponent<ExitGate>();
            Set(exit, "_barrier", exit.gameObject.AddComponent<BoxCollider>());
            Set(exit, "_renderer", exit.gameObject.AddComponent<MeshRenderer>());
            var mission = Child("Misión N2 sin milestoneSources").AddComponent<MissionDirector>();
            Set(mission, "_data", Data<MissionData>()); Set(mission, "_stabilizers", new[] { first, second });
            Set(mission, "_exit", exit); MissionTestObjects.ConfigureCompletion(mission, _root.transform);
            mission.Initialize(); return mission;
        }
        private sealed class Enemy : ICampaignEnemyRestore
        {
            public EntityId PersistentEnemyId => new EntityId(90);
            public bool IsPersistentlyNeutralized => false;
            public bool CanRestoreEnemy => true;
            public void RestoreNeutralizedSilently() { }
        }
        private CampaignFeatureProfile ConfigureSaveScene(CampaignSaveSceneConfig config, MagnetismSaveBinding binding,
            Transform anchor, out CampaignSaveData saveData, out SafeRestoreProfileData.Mechanism mechanism)
        {
            mechanism = new SafeRestoreProfileData.Mechanism { Id = 80, State = 1, Item = 82, Pose = 83, Polarity = -1,
                AlternativeItems = new ulong[] { 84 }, Position = anchor.position, Euler = anchor.eulerAngles };
            var campaign = Data<CampaignData>();
            Set(campaign, "_levels", new List<CampaignLevelConfig> {
                new CampaignLevelConfig(LevelId.N1, "N1", "Assets/N1.unity"),
                new CampaignLevelConfig(LevelId.N2, "N2", "Assets/N2.unity"),
                new CampaignLevelConfig(LevelId.N3, "N3", "Assets/N3.unity", true) });
            var bosses = Data<BossUnlockData>();
            Set(bosses, "_bosses", new[] {
                new BossUnlockData.Row { Level = LevelId.N1, Actor = 91, Bit = 1, Grants = AbilityPermissionMask.Push | AbilityPermissionMask.Gravity },
                new BossUnlockData.Row { Level = LevelId.N2, Actor = 92, Bit = 2, Grants = AbilityPermissionMask.Magnetism },
                new BossUnlockData.Row { Level = LevelId.N3, Actor = 93, Bit = 4, Grants = AbilityPermissionMask.Wind } });
            var stations = new List<SaveStationData>(); var mounted = new List<SaveStation>();
            var poses = new List<CampaignSaveSceneConfig.PlayerPose>();
            foreach (LevelId level in new[] { LevelId.N1, LevelId.N2, LevelId.N3 }) for (int s = 0; s < 2; ++s)
            {
                bool current = level == LevelId.N2 && s == 0;
                var profile = current ? _profile : Data<SafeRestoreProfileData>();
                ulong id = (ulong)((int)level * 10 + s);
                Set(profile, "_id", "safe-" + id); Set(profile, "_level", level); Set(profile, "_isLevelStart", s == 0);
                Set(profile, "_objectives", new[] { new SafeRestoreProfileData.Objective { Id = 1 }, new SafeRestoreProfileData.Objective { Id = 2 } });
                Set(profile, "_mechanisms", level == LevelId.N2 ? new[] { mechanism } : Array.Empty<SafeRestoreProfileData.Mechanism>());
                var positions = new[] { _origin + new Vector3(0, 0, 20 + id), _origin + new Vector3(2, 0, 20 + id),
                    _origin + new Vector3(4, 0, 20 + id) };
                var ids = new[] { id * 10 + 1, id * 10 + 2, id * 10 + 3 };
                Set(profile, "_playerPoseIds", ids); Set(profile, "_playerPositions", positions);
                if (level == LevelId.N2) for (int i = 0; i < 3; ++i)
                {
                    var pose = Child("Pose " + ids[i]).transform; pose.position = positions[i];
                    poses.Add(new CampaignSaveSceneConfig.PlayerPose { Id = ids[i], Pose = pose });
                }
                var station = current ? _data : Data<SaveStationData>();
                Set(station, "_stationId", id); Set(station, "_stationName", level + "_S" + s); Set(station, "_restoreProfile", profile);
                stations.Add(station);
                if (level == LevelId.N2)
                {
                    var component = current ? _station : Child("N2_S1").AddComponent<SaveStation>();
                    if (!current) component.gameObject.AddComponent<BoxCollider>();
                    Set(component, "_data", station); mounted.Add(component);
                }
            }
            saveData = Data<CampaignSaveData>(); Set(saveData, "_campaign", campaign); Set(saveData, "_bosses", bosses);
            Set(saveData, "_stations", stations.ToArray());
            var parts = new List<CampaignSaveData.Part>();
            foreach (var part in CampaignSaveTestData.Content().Parts)
                parts.Add(new CampaignSaveData.Part { Id = part.Id, Weapon = part.Weapon, Locations = part.Locations });
            Set(saveData, "_parts", parts.ToArray());
            Set(config, "_data", saveData); Set(config, "_level", LevelId.N2); Set(config, "_mission", CreateMission());
            Set(config, "_stations", mounted.ToArray()); Set(config, "_playerPoses", poses.ToArray());
            Set(config, "_enemyIds", new ulong[] { 90 }); Set(config, "_mechanisms", new MonoBehaviour[] { binding });
            return new CampaignFeatureProfile("D058.1", CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment | CampaignSystems.ManualSaves,
                new[] { new CampaignCatalogStamp("parts", 1), new CampaignCatalogStamp("recipes", 1), new CampaignCatalogStamp("shared-rules", 1) });
        }
        [Test] public void IndependentReceiverConfigurationRequiresItsActiveBindingAndSignedPose()
        {
            var anchor = Child("Ancla").transform; var binding = anchor.gameObject.AddComponent<MagnetismSaveBinding>();
            Set(binding, "_mechanismId", 80UL); Set(binding, "_poseId", 83UL); Set(binding, "_capturedPose", anchor);
            var config = _root.AddComponent<CampaignSaveSceneConfig>();
            var feature = ConfigureSaveScene(config, binding, anchor, out _, out _);
            Assert.DoesNotThrow(() => config.Validate(feature));
            Set(config, "_mechanisms", Array.Empty<MonoBehaviour>());
            Assert.Throws<ArgumentException>(() => config.Validate(feature));
            Set(config, "_mechanisms", new MonoBehaviour[] { binding });
            anchor.position += Vector3.right;
            Assert.Throws<ArgumentException>(() => config.Validate(feature));
            anchor.position -= Vector3.right; binding.enabled = false;
            Assert.Throws<ArgumentException>(() => config.Validate(feature));
        }
        [Test] public void SignatureIncludesIndependentIdentityAlternativesAndGeometryAndRemovingListRestoresSignature()
        {
            var anchor = Child("Ancla").transform; var binding = anchor.gameObject.AddComponent<MagnetismSaveBinding>();
            var config = _root.AddComponent<CampaignSaveSceneConfig>();
            ConfigureSaveScene(config, binding, anchor, out var data, out var m);
            foreach (var station in data.Stations) Set(station.RestoreProfile, "_mechanisms", Array.Empty<SafeRestoreProfileData.Mechanism>());
            ulong legacy = data.CombineSignature(123);
            foreach (var station in data.Stations)
                if (station.Capture().Level == LevelId.N2) Set(station.RestoreProfile, "_mechanisms", new[] { m });
            ulong original = data.CombineSignature(123);
            foreach (Action change in new Action[] { () => m.Id++, () => m.State++, () => m.Item++, () => m.Polarity = 1,
                () => m.Pose++, () => m.AlternativeItems[0]++, () => m.Position += Vector3.right, () => m.Euler += Vector3.up })
            {
                ulong before = data.CombineSignature(123); change();
                Assert.That(data.CombineSignature(123), Is.Not.EqualTo(before));
            }
            Assert.That(data.CombineSignature(124), Is.Not.EqualTo(original));
            foreach (var station in data.Stations) Set(station.RestoreProfile, "_mechanisms", Array.Empty<SafeRestoreProfileData.Mechanism>());
            foreach (var station in data.Stations)
                Assert.That(station.Capture().Mechanisms, Is.Empty);
            Assert.That(data.CombineSignature(123), Is.EqualTo(legacy));
            Assert.That(legacy, Is.Not.EqualTo(original));
        }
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
        [TestCase(82UL, false), TestCase(84UL, false), TestCase(0UL, false),
            TestCase(82UL, true), TestCase(84UL, true), TestCase(0UL, true)]
        public void RestoreCapturedReceiverRebuildsPiecePolarityPoseAndGateWithoutAccessEvent(ulong capturedItem, bool resolveLiveBody)
        {
            var magneticData = Data<MagnetismData>();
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
            // Fusion recibe plantillas y resuelve cuerpos vivos; Offline utiliza las mismas instancias.
            var firstTemplate = resolveLiveBody ? Child("Plantilla 1").AddComponent<MagnetismBody>() : body;
            var secondTemplate = resolveLiveBody ? Child("Plantilla 2").AddComponent<MagnetismBody>() : secondBody;
            var binding = anchorObject.AddComponent<MagnetismSaveBinding>();
            Set(binding, "_mechanismId", 80UL); Set(binding, "_poseId", 83UL);
            Set(binding, "_items", new[] { new MagnetismSaveBinding.Item { Id = 82, Template = firstTemplate },
                new MagnetismSaveBinding.Item { Id = 84, Template = secondTemplate } });
            Set(binding, "_capturedPose", anchorObject.transform);
            var saves = Child("Guardado N2").AddComponent<CampaignSaveSceneConfig>();
            var feature = ConfigureSaveScene(saves, binding, anchorObject.transform, out var saveData, out _);
            Assert.DoesNotThrow(() => saves.Validate(feature));
            var rules = new CampaignSaveRules(saveData.CreateContent(feature));
            var session = new CampaignSaveSession(rules, CampaignSaveTestData.RunGuid, 1, 1);
            CampaignSaveDocument Capture(CampaignMechanismState[] states) => CampaignSaveProjection.Capture(session,
                rules.Content.FindStation(21), new AbilityPermissionSnapshot(AbilityPermissionMask.None, 1), 0,
                CampaignSaveTestData.Inventory(), new[] { new CampaignRoleEnergy(CampaignPlayerRole.Host, 65),
                    new CampaignRoleEnergy(CampaignPlayerRole.Companion, 42) }, saves.CaptureObjectives(), states,
                Array.Empty<ulong>(), Array.Empty<EnergyObjectDefinition>(), new EnergyWorldSnapshot(1, 0, 0), Array.Empty<EntityId>(), null, false);
            using (var simulation = new MagnetismSimulation(config))
            {
                simulation.Register(1, body); simulation.Register(2, secondBody);
                binding.Bind(simulation, template => template == firstTemplate ? body : secondBody); UnityEngine.Physics.SyncTransforms();
                Assert.That(saves.CaptureMechanisms(), Is.Empty); Assert.That(saves.CaptureObjectives(), Is.Empty);
                var states = capturedItem == 0 ? Array.Empty<CampaignMechanismState>() : new[] { new CampaignMechanismState(80, 1, capturedItem, -1, 83) };
                var document = Capture(states);
                Assert.That(rules.Validate(document, out var diagnostic), Is.True, diagnostic);
                Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(document), out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
                var station = decoded.Station;
                var enemies = new ICampaignEnemyRestore[] { new Enemy() }; int access = 0;
                simulation.Rules.AccessValidated += _ => ++access;
                Assert.That(saves.PrepareWorld(station, enemies, out var why), Is.True, why); saves.ApplyWorld(station, enemies);
                Assert.That(saves.CaptureObjectives(), Is.Empty); Assert.That(access, Is.Zero);
                Assert.That(rules.Validate(Capture(saves.CaptureMechanisms()), out why), Is.True, why);
                if (capturedItem == 0)
                {
                    Assert.That(gate.IsOpen, Is.False); Assert.That(body.IsLatched || secondBody.IsLatched, Is.False);
                    Assert.That(saves.CaptureMechanisms(), Is.Empty); return;
                }
                var restoredBody = capturedItem == 82 ? body : secondBody;
                Assert.That(restoredBody.IsLatched, Is.True); Assert.That(restoredBody.Polarity, Is.EqualTo(MagneticPolarity.Negative));
                Assert.That(restoredBody.Body.position, Is.EqualTo(anchorObject.transform.position)); Assert.That(gate.IsOpen, Is.True);
                Assert.That((capturedItem == 82 ? secondBody : body).IsLatched, Is.False);
                Assert.That(saves.CaptureMechanisms().Length, Is.EqualTo(1));
                Assert.That(saves.CaptureMechanisms()[0].Matches(states[0]), Is.True);
                Assert.That(access, Is.Zero);
            }
        }
    }
}
