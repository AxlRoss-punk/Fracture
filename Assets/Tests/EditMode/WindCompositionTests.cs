using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class WindTestMotor : MonoBehaviour, IPlayerMotor
    { public void Simulate(in PlayerInputFrame input, in SimulationStep step) { } }

    /// <summary>Usa reflexión como OfflineCompositionTests: el asmdef de EditMode no referencia Offline.</summary>
    public sealed class WindCompositionTests
    {
        private GameObject _root;
        private Behaviour _driver, _targets, _wind;
        private PlayerInputReader _input;
        private WindSceneConfig _config;
        private WindBody _body;
        private Transform _pivot;
        private WindHudView _hud;
        private TMPro.TextMeshProUGUI _label;
        private CursorLockMode _cursor;
        private bool _visible;
        private readonly List<Object> _assets = new List<Object>();
        private sealed class Source : IScriptedPlayerInput
        {
            public PlayerInputFrame Frame;
            public PlayerInputFrame Sample(in SimulationStep step) => Frame;
        }
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private static T Field<T>(object target, string field)
            => (T)target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
        private static void Private(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        private static void Public(object target, string method, params object[] args)
            => target.GetType().GetMethod(method).Invoke(target, args);
        private T Asset<T>() where T : ScriptableObject
        { var asset = ScriptableObject.CreateInstance<T>(); _assets.Add(asset); return asset; }
        private GameObject Child(string name)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go; }
        private Behaviour Component(string name)
            => (Behaviour)_root.AddComponent(Type.GetType("Fracture.Offline." + name + ", Fracture.Offline", true));
        private WindSimulation Simulation => Field<WindSimulation>(_wind, "_simulation");
        private AbilityService Abilities => (AbilityService)_driver.GetType().GetProperty("Abilities").GetValue(_driver);
        private Source WindSource(ulong sequence = 1)
        {
            var source = new Source { Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0,
                true, sequence, AbilityKind.Wind) }; _input.ScriptedInput = source; return source;
        }
        [SetUp]
        public void SetUp()
        {
            _cursor = Cursor.lockState; _visible = Cursor.visible;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Composición F5-02"); _root.transform.position = new Vector3(10000, 0, 10000);
            var player = Child("Jugador"); var motor = player.AddComponent<WindTestMotor>();
            _input = player.AddComponent<PlayerInputReader>();
            _pivot = Child("Cámara").transform; _pivot.SetParent(player.transform, false); _pivot.localPosition = Vector3.up;
            var world = _root.AddComponent<RaycastManipulationWorld>();
            Set(world, "_targetLayers", (LayerMask)1);
            var selector = _root.AddComponent<LocalTargetSelector>();
            var push = Asset<AbilityData>(); var gravity = Asset<AbilityData>(); Set(gravity, "_capability", ManipulationCapabilities.Gravity);
            _body = Child("Caja").AddComponent<WindBody>(); _body.transform.localPosition = new Vector3(0, 1, 4);
            _body.Body.mass = 25; _body.Body.useGravity = false;
            _body.gameObject.AddComponent<BoxCollider>();
            _targets = Component("OfflineTargetComposition");
            Set(_targets, "_world", world); Set(_targets, "_selector", selector); Set(_targets, "_cameraPivot", _pivot);
            Set(_targets, "_ability", push); Set(_targets, "_gravityAbility", gravity); Set(_targets, "_input", _input);
            Set(_targets, "_initialBodies", new[] { _body.Manipulable }); Private(_targets, "OnEnable");
            _config = Child("Configuración común").AddComponent<WindSceneConfig>();
            Set(_config, "_data", Asset<WindData>()); Set(_config, "_offlineBodies", new[] { _body });
            _label = Child("HUD").AddComponent<TMPro.TextMeshProUGUI>(); _hud = _label.gameObject.AddComponent<WindHudView>();
            Set(_hud, "_text", _label);
            _wind = Component("OfflineWindComposition"); Set(_wind, "_hud", _hud);
            _driver = Component("OfflineSimulationDriver"); Set(_driver, "_motorComponent", motor);
            Set(_driver, "_input", _input); Set(_driver, "_targets", _targets);
            Private(_driver, "Awake"); UnityEngine.Physics.SyncTransforms();
        }
        [TearDown]
        public void TearDown()
        {
            Private(_driver, "OnDisable"); Private(_wind, "OnDisable"); Private(_targets, "OnDisable");
            Object.DestroyImmediate(_root); foreach (var asset in _assets) Object.DestroyImmediate(asset); _assets.Clear();
            Cursor.lockState = _cursor; Cursor.visible = _visible;
        }
        [Test]
        public void DriverConsumesWindWithoutUsingMvpServiceAndHudReceivesEvents()
        {
            Assert.That(_input.WindAvailable, Is.True); WindSource(); int mvpResults = 0;
            Abilities.AbilityResolved += _ => ++mvpResults;
            Private(_driver, "FixedUpdate");
            Assert.That(mvpResults, Is.Zero); Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1));
            Assert.That(_body.Body.linearVelocity.z, Is.EqualTo(120 * Time.fixedDeltaTime / 25).Within(.00001));
            Assert.That(_label.text, Does.Contain("VIENTO").And.Contain("Recarga").And.Contain("iniciada"));
            Private(_driver, "FixedUpdate"); Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1));
        }
        [Test]
        public void DowningAndCheckpointBlockNewShotsButWorldCurrentAndCooldownContinue()
        {
            WindSource(); Private(_driver, "FixedUpdate"); ulong ready = Simulation.Rules.PlayerState(1).ReadyTick;
            Public(_driver, "SetPlayerActive", false); float velocity = _body.Body.linearVelocity.z;
            Private(_driver, "FixedUpdate"); Assert.That(_body.Body.linearVelocity.z, Is.GreaterThan(velocity));
            Assert.That(Simulation.Rules.PlayerState(1).ReadyTick, Is.EqualTo(ready));
            Public(_driver, "SetPlayerActive", true); WindSource(2); Private(_driver, "FixedUpdate");
            Assert.That(_label.text, Does.Contain("recargando")); Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1));
        }
        [Test]
        public void SecondaryMagneticButtonsWithWindSelectedDoNotCancelOrResetIt()
        {
            var source = WindSource(); Private(_driver, "FixedUpdate");
            source.Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, selectedAbility: AbilityKind.Wind,
                magnetismRemovePressed: true, magnetismResetPressed: true);
            Private(_driver, "FixedUpdate"); Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1));
            Assert.That(_body.ReturnPending, Is.False);
        }
        [Test]
        public void DriverDisableAndReenableReleaseSubscriptionsAndAdvanceWorldEpoch()
        {
            WindSource(); Private(_driver, "FixedUpdate"); var previous = Simulation; ulong epoch = previous.Rules.Epoch;
            Private(_driver, "OnDisable"); Assert.That(previous.Rules.Currents, Is.Empty); Assert.That(_input.WindAvailable, Is.False);
            Assert.That(_label.text, Is.Empty);
            Private(_driver, "OnEnable"); Assert.That(Simulation.Rules.Epoch, Is.GreaterThan(epoch));
            Assert.That(_input.WindAvailable, Is.True); Assert.That(Simulation.Rules.Currents, Is.Empty);
        }
        [Test]
        public void SceneConfigurationLossDisablesSelectionAndClearsHudAndEffects()
        {
            WindSource(); Private(_driver, "FixedUpdate"); _config.enabled = false; Private(_driver, "FixedUpdate");
            Assert.That(Simulation, Is.Null); Assert.That(_input.WindAvailable, Is.False); Assert.That(_label.text, Is.Empty);
        }
        [Test]
        public void GravityThenWindThenPushShareTheDriverWithoutLosingEitherTemporaryEffect()
        {
            var source = WindSource();
            source.Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, true, 1, AbilityKind.Gravity);
            Private(_driver, "FixedUpdate"); Assert.That(_body.Manipulable.HasGravityEffect, Is.True);
            source.Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, true, 2, AbilityKind.Wind);
            Private(_driver, "FixedUpdate"); Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1));
            Assert.That(_body.Manipulable.HasGravityEffect, Is.True); Assert.That(_body.Body.linearVelocity.y, Is.GreaterThan(0));
            source.Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, true, 3, AbilityKind.Push);
            Private(_driver, "FixedUpdate"); Assert.That(Abilities.GetState(AbilityKind.Push).ReadyAt, Is.GreaterThan(0));
            Assert.That(Simulation.Rules.Currents.Length, Is.EqualTo(1)); Assert.That(_body.Manipulable.HasGravityEffect, Is.True);
            Assert.That(new Vector3(_body.Body.linearVelocity.x, 0, _body.Body.linearVelocity.z).magnitude,
                Is.LessThanOrEqualTo(_config.Data.Settings.MaxHorizontalSpeed + .0001f));
        }
        [Test]
        public void MagneticResetPreventsWindIntegrationInTheSameDriverStep()
        {
            var metal = _body.gameObject.AddComponent<MagnetismBody>();
            var anchor = Child("Anclaje").AddComponent<MagnetismAnchor>(); anchor.transform.localPosition = new Vector3(5, 1, 4);
            var mechanism = Child("Compuerta").AddComponent<MagnetismMechanism>();
            mechanism.transform.localPosition = Vector3.right * 10;
            var panel = Child("Panel"); panel.transform.SetParent(mechanism.transform, false); panel.AddComponent<BoxCollider>();
            Set(mechanism, "_panel", panel.transform);
            var config = Child("Configuración magnética").AddComponent<MagnetismSceneConfig>();
            Set(config, "_data", Asset<MagnetismData>()); Set(config, "_anchor", anchor); Set(config, "_mechanism", mechanism);
            Set(config, "_offlineBodies", new[] { metal });
            var magnetic = Component("OfflineMagnetismComposition"); Public(magnetic, "Initialize", _input, 1);
            Set(_driver, "_magnetism", magnetic);
            var source = WindSource(); Private(_driver, "FixedUpdate"); Vector3 velocity = _body.Body.linearVelocity;
            ulong ready = Simulation.Rules.PlayerState(1).ReadyTick;
            Vector3 beforeMagneticStep = Vector3.zero;
            Simulation.StateChanged += () =>
            {
                if (Simulation.Rules.PlayerState(1).Tick == 1) beforeMagneticStep = _body.Body.linearVelocity;
            };
            source.Frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0,
                selectedAbility: AbilityKind.Magnetism, magnetismResetPressed: true);
            Private(_driver, "FixedUpdate");
            Assert.That(beforeMagneticStep, Is.EqualTo(velocity), "El reset gana antes de la integración de viento.");
            Assert.That(Simulation.Rules.Currents, Is.Empty); Assert.That(_body.Body.linearVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(_body.ReturnPending, Is.False); Assert.That(Simulation.Rules.PlayerState(1).ReadyTick, Is.EqualTo(ready));
        }
    }
}
