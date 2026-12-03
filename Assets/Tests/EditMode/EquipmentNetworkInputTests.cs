using System;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquipmentNetworkInputTests
    {
        [Test] public void MapperCarriesNumberedToggleAndDropsItWhenInputIsBlocked()
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
            var mapper = Activator.CreateInstance(type); var map = type.GetMethod("Map");
            var frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, selectedAbility: AbilityKind.Gravity,
                equipmentSequence: 9, toggleWeapon: true);
            object mapped = map.Invoke(mapper, new object[] { frame, true });
            var inputType = mapped.GetType();
            Assert.That(inputType.GetField("EquipmentSequence").GetValue(mapped), Is.EqualTo(9UL));
            Assert.That(inputType.GetField("ToggleWeapon").GetValue(mapped).ToString(), Is.EqualTo("True").IgnoreCase);
            mapped = map.Invoke(mapper, new object[] { frame, false });
            Assert.That(inputType.GetField("EquipmentSequence").GetValue(mapped), Is.EqualTo(0UL));
            Assert.That(inputType.GetField("ToggleWeapon").GetValue(mapped).ToString(), Is.EqualTo("False").IgnoreCase);
        }
    }
}
