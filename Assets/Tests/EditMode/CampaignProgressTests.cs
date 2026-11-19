using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignProgressTests
    {
        private CampaignData _data;
        private CampaignMemoryStore _store;
        [SetUp] public void SetUp() { _data = CampaignTestObjects.Catalog(); _store = new CampaignMemoryStore(); }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_data);

        [Test]
        public void ArrivalQueuesProgressButSavesOnlyWhenExplicitlyFlushedOutsideSimulation()
        {
            var progress = new CampaignProgress(_data, _store);
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N1));
            Assert.That(progress.HasProgress, Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), sceneReady: false), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), sceneReady: true), Is.True);
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
            Assert.That(progress.Flush(), Is.True);
            Assert.That(_store.Value, Is.EqualTo("1|fracture|N2"));
            Assert.That(_store.Saves, Is.EqualTo(1));
            progress.Flush();
            Assert.That(_store.Saves, Is.EqualTo(1));
        }

        [Test]
        public void ReplayNewCampaignOrRestartNeverLowersTheMaximum()
        {
            _store.Value = "1|fracture|N3";
            var progress = new CampaignProgress(_data, _store);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(), true), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N3), true), Is.False);
            progress.Flush();
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N3));
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
        }

        [Test]
        public void MaximumUsesCatalogOrderInsteadOfEnumOrBuildIndex()
        {
            CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
            {
                new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                new CampaignLevelConfig(LevelId.N3, "N3", CampaignTestObjects.N3Path),
                new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, final: true)
            });
            var progress = new CampaignProgress(_data, _store);
            progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N3), true), Is.False);
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N2));
        }

        [Test]
        public void InvalidForeignDisabledAndQaArrivalsNeverWrite()
        {
            CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
            {
                new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, enabled: false)
            });
            var progress = new CampaignProgress(_data, _store);
            Assert.That(progress.RecordArrival(default, true), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(writes: false), true), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true), Is.False);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(LevelId.N5), true), Is.False);
            Assert.That(progress.RecordArrival(new CampaignLaunchContext(Guid.NewGuid(), "otra", LevelId.N1), true), Is.False);
            progress.Flush();
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
        }

        [TestCase("basura"), TestCase("1|otra|N2"), TestCase("1|fracture|None")]
        [TestCase("1|fracture|N99"), TestCase("1|fracture|999"), TestCase("1|fracture|2")]
        [TestCase("1|fracture|N2|extra"), TestCase("0|fracture|N2")]
        public void CorruptOrForeignProgressFallsBackToN1WithoutWritingOnRead(string value)
        {
            _store.Value = value;
            var progress = new CampaignProgress(_data, _store);
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N1));
            Assert.That(progress.HasProgress, Is.False);
            Assert.That(progress.Message, Does.Contain("inválido"));
            progress.Flush();
            Assert.That(_store.Value, Is.EqualTo(value));
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
        }

        [Test]
        public void MissingRecordHasNoWarningAndFirstValidN1ArrivalCreatesSave()
        {
            var progress = new CampaignProgress(_data, _store);
            Assert.That(progress.Message, Is.Empty);
            progress.RecordArrival(CampaignTestObjects.Context(), true);
            progress.Flush();
            Assert.That(_store.Value, Is.EqualTo("1|fracture|N1"));
        }

        [Test]
        public void FutureSchemaIsPreservedEvenAfterValidLocalArrivals()
        {
            _store.Value = "2|fracture|N3|datos-futuros";
            var progress = new CampaignProgress(_data, _store);
            progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
            Assert.That(progress.Flush(), Is.False);
            Assert.That(progress.IsReadOnly, Is.True);
            Assert.That(progress.Message, Does.Contain("posterior"));
            Assert.That(_store.Value, Is.EqualTo("2|fracture|N3|datos-futuros"));
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
        }

        [Test]
        public void KnownButUnavailableLevelIsPreservedForMenuExplanation()
        {
            _store.Value = "1|fracture|N2";
            CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
            {
                new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, enabled: false)
            });
            var progress = new CampaignProgress(_data, _store);
            progress.RecordArrival(CampaignTestObjects.Context(), true);
            progress.Flush();
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N2));
            Assert.That(progress.HasProgress, Is.True);
            Assert.That(_store.Value, Is.EqualTo("1|fracture|N2"));
            Assert.That(_store.Saves, Is.Zero);
        }

        [Test]
        public void KnownLevelOmittedFromCatalogIsUnavailableRatherThanCorruptAndCannotBeOverwritten()
        {
            _store.Value = "1|fracture|N3";
            CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
            { new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path) });
            var progress = new CampaignProgress(_data, _store);
            var menu = new CampaignMenuPresentation(_data, new CampaignLoaderDouble(), progress.HighestReached, progress.HasProgress);
            Assert.That(progress.HasProgress, Is.True);
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N3));
            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.ContinueExplanation, Does.Contain("N3 aun no disponible"));
            Assert.That(menu.CanStartNew, Is.True);
            Assert.That(progress.RecordArrival(CampaignTestObjects.Context(), true), Is.False);
            progress.Flush();
            Assert.That(_store.Value, Is.EqualTo("1|fracture|N3"));
            Assert.That(_store.Saves + _store.Writes, Is.Zero);
        }

        [TestCase(true), TestCase(false)]
        public void FailedWriteOrSaveRetainsInMemoryProgressAndAllowsExplicitRetry(bool failWrite)
        {
            _store.FailWrite = failWrite; _store.FailSave = !failWrite;
            var progress = new CampaignProgress(_data, _store);
            progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
            Assert.That(progress.Flush(), Is.False);
            Assert.That(progress.HighestReached, Is.EqualTo(LevelId.N2));
            Assert.That(progress.Message, Is.EqualTo("No se pudo guardar el progreso"));
            _store.FailWrite = _store.FailSave = false;
            Assert.That(progress.Flush(), Is.True);
            Assert.That(new CampaignProgress(_data, _store).HighestReached, Is.EqualTo(LevelId.N2));
        }

        [Test]
        public void FailedReadDoesNotOverwriteUnknownExistingProgress()
        {
            _store.FailRead = true;
            var progress = new CampaignProgress(_data, _store);
            progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
            Assert.That(progress.Flush(), Is.False);
            Assert.That(_store.Writes + _store.Saves, Is.Zero);
        }

        [Test]
        public void IndependentLocalCopiesOnlyGrantEachConfirmedArrival()
        {
            var otherStore = new CampaignMemoryStore();
            var first = new CampaignProgress(_data, _store);
            var second = new CampaignProgress(_data, otherStore);
            first.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
            second.RecordArrival(CampaignTestObjects.Context(), true);
            first.Flush(); second.Flush();
            Assert.That(new CampaignProgress(_data, _store).HighestReached, Is.EqualTo(LevelId.N2));
            Assert.That(new CampaignProgress(_data, otherStore).HighestReached, Is.EqualTo(LevelId.N1));
            // Una llegada tardía válida puede alcanzar N2 sin haber registrado N1 previamente.
            var late = new CampaignProgress(_data, new CampaignMemoryStore());
            Assert.That(late.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true), Is.True);
        }

        [Test]
        public void PlayerPrefsAdapterUsesAnInjectedQaKeyWithoutTouchingProduction()
        {
            string key = "fracture.qa.campaign." + Guid.NewGuid().ToString("N");
            string productionBefore = PlayerPrefs.GetString(CampaignProgressStore.DefaultKey, string.Empty);
            try
            {
                var store = new CampaignProgressStore(key);
                var progress = new CampaignProgress(_data, store);
                progress.RecordArrival(CampaignTestObjects.Context(LevelId.N2), true);
                progress.Flush();
                Assert.That(new CampaignProgress(_data, new CampaignProgressStore(key)).HighestReached, Is.EqualTo(LevelId.N2));
                Assert.That(PlayerPrefs.GetString(CampaignProgressStore.DefaultKey, string.Empty), Is.EqualTo(productionBefore));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }
    }
}
