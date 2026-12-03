using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquipmentReplicaTests
    {
        [Test] public void PersonalReplicaFiltersRunCurrentEpochGenerationAndRevision()
        {
            var player = new PlayerId(1); var replica = new WeaponSelectionReplica(58, player);
            WeaponSelectionSnapshot State(ulong gen, ulong rev) => new WeaponSelectionSnapshot(player, gen, rev,
                WeaponKind.Magnetic, AbilityKind.Magnetism, MagneticPolarity.Negative);
            Assert.That(replica.TryApply(59, 1, 1, State(1, 1)), Is.False);
            Assert.That(replica.TryApply(58, 1, 2, State(1, 1)), Is.False);
            Assert.That(replica.TryApply(58, 2, 2, State(3, 5)), Is.True);
            Assert.That(replica.TryApply(58, 2, 2, State(2, 6)), Is.False);
            Assert.That(replica.TryApply(58, 2, 2, State(3, 5)), Is.False);
            Assert.That(replica.TryApply(58, 2, 2, State(3, 4)), Is.False);
            Assert.That(replica.TryApply(58, 2, 2, State(4, 0)), Is.True);
            Assert.That(replica.TryApply(58, 3, 3, State(1, 0)), Is.True);
        }
        [Test] public void LateJoinUsesCompleteCodecPhotoWithoutPickupHistory()
        {
            var catalog = D058EquipmentTestData.Catalog(); var full = D058EquipmentTestData.AllInstalled();
            byte[] bytes = WeaponInventoryCodec.Encode(catalog, full);
            Assert.That(WeaponInventoryCodec.TryDecode(catalog, bytes, out var decoded), Is.True);
            var replica = new WeaponInventoryReplica(catalog, 58);
            Assert.That(replica.TryApply(58, 4, decoded), Is.True);
            Assert.That(replica.Snapshot.Weapons, Is.EqualTo((InstalledWeapons)7));
            Assert.That(replica.Snapshot.Parts.Length, Is.EqualTo(9));
        }
    }
}
