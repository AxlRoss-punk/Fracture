using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MagnetismPoseSafetyTests
    {
        private GameObject _root, _blocker;
        private Mesh _mesh;
        [TearDown]
        public void TearDown()
        { Object.DestroyImmediate(_root); Object.DestroyImmediate(_blocker); Object.DestroyImmediate(_mesh); }

        private MeshCollider Convex(bool nonuniformParent, bool rotatedChild)
        {
            _root = new GameObject("QA convex safety");
            _root.transform.position = new Vector3(10000, 50, 10000);
            _root.transform.rotation = Quaternion.Euler(13, 27, 4);
            _root.transform.localScale = nonuniformParent ? new Vector3(2, 1, 3) : Vector3.one;
            _root.AddComponent<Rigidbody>().isKinematic = true;
            var child = new GameObject("offset mesh"); child.transform.SetParent(_root.transform, false);
            child.transform.localPosition = new Vector3(2, 1, -3);
            child.transform.localRotation = rotatedChild ? Quaternion.Euler(0, 37, 0) : Quaternion.identity;
            child.transform.localScale = new Vector3(1, 2, .5f);
            _mesh = new Mesh();
            // Cubo convexo cuyo centro de geometría NO coincide con el Transform del collider.
            var center = new Vector3(4, -1, 3);
            _mesh.vertices = new[] { center+new Vector3(-1,-1,-1), center+new Vector3(1,-1,-1),
                center+new Vector3(1,1,-1), center+new Vector3(-1,1,-1), center+new Vector3(-1,-1,1),
                center+new Vector3(1,-1,1), center+new Vector3(1,1,1), center+new Vector3(-1,1,1) };
            _mesh.triangles = new[] { 0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5 };
            _mesh.RecalculateBounds();
            var collider = child.AddComponent<MeshCollider>(); collider.sharedMesh = _mesh; collider.convex = true;
            UnityEngine.Physics.SyncTransforms(); return collider;
        }
        [TestCase(false, true), TestCase(true, false)]
        public void OffsetConvexMeshUsesLocalGeometryAtRequestedRotatedPose(bool nonuniform, bool rotated)
        {
            var collider = Convex(nonuniform, rotated);
            Vector3 destination = _root.transform.position + new Vector3(50, 0, 10);
            Quaternion rotation = Quaternion.Euler(7, 140, 19);
            Assert.That(MagnetismPoseSafety.IsFree(_root.transform, destination, rotation), Is.True);
            var matrix = Matrix4x4.TRS(destination, rotation * Quaternion.Inverse(_root.transform.rotation), Vector3.one)
                * Matrix4x4.Translate(-_root.transform.position) * collider.transform.localToWorldMatrix;
            _blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _blocker.transform.position = matrix.MultiplyPoint3x4(_mesh.bounds.center);
            _blocker.transform.localScale = Vector3.one * .4f;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(MagnetismPoseSafety.IsFree(_root.transform, destination, rotation), Is.False);
        }
        [Test]
        public void NonuniformParentWithRotatedConvexChildFailsClosedEvenWithoutBlocker()
        {
            Convex(true, true);
            Assert.That(MagnetismPoseSafety.IsFree(_root.transform, _root.transform.position + Vector3.right * 50,
                Quaternion.Euler(0, 90, 0)), Is.False, "El cizallamiento no se reconstruye con lossyScale.");
        }
        [Test]
        public void RigidbodyDisplacedWithoutSimulationCannotShiftDestinationSearch()
        {
            var collider = Convex(true, false);
            var rb = _root.GetComponent<Rigidbody>();
            Vector3 original = _root.transform.position;
            Vector3 destination = original + Vector3.forward * 50;
            Vector3 center = destination + collider.transform.TransformPoint(_mesh.bounds.center) - original;
            _blocker = GameObject.CreatePrimitive(PrimitiveType.Cube); _blocker.transform.position = center;
            _blocker.transform.localScale = Vector3.one * .4f;
            UnityEngine.Physics.SyncTransforms();
            bool autoSync = UnityEngine.Physics.autoSyncTransforms;
            try
            {
                UnityEngine.Physics.autoSyncTransforms = false;
                rb.position = original + Vector3.right * 200;
                _root.transform.position = original; // sin sincronizar esta escritura con el Rigidbody
                Assert.That((rb.position - _root.transform.position).magnitude, Is.GreaterThan(100),
                    "El fixture debe presentar poses físicas/Transform diferentes.");
                Assert.That(MagnetismPoseSafety.IsFree(_root.transform, destination, _root.transform.rotation), Is.False);
                Object.DestroyImmediate(_blocker); _blocker = null;
                Assert.That(MagnetismPoseSafety.IsFree(_root.transform, destination, _root.transform.rotation), Is.True);
            }
            finally { UnityEngine.Physics.autoSyncTransforms = autoSync; }
        }
    }
}
