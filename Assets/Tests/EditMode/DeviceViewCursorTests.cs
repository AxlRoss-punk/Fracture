using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class DeviceViewCursorTests
    {
        [TestCase(true)] [TestCase(false)]
        public void ReplicaSuppressesInitialStateAndEmitsOnlyNewAcceptedResults(bool accepted)
        {
            var cursor = new DeviceConfirmationCursor();
            Assert.That(cursor.Observe(10, 5, true), Is.False);
            Assert.That(cursor.Observe(10, 6, accepted), Is.EqualTo(accepted));
            Assert.That(cursor.Observe(10, 6, true), Is.False);
            Assert.That(cursor.Observe(10, 5, true), Is.False);
            Assert.That(cursor.Observe(10, 0, true), Is.False);
        }
        [TestCase(false, true)] [TestCase(true, false)] [TestCase(false, false)]
        public void RemoteOrStaleConfirmationIsConsumedEvenIfItLaterBecomesLocalOrFresh(bool local, bool fresh)
        {
            var cursor = new DeviceConfirmationCursor(); cursor.Observe(2, 0, false);
            Assert.That(cursor.Observe(2, 1, true, local, fresh), Is.False);
            Assert.That(cursor.Observe(2, 1, true), Is.False);
            Assert.That(cursor.Observe(2, 2, true), Is.True);
        }
        [Test]
        public void RestartRebindAndOldEpochDoNotReplayResults()
        {
            var cursor = new DeviceConfirmationCursor(); cursor.Observe(10, 0, false);
            Assert.That(cursor.Observe(10, 2, true), Is.True);
            Assert.That(cursor.Observe(11, 9, true), Is.False);
            Assert.That(cursor.Observe(10, 999, true), Is.False);
            Assert.That(cursor.Observe(11, 10, true), Is.True);
            cursor.Reset(); Assert.That(cursor.Observe(11, 10, true), Is.False);
        }
        [Test]
        public void OfflineLiveEventsAcceptFirstSuccessAndConsumeRejectionsWithoutPulse()
        {
            var cursor = new DeviceConfirmationCursor(false);
            Assert.That(cursor.Observe(1, 1, false), Is.False);
            Assert.That(cursor.Observe(1, 1, true), Is.False);
            Assert.That(cursor.Observe(1, 2, true), Is.True);
            Assert.That(cursor.Observe(1, 2, true), Is.False);
            Assert.That(new DeviceConfirmationCursor(false).Observe(1, 1, true), Is.True);
        }
        [Test]
        public void OnlyConfirmedFilterCanStartAPulse()
        {
            var data = new DeviceViewSettings { BreathPosition = Vector3.zero, BreathRotation = Vector3.zero };
            var motion = new DeviceViewMotion(); var cursor = new DeviceConfirmationCursor();
            foreach (var version in new[] { 0UL, 1UL, 1UL, 2UL })
                if (cursor.Observe(1, version, false)) motion.Confirm();
            Assert.That(motion.Step(Vector3.zero, false, 0, data).Position.z, Is.Zero);
            if (cursor.Observe(1, 3, true)) motion.Confirm();
            Assert.That(motion.Step(Vector3.zero, false, 0, data).Position.z, Is.EqualTo(data.PulsePosition.z));
        }
        [TestCase(1001UL, 1002UL)] [TestCase(1002UL, 1001UL)]
        public void EachLivePieceSnapsOnceAndAssemblyIsNotRepeated(ulong first, ulong second)
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceAssemblyViewCursor(); var snapped = new List<ulong>();
            Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            DeviceTestData.Collect(rules, first); Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            DeviceTestData.Collect(rules, second); Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.True);
            Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            Assert.That(snapped, Is.EqualTo(new[] { first, second }));
        }
        [Test]
        public void PartialReconstructionDoesNotRearmAnAlreadySnappedPiece()
        {
            var rules = DeviceTestData.Rules(); var cursor = new DeviceAssemblyViewCursor(); var snapped = new List<ulong>();
            var empty = rules.Snapshot; cursor.Observe(empty, snapped.Add);
            DeviceTestData.Collect(rules, 1001); cursor.Observe(rules.Snapshot, snapped.Add);
            cursor.Observe(empty, snapped.Add); cursor.Observe(rules.Snapshot, snapped.Add);
            Assert.That(snapped, Is.EqualTo(new[] { 1001UL }));
        }
        [TestCase(LevelId.N1)] [TestCase(LevelId.N2)] [TestCase(LevelId.N3)]
        public void LateJoinReenableAndNewEpochAreSilentBases(LevelId level)
        {
            var rules = DeviceTestData.Rules(level); var cursor = new DeviceAssemblyViewCursor(); var snapped = new List<ulong>();
            cursor.Observe(new DeviceAssemblySnapshot(rules.Snapshot.Catalog, level, 0, true, null), snapped.Add);
            var piece = rules.Snapshot.FirstMissingRequired(); DeviceTestData.Collect(rules, piece.Id);
            Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            cursor.Clear(); Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            rules.RestartLevel(11); Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.False);
            Assert.That(snapped, Is.Empty);
        }
        [Test]
        public void CoalescedPickupsAnimateBothNewPiecesButInheritedPiecesStayStill()
        {
            var rules = DeviceTestData.Rules(LevelId.N2); var cursor = new DeviceAssemblyViewCursor(); var snapped = new List<ulong>();
            cursor.Observe(rules.Snapshot, snapped.Add);
            DeviceTestData.Collect(rules, 2001); Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.True);
            Assert.That(snapped, Is.EqualTo(new[] { 2001UL }));
            rules = DeviceTestData.Rules(); cursor.Clear(); snapped.Clear(); cursor.Observe(rules.Snapshot, snapped.Add);
            DeviceTestData.Collect(rules, 1001); DeviceTestData.Collect(rules, 1002);
            Assert.That(cursor.Observe(rules.Snapshot, snapped.Add), Is.True);
            Assert.That(snapped, Is.EqualTo(new[] { 1001UL, 1002UL }));
        }
        [Test]
        public void CatalogLevelAndBlockingChangesAreSilentEvenWithoutEpochChange()
        {
            var catalog = DeviceTestData.Catalog(); var cursor = new DeviceAssemblyViewCursor(); var snapped = new List<ulong>();
            cursor.Observe(new DeviceAssemblySnapshot(catalog, LevelId.N1, 10, true, null), snapped.Add);
            cursor.Observe(new DeviceAssemblySnapshot(catalog, LevelId.N2, 10, true, new[] { 1001UL, 1002UL }), snapped.Add);
            cursor.Observe(new DeviceAssemblySnapshot(null, LevelId.N2, 10, false, new[] { 2001UL }), snapped.Add);
            cursor.Observe(new DeviceAssemblySnapshot(catalog, LevelId.N2, 10, true, new[] { 1001UL, 1002UL, 2001UL }), snapped.Add);
            Assert.That(snapped, Is.Empty);
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)]
        [TestCase(AbilityKind.Magnetism)] [TestCase(AbilityKind.Wind)]
        public void EmitterUsesTheVfxPaletteAndIsBlackWhenTheDeviceLocksIt(AbilityKind kind)
        {
            Assert.That(DeviceEmitterView.ColorFor(kind, DeviceAssemblySnapshot.Unrestricted),
                Is.EqualTo(new AbilityVfxCue(kind, Vector3.zero).Color));
            Assert.That(DeviceEmitterView.ColorFor(kind, DeviceTestData.Rules().Snapshot), Is.EqualTo(Color.black));
            Assert.That(DeviceEmitterView.ColorFor(AbilityKind.None, default), Is.EqualTo(Color.black));
        }
        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)]
        public void PartialWeaponLightsOnlyGrantedAbilitiesAndFullRestartTurnsBothOff(bool a, bool b)
        {
            var rules = DeviceTestData.Rules();
            if (a) DeviceTestData.Collect(rules, 1001);
            if (b) DeviceTestData.Collect(rules, 1002);
            Assert.That(DeviceEmitterView.ColorFor(AbilityKind.Push, rules.Snapshot),
                Is.EqualTo(a ? new AbilityVfxCue(AbilityKind.Push, Vector3.zero).Color : Color.black));
            Assert.That(DeviceEmitterView.ColorFor(AbilityKind.Gravity, rules.Snapshot),
                Is.EqualTo(a && b ? new AbilityVfxCue(AbilityKind.Gravity, Vector3.zero).Color : Color.black));
            rules.RestartLevel(11);
            Assert.That(DeviceEmitterView.ColorFor(AbilityKind.Push, rules.Snapshot), Is.EqualTo(Color.black));
            Assert.That(DeviceEmitterView.ColorFor(AbilityKind.Gravity, rules.Snapshot), Is.EqualTo(Color.black));
        }
    }
}
