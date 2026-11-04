using System.Reflection;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class InteractionInputTests
    {
        [TestCase("Interact", "e"), TestCase("Retry", "r")]
        public void PrivateButtonCopyPreservesHoldAndDoesNotEnableOriginal(string name, string key)
        {
            var map = new InputActionMap("Player");
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.AddActionMap(map);
            InputAction original = map.AddAction(name, InputActionType.Button,
                expectedControlLayout: "Button", interactions: "hold(duration=10)");
            original.AddBinding("<Keyboard>/" + key, groups: "Keyboard&Mouse");
            var reference = InputActionReference.Create(original);
            InputAction copy = null;
            try
            {
                var clone = typeof(PlayerInputReader).GetMethod("Clone", BindingFlags.Static | BindingFlags.NonPublic);
                copy = (InputAction)clone.Invoke(null, new object[] { reference });
                // Sin InputTestFixture, EditMode enruta la entrada como actualización de editor.
                // La lectura real mediante IsPressed desde el primer paso, aun con Hold,
                // se verifica en Play: docs/QA/F2/F2-04_EVIDENCIAS.md.
                Assert.That(copy, Is.Not.SameAs(original));
                Assert.That(copy.interactions, Is.EqualTo(original.interactions));
                Assert.That(copy.bindings.Count, Is.EqualTo(1));
                Assert.That(copy.bindings[0].path, Is.EqualTo("<Keyboard>/" + key));
                Assert.That(copy.bindingMask.Value.groups, Is.EqualTo("Keyboard&Mouse"));
                copy.Enable();
                Assert.That(copy.enabled, Is.True);
                Assert.That(original.enabled, Is.False);
                copy.Disable();
                Assert.That(copy.enabled, Is.False);
                Assert.That(original.enabled, Is.False);
            }
            finally
            {
                copy?.Dispose();
                Object.DestroyImmediate(reference);
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ReaderRejectsInteractFromOtherMapNameOrControlType()
        {
            MethodInfo valid = typeof(PlayerInputReader).GetMethod("Valid", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (string mapName in new[] { "Player", "UI" })
            foreach (string name in new[] { "Interact", "Attack" })
            foreach (string control in new[] { "Button", "Vector2" })
            {
                var map = new InputActionMap(mapName);
                var asset = ScriptableObject.CreateInstance<InputActionAsset>();
                asset.AddActionMap(map);
                InputAction action = map.AddAction(name, InputActionType.Button, expectedControlLayout: control);
                var reference = InputActionReference.Create(action);
                try
                {
                    bool accepted = (bool)valid.Invoke(null, new object[] { reference, "Interact", "Button" });
                    Assert.That(accepted, Is.EqualTo(mapName == "Player" && name == "Interact" && control == "Button"));
                }
                finally { Object.DestroyImmediate(reference); Object.DestroyImmediate(asset); }
            }
        }

        [Test]
        public void ReaderRejectsValueActionEvenIfItAdvertisesButtonControl()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Player");
            var reference = InputActionReference.Create(map.AddAction("Interact", InputActionType.Value,
                expectedControlLayout: "Button"));
            try
            {
                MethodInfo valid = typeof(PlayerInputReader).GetMethod("Valid", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That((bool)valid.Invoke(null, new object[] { reference, "Interact", "Button" }), Is.False);
            }
            finally { Object.DestroyImmediate(reference); Object.DestroyImmediate(asset); }
        }

        [Test]
        public void FrameIsNeutralWhenReaderIsNotCapturing()
        {
            var go = new GameObject("Entrada sin foco");
            go.SetActive(false);
            var reader = go.AddComponent<PlayerInputReader>();
            using (var action = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e"))
            {
                FieldInfo interact = typeof(PlayerInputReader).GetField("_interactAction",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                try
                {
                    interact.SetValue(reader, action);
                    action.Enable();
                    Assert.That(action.enabled, Is.True);
                    Assert.That(reader.isActiveAndEnabled, Is.False);
                    // Sin captura, el frame es neutro sin necesitar estado de teclado.
                    // La lectura de E mantenida se verifica en Play (evidencias citadas arriba).
                    Assert.That(reader.ConsumeFrame().InteractHeld, Is.False);
                }
                finally { interact.SetValue(reader, null); Object.DestroyImmediate(go); }
            }
        }
    }
}
