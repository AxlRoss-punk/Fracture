using System.Reflection;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionGuidanceViewTests
    {
        private GameObject _root;
        private Material _material;
        private static void Set(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        private static MissionSnapshot Mission(bool active = false, bool completed = false)
            => new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), active, active ? 1f : 0f),
                new ObjectiveSnapshot(new ObjectiveId(2), active, active ? 1f : 0f), 1, completed);

        [SetUp]
        public void SetUp() => _root = new GameObject("Ayudas de misión");
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            if (_material) Object.DestroyImmediate(_material);
        }

        private TMPro.TextMeshProUGUI HudText()
        {
            var go = new GameObject("Texto HUD", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            go.transform.SetParent(_root.transform);
            return go.GetComponent<TMPro.TextMeshProUGUI>();
        }

        [Test]
        public void BriefingClearsTextAndPanelAtExpiryAndReadsOnlyTheSuppliedClock()
        {
            var view = _root.AddComponent<MissionBriefingView>();
            var group = _root.AddComponent<CanvasGroup>();
            var text = HudText();
            Set(view, "_text", text);
            Set(view, "_group", group);
            Set(view, "_message", "Consigna configurada");
            Set(view, "_duration", 3f);
            double now = 27d;
            view.Bind(() => now, Mission());
            Assert.That(text.text, Is.EqualTo("Consigna configurada"));
            Assert.That(group.alpha, Is.EqualTo(1f));
            view.SetMission(Mission(true));
            Call(view, "Update");
            Assert.That(text.text, Is.Not.Empty);
            now = 30d;
            Call(view, "Update");
            Assert.That(text.text, Is.Empty);
            Assert.That(group.alpha, Is.Zero);
            view.SetMission(Mission());
            Assert.That(text.text, Is.Empty);
        }

        [TestCase(false), TestCase(true)]
        public void BriefingHidesAtVictoryOrDisableAndCanBindANewSession(bool victory)
        {
            var view = _root.AddComponent<MissionBriefingView>();
            var text = HudText();
            Set(view, "_text", text);
            view.Bind(() => 0d, Mission());
            if (victory) view.SetMission(Mission(true, true));
            else Call(view, "OnDisable");
            Assert.That(text.text, Is.Empty);
            view.SetMission(Mission());
            Call(view, "Update");
            Assert.That(text.text, Is.Empty);
            view.Bind(() => 0d, Mission());
            Assert.That(text.text, Is.EqualTo(MissionBriefingPresentation.DefaultText));
            view.Unbind();
            Assert.That(text.text, Is.Empty);
        }

        [TestCase(LevelId.None), TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void BriefingPrependsOptionalStoryAndKeepsTheRemainingTimeWindow(LevelId level)
        {
            var view = _root.AddComponent<MissionBriefingView>();
            var text = HudText();
            var group = _root.AddComponent<CanvasGroup>();
            Set(view, "_text", text);
            Set(view, "_group", group);
            Set(view, "_storyLevel", level);
            Set(view, "_message", "Consigna configurada");
            Set(view, "_duration", 3f);
            double now = 27d;
            view.Bind(() => now, Mission(), elapsed: 1d);
            string expected = level == LevelId.None ? "Consigna configurada"
                : CampaignStory.Intro(level) + "\nConsigna configurada";
            Assert.That(text.text, Is.EqualTo(expected));
            Assert.That(group.alpha, Is.EqualTo(1f));
            now = 28.99d;
            view.SetMission(Mission(true));
            Call(view, "Update");
            Assert.That(text.text, Is.EqualTo(expected));
            now = 29d;
            Call(view, "Update");
            Assert.That(text.text, Is.Empty);
            Assert.That(group.alpha, Is.Zero);
            view.SetMission(Mission());
            Assert.That(text.text, Is.Empty, "Ni la historia ni los snapshots repiten el aviso.");
        }

        [TestCase(false), TestCase(true)]
        public void StoryBriefingClearsAtVictoryOrUnbind(bool victory)
        {
            var view = _root.AddComponent<MissionBriefingView>();
            var text = HudText();
            Set(view, "_text", text);
            Set(view, "_storyLevel", LevelId.N1);
            view.Bind(() => 0d, Mission());
            Assert.That(text.text, Does.StartWith(CampaignStory.Intro(LevelId.N1) + "\n"));
            if (victory) view.SetMission(Mission(true, true));
            else view.Unbind();
            Assert.That(text.text, Is.Empty);
            view.SetMission(Mission());
            Call(view, "Update");
            Assert.That(text.text, Is.Empty);
        }

        [Test]
        public void ControlsHideAtVictoryDisableAndClear()
        {
            var view = _root.AddComponent<ControlsHintView>();
            var text = HudText();
            Set(view, "_text", text);
            view.Show(Mission());
            Assert.That(text.text, Is.EqualTo(MissionGuidancePresentation.DefaultControls));
            view.Show(Mission(true, true));
            Assert.That(text.text, Is.Empty);
            Set(view, "_message", "Controles configurados");
            view.Show(Mission());
            Assert.That(text.text, Is.EqualTo("Controles configurados"));
            Call(view, "OnDisable");
            Assert.That(text.text, Is.Empty);
            view.Show(Mission());
            view.Clear();
            Assert.That(text.text, Is.Empty);
        }

        private ObjectiveMarkerView Marker(out Renderer beacon, out TMPro.TextMeshPro label)
        {
            var view = _root.AddComponent<ObjectiveMarkerView>();
            beacon = _root.AddComponent<MeshRenderer>();
            var go = new GameObject("Rótulo", typeof(TMPro.TextMeshPro));
            go.transform.SetParent(_root.transform);
            label = go.GetComponent<TMPro.TextMeshPro>();
            Set(view, "_beacon", beacon);
            Set(view, "_label", label);
            Set(view, "_objectiveId", new ObjectiveId(1));
            Set(view, "_objectiveName", "Estabilizador Oeste");
            return view;
        }

        [TestCase(ObjectiveMarkerMode.Objective), TestCase(ObjectiveMarkerMode.Exit)]
        public void MarkerUpdatesBothShaderColorsWithoutChangingOtherPropertiesOrMaterial(ObjectiveMarkerMode mode)
        {
            ObjectiveMarkerView view = Marker(out Renderer beacon, out TMPro.TextMeshPro label);
            Set(view, "_mode", mode);
            Color pending = new Color(0.8f, 0.4f, 0.1f, 0.21f), active = new Color(0.1f, 0.9f, 0.3f, 0.67f);
            Set(view, mode == ObjectiveMarkerMode.Exit ? "_closedColor" : "_pendingColor", pending);
            Set(view, mode == ObjectiveMarkerMode.Exit ? "_openColor" : "_activatedColor", active);
            _material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            beacon.sharedMaterial = _material;
            var properties = new MaterialPropertyBlock();
            int unrelated = Shader.PropertyToID("_MarkerTestValue");
            properties.SetFloat(unrelated, 0.73f);
            beacon.SetPropertyBlock(properties);
            label.color = new Color(1, 1, 1, 0.9f);

            foreach (bool activated in new[] { false, true })
            {
                view.Show(Mission(activated));
                Color expected = activated ? active : pending;
                beacon.GetPropertyBlock(properties);
                Assert.That(beacon.enabled, Is.True);
                AssertColor(properties.GetColor(Shader.PropertyToID("_BaseColor")), expected);
                AssertColor(properties.GetColor(Shader.PropertyToID("_Color")), expected);
                Assert.That(properties.GetFloat(unrelated), Is.EqualTo(0.73f));
                Assert.That(beacon.sharedMaterial, Is.SameAs(_material));
                AssertColor(label.color, new Color(expected.r, expected.g, expected.b, 0.9f));
                Assert.That(label.text, Is.EqualTo(mode == ObjectiveMarkerMode.Exit
                    ? activated ? "Salida — abierta" : "Salida — cerrada"
                    : activated ? "Estabilizador Oeste — activado" : "Estabilizador Oeste — pendiente"));
            }
        }

        [Test]
        public void MarkerHidesAtVictoryDisableAndUnknownIdentity()
        {
            ObjectiveMarkerView view = Marker(out Renderer beacon, out TMPro.TextMeshPro label);
            view.Show(Mission(true, true));
            Assert.That(beacon.enabled, Is.False);
            Assert.That(label.text, Is.Empty);
            view.Show(Mission());
            Assert.That(beacon.enabled, Is.True);
            Call(view, "OnDisable");
            Assert.That(beacon.enabled, Is.False);
            Assert.That(label.text, Is.Empty);
            Set(view, "_objectiveId", new ObjectiveId(99));
            view.Show(Mission());
            Assert.That(beacon.enabled, Is.False);
            Assert.That(label.text, Is.Empty);
        }

        [Test]
        public void LabelFacesMainCameraWithoutRotatingBeaconAndToleratesCameraRemoval()
        {
            ObjectiveMarkerView view = Marker(out Renderer beacon, out TMPro.TextMeshPro label);
            var cameraObject = new GameObject("Cámara de prueba", typeof(Camera));
            cameraObject.transform.SetParent(_root.transform);
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(3, 2, -5);
            label.transform.position = new Vector3(0, 4, 0);
            Quaternion beaconRotation = beacon.transform.rotation;
            view.Show(Mission());
            Call(view, "LateUpdate");
            // El Editor puede tener otra MainCamera en la escena abierta.
            Camera main = Camera.main;
            Assert.That(main, Is.Not.Null);
            Assert.That(Vector3.Dot(label.transform.forward,
                (label.transform.position - main.transform.position).normalized), Is.GreaterThan(0.999f));
            Assert.That(beacon.transform.rotation, Is.EqualTo(beaconRotation));
            cameraObject.SetActive(false);
            Assert.DoesNotThrow(() => Call(view, "LateUpdate"));
        }

        [Test]
        public void UnassignedPresentationReferencesAreOptional()
        {
            var briefing = _root.AddComponent<MissionBriefingView>();
            var controls = _root.AddComponent<ControlsHintView>();
            var marker = _root.AddComponent<ObjectiveMarkerView>();
            Assert.DoesNotThrow(() =>
            {
                briefing.Unbind(); controls.Clear(); marker.Clear();
                briefing.Bind(() => 0d, Mission());
                briefing.SetMission(Mission(true, true));
                controls.Show(Mission()); marker.Show(Mission());
                Call(marker, "LateUpdate");
            });
        }

        // MaterialPropertyBlock guarda los colores con precisión de GPU: comparar con tolerancia.
        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.001f));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(0.001f));
        }
    }
}
