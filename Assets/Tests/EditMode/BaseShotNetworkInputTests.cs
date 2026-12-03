using System;
using System.Linq;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class BaseShotNetworkInputTests
    {
        // Mantiene el aislamiento del assembly EditMode, como DeviceNetworkInputTests.
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static bool Button(object input, int bit)
        {
            object buttons = input.GetType().GetField("Buttons").GetValue(input);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod).Invoke(buttons, new object[] { bit });
        }
        private static object Map(object mapper, PlayerInputFrame frame, bool capturing)
            => mapper.GetType().GetMethod("Map").Invoke(mapper, new object[] { frame, capturing });
        private static void Register(object mapper) => mapper.GetType().GetMethod("RegisterAbility").Invoke(mapper, new object[] { AbilityKind.BaseShot });
        [Test] public void RegisteredBaseShotTravelsAsExclusiveSelectionAndDoesNotBecomePush()
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper")); Register(mapper);
            var frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, true, 1, AbilityKind.BaseShot);
            var input = Map(mapper, frame, true); var args = new object[] { AbilityKind.None };
            Assert.That(input.GetType().GetMethod("TrySelection").Invoke(input, args), Is.True); Assert.That(args[0], Is.EqualTo(AbilityKind.BaseShot));
            Assert.That(Button(input, 2), Is.True); Assert.That(Button(input, 3), Is.False);
            Assert.That(Button(input, 6), Is.False); Assert.That(Button(input, 10), Is.False);
        }
        [Test] public void InactiveOrUnregisteredSelectionCannotGenerateAShot()
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            var frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, true, 1, AbilityKind.BaseShot);
            Assert.That(Button(Map(mapper, frame, true), 2), Is.False);
            Register(mapper);
            Assert.That(Button(Map(mapper, frame, false), 2), Is.False);
        }
        [Test] public void BaseShotCannotBeCombinedWithAnotherAbilityInTheSamePacket()
        {
            var input = Activator.CreateInstance(Net("NetPlayerInput")); input.GetType().GetField("AdditionalAbility").SetValue(input, AbilityKind.BaseShot);
            var field = input.GetType().GetField("Buttons"); object buttons = field.GetValue(input);
            buttons.GetType().GetMethods().Single(m => m.Name == "Set" && !m.IsGenericMethod).Invoke(buttons, new object[] { 3, true }); field.SetValue(input, buttons);
            Assert.That(input.GetType().GetMethod("TrySelection").Invoke(input, new object[] { AbilityKind.None }), Is.False);
        }
    }
}
