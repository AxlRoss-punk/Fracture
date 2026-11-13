using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetSpawnOccupancyTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private static readonly Vector3 Origin = new Vector3(1234, 2345, 3456);
        private static bool Free(Pose pose) => (bool)Type.GetType(
            "Fracture.Networking.FusionAdapter.NetSpawnSelection, Fracture.Networking.Fusion", true)
            .GetMethod("IsFree").Invoke(null, new object[] { pose });

        private BoxCollider Block(Vector3 center, Vector3 size, bool trigger = false)
        {
            var go = new GameObject("Ocupación de aparición");
            _objects.Add(go);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = trigger;
            return box;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects) Object.DestroyImmediate(go);
            _objects.Clear();
            UnityEngine.Physics.SyncTransforms();
        }

        [Test]
        public void FloorAndTriggersAllowSpawnButAnotherCapsuleBlocksIt()
        {
            var pose = new Pose(Origin, Quaternion.identity);
            Block(Origin - Vector3.up * 0.5f, new Vector3(20, 1, 20));
            Block(Origin + Vector3.up, Vector3.one * 3f, true);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(Free(pose), Is.True);
            var avatar = new GameObject("Avatar que ocupa la plaza");
            _objects.Add(avatar);
            avatar.transform.position = Origin + Vector3.up * 1.1f;
            var capsule = avatar.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(Free(pose), Is.False);
        }

        [Test]
        public void OccupiedABUsesCAndFullyOccupiedReportsBlocked()
        {
            var poses = new[]
            {
                new Pose(Origin, Quaternion.identity),
                new Pose(Origin + Vector3.right * 2, Quaternion.identity),
                new Pose(Origin - Vector3.right * 2, Quaternion.identity)
            };
            Block(poses[0].position + Vector3.up, Vector3.one);
            Block(poses[1].position + Vector3.up, Vector3.one);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(NetSpawnSelectionTests.Select(poses, 0, Free, out Pose selected), Is.True);
            Assert.That(selected.position, Is.EqualTo(poses[2].position));
            Block(poses[2].position + Vector3.up, Vector3.one);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(NetSpawnSelectionTests.Select(poses, 1, Free, out _), Is.False);
        }

        [TestCase(0.15f)]
        [TestCase(2.05f)]
        public void RealCapsuleChecksBothEnds(float height)
        {
            Block(Origin + Vector3.up * height, Vector3.one * 0.04f);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(Free(new Pose(Origin, Quaternion.identity)), Is.False);
        }

        [Test]
        public void RespawnIgnoresOnlyOwnCapsuleAndSeesTheCompanionTeleportWithoutAnExternalSync()
        {
            var pose = new Pose(Origin, Quaternion.identity);
            var own = Block(Origin + Vector3.up * 1.1f, Vector3.one);
            Type selection = Type.GetType("Fracture.Networking.FusionAdapter.NetSpawnSelection, Fracture.Networking.Fusion", true);
            Func<bool> free = () => (bool)selection.GetMethod("IsFreeForPlayer").Invoke(null, new object[] { pose, own.transform });
            Assert.That(free(), Is.True);
            var companion = Block(Origin + Vector3.right * 4, Vector3.one);
            UnityEngine.Physics.SyncTransforms();
            companion.transform.position = Origin + Vector3.up * 1.1f;
            Assert.That(free(), Is.False);
            companion.transform.position += Vector3.right * 4;
            Assert.That(free(), Is.True);
        }
    }
}
