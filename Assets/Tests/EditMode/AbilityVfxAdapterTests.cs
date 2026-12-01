using System;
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
    /// <summary>Integración de eventos reales sin audio ni runner; los asmdef de adaptadores se cargan por reflexión.</summary>
    public sealed class AbilityVfxAdapterTests
    {
        private GameObject _root, _target;
        private AbilityVfx _view;
        private RaycastManipulationWorld _world;
        private ManipulationRegistry _registry;
        private ManipulableBody _body;
        private MagnetismBody _magnetic;
        private Behaviour _adapter;
        private AbilityData _push, _gravity;
        private AbilityService _service;
        private static Type Offline(string name) => Type.GetType("Fracture.Offline." + name + ", Fracture.Offline", true);
        private static void Set(object owner, string field, object value)
            => owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
        private static void Call(object owner, string method, params object[] args)
            => owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("VFX QA"); _view = _root.AddComponent<AbilityVfx>();
            // EditMode no ejecuta todos los mensajes de los MonoBehaviour sin ExecuteAlways.
            Call(_view, "OnEnable");
            _world = _root.AddComponent<RaycastManipulationWorld>(); Set(_world, "_targetLayers", (LayerMask)1);
            _registry = new ManipulationRegistry(); _world.Initialize(_registry);
            _target = new GameObject("Afectable"); _target.transform.position = new Vector3(10000, 0, 10004);
            _target.AddComponent<Rigidbody>().useGravity = false; _target.AddComponent<BoxCollider>();
            _body = _target.AddComponent<ManipulableBody>(); _registry.Register(_body);
            _magnetic = _target.AddComponent<MagnetismBody>();
            _adapter = (Behaviour)_target.AddComponent(Offline("OfflineAbilityVfx")); Call(_adapter, "OnEnable");
            _push = ScriptableObject.CreateInstance<AbilityData>(); _gravity = ScriptableObject.CreateInstance<AbilityData>();
            Set(_gravity, "_capability", ManipulationCapabilities.Gravity);
            _service = new AbilityService(new PlayerId(1), _world, _push, _gravity);
            UnityEngine.Physics.SyncTransforms();
        }
        [TearDown]
        public void TearDown()
        {
            Call(_adapter, "OnDisable"); _world.Release(); _registry.Dispose();
            Object.DestroyImmediate(_target); Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_push); Object.DestroyImmediate(_gravity);
        }
        private ActionResult Use(AbilityKind kind, ulong sequence, double time = 0)
            => _service.Simulate(new AbilityRequest(new CommandId(new PlayerId(1), sequence, _service.Generation),
                kind, Vector3.forward), new Vector3(10000, 0, 10000), Vector3.forward,
                new SimulationStep((ulong)(time * 100), .02f, time));

        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)]
        public void AcceptedBodyAddsOneCueWhileDuplicateCooldownAndDownedRequestsAddNone(AbilityKind kind)
        {
            Assert.That(Use(kind, 1).Accepted, Is.True); Assert.That(_view.PendingCount, Is.EqualTo(1));
            Assert.That(Use(kind, 1).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete));
            Assert.That(Use(kind, 2).Reason, Is.EqualTo(ActionReason.Cooldown));
            _service.SetActive(false); Assert.That(Use(kind, 3).Reason, Is.EqualTo(ActionReason.Downed));
            Assert.That(_view.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void MagneticChargeUsesSameCueForBothSignsAndDoesNotReplayOnReenableOrRemoval()
        {
            _magnetic.Present(MagneticPolarity.Positive, false); Assert.That(_view.PendingCount, Is.EqualTo(1));
            _magnetic.Present(MagneticPolarity.Positive, true); Assert.That(_view.PendingCount, Is.EqualTo(1));
            _adapter.enabled = false; Call(_adapter, "OnDisable");
            _adapter.enabled = true; Call(_adapter, "OnEnable");
            Assert.That(_view.PendingCount, Is.EqualTo(1));
            _magnetic.Present(MagneticPolarity.None, false); Assert.That(_view.PendingCount, Is.EqualTo(1));
            _magnetic.Present(MagneticPolarity.Negative, false); Assert.That(_view.PendingCount, Is.EqualTo(2));
        }

        [Test]
        public void DisabledViewDropsEventsAndDoesNotReplayThemWhenReenabled()
        {
            _view.enabled = false; Call(_view, "OnDisable"); Use(AbilityKind.Push, 1);
            _view.enabled = true; Call(_view, "OnEnable"); Assert.That(_view.PendingCount, Is.Zero);
            Use(AbilityKind.Gravity, 2); Assert.That(_view.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void AcceptedCueUsesTheAffectedObjectPositionAndNeverTheAimOrPlayerPosition()
        {
            Use(AbilityKind.Push, 1);
            var queue = (AbilityVfxQueue)typeof(AbilityVfx).GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_view);
            Assert.That(queue.TryDequeue(out var cue), Is.True);
            Assert.That(cue.Kind, Is.EqualTo(AbilityKind.Push));
            Assert.That(cue.Position, Is.EqualTo(_target.transform.position + Vector3.up * .65f));
        }

        [Test]
        public void AcceptedPushDrivesTheProductionFusionCursorOnBothPeersWhileRejectionsDoNot()
        {
            var host = new NetPushAbilityVfxTests.Cursor(); var client = new NetPushAbilityVfxTests.Cursor();
            const float delta = .02f;
            foreach (var peer in new[] { host, client })
                Assert.That(peer.Observe(0, 0, 100), Is.False);

            Assert.That(Use(AbilityKind.Push, 1, 2).Accepted, Is.True);
            Assert.That(_view.PendingCount, Is.EqualTo(1), "El adaptador Offline recibió la aceptación real.");
            Assert.That(Use(AbilityKind.Push, 2, 2).Reason, Is.EqualTo(ActionReason.Cooldown));
            Assert.That(Use(AbilityKind.Gravity, 3, 2).Accepted, Is.True);
            int readyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Push).ReadyAt / delta));
            foreach (var peer in new[] { host, client })
            {
                Assert.That(peer.Observe(0, readyTick, 100, delta, _push.Cooldown), Is.True);
                Assert.That(peer.Observe(0, readyTick, 100, delta, _push.Cooldown), Is.False);
            }
            // Gravedad y el rechazo no adelantan la confirmación de Empuje.
            Assert.That(readyTick, Is.EqualTo(Mathf.RoundToInt((float)((2 + _push.Cooldown) / delta))));
        }

        [Test]
        public void OfflineWindAdapterUsesConfirmedTargetAndSkipsRejectedOrDuplicateResults()
        {
            var wind = _root.AddComponent(Offline("OfflineWindComposition"));
            // IsReady depende de una simulación real, no de que exista una entrada o un HUD.
            var configGo = new GameObject("Configuración de viento");
            var data = ScriptableObject.CreateInstance<WindData>();
            WindSimulation simulation = null;
            try
            {
                var config = configGo.AddComponent<WindSceneConfig>();
                var windBody = _target.AddComponent<WindBody>();
                Set(config, "_data", data); Set(config, "_offlineBodies", new[] { windBody });
                simulation = new WindSimulation(config, 1); Set(wind, "_simulation", simulation);
                var adapter = _root.AddComponent(Offline("OfflineWindAbilityVfx")); Call(adapter, "OnEnable");
                var command = new WindCommand(1, 1, 1, 1, 1, 1, Vector3.forward);
                Call(wind, "OnResult", new WindResolution(command, WindReason.NoTarget));
                Assert.That(_view.PendingCount, Is.Zero);
                Call(wind, "OnResult", new WindResolution(command, WindReason.Accepted));
                Call(wind, "OnResult", new WindResolution(command, WindReason.Accepted));
                Assert.That(_view.PendingCount, Is.EqualTo(1));
                Call(adapter, "OnDisable");
            }
            finally
            {
                Set(wind, "_simulation", null); simulation?.Dispose();
                Object.DestroyImmediate(configGo); Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void RendererReusesTwelveColliderFreeObjectsAcrossBursts()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported) Assert.Ignore("Comprobación del pool requiere un shader compatible; repetir con gráficos.");
            for (int burst = 0; burst < 3; ++burst)
            {
                for (int i = 0; i < 20; ++i) _view.Enqueue(new AbilityVfxCue(AbilityKind.Wind, Vector3.up));
                Call(_view, "LateUpdate");
                Assert.That(_root.GetComponentsInChildren<LineRenderer>().Length, Is.EqualTo(12));
                Assert.That(_root.GetComponentsInChildren<Collider>().Length, Is.Zero);
                Assert.That(_root.GetComponentsInChildren<Rigidbody>().Length, Is.Zero);
                Assert.That(_view.PendingCount, Is.Zero);
            }
        }
    }
}
