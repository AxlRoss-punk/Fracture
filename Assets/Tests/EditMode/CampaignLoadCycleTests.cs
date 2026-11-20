using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Contrato de efectos usado por Fusion; no simula una conexión ni acredita carga nativa.</summary>
    public sealed class CampaignLoadCycleTests
    {
        private CampaignData _catalog;
        private CampaignLaunchContext _initial;
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static object Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method).Invoke(target, args);
        private static T Value<T>(object target, string name) => (T)target.GetType().GetProperty(name).GetValue(target);
        private object Cycle() => Activator.CreateInstance(Net("CampaignLoadCycle"), _initial);
        private CampaignLoadRequest Request(LevelId id = LevelId.N2, ulong epoch = 2, ulong operation = 1)
            => new CampaignLoadRequest(_catalog.GetLevel(_catalog.IndexOf(id)), new CampaignLaunchContext(
                _initial.RunId, _initial.CampaignId, id, epoch, operation, requireRetryRelease: true));
        private static bool Dispatch(object cycle, int index = 2)
        {
            object[] args = { new Func<CampaignLevel, int>(_ => index), -1 };
            bool result = (bool)Call(cycle, "TryDispatch", args);
            Assert.That(args[1], Is.EqualTo(result ? index : -1));
            return result;
        }
        [SetUp] public void SetUp() { _catalog = CampaignTestObjects.Catalog(); _initial = CampaignTestObjects.Context(); }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_catalog);

        [Test]
        public void RepeatedPumpAndCallbacksDispatchAndConfirmExactlyOnce()
        {
            object cycle = Cycle(); var request = Request();
            Assert.That((bool)Call(cycle, "Begin", request), Is.True);
            Assert.That((bool)Call(cycle, "Begin", request), Is.False);
            Assert.That(Dispatch(cycle), Is.True);
            Assert.That(Dispatch(cycle), Is.False);
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.True);
            Assert.That(Value<CampaignLaunchContext>(cycle, "Current"), Is.EqualTo(request.Arrival));
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.False);
            Assert.That((bool)Call(cycle, "Begin", request), Is.False);
        }
        [TestCase(false, true), TestCase(true, false)]
        public void ASceneCallbackAloneDoesNotConferArrival(bool matchingPath, bool ready)
        {
            object cycle = Cycle(); var request = Request(); Call(cycle, "Begin", request); Dispatch(cycle);
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival,
                matchingPath ? request.Target.ScenePath : CampaignTestObjects.N1Path, ready), Is.False);
            Assert.That(Value<CampaignLaunchContext>(cycle, "Current"), Is.EqualTo(_initial));
            Assert.That(Value<bool>(cycle, "IsLoading"), Is.True);
        }
        [Test]
        public void CallbackBeforeDispatchAndCallbacksFromPreviousRunOrEpochAreIgnored()
        {
            object cycle = Cycle(); var request = Request(); Call(cycle, "Begin", request);
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.False);
            Dispatch(cycle);
            var obsolete = new[] { _initial, CampaignTestObjects.Context(LevelId.N2, epoch: 2, operation: 1),
                new CampaignLaunchContext(_initial.RunId, "fracture", LevelId.N2, 2, 9) };
            foreach (var arrival in obsolete)
                Assert.That((bool)Call(cycle, "Arrive", arrival, request.Target.ScenePath, true), Is.False);
        }
        [TestCase(1UL, 1UL), TestCase(3UL, 1UL), TestCase(2UL, 0UL)]
        public void InvalidEpochOrTransitionCannotBegin(ulong epoch, ulong operation)
            => Assert.That((bool)Call(Cycle(), "Begin", Request(epoch: epoch, operation: operation)), Is.False);
        [Test]
        public void MissingIndexNeverDispatchesAndDoesNotConfirmTheDestination()
        {
            object cycle = Cycle(); var request = Request(); Call(cycle, "Begin", request);
            Assert.That(Dispatch(cycle, -1), Is.False);
            Assert.That(Dispatch(cycle), Is.False);
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.False);
            Assert.That(Value<CampaignLaunchContext>(cycle, "Current"), Is.EqualTo(_initial));
        }
        [Test]
        public void CloseInvalidatesInFlightEffectsWithoutGrantingProgress()
        {
            object cycle = Cycle(); var request = Request(); Call(cycle, "Begin", request); Dispatch(cycle);
            Call(cycle, "Close");
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.False);
            Assert.That((bool)Call(cycle, "Begin", request), Is.False);
            Assert.That(Dispatch(cycle), Is.False);
        }
        [Test]
        public void RestartSameLevelStillIncrementsEpochAndRejectsOldInputsWithIdenticalLife()
        {
            object cycle = Cycle(); var request = Request(LevelId.N1); Call(cycle, "Begin", request); Dispatch(cycle);
            Assert.That((bool)Call(cycle, "Arrive", request.Arrival, request.Target.ScenePath, true), Is.True);
            object input = Activator.CreateInstance(Net("NetPlayerInput"));
            input.GetType().GetField("LifeGeneration").SetValue(input, 1);
            input.GetType().GetField("CampaignEpoch").SetValue(input, 1UL);
            Assert.That((bool)Call(input, "MatchesContext", 1, 2UL), Is.False);
            input.GetType().GetField("CampaignEpoch").SetValue(input, 2UL);
            Assert.That((bool)Call(input, "MatchesContext", 1, 2UL), Is.True);
            Assert.That((bool)Call(input, "MatchesContext", 2, 2UL), Is.False);
        }
        [TestCase(RestartDuringCountdown.RestartsLevel, LevelId.N1)]
        [TestCase(RestartDuringCountdown.Ignored, LevelId.N2)]
        public void HostClosesMissionTickBeforeDispatchAndUsesCatalogPolicyAtDeadline(RestartDuringCountdown policy, LevelId target)
        {
            CampaignTestObjects.Set(_catalog, "_restartDuringCountdown", policy);
            CampaignTestObjects.Set(_catalog, "_victoryCountdownSeconds", 1f);
            var flow = new CampaignFlow(_catalog, _initial);
            flow.Step(CampaignTestObjects.Step(1, 10), true, false, _ => true);
            Assert.That(flow.Snapshot.State, Is.EqualTo(CampaignState.VictoryCountdown));
            flow.Step(CampaignTestObjects.Step(2, 11), true, true, _ => true);
            flow.Step(CampaignTestObjects.Step(2, 11), true, true, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var request), Is.True);
            Assert.That(request.Target.Id, Is.EqualTo(target));
            Assert.That(flow.TryTakeLoadRequest(_ => true, out _), Is.False);
            object cycle = Cycle(); Assert.That((bool)Call(cycle, "Begin", request), Is.True);
            Assert.That(Dispatch(cycle), Is.True); Assert.That(Dispatch(cycle), Is.False);
        }
        [Test]
        public void ConfirmedArrivalIsSavedLocallyWithoutGrantingItToAnUnreadyPeer()
        {
            var hostStore = new CampaignMemoryStore { Value = "1|fracture|N1" };
            var clientStore = new CampaignMemoryStore { Value = "1|fracture|N1" };
            var host = new CampaignProgress(_catalog, hostStore); var client = new CampaignProgress(_catalog, clientStore);
            var arrival = Request().Arrival;
            Assert.That(host.RecordArrival(arrival, true), Is.True); host.Flush();
            Assert.That(client.RecordArrival(arrival, false), Is.False); client.Flush();
            Assert.That(hostStore.Value, Is.EqualTo("1|fracture|N2"));
            Assert.That(clientStore.Value, Is.EqualTo("1|fracture|N1")); Assert.That(clientStore.Saves, Is.Zero);
            Assert.That(client.RecordArrival(arrival, true), Is.True); client.Flush();
            Assert.That(clientStore.Saves, Is.EqualTo(1));
        }

        [Test]
        public void SameRunAdvancesThenRestartsN2WithOneDispatchPerEpochAndNoProgressRegression()
        {
            object cycle = Cycle();
            var store = new CampaignMemoryStore { Value = "1|fracture|N1" };
            var progress = new CampaignProgress(_catalog, store);
            var flow = new CampaignFlow(_catalog, _initial);
            flow.Step(CampaignTestObjects.Step(1, 10), true, false, _ => true);
            flow.Step(CampaignTestObjects.Step(2, 20), true, false, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var advance), Is.True);
            Call(cycle, "Begin", advance); Assert.That(Dispatch(cycle), Is.True);
            Assert.That(Dispatch(cycle), Is.False);
            Assert.That(store.Saves, Is.Zero);
            Assert.That((bool)Call(cycle, "Arrive", advance.Arrival, advance.Target.ScenePath, true), Is.True);
            progress.RecordArrival(advance.Arrival, true); progress.Flush();
            flow.Close();
            flow = new CampaignFlow(_catalog, Value<CampaignLaunchContext>(cycle, "Current"));
            flow.Step(CampaignTestObjects.Step(3, 21), false, true, _ => true);
            Assert.That(flow.TryTakeLoadRequest(_ => true, out var restart), Is.True);
            Assert.That(restart.Arrival.RunId, Is.EqualTo(_initial.RunId));
            Assert.That(restart.Target.Id, Is.EqualTo(LevelId.N2));
            Assert.That(restart.Arrival.Epoch, Is.EqualTo(3));
            Call(cycle, "Begin", restart); Assert.That(Dispatch(cycle), Is.True);
            Assert.That((bool)Call(cycle, "Arrive", advance.Arrival, advance.Target.ScenePath, true), Is.False);
            Assert.That((bool)Call(cycle, "Arrive", restart.Arrival, restart.Target.ScenePath, true), Is.True);
            progress.RecordArrival(restart.Arrival, true); progress.Flush();
            Assert.That(store.Value, Is.EqualTo("1|fracture|N2"));
            Assert.That(store.Saves, Is.EqualTo(1));
        }
        private byte[] Token(Func<CampaignLevel, int> index = null, bool campaign = true)
            => (byte[])Net("CampaignConnectionToken").GetMethod("Create").Invoke(null,
                new object[] { _catalog, index ?? new Func<CampaignLevel, int>(level => (int)level.Id), campaign });
        private static bool Matches(byte[] a, byte[] b) => (bool)Net("CampaignConnectionToken").GetMethod("Matches").Invoke(null, new object[] { a, b });
        [Test]
        public void TokenRejectsMissingSceneReorderedBuildVersionAndNonCampaignSession()
        {
            var expected = Token(); Assert.That(Matches(expected, Token()), Is.True);
            Assert.That(Matches(expected, null), Is.False);
            Assert.That(Matches(expected, Token(level => level.Id == LevelId.N2 ? -1 : (int)level.Id)), Is.False);
            Assert.That(Matches(expected, Token(level => 5 + (int)level.Id)), Is.False);
            Assert.That(Matches(expected, Token(campaign: false)), Is.False);
            CampaignTestObjects.Set(_catalog, "_networkContentVersion", "otra-build");
            Assert.That(Matches(expected, Token()), Is.False);
        }
        [Test]
        public void TokenIncludesTheSharedRestartPolicyCountdownAndEnabledContent()
        {
            var expected = Token(); CampaignTestObjects.Set(_catalog, "_victoryCountdownSeconds", 17f);
            Assert.That(Matches(expected, Token()), Is.False);
            CampaignTestObjects.Set(_catalog, "_victoryCountdownSeconds", 5f);
            CampaignTestObjects.Set(_catalog, "_restartDuringCountdown", RestartDuringCountdown.Ignored);
            Assert.That(Matches(expected, Token()), Is.False);
            CampaignTestObjects.Set(_catalog, "_restartDuringCountdown", RestartDuringCountdown.RestartsLevel);
            CampaignTestObjects.Set(_catalog, "_levels", new List<CampaignLevelConfig>
            { new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, enabled: false) });
            Assert.That(Matches(expected, Token()), Is.False);
        }

        [TestCase(CampaignState.VictoryCountdown), TestCase(CampaignState.Loading)]
        [TestCase(CampaignState.Unavailable), TestCase(CampaignState.Final)]
        public void AdmissionIsClosedOutsidePlayingEvenWithANewMission(CampaignState phase)
        {
            Assert.That(Net("CampaignReadiness").GetMethod("CanAccept").Invoke(null,
                new object[] { phase, true, true, true }), Is.EqualTo(false));
        }
        [TestCase(CampaignState.Playing), TestCase(CampaignState.VictoryCountdown)]
        [TestCase(CampaignState.Unavailable), TestCase(CampaignState.Final)]
        public void SlowPeerCanConfirmArrivalAfterVictoryWithoutReopeningAdmission(CampaignState phase)
        {
            Assert.That(Net("CampaignReadiness").GetMethod("CanConfirmArrival").Invoke(null,
                new object[] { phase }), Is.EqualTo(true));
            Assert.That(Net("CampaignReadiness").GetMethod("CanAccept").Invoke(null,
                new object[] { phase, true, true, true }), Is.EqualTo(phase == CampaignState.Playing));
        }
        [TestCase(CampaignState.Loading), TestCase((CampaignState)99)]
        public void LoadingOrInvalidPhaseCannotConfirmArrival(CampaignState phase)
            => Assert.That(Net("CampaignReadiness").GetMethod("CanConfirmArrival").Invoke(null,
                new object[] { phase }), Is.EqualTo(false));

        [TestCase(true, false, false, true), TestCase(false, true, false, true)]
        [TestCase(false, false, false, false), TestCase(false, false, true, true)]
        public void ClosedAdmissionStillCreatesTheHostAndRecreatesExistingMembers(
            bool localHost, bool existing, bool open, bool canSpawn)
            => Assert.That(Net("CampaignReadiness").GetMethod("CanSpawnMember").Invoke(null,
                new object[] { localHost, existing, open }), Is.EqualTo(canSpawn));
        [TestCase(false, true, true), TestCase(true, false, true), TestCase(true, true, false)]
        public void AdmissionWaitsForHostWorldAndAvatar(bool scene, bool host, bool mission)
        {
            Assert.That(Net("CampaignReadiness").GetMethod("CanAccept").Invoke(null,
                new object[] { CampaignState.Playing, scene, host, mission }), Is.EqualTo(false));
            Assert.That(Net("CampaignReadiness").GetMethod("CanAccept").Invoke(null,
                new object[] { CampaignState.Playing, true, true, true }), Is.EqualTo(true));
        }
        [TestCase(LevelId.N1, 2UL, 1UL, 2UL), TestCase(LevelId.N2, 1UL, 1UL, 2UL)]
        [TestCase(LevelId.N2, 2UL, 0UL, 2UL), TestCase(LevelId.N2, 2UL, 1UL, 1UL)]
        public void ObsoletePreparationCannotEnableTheNewAvatar(LevelId level, ulong epoch, ulong operation, ulong avatarEpoch)
        {
            Assert.That(Net("CampaignReadiness").GetMethod("MatchesArrival").Invoke(null,
                new object[] { LevelId.N2, 2UL, 1UL, level, epoch, operation, avatarEpoch }), Is.EqualTo(false));
            Assert.That(Net("CampaignReadiness").GetMethod("MatchesArrival").Invoke(null,
                new object[] { LevelId.N2, 2UL, 1UL, LevelId.N2, 2UL, 1UL, 2UL }), Is.EqualTo(true));
        }
    }
}
