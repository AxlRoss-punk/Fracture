using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveStoreTests
    {
        private sealed class MemorySlots : ICampaignSaveSlotStorage
        {
            public readonly Dictionary<string, byte[]> Data = new Dictionary<string, byte[]>();
            public bool FailWrite, FailRead, CorruptWrite, FailVerification;
            private bool _justWrote;
            public byte[] Read(string key)
            {
                if (FailRead || (FailVerification && _justWrote)) { _justWrote = false; throw new IOException("read"); }
                return Data.TryGetValue(key, out var bytes) ? (byte[])bytes.Clone() : null;
            }
            public void WriteAtomic(string key, byte[] bytes)
            {
                if (FailWrite) throw new IOException("write");
                Data[key] = CorruptWrite ? bytes.Take(bytes.Length / 2).ToArray() : (byte[])bytes.Clone();
                _justWrote = true;
            }
        }
        private static CampaignSaveStore Store(ICampaignSaveSlotStorage slots, bool authority = true)
            => new CampaignSaveStore(slots, new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, authority);
        [Test]
        public void AlternatesSlotsAndPersistsCurrentLivesWithoutReplacingStationPhoto()
        {
            var slots = new MemorySlots(); var store = Store(slots);
            for (ulong revision = 1; revision <= 3; ++revision)
            {
                Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: revision, lives: 4 - (int)revision), out var message), Is.True);
                Assert.That(message, Is.EqualTo("Guardado"));
            }
            Assert.That(slots.Data.Count, Is.EqualTo(2));
            var freshProcess = Store(slots).Load();
            Assert.That(freshProcess.Document.Revision, Is.EqualTo(3));
            Assert.That(freshProcess.Document.Run.Lives, Is.EqualTo(1));
            Assert.That(freshProcess.Document.Station.Revision, Is.EqualTo(1));
            Assert.That(freshProcess.Document.Station.EnergyFor(CampaignPlayerRole.Host), Is.EqualTo(65));
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 4, lives: 0), out _), Is.True);
            Assert.That(Store(slots).Load().Document.Run.Recovery, Is.EqualTo(CampaignRecoveryPhase.GameOver));
        }
        [Test]
        public void CorruptNewestRecordFallsBackToPreviousValidSlotAndCanBeReplaced()
        {
            var slots = new MemorySlots(); var store = Store(slots);
            store.TrySave(CampaignSaveTestData.Document(), out _);
            store.TrySave(CampaignSaveTestData.Document(revision: 2), out _);
            slots.Data[CampaignSaveStore.DefaultPrefix + "1"][20] ^= 1;
            var recovered = Store(slots).Load();
            Assert.That(recovered.Status, Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(recovered.RecoveredPrevious, Is.True); Assert.That(recovered.Document.Revision, Is.EqualTo(1));
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 3), out _), Is.True);
            Assert.That(store.Load().Document.Revision, Is.EqualTo(3));
        }
        [Test]
        public void FailedAtomicWriteLeavesPreviousBytesAndDoesNotConfirm()
        {
            var slots = new MemorySlots(); var store = Store(slots); store.TrySave(CampaignSaveTestData.Document(), out _);
            byte[] previous = (byte[])slots.Data[CampaignSaveStore.DefaultPrefix + "0"].Clone();
            slots.FailWrite = true;
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 2), out var message), Is.False);
            Assert.That(message, Is.EqualTo("No se pudo guardar")); Assert.That(slots.Data.Count, Is.EqualTo(1));
            Assert.That(slots.Data[CampaignSaveStore.DefaultPrefix + "0"], Is.EqualTo(previous));
            Assert.That(Store(slots).Load().Document.Revision, Is.EqualTo(1));
        }
        [Test]
        public void FaultyBackendTruncationIsDetectedByReadbackAndPreviousSlotSurvives()
        {
            var slots = new MemorySlots(); var store = Store(slots); store.TrySave(CampaignSaveTestData.Document(), out _);
            slots.CorruptWrite = true;
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 2), out var message), Is.False);
            Assert.That(message, Is.EqualTo("No se pudo guardar"));
            Assert.That(Store(slots).Load().Document.Revision, Is.EqualTo(1));
        }
        [Test]
        public void FailedFinalReadNeverConfirmsAndRetainsPreviousValidSlot()
        {
            var slots = new MemorySlots(); var store = Store(slots); store.TrySave(CampaignSaveTestData.Document(), out _);
            slots.FailVerification = true;
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 2), out var message), Is.False);
            Assert.That(message, Is.EqualTo("No se pudo guardar"));
            Assert.That(CampaignSaveCodec.Decode(slots.Data[CampaignSaveStore.DefaultPrefix + "0"], out var previous), Is.EqualTo(CampaignSaveReadStatus.Valid));
            Assert.That(previous.Revision, Is.EqualTo(1));
        }
        [TestCase(0)] [TestCase(1)]
        public void FutureVersionInEitherSlotBlocksAllWritesEvenWithAnotherValidRecord(int futureSlot)
        {
            var slots = new MemorySlots();
            slots.Data[CampaignSaveStore.DefaultPrefix + (1 - futureSlot)] = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            byte[] future = CampaignSaveCodec.Encode(CampaignSaveTestData.Document(revision: 2));
            Array.Copy(BitConverter.GetBytes(999), 0, future, 4, 4);
            slots.Data[CampaignSaveStore.DefaultPrefix + futureSlot] = future;
            var store = Store(slots);
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.FutureVersion));
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 3), out _), Is.False);
            Assert.That(slots.Data[CampaignSaveStore.DefaultPrefix + futureSlot], Is.EqualTo(future));
        }
        [Test]
        public void CorruptUnreadableOrAmbiguousDataDoesNotBecomeEmptyOrOverwriteable()
        {
            var slots = new MemorySlots(); var store = Store(slots);
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Missing));
            slots.Data[CampaignSaveStore.DefaultPrefix + "0"] = new byte[] { 1, 2, 3 };
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            Assert.That(store.TrySave(CampaignSaveTestData.Document(), out _), Is.False);
            slots.Data[CampaignSaveStore.DefaultPrefix + "0"] = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            slots.FailRead = true;
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.IoFailure));
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 2), out _), Is.False);
            slots.FailRead = false;
            slots.Data[CampaignSaveStore.DefaultPrefix + "1"] = CampaignSaveCodec.Encode(CampaignSaveTestData.Document(lives: 2));
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Corrupt));
        }
        [Test]
        public void InvalidContentClientAndNonIncreasingRevisionsCannotWrite()
        {
            var slots = new MemorySlots(); var store = Store(slots);
            Assert.That(Store(slots, false).TrySave(CampaignSaveTestData.Document(), out _), Is.False);
            Assert.That(store.TrySave(CampaignSaveTestData.Document(station: 999), out _), Is.False);
            Assert.That(slots.Data, Is.Empty);
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 4), out _), Is.True);
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 3), out _), Is.False);
            Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: 4), out _), Is.False);
            var incompatible = new MemorySlots();
            incompatible.Data[CampaignSaveStore.DefaultPrefix + "0"] = CampaignSaveCodec.Encode(CampaignSaveTestData.Document(station: 999));
            Assert.That(Store(incompatible).Load().Status, Is.EqualTo(CampaignSaveReadStatus.Corrupt));
            Assert.That(Store(incompatible).TrySave(CampaignSaveTestData.Document(revision: 5), out _), Is.False);
        }
        [Test]
        public void V1ImportIsExplicitAndOnlyPermittedWhenV2IsMissing()
        {
            var slots = new MemorySlots(); var store = Store(slots); var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            string v1 = "1|campaign|N3";
            Assert.That(store.Load().Status, Is.EqualTo(CampaignSaveReadStatus.Missing));
            Assert.That(rules.TryImportV1(v1, CampaignSaveTestData.RunGuid, "import", out var imported, out _), Is.True);
            Assert.That(store.TryImportV1(imported, out _), Is.True);
            Assert.That(store.TryImportV1(imported, out _), Is.False);
            Assert.That(Store(slots).Load().Document.Station.ImportedFromV1, Is.True);
            Assert.That(v1, Is.EqualTo("1|campaign|N3"));
            Assert.That(slots.Data.Keys.All(key => key.StartsWith(CampaignSaveStore.DefaultPrefix)), Is.True);
        }
        [Test]
        public void ImportCannotReplaceCorruptFutureOrValidV2Data()
        {
            var rules = new CampaignSaveRules(CampaignSaveTestData.Content());
            Assert.That(rules.TryImportV1("1|campaign|N2", CampaignSaveTestData.RunGuid, "import", out var imported, out _), Is.True);
            foreach (byte[] existing in new[] { new byte[] { 1, 2, 3 },
                CampaignSaveCodec.Encode(CampaignSaveTestData.Document(revision: 2)) })
            {
                var slots = new MemorySlots(); slots.Data[CampaignSaveStore.DefaultPrefix + "0"] = existing;
                Assert.That(Store(slots).TryImportV1(imported, out _), Is.False);
                Assert.That(slots.Data[CampaignSaveStore.DefaultPrefix + "0"], Is.EqualTo(existing));
            }
            byte[] future = CampaignSaveCodec.Encode(CampaignSaveTestData.Document());
            Array.Copy(BitConverter.GetBytes(3), 0, future, 4, 4);
            var futureSlots = new MemorySlots(); futureSlots.Data[CampaignSaveStore.DefaultPrefix + "1"] = future;
            Assert.That(Store(futureSlots).TryImportV1(imported, out _), Is.False);
        }
        [Test]
        public void FileBackendPublishesAndReplacesWholeRecordsAndIgnoresAbandonedTemporary()
        {
            string directory = Path.Combine(Environment.CurrentDirectory, "Temp", "D058-B4-file-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var backend = new CampaignFileSlotStorage(directory); var store = Store(backend);
            try
            {
                for (ulong revision = 1; revision <= 3; ++revision)
                    Assert.That(store.TrySave(CampaignSaveTestData.Document(revision: revision), out _), Is.True);
                File.WriteAllBytes(Path.Combine(directory, CampaignSaveStore.DefaultPrefix + "0.abandoned.tmp"), new byte[] { 1 });
                Assert.That(Store(new CampaignFileSlotStorage(directory)).Load().Document.Revision, Is.EqualTo(3));
                Assert.Throws<ArgumentException>(() => backend.WriteAtomic(CampaignSaveStore.DefaultPrefix + "0", new byte[] { 1 }));
                Assert.That(store.Load().Document.Revision, Is.EqualTo(3));
                Assert.Throws<ArgumentException>(() => backend.Read(CampaignSaveStore.DefaultPrefix + "../escape"));
                Assert.Throws<ArgumentException>(() => backend.Read("fracture.campaign.progress.v1"));
            }
            finally
            {
                // Archivos propios del ensayo; no se borran carpetas del proyecto.
                foreach (string file in Directory.GetFiles(directory)) File.Delete(file);
            }
        }
    }
}
