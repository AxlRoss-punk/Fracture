using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    internal sealed class D058PermissionSource : IAbilityPermissionSource
    {
        public AbilityPermissionSnapshot Permissions { get; private set; }
        public event Action<AbilityPermissionSnapshot> PermissionsChanged;
        public void Set(AbilityPermissionMask mask, ulong revision = 1)
        { Permissions = new AbilityPermissionSnapshot(mask, revision, new EntityId(100)); PermissionsChanged?.Invoke(Permissions); }
    }
    public sealed class CampaignRuntimePortsTests
    {
        private sealed class ResourceSource : IPlayerResourceSource
        {
            public PlayerResourceSnapshot Resources { get; private set; }
            public event Action<PlayerResourceSnapshot> ResourcesChanged;
            public ResourceSource(ulong player, float energy = 40) => Set(player, energy);
            public void Set(ulong player, float energy)
            {
                Resources = new PlayerResourceSnapshot(new PlayerId(player), 1, 1, 100, energy);
                ResourcesChanged?.Invoke(Resources);
            }
        }
        private sealed class Participant : ICampaignRestoreParticipant
        {
            public string RestoreId { get; }
            public bool Ready = true, ThrowOnApply;
            public int Lives;
            private readonly List<string> _calls;
            public Participant(string id, List<string> calls) { RestoreId = id; _calls = calls; }
            public bool PrepareRestore(in CampaignRestoreRequest request, out string diagnostic)
            { _calls.Add("prepare:" + RestoreId); diagnostic = Ready ? "" : "Pose ocupada"; return Ready; }
            public void ApplyRestore(in CampaignRestoreRequest request)
            {
                _calls.Add("apply:" + RestoreId); Lives = request.Run.Lives;
                if (ThrowOnApply) throw new InvalidOperationException("Fallo de participante");
            }
        }
        private static CampaignRestoreRequest Restore(CampaignRuntimePorts ports, ulong epoch = 2, int lives = 2)
        {
            var player = new PlayerResourceSnapshot(new PlayerId(1), 1, 1, 100, 40);
            var save = new CampaignSaveRecord("station-A", "fracture", ports.Profile.ContentVersion, ports.Profile.Signature,
                ports.RunId, LevelId.N1, 17, default, new WeaponInventorySnapshot(1, InstalledWeapons.None,
                    Array.Empty<WeaponPartSnapshot>()), new[] { player });
            return new CampaignRestoreRequest(new CampaignRunSnapshot(ports.RunId, epoch, 1, lives,
                CampaignRecoveryPhase.Restoring, save.SaveId), save);
        }
        [Test]
        public void ExplicitPermissionsRemainIndependentOfCollectedReservedAndInstalledParts()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            var source = new D058PermissionSource(); ports.BindPermissions(source);
            foreach (WeaponPartState state in Enum.GetValues(typeof(WeaponPartState)))
            {
                var inventory = new WeaponInventorySnapshot(1, InstalledWeapons.KineticGravity,
                    new[] { new WeaponPartSnapshot(1001, 1, state) });
                Assert.That(inventory.Parts.Length, Is.EqualTo(1));
                Assert.That(ports.Permissions.Allows(AbilityKind.Push), Is.False);
            }
            source.Set(AbilityPermissionMask.Push | AbilityPermissionMask.Gravity);
            Assert.That(ports.Permissions.Allows(AbilityKind.Push), Is.True);
            Assert.That(ports.Permissions.Allows(AbilityKind.Gravity), Is.True);
            ports.BindPermissions(null);
            source.Set((AbilityPermissionMask)15, 2);
            Assert.That(ports.Permissions.Allows(AbilityKind.Push), Is.False);
        }
        [Test]
        public void D058EnergyEnabledWithoutItsAdapterFailsClosed()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(CampaignSystems.Energy), 1);
            var context = ports.Context(new CommandId(new PlayerId(1), 1, 1));
            Assert.That(ports.Budget.TryReserve(context, AbilityKind.Push, out _), Is.False);
            var b0 = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            Assert.That(b0.Budget.TryReserve(context, AbilityKind.Push, out _), Is.True);
        }
        [Test]
        public void PersonalResourcePortsPublishImmediatelyReplaceTheirSourceAndReleaseSubscriptions()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            var first = new ResourceSource(1); var replacement = new ResourceSource(1, 60);
            var player = new PlayerId(1); int updates = 0;
            ports.ResourcesChanged += _ => ++updates;
            Assert.That(ports.TryGetResources(player, out _), Is.False);
            ports.BindResources(player, first); first.Set(1, 30);
            Assert.That(ports.TryGetResources(player, out var resources), Is.True);
            Assert.That(resources.Energy, Is.EqualTo(30));
            ports.BindResources(player, replacement); first.Set(1, 20);
            Assert.That(updates, Is.EqualTo(3));
            ports.UnbindResources(player, first); Assert.That(ports.TryGetResources(player, out _), Is.True);
            ports.UnbindResources(player, replacement); replacement.Set(1, 50);
            Assert.That(updates, Is.EqualTo(3)); Assert.That(ports.TryGetResources(player, out _), Is.False);
            ports.BindResources(player, replacement); ports.Close(); replacement.Set(1, 10);
            Assert.That(updates, Is.EqualTo(4)); Assert.That(ports.TryGetResources(player, out _), Is.False);
            Assert.Throws<ArgumentException>(() => ports.BindResources(player, replacement));
        }
        [Test]
        public void PersonalResourcePortsRejectCrossPlayerDataAndMoreThanTwoPlayers()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1); var first = new ResourceSource(1);
            Assert.Throws<ArgumentException>(() => ports.BindResources(new PlayerId(2), first));
            ports.BindResources(new PlayerId(1), first); ports.BindResources(new PlayerId(2), new ResourceSource(2));
            Assert.Throws<ArgumentException>(() => ports.BindResources(new PlayerId(3), new ResourceSource(3)));
            Assert.Throws<ArgumentException>(() => first.Set(2, 10));
            Assert.That(ports.TryGetResources(new PlayerId(1), out _), Is.False);
        }
        [Test]
        public void RestorePreparesEveryoneBeforeApplyingInStableOrderAndKeepsCurrentLives()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            var calls = new List<string>(); var b = new Participant("b", calls); var a = new Participant("a", calls);
            ports.RegisterRestoreParticipant(b); ports.RegisterRestoreParticipant(a);
            var context = ports.Context(new CommandId(new PlayerId(1), 1, 1));
            int invalidations = 0; ports.WorldInvalidated += _ => ++invalidations;
            Assert.That(ports.PrepareRestore(Restore(ports), out _), Is.True);
            Assert.That(ports.Accepts(context, new PlayerId(1), 1), Is.False);
            Assert.That(calls, Is.EqualTo(new[] { "prepare:a", "prepare:b" }));
            Assert.Throws<InvalidOperationException>(() => ports.ResumeAfterRestore());
            ports.ApplyPreparedRestore();
            Assert.That(calls, Is.EqualTo(new[] { "prepare:a", "prepare:b", "apply:a", "apply:b" }));
            Assert.That(ports.AdmissionOpen, Is.False); ports.ResumeAfterRestore();
            Assert.That(a.Lives, Is.EqualTo(2)); Assert.That(b.Lives, Is.EqualTo(2));
            Assert.That(invalidations, Is.EqualTo(1));
            Assert.That(ports.Accepts(context, new PlayerId(1), 1), Is.False);
            Assert.That(ports.Accepts(ports.Context(new CommandId(new PlayerId(1), 2, 1)), new PlayerId(1), 1), Is.True);
        }
        [TestCase(false)] [TestCase(true)]
        public void FailedPreparationOrApplicationCannotReopenAdmission(bool applyFailure)
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            var participant = new Participant("a", new List<string>()) { Ready = applyFailure, ThrowOnApply = applyFailure };
            ports.RegisterRestoreParticipant(participant);
            Assert.That(ports.PrepareRestore(Restore(ports), out _), Is.EqualTo(applyFailure));
            Assert.Throws<InvalidOperationException>(() => ports.ApplyPreparedRestore());
            Assert.Throws<InvalidOperationException>(() => ports.ResumeAfterRestore());
            Assert.That(ports.AdmissionOpen, Is.False);
        }
        [Test]
        public void InvalidOrOldRestoreDoesNotCloseOrMutateTheCurrentWorld()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            Assert.That(ports.PrepareRestore(Restore(ports, epoch: 1), out _), Is.False);
            var other = new CampaignRuntimePorts(D058TestData.Profile(), 2);
            Assert.That(ports.PrepareRestore(Restore(other), out _), Is.False);
            var request = Restore(ports);
            var wrongSaveReference = new CampaignRunSnapshot(1, 2, 1, 2, CampaignRecoveryPhase.Restoring, "another-station");
            Assert.That(ports.PrepareRestore(new CampaignRestoreRequest(wrongSaveReference, request.Save), out _), Is.False);
            Assert.That(ports.AdmissionOpen, Is.True); Assert.That(ports.WorldEpoch, Is.EqualTo(1UL));
        }
        [Test]
        public void BlockedPreparationCanRetryTheSamePlanWithoutReopeningOrIncrementingEpochAgain()
        {
            var ports = new CampaignRuntimePorts(D058TestData.Profile(), 1);
            var participant = new Participant("poses", new List<string>()) { Ready = false };
            ports.RegisterRestoreParticipant(participant); var request = Restore(ports);
            Assert.That(ports.PrepareRestore(request, out _), Is.False);
            participant.Ready = true;
            Assert.That(ports.PrepareRestore(request, out _), Is.True);
            Assert.That(ports.WorldEpoch, Is.EqualTo(2UL));
            ports.ApplyPreparedRestore(); ports.ResumeAfterRestore(); Assert.That(ports.AdmissionOpen, Is.True);
            ports.Close(); Assert.Throws<InvalidOperationException>(() => ports.ResumeAfterRestore());
        }
        [Test]
        public void PersonalResourcesKeepEveryCooldownAndProtectionWithoutExposingMutableArrays()
        {
            var deadlines = new[] { new AbilityDeadline(AbilityKind.Gravity, 5), new AbilityDeadline(AbilityKind.Push, 3) };
            var resources = new PlayerResourceSnapshot(new PlayerId(1), 1, 1, 75, 40,
                protectionUntil: 7, deadlines: deadlines);
            deadlines[0] = default; var copy = resources.Deadlines; copy[0] = default;
            Assert.That(resources.Deadlines[0].Ability, Is.EqualTo(AbilityKind.Push));
            Assert.That(resources.Deadlines[1].ReadyAt, Is.EqualTo(5)); Assert.That(resources.ProtectionUntil, Is.EqualTo(7));
        }
        [Test]
        public void InventoryAndSaveCopyTablesAndDoNotStoreALivesCounterInStationPhoto()
        {
            var parts = new[] { new WeaponPartSnapshot(1003, 2, WeaponPartState.Collected), new WeaponPartSnapshot(1001, 1, WeaponPartState.Available) };
            var inventory = new WeaponInventorySnapshot(7, InstalledWeapons.None, parts);
            parts[0] = default; var copy = inventory.Parts; copy[0] = default;
            Assert.That(inventory.Parts[0].Id, Is.EqualTo(1001UL)); Assert.That(inventory.EquipmentRevision, Is.EqualTo(7UL));
            Assert.That(typeof(CampaignSaveRecord).GetProperty("Lives"), Is.Null);
            Assert.Throws<ArgumentException>(() => new WeaponInventorySnapshot(1, InstalledWeapons.None, new[] { parts[1], parts[1] }));
        }
        [Test]
        public void LegacyPermissionBridgeKeepsPieceInheritanceAndLevelRestartRules()
        {
            var rules = DeviceTestData.Rules();
            Assert.That(new AbilityPermissionPolicy(rules.Snapshot).Allows(AbilityKind.Push), Is.False);
            DeviceTestData.Collect(rules, 1001);
            Assert.That(new AbilityPermissionPolicy(rules.Snapshot).Allows(AbilityKind.Push), Is.True);
            rules.RestartLevel(11);
            Assert.That(new AbilityPermissionPolicy(rules.Snapshot).Allows(AbilityKind.Push), Is.False);
            Assert.That(new AbilityPermissionPolicy(DeviceTestData.Rules(LevelId.N2).Snapshot).Allows(AbilityKind.Gravity), Is.True);
        }
        [Test]
        public void SelectionKeepsTheLegacyPieceGatesAndSwitchesToOneExplicitPermissionSource()
        {
            var selection = new AbilitySelection(); selection.SetMagnetismAvailable(true); selection.SetWindAvailable(true);
            var rules = DeviceTestData.Rules(); selection.SetPermissions(rules.Snapshot);
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.None));
            DeviceTestData.Collect(rules, 1001); selection.SetPermissions(rules.Snapshot);
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Push));
            selection.SetPermissions(DeviceTestData.Rules(LevelId.N3).Snapshot); selection.SelectMagnetism();
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Magnetism));
            selection.SetPermissionPolicy(new AbilityPermissionPolicy(default(AbilityPermissionSnapshot)));
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.None));
            selection.SetPermissionPolicy(new AbilityPermissionPolicy(new AbilityPermissionSnapshot(AbilityPermissionMask.Gravity, 1)));
            Assert.That(selection.Selected, Is.EqualTo(AbilityKind.Gravity));
            Assert.That(selection.IsAvailable(AbilityKind.Push), Is.False);
        }
    }
}
