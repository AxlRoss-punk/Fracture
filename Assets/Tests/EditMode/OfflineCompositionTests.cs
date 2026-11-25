using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class OfflineCompositionTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _assets = new List<Object>();
        private GameObject _root;
        private Behaviour _driver, _targets, _hudComposition;
        private PlayerInputReader _input;
        private LocalTargetSelector _selector;
        private HudPresenter _hud;
        private ManipulationRegistry _registry;
        private InteractionData _interactionData;
        private RaycastInteractionWorld _interactionWorld;
        private MissionDirector _mission;
        private MissionBriefingView _briefing;
        private ControlsHintView _controls;
        private ObjectiveMarkerView _marker;
        private TMPro.TextMeshProUGUI _briefingText, _controlsText;
        private TMPro.TextMeshPro _markerText;
        private Renderer _beacon;

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, PrivateInstance).SetValue(target, value);
        private static T Field<T>(object target, string field)
            => (T)target.GetType().GetField(field, PrivateInstance).GetValue(target);
        private static T Property<T>(object target, string property)
            => (T)target.GetType().GetProperty(property).GetValue(target);
        // Igual que TargetSelectionTests: invocación directa sin SendMessage ni abrir una escena.
        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, PrivateInstance).Invoke(target, null);

        private T Data<T>() where T : ScriptableObject
        {
            T data = ScriptableObject.CreateInstance<T>();
            _assets.Add(data);
            return data;
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            return go;
        }

        // Carga por nombre para probar composición sin cambiar las referencias del asmdef.
        private Behaviour Composition(string name)
            => (Behaviour)_root.AddComponent(Type.GetType("Fracture.Offline." + name + ", Fracture.Offline", true));

        [SetUp]
        public void SetUp()
        {
            CampaignLaunch.Clear();
            _root = new GameObject("Composición offline de prueba");
            GameObject player = Child("Jugador");
            var motor = player.AddComponent<FpsMotor>();
            _input = player.AddComponent<PlayerInputReader>();
            Transform pivot = Child("Pivote").transform;
            pivot.SetParent(player.transform);
            var world = _root.AddComponent<RaycastManipulationWorld>();
            _selector = _root.AddComponent<LocalTargetSelector>();
            AbilityData push = Data<AbilityData>(), gravity = Data<AbilityData>();
            Set(gravity, "_capability", ManipulationCapabilities.Gravity);
            _targets = Composition("OfflineTargetComposition");
            Set(_targets, "_world", world);
            Set(_targets, "_selector", _selector);
            Set(_targets, "_cameraPivot", pivot);
            Set(_targets, "_ability", push);
            Set(_targets, "_gravityAbility", gravity);
            Set(_targets, "_input", _input);
            Call(_targets, "OnEnable");
            _registry = Field<ManipulationRegistry>(_targets, "_registry");
            _driver = Composition("OfflineSimulationDriver");
            Set(_driver, "_motorComponent", motor);
            Set(_driver, "_input", _input);
            Set(_driver, "_targets", _targets);
            _hud = _root.AddComponent<HudPresenter>();
            _hudComposition = Composition("OfflineHudComposition");
            Set(_hudComposition, "_driver", _driver);
            Set(_hudComposition, "_targets", _targets);
            Set(_hudComposition, "_selector", _selector);
            Set(_hudComposition, "_hud", _hud);
        }

        [TearDown]
        public void TearDown()
        {
            CampaignLaunch.Clear();
            if (_hudComposition) Call(_hudComposition, "OnDisable");
            if (_driver) Call(_driver, "OnDisable");
            if (_targets) Call(_targets, "OnDisable");
            _registry?.Dispose();
            if (_mission) Call(_mission, "OnDestroy");
            Object.DestroyImmediate(_root);
            foreach (Object asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        private void ConfigureMission(int assigned = 7)
        {
            _interactionData = Data<InteractionData>();
            _interactionWorld = Child("Sistemas de interacción").AddComponent<RaycastInteractionWorld>();
            _mission = Child("Misión").AddComponent<MissionDirector>();
            var stabilizers = new Stabilizer[2];
            for (int i = 0; i < stabilizers.Length; ++i)
            {
                GameObject go = Child("Estabilizador " + i);
                stabilizers[i] = go.AddComponent<Stabilizer>();
                Set(stabilizers[i], "_objectiveId", new ObjectiveId((ulong)i + 1));
                Set(stabilizers[i], "_renderer", go.AddComponent<MeshRenderer>());
            }
            GameObject exit = Child("Salida");
            var gate = exit.AddComponent<ExitGate>();
            Set(gate, "_barrier", exit.AddComponent<BoxCollider>());
            Set(gate, "_renderer", exit.AddComponent<MeshRenderer>());
            Set(_mission, "_data", Data<MissionData>());
            Set(_mission, "_stabilizers", stabilizers);
            Set(_mission, "_exit", gate);
            MissionTestObjects.ConfigureCompletion(_mission, _root.transform);
            var poseWorld = Child("Poses libres").AddComponent<CapsulePoseWorld>();
            Set(poseWorld, "_player", _input.GetComponent<CharacterController>());
            Set(_driver, "_poseWorld", poseWorld);
            Set(_driver, "_lifeData", Data<PlayerLifeData>());
            var playable = Child("Volumen jugable").AddComponent<BoxCollider>();
            playable.isTrigger = true;
            playable.size = new Vector3(100, 100, 100);
            Set(_driver, "_playableVolume", playable);
            var inputAsset = Data<InputActionAsset>();
            var inputMap = new InputActionMap("Player");
            inputAsset.AddActionMap(inputMap);
            var retry = InputActionReference.Create(inputMap.AddAction("Retry", InputActionType.Button, expectedControlLayout: "Button"));
            _assets.Add(retry);
            Set(_input, "_retry", retry);
            if ((assigned & 1) != 0) Set(_driver, "_interactionData", _interactionData);
            if ((assigned & 2) != 0) Set(_driver, "_interactionWorld", _interactionWorld);
            if ((assigned & 4) != 0) Set(_driver, "_mission", _mission);
        }

        private void ConfigureGuidance()
        {
            _briefing = Child("Vista del aviso").AddComponent<MissionBriefingView>();
            _controls = Child("Vista de controles").AddComponent<ControlsHintView>();
            var briefingObject = new GameObject("Aviso", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            briefingObject.transform.SetParent(_briefing.transform);
            _briefingText = briefingObject.GetComponent<TMPro.TextMeshProUGUI>();
            var controlsObject = new GameObject("Controles", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            controlsObject.transform.SetParent(_controls.transform);
            _controlsText = controlsObject.GetComponent<TMPro.TextMeshProUGUI>();
            Set(_briefing, "_text", _briefingText);
            Set(_controls, "_text", _controlsText);
            GameObject marker = Child("Baliza");
            _marker = marker.AddComponent<ObjectiveMarkerView>();
            _beacon = marker.AddComponent<MeshRenderer>();
            var label = new GameObject("Rótulo", typeof(TMPro.TextMeshPro));
            label.transform.SetParent(marker.transform);
            _markerText = label.GetComponent<TMPro.TextMeshPro>();
            Set(_marker, "_beacon", _beacon);
            Set(_marker, "_label", _markerText);
            Set(_marker, "_objectiveId", new ObjectiveId(1));
            Set(_marker, "_objectiveName", "Estabilizador Oeste");
            Set(_hudComposition, "_briefing", _briefing);
            Set(_hudComposition, "_controls", _controls);
            Set(_hudComposition, "_markers", new[] { _marker, null });
        }

        [TestCase(false), TestCase(true)]
        public void EmptyMissionBlockKeepsAbilitiesAndHudBoundWithoutMissionOrInteraction(bool guidance)
        {
            if (guidance) ConfigureGuidance();
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");
            Assert.That(_driver.enabled, Is.True);
            Assert.That(Property<AbilityService>(_driver, "Abilities"), Is.Not.Null);
            Assert.That(Property<InteractionService>(_driver, "Interactions"), Is.Null);
            Assert.That(Property<MissionDirector>(_driver, "Mission"), Is.Null);
            Assert.That(Property<PlayerLife>(_driver, "Life"), Is.Null);
            Assert.That(_hudComposition.enabled, Is.True);
            Assert.That(Field<AbilityService>(_hudComposition, "_abilities"),
                Is.SameAs(Property<AbilityService>(_driver, "Abilities")));
            Assert.That(Field<Func<double>>(_hud, "_simulationTime"), Is.Not.Null);
            Assert.That(Field<InteractionService>(_hudComposition, "_interactions"), Is.Null);
            Assert.That(Field<MissionDirector>(_hudComposition, "_mission"), Is.Null);
            if (guidance) AssertGuidanceHidden();
        }

        private void AssertGuidanceHidden()
        {
            Assert.That(_briefingText.text, Is.Empty);
            Assert.That(_controlsText.text, Is.Empty);
            Assert.That(_markerText.text, Is.Empty);
            Assert.That(_beacon.enabled, Is.False);
        }

        [Test]
        public void GuidanceReceivesInitialSnapshotClockAndMissionEventsAndUnsubscribesOnDisable()
        {
            ConfigureMission();
            ConfigureGuidance();
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");
            Assert.That(_briefingText.text, Is.EqualTo(MissionBriefingPresentation.DefaultText));
            Assert.That(_controlsText.text, Is.EqualTo(MissionGuidancePresentation.DefaultControls));
            Assert.That(_markerText.text, Is.EqualTo("Estabilizador Oeste — pendiente"));
            Set(_driver, "_simulationTime", 10d);
            Call(_briefing, "Update");
            Assert.That(_briefingText.text, Is.Empty);
            MissionObjectives objectives = Field<MissionObjectives>(_mission, "_objectives");
            var player = new PlayerId(1);
            objectives.TryInteract(new ObjectiveId(1), new ValidatedInteraction(player, 1, new SimulationStep(1, 1f, 10d), true));
            Assert.That(_markerText.text, Is.EqualTo("Estabilizador Oeste — activado"));
            Assert.That(_briefingText.text, Is.Empty, "El cambio de objetivo no reinicia el aviso.");

            Call(_hudComposition, "OnDisable");
            AssertGuidanceHidden();
            objectives.TryInteract(new ObjectiveId(2), new ValidatedInteraction(player, 2, new SimulationStep(2, 1f, 11d), true));
            AssertGuidanceHidden();
            Call(_hudComposition, "OnEnable");
            Assert.That(_markerText.text, Is.EqualTo("Estabilizador Oeste — activado"));
            _mission.EvaluatePlayer(player, PlayerLifeState.Active,
                Field<BoxCollider>(_mission, "_exitVolume").bounds.center, new SimulationStep(3, 1f, 12d));
            Assert.That(_mission.Snapshot.IsCompleted, Is.True);
            AssertGuidanceHidden();
        }

        [TestCase(false), TestCase(true)]
        public void GuidanceSkipsDisabledOrInactiveViews(bool inactive)
        {
            ConfigureMission();
            ConfigureGuidance();
            if (inactive)
            {
                _briefing.gameObject.SetActive(false);
                _controls.gameObject.SetActive(false);
                _marker.gameObject.SetActive(false);
            }
            else
            {
                _briefing.enabled = false;
                _controls.enabled = false;
                _marker.enabled = false;
            }
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");
            Assert.That(_hudComposition.enabled, Is.True);
            AssertGuidanceHidden();
        }

        [Test]
        public void LifeFieldsWithoutMissionAreRejectedInsteadOfPartiallyEnablingRulesInSandbox()
        {
            Set(_driver, "_lifeData", Data<PlayerLifeData>());
            LogAssert.Expect(LogType.Error, new Regex("^OfflineSimulationDriver requiere"));
            Call(_driver, "Awake");
            Assert.That(_driver.enabled, Is.False);
            Assert.That(Property<PlayerLife>(_driver, "Life"), Is.Null);
        }

        [Test]
        public void CompleteValidBlockInitializesMissionAndBindsHud()
        {
            ConfigureMission();
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");
            Assert.That(_driver.enabled, Is.True);
            Assert.That(_mission.IsInitialized, Is.True);
            Assert.That(Property<InteractionService>(_driver, "Interactions"), Is.Not.Null);
            Assert.That(_hudComposition.enabled, Is.True);
            Assert.That(Field<InteractionService>(_hudComposition, "_interactions"),
                Is.SameAs(Property<InteractionService>(_driver, "Interactions")));
            Assert.That(Field<MissionDirector>(_hudComposition, "_mission"), Is.SameAs(_mission));
        }

        [TestCase(false), TestCase(true)]
        public void ExternalDependenciesDoNotNeedAwakeBeforeDriverAndHud(bool missionInitializedFirst)
        {
            ConfigureMission();
            Assert.That(_interactionWorld.gameObject, Is.Not.SameAs(_driver.gameObject));
            Assert.That(_mission.gameObject, Is.Not.SameAs(_driver.gameObject));
            Assert.That(_interactionWorld.didAwake, Is.False);
            Assert.That(_mission.didAwake, Is.False);
            Assert.That(_interactionWorld.enabled && _interactionWorld.gameObject.activeInHierarchy, Is.True);
            Assert.That(_mission.enabled && _mission.gameObject.activeInHierarchy, Is.True);
            if (missionInitializedFirst) _mission.Initialize();

            // EditMode no ejecuta estos Awake: solo invocamos el del conductor.
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");

            Assert.That(_driver.enabled, Is.True);
            Assert.That(_mission.IsInitialized, Is.True);
            Assert.That(Property<InteractionService>(_driver, "Interactions"), Is.Not.Null);
            Assert.That(_hudComposition.enabled, Is.True);
            Assert.That(Field<MissionDirector>(_hudComposition, "_mission"), Is.SameAs(_mission));
            Assert.That(_interactionWorld.didAwake, Is.False);
            Assert.That(_mission.didAwake, Is.False);
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5), TestCase(6)]
        public void PartialMissionBlockIsConfigurationError(int assigned)
        {
            ConfigureMission(assigned);
            AssertDriverConfigurationError();
        }

        [TestCase("data"), TestCase("world"), TestCase("worldDisabled")]
        [TestCase("mission"), TestCase("missionDisabled")]
        [TestCase("worldInactive"), TestCase("missionInactive")]
        [TestCase("worldParentInactive"), TestCase("missionParentInactive")]
        [TestCase("life"), TestCase("poseDisabled"), TestCase("poseInactive"), TestCase("poseWrongPlayer")]
        [TestCase("playableDisabled"), TestCase("retryMissing")]
        public void CompleteInvalidMissionBlockIsConfigurationError(string invalid)
        {
            ConfigureMission();
            switch (invalid)
            {
                case "data": Set(_interactionData, "_range", 0f); break;
                case "world": Set(_interactionWorld, "_occlusionMask", (LayerMask)0); break;
                case "worldDisabled": _interactionWorld.enabled = false; break;
                case "worldInactive": _interactionWorld.gameObject.SetActive(false); break;
                case "worldParentInactive": PutUnderInactiveParent(_interactionWorld); break;
                case "mission": Set(_mission, "_stabilizers", new Stabilizer[0]); break;
                case "missionDisabled": _mission.enabled = false; break;
                case "missionInactive": _mission.gameObject.SetActive(false); break;
                case "missionParentInactive": PutUnderInactiveParent(_mission); break;
                case "life": Set(Field<PlayerLifeData>(_driver, "_lifeData"), "_restartHold", 1f); break;
                case "poseDisabled": Field<CapsulePoseWorld>(_driver, "_poseWorld").enabled = false; break;
                case "poseInactive": Field<CapsulePoseWorld>(_driver, "_poseWorld").gameObject.SetActive(false); break;
                case "poseWrongPlayer": Set(Field<CapsulePoseWorld>(_driver, "_poseWorld"), "_playerId", 2UL); break;
                case "playableDisabled": Field<BoxCollider>(_driver, "_playableVolume").enabled = false; break;
                case "retryMissing": Set(_input, "_retry", null); break;
            }
            AssertDriverConfigurationError();
        }

        private void PutUnderInactiveParent(Behaviour component)
        {
            GameObject parent = Child("Grupo inactivo");
            parent.SetActive(false);
            component.transform.SetParent(parent.transform);
            Assert.That(component.enabled, Is.True);
            Assert.That(component.gameObject.activeSelf, Is.True);
            Assert.That(component.gameObject.activeInHierarchy, Is.False);
        }

        private void AssertDriverConfigurationError()
        {
            LogAssert.Expect(LogType.Error, new Regex("^OfflineSimulationDriver requiere"));
            Call(_driver, "Awake");
            Assert.That(_driver.enabled, Is.False);
            Assert.That(Property<AbilityService>(_driver, "Abilities"), Is.Null);
            Assert.That(Property<InteractionService>(_driver, "Interactions"), Is.Null);
            Assert.That(_mission.IsInitialized, Is.False);
        }

        private void OpenExit()
        {
            foreach (Stabilizer stabilizer in Field<Stabilizer[]>(_mission, "_stabilizers"))
                stabilizer.TryInteract(new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 2f, 0), true));
            Assert.That(_mission.Snapshot.ExitOpen, Is.True);
            Field<BoxCollider>(_mission, "_exitVolume").transform.position = Vector3.zero;
        }

        private SentinelController ConfigureSentinel(bool proximity, Transform companion = null)
        {
            var data = Data<SentinelData>();
            // Ningún objeto de la prueba usa esta capa; aquí se verifica detección sin oclusión.
            Set(data, "_occluderMask", (LayerMask)(1 << 31));
            var sentinel = Child("Centinela").AddComponent<SentinelController>();
            sentinel.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            sentinel.transform.position = proximity ? Vector3.forward * 2f : Vector3.back * 8f;
            Set(sentinel, "_data", data);
            Set(sentinel, "_entityId", 1UL);
            Set(sentinel, "_patrolPoints", new[] { _root.transform });
            Set(sentinel, "_targets", companion
                ? new[] { _input.transform, companion } : new[] { _input.transform });
            Call(sentinel, "Awake");
            Set(_driver, "_sentinels", new[] { sentinel });
            return sentinel;
        }

        private void AdvanceDriver(double time, int steps = 1)
        {
            Set(_driver, "_simulationTime", time);
            UnityEngine.Physics.SyncTransforms();
            for (int i = 0; i < steps; ++i) Call(_driver, "FixedUpdate");
        }

        [TestCase(0), TestCase(1), TestCase(2), TestCase(3)]
        public void OfflineTargetCompositionRegistersEverySentinelBody(int count)
        {
            Call(_targets, "OnDisable");
            var bodies = new ManipulableBody[count];
            for (int i = 0; i < count; ++i)
            {
                SentinelController sentinel = ConfigureSentinel(true);
                Set(sentinel, "_entityId", (ulong)(1000 + i));
                if (i == 2)
                    Assert.That(sentinel.ConfigureWorld(sentinel.CapturePatrolPoints(), sentinel.CaptureNeutralizationZones(),
                        new Pose(sentinel.transform.position, sentinel.transform.rotation),
                        UnityEditor.AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Guardian.asset")), Is.True);
                bodies[i] = sentinel.gameObject.AddComponent<ManipulableBody>();
            }
            Set(_targets, "_initialBodies", bodies);
            Call(_targets, "OnEnable");
            _registry = Field<ManipulationRegistry>(_targets, "_registry");
            var ids = new HashSet<Fracture.Contracts.EntityId>();
            foreach (ManipulableBody body in bodies)
            {
                Assert.That(body.Id.IsValid, Is.True);
                Assert.That(ids.Add(body.Id), Is.True);
                Assert.That(_registry.Register(body), Is.EqualTo(body.Id));
            }
        }

        [Test]
        public void TwoSentinelsHaveIndependentBrainsAndBothReceiveRespawnGrace()
        {
            ConfigureMission();
            SentinelController first = ConfigureSentinel(true), second = ConfigureSentinel(false);
            Set(second, "_entityId", 2UL);
            Set(_driver, "_sentinels", new[] { first, second });
            Call(_driver, "Awake");
            Assert.That(Field<object>(first, "_brain"), Is.Not.SameAs(Field<object>(second, "_brain")));
            AdvanceDriver(0);
            Assert.That(first.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(second.State, Is.EqualTo(SentinelState.Patrol), "La demora de visión del segundo no usa el estado del primero.");
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.RequestCheckpoint(new SimulationStep(1, 0.02f, 0.02));
            first.ForgetTarget(_input.transform, new SimulationStep(2, 0.02f, 10));
            second.ForgetTarget(_input.transform, new SimulationStep(2, 0.02f, 10));
            life.TryRespawn(new CheckpointId(1), life.Generation, new SimulationStep(2, 0.02f, 10));
            AdvanceDriver(10, 20);
            foreach (var sentinel in new[] { first, second })
            {
                Assert.That(Field<HashSet<Transform>>(sentinel, "_unavailableTargets"), Does.Contain(_input.transform));
                Assert.That(sentinel.State, Is.EqualTo(SentinelState.Patrol));
                Assert.That(sentinel.TargetIndex, Is.EqualTo(-1));
            }
            AdvanceDriver(13.02, 20);
            foreach (var sentinel in new[] { first, second })
            {
                Assert.That(Field<HashSet<Transform>>(sentinel, "_unavailableTargets").Contains(_input.transform), Is.False);
                Assert.That(sentinel.State, Is.EqualTo(SentinelState.Chase));
            }
        }

        [TestCase(false), TestCase(true)]
        public void NeutralizingOneOfflineSentinelPreservesTheOtherAcrossPlayerRespawn(bool guardian)
        {
            ConfigureMission();
            // La barrera provisional del fixture está en el origen: usar una pose realmente libre.
            Field<Checkpoint[]>(_mission, "_checkpoints")[0].transform.position = Vector3.right * 20;
            SentinelController first = ConfigureSentinel(true), second = ConfigureSentinel(true);
            if (guardian)
                Assert.That(first.ConfigureWorld(first.CapturePatrolPoints(), first.CaptureNeutralizationZones(),
                    new Pose(first.transform.position, first.transform.rotation),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Guardian.asset"),
                    new Fracture.Contracts.EntityId(1002)), Is.True);
            Set(second, "_entityId", 2UL);
            Set(_driver, "_sentinels", new[] { first, second });
            Call(_driver, "Awake");
            typeof(SentinelController).GetMethod("Neutralize", PrivateInstance).Invoke(first,
                new object[] { NeutralizationCause.Fall, default(Fracture.Contracts.EntityId), 0UL });
            AdvanceDriver(0);
            Assert.That(first.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(second.State, Is.EqualTo(SentinelState.Chase));
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.RequestCheckpoint(new SimulationStep(1, 0.02f, 0.02));
            // El mismo método que llama el driver al encontrar una pose de checkpoint libre.
            _driver.GetType().GetMethod("TryRespawn", PrivateInstance).Invoke(_driver,
                new object[] { new SimulationStep(2, 0.02f, 10) });
            Assert.That(life.State, Is.EqualTo(PlayerLifeState.Active));
            Assert.That(first.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(second.State, Is.EqualTo(SentinelState.Patrol));
        }

        [TestCase(false), TestCase(true)]
        public void NoSentinelQAFlagDisablesBothOfflineObjects(bool disable)
        {
            SentinelController first = ConfigureSentinel(true), second = ConfigureSentinel(true);
            Set(_driver, "_sentinels", new[] { first, second });
            _driver.GetType().GetMethod("DisableSentinelsForQA", PrivateInstance).Invoke(_driver, new object[] { disable });
            Assert.That(first.gameObject.activeSelf, Is.EqualTo(!disable));
            Assert.That(second.gameObject.activeSelf, Is.EqualTo(!disable));
        }

        [TestCase(false), TestCase(true)]
        public void RespawnGraceExcludesVisionAndProximityUntilExpiry(bool proximity)
        {
            ConfigureMission();
            SentinelController sentinel = ConfigureSentinel(proximity);
            Call(_driver, "Awake");
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.RequestCheckpoint(new SimulationStep(0, 0.02f, 0));
            Set(_driver, "_simulationTime", 10d);
            life.PlayerRespawned += _ => Assert.That(
                Field<HashSet<Transform>>(sentinel, "_unavailableTargets"), Does.Contain(_input.transform));
            Assert.That(life.TryRespawn(new CheckpointId(1), life.Generation,
                new SimulationStep(1, 0.02f, 10)), Is.True);
            Assert.That(Property<AbilityService>(_driver, "Abilities").IsActive, Is.True);
            Assert.That(Property<InteractionService>(_driver, "Interactions").IsActive, Is.True);
            AdvanceDriver(10, 20);
            AdvanceDriver(12.98);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(sentinel.TargetIndex, Is.EqualTo(-1));
            AdvanceDriver(13);
            Assert.That(Field<HashSet<Transform>>(sentinel, "_unavailableTargets").Contains(_input.transform), Is.False);
            Assert.That(sentinel.State, Is.EqualTo(proximity ? SentinelState.Chase : SentinelState.Patrol),
                "La visión conserva su demora normal al vencer la gracia.");
            AdvanceDriver(13.02, 20);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(sentinel.TargetIndex, Is.Zero);
        }

        [TestCase(false), TestCase(true)]
        public void PlayerWithoutGraceIsStillDetected(bool proximity)
        {
            ConfigureMission();
            SentinelController sentinel = ConfigureSentinel(proximity);
            Call(_driver, "Awake");
            Assert.That(Property<PlayerLife>(_driver, "Life").HasGrace(0), Is.False);
            AdvanceDriver(0, 20);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(sentinel.TargetIndex, Is.Zero);
        }

        [Test]
        public void RespawnGraceLeavesCompanionAvailableForDetection()
        {
            ConfigureMission();
            Transform companion = Child("Compañero").transform;
            companion.position = Vector3.right * 2f;
            SentinelController sentinel = ConfigureSentinel(false, companion);
            Call(_driver, "Awake");
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.RequestCheckpoint(new SimulationStep(0, 0.02f, 0));
            life.TryRespawn(new CheckpointId(1), life.Generation, new SimulationStep(0, 0.02f, 0));
            AdvanceDriver(0, 20);
            Assert.That(life.HasGrace(Property<double>(_driver, "SimulationTime")), Is.True);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(sentinel.TargetIndex, Is.EqualTo(1));
        }

        [Test]
        public void MissionCompletionKeepsPlayerUnavailableAfterGraceExpires()
        {
            ConfigureMission();
            SentinelController sentinel = ConfigureSentinel(false);
            Call(_driver, "Awake");
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.RequestCheckpoint(new SimulationStep(0, 0.02f, 0));
            life.TryRespawn(new CheckpointId(1), life.Generation, new SimulationStep(0, 0.02f, 0));
            OpenExit();
            AdvanceDriver(0);
            Assert.That(_mission.Snapshot.IsCompleted, Is.True);
            AdvanceDriver(3, 20);
            Assert.That(sentinel.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(Field<HashSet<Transform>>(sentinel, "_unavailableTargets"), Does.Contain(_input.transform));
        }

        [Test]
        public void ActualDriverResolvesFallBeforeVictoryEvenWithPlayerInOpenExit()
        {
            ConfigureMission();
            Set(Field<PlayerLifeData>(_driver, "_lifeData"), "_minimumHeight", 10f);
            Call(_driver, "Awake");
            OpenExit();
            int downs = 0;
            Property<PlayerLife>(_driver, "Life").PlayerDowned += _ =>
            {
                ++downs;
                Assert.That(Property<AbilityService>(_driver, "Abilities").IsActive, Is.False);
                Assert.That(Property<InteractionService>(_driver, "Interactions").IsActive, Is.False);
            };
            Call(_driver, "FixedUpdate");
            Assert.That(Property<PlayerLife>(_driver, "Life").State, Is.EqualTo(PlayerLifeState.Downed));
            Assert.That(_mission.Snapshot.IsCompleted, Is.False);
            Assert.That(Property<AbilityService>(_driver, "Abilities").IsActive, Is.False);
            Assert.That(downs, Is.EqualTo(1));
            Call(_driver, "FixedUpdate");
            Assert.That(downs, Is.EqualTo(1));
        }

        [Test]
        public void ActualDriverKeepsWorldAdvancingButDoesNotRespawnAfterTerminalVictory()
        {
            ConfigureMission();
            Call(_driver, "Awake");
            OpenExit();
            PlayerLife life = Property<PlayerLife>(_driver, "Life");
            life.TryDown(PlayerDownedCause.Fall, new SimulationStep(0, 0.02f, 0));
            Set(_driver, "_simulationTime", 2d);
            // En coop un compañero activo puede terminar mientras este jugador espera reaparecer.
            _mission.RegisterPlayer(new PlayerId(2));
            _mission.EvaluatePlayer(new PlayerId(2), PlayerLifeState.Active, Vector3.zero, new SimulationStep(1, 0.02f, 1));
            int respawns = 0;
            life.PlayerRespawned += _ => ++respawns;
            Call(_driver, "FixedUpdate");
            Assert.That(_mission.Snapshot.IsCompleted, Is.True);
            Assert.That(life.State, Is.EqualTo(PlayerLifeState.Downed));
            Assert.That(respawns, Is.Zero);
            Assert.That(Property<AbilityService>(_driver, "Abilities").IsActive, Is.False);
            Assert.That(Field<bool>(_registry, "_hasStep"), Is.True);
        }

        [TestCase(false, false), TestCase(false, true)]
        [TestCase(true, false), TestCase(true, true)]
        public void UnreadyTargetsDoNotAdvanceTickClockOrWorld(bool mission, bool disabled)
        {
            if (mission) ConfigureMission();
            Call(_driver, "Awake");
            // El mundo conserva el registro: así detectamos si el conductor lo simula por error.
            if (disabled) _targets.enabled = false;
            else Set(_targets, "_registry", null);
            Call(_driver, "FixedUpdate");
            Assert.That(Field<ulong>(_driver, "_tick"), Is.Zero);
            Assert.That(Property<double>(_driver, "SimulationTime"), Is.Zero);
            Assert.That(Field<bool>(_registry, "_hasStep"), Is.False);
        }

        [TestCase(false, false), TestCase(false, true)]
        [TestCase(true, false), TestCase(true, true)]
        public void ReadyTargetsAdvanceWorldWithOrWithoutMissionAndActivePlayer(bool mission, bool active)
        {
            if (mission) ConfigureMission();
            Call(_driver, "Awake");
            _input.transform.rotation = Quaternion.Euler(0f, 37f, 0f);
            _driver.GetType().GetMethod("SetPlayerActive").Invoke(_driver, new object[] { active });
            Call(_driver, "FixedUpdate");
            Assert.That(Field<ulong>(_driver, "_tick"), Is.EqualTo(1UL));
            Assert.That(Property<double>(_driver, "SimulationTime"), Is.EqualTo((double)Time.fixedDeltaTime));
            Assert.That(Field<bool>(_registry, "_hasStep"), Is.True);
            Assert.That(_input.transform.eulerAngles.y, Is.EqualTo(active ? 0f : 37f).Within(0.001f));
        }

        [TestCase(true, false), TestCase(false, true), TestCase(true, true)]
        public void HudRejectsPartialOrUninitializedMissionBlock(bool interaction, bool mission)
        {
            ConfigureMission();
            if (interaction)
                Set(_driver, "<Interactions>k__BackingField",
                    new InteractionService(new PlayerId(1), _interactionWorld, _interactionData));
            if (!mission) Set(_driver, "_mission", null);
            Set(_driver, "<Abilities>k__BackingField", new AbilityService(new PlayerId(1),
                Field<RaycastManipulationWorld>(_targets, "_world"),
                Field<AbilityData>(_targets, "_ability"), Field<AbilityData>(_targets, "_gravityAbility")));
            LogAssert.Expect(LogType.Error, new Regex("^OfflineHudComposition requiere"));
            Call(_hudComposition, "OnEnable");
            Assert.That(_hudComposition.enabled, Is.False);
            Assert.That(Field<Func<double>>(_hud, "_simulationTime"), Is.Null);
        }

        // El fixture no abre escenas. Inyecta el enlace ya validado para ejercitar driver/Update reales;
        // la ruta de escena y el orden de activación de N1/N2 siguen siendo prueba de integración de Claude.
        private Behaviour CampaignRuntime(out CampaignFlow flow, out CampaignMemoryStore store,
            out CampaignLoaderDouble loader, RestartDuringCountdown policy = RestartDuringCountdown.RestartsLevel)
        {
            ConfigureMission();
            Call(_driver, "Awake");
            CampaignData data = CampaignTestObjects.Catalog();
            _assets.Add(data);
            Set(data, "_restartDuringCountdown", policy);
            Behaviour adapter = Composition("OfflineCampaignAdapter");
            var context = CampaignTestObjects.Context();
            flow = new CampaignFlow(data, context);
            store = new CampaignMemoryStore(); loader = new CampaignLoaderDouble();
            Set(adapter, "_driver", _driver); Set(adapter, "_input", _input);
            Set(adapter, "_context", context); Set(adapter, "_flow", flow);
            Set(adapter, "_loader", loader); Set(adapter, "_progress", new CampaignProgress(data, store));
            Set(_driver, "<Campaign>k__BackingField", adapter);
            flow.SnapshotChanged += (Action<CampaignSnapshot>)Delegate.CreateDelegate(typeof(Action<CampaignSnapshot>),
                adapter, adapter.GetType().GetMethod("OnSnapshot", PrivateInstance));
            return adapter;
        }

        [Test]
        public void CampaignDriverQueuesProgressButOnlyAdapterUpdateSavesTheReadyArrival()
        {
            Behaviour adapter = CampaignRuntime(out _, out CampaignMemoryStore store, out CampaignLoaderDouble loader);
            AdvanceDriver(0);
            Assert.That(store.Writes + store.Saves + loader.Loads, Is.Zero);
            Call(adapter, "Update");
            Assert.That(store.Value, Is.EqualTo("1|fracture|N1"));
            Assert.That(store.Saves, Is.EqualTo(1));
            Call(adapter, "Update");
            Assert.That(store.Saves, Is.EqualTo(1));
        }

        [TestCase(RestartDuringCountdown.RestartsLevel, LevelId.N1)]
        [TestCase(RestartDuringCountdown.Ignored, LevelId.N2)]
        public void ActualDriverArbitratesRAtExpiryBeforeAdapterDispatch(RestartDuringCountdown policy, LevelId expected)
        {
            Behaviour adapter = CampaignRuntime(out CampaignFlow flow, out CampaignMemoryStore store,
                out CampaignLoaderDouble loader, policy);
            var input = new CampaignRetryInput(); _input.ScriptedInput = input;
            OpenExit(); AdvanceDriver(0);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            input.Held = true; AdvanceDriver(5);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.Loading));
            Assert.That(flow.Snapshot.Target.Id, Is.EqualTo(expected));
            Assert.That(store.Saves + loader.Loads, Is.Zero);
            Call(adapter, "Update"); Call(adapter, "Update");
            Assert.That(loader.Loads, Is.EqualTo(1));
            Assert.That(CampaignLaunch.Pending.Level, Is.EqualTo(expected));
            Assert.That(store.Value, Is.EqualTo("1|fracture|N1"), "Cargar N2 no concede haber llegado a N2.");
        }

        [Test]
        public void RCarriedAcrossArrivalMustBeReleasedBeforeRetryHoldCanSeeIt()
        {
            Behaviour adapter = CampaignRuntime(out _, out _, out _);
            Set(adapter, "_requireRetryRelease", true);
            MethodInfo filter = adapter.GetType().GetMethod("FilterRetryHeld");
            Assert.That(filter.Invoke(adapter, new object[] { true }), Is.False);
            Assert.That(filter.Invoke(adapter, new object[] { true }), Is.False);
            Assert.That(filter.Invoke(adapter, new object[] { false }), Is.False);
            Assert.That(filter.Invoke(adapter, new object[] { true }), Is.True);
        }

        [Test]
        public void AdapterIgnoresDuplicateLoadCallbackAndCallbacksAfterDisable()
        {
            Behaviour adapter = CampaignRuntime(out CampaignFlow flow, out _, out CampaignLoaderDouble loader);
            OpenExit(); AdvanceDriver(0); AdvanceDriver(5);
            Call(adapter, "Update");
            loader.Completions[0](true); loader.Completions[0](false);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.Loading));
            Call(adapter, "OnDisable");
            loader.Completions[0](false);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.Loading));
        }

        [TestCase(false), TestCase(true)]
        public void DirectLaboratoryOrQaSceneWithoutLaunchContextKeepsStableVictoryAndDoesNotSave(bool hasData)
        {
            ConfigureMission();
            Behaviour adapter = Composition("OfflineCampaignAdapter");
            var store = new CampaignMemoryStore(); var loader = new CampaignLoaderDouble();
            Set(adapter, "_loader", loader); Set(adapter, "_store", store);
            if (hasData)
            {
                CampaignData data = CampaignTestObjects.Catalog(); _assets.Add(data);
                Set(adapter, "_campaignData", data);
            }
            Call(_driver, "Awake"); OpenExit(); AdvanceDriver(0); AdvanceDriver(10);
            Call(adapter, "Update");
            Assert.That(_mission.Snapshot.IsCompleted, Is.True);
            Assert.That(Property<bool>(adapter, "IsCampaign"), Is.False);
            Assert.That(store.Writes + store.Saves + loader.Loads, Is.Zero);
        }

        private sealed class CampaignRetryInput : IScriptedPlayerInput
        {
            public bool Held;
            public PlayerInputFrame Sample(in SimulationStep step)
                => new PlayerInputFrame(Vector2.zero, 0f, 0f, false, false, 0, retryHeld: Held);
        }
    }
}
