using System;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NetSpawnSelectionTests
    {
        private static Type Rules => Type.GetType("Fracture.Networking.FusionAdapter.NetSpawnSelection, Fracture.Networking.Fusion", true);
        private static readonly Pose[] Poses =
        {
            new Pose(new Vector3(3, 0, -14), Quaternion.identity),
            new Pose(new Vector3(5, 0, -14), Quaternion.identity),
            new Pose(new Vector3(1, 0, -14), Quaternion.identity)
        };

        internal static bool Select(Pose[] poses, int preferred, Func<Pose, bool> free, out Pose selected)
        {
            object[] args = { poses, preferred, free, default(Pose) };
            bool result = (bool)Rules.GetMethod("TrySelect").Invoke(null, args);
            selected = (Pose)args[3];
            return result;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void EveryOccupancyCombinationUsesAFreePoseOrReportsBlocked(int preferred)
        {
            for (int occupied = 0; occupied < 8; ++occupied)
            {
                int mask = occupied;
                bool Free(Pose p) => (mask & (1 << Array.FindIndex(Poses, item => item.position == p.position))) == 0;
                bool found = Select(Poses, preferred, Free, out Pose selected);
                Assert.That(found, Is.EqualTo(occupied != 7), $"ocupadas={occupied}, preferida={preferred}");
                if (!found) continue;
                Assert.That(Free(selected), Is.True);
                int expected = preferred;
                while ((occupied & (1 << expected)) != 0) expected = (expected + 1) % Poses.Length;
                Assert.That(selected.position, Is.EqualTo(Poses[expected].position));
                Assert.That(selected.rotation, Is.EqualTo(Poses[expected].rotation));
            }
        }

        [Test]
        public void MissingPosesOrPredicateNeverProduceAFallback()
        {
            Assert.That(Select(null, 0, _ => true, out _), Is.False);
            Assert.That(Select(Array.Empty<Pose>(), 0, _ => true, out _), Is.False);
            Assert.That(Select(Poses, 0, null, out _), Is.False);
        }

        [Test]
        public void SelectionPreservesRotationAndConvertsFeetToAvatarCenter()
        {
            var pose = new Pose(new Vector3(3, 0, -14), new Quaternion(0, 1, 0, 0));
            Assert.That(Select(new[] { pose }, 0, _ => true, out Pose selected), Is.True);
            Assert.That(selected.rotation, Is.EqualTo(pose.rotation));
            var center = (Vector3)Rules.GetMethod("AvatarPosition").Invoke(null, new object[] { selected });
            Assert.That(center.x, Is.EqualTo(3f));
            Assert.That(center.y, Is.EqualTo(1.1f).Within(0.00001f));
            Assert.That(center.z, Is.EqualTo(-14f));
        }
    }
}
