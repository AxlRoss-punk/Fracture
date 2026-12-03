using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
namespace Fracture.Tests.EditMode
{
    public sealed class EnergyWorldReplicaTests
    {
        [Test] public void LateJoinReconstructsCurrentStateAndRejectsOldRevisionAndEpoch()
        {
            var replica = new EnergyWorldReplica(58, D058EnergyTestData.Catalog);
            Assert.That(replica.TryApply(58, 2, new EnergyWorldSnapshot(10, 2, 4)), Is.True);
            Assert.That(replica.TryApply(58, 2, new EnergyWorldSnapshot(9, 2, 4)), Is.False);
            Assert.That(replica.TryApply(58, 1, new EnergyWorldSnapshot(99, 2, 4)), Is.False);
            Assert.That(replica.TryApply(59, 3, default), Is.False);
            Assert.That(replica.Snapshot.Collected, Is.EqualTo(4));
        }
        [Test] public void ResetRequiresANewEpochAndAcceptsALowerRevision()
        {
            var replica = new EnergyWorldReplica(58, D058EnergyTestData.Catalog);
            Assert.That(replica.TryApply(58, 1, new EnergyWorldSnapshot(10, 2, 4)), Is.True);
            Assert.That(replica.TryApply(58, 1, new EnergyWorldSnapshot(11, 0, 0)), Is.False);
            Assert.That(replica.TryApply(58, 2, new EnergyWorldSnapshot(1, 0, 0)), Is.True);
        }
        [TestCase(1, 0)] [TestCase(0, 2)] [TestCase(0, 4)] [TestCase(8, 0)]
        public void ImpossibleMasksCannotBePresented(int broken, int collected)
        {
            var replica = new EnergyWorldReplica(58, D058EnergyTestData.Catalog);
            Assert.That(replica.TryApply(58, 1, new EnergyWorldSnapshot(1, (ulong)broken, (ulong)collected)), Is.False);
        }
    }
}
