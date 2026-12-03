using System;
using System.Linq;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignStoryViewTests
    {
        private GameObject _root;
        private HudPresenter _hud;
        private MissionBriefingView _briefing;
        private ActionMessageView _message;
        private TMPro.TMP_Text _text;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);

        [SetUp]
        public void SetUp()
        {
            CallStaticReset();
            _root = new GameObject("Historia por hitos");
            _hud = _root.AddComponent<HudPresenter>();
            _briefing = _root.AddComponent<MissionBriefingView>();
            _message = _root.AddComponent<ActionMessageView>();
            var textObject = new GameObject("Avisos", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            textObject.transform.SetParent(_root.transform);
            _text = textObject.GetComponent<TMPro.TextMeshProUGUI>();
            Set(_message, "_text", _text);
            Set(_hud, "_message", _message);
            _hud.Bind(() => 10d, 1f, 1f);
        }
        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static CampaignSnapshot Context(LevelId level, Guid run, ulong epoch = 1)
            => new CampaignSnapshot(CampaignState.Playing, new CampaignLevel(level, "Nivel", "Assets/Nivel.unity", false, true),
                default, run, epoch, 0, 0d, true);

        [Test]
        public void StoryWaitsForRealBriefingAndActionChannelAndRetainsEachResponse()
        {
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N1);
            _briefing.Bind(() => 0d, initial);
            _hud.BindStory(LevelId.N1, Guid.NewGuid(), _briefing, initial);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2));
            Call(_hud, "Render");
            Assert.That(_text.text, Is.Empty);
            _briefing.Unbind();
            _hud.ShowResult(new ActionResult(default, ActionReason.Cooldown, default, 1));
            Call(_hud, "Render");
            Assert.That(_text.text, Is.EqualTo("En recarga"));
            _message.Render(Time.unscaledTimeAsDouble + 100d);
            Call(_hud, "Render");
            Assert.That(_text.text, Is.EqualTo("Estabilizador A activo. La fractura oeste del laboratorio está contenida."));
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 3, 3));
            Call(_hud, "Render");
            Assert.That(_text.text, Does.StartWith("Estabilizador A"));
            _message.Render(Time.unscaledTimeAsDouble + 100d);
            Call(_hud, "Render");
            Assert.That(_text.text, Does.StartWith("Estabilizador B"));
        }

        [Test]
        public void WinningDuringBriefingShowsAllPendingConsequencesInTheExistingChannel()
        {
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N1);
            _briefing.Bind(() => 0d, initial);
            _hud.BindStory(LevelId.N1, Guid.NewGuid(), _briefing, initial);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 3, 2));
            _hud.ShowResult(new ActionResult(default, ActionReason.Cooldown, default, 1));
            var completed = CampaignStoryMilestoneTests.Mission(LevelId.N1, 3, 2).WithSession(3, true, 5d);
            _hud.SetMission(completed);
            _briefing.SetMission(completed);
            Call(_hud, "Render");
            Assert.That(_briefing.IsVisible, Is.False);
            Assert.That(_text.text, Does.Contain("Estabilizador A activo."));
            Assert.That(_text.text, Does.Contain("Estabilizador B activo."));
        }

        [TestCase(false), TestCase(true)]
        public void SameRunDoesNotRepeatBriefingOrStoryAfterRebindOrSceneReload(bool directScene)
        {
            Guid run = directScene ? Guid.Empty : Guid.NewGuid();
            // Aísla también el historial de escenas directas de otros ensayos.
            CallStaticReset();
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N1);
            _briefing.Bind(() => 0d, initial);
            _hud.BindStory(LevelId.N1, run, _briefing, initial);
            _briefing.Unbind();
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2));
            Call(_hud, "Render");
            Assert.That(_text.text, Does.StartWith("Estabilizador A"));
            _hud.Unbind();
            _hud.Bind(() => 10d, 1f, 1f);
            _briefing.Bind(() => 0d, initial);
            _hud.BindStory(LevelId.N1, run, _briefing, initial);
            Assert.That(_briefing.IsVisible, Is.False);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2));
            Call(_hud, "Render");
            Assert.That(_text.text, Is.Empty);
        }

        private static void CallStaticReset()
            => typeof(HudPresenter).GetMethod("ResetStoryHistory", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

        [Test]
        public void EpochChangeClearsVisibleStoryAndBriefingWithoutReplayingIt()
        {
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N3);
            _hud.BindStory(LevelId.N3, Guid.NewGuid(), _briefing, initial);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N3, 1, 2));
            Call(_hud, "Render");
            Assert.That(_message.IsVisible, Is.True);
            _hud.SetStoryNexus(CampaignStoryMilestoneTests.Nexus(epoch: 2));
            Assert.That(_message.IsVisible, Is.False);
            Assert.That(_text.text, Is.Empty);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N3, 0, 0, 2));
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N3, 1, 2, 2));
            Call(_hud, "Render");
            Assert.That(_text.text, Is.Empty);
        }

        [Test]
        public void FirstFusionEpochCanBeGreaterThanOneWithoutHidingTheNewLevelBriefing()
        {
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N2, epoch: 2);
            _briefing.Bind(() => 0d, initial);
            _hud.BindStory(LevelId.N2, Guid.NewGuid(), _briefing, initial);
            Assert.That(_briefing.IsVisible, Is.True, "La época de misión no identifica un reinicio de campaña.");
        }

        [Test]
        public void FusionWaitsForFirstAuthoritativeEpochBeforeBindingStory()
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetCampaignStoryAdapter, Fracture.Networking.Fusion", true);
            var adapter = Activator.CreateInstance(type);
            var present = type.GetMethod("Present");
            var context = Context(LevelId.N1, Guid.NewGuid());
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N1);
            _briefing.Bind(() => 0d, initial);
            present.Invoke(adapter, new object[] { _hud, _briefing, context, CampaignStoryMilestoneTests.Mission(LevelId.N1, epoch: 0), null });
            present.Invoke(adapter, new object[] { _hud, _briefing, context, initial, null });
            Assert.That(_briefing.IsVisible, Is.True);
            _briefing.Unbind();
            present.Invoke(adapter, new object[] { _hud, _briefing, context, CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2), null });
            Call(_hud, "Render");
            Assert.That(_text.text, Does.StartWith("Estabilizador A"));
        }

        [TestCase(false), TestCase(true)]
        public void ActionRejectionDoesNotEraseStoryAndOnlySurfacesIfStillFresh(bool fresh)
        {
            _message.ShowStory("Historia.", 0d);
            _message.Show(new ActionResult(default, ActionReason.Cooldown, default, 1), fresh ? 3.9d : 0.1d);
            Assert.That(_text.text, Is.EqualTo("Historia."));
            _message.Render(4.01d);
            Assert.That(_text.text, Is.EqualTo(fresh ? "En recarga" : string.Empty));
            _message.Render(100d);
            Assert.That(_text.text, Is.Empty);
        }

        [Test]
        public void DeviceNoticesResumeInterruptedStoryWithItsRemainingReadingTime()
        {
            _message.ShowStory("Historia.", 0d); // Cuatro segundos, uno leído.
            _message.ShowText("Pieza recogida", 1d);
            _message.ShowText("Ensamblado", 2d);
            _message.Render(4.49d);
            Assert.That(_text.text, Is.EqualTo("Ensamblado"));
            Assert.That(_message.IsDeviceVisible, Is.True);
            _message.Render(4.5d);
            Assert.That(_message.IsDeviceVisible, Is.False);
            Assert.That(_message.IsStoryVisible, Is.True);
            Assert.That(_text.text, Is.EqualTo("Historia."));
            _message.Render(7.49d);
            Assert.That(_text.text, Is.EqualTo("Historia."));
            _message.Render(7.51d);
            Assert.That(_message.IsVisible, Is.False);
            Assert.That(_text.text, Is.Empty);
        }

        [TestCase(false), TestCase(true)]
        public void DeviceNoticeDefersOnlyTheLatestRejectionWithItsOriginalExpiry(bool fresh)
        {
            _message.ShowText("Ensamblado", 0d);
            _message.Show(new ActionResult(default, ActionReason.Cooldown, default, 1), 0.1d);
            _message.Show(new ActionResult(default, ActionReason.NoTarget, default, 2), fresh ? 2.4d : 0.2d);
            _message.Show(new ActionResult(default, ActionReason.Accepted, default, 3), 2.41d);
            _message.Show(new ActionResult(default, ActionReason.DuplicateOrObsolete, default, 3), 2.42d);
            _message.Render(2.49d);
            Assert.That(_text.text, Is.EqualTo("Ensamblado"));
            _message.Render(2.5d);
            Assert.That(_text.text, Is.EqualTo(fresh ? "Sin objetivo" : string.Empty));
            _message.Render(3.61d);
            Assert.That(_message.IsVisible, Is.False, "El rechazo no reinicia su duración al salir de la espera.");
        }

        [TestCase(false), TestCase(true)]
        public void StoryGrantRejectionAndVictoryKeepDeviceReadingThenEveryStoryConsequence(bool storyAlreadyVisible)
        {
            var rules = DeviceTestData.Rules();
            ulong epoch = rules.Snapshot.Epoch;
            var initial = CampaignStoryMilestoneTests.Mission(LevelId.N1, epoch: epoch);
            _hud.SetDevice(rules.Snapshot);
            _hud.BindStory(LevelId.N1, Guid.NewGuid(), null, initial);
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2, epoch));
            if (storyAlreadyVisible) Call(_hud, "Render");
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002, 2);
            _hud.SetDevice(rules.Snapshot);
            Assert.That(_text.text, Is.EqualTo("Ensamblado"));
            _hud.ShowResult(new ActionResult(default, ActionReason.NoTarget, default, 1));
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 3, 3, epoch).WithSession(4, true, 5d));
            Call(_hud, "Render");
            Assert.That(_text.text, Is.EqualTo("Ensamblado"), "Ni el rechazo ni la victoria pueden sustituir el aviso.");
            Assert.That(_message.IsDeviceVisible, Is.True);

            // Avanza los vencimientos sin esperas ni depender del reloj de EditMode.
            Set(_message, "_deferredAt", Time.unscaledTimeAsDouble - 100d);
            ExpireMessage();
            Assert.That(_text.text, Does.Contain("Estabilizador A activo."));
            if (storyAlreadyVisible)
            {
                Assert.That(_text.text, Does.Not.Contain("Estabilizador B activo."));
                ExpireMessage();
            }
            Assert.That(_text.text, Does.Contain("Estabilizador B activo."));
            ExpireMessage();
            Assert.That(_text.text, Is.Empty, "No se repite la historia ni reaparece el rechazo caducado.");
        }

        [TestCase("mission"), TestCase("receiver"), TestCase("nexus"), TestCase("device"), TestCase("unbind")]
        public void EpochChangeOrUnbindDiscardsTheStorySuspendedByDevice(string reset)
        {
            var rules = DeviceTestData.Rules();
            ulong epoch = rules.Snapshot.Epoch;
            _hud.SetDevice(rules.Snapshot);
            _hud.BindStory(LevelId.N1, Guid.NewGuid(), null,
                CampaignStoryMilestoneTests.Mission(LevelId.N1, epoch: epoch));
            _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, 1, 2, epoch));
            Call(_hud, "Render");
            Assert.That(_text.text, Does.StartWith("Estabilizador A"));
            DeviceTestData.Collect(rules, 1001);
            _hud.SetDevice(rules.Snapshot);
            Assert.That(_text.text, Is.EqualTo("A instalado: Empuje (1)"));
            switch (reset)
            {
                case "mission": _hud.SetMission(CampaignStoryMilestoneTests.Mission(LevelId.N1, epoch: epoch + 1)); break;
                case "receiver": _hud.SetStoryReceiver(epoch + 1, false); break;
                case "nexus": _hud.SetStoryNexus(CampaignStoryMilestoneTests.Nexus(epoch: epoch + 1)); break;
                case "device": rules.RestartLevel(epoch + 1); _hud.SetDevice(rules.Snapshot); break;
                default: _hud.Unbind(); break;
            }
            ExpireMessage();
            Assert.That(_text.text, Is.Empty);
            Assert.That(_message.IsVisible, Is.False);
        }

        private void ExpireMessage()
        {
            Set(_message, "_shownAt", Time.unscaledTimeAsDouble - 100d);
            Call(_hud, "Render");
        }

        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void OfflineCompositionAndFusionAdapterUseTheSameExistingMessageView(LevelId level)
        {
            var initial = CampaignStoryMilestoneTests.Mission(level);
            var advanced = CampaignStoryMilestoneTests.Mission(level, 1, 2);
            Set(_briefing, "_storyLevel", level);
            var director = _root.AddComponent<MissionDirector>();
            var objectives = level == LevelId.N3 ? new MissionObjectives(CampaignStoryMilestoneTests.Definitions())
                : new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 0f);
            Set(director, "_objectives", objectives);
            var offlineType = Type.GetType("Fracture.Offline.OfflineCampaignStoryAdapter, Fracture.Offline", true);
            var offline = (IDisposable)Activator.CreateInstance(offlineType, _hud, _briefing, director, null, _root.scene);
            var compositionObject = new GameObject("Composición Offline");
            compositionObject.transform.SetParent(_root.transform);
            compositionObject.SetActive(false);
            var composition = compositionObject.AddComponent(Type.GetType("Fracture.Offline.OfflineHudComposition, Fracture.Offline", true));
            Set(composition, "_hud", _hud);
            try
            {
                Call(composition, "OnMission", advanced);
                Call(_hud, "Render");
                string offlineText = _text.text;
                Assert.That(offlineText, Is.Not.Empty);
                offline.Dispose();
                _hud.Unbind();
                _hud.Bind(() => 10d, 1f, 1f);
                var fusionType = Type.GetType("Fracture.Networking.FusionAdapter.NetCampaignStoryAdapter, Fracture.Networking.Fusion", true);
                var fusion = Activator.CreateInstance(fusionType);
                var present = fusionType.GetMethod("Present");
                var context = Context(level, Guid.NewGuid());
                present.Invoke(fusion, new object[] { _hud, _briefing, context, initial, null });
                Assert.That(_text.text, Is.Empty);
                present.Invoke(fusion, new object[] { _hud, _briefing, context, advanced, null });
                Call(_hud, "Render");
                Assert.That(_text.text, Is.EqualTo(offlineText));
                _message.Clear();
                present.Invoke(fusion, new object[] { _hud, _briefing, context, advanced, null });
                Call(_hud, "Render");
                Assert.That(_text.text, Is.Empty);
            }
            finally { offline.Dispose(); }
        }

        [TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void FusionLateJoinAndContinueDirectToLevelNeverAnnounceHistoricalMilestones(LevelId level)
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetCampaignStoryAdapter, Fracture.Networking.Fusion", true);
            var adapter = Activator.CreateInstance(type);
            var context = Context(level, Guid.NewGuid());
            var current = CampaignStoryMilestoneTests.Mission(level, 3, 2);
            type.GetMethod("Present").Invoke(adapter, new object[] { _hud, _briefing, context, current, null });
            Call(_hud, "Render");
            Assert.That(_text.text, Is.Empty);
            Assert.That(_briefing.IsVisible, Is.False);
            type.GetMethod("Unbind").Invoke(adapter, null);
            context = Context(level, context.RunId, 2);
            type.GetMethod("Present").Invoke(adapter, new object[] { _hud, _briefing, context, CampaignStoryMilestoneTests.Mission(level), null });
            type.GetMethod("Present").Invoke(adapter, new object[] { _hud, _briefing, context, current, null });
            Call(_hud, "Render");
            Assert.That(_text.text, Is.Empty);
        }

        [Test]
        public void NetworkNexusRoundTripPreservesStoryTransitions()
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetNexusSnapshot, Fracture.Networking.Fusion", true);
            var story = new CampaignStoryPresentation(LevelId.N3);
            foreach (var snapshot in new[] { CampaignStoryMilestoneTests.Nexus(), CampaignStoryMilestoneTests.Nexus(true, false, version: 2) })
            {
                object network = type.GetMethod("From").Invoke(null, new object[] { snapshot });
                story.ObserveNexus((NexusSnapshot)type.GetMethod("ToSnapshot").Invoke(network, null));
            }
            Assert.That(CampaignStoryMilestoneTests.Drain(story), Is.EqualTo(new[] { "Rejilla oeste sellada. NEXUS pierde una vía de refrigeración." }));
        }

        [TestCase(LevelId.N1, "Assets/_SO/Missions/MissionData_Default.asset")]
        [TestCase(LevelId.N2, "Assets/_SO/Missions/MissionData_Default.asset")]
        [TestCase(LevelId.N3, "Assets/_SO/Missions/MissionData_N3.asset")]
        public void TableCoversEveryObjectiveInTheShippedMissionData(LevelId level, string path)
        {
            var data = AssetDatabase.LoadAssetAtPath<MissionData>(path);
            Assert.That(data, Is.Not.Null);
            var ids = data.UsesCollection ? data.Milestones.Select(item => item.Id.Value).ToArray()
                : new[] { data.FirstObjective.Value, data.SecondObjective.Value };
            Assert.That(CampaignStoryTable.Records.Where(row => row.Level == level && row.Trigger == StoryTrigger.Objective)
                .Select(row => row.Objective).Distinct(), Is.EquivalentTo(ids));
        }
    }
}
