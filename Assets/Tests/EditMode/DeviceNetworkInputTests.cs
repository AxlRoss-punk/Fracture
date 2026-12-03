using System;
using System.Linq;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    /// <summary>El protocolo y su mapeo pueden comprobarse sin runner ni weave.</summary>
    public sealed class DeviceNetworkInputTests
    {
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static bool Button(object input, int bit)
        {
            object buttons = input.GetType().GetField("Buttons").GetValue(input);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod).Invoke(buttons, new object[] { bit });
        }
        [Test]
        public void PickupInputPreservesGenericIdentityAndEpochWithoutGrantingAnything()
        {
            object input = Activator.CreateInstance(Net("NetPlayerInput"));
            input.GetType().GetField("DevicePieceId").SetValue(input, 918273645UL);
            input.GetType().GetField("DeviceEpoch").SetValue(input, 123UL);
            var intent = (DevicePickupIntent)input.GetType().GetProperty("DevicePickup").GetValue(input);
            Assert.That(intent.PieceId, Is.EqualTo(918273645UL)); Assert.That(intent.Epoch, Is.EqualTo(123UL));
            var rules = DeviceTestData.Rules();
            Assert.That(rules.TryCollect(new DevicePickupRequest(new PlayerId(1), 1, intent)), Is.EqualTo(DevicePickupReason.Obsolete));
            Assert.That(rules.Snapshot.Count, Is.Zero);
        }
        [Test]
        public void RegisteredFutureAbilityUsesGenericProtocolAndUnregisteredIdsStillCannotFire()
        {
            Type mapperType = Net("NetInputMapper"); object mapper = Activator.CreateInstance(mapperType);
            var kind = (AbilityKind)867;
            var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, true, 1, kind);
            object before = mapperType.GetMethod("Map").Invoke(mapper, new object[] { frame, true }); Assert.That(Button(before, 2), Is.False);
            mapperType.GetMethod("RegisterAbility").Invoke(mapper, new object[] { kind });
            object input = mapperType.GetMethod("Map").Invoke(mapper, new object[] { frame, true });
            Assert.That(Button(input, 2), Is.True);
            var args = new object[] { AbilityKind.None };
            Assert.That(input.GetType().GetMethod("TrySelection").Invoke(input, args), Is.True); Assert.That(args[0], Is.EqualTo(kind));
            Assert.That(input.GetType().GetField("AdditionalAbility").GetValue(input), Is.EqualTo(kind));
            var rules = DeviceTestData.Rules(); Assert.That(rules.Snapshot.Allows(kind), Is.False);
        }
        [TestCase(3)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(9)] [TestCase(10)]
        public void GenericAbilityCannotBeCombinedWithAnyBuiltInSecondarySelection(int bit)
        {
            object input = Activator.CreateInstance(Net("NetPlayerInput"));
            input.GetType().GetField("AdditionalAbility").SetValue(input, (AbilityKind)867);
            var field = input.GetType().GetField("Buttons"); object buttons = field.GetValue(input);
            buttons.GetType().GetMethods().Single(m => m.Name == "Set" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { bit, true }); field.SetValue(input, buttons);
            Assert.That(input.GetType().GetMethod("TrySelection").Invoke(input, new object[] { AbilityKind.None }), Is.False);
        }
        [TestCase(AbilityKind.Push, LevelId.N1)] [TestCase(AbilityKind.Gravity, LevelId.N1)]
        [TestCase(AbilityKind.Magnetism, LevelId.N2)] [TestCase(AbilityKind.Wind, LevelId.N3)]
        public void AuthorityDispatchRejectsEachUnconcededAbilityAndOldEpochThenAcceptsCurrentGrant(AbilityKind kind, LevelId level)
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, true, 1, kind);
            object input = mapper.GetType().GetMethod("Map").Invoke(mapper, new object[] { frame, true });
            var rules = DeviceTestData.Rules(level);
            input.GetType().GetField("DeviceEpoch").SetValue(input, rules.Snapshot.Epoch);
            var check = Net("NetWindInputPolicy").GetMethod("CanActivate");
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.False);
            if (level == LevelId.N1) { DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002); }
            else DeviceTestData.Collect(rules, level == LevelId.N2 ? 2001UL : 3001UL);
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.True);
            input.GetType().GetField("DeviceEpoch").SetValue(input, rules.Snapshot.Epoch - 1);
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.False);
        }
        [TestCase(AbilityKind.Push, true)] [TestCase(AbilityKind.Gravity, false)]
        public void AuthorityDispatchAfterAUsesPartialPermissionsAndFullRestartRevokesThem(AbilityKind kind, bool allowed)
        {
            var mapper = Activator.CreateInstance(Net("NetInputMapper"));
            var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, true, 1, kind);
            object input = mapper.GetType().GetMethod("Map").Invoke(mapper, new object[] { frame, true });
            var rules = DeviceTestData.Rules(); DeviceTestData.Collect(rules, 1001);
            input.GetType().GetField("DeviceEpoch").SetValue(input, rules.Snapshot.Epoch);
            var check = Net("NetWindInputPolicy").GetMethod("CanActivate");
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.EqualTo(allowed));
            rules.RestartLevel(11);
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.False);
            input.GetType().GetField("DeviceEpoch").SetValue(input, rules.Snapshot.Epoch);
            Assert.That(check.Invoke(null, new object[] { input, rules.Snapshot, kind }), Is.False);
        }
    }
}
