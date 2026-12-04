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
            public int Writes;
            public byte[] Read(string key) => Bytes.TryGetValue(key, out var b) ? b : null;
            public void WriteAtomic(string key, byte[] bytes) { ++Writes; Bytes[key] = bytes; }
        }
        private sealed class ArchivingSlots : ICampaignSaveSlotStorage, ICampaignSaveSlotArchive
        {
            public Dictionary<string, byte[]> Bytes = new Dictionary<string, byte[]>();
            public Dictionary<string, byte[]> Archived = new Dictionary<string, byte[]>();
            public byte[] Read(string key) => Bytes.TryGetValue(key, out var b) ? b : null;
            public void WriteAtomic(string key, byte[] bytes) { Bytes[key] = bytes; }
            public void Archive(string key) { if (Bytes.TryGetValue(key, out var b)) { Archived[key] = b; Bytes.Remove(key); } }
        }
        [Test] public void InvalidSaveCanBeArchivedWithoutDeletionAndThenNewGameIsAllowed()
        {
            var slots = new ArchivingSlots(); var bad = new byte[] { 7, 8 };
            slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"] = bad;
            var store = new CampaignSaveStore(slots, new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, true);
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.CanStartNew, Is.False); Assert.That(menu.CanDiscardInvalid, Is.True);
            Assert.That(menu.TryDiscardInvalid(), Is.True);
            Assert.That(slots.Archived[CampaignSaveStore.DefaultPrefix + "0"], Is.SameAs(bad));
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Missing));
            Assert.That(menu.CanDiscardInvalid, Is.False); Assert.That(menu.CanStartNew, Is.True);
        }
        [Test] public void ValidOrMissingSaveIsNeverArchivedAndStorageWithoutArchiveCannotDiscard()
        {
            var slots = new ArchivingSlots();
            var store = new CampaignSaveStore(slots, new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, true);
            Assert.That(store.TryDiscardInvalid(out _), Is.False);
            store.TrySave(CampaignSaveTestData.Document(lives: 2), out _);
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.CanDiscardInvalid, Is.False); Assert.That(store.TryDiscardInvalid(out _), Is.False);
            Assert.That(slots.Archived, Is.Empty);
            var plain = new Slots(); plain.Bytes[CampaignSaveStore.DefaultPrefix + "0"] = new byte[] { 7, 8 };
            var plainStore = Store(plain);
            Assert.That(plainStore.CanArchive, Is.False);
            Assert.That(new CampaignMenuPresentation(new Catalog(), new Loader(), plainStore.Load(), plainStore).CanDiscardInvalid, Is.False);
        }
        private sealed class FailingSecondArchive : ICampaignSaveSlotStorage, ICampaignSaveSlotArchive
        {
            public Dictionary<string, byte[]> Bytes = new Dictionary<string, byte[]>();
            public byte[] Read(string key) => Bytes.TryGetValue(key, out var b) ? b : null;
            public void WriteAtomic(string key, byte[] bytes) { Bytes[key] = bytes; }
            public void Archive(string key)
            {
                if (key.EndsWith("1")) throw new System.IO.IOException("fallo simulado");
                Bytes.Remove(key);
            }
        }
        [Test] public void PartialArchiveFailureRereadsStoreSoMenuReflectsRemainingValidSave()
        {
            var slots = new FailingSecondArchive(); var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            var a = new ArchivingSlots(); var sa = new CampaignSaveStore(a, rules.Validate, true);
            sa.TrySave(CampaignSaveTestData.Document(lives: 2), out _);
            var b = new ArchivingSlots(); var sb = new CampaignSaveStore(b, rules.Validate, true);
            sb.TrySave(CampaignSaveTestData.Document(lives: 1), out _);
            // Dos registros válidos distintos con la misma revisión: el almacén los declara ambiguos (Corrupt).
            slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"] = a.Bytes[CampaignSaveStore.DefaultPrefix + "0"];
            slots.Bytes[CampaignSaveStore.DefaultPrefix + "1"] = b.Bytes[CampaignSaveStore.DefaultPrefix + "0"];
            var store = new CampaignSaveStore(slots, rules.Validate, true);
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.TryDiscardInvalid(), Is.False);
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(menu.CanDiscardInvalid, Is.False); Assert.That(menu.CanStartNew, Is.True); Assert.That(menu.CanContinue, Is.True);
        }
        [Test] public void ReadOnlyStoreCannotDiscard()
        {
            var slots = new ArchivingSlots(); slots.Bytes[CampaignSaveStore.DefaultPrefix + "0"] = new byte[] { 7, 8 };
            var store = new CampaignSaveStore(slots, new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, false);
            Assert.That(store.TryDiscardInvalid(out _), Is.False); Assert.That(slots.Archived, Is.Empty);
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
        [TestCase(false), TestCase(true)]
        public void V1ImportWritesOnlyWhenContinuingTheLocalOrHostedCampaign(bool join)
        {
            var slots = new Slots(); var store = Store(slots);
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.TryImportV1("1|campaign|N2", CampaignSaveTestData.RunGuid, "import", out var candidate, out _), Is.True);
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), CampaignSaveLoadResult.PreviewImport(candidate), store, candidate);
            Assert.That(slots.Writes, Is.Zero);
            Assert.That(join ? menu.TryJoin("sala") : menu.TryHost("sala", true), Is.True);
            Assert.That(slots.Writes, Is.EqualTo(join ? 0 : 1));
            Assert.That(store.Load().Status, Is.EqualTo(join ? CampaignSaveReadStatus.Missing : CampaignSaveReadStatus.Valid));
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
        [Test] public void MenuWaitsForPreviousLivesWriteAndContinuesWithItsDurableCounter()
        {
            var store = Store(new Slots()); store.TrySave(CampaignSaveTestData.Document(), out _);
            var queue = new CampaignSaveQueue(store);
            queue.Enqueue(CampaignSaveTestData.Document(revision: 2, lives: 1));
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), store.Load(), store);
            Assert.That(menu.CanContinue, Is.False); Assert.That(menu.CanStartNew, Is.False);
            Assert.That(menu.CanJoin, Is.True); Assert.That(menu.TryContinue(), Is.False);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (CampaignSaveQueue.HasPendingWrites && clock.ElapsedMilliseconds < 3000)
            { CampaignSaveQueue.PumpAll(); System.Threading.Thread.Yield(); }
            Assert.That(CampaignSaveQueue.HasPendingWrites, Is.False);
            Assert.That(menu.TryContinue(), Is.True);
            Assert.That(CampaignSaveLaunch.Resume.Run.Lives, Is.EqualTo(1));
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
        [Test] public void TransitionAfterRestoreNeverReusesTheRestoredActionEpoch()
        {
            var initial = new CampaignLaunchContext(Guid.NewGuid(), "campaign", LevelId.N2, 2);
            var flow = new CampaignFlow(new Catalog(), initial); flow.ObserveWorldEpoch(3);
            flow.Step(new SimulationStep(1, 1, 1), true, false, _ => true);
            flow.Step(new SimulationStep(6, 1, 6), true, false, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var request), Is.True);
            Assert.That(request.Arrival.Epoch, Is.EqualTo(4));
            Assert.That(flow.Snapshot.Epoch, Is.EqualTo(2)); // La llegada actual conserva su identidad.
            var type = Type.GetType("Fracture.Networking.FusionAdapter.CampaignLoadCycle, Fracture.Networking.Fusion", true);
            var cycle = Activator.CreateInstance(type, initial);
            type.GetMethod("ObserveWorldEpoch").Invoke(cycle, new object[] { 3UL });
            Assert.That((bool)type.GetMethod("Begin").Invoke(cycle, new object[] { request }), Is.True);
        }
        [Test] public void LegacyMenuStillWritesV1ByArrivalAndCreatesTheOriginalContinueLabel()
        {
            var menu = new CampaignMenuPresentation(new Catalog(), new Loader(), LevelId.N2, true);
            Assert.That(menu.ContinueLabel, Is.EqualTo("Continuar - Nivel 2")); Assert.That(menu.TryContinue(), Is.True);
            Assert.That(CampaignLaunch.Pending.WritesProgress, Is.True); Assert.That(CampaignSaveLaunch.Store, Is.Null);
        }
    }
}
