using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SaveStationRulesTests
    {
        private static SaveStationRules Station() => new SaveStationRules(CampaignSaveTestData.RunId, 1, 21, new EntityId(900), 1, 1, 2.5f);
        private static bool Tick(SaveStationRules station, ulong sequence, double time, out SaveStationRequest request,
            bool held = true, bool active = true, float distance = 2.5f, bool los = true, ulong player = 1, ulong epoch = 1)
            => station.Advance(CampaignSaveTestData.Context(epoch, sequence, player, stationTarget: true),
                new PlayerId(player), 1, time, held, active, distance, los, out request);
        [Test]
        public void OneActivePlayerCanRequestAfterOneSecondOncePerPressWithoutMovingAnyone()
        {
            var station = Station();
            Assert.That(Tick(station, 1, 0, out _), Is.False);
            Assert.That(Tick(station, 2, .99, out _), Is.False);
            Assert.That(Tick(station, 3, 1, out var request), Is.True);
            Assert.That(request.Command.Player, Is.EqualTo(new PlayerId(1))); Assert.That(request.StationId, Is.EqualTo(21));
            Assert.That(Tick(station, 4, 2, out _), Is.False);
            Assert.That(Tick(station, 5, 3, out _, held: false), Is.False);
            Assert.That(Tick(station, 6, 4, out _), Is.False);
            Assert.That(Tick(station, 7, 5, out _), Is.True);
        }
        [TestCase(false, true, 2.5f, true)]
        [TestCase(true, false, 2.5f, true)]
        [TestCase(true, true, 2.51f, true)]
        [TestCase(true, true, 2.5f, false)]
        public void ReleaseDownedRangeAndSightBreakContinuousHold(bool held, bool active, float distance, bool los)
        {
            var station = Station(); Tick(station, 1, 0, out _);
            Assert.That(Tick(station, 2, .5, out _, held, active, distance, los), Is.False);
            Assert.That(Tick(station, 3, 1, out _), Is.False);
            Assert.That(Tick(station, 4, 1.9, out _), Is.False);
            Assert.That(Tick(station, 5, 2, out _), Is.True);
        }
        [Test]
        public void DuplicateCommandsOldEpochAndTimeReversalCannotAdvanceHold()
        {
            var station = Station(); Tick(station, 1, 0, out _);
            Assert.That(Tick(station, 1, 5, out _), Is.False);
            Assert.That(Tick(station, 2, 5, out _, epoch: 2), Is.False);
            Assert.That(Tick(station, 2, .5, out _), Is.False);
            Assert.That(Tick(station, 3, .4, out _), Is.False);
            Assert.That(Tick(station, 4, 1, out _), Is.True);
        }
        [Test]
        public void TwoPlayersHoldIndependentlyAndDistantCompanionDoesNotBlockOperator()
        {
            var station = Station(); Tick(station, 1, 0, out _); Tick(station, 1, .5, out _, player: 2);
            Assert.That(Tick(station, 2, 1, out _, player: 2, distance: 99), Is.False);
            Assert.That(Tick(station, 2, 1, out _), Is.True);
        }
        [Test]
        public void AimingAwayOrAtAnOldStationGenerationBreaksTheHold()
        {
            var station = Station(); Tick(station, 1, 0, out _);
            var away = new CampaignActionContext(CampaignSaveTestData.RunId, 1, new CommandId(new PlayerId(1), 2, 1), new EntityId(901), 1);
            Assert.That(station.Advance(away, new PlayerId(1), 1, .5, true, true, 1, true, out _), Is.False);
            Assert.That(Tick(station, 3, 1, out _), Is.False);
            var old = new CampaignActionContext(CampaignSaveTestData.RunId, 1, new CommandId(new PlayerId(1), 4, 1), new EntityId(900), 2);
            Assert.That(station.Advance(old, new PlayerId(1), 1, 1.5, true, true, 1, true, out _), Is.False);
            Assert.That(Tick(station, 5, 2, out _), Is.False);
            Assert.That(Tick(station, 6, 3, out _), Is.True);
        }
        [TestCase(true, false, false, false)]
        [TestCase(false, true, false, false)]
        [TestCase(false, false, true, false)]
        [TestCase(false, false, false, true)]
        public void EndOfStepRejectsGrenadeNexusCollectiveRecoveryAndRestart(bool grenade, bool nexus, bool recovery, bool restart)
        {
            var station = Station(); Tick(station, 1, 0, out _); Tick(station, 2, 1, out var request);
            var document = CampaignSaveTestData.Document();
            var current = recovery ? new CampaignRunSnapshot(CampaignSaveTestData.RunId, 1, 1, 3, CampaignRecoveryPhase.Restoring, "station-save") : document.Run;
            Assert.That(new CampaignSaveRules(CampaignSaveTestData.Content()).CanCapture(request, current,
                document, new PlayerId(1), 1, true, true, grenade, nexus, restart, out _), Is.False);
        }
        [Test]
        public void FinalPhotoAndRequestMustStillMatchCurrentEpochLivesAndActivePlayer()
        {
            var station = Station(); Tick(station, 1, 0, out _); Tick(station, 2, 1, out var request);
            var document = CampaignSaveTestData.Document(); var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.CanCapture(request, document.Run, document, new PlayerId(1), 1, true, true, false, false, false, out _), Is.True);
            Assert.That(rules.CanCapture(request, document.Run, document, new PlayerId(1), 1, false, true, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, document.Run, document, new PlayerId(1), 1, true, false, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, document.Run, document, new PlayerId(1), 2, true, true, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, document.Run, document, new PlayerId(2), 1, true, true, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, CampaignSaveTestData.Document(epoch: 2).Run, document,
                new PlayerId(1), 1, true, true, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, CampaignSaveTestData.Document(lives: 2).Run, document,
                new PlayerId(1), 1, true, true, false, false, false, out _), Is.False);
            Assert.That(rules.CanCapture(request, CampaignSaveTestData.Document(revision: 2).Run, document,
                new PlayerId(1), 1, true, true, false, false, false, out _), Is.False);
            var counterOnly = CampaignSaveTestData.Document(revision: 2);
            Assert.That(rules.CanCapture(request, counterOnly.Run, counterOnly,
                new PlayerId(1), 1, true, true, false, false, false, out _), Is.False);
        }
    }
}
