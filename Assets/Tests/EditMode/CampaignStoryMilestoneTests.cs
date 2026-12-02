using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignStoryMilestoneTests
    {
        internal static MissionSnapshot Mission(LevelId level, int mask = 0, ulong revision = 1, ulong epoch = 1)
        {
            if (level != LevelId.N3)
                return new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), (mask & 1) != 0, 0f),
                    new ObjectiveSnapshot(new ObjectiveId(2), (mask & 2) != 0, 0f), revision, epoch: epoch);
            var states = Definitions().Select((item, i) => new ObjectiveSnapshot(item, (mask & (1 << i)) != 0)).ToArray();
            return new MissionSnapshot(states, revision, epoch);
        }
        internal static MissionMilestone[] Definitions() => new[]
        {
            new MissionMilestone(new ObjectiveId(1), "Acceso", new ObjectiveSourceId(1)),
            new MissionMilestone(new ObjectiveId(2), "Refrigeración", new ObjectiveSourceId(2), new ObjectiveId(1)),
            new MissionMilestone(new ObjectiveId(3), "NEXUS", new ObjectiveSourceId(2), new ObjectiveId(2))
        };
        internal static NexusSnapshot Nexus(bool west = false, bool east = false, NexusPhase phase = NexusPhase.F1,
            ulong version = 1, ulong epoch = 1)
            => new NexusSnapshot { Epoch = epoch, Version = version, WestSealed = west, EastSealed = east,
                Phase = phase, Shield = phase == NexusPhase.F1, Impacts = phase == NexusPhase.Stopped ? 2 : 0 };
        internal static string[] Drain(CampaignStoryPresentation story)
        {
            var messages = new List<string>();
            while (story.TryTake(false, out string text)) messages.Add(text);
            return messages.ToArray();
        }

        [Test]
        public void TableHasStableUniqueIdsAndShortSpanishRecords()
        {
            Assert.That(CampaignStoryTable.Records.Count, Is.GreaterThanOrEqualTo(17));
            Assert.That(CampaignStoryTable.Records.Select(row => row.Id), Is.Unique);
            foreach (var row in CampaignStoryTable.Records)
            {
                Assert.That(row.Id, Is.Not.Empty);
                Assert.That(row.Text, Is.Not.Empty);
                Assert.That(row.Text.Split(' ').Length, Is.LessThanOrEqualTo(26));
                if (row.Trigger == StoryTrigger.Objective) Assert.That(row.Objective, Is.GreaterThan(0UL));
            }
        }

        [TestCase(LevelId.N1, 1, "Estabilizador A activo. La fractura oeste del laboratorio está contenida.")]
        [TestCase(LevelId.N1, 2, "Estabilizador B activo. La fractura este del laboratorio está contenida.")]
        [TestCase(LevelId.N2, 1, "Estabilizador A activo. La fractura oeste de la planta está contenida.")]
        [TestCase(LevelId.N2, 2, "Estabilizador B activo. La fractura este de la planta está contenida.")]
        [TestCase(LevelId.N3, 1, "Acceso habilitado. La compuerta queda abierta hacia la cámara de NEXUS.")]
        [TestCase(LevelId.N3, 3, "Refrigeración sellada. NEXUS inicia el cambio de fase.")]
        [TestCase(LevelId.N3, 7, "NEXUS detenido. La salida de la cámara está abierta.")]
        public void ObjectiveResponseUsesLevelAndRealId(LevelId level, int mask, string expected)
        {
            var story = new CampaignStoryPresentation(level);
            int previous = level == LevelId.N3 ? mask >> 1 : 0;
            story.ObserveMission(Mission(level, previous));
            story.ObserveMission(Mission(level, mask, 2));
            Assert.That(Drain(story), Is.EqualTo(new[] { expected }));
            story.ObserveMission(Mission(level, mask, 2));
            Assert.That(Drain(story), Is.Empty);
        }

        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void InitialCompletedSnapshotIsSilentAndNeverReplaysAfterRestart(LevelId level)
        {
            var story = new CampaignStoryPresentation(level);
            int complete = level == LevelId.N3 ? 7 : 3;
            story.ObserveMission(Mission(level, complete));
            Assert.That(Drain(story), Is.Empty, "Entrada tardía no reproduce hitos.");
            story.ObserveMission(Mission(level, 0, 0, 2));
            story.ObserveMission(Mission(level, complete, 2, 2));
            Assert.That(Drain(story), Is.Empty, "R no repite lo que ya estaba completado.");
        }

        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void RestartClearsPendingButUnseenMilestonesCanStillBeAnnounced(LevelId level)
        {
            var story = new CampaignStoryPresentation(level);
            story.ObserveMission(Mission(level));
            story.ObserveMission(Mission(level, 1, 2));
            story.ObserveMission(Mission(level, 0, 0, 2));
            Assert.That(Drain(story), Is.Empty);
            story.ObserveMission(Mission(level, 1, 2, 2));
            Assert.That(Drain(story), Is.Empty);
            story.ObserveMission(Mission(level, 3, 3, 2));
            Assert.That(Drain(story).Length, Is.EqualTo(1));
        }

        [Test]
        public void BriefingAndBusyChannelDeferWithoutConsumingOrDuplicatingMessages()
        {
            var story = new CampaignStoryPresentation(LevelId.N1);
            story.ObserveMission(Mission(LevelId.N1));
            story.ObserveMission(Mission(LevelId.N1, 2, 2));
            Assert.That(story.TryTake(true, out _), Is.False);
            story.ObserveMission(Mission(LevelId.N1, 3, 3));
            Assert.That(story.TryTake(true, out _), Is.False);
            Assert.That(Drain(story), Is.EqualTo(new[]
            {
                "Estabilizador B activo. La fractura este del laboratorio está contenida.",
                "Estabilizador A activo. La fractura oeste del laboratorio está contenida."
            }));
            Assert.That(Drain(story), Is.Empty);
        }

        [Test]
        public void VictoryCanBatchPendingResponsesBeforeTheAutomaticSceneTransition()
        {
            var story = new CampaignStoryPresentation(LevelId.N2);
            story.ObserveMission(Mission(LevelId.N2));
            story.ObserveReceiver(1, false);
            story.ObserveMission(Mission(LevelId.N2, 3, 2));
            story.ObserveReceiver(1, true);
            Assert.That(story.TryTake(true, out _, combine: true), Is.False);
            Assert.That(story.TryTake(false, out string text, combine: true), Is.True);
            Assert.That(text, Does.Contain("Estabilizador A activo."));
            Assert.That(text, Does.Contain("Estabilizador B activo."));
            Assert.That(text, Does.Contain("Pieza capturada por el receptor."));
            Assert.That(text.Split('\n').Length, Is.EqualTo(3));
            Assert.That(Drain(story), Is.Empty);
        }

        [Test]
        public void ProgressAndStaleMissionPhotosDoNotFabricateCompletion()
        {
            var story = new CampaignStoryPresentation(LevelId.N1);
            story.ObserveMission(Mission(LevelId.N1, revision: 4));
            story.ObserveMission(new MissionSnapshot(new ObjectiveSnapshot(new ObjectiveId(1), false, .99f),
                new ObjectiveSnapshot(new ObjectiveId(2), false, 0f), 5));
            story.ObserveMission(Mission(LevelId.N1, 3, 3));
            story.ObserveMission(Mission(LevelId.N1, 3, 99, epoch: 0));
            Assert.That(Drain(story), Is.Empty);
            story.ObserveMission(Mission(LevelId.N1, 0, 0, epoch: 2));
            story.ObserveMission(Mission(LevelId.N1, 3, 100, epoch: 1));
            Assert.That(Drain(story), Is.Empty);
        }

        [Test]
        public void ReceiverReportsCaptureOnceAndIgnoresClosePendingOrSubsequentRecaptures()
        {
            var story = new CampaignStoryPresentation(LevelId.N2);
            story.ObserveReceiver(1, false);
            story.ObserveReceiver(1, true);
            Assert.That(Drain(story), Is.EqualTo(new[] { "Pieza capturada por el receptor. La compuerta magnética deja paso." }));
            story.ObserveReceiver(1, false);
            story.ObserveReceiver(1, true);
            story.ObserveReceiver(2, false);
            story.ObserveReceiver(1, true);
            story.ObserveReceiver(2, true);
            Assert.That(Drain(story), Is.Empty);
        }

        [Test]
        public void LateReceiverAndNexusBaselinesAreIndependentAndSilent()
        {
            var receiver = new CampaignStoryPresentation(LevelId.N2);
            receiver.ObserveMission(Mission(LevelId.N2));
            receiver.ObserveReceiver(1, true);
            Assert.That(Drain(receiver), Is.Empty);
            var nexus = new CampaignStoryPresentation(LevelId.N3);
            nexus.ObserveMission(Mission(LevelId.N3, 3));
            nexus.ObserveNexus(Nexus(true, true, NexusPhase.F2));
            Assert.That(Drain(nexus), Is.Empty);
            nexus.ObserveNexus(Nexus(true, true, NexusPhase.Stopped, 2));
            Assert.That(Drain(nexus), Is.Empty, "Detenido depende del hito validado de misión, no de una inferencia local.");
            nexus.ObserveMission(Mission(LevelId.N3, 7, 2));
            Assert.That(Drain(nexus), Is.EqualTo(new[] { "NEXUS detenido. La salida de la cámara está abierta." }));
        }

        [TestCase(false), TestCase(true)]
        public void GratesAndPhaseUseTheSameCausalOrderForOfflineAndFusion(bool fusionOrder)
        {
            var story = new CampaignStoryPresentation(LevelId.N3);
            story.ObserveMission(Mission(LevelId.N3, 1));
            story.ObserveNexus(Nexus());
            if (fusionOrder) story.ObserveMission(Mission(LevelId.N3, 3, 2));
            story.ObserveNexus(Nexus(true, true, NexusPhase.Transition, 2));
            if (!fusionOrder) story.ObserveMission(Mission(LevelId.N3, 3, 2));
            story.ObserveNexus(Nexus(true, true, NexusPhase.F2, 3));
            Assert.That(Drain(story), Is.EqualTo(new[]
            {
                "Rejilla oeste sellada. NEXUS pierde una vía de refrigeración.",
                "Rejilla este sellada. NEXUS pierde una vía de refrigeración.",
                "Refrigeración sellada. NEXUS inicia el cambio de fase.",
                "El escudo de NEXUS ha caído. La banda superior queda expuesta a impactos de piezas."
            }));
            story.ObserveNexus(Nexus(true, true, NexusPhase.F2, 3));
            story.ObserveNexus(Nexus(epoch: 2));
            story.ObserveNexus(Nexus(true, true, NexusPhase.F2, 100, epoch: 1));
            story.ObserveNexus(Nexus(true, true, NexusPhase.F2, 2, epoch: 2));
            Assert.That(Drain(story), Is.Empty);
        }

        [TestCase(LevelId.N1), TestCase(LevelId.N2), TestCase(LevelId.N3)]
        public void SceneReloadKeepsHistoryAndContinueDoesNotInventPreviousLevelEvents(LevelId level)
        {
            var history = new HashSet<string>();
            var first = new CampaignStoryPresentation(level, history);
            first.ObserveMission(Mission(level));
            first.ObserveMission(Mission(level, 1, 2));
            Assert.That(Drain(first).Length, Is.EqualTo(1));
            var reloaded = new CampaignStoryPresentation(level, history);
            reloaded.ObserveMission(Mission(level));
            reloaded.ObserveMission(Mission(level, 1, 2));
            Assert.That(Drain(reloaded), Is.Empty);
            var continued = new CampaignStoryPresentation(level);
            continued.ObserveMission(Mission(level));
            Assert.That(Drain(continued), Is.Empty);
            continued.ObserveMission(Mission(level, 1, 2));
            Assert.That(Drain(continued).Length, Is.EqualTo(1), "Solo se anuncia progreso nuevo del nivel actual.");
        }

        [Test]
        public void AddingLevelAndObjectiveStoryOnlyNeedsDataAndUsesIdNotIndexOrLabel()
        {
            var rows = new[]
            {
                new CampaignStoryRecord("n4.power", LevelId.N4, StoryTrigger.Objective, "Energía restablecida.", 45),
                new CampaignStoryRecord("n4.record", LevelId.N4, StoryTrigger.Objective, "Registro recuperado.", 45)
            };
            var story = new CampaignStoryPresentation(LevelId.N4, records: rows);
            var definition = new MissionMilestone(new ObjectiveId(45), "Un rótulo editable", new ObjectiveSourceId(9));
            story.ObserveMission(new MissionSnapshot(new[] { new ObjectiveSnapshot(definition, false) }, 1, 1));
            story.ObserveMission(new MissionSnapshot(new[] { new ObjectiveSnapshot(definition, true) }, 2, 1));
            Assert.That(Drain(story), Is.EqualTo(new[] { "Energía restablecida.", "Registro recuperado." }));
        }

        [Test]
        public void RealOfflineObjectivesAndFusionCollectionReplicaProduceIdenticalStory()
        {
            var definitions = Definitions();
            var authority = new MissionObjectives(definitions);
            var replica = new MissionCollectionReplica();
            var offline = new CampaignStoryPresentation(LevelId.N3);
            var fusion = new CampaignStoryPresentation(LevelId.N3);
            offline.ObserveMission(authority.Snapshot);
            var ids = definitions.Select(item => item.Id).ToArray();
            Assert.That(replica.TryApply(definitions, ids, 0, 1, 0), Is.True);
            fusion.ObserveMission(replica.Snapshot);
            authority.SnapshotChanged += offline.ObserveMission;
            for (int i = 0; i < definitions.Length; ++i)
            {
                Assert.That(authority.TryValidate(new ValidatedMilestone(definitions[i].Id, definitions[i].Source, 1, (ulong)(i + 1))), Is.True);
                Assert.That(replica.TryApply(definitions, ids, (byte)((1 << (i + 1)) - 1), 1, authority.Snapshot.Revision), Is.True);
                fusion.ObserveMission(replica.Snapshot);
                Assert.That(Drain(fusion), Is.EqualTo(Drain(offline)));
            }
        }
    }
}
