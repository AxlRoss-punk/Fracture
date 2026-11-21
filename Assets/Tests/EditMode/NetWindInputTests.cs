using System;
using System.Linq;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Sin cambiar asmdef: usa el mismo acceso por reflexión que MagnetismInputTests.</summary>
    public sealed class NetWindInputTests
    {
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static PlayerInputFrame Frame(AbilityKind kind = AbilityKind.Wind, bool fire = true)
            => new PlayerInputFrame(Vector2.one, 25, -10, true, true, 1, fire, 1, kind, true, true,
                MagneticPolarity.Negative, true, true);
        private static object Map(object mapper, PlayerInputFrame frame, bool capture = true)
            => mapper.GetType().GetMethod("Map").Invoke(mapper, new object[] { frame, capture });
        private static bool Button(object input, int bit)
        {
            object buttons = input.GetType().GetField("Buttons").GetValue(input);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { bit });
        }
        private static void SetButton(object input, int bit)
        {
            var field = input.GetType().GetField("Buttons"); object buttons = field.GetValue(input);
            buttons.GetType().GetMethods().Single(m => m.Name == "Set" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { bit, true }); field.SetValue(input, buttons);
        }
        private static bool Selection(object input, out AbilityKind kind)
        {
            var args = new object[] { AbilityKind.None };
            bool valid = (bool)input.GetType().GetMethod("TrySelection").Invoke(input, args);
            kind = (AbilityKind)args[0]; return valid;
        }
        private static object Input(AbilityKind kind = AbilityKind.Wind, bool fire = true, bool capture = true)
            => Map(Activator.CreateInstance(Net("NetInputMapper")), Frame(kind, fire), capture);
        [Test]
        public void WindAppendsBitTenAndKeepsMovementFireInteractionAndRetry()
        {
            object input = Input();
            Assert.That((int)input.GetType().GetField("ButtonWind").GetRawConstantValue(), Is.EqualTo(10));
            foreach (int bit in new[] { 0, 1, 2, 4, 5, 10 }) Assert.That(Button(input, bit), Is.True);
            foreach (int bit in new[] { 3, 6, 7, 8, 9 }) Assert.That(Button(input, bit), Is.False);
            Assert.That(Selection(input, out var kind), Is.True); Assert.That(kind, Is.EqualTo(AbilityKind.Wind));
            Assert.That(input.GetType().GetField("Move").GetValue(input), Is.EqualTo(Frame().Move));
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)] [TestCase(AbilityKind.Magnetism)]
        public void ExistingSelectionsKeepTheirNumbersAndNeverSetWind(AbilityKind kind)
        {
            object input = Input(kind);
            Assert.That(Button(input, 10), Is.False);
            Assert.That(Button(input, 3), Is.EqualTo(kind == AbilityKind.Gravity));
            Assert.That(Button(input, 6), Is.EqualTo(kind == AbilityKind.Magnetism));
            Assert.That(Selection(input, out var selected), Is.True); Assert.That(selected, Is.EqualTo(kind));
        }
        [TestCase(3)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(9)]
        public void ForgedWindSelectionWithIncompatibleButtonsIsRejected(int bit)
        {
            object input = Input(); SetButton(input, bit);
            Assert.That(Selection(input, out var kind), Is.False); Assert.That(kind, Is.EqualTo(AbilityKind.None));
        }
        [TestCase(AbilityKind.None)] [TestCase((AbilityKind)99)]
        public void UnknownSelectionCannotFireIncludingScriptedHeld(AbilityKind kind)
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            Assert.That(Button(Map(mapper, Frame(kind)), 2), Is.False);
            object held = mapper.GetType().GetMethod("MapScriptedHeld").Invoke(mapper,
                new object[] { Frame(kind), true, 1UL, 1, true });
            Assert.That(Button(held, 2), Is.False);
        }
        [Test]
        public void CaptureLossDropsQueuedShotsAndSecondaryActionsThenAllowsFreshClick()
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            Map(mapper, Frame()); Map(mapper, Frame());
            object lost = Map(mapper, Frame(), false);
            foreach (int bit in new[] { 0, 1, 2, 4, 8, 9 }) Assert.That(Button(lost, bit), Is.False);
            Assert.That(Button(lost, 5), Is.True);
            Assert.That(Button(Map(mapper, Frame(fire: false)), 2), Is.False);
            Assert.That(Button(Map(mapper, Frame()), 2), Is.True);
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)] [TestCase(AbilityKind.Magnetism)]
        public void SelectionChangeCannotTransferQueuedWindFireToAnotherAbility(AbilityKind kind)
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            Map(mapper, Frame()); Map(mapper, Frame());
            Assert.That(Button(Map(mapper, Frame(kind, false)), 2), Is.False);
            Assert.That(Button(Map(mapper, Frame(fire: false)), 2), Is.False);
        }
        [Test]
        public void ScriptedLifeChangeClearsPendingWindAndRepeatedPollDoesNotDuplicate()
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper")); var method = mapper.GetType().GetMethod("MapScripted");
            method.Invoke(mapper, new object[] { Frame(), true, 1UL, 1 });
            method.Invoke(mapper, new object[] { Frame(), true, 2UL, 1 });
            var args = new object[] { Frame(fire: false), true, 3UL, 2 };
            object value = method.Invoke(mapper, args);
            Assert.That(Button(value, 2), Is.False); Assert.That(method.Invoke(mapper, args), Is.EqualTo(value));
        }
        [TestCase("capture")] [TestCase("down")] [TestCase("victory")] [TestCase("restart")]
        [TestCase("transition")] [TestCase("life")]
        public void AuthorityRejectsEveryGameplayBoundary(string boundary)
        {
            object input = Input(capture: boundary != "capture");
            input.GetType().GetField("LifeGeneration").SetValue(input, 7);
            input.GetType().GetField("CampaignEpoch").SetValue(input, 3UL);
            var policy = Net("NetWindInputPolicy").GetMethod("CanAct");
            Assert.That(policy.Invoke(null, new object[] { input, true, true, false, false, 7, 3UL }),
                Is.EqualTo(boundary != "capture"));
            Assert.That(policy.Invoke(null, new object[] { input, boundary != "down", true, boundary == "victory",
                boundary == "restart", boundary == "life" ? 8 : 7, boundary == "transition" ? 4UL : 3UL }), Is.False);
        }
        [Test]
        public void BlockedHeldFireMustBeReleasedBeforeANewEdgeIsAllowed()
        {
            var method = Net("NetWindInputPolicy").GetMethod("SkipActions");
            object[] args = { Input(), true, false };
            Assert.That(method.Invoke(null, args), Is.True); Assert.That(args[2], Is.True);
            args = new object[] { Input(fire: false), true, true };
            Assert.That(method.Invoke(null, args), Is.True); Assert.That(args[2], Is.False);
            args = new object[] { Input(), false, true };
            Assert.That(method.Invoke(null, args), Is.False); Assert.That(args[2], Is.False);
        }
        [Test]
        public void MissingInputTickKeepsTheNextFirePulse()
        {
            // Secuencia de NetAbilities.FixedUpdateNetwork: entrada liberada → tick sin entrada → pulso Fire.
            var skip = Net("NetWindInputPolicy").GetMethod("SkipActions");
            var missing = Net("NetWindInputPolicy").GetMethod("WaitingAfterMissingInput");
            object released = Input(fire: false);
            object[] args = { released, false, false };
            Assert.That(skip.Invoke(null, args), Is.False);
            bool waiting = (bool)args[2];
            object previous = released.GetType().GetField("Buttons").GetValue(released);
            // Tick ausente: no hay entrada, PreviousButtons no cambia y el bloqueo no se rearma.
            waiting = (bool)missing.Invoke(null, new object[] { waiting });
            Assert.That(waiting, Is.False);
            object pressed = Input(fire: true);
            args = new object[] { pressed, waiting, false };
            Assert.That(skip.Invoke(null, args), Is.False, "el pulso tras un tick sin entrada debe procesarse");
            object buttons = pressed.GetType().GetField("Buttons").GetValue(pressed);
            int fireBit = (int)Net("NetPlayerInput").GetField("ButtonFire").GetValue(null);
            var wasPressed = buttons.GetType().GetMethods()
                .First(m => m.Name == "WasPressed" && !m.IsGenericMethod && m.GetParameters().Length == 2
                    && m.GetParameters()[1].ParameterType == typeof(int));
            Assert.That(wasPressed.Invoke(buttons, new[] { previous, (object)fireBit }), Is.True);
            // Una frontera real sigue exigiendo liberación aunque falte la entrada.
            Assert.That(missing.Invoke(null, new object[] { true }), Is.True);
        }
    }
}
