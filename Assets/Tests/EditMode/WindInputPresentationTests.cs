using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class WindInputPresentationTests
    {
        private GameObject _root;
        private PlayerInputReader _reader;
        private PlayerMovementData _data;
        private InputActionAsset _asset;
        private readonly List<InputActionReference> _references = new List<InputActionReference>();
        private CursorLockMode _cursor;
        private bool _visible;
        private sealed class Source : IScriptedPlayerInput
        {
            public PlayerInputFrame Frame;
            public PlayerInputFrame Sample(in SimulationStep step) => Frame;
        }
        private void Field(string field, object value) => typeof(PlayerInputReader)
            .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_reader, value);
        private T Field<T>(string field) => (T)typeof(PlayerInputReader)
            .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_reader);
        private void Call(string method, params object[] args) => typeof(PlayerInputReader)
            .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_reader, args);
        [SetUp]
        public void SetUp()
        {
            _cursor = Cursor.lockState; _visible = Cursor.visible;
            _root = new GameObject("Entrada F5-02"); _root.SetActive(false); _reader = _root.AddComponent<PlayerInputReader>();
            _data = ScriptableObject.CreateInstance<PlayerMovementData>(); Field("_movementData", _data);
            _asset = ScriptableObject.CreateInstance<InputActionAsset>(); var map = _asset.AddActionMap("Player");
            foreach (string name in new[] { "Move", "Look", "Jump", "Sprint", "Attack", "Interact", "Retry", "Previous", "Next" })
            {
                bool vector = name == "Move" || name == "Look";
                var action = map.AddAction(name, vector ? InputActionType.Value : InputActionType.Button,
                    expectedControlLayout: vector ? "Vector2" : "Button");
                var reference = InputActionReference.Create(action); _references.Add(reference);
                Field("_" + char.ToLowerInvariant(name[0]) + name.Substring(1), reference);
            }
            _root.SetActive(true);
            if (Field<InputAction>("_moveAction") == null) Call("OnEnable");
        }
        [TearDown]
        public void TearDown()
        {
            Call("OnDisable"); Object.DestroyImmediate(_root);
            foreach (var reference in _references) Object.DestroyImmediate(reference);
            _references.Clear(); Object.DestroyImmediate(_asset); Object.DestroyImmediate(_data);
            Cursor.lockState = _cursor; Cursor.visible = _visible;
        }
        [Test]
        public void SelectionAppendsWindWithoutChangingExistingNumbersAndControls()
        {
            Assert.That((int)AbilityKind.Magnetism, Is.EqualTo(3)); Assert.That((int)AbilityKind.Wind, Is.EqualTo(4));
            var selection = new AbilitySelection(); selection.SelectWind(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SetMagnetismAvailable(true); selection.SetWindAvailable(true); selection.SelectWind();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Wind));
            selection.SelectPrevious(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SelectNext(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            selection.SelectMagnetism(); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Magnetism));
            selection.SelectWind(); selection.SetWindAvailable(false); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            Assert.That(selection.MagnetismAvailable, Is.True);
        }
        [Test]
        public void RealInputUsesDataBindingAndSelectionCallbackThenConsumesOneFireEdge()
        {
            Assert.That(_reader.SetWindAvailable(true, "<Keyboard>/5"), Is.True);
            var action = Field<InputAction>("_windSelectionAction");
            Assert.That(action.bindings[0].path, Is.EqualTo("<Keyboard>/5")); Assert.That(action.enabled, Is.True);
            Assert.That(_asset.enabled, Is.False);
            Field("_focused", true); Cursor.lockState = CursorLockMode.Locked;
            Call("OnWindSelected", default(InputAction.CallbackContext));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(AbilityKind.Wind));
            Call("OnAttack", default(InputAction.CallbackContext));
            Assert.That(_reader.ConsumeFrame().AbilityPressed, Is.True);
            Assert.That(_reader.ConsumeFrame().AbilityPressed, Is.False);
            _reader.SetWindAvailable(true, "<Keyboard>/6");
            Assert.That(Field<InputAction>("_windSelectionAction").bindings[0].path, Is.EqualTo("<Keyboard>/6"));
        }
        [Test]
        public void FocusLossAndCursorRecaptureDiscardFireAndMagneticEdges()
        {
            _reader.SetWindAvailable(true, "<Keyboard>/5"); Field("_focused", true); Cursor.lockState = CursorLockMode.Locked;
            Call("OnWindSelected", default(InputAction.CallbackContext)); Call("OnAttack", default(InputAction.CallbackContext));
            Field("_producedRemovals", 1UL); Field("_producedMagneticResets", 1UL);
            Call("OnApplicationFocus", false);
            var f = _reader.ConsumeFrame(); Assert.That(f.AbilityPressed || f.MagnetismRemovePressed || f.MagnetismResetPressed, Is.False);
            Call("OnApplicationFocus", true); Call("SetCursorCaptured", true);
            Assert.That(_reader.ConsumeFrame().AbilityPressed, Is.False);
        }
        [Test]
        public void ScriptedWindPublishesSelectionAndPreservesEAndRWithoutFallingBackToPush()
        {
            _reader.SetWindAvailable(true, "<Keyboard>/5"); int changes = 0;
            _reader.SelectedAbilityChanged += _ => ++changes;
            var frame = new PlayerInputFrame(Vector2.up, 10, 20, true, false, 0, true, 7, AbilityKind.Wind, true, true);
            _reader.ScriptedInput = new Source { Frame = frame };
            Assert.That(_reader.ConsumeFrame(new SimulationStep(0, .02f, 0)), Is.EqualTo(frame));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(AbilityKind.Wind)); Assert.That(changes, Is.EqualTo(1));
            _reader.SetGameplayEnabled(false);
            var blocked = _reader.ConsumeFrame(new SimulationStep(1, .02f, .02));
            Assert.That(blocked.AbilityPressed || blocked.InteractHeld, Is.False); Assert.That(blocked.RetryHeld, Is.True);
        }
        [TestCase(AbilityKind.Wind)] [TestCase((AbilityKind)99)]
        public void UnavailableOrUnknownScriptedSelectionCannotFirePush(AbilityKind kind)
        {
            _reader.ScriptedInput = new Source { Frame = new PlayerInputFrame(Vector2.up, 10, 20, false, false, 0,
                true, 1, kind, true, true) };
            var f = _reader.ConsumeFrame(new SimulationStep(0, .02f, 0));
            Assert.That(f.SelectedAbility, Is.EqualTo(kind)); Assert.That(f.AbilityPressed, Is.False);
            Assert.That(f.InteractHeld && f.RetryHeld, Is.True); Assert.That(f.Move, Is.EqualTo(Vector2.up));
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)] [TestCase(AbilityKind.Magnetism)]
        public void ExistingScriptedSelectionsAndMagneticButtonsRemainIntact(AbilityKind kind)
        {
            _reader.SetMagnetismAvailable(true); _reader.SetWindAvailable(true, "<Keyboard>/5");
            var f = new PlayerInputFrame(Vector2.one, 12, 20, true, true, 3, true, 5, kind, true, true,
                MagneticPolarity.Negative, true, true);
            _reader.ScriptedInput = new Source { Frame = f };
            Assert.That(_reader.ConsumeFrame(new SimulationStep(0, .02f, 0)), Is.EqualTo(f));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(kind));
        }
        [Test]
        public void PurePresentationShowsSelectionCooldownAndExplicitRejectionWithoutReplayingStart()
        {
            var p = new WindPresentation { Available = true, Selected = AbilityKind.Wind, SelectionLabel = "5",
                State = new WindPlayerSnapshot(1, 1, 150, 200, .02f, 4, 1, 2) };
            Assert.That(p.RemainingSeconds, Is.EqualTo(1).Within(.00001));
            Assert.That(p.Text, Does.Contain("VIENTO").And.Contain("1.0 s").And.Contain("1/2"));
            Assert.That(p.Text, Does.Not.Contain("iniciada"));
            p.Result = WindReason.TeamLimit; Assert.That(p.Text, Does.Contain("equipo ocupado"));
            p.State = new WindPlayerSnapshot(1, 1, 200, 200, .02f, 4, 0, 2); Assert.That(p.Text, Does.Contain("Listo"));
            p.Available = false; Assert.That(p.Text, Is.Empty);
        }
        [TestCase(WindReason.OutOfRange)] [TestCase(WindReason.Blocked)] [TestCase(WindReason.NotAffectable)]
        [TestCase(WindReason.ExcessiveMass)] [TestCase(WindReason.Captured)] [TestCase(WindReason.InvalidDirection)]
        [TestCase(WindReason.Cooldown)] [TestCase(WindReason.PlayerLimit)] [TestCase(WindReason.TeamLimit)]
        public void EachUserFacingRejectionHasAMessage(WindReason reason)
        { Assert.That(WindPresentation.Message(reason), Is.Not.Empty); }
    }
}
