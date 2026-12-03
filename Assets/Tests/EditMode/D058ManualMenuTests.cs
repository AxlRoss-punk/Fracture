using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058ManualMenuTests
    {
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "campaign";
            public bool IsValid => true;
            public int Count => 3;
            public float VictoryCountdownSeconds => 5;
            public RestartDuringCountdown RestartDuringCountdown => RestartDuringCountdown.RestartsLevel;
            public CampaignLevel GetLevel(int i) => new CampaignLevel((LevelId)(i + 1), "N" + (i + 1), "N" + (i + 1), i == 2, true);
            public int IndexOf(LevelId id) => (int)id - 1;
        }
        private sealed class Loader : ICampaignSceneLoader
        {
            public string Loaded; public Action<bool> Completed;
            public bool CanLoad(string path) => true;
            public void Load(string path, Action<bool> completed) { Loaded = path; Completed = completed; }
        }
        private sealed class Slots : ICampaignSaveSlotStorage
        {
            public Dictionary<string, byte[]> Bytes = new Dictionary<string, byte[]>();
            public byte[] Read(string key) => Bytes.TryGetValue(key, out var b) ? b : null;
            public void WriteAtomic(string key, byte[] bytes) => Bytes[key] = bytes;
        }
        [TearDown] public void Clear() { CampaignSaveLaunch.Clear(); CampaignLaunch.Clear(); SessionLaunch.Set(SessionRole.None, null); }
        private static CampaignSaveStore Store(Slots slots) => new CampaignSaveStore(slots,
            new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, true);
        [Test] public void ContinueKeepsOriginalRunAndEntersStationLevelWithoutV1ArrivalWrites()
        {
            var store = Store(new Slots()); store.TrySave(CampaignSaveTestData.Document(lives: 2), out _);
            var loader = new Loader(); var menu = new CampaignMenuPresentation(new Catalog(), loader, store.Load(), store);
            Assert.That(menu.HostContinueLabel, Is.EqualTo("Continuar campaña del anfitrión"));
            Assert.That(menu.TryContinue(), Is.True); Assert.That(loader.Loaded, Is.EqualTo("N2"));
            Assert.That(CampaignLaunch.Pending.RunId, Is.EqualTo(CampaignSaveTestData.RunGuid));
            Assert.That(CampaignLaunch.Pending.WritesProgress, Is.False); Assert.That(CampaignSaveLaunch.Resume.Run.Lives, Is.EqualTo(2));
        }
        [Test] public void JoinNeverCarriesOrWritesTheClientsSavedCampaign()
        {
            var slots = new Slots(); var store = Store(slots); store.TrySave(CampaignSaveTestData.Document(), out _);
            var before = slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"];
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.TryJoin("sala"), Is.True); Assert.That(CampaignSaveLaunch.Store, Is.Null);
            Assert.That(CampaignSaveLaunch.Resume, Is.Null); Assert.That(slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"], Is.SameAs(before));
        }
        [Test] public void CorruptLocalSaveDisablesLocalLaunchButAllowsJoiningHost()
        {
            var slots = new Slots(); slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"] = new byte[] { 7, 8 };
            var store = Store(slots); var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.CanStartNew, Is.False); Assert.That(menu.CanContinue, Is.False); Assert.That(menu.TryJoin("sala"), Is.True);
        }
        [Test] public void GameOverCannotContinueButExplicitNewGameStartsN1WithNewIdentity()
        {
            var store = Store(new Slots()); store.TrySave(CampaignSaveTestData.Document(lives: 0), out _);
            var loader = new Loader(); var menu = new CampaignMenuPresentation(new Catalog(), loader, store.Load(), store);
            Assert.That(menu.CanContinue, Is.False); Assert.That(menu.TryStartNew(), Is.True);
            Assert.That(loader.Loaded, Is.EqualTo("N1")); Assert.That(CampaignLaunch.Pending.RunId, Is.Not.EqualTo(CampaignSaveTestData.RunGuid));
            Assert.That(CampaignSaveLaunch.Resume, Is.Null);
        }
        [Test] public void FailedLoadClearsStationPayloadAndCanRetry()
        {
            var store = Store(new Slots()); store.TrySave(CampaignSaveTestData.Document(), out _);
            var loader = new Loader(); var menu = new CampaignMenuPresentation(new Catalog(), loader, store.Load(), store);
            menu.TryContinue(); loader.Completed(false);
            Assert.That(CampaignSaveLaunch.Resume, Is.Null); Assert.That(CampaignLaunch.Pending.IsValid, Is.False);
            Assert.That(menu.CanContinue, Is.True);
        }
        [TestCase(false), TestCase(true)]
        public void StationAndGameOverLoadsUseExistingCycleWithExplicitEpochJump(bool gameOver)
        {
            var initial = new CampaignLaunchContext(Guid.NewGuid(), "campaign", LevelId.N2, 2);
            var flow = new CampaignFlow(new Catalog(), initial);
            Assert.That(flow.RequestStationLoad(gameOver ? LevelId.N1 : LevelId.N2, 40, _ => true, newRun: gameOver), Is.True);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var request), Is.True);
            Assert.That(request.Arrival.WritesProgress, Is.False); Assert.That(request.Arrival.RequireRetryRelease, Is.True);
            Assert.That(request.Arrival.RunId == initial.RunId, Is.EqualTo(!gameOver));
            var type = Type.GetType("Fracture.Networking.FusionAdapter.CampaignLoadCycle, Fracture.Networking.Fusion", true);
            var cycle = Activator.CreateInstance(type, initial);
            Assert.That((bool)type.GetMethod("Begin").Invoke(cycle, new object[] { request }), Is.True);
            Assert.That((bool)type.GetMethod("Begin").Invoke(cycle, new object[] { request }), Is.False);
            Assert.That(type.GetProperty("Current").GetValue(cycle), Is.EqualTo(initial));
        }
        [Test] public void LegacyLoadCycleStillRejectsAnUnmarkedEpochJump()
        {
            var initial = new CampaignLaunchContext(Guid.NewGuid(), "campaign", LevelId.N1);
            var request = new CampaignLoadRequest(new Catalog().GetLevel(1),
                new CampaignLaunchContext(initial.RunId, "campaign", LevelId.N2, 40, 1));
            var type = Type.GetType("Fracture.Networking.FusionAdapter.CampaignLoadCycle, Fracture.Networking.Fusion", true);
            var cycle = Activator.CreateInstance(type, initial);
            Assert.That((bool)type.GetMethod("Begin").Invoke(cycle, new object[] { request }), Is.False);
        }
    }
}
