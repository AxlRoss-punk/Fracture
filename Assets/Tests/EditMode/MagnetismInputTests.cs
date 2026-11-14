using System;
using System.Linq;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Mismo acceso por reflexión que NetParityInputTests: no altera referencias del asmdef.</summary>
    public sealed class MagnetismInputTests
    {
        private static Type Mapper => Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
        private static object Map(object mapper, PlayerInputFrame frame, bool capturing = true)
            => Mapper.GetMethod("Map").Invoke(mapper, new object[] { frame, capturing });
        private static bool Button(object value, int bit)
        {
            object buttons = value.GetType().GetField("Buttons").GetValue(value);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { bit });
        }
        private static PlayerInputFrame Frame(MagneticPolarity sign, bool remove = false, bool reset = false,
            AbilityKind kind = AbilityKind.Magnetism)
            => new PlayerInputFrame(Vector2.one, 30, -20, true, true, 1, true, 1, kind, true, true, sign, remove, reset);

        [TestCase(MagneticPolarity.Positive, false)] [TestCase(MagneticPolarity.Negative, true)]
        public void BothSignsTravelWithMvpMovementAndFireUnchanged(MagneticPolarity sign, bool negative)
        {
            object input = Map(Activator.CreateInstance(Mapper), Frame(sign));
            Assert.That(Button(input, 6), Is.True); Assert.That(Button(input, 7), Is.EqualTo(negative));
            foreach (int bit in new[] { 0, 1, 2, 4, 5 }) Assert.That(Button(input, bit), Is.True);
            Assert.That(Button(input, 3), Is.False);
        }
        [TestCase(8)] [TestCase(9)]
        public void RemoveAndResetAreSeparateEdgesAndFocusLossDiscardsPendingActions(int bit)
        {
            object mapper = Activator.CreateInstance(Mapper);
            var frame = Frame(MagneticPolarity.Positive, remove: bit == 8, reset: bit == 9);
            Assert.That(Button(Map(mapper, frame), bit), Is.True);
            Assert.That(Button(Map(mapper, frame), bit), Is.False);
            Map(mapper, frame, false);
            Assert.That(Button(Map(mapper, default), bit), Is.False);
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)]
        public void MvpSelectionNeverSendsMagneticActionsEvenIfSignWasNegative(AbilityKind kind)
        {
            object input = Map(Activator.CreateInstance(Mapper), Frame(MagneticPolarity.Negative, true, true, kind));
            foreach (int bit in new[] { 6, 7, 8, 9 }) Assert.That(Button(input, bit), Is.False);
            Assert.That(Button(input, 3), Is.EqualTo(kind == AbilityKind.Gravity));
        }
        [Test]
        public void SwitchingToMvpDropsQueuedMagneticActions()
        {
            object mapper = Activator.CreateInstance(Mapper);
            var frame = Frame(MagneticPolarity.Positive, true, true);
            Map(mapper, frame); Map(mapper, frame);
            Map(mapper, Frame(MagneticPolarity.Positive, kind: AbilityKind.Push));
            object input = Map(mapper, new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0,
                selectedAbility: AbilityKind.Magnetism));
            Assert.That(Button(input, 8) || Button(input, 9), Is.False);
        }
    }
}
