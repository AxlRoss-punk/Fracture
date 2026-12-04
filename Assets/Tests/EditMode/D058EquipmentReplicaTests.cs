using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class D058EquipmentReplicaTests
    {
        [TestCase("SIP")] [TestCase("SPI")] [TestCase("ISP")]
        [TestCase("IPS")] [TestCase("PSI")] [TestCase("PIS")]
        public void InventoryAndPersonalSelectionConvergeAcrossRestoreInEitherDeliveryOrder(string order)
        {
            var catalog = D058EquipmentTestData.Catalog(); var player = new PlayerId(1);
            var inventory = new WeaponInventoryReplica(catalog, 58); var selection = new WeaponSelectionReplica(58, player);
            var oldInventory = D058EquipmentTestData.AllInstalled();
            var restoredInventory = WeaponInventoryRules.CreateInitial(catalog);
            var oldSelection = new WeaponSelectionSnapshot(player, 2, 50, WeaponKind.Wind, AbilityKind.Wind);
            var restoredSelection = new WeaponSelectionSnapshot(player, 3, 0, WeaponKind.Base, AbilityKind.None);
            Assert.That(inventory.TryApply(58, 1, oldInventory), Is.True);
            Assert.That(selection.TryApply(58, 1, 1, oldSelection), Is.True);
            int inventoryEvents = 0, selectionEvents = 0;
            inventory.SnapshotChanged += _ => ++inventoryEvents;
            selection.SelectionChanged += _ => ++selectionEvents;
            foreach (char packet in order)
            {
                if (packet == 'I') Assert.That(inventory.TryApply(58, 2, restoredInventory), Is.True);
                if (packet == 'P') Assert.That(selection.TryApply(58, 2, 2, restoredSelection), Is.True);
                if (packet == 'S')
                {
                    // Revisión antigua más alta que la restaurada, con el mismo censo de nueve partes.
                    inventory.TryApply(58, 1, oldInventory);
                    Assert.That(selection.TryApply(58, 1, 2, oldSelection), Is.False);
                }
            }
            D058TransversalTestData.SameInventory(catalog, inventory.Snapshot, restoredInventory);
            Assert.That(selection.Selection, Is.EqualTo(restoredSelection));
            Assert.That(inventoryEvents, Is.EqualTo(1)); Assert.That(selectionEvents, Is.EqualTo(1));
            Assert.That(inventory.TryApply(58, 2, restoredInventory), Is.False);
            Assert.That(selection.TryApply(58, 2, 2, restoredSelection), Is.False);
            Assert.That(inventoryEvents, Is.EqualTo(1)); Assert.That(selectionEvents, Is.EqualTo(1));
        }

        [TestCase(AbilityKind.Push, MagneticPolarity.None, 8f, 10f)]
        [TestCase(AbilityKind.Gravity, MagneticPolarity.None, 16f, 20f)]
        [TestCase(AbilityKind.Magnetism, MagneticPolarity.Positive, 12f, 15f)]
        [TestCase(AbilityKind.Magnetism, MagneticPolarity.Negative, 12f, 15f)]
        [TestCase(AbilityKind.Wind, MagneticPolarity.None, 20f, 25f)]
        public void OfflineFramesAndPureFusionMappingProduceTheSameSelectionAndCharges(
            AbilityKind ability, MagneticPolarity polarity, float specializedCost, float baseCost)
        {
            var offline = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var fusion = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var catalog = D058EquipmentTestData.Catalog(); var player = new PlayerId(1);
            using (var local = new EquipmentRules(offline, catalog, new WeaponProfile(.8f), LevelId.N3, D058EquipmentTestData.AllInstalled()))
            using (var host = new EquipmentRules(fusion, catalog, new WeaponProfile(.8f), LevelId.N3, D058EquipmentTestData.AllInstalled()))
            {
                local.ObservePlayer(player, 1, 1, true); host.ObservePlayer(player, 1, 1, true);
                var localEnergy = D058EnergyTestData.Player(); var hostEnergy = D058EnergyTestData.Player();
                var localBudget = new AbilityEconomyRules(offline, D058EnergyTestData.Settings) { CostResolver = local };
                var hostBudget = new AbilityEconomyRules(fusion, D058EnergyTestData.Settings) { CostResolver = host };
                localBudget.Register(localEnergy); hostBudget.Register(hostEnergy);
                offline.BindBudget(localBudget); fusion.BindBudget(hostBudget);
                var mapper = D058TransversalTestData.Mapper(); float spent = 0;
                for (ulong sequence = 1; sequence <= 4; ++sequence)
                {
                    ulong intent = sequence == 3 ? 2UL : sequence; // Repetir V no vuelve a alternar.
                    var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, selectedAbility: ability,
                        magneticPolarity: polarity, equipmentSequence: intent, toggleWeapon: sequence == 2 || sequence == 3);
                    object mapped = D058TransversalTestData.Map(mapper, frame);
                    var mappedAbility = D058TransversalTestData.Selection(mapped);
                    var mappedPolarity = ability == AbilityKind.Magnetism
                        ? (D058TransversalTestData.Button(mapped, "ButtonMagneticNegative") ? MagneticPolarity.Negative : MagneticPolarity.Positive)
                        : MagneticPolarity.None;
                    var context = offline.Context(new CommandId(player, sequence, 1));
                    Assert.That(local.TrySelect(context, frame.SelectedAbility, frame.MagneticPolarity,
                        frame.EquipmentSequence, frame.ToggleWeapon), Is.True);
                    Assert.That(host.TrySelect(fusion.Context(context.Command), mappedAbility, mappedPolarity,
                        D058TransversalTestData.Field<ulong>(mapped, "EquipmentSequence"),
                        bool.Parse(D058TransversalTestData.Field<object>(mapped, "ToggleWeapon").ToString())), Is.True);
                    Assert.That(host.SelectionFor(player).Selection, Is.EqualTo(local.SelectionFor(player).Selection));
                    Assert.That(localBudget.TryReserve(context, ability, out var localReservation), Is.True);
                    Assert.That(hostBudget.TryReserve(fusion.Context(context.Command), mappedAbility, out var hostReservation), Is.True);
                    localBudget.Commit(localReservation); hostBudget.Commit(hostReservation);
                    spent += sequence == 1 || sequence == 4 ? specializedCost : baseCost;
                    Assert.That(localEnergy.Resources.Energy, Is.EqualTo(100 - spent));
                    Assert.That(hostEnergy.Resources.Energy, Is.EqualTo(100 - spent));
                    D058TransversalTestData.SameInventory(catalog, host.Snapshot, local.Snapshot);
                }
            }
            offline.Close(); fusion.Close();
        }
    }
}
