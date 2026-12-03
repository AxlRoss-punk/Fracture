using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    internal static class DeviceTestData
    {
        public static DeviceAssemblyCatalog Catalog(bool grantOnPickup = true) => new DeviceAssemblyCatalog(new[]
        {
            new DeviceLevelDefinition(LevelId.N1), new DeviceLevelDefinition(LevelId.N2, LevelId.N1),
            new DeviceLevelDefinition(LevelId.N3, LevelId.N2)
        }, new[]
        {
            new DevicePieceDefinition(1001, "A", LevelId.N1, true, new[] { AbilityKind.Push },
                pickupMessage: "A recogida", grantMessage: "A instalado: Empuje (1)", nextStepText: "Recoge A",
                grantOnPickup: grantOnPickup),
            new DevicePieceDefinition(1002, "B", LevelId.N1, true, new[] { AbilityKind.Gravity },
                pickupMessage: "B recogida", grantMessage: "Ensamblado", nextStepText: "Recoge B"),
            new DevicePieceDefinition(2001, "Núcleo magnético", LevelId.N2, true, new[] { AbilityKind.Magnetism }, grantMessage: "Magnetismo (3)"),
            new DevicePieceDefinition(3001, "Núcleo de viento", LevelId.N3, true, new[] { AbilityKind.Wind }, grantMessage: "Viento (5)")
        });
        public static DeviceAssemblyRules Rules(LevelId level = LevelId.N1, bool blocking = true)
        {
            var rules = new DeviceAssemblyRules(Catalog(), level, 10, blocking);
            rules.ObservePlayer(new PlayerId(1), 1, true); rules.ObservePlayer(new PlayerId(2), 1, true);
            return rules;
        }
        public static DevicePickupReason Collect(DeviceAssemblyRules rules, ulong id, ulong player = 1,
            ulong generation = 1, ulong epoch = 0)
            => rules.TryCollect(new DevicePickupRequest(new PlayerId(player), generation,
                new DevicePickupIntent(id, epoch == 0 ? rules.Snapshot.Epoch : epoch)));
    }

    public sealed class DeviceAssemblyRulesTests
    {
        [TestCase(1001UL, 1002UL)] [TestCase(1002UL, 1001UL)]
        public void N1GrantsPushOnAAndRequiresBothPiecesInEitherOrderForAssembly(ulong first, ulong second)
        {
            var rules = DeviceTestData.Rules(); int changes = 0; rules.SnapshotChanged += _ => ++changes;
            Assert.That(rules.Snapshot.IsAssembled, Is.False);
            Assert.That(DeviceTestData.Collect(rules, first), Is.EqualTo(DevicePickupReason.Accepted));
            Assert.That(rules.Snapshot.IsAssembled, Is.False);
            Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.EqualTo(first == 1001));
            foreach (var kind in new[] { AbilityKind.Gravity, AbilityKind.Magnetism, AbilityKind.Wind })
                Assert.That(rules.Snapshot.Allows(kind), Is.False);
            Assert.That(DeviceTestData.Collect(rules, second, 2), Is.EqualTo(DevicePickupReason.Accepted));
            Assert.That(rules.Snapshot.IsAssembled, Is.True);
            Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.True);
            Assert.That(rules.Snapshot.Allows(AbilityKind.Gravity), Is.True);
            Assert.That(rules.Snapshot.Allows(AbilityKind.Magnetism), Is.False);
            Assert.That(changes, Is.EqualTo(2));
        }
        [TestCase(false, false, false, false, false, 1001UL)]
        [TestCase(true, false, true, false, false, 1002UL)]
        [TestCase(false, true, false, false, false, 1001UL)]
        [TestCase(true, true, true, true, true, 0UL)]
        public void N1TruthTableMatchesAuthorityAndReplica(bool a, bool b, bool push, bool gravity, bool assembled, ulong next)
        {
            var rules = DeviceTestData.Rules();
            if (a) DeviceTestData.Collect(rules, 1001);
            if (b) DeviceTestData.Collect(rules, 1002);
            var state = rules.Snapshot; var replica = new DeviceAssemblyReplica();
            var catalog = DeviceTestData.Catalog(); // otra composición reconstruye el catálogo desde los mismos datos
            Assert.That(replica.TryApply(catalog, state.Level, state.Epoch, true, state.Catalog.Signature,
                Enumerable.Range(0, state.Count).Select(i => state[i]).ToArray()), Is.True);
            foreach (var snapshot in new[] { state, replica.Snapshot })
            {
                Assert.That(snapshot.HasPiece(1001), Is.EqualTo(a));
                Assert.That(snapshot.HasPiece(1002), Is.EqualTo(b));
                Assert.That(snapshot.IsGranted(snapshot.Catalog.Find(1001)), Is.EqualTo(push));
                Assert.That(snapshot.IsGranted(snapshot.Catalog.Find(1002)), Is.EqualTo(gravity));
                Assert.That(snapshot.Allows(AbilityKind.Push), Is.EqualTo(push));
                Assert.That(snapshot.Allows(AbilityKind.Gravity), Is.EqualTo(gravity));
                Assert.That(snapshot.IsAssembled, Is.EqualTo(assembled));
                Assert.That(snapshot.FirstMissingRequired()?.Id ?? 0, Is.EqualTo(next));
            }
        }
        [Test]
        public void RequiredPiecesStillDeferGrantsByDefaultAndGrantPolicyIsPartOfTheSignature()
        {
            var deferred = DeviceTestData.Catalog(grantOnPickup: false); var immediate = DeviceTestData.Catalog();
            Assert.That(deferred.Find(1002).GrantOnPickup, Is.False);
            Assert.That(deferred.Signature, Is.Not.EqualTo(immediate.Signature));
            var rules = new DeviceAssemblyRules(deferred, LevelId.N1, 10);
            rules.ObservePlayer(new PlayerId(1), 1, true); DeviceTestData.Collect(rules, 1001);
            Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.False);
            var replica = new DeviceAssemblyReplica();
            Assert.That(replica.TryApply(deferred, LevelId.N1, 10, true, immediate.Signature, new[] { 1001UL }), Is.False);
            Assert.That(replica.TryApply(immediate, LevelId.N1, 10, true, immediate.Signature, new[] { 1001UL }), Is.True);
            Assert.That(replica.Snapshot.Allows(AbilityKind.Push), Is.True);
            Assert.That(replica.Snapshot.Allows(AbilityKind.Gravity), Is.False);
        }
        [Test]
        public void SimultaneousPickupHasOneAcceptanceOneRejectionAndOnePublication()
        {
            var rules = DeviceTestData.Rules(); int changes = 0; rules.SnapshotChanged += _ => ++changes;
            Assert.That(DeviceTestData.Collect(rules, 1001), Is.EqualTo(DevicePickupReason.Accepted));
            Assert.That(DeviceTestData.Collect(rules, 1001, 2), Is.EqualTo(DevicePickupReason.Duplicate));
            Assert.That(rules.Snapshot.Count, Is.EqualTo(1)); Assert.That(changes, Is.EqualTo(1));
        }
        [TestCase(LevelId.N1, AbilityKind.Push, false)] [TestCase(LevelId.N1, AbilityKind.Gravity, false)]
        [TestCase(LevelId.N2, AbilityKind.Push, true)] [TestCase(LevelId.N2, AbilityKind.Gravity, true)]
        [TestCase(LevelId.N2, AbilityKind.Magnetism, false)] [TestCase(LevelId.N2, AbilityKind.Wind, false)]
        [TestCase(LevelId.N3, AbilityKind.Push, true)] [TestCase(LevelId.N3, AbilityKind.Gravity, true)]
        [TestCase(LevelId.N3, AbilityKind.Magnetism, true)] [TestCase(LevelId.N3, AbilityKind.Wind, false)]
        public void ContinueAndTransitionAreDerivedOnlyFromArrivalLevel(LevelId level, AbilityKind ability, bool granted)
            => Assert.That(DeviceTestData.Rules(level).Snapshot.Allows(ability), Is.EqualTo(granted));

        [TestCase(LevelId.N1, 1001UL)] [TestCase(LevelId.N2, 2001UL)] [TestCase(LevelId.N3, 3001UL)]
        public void DowningAndCheckpointInvalidateOldLifeButRetainTeamPieces(LevelId level, ulong piece)
        {
            var rules = DeviceTestData.Rules(level);
            DeviceTestData.Collect(rules, piece);
            var before = rules.Snapshot;
            rules.ObservePlayer(new PlayerId(1), 2, false);
            Assert.That(DeviceTestData.Collect(rules, piece, generation: 1), Is.EqualTo(DevicePickupReason.Obsolete));
            Assert.That(DeviceTestData.Collect(rules, piece, generation: 2), Is.EqualTo(DevicePickupReason.Inactive));
            rules.ObservePlayer(new PlayerId(1), 3, true);
            rules.ObservePlayer(new PlayerId(1), 1, true); // una observación antigua no devuelve la vida anterior
            Assert.That(DeviceTestData.Collect(rules, piece, generation: 1), Is.EqualTo(DevicePickupReason.Obsolete));
            Assert.That(rules.Snapshot.HasPiece(piece), Is.True); Assert.That(rules.Snapshot.Epoch, Is.EqualTo(before.Epoch));
            Assert.That(rules.Snapshot.Count, Is.EqualTo(before.Count));
            if (level == LevelId.N1)
            {
                Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.True);
                Assert.That(rules.Snapshot.Allows(AbilityKind.Gravity), Is.False);
            }
        }
        [TestCase(LevelId.N1, 1001UL, AbilityKind.Push)]
        [TestCase(LevelId.N2, 2001UL, AbilityKind.Magnetism)]
        [TestCase(LevelId.N3, 3001UL, AbilityKind.Wind)]
        public void FullRestartRemovesOnlyCurrentLevelAndRejectsOldEpoch(LevelId level, ulong piece, AbilityKind revoked)
        {
            var rules = DeviceTestData.Rules(level);
            DeviceTestData.Collect(rules, piece);
            if (level == LevelId.N1) DeviceTestData.Collect(rules, 1002);
            ulong old = rules.Snapshot.Epoch;
            rules.RestartLevel(old + 1); rules.ObservePlayer(new PlayerId(1), 1, true);
            Assert.That(rules.Snapshot.HasPiece(piece), Is.False); Assert.That(rules.Snapshot.Allows(revoked), Is.False);
            foreach (ulong inherited in DeviceTestData.Catalog().InitialPieces(level)) Assert.That(rules.Snapshot.HasPiece(inherited), Is.True);
            Assert.That(rules.Snapshot.HasPiece(1001), Is.EqualTo(level != LevelId.N1));
            Assert.That(rules.Snapshot.HasPiece(1002), Is.EqualTo(level != LevelId.N1));
            Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.EqualTo(level != LevelId.N1));
            Assert.That(rules.Snapshot.Allows(AbilityKind.Gravity), Is.EqualTo(level != LevelId.N1));
            Assert.That(DeviceTestData.Collect(rules, piece, epoch: old), Is.EqualTo(DevicePickupReason.Obsolete));
            Assert.That(DeviceTestData.Collect(rules, piece), Is.EqualTo(DevicePickupReason.Accepted));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void LateJoinAndDisconnectNeverResetCommonState(int count)
        {
            var rules = DeviceTestData.Rules();
            if (count > 0) DeviceTestData.Collect(rules, 1001);
            if (count > 1) DeviceTestData.Collect(rules, 1002);
            rules.RemovePlayer(new PlayerId(2)); int changes = 0; rules.SnapshotChanged += _ => ++changes;
            rules.ObservePlayer(new PlayerId(2), 1, true);
            var replica = new DeviceAssemblyReplica(); var state = rules.Snapshot;
            var ids = Enumerable.Range(0, state.Count).Select(i => state[i]).ToArray();
            Assert.That(replica.TryApply(state.Catalog, state.Level, state.Epoch, true, state.Catalog.Signature, ids), Is.True);
            Assert.That(replica.Snapshot.Count, Is.EqualTo(count));
            Assert.That(replica.Snapshot.Allows(AbilityKind.Push), Is.EqualTo(count > 0));
            Assert.That(replica.Snapshot.Allows(AbilityKind.Gravity), Is.EqualTo(count == 2));
            Assert.That(replica.Snapshot.IsAssembled, Is.EqualTo(count == 2));
            Assert.That(changes, Is.Zero);
        }
        [TestCase(AbilityKind.Push)] [TestCase(AbilityKind.Gravity)] [TestCase(AbilityKind.Magnetism)]
        [TestCase(AbilityKind.Wind)] [TestCase((AbilityKind)867)]
        public void DisabledBlockingAndMissingConfigurationAllowEveryNonNoneAbility(AbilityKind kind)
        {
            Assert.That(DeviceTestData.Rules(blocking: false).Snapshot.Allows(kind), Is.True);
            Assert.That(new DeviceAssemblyRules(null, LevelId.None, 1, false).Snapshot.Allows(kind), Is.True);
            Assert.That(DeviceAssemblySnapshot.Unrestricted.Allows(kind), Is.True);
            Assert.That(DeviceAssemblySnapshot.Unrestricted.Allows(AbilityKind.None), Is.False);
        }
        [Test]
        public void StableIdsReorderingAdditionalLevelOptionalPieceAndFutureAbilityNeedNoRuleChange()
        {
            var future = (AbilityKind)867;
            var levels = new[] { new DeviceLevelDefinition(LevelId.N5, LevelId.N4), new DeviceLevelDefinition(LevelId.N4) };
            var pieces = new[]
            {
                new DevicePieceDefinition(998812, "Secreto", LevelId.N4, false, modules: new[] { "effect:scan" }, inheritOnLaterLevels: false),
                new DevicePieceDefinition(77, "Módulo", LevelId.N4, true, new[] { future }, new[] { "push:wide" }),
                new DevicePieceDefinition(80002, "Segundo", LevelId.N5, true, new[] { AbilityKind.Wind })
            };
            var catalog = new DeviceAssemblyCatalog(levels, pieces);
            var reordered = new DeviceAssemblyCatalog(levels.Reverse().ToArray(), pieces.Reverse().ToArray());
            Assert.That(catalog.Signature, Is.EqualTo(reordered.Signature));
            var rules = new DeviceAssemblyRules(catalog, LevelId.N4, 10); rules.ObservePlayer(new PlayerId(1), 1, true);
            DeviceTestData.Collect(rules, 998812);
            Assert.That(rules.Snapshot.IsAssembled, Is.False); Assert.That(rules.Snapshot.HasModule("effect:scan"), Is.True);
            Assert.That(rules.Snapshot.Allows(future), Is.False);
            DeviceTestData.Collect(rules, 77);
            Assert.That(rules.Snapshot.IsAssembled, Is.True); Assert.That(rules.Snapshot.Allows(future), Is.True);
            Assert.That(rules.Snapshot.HasModule("push:wide"), Is.True);
            rules.RestartLevel(11);
            Assert.That(rules.Snapshot.HasModule("effect:scan"), Is.False);
            var next = new DeviceAssemblyRules(catalog, LevelId.N5, 12);
            Assert.That(next.Snapshot.Allows(future), Is.True); Assert.That(next.Snapshot.HasPiece(998812), Is.False);
            Assert.That(next.Snapshot.Allows(AbilityKind.Wind), Is.False);
        }
        [TestCase(0UL, DevicePickupReason.Invalid)] [TestCase(555UL, DevicePickupReason.Invalid)]
        [TestCase(2001UL, DevicePickupReason.WrongLevel)]
        public void UnknownAndOtherLevelPiecesNeverPublish(ulong id, DevicePickupReason reason)
        {
            var rules = DeviceTestData.Rules(); int changes = 0; rules.SnapshotChanged += _ => ++changes;
            Assert.That(DeviceTestData.Collect(rules, id), Is.EqualTo(reason)); Assert.That(changes, Is.Zero);
        }
        [Test]
        public void CatalogRejectsDuplicateIdsUnknownLevelCyclesAndCapacityOverflow()
        {
            var levels = new[] { new DeviceLevelDefinition(LevelId.N1) };
            var piece = new DevicePieceDefinition(1, "A", LevelId.N1, true);
            Assert.Throws<ArgumentException>(() => new DeviceAssemblyCatalog(levels, new[] { piece, piece }));
            Assert.Throws<ArgumentException>(() => new DeviceAssemblyCatalog(levels, new[] { new DevicePieceDefinition(2, "X", LevelId.N2, true) }));
            Assert.Throws<ArgumentException>(() => new DeviceAssemblyCatalog(new[] { new DeviceLevelDefinition(LevelId.N1, LevelId.N2), new DeviceLevelDefinition(LevelId.N2, LevelId.N1) }, new[] { piece }));
            Assert.Throws<ArgumentException>(() => new DeviceAssemblyCatalog(levels,
                Enumerable.Range(1, 33).Select(i => new DevicePieceDefinition((ulong)i, "X", LevelId.N1, false)).ToArray()));
            var maximum = new DeviceAssemblyCatalog(levels, Enumerable.Range(1, 32)
                .Select(i => new DevicePieceDefinition((ulong)i, "X", LevelId.N1, false)).ToArray());
            Assert.That(maximum.Count, Is.EqualTo(DeviceAssemblyCatalog.Capacity));
        }
        [Test]
        public void ReplicaRejectsForeignCatalogDuplicatesInvalidIdsAndOldEpoch()
        {
            var catalog = DeviceTestData.Catalog(); var replica = new DeviceAssemblyReplica();
            Assert.That(replica.TryApply(catalog, LevelId.N1, 10, true, catalog.Signature, new[] { 1001UL }), Is.True);
            Assert.That(replica.TryApply(catalog, LevelId.N1, 9, true, catalog.Signature, new[] { 1001UL, 1002UL }), Is.False);
            Assert.That(replica.TryApply(catalog, LevelId.N1, 10, true, 0, new[] { 1001UL }), Is.False);
            Assert.That(replica.TryApply(catalog, LevelId.N1, 10, true, catalog.Signature, new[] { 1001UL, 1001UL }), Is.False);
            Assert.That(replica.TryApply(catalog, LevelId.N1, 10, true, catalog.Signature, new[] { 7001UL }), Is.False);
            Assert.That(replica.TryApply(catalog, LevelId.N1, 10, true, catalog.Signature, new[] { 2001UL }), Is.False);
            Assert.That(replica.Snapshot.Count, Is.EqualTo(1));
            replica.Clear(); // otra sala/otro host puede empezar su contador por debajo de la sala anterior
            Assert.That(replica.TryApply(catalog, LevelId.N1, 1, true, catalog.Signature, Array.Empty<ulong>()), Is.True);
        }
        [Test]
        public void SelectionCannotSelectLockedBindingsAndExtendsToAnArbitraryAbilityId()
        {
            var rules = DeviceTestData.Rules(); var selection = new AbilitySelection(); int changes = 0;
            selection.SelectedAbilityChanged += _ => ++changes;
            selection.SetMagnetismAvailable(true); selection.SetWindAvailable(true); selection.SetPermissions(rules.Snapshot);
            selection.SelectPrevious(); selection.SelectNext(); selection.SelectMagnetism(); selection.SelectWind();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.None)); Assert.That(changes, Is.EqualTo(1));
            DeviceTestData.Collect(rules, 1001); selection.SetPermissions(rules.Snapshot);
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.Select(AbilityKind.Gravity); selection.SelectNext(); selection.SelectPrevious();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            DeviceTestData.Collect(rules, 1002); selection.SetPermissions(rules.Snapshot);
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push)); selection.SelectNext();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity)); selection.SelectWind();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            selection.SetPermissions(DeviceAssemblySnapshot.Unrestricted); selection.SetAvailable((AbilityKind)867, true);
            selection.Select((AbilityKind)867); Assert.That(selection.Selected, Is.EqualTo((AbilityKind)867));
            selection.SetPermissions(rules.Snapshot); Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
        }
        [Test]
        public void PreviousSnapshotsAndCopiedCatalogTablesRemainImmutable()
        {
            var rules = DeviceTestData.Rules(); var before = rules.Snapshot;
            DeviceTestData.Collect(rules, 1001); Assert.That(before.HasPiece(1001), Is.False);
            var grants = before.Catalog.Find(1001).Abilities; grants[0] = AbilityKind.Wind;
            Assert.That(before.Catalog.Find(1001).Grants(AbilityKind.Push), Is.True);
        }
    }
}
