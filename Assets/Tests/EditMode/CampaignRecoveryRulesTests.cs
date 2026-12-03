using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignRecoveryRulesTests
    {
        private static CampaignRunSnapshot Run(int lives = 3, CampaignRecoveryPhase phase = CampaignRecoveryPhase.Playing)
            => new CampaignRunSnapshot(1, 1, 1, lives, phase);
        private static CampaignSaveSession Session(int lives = 3)
        {
            var session = new CampaignSaveSession(new CampaignSaveRules(CampaignSaveTestData.Content()), CampaignSaveTestData.RunGuid, 1, 0);
            session.SetInitialStation(CampaignSaveTestData.Document(lives: lives));
            session.SetLevelEntry(CampaignSaveTestData.Document(station: 20, hostEnergy: 33).Station);
            return session;
        }
        [TestCase(1), TestCase(2)] public void AllDownedConsumeOneLifeRegardlessOfTeamSize(int count)
        {
            var r = new CampaignRecoveryRules(5); var states = new PlayerLifeState[count];
            for (int i = 0; i < count; ++i) states[i] = PlayerLifeState.Downed;
            Assert.That(r.Decide(Run(), states, false, false, 0, out var next), Is.True);
            Assert.That(next.Lives, Is.EqualTo(2)); Assert.That(next.Recovery, Is.EqualTo(CampaignRecoveryPhase.Preparing));
            Assert.That(r.Decide(next, states, false, false, 1, out _), Is.False);
        }
        [Test] public void CollectiveDecisionPrecedesAnExpiredIndividualRespawn()
        {
            var first = new PlayerLife(new PlayerId(1), 1.5f, 3); var second = new PlayerLife(new PlayerId(2), 1.5f, 3);
            first.TryDown(PlayerDownedCause.Fall, new SimulationStep(1, .02f, 0));
            second.TryDown(PlayerDownedCause.Fall, new SimulationStep(2, .02f, 1.5));
            Assert.That(first.CanRespawn(new SimulationStep(2, .02f, 1.5)), Is.True);
            Assert.That(new CampaignRecoveryRules(5).Decide(Run(), new[] { first.State, second.State }, false, false, 1.5, out _), Is.True);
        }
        [Test] public void AnActiveCompanionPreventsLifeLossAndDisconnectTriggersOneRecovery()
        {
            var r = new CampaignRecoveryRules(5);
            Assert.That(r.Decide(Run(), new[] { PlayerLifeState.Downed, PlayerLifeState.Active }, false, false, 0, out _), Is.False);
            Assert.That(r.Decide(Run(), new[] { PlayerLifeState.Downed }, false, false, 1, out var next), Is.True);
            Assert.That(next.Lives, Is.EqualTo(2));
            Assert.That(r.Decide(Run(), new[] { PlayerLifeState.Downed }, false, false, 1, out _), Is.False);
        }
        [TestCase(CampaignRecoveryPhase.Preparing), TestCase(CampaignRecoveryPhase.Restoring), TestCase(CampaignRecoveryPhase.GameOver)]
        public void ClosedRecoveryCannotSpendAgain(CampaignRecoveryPhase phase)
        {
            Assert.That(new CampaignRecoveryRules(5).Decide(Run(phase == CampaignRecoveryPhase.GameOver ? 0 : 2, phase),
                new[] { PlayerLifeState.Downed }, true, false, 1, out _), Is.False);
        }
        [Test] public void LoadingRejectsRetryAndAllDowned()
        { Assert.That(new CampaignRecoveryRules(5).Decide(Run(), new[] { PlayerLifeState.Downed }, true, true, 1, out _), Is.False); }
        [Test] public void RecoveryIdRejectsDuplicateAndOutOfOrderCallbacks()
        {
            var r = new CampaignLivesRules(); Assert.That(r.TrySpend(Run(), 2, out _), Is.True);
            Assert.That(r.TrySpend(Run(), 2, out _), Is.False); Assert.That(r.TrySpend(Run(), 1, out _), Is.False);
        }
        [Test] public void ShortAndFullRetryThresholdsAndHeldAfterLoad()
        {
            var retry = new RetryHold(1.5f, 4);
            Assert.That(retry.Advance(true, new SimulationStep(1, 1.5f, 0)), Is.EqualTo(RetryAction.None));
            Assert.That(retry.Advance(false, new SimulationStep(2, .02f, 1.5)), Is.EqualTo(RetryAction.Checkpoint));
            Assert.That(retry.Advance(true, new SimulationStep(3, 4, 2)), Is.EqualTo(RetryAction.RestartMission));
            Assert.That(retry.Advance(true, new SimulationStep(4, 4, 6)), Is.EqualTo(RetryAction.None));
        }
        [Test] public void VictoryRetryHasPriorityAndStillCostsOneLife()
        {
            var retry = new RetryHold(1.5f, 4);
            Assert.That(retry.Advance(true, new SimulationStep(1, .02f, 0), true), Is.EqualTo(RetryAction.RestartMission));
            var recovery = new CampaignRecoveryRules(5);
            Assert.That(recovery.Decide(Run(), new[] { PlayerLifeState.Active }, true, false, 0, out var next), Is.True);
            Assert.That(next.Lives, Is.EqualTo(2)); Assert.That(recovery.Cause, Is.EqualTo(CampaignRecoveryCause.LevelRestart));
        }
        [Test] public void HoldingRetryAcrossLoadsRequiresARealReleaseOfTheNewGeneration()
        {
            bool requireRelease = true; var retry = new RetryHold(1.5f, 4);
            bool held = RetryHold.FilterAfterLoad(ref requireRelease, true);
            Assert.That(retry.Advance(held, new SimulationStep(1, 4, 0)), Is.EqualTo(RetryAction.None));
            RetryHold.FilterAfterLoad(ref requireRelease, false, current: false);
            Assert.That(requireRelease, Is.True);
            Assert.That(RetryHold.FilterAfterLoad(ref requireRelease, false), Is.False); Assert.That(requireRelease, Is.False);
            Assert.That(retry.Advance(RetryHold.FilterAfterLoad(ref requireRelease, true), new SimulationStep(2, 4, 4)), Is.EqualTo(RetryAction.RestartMission));
        }
        [Test] public void FullRestartPersistsEntryAndCurrentLivesRatherThanOldStationLives()
        {
            var s = Session(2); var tx = new CampaignRecoveryTransaction(5); int persists = 0;
            Assert.That(tx.Begin(s, new[] { PlayerLifeState.Active }, true, LevelId.N2, false, 0,
                r => { ++persists; s.UpdateRun(r); }, _ => Assert.Fail("No game over")), Is.True);
            Assert.That(s.Latest.Station.StationId, Is.EqualTo(20)); Assert.That(s.Latest.Station.EnergyFor(CampaignPlayerRole.Host), Is.EqualTo(33));
            Assert.That(s.Latest.Run.Lives, Is.EqualTo(1)); Assert.That(tx.CanLoad(100), Is.False);
            tx.ObserveWritten(s.Latest, true); Assert.That(tx.CanLoad(100), Is.True);
            Assert.That(tx.Begin(s, new[] { PlayerLifeState.Active }, true, LevelId.N2, false, 2, _ => ++persists, _ => { }), Is.False);
            Assert.That(persists, Is.EqualTo(1));
        }
        [Test] public void ZeroHealthRecoveryUsesConfirmedStationWithItsEntryForFutureRetry()
        {
            var s = Session(); var tx = new CampaignRecoveryTransaction(5);
            tx.Begin(s, new[] { PlayerLifeState.Downed }, false, LevelId.N3, false, 0, r => s.UpdateRun(r), _ => { });
            Assert.That(s.Latest.Station.StationId, Is.EqualTo(21)); Assert.That(s.Latest.LevelEntry.StationId, Is.EqualTo(20));
        }
        [Test] public void GameOverCreatesCleanNewN1AndRequiresDurabilityPlusFiveSeconds()
        {
            var s = Session(1); var tx = new CampaignRecoveryTransaction(5); var writes = new List<CampaignSaveDocument>();
            tx.Begin(s, new[] { PlayerLifeState.Downed, PlayerLifeState.Downed }, false, LevelId.N2, false, 0,
                r => writes.Add(s.UpdateRun(r)), writes.Add);
            Assert.That(writes.Count, Is.EqualTo(2)); Assert.That(writes[0].Run.Lives, Is.Zero);
            var fresh = writes[1]; Assert.That(fresh.Run.RunId, Is.Not.EqualTo(s.Run.RunId));
            Assert.That(fresh.Station.Level, Is.EqualTo(LevelId.N1)); Assert.That(fresh.Run.Lives, Is.EqualTo(3));
            Assert.That(fresh.Station.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.None));
            Assert.That(fresh.Station.Inventory.Weapons, Is.EqualTo(InstalledWeapons.None));
            foreach (var part in fresh.Station.Inventory.Parts) Assert.That(part.State, Is.EqualTo(WeaponPartState.Available));
            Assert.That(fresh.Station.ImportedFromV1, Is.False); Assert.That(tx.CanLoad(100), Is.False);
            tx.ObserveWritten(writes[0], true); Assert.That(tx.CanLoad(100), Is.False);
            Assert.That(tx.ObserveWritten(fresh, true), Is.True); Assert.That(tx.CanLoad(100), Is.False);
            Assert.That(tx.CanLoad(104.999), Is.False); Assert.That(tx.CanLoad(105), Is.True);
        }
        [Test] public void FailedDurableWriteCannotResumeOrRefundLife()
        {
            var s = Session(); var tx = new CampaignRecoveryTransaction(5);
            tx.Begin(s, new[] { PlayerLifeState.Downed }, false, LevelId.N2, false, 0, r => s.UpdateRun(r), _ => { });
            tx.ObserveWritten(s.Latest, false); Assert.That(tx.WriteFailed, Is.True); Assert.That(tx.CanLoad(100), Is.False);
            Assert.That(s.Run.Lives, Is.EqualTo(2));
        }
        [Test] public void RepeatedGameOverCannotChargeAgainOrRestartTheFiveSecondNotice()
        {
            var s = Session(1); var tx = new CampaignRecoveryTransaction(5); int writes = 0;
            tx.Begin(s, new[] { PlayerLifeState.Downed }, false, LevelId.N2, false, 0, r => { ++writes; s.UpdateRun(r); }, _ => ++writes);
            Assert.That(tx.Begin(s, new[] { PlayerLifeState.Downed }, true, LevelId.N2, false, 1, _ => ++writes, _ => ++writes), Is.False);
            tx.ObserveWritten(tx.Replacement, true); Assert.That(tx.CanLoad(2), Is.False);
            tx.ObserveWritten(tx.Replacement, false); tx.CanLoad(4);
            Assert.That(tx.Durable, Is.True); Assert.That(tx.Rules.Until, Is.EqualTo(7)); Assert.That(writes, Is.EqualTo(2));
        }
        [Test] public void EntryRoundTripsWithoutReplacingTheStationPhoto()
        {
            var s = Session(); var original = s.Latest;
            var doc = new CampaignSaveDocument(original.Revision, original.Station, original.Run, s.EntryFor(LevelId.N2));
            Assert.That(CampaignSaveCodec.Decode(CampaignSaveCodec.Encode(doc), out var copy), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(copy.Station.StationId, Is.EqualTo(21)); Assert.That(copy.LevelEntry.StationId, Is.EqualTo(20));
            var loaded = new CampaignSaveSession(s.Rules, CampaignSaveTestData.RunGuid, 2, copy.Revision, copy);
            Assert.That(loaded.EntryFor(LevelId.N2).EnergyFor(CampaignPlayerRole.Host), Is.EqualTo(33));
        }
        [Test] public void ThreeConsecutiveRecoveriesNeverRefundLivesFromOldPhoto()
        {
            var s = Session();
            for (int remaining = 2; remaining >= 0; --remaining)
            {
                var tx = new CampaignRecoveryTransaction(5);
                tx.Begin(s, new[] { PlayerLifeState.Downed }, false, LevelId.N2, false, 0, r => s.UpdateRun(r), _ => { });
                Assert.That(s.Run.Lives, Is.EqualTo(remaining));
                if (remaining > 0)
                {
                    s.RequestRestore(); var run = s.Run;
                    s.Restored(new CampaignRunSnapshot(run.RunId, run.WorldEpoch + 1, run.Revision + 1,
                        run.Lives, CampaignRecoveryPhase.Restoring, run.LastSaveId));
                }
            }
        }
        private sealed class MemoryStorage : ICampaignSaveSlotStorage
        {
            private readonly Dictionary<string, byte[]> _bytes = new Dictionary<string, byte[]>();
            public byte[] Read(string key) => _bytes.TryGetValue(key, out var bytes) ? bytes : null;
            public void WriteAtomic(string key, byte[] bytes) => _bytes[key] = bytes;
        }
        [TestCase(false), TestCase(true)]
        public void ClosingDuringGameOverAlwaysContinuesNewN1(bool replacementAlreadyWritten)
        {
            var s = Session(1); var tx = new CampaignRecoveryTransaction(5); var writes = new List<CampaignSaveDocument>();
            tx.Begin(s, new[] { PlayerLifeState.Downed }, false, LevelId.N2, false, 0, r => writes.Add(s.UpdateRun(r)), writes.Add);
            var store = new CampaignSaveStore(new MemoryStorage(), s.Rules.Validate, true);
            Assert.That(store.TrySave(writes[0], out _), Is.True);
            if (replacementAlreadyWritten) Assert.That(store.TrySave(writes[1], out _), Is.True);
            store.ConfigureGameOverRecovery(old => s.Rules.NewCampaign(Guid.NewGuid(), old.Revision + 1, old.Run.WorldEpoch + 1));
            var resumed = store.LoadForContinue();
            Assert.That(resumed.Status, Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(resumed.Document.Station.Level, Is.EqualTo(LevelId.N1)); Assert.That(resumed.Document.Run.Lives, Is.EqualTo(3));
            Assert.That(resumed.Document.Run.RunId, Is.Not.EqualTo(s.Run.RunId));
            Assert.That(store.Load().Document.Revision, Is.EqualTo(resumed.Document.Revision));
        }
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "campaign";
            public bool IsValid => true;
            public int Count => 3;
            public float VictoryCountdownSeconds => 5;
            public RestartDuringCountdown RestartDuringCountdown => RestartDuringCountdown.RestartsLevel;
            public int IndexOf(LevelId level) => (int)level - 1;
            public CampaignLevel GetLevel(int i) => new CampaignLevel((LevelId)(i + 1), "N" + (i + 1), "Assets/N" + (i + 1) + ".unity", i == 2, true);
        }
        [TestCase(false), TestCase(true)]
        public void CrossLevelRecoveryUsesTheExistingFusionLoadCycleAndCorrectRunIdentity(bool gameOver)
        {
            var catalog = new Catalog(); var old = new CampaignLaunchContext(CampaignSaveTestData.RunGuid, catalog.CampaignId, LevelId.N3, 1);
            var flow = new CampaignFlow(catalog, old); var fresh = new CampaignSaveRules(CampaignSaveTestData.Content()).NewCampaign(Guid.NewGuid(), 10, 2);
            Assert.That(flow.RequestStationLoad(LevelId.N1, 2, _ => true, gameOver, fresh.Station.LaunchRunId), Is.True);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var request), Is.True);
            Assert.That(request.Arrival.RunId, Is.EqualTo(gameOver ? fresh.Station.LaunchRunId : old.RunId));
            Assert.That(request.Arrival.RequireRetryRelease, Is.True); Assert.That(request.IsStationRestore, Is.True);
            var type = Type.GetType("Fracture.Networking.FusionAdapter.CampaignLoadCycle, Fracture.Networking.Fusion", true);
            object cycle = Activator.CreateInstance(type, old);
            Assert.That(type.GetMethod("Begin").Invoke(cycle, new object[] { request }), Is.True);
            object[] dispatch = { new Func<CampaignLevel, int>(_ => 1), -1 };
            Assert.That(type.GetMethod("TryDispatch").Invoke(cycle, dispatch), Is.True);
            Assert.That(type.GetMethod("Arrive").Invoke(cycle, new object[] { request.Arrival, request.Target.ScenePath, true }), Is.True);
            Assert.That(((CampaignLaunchContext)type.GetProperty("Current").GetValue(cycle)).RunId, Is.EqualTo(request.Arrival.RunId));
        }
        [Test] public void OldNetworkInputCannotMatchTheReconnectedRoleGeneration()
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetPlayerInput, Fracture.Networking.Fusion", true);
            object input = Activator.CreateInstance(type); type.GetField("LifeGeneration").SetValue(input, 10);
            type.GetField("CampaignEpoch").SetValue(input, 2UL);
            var life = new PlayerLife(new PlayerId(2), 1.5f, 3); life.InvalidateGeneration(10);
            Assert.That(type.GetMethod("MatchesContext").Invoke(input, new object[] { (int)life.Generation, 2UL }), Is.False);
            type.GetField("LifeGeneration").SetValue(input, (int)life.Generation);
            Assert.That(type.GetMethod("MatchesContext").Invoke(input, new object[] { (int)life.Generation, 2UL }), Is.True);
        }
    }
}
