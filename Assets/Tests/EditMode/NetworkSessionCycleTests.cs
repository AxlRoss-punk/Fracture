using System;
using System.Reflection;
using System.Threading.Tasks;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetworkSessionCycleTests
    {
        private GameObject _root;
        private Component _gateway;
        private static Type NetType(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static void Set(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static object Get(object target, string name)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static Task Leave(object gateway) => (Task)gateway.GetType().GetMethod("RequestLeaveAsync").Invoke(gateway, null);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Cierre de sesión sin conectar a Photon");
            _gateway = _root.AddComponent(NetType("FusionSessionGateway"));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [TestCase(SessionState.Creating), TestCase(SessionState.Joining), TestCase(SessionState.Playing)]
        public void ReentrantClosePublishesOnceAndSynchronousShutdownDoesNotLeaveAStaleTask(SessionState state)
        {
            Set(_gateway, "_current", new SessionSnapshot(state, state == SessionState.Joining ? SessionRole.Client : SessionRole.Host, "sala", 1));
            Task reentrant = null;
            int closing = 0, inactive = 0;
            Action<SessionSnapshot> listener = snapshot =>
            {
                if (snapshot.State == SessionState.Closing) { ++closing; reentrant = Leave(_gateway); }
                if (snapshot.State == SessionState.Inactive) ++inactive;
            };
            _gateway.GetType().GetEvent("SessionStateChanged").AddEventHandler(_gateway, listener);
            Task task = Leave(_gateway);
            Assert.That(task, Is.SameAs(reentrant));
            Assert.That(task.IsCompleted, Is.True);
            Assert.That(closing, Is.EqualTo(1)); Assert.That(inactive, Is.EqualTo(1));
            Assert.That(Get(_gateway, "_closeTask"), Is.Null);
            Set(_gateway, "_current", new SessionSnapshot(SessionState.Playing, SessionRole.Client, "otra", 2));
            Assert.That(Leave(_gateway).IsCompleted, Is.True);
            Assert.That(closing, Is.EqualTo(2)); Assert.That(inactive, Is.EqualTo(2));
        }

        [Test]
        public void LeaveDuringClosingWaitsForTheExistingShutdown()
        {
            var shutdown = new TaskCompletionSource<bool>();
            Set(_gateway, "_closeTask", shutdown.Task);
            Set(_gateway, "_current", new SessionSnapshot(SessionState.Closing, SessionRole.Client, "sala", 0));
            Assert.That(Leave(_gateway), Is.SameAs(shutdown.Task));
            Assert.That(Leave(_gateway).IsCompleted, Is.False);
            shutdown.SetResult(true);
            Set(_gateway, "_closeTask", null);
            Set(_gateway, "_current", new SessionSnapshot(SessionState.Inactive, SessionRole.None, "", 0));
        }

        [Test]
        public void StaleCloseCannotReleaseAnotherSessionsComposition()
        {
            Guid old = Guid.NewGuid(), current = Guid.NewGuid();
            Assert.That(NetworkSessionContext.TryAcquire(old), Is.True);
            NetworkSessionContext.Release(old);
            Assert.That(NetworkSessionContext.TryAcquire(current), Is.True);
            Set(_gateway, "_owner", old);
            Set(_gateway, "_current", new SessionSnapshot(SessionState.Playing, SessionRole.Host, "vieja", 1));
            try
            {
                Assert.That(Leave(_gateway).IsCompleted, Is.True);
                Assert.That(NetworkSessionContext.Owner, Is.EqualTo(current));
            }
            finally { NetworkSessionContext.Release(current); }
        }
        [Test]
        public void SessionLeasePreventsTwoOwnersAndRemainsUntilTheUniqueClose()
        {
            Guid owner = Guid.NewGuid();
            Assert.That(NetworkSessionContext.TryAcquire(owner), Is.True);
            Set(_gateway, "_owner", owner);
            Set(_gateway, "_current", new SessionSnapshot(SessionState.Playing, SessionRole.Host, "sala", 2));
            Assert.That(NetworkSessionContext.TryAcquire(Guid.NewGuid()), Is.False);
            Leave(_gateway);
            Assert.That(NetworkSessionContext.IsActive, Is.False);
        }

        [Test]
        public void DestinationDescriptorCannotRunSessionServicesOrReleaseTheLiveOwner()
        {
            Guid owner = Guid.NewGuid();
            var active = _gateway.GetType().GetProperty("Active");
            var descriptorRoot = new GameObject("Descriptor del nivel siguiente");
            Assert.That(NetworkSessionContext.TryAcquire(owner), Is.True);
            Set(_gateway, "_owner", owner);
            active.SetValue(null, _gateway);
            try
            {
                var descriptor = (Behaviour)descriptorRoot.AddComponent(NetType("FusionSessionGateway"));
                var menu = (Behaviour)descriptorRoot.AddComponent(NetType("SessionDebugMenu"));
                var latency = (Behaviour)descriptorRoot.AddComponent(NetType("NetLatencyReport"));
                var audio = (Behaviour)descriptorRoot.AddComponent(NetType("NetFeedbackAudio"));
                descriptor.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(descriptor, null);
                Assert.That(descriptor.enabled || menu.enabled || latency.enabled || audio.enabled, Is.False);
                Object.DestroyImmediate(descriptorRoot);
                Assert.That(active.GetValue(null), Is.SameAs(_gateway));
                Assert.That(NetworkSessionContext.Owner, Is.EqualTo(owner));
            }
            finally
            {
                if (descriptorRoot != null) Object.DestroyImmediate(descriptorRoot);
                active.SetValue(null, null);
                NetworkSessionContext.Release(owner);
            }
        }
    }
}
