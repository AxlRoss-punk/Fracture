using System.Reflection;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class InteractionInputTests
    {
        [Test]
        public void PrivateInteractCopyReadsPressedBeforeHoldPerformedAndDoesNotEnableOriginal()
        {
            var map = new InputActionMap("Player");
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.AddActionMap(map);
            InputAction original = map.AddAction("Interact", InputActionType.Button,
                expectedControlLayout: "Button", interactions: "hold(duration=10)");
            original.AddBinding("<Keyboard>/e", groups: "Keyboard&Mouse");
            var reference = InputActionReference.Create(original);
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            InputAction copy = null;
            try
            {
                var clone = typeof(PlayerInputReader).GetMethod("Clone", BindingFlags.Static | BindingFlags.NonPublic);
                copy = (InputAction)clone.Invoke(null, new object[] { reference });
                bool performed = false;
                copy.performed += _ => performed = true;
                copy.Enable();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                InputSystem.Update();
                Assert.That(copy.IsPressed(), Is.True);
                Assert.That(performed, Is.False);
                Assert.That(original.enabled, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Assert.That(copy.IsPressed(), Is.False);
            }
            finally
            {
                copy?.Dispose();
                InputSystem.RemoveDevice(keyboard);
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
        public void FrameIsNeutralWhenReaderIsNotCapturingEvenWithInteractPressed()
        {
            var go = new GameObject("Entrada sin foco");
            go.SetActive(false);
            var reader = go.AddComponent<PlayerInputReader>();
            using (var action = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e"))
            {
                Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
                try
                {
                    typeof(PlayerInputReader).GetField("_interactAction", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(reader, action);
                    action.Enable();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    InputSystem.Update();
                    Assert.That(action.IsPressed(), Is.True);
                    Assert.That(reader.ConsumeFrame().InteractHeld, Is.False);
                    typeof(PlayerInputReader).GetField("_interactAction", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(reader, null);
                }
                finally { InputSystem.RemoveDevice(keyboard); Object.DestroyImmediate(go); }
            }
        }
    }
}
