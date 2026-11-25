using System;
using System.Collections;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.QA
{
    /// <summary>CB: evidencia de la presentación local. Nunca llama presentadores ni escribe simulación.</summary>
    internal static class N2QaSignals
    {
        [Serializable] internal sealed class Label
        {
            public string target, text, source;
            public int sign;
            public bool attached, active, onScreen, occluded;
            public Color color;
            public Vector3 viewport;
        }
        [Serializable] internal sealed class Highlight
        {
            public string owner, target;
            public int slots;
            public bool painted;
        }
        [Serializable] internal sealed class Snapshot
        {
            public string moment, png, camera, rayTarget, rayCollider, raySource, physicsRayCollider, requestedTarget;
            public bool focused, proxyGeometrySupported, targetDetectCollisions;
            public Vector3 cameraPosition, cameraForward, aimPosition, simulationEye, targetPhysicsPosition, targetColliderCenter, targetColliderSize;
            public Quaternion targetColliderRotation;
            public Vector2 requestedOrientation, readerOrientation, networkOrientation;
            public float rayDistance, physicsRayDistance, aimErrorDegrees;
            public int inputTick, simulationTick;
            public int width, height;
            public float blackFraction;
            public Label[] labels;
            public Highlight[] highlights;
        }
        internal static Transform Anchor(N2QaWorld world)
            => EquivalenceWorld.Read<Component>(world.Config, "_anchor").transform;
        internal static Vector3 Aim(N2QaWorld world, string target)
            => target == "A" ? Anchor(world).position : target == "NoAfectable"
                ? world.Feet + Vector3.forward * 2 + Vector3.down * .1f : world.Aim(target);
        private static Camera LocalCamera(N2QaWorld world)
        {
            var cameras = Object.FindObjectsByType<Camera>().Where(c => c.isActiveAndEnabled
                && c.gameObject.scene == world.Config.gameObject.scene && c.targetTexture == null).ToArray();
            return cameras.Length == 1 ? cameras[0] : null;
        }
        internal static Vector3 LookDirection(N2QaWorld world, string target)
        {
            // La intención pertenece al tick simulado. Una cámara del frame anterior puede contener otra pose.
            return Aim(world, target) - world.Eye;
        }
        private static Collider Trace(N2QaWorld world, Vector3 origin, Vector3 direction, float limit,
            out float distance, out string source)
        {
            Collider closest = null; distance = limit; source = "Physics";
            if (UnityEngine.Physics.Raycast(origin, direction, out var hit, limit, ~0, QueryTriggerInteraction.Ignore))
            { closest = hit.collider; distance = hit.distance; }
            // NetManipulableBody desactiva detectCollisions en proxies: Physics.Raycast no los enumera.
            // Medir sus BoxCollider exactos en la pose presentada, sin activar física ni usar el resaltador como oráculo.
            foreach (var body in world.Bodies.Where(b => !b.Body.detectCollisions))
                foreach (var box in body.GetComponentsInChildren<BoxCollider>().Where(b => b.enabled && !b.isTrigger && b.gameObject.activeInHierarchy))
                {
                    var o = box.transform.InverseTransformPoint(origin) - box.center;
                    var d = box.transform.InverseTransformVector(direction);
                    var h = box.size * .5f;
                    if (N2QaRay.Box(o.x, o.y, o.z, d.x, d.y, d.z, h.x, h.y, h.z, out double at) && at < distance)
                    { closest = box; distance = (float)at; source = "BoxCollider-local"; }
                }
            return closest;
        }
        private static string Key(N2QaWorld world, Transform t)
        {
            if (!t) return "";
            for (int i = 0; i < world.Bodies.Length; i++)
                if (t == world.Bodies[i].transform || t.IsChildOf(world.Bodies[i].transform)) return "M" + (i + 1);
            for (int i = 0; i < world.Sentinels.Length; i++)
                if (t == world.Sentinels[i].transform || t.IsChildOf(world.Sentinels[i].transform)) return "S" + (i + 1);
            return t == Anchor(world) || t.IsChildOf(Anchor(world)) ? "A" : "";
        }
        internal static Snapshot Read(N2QaWorld world, string moment, string target, Vector2 requested)
        {
            // Solo cámaras activas de esta composición; una ambigüedad queda explícita, sin elegir un avatar remoto.
            var camera = LocalCamera(world);
            var shot = new Snapshot { moment = moment, camera = camera ? camera.name : "",
                focused = Application.isFocused, width = Screen.width, height = Screen.height,
                rayTarget = "", rayCollider = "", requestedTarget = target ?? "",
                simulationEye = world.Eye, requestedOrientation = requested, readerOrientation = world.Input.Orientation,
                networkOrientation = world.Local ? new Vector2(world.Local.Yaw, world.Local.Pitch) : world.Input.Orientation,
                inputTick = world.Runner ? world.Runner.InputTick.Raw : 0,
                simulationTick = world.Runner ? world.Runner.Tick.Raw : 0,
                proxyGeometrySupported = world.Bodies.Where(b => !b.Body.detectCollisions).All(b =>
                    b.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
                        .Any() && b.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
                        .All(c => c is BoxCollider)) };
            if (target != null)
            {
                shot.aimPosition = Aim(world, target);
                if (target.StartsWith("M", StringComparison.Ordinal))
                {
                    var body = world.Target(target).GetComponent<Rigidbody>();
                    shot.targetPhysicsPosition = body.position; shot.targetDetectCollisions = body.detectCollisions;
                    var box = body.GetComponentInChildren<BoxCollider>();
                    if (box)
                    {
                        shot.targetColliderCenter = box.transform.TransformPoint(box.center);
                        shot.targetColliderSize = Vector3.Scale(box.size, box.transform.lossyScale);
                        shot.targetColliderRotation = box.transform.rotation;
                    }
                }
            }
            if (camera)
            {
                shot.cameraPosition = camera.transform.position; shot.cameraForward = camera.transform.forward;
                shot.aimErrorDegrees = Vector3.Angle(shot.cameraForward, shot.aimPosition - shot.cameraPosition);
            }
            // En red permanecen las piezas offline inactivas junto a los clones Fusion.
            // Leer solo presentadores habilitados; la identidad viene del catálogo local de este proceso.
            // No filtrar por texto: el Centinela sin adhesión debe conservar su etiqueta vacía observable.
            shot.labels = Object.FindObjectsByType<MagnetismSignView>()
                .Where(v => v.isActiveAndEnabled && v.gameObject.scene == world.Config.gameObject.scene).Select(v =>
                {
                    var source = EquivalenceWorld.Read<MonoBehaviour>(v, "_source");
                    var state = source as IMagneticStateSource;
                    var label = EquivalenceWorld.Read<TMPro.TMP_Text>(v, "_label");
                    var key = source ? Key(world, source.transform) : "";
                    var p = camera && label ? camera.WorldToViewportPoint(label.transform.position) : Vector3.zero;
                    bool blocked = false;
                    if (camera && label)
                    {
                        var direction = label.transform.position - camera.transform.position;
                        var hit = Trace(world, camera.transform.position, direction.normalized,
                            Mathf.Max(0, direction.magnitude - .05f), out _, out _);
                        blocked = hit && Key(world, hit.transform) != key;
                    }
                    return new Label { target = key, source = source ? source.GetType().Name : "", text = label ? label.text : "",
                        sign = state == null ? 0 : (int)state.Polarity, attached = state != null && state.IsAttached,
                        active = v.isActiveAndEnabled && label && label.isActiveAndEnabled && label.color.a > .01f,
                        onScreen = camera && p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1,
                        occluded = blocked, viewport = p, color = label ? label.color : Color.clear };
                }).Where(label => !string.IsNullOrEmpty(label.target)).ToArray();
            shot.highlights = Object.FindObjectsByType<TargetHighlighter>().Where(h => h.isActiveAndEnabled
                && h.gameObject.scene == world.Config.gameObject.scene).Select(h =>
                {
                    var target = EquivalenceWorld.Read<Component>(h, "_target");
                    var slots = EquivalenceWorld.Read<IList>(h, "_slots");
                    var color = EquivalenceWorld.Read<Color>(h, "_highlightColor");
                    bool painted = slots != null && slots.Count > 0;
                    if (slots != null) foreach (var slot in slots)
                    {
                        var type = slot.GetType();
                        var renderer = (Renderer)type.GetField("Renderer").GetValue(slot);
                        var index = (int)type.GetField("Index").GetValue(slot);
                        var block = new MaterialPropertyBlock();
                        if (renderer) renderer.GetPropertyBlock(block, index);
                        painted &= renderer && renderer.enabled && block.HasColor("_BaseColor")
                            && Vector4.Distance(block.GetColor("_BaseColor"), color) < .01f;
                    }
                    return new Highlight { owner = h.name, target = target ? Key(world, target.transform) : "",
                        slots = slots?.Count ?? 0, painted = painted };
                }).ToArray();
            if (camera)
            {
                if (UnityEngine.Physics.Raycast(shot.cameraPosition, shot.cameraForward, out var raw, 12, ~0, QueryTriggerInteraction.Ignore))
                { shot.physicsRayCollider = raw.collider.name; shot.physicsRayDistance = raw.distance; }
                var ray = Trace(world, shot.cameraPosition, shot.cameraForward, 12, out shot.rayDistance, out shot.raySource);
                if (ray) { shot.rayCollider = ray.name; shot.rayTarget = Key(world, ray.transform); }
            }
            return shot;
        }
    }
}
