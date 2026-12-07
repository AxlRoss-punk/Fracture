using System;
using System.Collections.Generic;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Copia exclusivamente poses y mallas. Nunca instancia componentes jugables de una plantilla Offline.</summary>
    public static class SentinelVisualPresentation
    {
        public static bool CanCopy(Transform source)
        {
            if (!source || !source.gameObject.activeSelf) return false;
            var renderers = source.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return false;
            foreach (var renderer in renderers)
            {
                if (renderer is MeshRenderer)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh) return false;
                }
                else if (renderer is SkinnedMeshRenderer skin)
                {
                    if (!skin.sharedMesh || (skin.rootBone && !skin.rootBone.IsChildOf(source))) return false;
                    foreach (var bone in skin.bones) if (!bone || !bone.IsChildOf(source)) return false;
                }
                else return false;
            }
            return true;
        }

        /// <summary>Copia la variante bajo el actor y la suma al brillo de gravedad del actor, como en 1P (D-041).</summary>
        public static GameObject Mount(Transform source, Transform parent)
        {
            var visual = Create(source, parent);
            var glow = parent.GetComponent<GravityGlowPresenter>();
            if (glow) glow.SetExtraRenderers(visual.GetComponentsInChildren<Renderer>(true));
            return visual;
        }

        /// <summary>Retira la copia del brillo antes de destruirla.</summary>
        public static void Unmount(GameObject visual, Transform parent)
        {
            if (parent && parent.TryGetComponent(out GravityGlowPresenter glow)) glow.SetExtraRenderers(null);
            if (!visual) return;
            visual.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(visual);
            else UnityEngine.Object.DestroyImmediate(visual);
        }

        /// <summary>Admite mallas estáticas o piel con huesos internos; conserva la pose actual, sin Animator.</summary>
        public static GameObject Create(Transform source, Transform parent)
        {
            if (!parent || !CanCopy(source)) throw new ArgumentException("La variante necesita mallas y huesos contenidos en su raíz visual.");
            var poses = new Dictionary<Transform, Transform>();
            var root = CopyPose(source, parent, poses);
            foreach (var pair in poses)
            {
                foreach (var renderer in pair.Key.GetComponents<Renderer>())
                {
                    Renderer copy;
                    if (renderer is SkinnedMeshRenderer skin)
                    {
                        var target = pair.Value.gameObject.AddComponent<SkinnedMeshRenderer>();
                        target.sharedMesh = skin.sharedMesh; target.localBounds = skin.localBounds;
                        target.quality = skin.quality; target.updateWhenOffscreen = skin.updateWhenOffscreen;
                        var bones = skin.bones; var mapped = new Transform[bones.Length];
                        for (int i = 0; i < bones.Length; ++i) mapped[i] = poses[bones[i]];
                        target.bones = mapped; target.rootBone = skin.rootBone ? poses[skin.rootBone] : null;
                        for (int i = 0; i < skin.sharedMesh.blendShapeCount; ++i) target.SetBlendShapeWeight(i, skin.GetBlendShapeWeight(i));
                        copy = target;
                    }
                    else
                    {
                        pair.Value.gameObject.AddComponent<MeshFilter>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        copy = pair.Value.gameObject.AddComponent<MeshRenderer>();
                    }
                    copy.sharedMaterials = renderer.sharedMaterials; copy.enabled = renderer.enabled;
                    copy.shadowCastingMode = renderer.shadowCastingMode; copy.receiveShadows = renderer.receiveShadows;
                    copy.lightProbeUsage = renderer.lightProbeUsage; copy.reflectionProbeUsage = renderer.reflectionProbeUsage;
                    copy.renderingLayerMask = renderer.renderingLayerMask;
                }
            }
            foreach (var pair in poses) pair.Value.gameObject.SetActive(pair.Key.gameObject.activeSelf);
            return root.gameObject;
        }

        private static Transform CopyPose(Transform source, Transform parent, Dictionary<Transform, Transform> poses)
        {
            var go = new GameObject(source.name); go.SetActive(false); go.layer = source.gameObject.layer;
            var target = go.transform; target.SetParent(parent, false);
            target.SetLocalPositionAndRotation(source.localPosition, source.localRotation); target.localScale = source.localScale;
            poses.Add(source, target);
            foreach (Transform child in source) CopyPose(child, target, poses);
            return target;
        }
    }
}
