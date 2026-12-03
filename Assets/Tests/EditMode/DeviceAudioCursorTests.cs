using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class DeviceAudioCursorTests
    {
        [TestCase(1001UL, 1002UL)] [TestCase(1002UL, 1001UL)]
        public void BothPickupOrdersEmitEachCollectionAssemblyAndGrantedPieceExactlyOnce(ulong first, ulong second)
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceAudioCursor();
            var events = new List<DeviceFeedbackKind>(); cursor.Observe(rules.Snapshot, events.Add);
            Assert.That(events, Is.Empty);
            DeviceTestData.Collect(rules, first); cursor.Observe(rules.Snapshot, events.Add);
            CollectionAssert.AreEqual(first == 1001
                ? new[] { DeviceFeedbackKind.PieceCollected, DeviceFeedbackKind.AbilityInstalled }
                : new[] { DeviceFeedbackKind.PieceCollected }, events);
            events.Clear();
            DeviceTestData.Collect(rules, second); cursor.Observe(rules.Snapshot, events.Add);
            CollectionAssert.AreEqual(first == 1001
                ? new[] { DeviceFeedbackKind.PieceCollected, DeviceFeedbackKind.Assembled, DeviceFeedbackKind.AbilityInstalled }
                : new[] { DeviceFeedbackKind.PieceCollected, DeviceFeedbackKind.Assembled,
                    DeviceFeedbackKind.AbilityInstalled, DeviceFeedbackKind.AbilityInstalled }, events);
            events.Clear();
            Assert.That(DeviceTestData.Collect(rules, second, player: 2), Is.EqualTo(DevicePickupReason.Duplicate));
            cursor.Observe(rules.Snapshot, events.Add); Assert.That(events, Is.Empty);
        }

        [Test]
        public void CoalescedHostSnapshotsEmitBothPickupsAndMatchHostEventCountsOnEachPeer()
        {
            var rules = DeviceTestData.Rules(); var host = new DeviceAudioCursor();
            var client = new DeviceAudioCursor(); var hostEvents = new List<DeviceFeedbackKind>();
            var clientEvents = new List<DeviceFeedbackKind>();
            host.Observe(rules.Snapshot, hostEvents.Add); client.Observe(rules.Snapshot, clientEvents.Add);
            DeviceTestData.Collect(rules, 1002, player: 2); host.Observe(rules.Snapshot, hostEvents.Add);
            DeviceTestData.Collect(rules, 1001); host.Observe(rules.Snapshot, hostEvents.Add);
            var replica = new DeviceAssemblyReplica(); var state = rules.Snapshot;
            Assert.That(replica.TryApply(state.Catalog, state.Level, state.Epoch, true, state.Catalog.Signature,
                Enumerable.Range(0, state.Count).Select(i => state[i]).ToArray()), Is.True);
            client.Observe(replica.Snapshot, clientEvents.Add); client.Observe(replica.Snapshot, clientEvents.Add);
            CollectionAssert.AreEquivalent(hostEvents, clientEvents);
            Assert.That(clientEvents.Count, Is.EqualTo(5));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void LateJoinPendingBaselineAndRebindingDoNotReplayHistory(int count)
        {
            var rules = DeviceTestData.Rules();
            if (count > 0) DeviceTestData.Collect(rules, 1001);
            if (count > 1) DeviceTestData.Collect(rules, 1002);
            var cursor = new DeviceAudioCursor(); var events = new List<DeviceFeedbackKind>();
            cursor.Observe(new DeviceAssemblySnapshot(rules.Snapshot.Catalog, LevelId.N1, 0, true, null), events.Add);
            cursor.Observe(rules.Snapshot, events.Add);
            cursor.Clear(); cursor.Observe(rules.Snapshot, events.Add);
            Assert.That(events, Is.Empty);
            if (count < 2)
            {
                DeviceTestData.Collect(rules, count == 0 ? 1001UL : 1002UL);
                cursor.Observe(rules.Snapshot, events.Add);
                Assert.That(events.Count(e => e == DeviceFeedbackKind.PieceCollected), Is.EqualTo(1));
            }
        }

        [TestCase(LevelId.N2, 2001UL)] [TestCase(LevelId.N3, 3001UL)]
        public void InheritedPiecesAreSilentAndCurrentCoreIsInstalledOnce(LevelId level, ulong core)
        {
            var rules = DeviceTestData.Rules(level); var cursor = new DeviceAudioCursor();
            var events = new List<DeviceFeedbackKind>(); cursor.Observe(rules.Snapshot, events.Add);
            Assert.That(events, Is.Empty);
            DeviceTestData.Collect(rules, core); cursor.Observe(rules.Snapshot, events.Add);
            CollectionAssert.AreEqual(new[] { DeviceFeedbackKind.PieceCollected, DeviceFeedbackKind.Assembled,
                DeviceFeedbackKind.AbilityInstalled }, events);
            events.Clear(); cursor.Observe(rules.Snapshot, events.Add); Assert.That(events, Is.Empty);
            rules.RestartLevel(11); cursor.Observe(rules.Snapshot, events.Add); Assert.That(events, Is.Empty);
            rules.ObservePlayer(new PlayerId(1), 1, true); DeviceTestData.Collect(rules, core);
            cursor.Observe(rules.Snapshot, events.Add); Assert.That(events.Count, Is.EqualTo(3));
        }

        [Test]
        public void RepeatedOrOlderPhotosOfTheSameEpochCannotReplayAlreadySeenEvents()
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceAudioCursor();
            var events = new List<DeviceFeedbackKind>(); var empty = rules.Snapshot;
            cursor.Observe(empty, events.Add);
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            cursor.Observe(rules.Snapshot, events.Add); events.Clear();
            cursor.Observe(empty, events.Add); cursor.Observe(rules.Snapshot, events.Add);
            Assert.That(events, Is.Empty);
        }

        [Test]
        public void OptionalAbilityPieceInstallsIndependentlyWithoutAssemblingRequiredPieces()
        {
            var catalog = new DeviceAssemblyCatalog(new[] { new DeviceLevelDefinition(LevelId.N1) }, new[]
            {
                new DevicePieceDefinition(1, "Armazón", LevelId.N1, true),
                new DevicePieceDefinition(2, "Núcleo opcional", LevelId.N1, false, new[] { (AbilityKind)867 }),
                new DevicePieceDefinition(3, "Adorno", LevelId.N1, false)
            });
            var rules = new DeviceAssemblyRules(catalog, LevelId.N1, 10);
            rules.ObservePlayer(new PlayerId(1), 1, true);
            var cursor = new DeviceAudioCursor(); var events = new List<DeviceFeedbackKind>();
            cursor.Observe(rules.Snapshot, events.Add); DeviceTestData.Collect(rules, 2);
            cursor.Observe(rules.Snapshot, events.Add);
            CollectionAssert.AreEqual(new[] { DeviceFeedbackKind.PieceCollected, DeviceFeedbackKind.AbilityInstalled }, events);
            events.Clear(); DeviceTestData.Collect(rules, 3); cursor.Observe(rules.Snapshot, events.Add);
            CollectionAssert.AreEqual(new[] { DeviceFeedbackKind.PieceCollected }, events);
        }

        [Test]
        public void DisabledBlockingReleaseAndCatalogReconstructionAreSilent()
        {
            var cursor = new DeviceAudioCursor(); var events = new List<DeviceFeedbackKind>();
            var rules = DeviceTestData.Rules(); cursor.Observe(rules.Snapshot, events.Add);
            DeviceTestData.Collect(rules, 1001);
            cursor.Observe(DeviceAssemblySnapshot.Unrestricted, events.Add);
            cursor.Observe(rules.Snapshot, events.Add);
            var disabled = DeviceTestData.Rules(blocking: false).Snapshot;
            cursor.Observe(disabled, events.Add);
            var other = new DeviceAssemblyCatalog(new[] { new DeviceLevelDefinition(LevelId.N1) },
                new[] { new DevicePieceDefinition(999, "Otro catálogo", LevelId.N1, true, new[] { AbilityKind.Push }) });
            cursor.Observe(new DeviceAssemblySnapshot(other, LevelId.N1, 10, true, new[] { 999UL }), events.Add);
            Assert.That(events, Is.Empty);
        }

        [Test]
        public void CustomGrantControlsAreReadFromDataAndArePartOfTheCatalogSignature()
        {
            const string controls = "Núcleo magnético: 3 + / 4 −, clic carga, clic derecho retira";
            var levels = new[] { new DeviceLevelDefinition(LevelId.N2) };
            var before = new DeviceAssemblyCatalog(levels, new[] {
                new DevicePieceDefinition(1, "Núcleo", LevelId.N2, true, new[] { AbilityKind.Magnetism }, grantMessage: "Anterior") });
            var after = new DeviceAssemblyCatalog(levels, new[] {
                new DevicePieceDefinition(1, "Núcleo", LevelId.N2, true, new[] { AbilityKind.Magnetism }, grantMessage: controls) });
            Assert.That(after.Signature, Is.Not.EqualTo(before.Signature));
            var rules = new DeviceAssemblyRules(after, LevelId.N2, 10);
            rules.ObservePlayer(new PlayerId(1), 1, true);
            var messages = new DeviceMessageCursor(); messages.Observe(rules.Snapshot);
            DeviceTestData.Collect(rules, 1);
            Assert.That(messages.Observe(rules.Snapshot), Is.EqualTo(controls));
            var replica = new DeviceAssemblyReplica();
            Assert.That(replica.TryApply(before, LevelId.N2, 10, true, after.Signature, new[] { 1UL }), Is.False);
        }
    }
}
