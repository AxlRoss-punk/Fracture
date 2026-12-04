using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelVisualPresentationTests
    {
        private GameObject _root, _templates;
        private Mesh _skinMesh;
        private static Type Presentation => Type.GetType("Fracture.Networking.FusionAdapter.SentinelVisualPresentation, Fracture.Networking.Fusion", true);
        private static bool CanCopy(Transform source) => (bool)Presentation.GetMethod("CanCopy").Invoke(null, new object[] { source });
        private static GameObject Copy(Transform source, Transform parent)
            => (GameObject)Presentation.GetMethod("Create").Invoke(null, new object[] { source, parent });

        [SetUp] public void SetUp()
        {
            _root = new GameObject("Prueba visual B7");
            _templates = new GameObject("Offline apagado"); _templates.transform.SetParent(_root.transform); _templates.SetActive(false);
        }
        [TearDown] public void TearDown()
        { Object.DestroyImmediate(_root); if (_skinMesh) Object.DestroyImmediate(_skinMesh); }

        private Transform Source()
        {
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube); source.name = "Variante por datos";
            source.transform.SetParent(_templates.transform, false);
            source.transform.SetLocalPositionAndRotation(new Vector3(1, 2, 3), Quaternion.Euler(0, 35, 0));
            source.transform.localScale = new Vector3(.5f, 2f, 1f);
            return source.transform;
        }
        private Transform Peer(string name)
        { var peer = new GameObject(name); peer.transform.SetParent(_root.transform, false); return peer.transform; }
        private Mesh SkinMesh()
        {
            _skinMesh = new Mesh();
            _skinMesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            _skinMesh.triangles = new[] { 0, 1, 2 }; _skinMesh.bindposes = new[] { Matrix4x4.identity };
            var weight = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
            _skinMesh.boneWeights = new[] { weight, weight, weight };
            return _skinMesh;
        }

        [Test] public void CopiesMeshesAndLocalPosesWithoutPhysicsOrBehaviours()
        {
            var source = Source(); source.gameObject.AddComponent<Rigidbody>(); source.gameObject.AddComponent<Animator>();
            var child = GameObject.CreatePrimitive(PrimitiveType.Sphere); child.transform.SetParent(source, false);
            child.transform.localPosition = Vector3.up; child.GetComponent<Renderer>().enabled = false;
            var parent = Peer("Actor de red"); var actorPose = parent.position;
            Assert.That(CanCopy(source), Is.True, "La composición Offline puede estar inactiva.");
            var copy = Copy(source, parent);
            Assert.That(copy.activeSelf, Is.True);
            Assert.That(copy.transform.localPosition, Is.EqualTo(source.localPosition));
            Assert.That(copy.transform.localRotation, Is.EqualTo(source.localRotation));
            Assert.That(copy.transform.localScale, Is.EqualTo(source.localScale));
            Assert.That(copy.transform.GetChild(0).localPosition, Is.EqualTo(Vector3.up));
            Assert.That(copy.transform.GetChild(0).GetComponent<Renderer>().enabled, Is.False);
            Assert.That(copy.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(source.GetComponent<MeshFilter>().sharedMesh));
            Assert.That(copy.GetComponent<Renderer>().sharedMaterials, Is.EqualTo(source.GetComponent<Renderer>().sharedMaterials));
            Assert.That(copy.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(copy.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
            Assert.That(copy.GetComponentsInChildren<Behaviour>(true), Is.Empty, "No copia Animator, IA ni componentes de red.");
            Assert.That(parent.position, Is.EqualTo(actorPose), "La presentación no recoloca al actor.");
        }

        [Test] public void EachPeerAndLateJoinBuildAnIndependentPresentationFromTheSameTemplate()
        {
            var source = Source(); var first = Copy(source, Peer("Host")); var second = Copy(source, Peer("Entrada tardía"));
            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.transform.localPosition, Is.EqualTo(second.transform.localPosition));
            Assert.That(first.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(second.GetComponent<MeshFilter>().sharedMesh));
            first.transform.localPosition = Vector3.zero;
            Assert.That(second.transform.localPosition, Is.EqualTo(source.localPosition));
            Assert.That(source.gameObject.activeInHierarchy, Is.False, "La plantilla sigue apagada.");
        }

        [Test] public void SkinnedMeshesUseTheirCopiedBonesAndNeverTheOfflineSkeleton()
        {
            var source = new GameObject("Raíz piel").transform; source.SetParent(_templates.transform, false);
            var bone = new GameObject("Hueso").transform; bone.SetParent(source, false);
            var skin = source.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = SkinMesh(); skin.bones = new[] { bone }; skin.rootBone = bone;
            Assert.That(CanCopy(source), Is.True);
            var first = Copy(source, Peer("Host")).GetComponent<SkinnedMeshRenderer>();
            var second = Copy(source, Peer("Cliente")).GetComponent<SkinnedMeshRenderer>();
            Assert.That(first.bones[0], Is.Not.SameAs(bone));
            Assert.That(first.bones[0].IsChildOf(first.transform), Is.True);
            Assert.That(first.rootBone, Is.SameAs(first.bones[0]));
            Assert.That(first.bones[0], Is.Not.SameAs(second.bones[0]));
            Assert.That(first.sharedMesh, Is.SameAs(_skinMesh));
        }

        [Test] public void ExternalBonesAndUnsupportedRenderersAreRejectedBeforeCreatingChildren()
        {
            var source = new GameObject("Piel inválida").transform; source.SetParent(_templates.transform, false);
            var skin = source.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = SkinMesh(); skin.bones = new[] { _templates.transform };
            var peer = Peer("Actor");
            Assert.That(CanCopy(source), Is.False);
            Assert.Throws<TargetInvocationException>(() => Copy(source, peer));
            Assert.That(peer.childCount, Is.Zero);
            var sprite = new GameObject("Sprite"); sprite.transform.SetParent(_templates.transform, false); sprite.AddComponent<SpriteRenderer>();
            Assert.That(CanCopy(sprite.transform), Is.False);
        }
    }
}
