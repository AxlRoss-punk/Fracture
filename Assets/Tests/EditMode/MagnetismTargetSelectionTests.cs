using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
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
    /// <summary>Composición 1P real, consultas PhysX y eventos visuales, sin entrar en PlayMode.</summary>
    public sealed class MagnetismTargetSelectionTests
    {
        private readonly List<Object> _assets = new List<Object>();
        private GameObject _root;
        private MagnetismSceneConfig _config;
        private MagnetismData _data;
        private AbilityData _push, _gravity;
        private LocalTargetSelector _selector;
        private PlayerInputReader _input;
        private Behaviour _targets, _magnetism;
        private MagnetismSimulation _simulation;
        private TargetHighlighter _highlighter;
        private Transform _pivot;
        private AbilitySelection Selection => (AbilitySelection)Read(_input, "_selection");

        private static object Read(object target, string name)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static void Field(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(target, args);
        private Behaviour Composition(string name)
            => (Behaviour)_root.AddComponent(Type.GetType("Fracture.Offline." + name + ", Fracture.Offline", true));
        private T Data<T>() where T : ScriptableObject
        { var data = ScriptableObject.CreateInstance<T>(); _assets.Add(data); return data; }
        private GameObject Child(string name)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); return go; }

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("F5-2b selección magnética");
            _root.transform.position = Vector3.one * 10000;
            _data = Data<MagnetismData>();
            _config = _root.AddComponent<MagnetismSceneConfig>();
            var anchor = Child("Anclaje").AddComponent<MagnetismAnchor>();
            anchor.transform.localPosition = Vector3.right * 20;
            var gate = Child("Mecanismo").AddComponent<MagnetismMechanism>();
            var panel = Child("Panel").transform; panel.SetParent(gate.transform, false);
            Field(gate, "_panel", panel);
            Field(_config, "_data", _data); Field(_config, "_anchor", anchor); Field(_config, "_mechanism", gate);
            _simulation = new MagnetismSimulation(_config);
            _magnetism = Composition("OfflineMagnetismComposition");
            Field(_magnetism, "_simulation", _simulation);
            _input = Child("Entrada").AddComponent<PlayerInputReader>();
            _pivot = Child("Pivote").transform;
            _push = Data<AbilityData>(); _gravity = Data<AbilityData>();
            Field(_gravity, "_capability", ManipulationCapabilities.Gravity);
            var world = _root.AddComponent<RaycastManipulationWorld>();
            Field(world, "_targetLayers", (LayerMask)1);
            _selector = _root.AddComponent<LocalTargetSelector>();
            _targets = Composition("OfflineTargetComposition");
            Field(_targets, "_world", world); Field(_targets, "_selector", _selector);
            Field(_targets, "_cameraPivot", _pivot); Field(_targets, "_input", _input);
            Field(_targets, "_ability", _push); Field(_targets, "_gravityAbility", _gravity);
            Call(_targets, "OnEnable");
            _input.SetMagnetismAvailable(true);
            Selection.SetWindAvailable(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_highlighter) Call(_highlighter, "OnDisable");
            if (_targets) Call(_targets, "OnDisable");
            if (_magnetism) { Call(_magnetism, "Shutdown"); _simulation = null; }
            _simulation?.Dispose();
            Object.DestroyImmediate(_root);
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
            UnityEngine.Physics.SyncTransforms();
        }

        private GameObject Box(float distance, bool magnetic = true, bool registered = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(_root.transform, false); go.transform.localPosition = Vector3.forward * distance;
            go.AddComponent<Rigidbody>().useGravity = false;
            go.AddComponent<ManipulableBody>();
            if (magnetic)
            {
                var body = go.AddComponent<MagnetismBody>();
                if (registered) _simulation.Register(1, body);
            }
            return go;
        }

        private void Refresh()
        { UnityEngine.Physics.SyncTransforms(); _selector.RefreshSelection(); }

        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.Negative)]
        public void BothMagneticKeysHighlightOnlyTheLoadablePieceAndKeepHudNoTarget(MagneticPolarity sign)
        {
            var box = Box(4);
            Call(_input, "SelectMagnetism", sign);
            Refresh();
            Assert.That(_input.SelectedPolarity, Is.EqualTo(sign));
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(box.GetComponent<MagnetismBody>()));
            Assert.That(_selector.Current.Reason, Is.EqualTo(TargetQueryReason.NoTarget));
            Assert.That(_selector.CurrentTarget, Is.Null, "El HUD conserva el comportamiento previo.");
            Assert.That(_simulation.TryQuery(_pivot.position, _pivot.forward, out int id, out var reason), Is.True);
            Assert.That(id, Is.EqualTo(1)); Assert.That(reason, Is.EqualTo(MagneticReason.Accepted));
            Assert.That(_simulation.Rules.State.Positive + _simulation.Rules.State.Negative, Is.Zero);
        }

        [TestCase("caja")] [TestCase("pared")] [TestCase("nada")]
        public void NonmagneticBoxWallAndEmptyRayHaveNoMagneticHighlight(string obstacle)
        {
            if (obstacle == "caja") Box(3, magnetic: false);
            if (obstacle == "pared") Child("Pared").AddComponent<BoxCollider>().transform.localPosition = Vector3.forward * 3;
            Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
        }

        [TestCase(false, true, false)] [TestCase(true, false, false)] [TestCase(true, true, true)]
        public void UnregisteredDisabledOrUnavailableMetalCannotHighlight(bool registered, bool enabled, bool kinematic)
        {
            var box = Box(4, registered: registered);
            box.GetComponent<MagnetismBody>().enabled = enabled;
            box.GetComponent<Rigidbody>().isKinematic = kinematic;
            Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
        }

        [TestCase(4.5f, 1f, true)] [TestCase(4.501f, 20f, false)]
        public void MagneticRangeUsesItsOwnDataAndSurfaceBoundary(float distance, float pushRange, bool expected)
        {
            Field(_data, "_range", 4f); Field(_push, "_range", pushRange);
            Box(distance); Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget != null, Is.EqualTo(expected));
        }

        [TestCase(false)] [TestCase(true)]
        public void FirstSolidBlocksAndTriggersDoNotRevealOrHideThePiece(bool trigger)
        {
            var box = Box(4);
            var collider = Child("Oclusor").AddComponent<BoxCollider>();
            collider.transform.localPosition = Vector3.forward * 2; collider.isTrigger = trigger;
            Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(trigger ? box.GetComponent<MagnetismBody>() : null));
        }

        [Test]
        public void WindClearsTheMagneticHighlightImmediatelyAndRemainsSuppressed()
        {
            Box(4); Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Not.Null);
            Selection.SelectWind();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
            Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
            Assert.That(_selector.Current.Reason, Is.EqualTo(TargetQueryReason.NoTarget));
        }

        [TestCase(AbilityKind.Push, 10f, true)] [TestCase(AbilityKind.Gravity, 10f, true)]
        [TestCase(AbilityKind.Push, 2f, false)] [TestCase(AbilityKind.Gravity, 2f, false)]
        public void ReturningToPushOrGravityKeepsItsOriginalTargetsAndRange(AbilityKind kind, float range, bool expected)
        {
            var box = Box(4, magnetic: false);
            Field(kind == AbilityKind.Gravity ? _gravity : _push, "_range", range);
            Selection.SelectMagnetism(); Refresh();
            if (kind == AbilityKind.Gravity) Selection.SelectNext(); else Selection.SelectPrevious();
            Refresh();
            Assert.That(_selector.Current.IsValid, Is.EqualTo(expected));
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(expected ? box.GetComponent<ManipulableBody>() : null));
        }

        [Test]
        public void MagneticVisualEventsDoNotSpamOrChangeHudAndShutdownClearsSelection()
        {
            Box(4); Selection.SelectMagnetism();
            int highlights = 0, hud = 0;
            _selector.HighlightTargetChanged += _ => highlights++;
            _selector.TargetSelectionChanged += _ => hud++;
            Refresh(); Refresh();
            Assert.That(highlights, Is.EqualTo(1)); Assert.That(hud, Is.Zero);
            Call(_magnetism, "Shutdown"); Refresh(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
            Assert.That(highlights, Is.EqualTo(2)); Assert.That(hud, Is.Zero);
        }

        // Codex CG: en las escenas el magnetismo vive junto al driver, en otro objeto; sin el enlace no hay silueta en 1P.
        [TestCase(false)] [TestCase(true)]
        public void BoundMagnetismOnAnotherObjectSupportsSelectionOrderAndReactivation(bool selectBeforeBind)
        {
            var remote = (Behaviour)Child("Magnetismo junto al driver").AddComponent(_magnetism.GetType());
            // Trasladar la simulación sin que Shutdown la destruya.
            Field(_magnetism, "_simulation", null);
            Object.DestroyImmediate(_magnetism);
            _magnetism = remote;
            Field(_magnetism, "_simulation", _simulation);
            Assert.That(_targets.GetComponent(_magnetism.GetType()), Is.Null);
            var box = Box(4);
            var expected = box.GetComponent<MagnetismBody>();
            if (selectBeforeBind)
            {
                Selection.SelectMagnetism(); Refresh();
                Assert.That(_selector.CurrentHighlightTarget, Is.Null);
            }
            Call(_targets, "BindMagnetism", _magnetism);
            if (!selectBeforeBind) Selection.SelectMagnetism();
            Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(expected));
            Assert.That(_selector.Current.Reason, Is.EqualTo(TargetQueryReason.NoTarget));
            Call(_targets, "OnDisable");
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
            Call(_targets, "OnEnable");
            Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(expected));
            Call(_magnetism, "Shutdown");
            Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.Null);
        }

        [TestCase(false)] [TestCase(true)]
        public void SentinelRequiresChargeOptInAndItsVisorKeepsTheCurrentState(bool acceptsAdhesion)
        {
            var box = Box(4, magnetic: false);
            var body = box.GetComponent<Rigidbody>(); body.isKinematic = true;
            var sentinel = box.AddComponent<SentinelController>();
            var agent = box.GetComponent<UnityEngine.AI.NavMeshAgent>(); agent.enabled = false;
            // Asset real válido; no va a _assets para que TearDown no lo destruya.
            var data = UnityEditor.AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Default.asset");
            Assert.That(data, Is.Not.Null, "Falta SentinelData_Default.asset");
            Field(sentinel, "_data", data); Field(sentinel, "_body", body); Field(sentinel, "_agent", agent);
            Field(sentinel, "_brain", new SentinelBrain(data, new[] { box.transform.position }));
            Field(_config, "_sentinelAdhesionEnabled", acceptsAdhesion);
            _simulation.RegisterSentinel(2, sentinel);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")); _assets.Add(material);
            box.GetComponent<Renderer>().sharedMaterial = material;
            var visor = Child("Visor").AddComponent<MeshRenderer>();
            visor.transform.SetParent(box.transform); visor.sharedMaterial = material;
            var presenter = box.AddComponent<SentinelStatePresenter>();
            Field(presenter, "_visor", visor); Field(presenter, "_externalPresentation", true);
            Call(presenter, "OnEnable");
            _highlighter = _root.AddComponent<TargetHighlighter>(); Field(_highlighter, "_selector", _selector);
            Call(_highlighter, "OnEnable");
            Selection.SelectMagnetism(); Refresh();
            Assert.That(_selector.CurrentHighlightTarget, Is.SameAs(acceptsAdhesion ? sentinel : null));
            // Igual que el orden real: el visor presenta después del selector y del resaltado.
            presenter.SetState(SentinelState.Chase); Call(presenter, "LateUpdate");
            var block = new MaterialPropertyBlock();
            if (acceptsAdhesion) visor.GetPropertyBlock(block, 0); else visor.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(new Color(1f, .15f, .1f)).Using(UnityEngine.TestTools.Utils.ColorEqualityComparer.Instance));
            Selection.SelectWind(); Call(presenter, "LateUpdate");
            if (acceptsAdhesion) visor.GetPropertyBlock(block, 0); else visor.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(new Color(1f, .15f, .1f)).Using(UnityEngine.TestTools.Utils.ColorEqualityComparer.Instance));
        }

        [Test]
        public void MagneticHighlightPreservesSignAndLatestGravityEmissionWhenItClears()
        {
            var box = Box(4);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")); _assets.Add(material);
            var renderer = box.GetComponent<Renderer>(); renderer.sharedMaterial = material;
            var label = Child("Signo").AddComponent<TMPro.TextMeshPro>(); label.transform.SetParent(box.transform);
            var sign = box.AddComponent<MagnetismSignView>();
            Field(sign, "_source", box.GetComponent<MagnetismBody>()); Field(sign, "_label", label); Call(sign, "OnEnable");
            box.GetComponent<MagnetismBody>().Present(MagneticPolarity.Positive, false);
            string text = label.text; Color color = label.color;
            _highlighter = _root.AddComponent<TargetHighlighter>(); Field(_highlighter, "_selector", _selector);
            Call(_highlighter, "OnEnable");
            var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", Color.magenta);
            block.SetColor("_EmissionColor", Color.red); renderer.SetPropertyBlock(block, 0);
            Selection.SelectMagnetism(); Refresh();
            renderer.GetPropertyBlock(block, 0); Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.cyan));
            Assert.That(block.GetColor("_EmissionColor"), Is.EqualTo(Color.red));
            Assert.That(label.text, Is.EqualTo(text)); Assert.That(label.color, Is.EqualTo(color));
            // Emisión actualizada durante el resaltado: Restore debe conservar la última, no la capturada.
            block.SetColor("_EmissionColor", Color.blue); renderer.SetPropertyBlock(block, 0);
            Selection.SelectWind();
            renderer.GetPropertyBlock(block, 0); Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.magenta));
            Assert.That(block.GetColor("_EmissionColor"), Is.EqualTo(Color.blue));
            Assert.That(label.text, Is.EqualTo(text)); Assert.That(label.color, Is.EqualTo(color));
            Call(sign, "OnDisable");
        }
    }
}
