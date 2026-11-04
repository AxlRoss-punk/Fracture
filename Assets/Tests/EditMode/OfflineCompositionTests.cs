using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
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
            if ((assigned & 1) != 0) Set(_driver, "_interactionData", _interactionData);
            if ((assigned & 2) != 0) Set(_driver, "_interactionWorld", _interactionWorld);
            if ((assigned & 4) != 0) Set(_driver, "_mission", _mission);
        }

        [Test]
        public void EmptyMissionBlockKeepsAbilitiesAndHudBoundWithoutMissionOrInteraction()
        {
            Call(_driver, "Awake");
            Call(_hudComposition, "OnEnable");
            Assert.That(_driver.enabled, Is.True);
            Assert.That(Property<AbilityService>(_driver, "Abilities"), Is.Not.Null);
            Assert.That(Property<InteractionService>(_driver, "Interactions"), Is.Null);
            Assert.That(Property<MissionDirector>(_driver, "Mission"), Is.Null);
            Assert.That(_hudComposition.enabled, Is.True);
            Assert.That(Field<AbilityService>(_hudComposition, "_abilities"),
                Is.SameAs(Property<AbilityService>(_driver, "Abilities")));
            Assert.That(Field<Func<double>>(_hud, "_simulationTime"), Is.Not.Null);
            Assert.That(Field<InteractionService>(_hudComposition, "_interactions"), Is.Null);
            Assert.That(Field<MissionDirector>(_hudComposition, "_mission"), Is.Null);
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
    }
}
