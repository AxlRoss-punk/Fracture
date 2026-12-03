using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class EquipmentRulesTests
    {
        private CampaignRuntimePorts _scope;
        private EquipmentRules _equipment;
        private EnergyRules _energy;
        private AbilityEconomyRules _budget;
        private readonly PlayerId _player = new PlayerId(1);
        private sealed class PermissionSource : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions { get; private set; }
            public event Action<AbilityPermissionSnapshot> PermissionsChanged;
            public void Set(AbilityPermissionMask mask, ulong revision)
            { Permissions = new AbilityPermissionSnapshot(mask, revision); PermissionsChanged?.Invoke(Permissions); }
        }
        private PermissionSource _permissions;
        [SetUp] public void SetUp()
        {
            _scope = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            _permissions = new PermissionSource(); _permissions.Set((AbilityPermissionMask)15, 1); _scope.BindPermissions(_permissions);
            _equipment = new EquipmentRules(_scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f),
                LevelId.N1, D058EquipmentTestData.AllInstalled());
            _equipment.ObservePlayer(_player, 2, 7, true);
            _energy = new EnergyRules(_player, 2, D058EnergyTestData.Settings); _energy.Observe(2, true);
            _budget = new AbilityEconomyRules(_scope, D058EnergyTestData.Settings) { CostResolver = _equipment };
            _budget.Register(_energy); _scope.BindBudget(_budget);
        }
        [TearDown] public void TearDown() { _equipment.Dispose(); _scope.Close(); }
        private CampaignActionContext Action(ulong seq, ulong gen = 2, ulong player = 1)
            => _scope.Context(new CommandId(new PlayerId(player), seq, gen));
        private bool Select(ulong seq, AbilityKind ability, ulong intent = 0, bool toggle = false,
            MagneticPolarity polarity = MagneticPolarity.Positive)
            => _equipment.TrySelect(Action(seq), ability, polarity, intent, toggle);
        [TestCase(AbilityKind.Push, 8f)] [TestCase(AbilityKind.Gravity, 16f)]
        [TestCase(AbilityKind.Magnetism, 12f)] [TestCase(AbilityKind.Wind, 20f)]
        public void AllFourPathsChargeAuthoritativeSpecializedPrice(AbilityKind ability, float cost)
        {
            Assert.That(Select(1, ability), Is.True);
            Assert.That(_scope.Budget.TryReserve(Action(1), ability, out var reservation), Is.True);
            _scope.Budget.Commit(reservation);
            Assert.That(_energy.Resources.Energy, Is.EqualTo(100 - cost));
            Assert.That(_scope.Budget.TryReserve(Action(1), ability, out _), Is.False);
        }
        [Test] public void VIsPersonalDeduplicatedAndDirectSelectionReequipsSpecialized()
        {
            Select(1, AbilityKind.Push, 1);
            Assert.That(Select(2, AbilityKind.Push, 2, true), Is.True);
            Assert.That(Select(3, AbilityKind.Push, 2, true), Is.True);
            Assert.That(_equipment.SelectionFor(_player).Selection.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(_budget.TryCost(Action(1), AbilityKind.Push, out float baseCost), Is.True);
            Assert.That(baseCost, Is.EqualTo(10));
            Select(4, AbilityKind.Push, 3);
            Assert.That(_equipment.SelectionFor(_player).Selection.Weapon, Is.EqualTo(WeaponKind.KineticGravity));
            Assert.That(_equipment.Snapshot.EquipmentRevision, Is.EqualTo(5));
        }
        [Test] public void ReservationKeepsCapturedCostAfterVAndCancellationIsFree()
        {
            Select(1, AbilityKind.Gravity, 1);
            Assert.That(_budget.TryReserve(Action(1), AbilityKind.Gravity, out var reservation), Is.True);
            Select(2, AbilityKind.Gravity, 2, true);
            _budget.Commit(reservation); _budget.Commit(reservation);
            Assert.That(_energy.Resources.Energy, Is.EqualTo(84));
            Assert.That(_budget.TryReserve(Action(2), AbilityKind.Gravity, out var cancelled), Is.True);
            _budget.Cancel(cancelled); Assert.That(_energy.Resources.Energy, Is.EqualTo(84));
        }
        [Test] public void WrongPlayerGenerationAbilityAndClosedEpochCannotDiscountOrSpend()
        {
            Select(1, AbilityKind.Push);
            Assert.That(_budget.TryReserve(Action(1, 1), AbilityKind.Push, out _), Is.False);
            Assert.That(_budget.TryReserve(Action(1, 2, 2), AbilityKind.Push, out _), Is.False);
            Assert.That(_budget.TryReserve(Action(1), AbilityKind.Gravity, out _), Is.False);
            var old = Action(2); _scope.InvalidateWorld(2);
            Assert.That(_equipment.TrySelect(old, AbilityKind.Wind, MagneticPolarity.None), Is.False);
            Assert.That(_budget.TryReserve(old, AbilityKind.Push, out _), Is.False);
            Assert.That(_energy.Resources.Energy, Is.EqualTo(100));
        }
        [Test] public void RevokingPermissionFallsBackToFreeInitialShot()
        {
            Select(1, AbilityKind.Wind); _permissions.Set(AbilityPermissionMask.None, 2);
            var state = _equipment.SelectionFor(_player).Selection;
            Assert.That(state.Ability, Is.EqualTo(AbilityKind.None)); Assert.That(state.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(Select(2, AbilityKind.Wind), Is.False);
            Assert.That(_budget.TryReserve(Action(1), AbilityKind.Wind, out _), Is.False);
            Assert.That(_budget.TryReserve(Action(2), AbilityKind.BaseShot, out var free), Is.True);
            _budget.Commit(free); Assert.That(_energy.Resources.Energy, Is.EqualTo(100));
        }
        [Test] public void TwoActorsShareWeaponsButKeepDifferentModeAndPolarity()
        {
            _equipment.ObservePlayer(new PlayerId(2), 9, 11, true);
            Select(1, AbilityKind.Magnetism, 1, polarity: MagneticPolarity.Negative);
            Assert.That(_equipment.TrySelect(Action(1, 9, 2), AbilityKind.Wind, MagneticPolarity.None, 1), Is.True);
            Select(2, AbilityKind.Magnetism, 2, true, MagneticPolarity.Negative);
            Assert.That(_equipment.SelectionFor(_player).Selection.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(_equipment.SelectionFor(_player).Selection.Polarity, Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(_equipment.SelectionFor(new PlayerId(2)).Selection.Weapon, Is.EqualTo(WeaponKind.Wind));
        }
        [Test] public void PickupUsesInteractionGenerationInsteadOfAbilityGenerationAndHasOneWinner()
        {
            _equipment.Dispose(); _equipment = new EquipmentRules(_scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f), LevelId.N1);
            _equipment.ObservePlayer(_player, 2, 7, true); _equipment.ObservePlayer(new PlayerId(2), 9, 11, true);
            CampaignActionContext Pickup(ulong player, ulong gen, ulong seq, ulong part) =>
                _scope.Context(new CommandId(new PlayerId(player), seq, gen), new EntityId(part), 1);
            Assert.That(_equipment.Collect(Pickup(1, 2, 1, 1001)), Is.EqualTo(WeaponPickupResult.Obsolete));
            Assert.That(_equipment.Collect(Pickup(1, 7, 1, 1001)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Collect(Pickup(2, 11, 1, 1001)), Is.EqualTo(WeaponPickupResult.Unavailable));
            Assert.That(_equipment.Collect(Pickup(2, 11, 2, 1002)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Collect(Pickup(1, 7, 2, 1003)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
        }
        [Test] public void NewGenerationCannotReplayOldIntentOrUseOldCostSelection()
        {
            Select(1, AbilityKind.Gravity, 1); _equipment.ObservePlayer(_player, 3, 8, true);
            Assert.That(_equipment.TrySelect(Action(2), AbilityKind.Gravity, MagneticPolarity.None), Is.False);
            Assert.That(_equipment.TryCost(Action(2), AbilityKind.Gravity, 20, out _), Is.False);
            Assert.That(_equipment.SelectionFor(_player).Selection.Ability, Is.EqualTo(AbilityKind.None));
        }
        [Test] public void RestoreNeedsClosedNewEpochAndRetiresPreviousSelectionWriter()
        {
            Select(1, AbilityKind.Gravity, 1); var oldSource = _equipment.SelectionFor(_player); var old = Action(2);
            Assert.Throws<InvalidOperationException>(() => _equipment.Restore(D058EquipmentTestData.Photo(WeaponPartState.Available)));
            _scope.InvalidateWorld(2); _equipment.Restore(D058EquipmentTestData.Photo(WeaponPartState.Collected));
            _scope.ResumeAfterRestore(); _equipment.ObservePlayer(_player, 2, 7, true);
            Assert.That(_equipment.TrySelect(old, AbilityKind.Gravity, MagneticPolarity.None), Is.False);
            Assert.That(_equipment.SelectionFor(_player), Is.Not.SameAs(oldSource));
            // Tres recogidas heredadas + permiso real vuelven a ensamblar, sin inventar partes de otros niveles.
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            Assert.That(_equipment.Snapshot.Parts[3].State, Is.EqualTo(WeaponPartState.Available));
        }
        [Test] public void TransitionCarriesIncompleteInventoryAndNewRunClearsIt()
        {
            var carry = new EquipmentCarry(); carry.Enter(58); carry.Observe(D058EquipmentTestData.Photo(WeaponPartState.Collected));
            using (var n2 = new EquipmentRules(_scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f), LevelId.N2, carry.Snapshot))
            {
                Assert.That(n2.Snapshot.Parts[3].State, Is.EqualTo(WeaponPartState.Available));
                Assert.That(n2.Snapshot.Weapons & InstalledWeapons.Magnetic, Is.EqualTo(InstalledWeapons.None));
            }
            carry.Enter(59); Assert.That(carry.Snapshot, Is.Null);
        }
        [TestCase(CampaignSystems.None)] [TestCase(CampaignSystems.BossPermissions | CampaignSystems.Energy)]
        [TestCase(CampaignSystems.Equipment)]
        public void DomainCannotActivateOutsideExplicitB1B2Equipment(CampaignSystems systems)
        {
            var scope = D058EnergyTestData.Scope(systems);
            Assert.Throws<ArgumentException>(() => new EquipmentRules(scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f), LevelId.N1));
            scope.Close();
        }
        [Test] public void StaleOrRepeatedToggleDoesNotFlipTheWeaponAgain()
        {
            Select(1, AbilityKind.Push, 5); Select(2, AbilityKind.Push, 6, true);
            Assert.That(Select(2, AbilityKind.Push, 7, true), Is.False);
            Assert.That(Select(3, AbilityKind.Push, 5, true), Is.False);
            Assert.That(_equipment.SelectionFor(_player).Selection.Weapon, Is.EqualTo(WeaponKind.Base));
        }
        [Test] public void DownedActorCannotSelectCollectOrResolveCost()
        {
            Select(1, AbilityKind.Gravity, 1); _equipment.ObservePlayer(_player, 2, 7, false);
            Assert.That(Select(2, AbilityKind.Push, 2), Is.False);
            Assert.That(_equipment.TryCost(Action(2), AbilityKind.Gravity, 20, out _), Is.False);
            var pickup = _scope.Context(new CommandId(_player, 1, 7), new EntityId(1001), 1);
            Assert.That(_equipment.Collect(pickup), Is.EqualTo(WeaponPickupResult.Inactive));
        }
        [Test] public void MissingEquipmentResolverFailsClosedWhileB2WithoutEquipmentKeepsItsPrice()
        {
            _budget.CostResolver = null;
            Assert.That(_budget.TryReserve(Action(1), AbilityKind.Push, out _), Is.False);
            var b2 = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player();
            var budget = new AbilityEconomyRules(b2, D058EnergyTestData.Settings); budget.Register(energy); b2.BindBudget(budget);
            Assert.That(budget.TryReserve(D058EnergyTestData.Context(b2, 1), AbilityKind.Push, out var reserved), Is.True);
            budget.Commit(reserved); Assert.That(energy.Resources.Energy, Is.EqualTo(90)); b2.Close();
        }
        [Test] public void PermissionArrivingAfterThirdPartInstallsOnlyTheObtainedRecipe()
        {
            _permissions.Set(AbilityPermissionMask.None, 2);
            _equipment.Dispose(); _equipment = new EquipmentRules(_scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f), LevelId.N1);
            _equipment.ObservePlayer(_player, 2, 7, true);
            for (ulong i = 1; i <= 3; ++i)
                Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, i, 7), new EntityId(1000 + i), 1)), Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            _permissions.Set(AbilityPermissionMask.Push | AbilityPermissionMask.Gravity, 3);
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            Assert.That(_equipment.Snapshot.Parts[3].State, Is.EqualTo(WeaponPartState.Available));
        }
    }
}
