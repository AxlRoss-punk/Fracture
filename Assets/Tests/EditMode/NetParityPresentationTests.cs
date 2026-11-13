using System;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetParityPresentationTests
    {
        private GameObject _root;
        private Material _material;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Presentación replicada");
            _root.SetActive(false);
            _material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_material); }
        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform);
            return child;
        }
        private static Type NetType(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
        private static MissionSnapshot Mission(double time, bool first = false, bool second = false, bool completed = false)
            => new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), first, first ? 1 : 0),
                new ObjectiveSnapshot(new ObjectiveId(2), second, second ? 1 : 0), 5, completed, time);
        private TMPro.TextMeshProUGUI Text(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(_root.transform);
            return go.GetComponent<TMPro.TextMeshProUGUI>();
        }

        [TestCase(6d, false, true), TestCase(10d, false, false), TestCase(120d, true, false), TestCase(2d, true, false)]
        public void NetworkHudPresentsCurrentGuidanceAndNeverReoffersBriefingOnRestartOrRebind(double time, bool activated, bool visible)
        {
            var hud = (MonoBehaviour)_root.AddComponent(NetType("NetHud"));
            var presenter = Child("HUD").AddComponent<HudPresenter>();
            var briefing = Child("Aviso").AddComponent<MissionBriefingView>();
            var group = briefing.gameObject.AddComponent<CanvasGroup>();
            var text = Text("Consigna");
            Set(briefing, "_text", text); Set(briefing, "_group", group);
            var controls = Child("Controles").AddComponent<ControlsHintView>();
            var controlsText = Text("Teclas"); Set(controls, "_text", controlsText);
            var marker = Child("Baliza Oeste").AddComponent<ObjectiveMarkerView>();
            var label = Child("Rótulo").AddComponent<TMPro.TextMeshPro>();
            Set(marker, "_label", label); Set(marker, "_objectiveId", new ObjectiveId(1));
            Set(hud, "_presenter", presenter); Set(hud, "_briefing", briefing);
            Set(hud, "_controls", controls); Set(hud, "_markers", new[] { marker });
            _root.SetActive(true);
            Call(hud, "OnEnable");
            Call(hud, "PresentMission", Mission(time, activated));
            Assert.That(group.alpha, Is.EqualTo(visible ? 1f : 0f));
            Assert.That(controlsText.text, Is.EqualTo(MissionGuidancePresentation.DefaultControls));
            Assert.That(label.text, Does.EndWith(activated ? "activado" : "pendiente"));
            if (visible)
            {
                Set(briefing, "_simulationTime", (Func<double>)(() => 10d - time));
                Call(briefing, "Update");
            }
            Call(hud, "PresentMission", Mission(time + 5, true, true, true));
            Assert.That(group.alpha, Is.Zero);
            Assert.That(controlsText.text, Is.Empty);
            Call(hud, "PresentMission", Mission(0));
            Assert.That(text.text, Is.Empty, "Reiniciar no repite el aviso en este cliente.");
            Call(hud, "OnDisable"); Call(hud, "OnEnable");
            Call(hud, "PresentMission", Mission(0));
            Assert.That(group.alpha, Is.Zero, "Reenlazar el mismo HUD tampoco repite el aviso.");
        }

        [TestCase(SentinelState.Patrol, 0.2f, 0.8f, 1f)]
        [TestCase(SentinelState.Chase, 1f, 0.15f, 0.1f)]
        [TestCase(SentinelState.Search, 1f, 0.65f, 0.1f)]
        [TestCase(SentinelState.Manipulated, 0.9f, 0.9f, 0.95f)]
        [TestCase(SentinelState.Neutralized, 0.08f, 0.08f, 0.08f)]
        public void ExternalSentinelStateWorksWithoutAnEnabledLocalControllerAndOverridesStaleHighlight(SentinelState state, float r, float g, float b)
        {
            var renderer = Child("Visor").AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            var block = new MaterialPropertyBlock(); block.SetColor(BaseColor, Color.cyan);
            renderer.SetPropertyBlock(block, 0);
            var presenter = _root.AddComponent<SentinelStatePresenter>();
            Set(presenter, "_externalPresentation", true); Set(presenter, "_visor", renderer);
            Call(presenter, "OnEnable");
            presenter.SetState(state); Call(presenter, "LateUpdate");
            renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(BaseColor), Is.EqualTo(new Color(r, g, b)).Using(ColorEqualityComparer.Instance));
            if (state == SentinelState.Neutralized) Assert.That(block.GetColor(Emission).maxColorComponent, Is.Zero);
        }

        [Test]
        public void LocalHighlightAndReplicatedGravityShareMaterialPropertiesAndRestoreLatestEmission()
        {
            var bodyObject = Child("Caja cinemática");
            bodyObject.AddComponent<Rigidbody>().isKinematic = true;
            var body = bodyObject.AddComponent<ManipulableBody>();
            var renderer = bodyObject.AddComponent<MeshRenderer>(); renderer.sharedMaterial = _material;
            var source = Child("Estado remoto").AddComponent<ReplicatedGravityTestSource>();
            source.SimulationTime = 103;
            source.Publish(new GravityEffectState(true, 105, 4)); // cliente entra con medio efecto transcurrido
            var glow = bodyObject.AddComponent<GravityGlowPresenter>();
            Set(glow, "_clockSource", source); Set(glow, "_emission", Color.magenta * 2f);
            var highlight = _root.AddComponent<TargetHighlighter>(); Set(highlight, "_externalPresentation", true);
            _root.SetActive(true); Call(glow, "OnEnable"); Call(highlight, "OnEnable");
            highlight.SetTarget(body); Call(highlight, "LateUpdate");
            var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(BaseColor), Is.EqualTo(Color.cyan).Using(ColorEqualityComparer.Instance));
            Assert.That(block.GetColor(Emission), Is.EqualTo(Color.magenta).Using(ColorEqualityComparer.Instance));
            Assert.That(body.HasGravityEffect, Is.False, "El cliente nunca aplica gravedad al cuerpo.");
            source.SimulationTime = 104; Call(glow, "LateUpdate");
            highlight.SetTarget(null); renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(Emission), Is.EqualTo(Color.magenta * 0.5f).Using(ColorEqualityComparer.Instance));
            source.SimulationTime = 105; Call(glow, "LateUpdate"); renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(Emission).maxColorComponent, Is.Zero);
            source.Publish(new GravityEffectState(true, 110, 5));
            source.Publish(default); renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetColor(Emission).maxColorComponent, Is.Zero, "Restauración/reinicio apaga inmediatamente.");
            Assert.That(renderer.sharedMaterial, Is.SameAs(_material));
            Call(glow, "OnDisable");
        }

        [Test]
        public void GravityAdapterHasSafePresentationBeforeSpawned()
        {
            var component = _root.AddComponent(NetType("NetGravityState"));
            var source = (IGravityStateSource)component;
            Assert.That(source.GravityState.IsActive, Is.False);
            Assert.That(source.SimulationTime, Is.Zero);
        }

        [TestCase(false), TestCase(true)]
        public void RestartHidesAnUnexpiredBriefingAndLateArrivalNeverReplaysIt(bool lateArrival)
        {
            var hud = _root.AddComponent(NetType("NetHud"));
            var presenter = Child("HUD").AddComponent<HudPresenter>();
            var briefing = Child("Aviso").AddComponent<MissionBriefingView>();
            var group = briefing.gameObject.AddComponent<CanvasGroup>();
            Set(briefing, "_group", group);
            Set(hud, "_presenter", presenter); Set(hud, "_briefing", briefing);
            _root.SetActive(true);
            if (!lateArrival)
            {
                Call(hud, "ObserveRestart", 0u, 0);
                Call(hud, "PresentMission", Mission(2));
                Assert.That(group.alpha, Is.EqualTo(1f));
            }
            Call(hud, "ObserveRestart", 1u, 25);
            Call(hud, "PresentMission", Mission(0));
            Assert.That(group.alpha, Is.Zero);
        }
    }

    public sealed class ReplicatedGravityTestSource : MonoBehaviour, IGravityStateSource
    {
        public double SimulationTime { get; set; }
        public GravityEffectState GravityState { get; private set; }
        public event Action<GravityEffectState> GravityStateChanged;
        public void Publish(GravityEffectState state) { GravityState = state; GravityStateChanged?.Invoke(state); }
    }
}
