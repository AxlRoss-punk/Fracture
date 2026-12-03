using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class WeaponSelectionRulesTests
    {
        [Test]
        public void UnownedWeaponFallsBackToBaseAndExplicitEquipOrToggleIsRejected()
        {
            var inventory = WeaponInventoryRules.CreateInitial(D058EquipmentTestData.Catalog());
            var rules = new WeaponSelectionRules(D058EquipmentTestData.Player, 1);
            Assert.That(rules.TrySelect(AbilityKind.Push, inventory, D058EquipmentTestData.Permissions()), Is.True);
            Assert.That(rules.Selection.Weapon, Is.EqualTo(WeaponKind.Base)); var selection = rules.Selection;
            Assert.That(rules.TryEquip(WeaponKind.KineticGravity, AbilityKind.Push, inventory, D058EquipmentTestData.Permissions()), Is.False);
            Assert.That(rules.TryToggle(inventory, D058EquipmentTestData.Permissions()), Is.False);
            Assert.That(rules.Selection.Revision, Is.EqualTo(selection.Revision));
        }
        [Test]
        public void SelectionIsPersonalWhileInstalledWeaponsAreShared()
        {
            var inventory = D058EquipmentTestData.AllInstalled();
            var one = new WeaponSelectionRules(new PlayerId(1), 1); var two = new WeaponSelectionRules(new PlayerId(2), 1);
            one.TrySelect(AbilityKind.Push, inventory, D058EquipmentTestData.Permissions());
            two.TrySelect(AbilityKind.Wind, inventory, D058EquipmentTestData.Permissions());
            Assert.That(one.Selection.Weapon, Is.EqualTo(WeaponKind.KineticGravity));
            Assert.That(two.Selection.Weapon, Is.EqualTo(WeaponKind.Wind));
            one.TryToggle(inventory, D058EquipmentTestData.Permissions());
            Assert.That(one.Selection.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(two.Selection.Weapon, Is.EqualTo(WeaponKind.Wind)); Assert.That(inventory.EquipmentRevision, Is.EqualTo(5));
        }
        [Test]
        public void SelectionDoesNotGrantPermissionAndInitialShotRemainsSelectable()
        {
            var inventory = D058EquipmentTestData.AllInstalled(); var rules = new WeaponSelectionRules(new PlayerId(1), 1);
            Assert.That(rules.TrySelect(AbilityKind.Wind, inventory, default), Is.False);
            Assert.That(rules.TrySelect(AbilityKind.None, inventory, default), Is.True);
            Assert.That(rules.Selection.Ability, Is.EqualTo(AbilityKind.None));
            Assert.That(rules.TryEquip(WeaponKind.Wind, AbilityKind.Push, inventory, D058EquipmentTestData.Permissions()), Is.False);
            Assert.That(rules.TrySelect((AbilityKind)99, inventory, D058EquipmentTestData.Permissions()), Is.False);
            Assert.That(WeaponSelectionRules.IsUsable(default, inventory, D058EquipmentTestData.Permissions()), Is.False);
        }
        [Test]
        public void MagneticSignsArePersonalAndTogglePreservesMode()
        {
            var inventory = D058EquipmentTestData.AllInstalled(); var rules = new WeaponSelectionRules(new PlayerId(1), 1);
            Assert.That(rules.TrySelect(AbilityKind.Magnetism, inventory, D058EquipmentTestData.Permissions()), Is.False);
            Assert.That(rules.TrySelect(AbilityKind.Magnetism, inventory, D058EquipmentTestData.Permissions(), MagneticPolarity.Negative), Is.True);
            Assert.That(rules.TryToggle(inventory, D058EquipmentTestData.Permissions()), Is.True);
            Assert.That(rules.Selection.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(rules.Selection.Polarity, Is.EqualTo(MagneticPolarity.Negative));
        }
        [TestCase(AbilityKind.Push, 10f, 8f)] [TestCase(AbilityKind.Gravity, 20f, 16f)]
        [TestCase(AbilityKind.Magnetism, 15f, 12f)] [TestCase(AbilityKind.Wind, 25f, 20f)]
        public void SpecializedConsumptionIsPointEightAndBaseCostIsUnchanged(AbilityKind ability, float baseCost, float expected)
        {
            var inventory = D058EquipmentTestData.AllInstalled(); var rules = new WeaponSelectionRules(new PlayerId(1), 1);
            var profile = new WeaponProfile(0.8f); var permissions = D058EquipmentTestData.Permissions();
            var polarity = ability == AbilityKind.Magnetism ? MagneticPolarity.Positive : MagneticPolarity.None;
            Assert.That(rules.TrySelect(ability, inventory, permissions, polarity), Is.True);
            Assert.That(profile.TryCost(baseCost, rules.Selection, inventory, permissions, out float cost), Is.True);
            Assert.That(cost, Is.EqualTo(expected).Within(0.0001f));
            rules.TryToggle(inventory, permissions);
            Assert.That(profile.TryCost(baseCost, rules.Selection, inventory, permissions, out cost), Is.True);
            Assert.That(cost, Is.EqualTo(baseCost));
        }
        [Test]
        public void CostRejectsUnavailableSpecializedSelectionAndInvalidBaseCost()
        {
            var profile = new WeaponProfile(0.8f); var selection = new WeaponSelectionSnapshot(new PlayerId(1), 1, 1,
                WeaponKind.Wind, AbilityKind.Wind);
            Assert.That(profile.TryCost(25, selection, WeaponInventoryRules.CreateInitial(D058EquipmentTestData.Catalog()),
                D058EquipmentTestData.Permissions(), out _), Is.False);
            Assert.That(profile.TryCost(float.NaN, selection, D058EquipmentTestData.AllInstalled(),
                D058EquipmentTestData.Permissions(), out _), Is.False);
            Assert.That(profile.TryCost(25, selection, D058EquipmentTestData.AllInstalled(), default, out _), Is.False);
            Assert.That(default(WeaponProfile).TryCost(25, selection, D058EquipmentTestData.AllInstalled(),
                D058EquipmentTestData.Permissions(), out _), Is.False);
        }
        [Test]
        public void ProfileSignatureCoversConsumptionAndInvalidProfilesAreRejected()
        {
            Assert.That(new WeaponProfile(0.8f).Signature, Is.EqualTo(new WeaponProfile(0.8f).Signature));
            Assert.That(new WeaponProfile(0.8f).Signature, Is.Not.EqualTo(new WeaponProfile(0.9f).Signature));
            Assert.Throws<System.ArgumentException>(() => new WeaponProfile(float.NaN));
            Assert.Throws<System.ArgumentException>(() => new WeaponProfile(0));
            Assert.Throws<System.ArgumentException>(() => new WeaponProfile(1.01f));
        }
    }
}
