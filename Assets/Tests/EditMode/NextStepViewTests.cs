using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NextStepViewTests
    {
        private GameObject _root;
        private NextStepView _view;
        private TextMeshProUGUI _label;
        private HudPresenter _hud;
        private MagnetismHudView _magnetism;
        private NexusEncounter _nexus;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private void Call(string method) => typeof(NextStepView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_view, null);
        // EditMode no garantiza los mensajes de ciclo de vida de un MonoBehaviour sin ExecuteAlways.
        private void EnableView()
        { _root.SetActive(true); _view.enabled = true; Call("OnDisable"); Call("OnEnable"); }
        private void DisableView() { _view.enabled = false; Call("OnDisable"); }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Siguiente paso F5-10.g"); _root.SetActive(false);
            var label = new GameObject("Texto", typeof(RectTransform)); label.transform.SetParent(_root.transform, false);
            _label = label.AddComponent<TextMeshProUGUI>();
            _view = _root.AddComponent<NextStepView>(); Set(_view, "_text", _label);
            _hud = _root.AddComponent<HudPresenter>(); Set(_hud, "_nextStep", _view);
            _magnetism = _root.AddComponent<MagnetismHudView>(); Set(_magnetism, "_nextStep", _view);
            _nexus = _root.AddComponent<NexusEncounter>(); Set(_view, "_nexusSource", _nexus);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(_root);

        private static MissionSnapshot Mission(ulong epoch = 1) => new MissionSnapshot(
            new ObjectiveSnapshot(new ObjectiveId(1), true, 1), new ObjectiveSnapshot(new ObjectiveId(2), false, 0), 1, epoch: epoch);

        [TestCase(true), TestCase(false)]
        public void LateMissionAndMechanismSnapshotsWorkInEitherBindingOrder(bool mechanismFirst)
        {
            Set(_view, "_level", GuidanceLevel.N2); EnableView();
            _magnetism.SetAvailable(true);
            if (!mechanismFirst) _hud.SetMission(Mission());
            _magnetism.SetState(new MagnetismState(0, 1, 3, 4));
            if (mechanismFirst) _hud.SetMission(Mission());
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N2);
            Assert.That(_label.text, Is.EqualTo(texts.Second));
            _magnetism.SetState(new MagnetismState(0, 0, 3, 0));
            Assert.That(_label.text, Is.EqualTo(texts.OpenMechanism));
            _magnetism.SetAvailable(false);
            Assert.That(_label.text, Is.EqualTo(texts.SecondWithoutMechanism));
            _hud.Unbind(); Assert.That(_label.text, Is.Empty);
        }

        [Test]
        public void HidingViewKeepsIncomingSnapshotsAndRestoresLatestText()
        {
            EnableView(); _hud.SetMission(Mission());
            DisableView(); Assert.That(_label.text, Is.Empty);
            _hud.SetMission(new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), true, 1),
                new ObjectiveSnapshot(new ObjectiveId(2), true, 1), 2));
            EnableView();
            Assert.That(_label.text, Is.EqualTo(NextStepTexts.ForLevel(GuidanceLevel.N1).Exit));
        }

        [Test]
        public void NexusBindsExistingSnapshotThenEventsAndUnsubscribesWhenHidden()
        {
            Set(_view, "_level", GuidanceLevel.N3);
            var snapshot = new NexusSnapshot
                { Epoch = 1, Tick = 1, Version = 1, Phase = NexusPhase.Transition, WestSealed = true, EastSealed = true };
            Assert.That(_nexus.Present(snapshot), Is.True);
            EnableView(); _hud.SetMission(Mission());
            var texts = NextStepTexts.ForLevel(GuidanceLevel.N3);
            Assert.That(_label.text, Is.EqualTo(texts.NexusTransition));
            snapshot.Version++; snapshot.Tick++; snapshot.Phase = NexusPhase.F2;
            Assert.That(_nexus.Present(snapshot), Is.True);
            Assert.That(_label.text, Is.EqualTo(texts.NexusImpact));
            DisableView();
            snapshot.Version++; snapshot.Tick++; snapshot.Phase = NexusPhase.Stopped; snapshot.Impacts = 2;
            Assert.That(_nexus.Present(snapshot), Is.True);
            Assert.That(_label.text, Is.Empty);
            EnableView();
            Assert.That(_label.text, Is.EqualTo(texts.AwaitConfirmation));
        }

        [TestCase(GuidanceLevel.N1, LevelId.N1)] [TestCase(GuidanceLevel.N2, LevelId.N2)]
        public void HudDeviceEventsRefreshEncounterHintsAndHidingPreservesTheLatestPhase(GuidanceLevel level, LevelId deviceLevel)
        {
            Set(_view, "_level", level);
            var texts = NextStepTexts.ForLevel(level); texts.EncounterHint = null; // Escena guardada antes del campo nuevo.
            texts.DeviceReturn = null;
            Set(_view, level == GuidanceLevel.N1 ? "_n1" : "_n2", texts);
            EnableView();
            var rules = DeviceTestData.Rules(deviceLevel);
            _hud.SetDevice(rules.Snapshot);
            _hud.SetMission(new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), level == GuidanceLevel.N2, 0),
                new ObjectiveSnapshot(new ObjectiveId(2), false, 0), 1));
            _view.SetMechanism(new MagnetismState(0, 0, 3, 0));
            Assert.That(_label.text, Does.Contain("Recoge"));
            if (level == GuidanceLevel.N1)
                Assert.That(_label.text, Does.Contain("vuelve por el paso sur"));
            if (deviceLevel == LevelId.N1) { DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002); }
            else DeviceTestData.Collect(rules, 2001);
            _hud.SetDevice(rules.Snapshot);
            Assert.That(_label.text, Does.Contain(NextStepTexts.ForLevel(level).EncounterHint));
            DisableView();
            if (level == GuidanceLevel.N1) _hud.SetMission(Mission());
            else _view.SetMechanism(new MagnetismState(0, 0, 3, 4));
            EnableView(); Assert.That(_label.text, Is.EqualTo(texts.Second));
            _hud.Unbind(); Assert.That(_label.text, Is.Empty);
        }
    }
}
