using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058TeamRecoveryTests
    {
        [TestCase(1, false)] [TestCase(2, false)] [TestCase(1, true)] [TestCase(2, true)]
        public void ConsecutiveRecoveriesIgnorePreviousWriteCallbacksAndSpendOncePerTeam(int players, bool fullRestart)
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            var session = new CampaignSaveSession(rules, CampaignSaveTestData.RunGuid, 1, 0);
            session.SetInitialStation(CampaignSaveTestData.Document());
            session.SetLevelEntry(CampaignSaveTestData.Document(station: 20, hostEnergy: 33).Station);
            var planner = new CampaignRestoreRules(rules, session.Run.RunId);
            CampaignSaveDocument previousWrite = null; int writes = 0;
            for (int remaining = 2; remaining >= 1; --remaining)
            {
                var transaction = new CampaignRecoveryTransaction(5);
                var present = new PlayerLifeState[players];
                for (int i = 0; i < players; ++i) present[i] = fullRestart ? PlayerLifeState.Active : PlayerLifeState.Downed;
                Assert.That(transaction.Begin(session, present, fullRestart, LevelId.N2, false, 10,
                    run => { ++writes; session.UpdateRun(run); }, _ => Assert.Fail("No game over")), Is.True);
                var loss = session.Latest;
                Assert.That(transaction.Begin(session, present, fullRestart, LevelId.N2, false, 11,
                    _ => Assert.Fail("Cobro repetido"), _ => Assert.Fail("Escritura repetida")), Is.False);
                if (previousWrite != null)
                {
                    transaction.ObserveWritten(previousWrite, true);
                    transaction.ObserveWritten(previousWrite, false);
                    Assert.That(transaction.Durable, Is.False);
                }
                transaction.ObserveWritten(loss, false);
                Assert.That(transaction.CanLoad(100), Is.False); Assert.That(transaction.WriteFailed, Is.True);
                Assert.That(session.Run.Lives, Is.EqualTo(remaining));
                transaction.ObserveWritten(loss, true); transaction.ObserveWritten(loss, false);
                Assert.That(transaction.CanLoad(100), Is.True); Assert.That(transaction.WriteFailed, Is.False);
                Assert.That(session.Latest.Station.StationId, Is.EqualTo(fullRestart ? 20UL : 21UL));
                session.RequestRestore();
                Assert.That(planner.TryPlan(CampaignSaveTestData.Context(epoch: session.Run.WorldEpoch), session.Run,
                    session.RestoreDocument, new PlayerId(1), 1, new PlayerId(1), 1, 100, out var plan, out var why,
                    players == 2 ? new PlayerId(2) : default, players == 2 ? 1UL : 0), Is.True, why);
                session.Restored(plan.Request.Run);
                transaction.ObserveWritten(loss, true);
                Assert.That(session.Run.Lives, Is.EqualTo(remaining));
                Assert.That(session.Run.Recovery, Is.EqualTo(CampaignRecoveryPhase.Playing));
                previousWrite = loss;
            }
            Assert.That(writes, Is.EqualTo(2));
        }

        [TestCase(false)] [TestCase(true)]
        public void GameOverWriteOrderCannotReplaceTheNewRunWithTheExhaustedRun(bool replacementFirst)
        {
            var session = new CampaignSaveSession(new CampaignSaveRules(CampaignSaveTestData.Content()),
                CampaignSaveTestData.RunGuid, 1, 0);
            session.SetInitialStation(CampaignSaveTestData.Document(lives: 1));
            var transaction = new CampaignRecoveryTransaction(5); var writes = new List<CampaignSaveDocument>();
            Assert.That(transaction.Begin(session, new[] { PlayerLifeState.Downed, PlayerLifeState.Downed }, false,
                LevelId.N2, false, 0, run => writes.Add(session.UpdateRun(run)), writes.Add), Is.True);
            Assert.That(writes.Count, Is.EqualTo(2));
            var loss = writes[0]; var replacement = writes[1];
            Assert.That(transaction.CanLoad(100), Is.False);
            if (replacementFirst)
            {
                Assert.That(transaction.ObserveWritten(replacement, true), Is.True);
                Assert.That(transaction.ObserveWritten(loss, false), Is.False);
            }
            else
            {
                Assert.That(transaction.ObserveWritten(loss, true), Is.False);
                Assert.That(transaction.CanLoad(100), Is.False);
                Assert.That(transaction.ObserveWritten(replacement, true), Is.True);
            }
            Assert.That(transaction.CanLoad(100), Is.False); Assert.That(transaction.CanLoad(105), Is.True);
            transaction.ObserveWritten(loss, true); transaction.ObserveWritten(replacement, false);
            Assert.That(transaction.Durable, Is.True); Assert.That(transaction.WriteFailed, Is.False);
            Assert.That(transaction.Rules.Until, Is.EqualTo(105));
            Assert.That(transaction.Replacement, Is.SameAs(replacement));
            Assert.That(session.Run.Lives, Is.Zero); Assert.That(replacement.Run.Lives, Is.EqualTo(3));
            Assert.That(replacement.Run.RunId, Is.Not.EqualTo(session.Run.RunId));
        }
    }
}
