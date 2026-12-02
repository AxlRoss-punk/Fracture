using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Requieren motor nativo en EditMode. No sustituyen la prueba con host y cliente.</summary>
    public sealed class DeviceViewAdapterTests
    {
        private GameObject _root;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        private GameObject Child(string name, Transform parent = null)
        {
            var result = new GameObject(name); result.transform.SetParent(parent ? parent : _root.transform, false); return result;
        }
        [SetUp] public void SetUp() { _root = new GameObject("D-052 vistas"); }
        [TearDown] public void TearDown() { Object.DestroyImmediate(_root); }

        [Test]
        public void MotionOnlyChangesTheWeaponAndRestoresTheMountPoseOnDisableAndReenable()
        {
            var camera = Child("Camara"); camera.AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(2, 3, 4), Quaternion.Euler(5, 25, 0));
            var weapon = Child("Dispositivo_Vista", camera.transform);
            var rest = new Vector3(.24f, -.2f, .42f); weapon.transform.localPosition = rest;
            var view = weapon.AddComponent<DeviceMotionView>(); Call(view, "OnEnable");
            view.SetMotion(Vector3.forward * 7, false); view.Confirm(); Call(view, "LateUpdate");
            Assert.That(weapon.transform.localPosition, Is.Not.EqualTo(rest));
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(2, 3, 4)));
            Assert.That(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(5, 25, 0)), Is.LessThan(.001f));
            view.enabled = false; Call(view, "OnDisable"); Assert.That(weapon.transform.localPosition, Is.EqualTo(rest));
            view.enabled = true; Call(view, "OnEnable"); view.ResetPresentation(); Assert.That(weapon.transform.localPosition, Is.EqualTo(rest));
        }
        [Test]
        public void ViewAssetProvidesUsableDefaults()
        {
            var data = ScriptableObject.CreateInstance<DeviceViewData>();
            try { Assert.That(data.Settings.IsValid, Is.True); }
            finally { Object.DestroyImmediate(data); }
        }
        private DeviceAssemblyView Assembly(out GameObject piece, out DeviceAssemblySceneConfig config, out object owner)
        {
            config = Child("Config").AddComponent<DeviceAssemblySceneConfig>(); owner = new object();
            config.Bind(owner, DeviceTestData.Rules().Snapshot, null);
            var weapon = Child("Dispositivo_Vista");
            piece = Child("Pieza_A", weapon.transform);
            piece.transform.localPosition = new Vector3(.02f, .03f, .01f);
            piece.transform.localScale = new Vector3(.1f, .04f, .03f);
            weapon.SetActive(false);
            var view = weapon.AddComponent<DeviceAssemblyView>();
            Set(view, "_source", config);
            Set(view, "_pieces", new[] { new DeviceAssemblyView.PieceVisual { PieceId = 1001, Visual = piece } });
            weapon.SetActive(true); Call(view, "OnEnable"); return view;
        }
        [Test]
        public void PickupStartsSnapAndDuplicateSnapshotDoesNotRestartIt()
        {
            var view = Assembly(out var piece, out var config, out var owner);
            var rest = piece.transform.localPosition; var scale = piece.transform.localScale;
            var rules = DeviceTestData.Rules();
            Assert.That(piece.activeSelf, Is.False);
            DeviceTestData.Collect(rules, 1001); config.Publish(owner, rules.Snapshot);
            Assert.That(piece.activeSelf, Is.True);
            Assert.That(piece.transform.localPosition, Is.Not.EqualTo(rest));
            Assert.That(piece.transform.localScale.x, Is.EqualTo(scale.x * .65f).Within(.000001f));
            // Cambiar el progreso de presentación y repetir la foto no debe volver al inicio.
            var slots = (DeviceAssemblyView.PieceVisual[])typeof(DeviceAssemblyView)
                .GetField("_pieces", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view);
            typeof(DeviceAssemblyView.PieceVisual).GetField("SnapAge", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(slots[0], .11f);
            Call(view, "Update"); var halfway = piece.transform.localPosition;
            config.Publish(owner, rules.Snapshot); Assert.That(piece.transform.localPosition, Is.EqualTo(halfway));
            typeof(DeviceAssemblyView.PieceVisual).GetField("SnapAge", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(slots[0], .3f);
            Call(view, "Update");
            Assert.That(piece.transform.localPosition, Is.EqualTo(rest)); Assert.That(piece.transform.localScale, Is.EqualTo(scale));
        }
        [Test]
        public void ReenableAndRestartRestorePieceTransformsAndDoNotReplayTheSnap()
        {
            var view = Assembly(out var piece, out var config, out var owner);
            var rest = piece.transform.localPosition; var scale = piece.transform.localScale;
            var rules = DeviceTestData.Rules(); DeviceTestData.Collect(rules, 1001); config.Publish(owner, rules.Snapshot);
            Assert.That(piece.transform.localScale, Is.Not.EqualTo(scale));
            view.enabled = false; Call(view, "OnDisable"); view.enabled = true; Call(view, "OnEnable");
            Assert.That(piece.activeSelf, Is.True); Assert.That(piece.transform.localPosition, Is.EqualTo(rest));
            Assert.That(piece.transform.localScale, Is.EqualTo(scale));
            rules.RestartLevel(11); rules.ObservePlayer(new PlayerId(1), 1, true); config.Publish(owner, rules.Snapshot);
            Assert.That(piece.activeSelf, Is.False); Assert.That(piece.transform.localScale, Is.EqualTo(scale));
            Assert.That(DeviceTestData.Collect(rules, 1001), Is.EqualTo(DevicePickupReason.Accepted)); config.Publish(owner, rules.Snapshot);
            Assert.That(piece.transform.localScale, Is.Not.EqualTo(scale));
        }
        [Test]
        public void EmitterPreservesSharedMaterialAndOtherOverridesAndRestoresItsOriginalBlock()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                var emitter = Child("Emisor").AddComponent<MeshRenderer>(); emitter.sharedMaterial = material;
                int color = Shader.PropertyToID("_BaseColor"), emission = Shader.PropertyToID("_EmissionColor");
                int other = Shader.PropertyToID("_D052Other");
                var block = new MaterialPropertyBlock(); block.SetColor(color, Color.red); block.SetFloat(other, .7f);
                emitter.SetPropertyBlock(block);
                var go = Child("Vista_emisor"); go.SetActive(false);
                var view = go.AddComponent<DeviceEmitterView>(); Set(view, "_emitters", new Renderer[] { emitter }); go.SetActive(true); Call(view, "OnEnable");
                view.Present(AbilityKind.Gravity, default, 2f); emitter.GetPropertyBlock(block);
                var expected = new AbilityVfxCue(AbilityKind.Gravity, Vector3.zero).Color;
                Assert.That(block.GetColor(color), Is.EqualTo(expected)); Assert.That(block.GetColor(emission), Is.EqualTo(expected * 2f));
                Assert.That(block.GetFloat(other), Is.EqualTo(.7f)); Assert.That(emitter.sharedMaterial, Is.SameAs(material));
                view.Present(AbilityKind.Gravity, DeviceTestData.Rules().Snapshot, 2f); emitter.GetPropertyBlock(block);
                Assert.That(block.GetColor(color), Is.EqualTo(Color.black));
                view.enabled = false; Call(view, "OnDisable"); emitter.GetPropertyBlock(block);
                Assert.That(block.GetColor(color), Is.EqualTo(Color.red)); Assert.That(block.GetFloat(other), Is.EqualTo(.7f));
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
