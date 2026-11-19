using System;
using System.Reflection;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class ModeCompositionSelectorTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _selectorObject, _offline, _network;
        private Behaviour _selector;

        // Igual que OfflineCompositionTests: sin añadir referencias a Fracture.Offline o Fusion en el asmdef.
        private static Type SelectorType => Type.GetType("Fracture.Offline.ModeCompositionSelector, Fracture.Offline", true);
        private void Set(string field, GameObject value) => SelectorType.GetField(field, PrivateInstance).SetValue(_selector, value);
        private void Apply(CompositionMode mode) => SelectorType.GetMethod("Apply").Invoke(_selector, new object[] { mode });
        private void Awake() => SelectorType.GetMethod("Awake", PrivateInstance).Invoke(_selector, null);
        private object ActiveMode => SelectorType.GetProperty("ActiveMode").GetValue(_selector);

        [SetUp]
        public void SetUp()
        {
            SessionLaunch.Set(SessionRole.None, null);
            _selectorObject = new GameObject("Selector_Modo");
            _selectorObject.SetActive(false);
            _selector = (Behaviour)_selectorObject.AddComponent(SelectorType);
            _offline = new GameObject("Composicion_Offline");
            _network = new GameObject("Composicion_Red");
            _offline.SetActive(false);
            _network.SetActive(false);
            Set("_offlineRoot", _offline);
            Set("_networkRoot", _network);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_selectorObject);
            Object.DestroyImmediate(_offline);
            Object.DestroyImmediate(_network);
            SessionLaunch.Set(SessionRole.None, null);
        }

        private void AssertOnly(CompositionMode mode)
        {
            Assert.That(_offline.activeSelf, Is.EqualTo(mode == CompositionMode.Offline));
            Assert.That(_network.activeSelf, Is.EqualTo(mode == CompositionMode.Network));
            Assert.That(_offline.activeSelf && _network.activeSelf, Is.False);
            Assert.That(ActiveMode, Is.EqualTo(mode));
        }

        [TestCase(CompositionMode.Offline)]
        [TestCase(CompositionMode.Network)]
        public void ApplyingAndSwitchingModeKeepsOnlyChosenRootActive(CompositionMode first)
        {
            Assert.That(ActiveMode, Is.Null);
            Apply(first);
            AssertOnly(first);
            CompositionMode second = first == CompositionMode.Offline ? CompositionMode.Network : CompositionMode.Offline;
            Apply(second);
            AssertOnly(second);
            Apply(first);
            Apply(first);
            AssertOnly(first);
        }

        [TestCase(CompositionMode.Offline)]
        [TestCase(CompositionMode.Network)]
        public void ApplyingModeCorrectsTwoAlreadyActiveRoots(CompositionMode mode)
        {
            _offline.SetActive(true);
            _network.SetActive(true);
            Apply(mode);
            AssertOnly(mode);
        }

        [TestCase(CompositionMode.Offline)]
        [TestCase(CompositionMode.Network)]
        public void MissingChosenRootDeactivatesAvailableRoot(CompositionMode mode)
        {
            Apply(mode == CompositionMode.Offline ? CompositionMode.Network : CompositionMode.Offline);
            Set(mode == CompositionMode.Offline ? "_offlineRoot" : "_networkRoot", null);
            LogAssert.Expect(LogType.Error, $"[Modo] Falta la raíz elegida: {mode}.");
            Apply(mode);
            Assert.That(_offline.activeSelf || _network.activeSelf, Is.False);
            Assert.That(ActiveMode, Is.Null);
        }

        [Test]
        public void MissingBothRootsDoesNotActivateAnything()
        {
            Set("_offlineRoot", null);
            Set("_networkRoot", null);
            LogAssert.Expect(LogType.Error, "[Modo] Falta la raíz elegida: Offline.");
            Apply(CompositionMode.Offline);
            Assert.That(_offline.activeSelf || _network.activeSelf, Is.False);
            Assert.That(ActiveMode, Is.Null);
        }

        [TestCase(CompositionMode.Offline)]
        [TestCase(CompositionMode.Network)]
        public void IdenticalRootsAreDeactivated(CompositionMode mode)
        {
            Set("_networkRoot", _offline);
            _offline.SetActive(true);
            LogAssert.Expect(LogType.Error, "[Modo] Las raíces Offline y Network deben ser objetos distintos.");
            Apply(mode);
            Assert.That(_offline.activeSelf || _network.activeSelf, Is.False);
            Assert.That(ActiveMode, Is.Null);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void AwakeWarnsAboutIncorrectlySavedActiveRoots(bool offlineActive, bool networkActive)
        {
            _offline.SetActive(offlineActive);
            _network.SetActive(networkActive);
            LogAssert.Expect(LogType.Warning,
                "[Modo] Las composiciones deben guardarse inactivas; se corregirá el estado al seleccionar el modo.");
            Awake();
            AssertOnly(CompositionMode.Offline);
        }

        [TestCase(SessionRole.Host)]
        [TestCase(SessionRole.Client)]
        public void AwakeSelectsNetworkWithoutConsumingMenuRequest(SessionRole role)
        {
            SessionLaunch.Set(role, "sala");
            Awake();
            AssertOnly(CompositionMode.Network);
            Assert.That(SessionLaunch.TryConsume(out SessionRole consumed, out string room), Is.True);
            Assert.That(consumed, Is.EqualTo(role));
            Assert.That(room, Is.EqualTo("sala"));
        }

        [Test]
        public void AwakeWithoutRequestSelectsOffline()
        {
            Awake();
            AssertOnly(CompositionMode.Offline);
        }

        [Test]
        public void LiveSessionSelectsNetworkAfterTheMenuRequestWasConsumed()
        {
            Guid owner = Guid.NewGuid();
            Assert.That(NetworkSessionContext.TryAcquire(owner), Is.True);
            try { Awake(); AssertOnly(CompositionMode.Network); Assert.That(SessionLaunch.HasPending, Is.False); }
            finally { NetworkSessionContext.Release(owner); }
        }
        [Test]
        public void ClosedSessionAllowsOfflineAgainInTheSameProcess()
        {
            Guid owner = Guid.NewGuid(); NetworkSessionContext.TryAcquire(owner);
            NetworkSessionContext.Release(owner);
            Awake(); AssertOnly(CompositionMode.Offline);
        }

        [Test]
        public void SelectorRunsAfterCommonObjectsSoNavMeshExistsFirst()
            => Assert.That(SelectorType.GetCustomAttribute<DefaultExecutionOrder>().order, Is.EqualTo(32000));
    }
}
