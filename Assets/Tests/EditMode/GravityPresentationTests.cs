using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class GravityPresentationTests
    {
        [TestCase(true, 5d, 1f)]
        [TestCase(true, 7.5d, 0.5f)]
        [TestCase(true, 10d, 0f)]
        [TestCase(true, 11d, 0f)]
        [TestCase(false, 5d, 0f)]
        public void Intensity_FollowsRemainingTimeAndRestoration(bool active, double now, float expected)
            => Assert.That(new GravityEffectState(active, 10d, 5f).Intensity(now), Is.EqualTo(expected));

        [Test]
        public void Body_PublishesActivationRefreshAndRestorationSnapshots()
        {
            var root = new GameObject("Body", typeof(Rigidbody), typeof(ManipulableBody));
            var registry = new ManipulationRegistry();
            try
            {
                var body = root.GetComponent<ManipulableBody>();
                registry.Register(body);
                int events = 0;
                GravityEffectState last = default;
                body.GravityStateChanged += state => { ++events; last = state; };
                Apply(body, 1d);
                Assert.That(events, Is.EqualTo(1));
                Assert.That(last.IsActive, Is.True);
                Assert.That(last.Intensity(1d), Is.EqualTo(1f));
                Apply(body, 3d);
                Assert.That(events, Is.EqualTo(2));
                Assert.That(body.GravityState.ExpiresAt, Is.EqualTo(8d));
                body.RestoreGravity();
                Assert.That(events, Is.EqualTo(3));
                Assert.That(last.IsActive, Is.False);
                Assert.That(last.Intensity(3d), Is.Zero);
                body.RestoreGravity();
                Assert.That(events, Is.EqualTo(3));
            }
            finally { registry.Dispose(); Object.DestroyImmediate(root); }
        }

        private static void Apply(ManipulableBody body, double time)
        {
            var query = new TargetQuery(Vector3.zero, Vector3.forward, 10f, ManipulationCapabilities.Gravity);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), body.Id,
                query, Vector3.zero, 0f, 0f, 100f, 0, time, 5f, -0.15f, 1.5f, 0.1f);
            var result = (ManipulationResult)typeof(ManipulableBody)
                .GetMethod("ApplyGravity", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(body, new object[] { manipulation });
            Assert.That(result.Accepted, Is.True);
        }

        [Test]
        public void Glow_UsesClockPreservesBaseColorAndTurnsOffImmediatelyOnRestore()
        {
            var root = new GameObject("Glow", typeof(Rigidbody), typeof(ManipulableBody), typeof(MeshRenderer));
            var clockObject = new GameObject("Clock");
            var registry = new ManipulationRegistry();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            GravityGlowPresenter glow = null;
            try
            {
                var clock = clockObject.AddComponent<PresentationTestClock>();
                clock.SimulationTime = 1d;
                var body = root.GetComponent<ManipulableBody>();
                registry.Register(body);
                var renderer = root.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                int baseColor = Shader.PropertyToID("_BaseColor");
                int emission = Shader.PropertyToID("_EmissionColor");
                var block = new MaterialPropertyBlock();
                block.SetColor(baseColor, Color.cyan);
                renderer.SetPropertyBlock(block, 0);
                Apply(body, 1d);
                // Enlazar durante un efecto existente debe recuperar el snapshot sin otro disparo.
                glow = root.AddComponent<GravityGlowPresenter>();
                SetField(glow, "_body", body);
                SetField(glow, "_clockSource", clock);
                SetField(glow, "_emission", Color.magenta * 2f);
                Call(glow, "OnEnable");
                renderer.GetPropertyBlock(block, 0);
                Assert.That(block.GetColor(emission), Is.EqualTo(Color.magenta * 2f));
                clock.SimulationTime = 3.5d;
                Call(glow, "LateUpdate");
                renderer.GetPropertyBlock(block, 0);
                Assert.That(block.GetColor(emission), Is.EqualTo(Color.magenta));
                Assert.That(block.GetColor(baseColor), Is.EqualTo(Color.cyan));
                body.RestoreGravity();
                renderer.GetPropertyBlock(block, 0);
                Assert.That(block.GetColor(emission).maxColorComponent, Is.Zero);
                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                Apply(body, 4d);
                Call(glow, "OnDisable");
                renderer.GetPropertyBlock(block, 0);
                Assert.That(block.GetColor(emission).maxColorComponent, Is.Zero);
            }
            finally
            {
                if (glow) Call(glow, "OnDisable");
                registry.Dispose();
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clockObject);
                Object.DestroyImmediate(material);
            }
        }

        private static void SetField(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }

    public sealed class PresentationTestClock : MonoBehaviour, ISimulationClock
    {
        public double SimulationTime { get; set; }
    }
}
