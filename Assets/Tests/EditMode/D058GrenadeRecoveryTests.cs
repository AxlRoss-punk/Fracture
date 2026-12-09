using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class D058GrenadeRecoveryTests
    {
        // Tres intenciones capturadas de la misma foto y resueltas en un solo paso autoritativo.
        [TestCase("PFG", false)] [TestCase("PGF", false)] [TestCase("FPG", false)]
        [TestCase("FGP", false)] [TestCase("GPF", false)] [TestCase("GFP", false)]
        [TestCase("PFG", true)] [TestCase("PGF", true)] [TestCase("FPG", true)]
        [TestCase("FGP", true)] [TestCase("GPF", true)] [TestCase("GFP", true)]
        public void PickupCraftAndThrowInTheSameStepNeverDuplicateParts(string order, bool prepared)
        {
            // D-067: la granada exige el arma montada (3 partes). Sin preparar: con dos partes F nunca prepara y P monta el arma.
            // Preparada (arma montada y desmontada en reserva): P de la tercera ya recogida se rechaza; F y G usan la misma revisión.
            foreach (var level in new[] { LevelId.N1, LevelId.N2, LevelId.N3 })
            using (var world = new D058TransversalTestData.GrenadeWorld(level))
            {
                ulong first = world.FirstPart;
                Assert.That(world.Collect(first, 1), Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(world.Collect(first + 1, 2), Is.EqualTo(WeaponPickupResult.Accepted));
                var step = new SimulationStep(10, .02f, 1);
                if (prepared)
                {
                    Assert.That(world.Collect(first + 2, 3), Is.EqualTo(WeaponPickupResult.Accepted));
                    Assert.That(world.Act(world.Context(2, 1), world.Equipment.Snapshot.EquipmentRevision, true, false, step), Is.True);
                }
                ulong revision = world.Equipment.Snapshot.EquipmentRevision;
                bool crafted = false, launched = false;
                foreach (char action in order)
                {
                    if (action == 'P')
                    {
                        var pick = world.Collect(first + 2, 3);
                        Assert.That(pick == WeaponPickupResult.Accepted, Is.EqualTo(!prepared), level + ": P");
                    }
                    if (action == 'F') crafted = world.Act(world.Context(2, 10), revision, true, false, step);
                    if (action == 'G') launched = world.Act(world.Context(1, 10), revision, false, true, step);
                }
                bool expectedCraft = prepared && order.IndexOf('F') < order.IndexOf('G');
                bool expectedLaunch = prepared && order.IndexOf('G') < order.IndexOf('F');
                Assert.That(crafted, Is.EqualTo(expectedCraft), level + ": F");
                Assert.That(launched, Is.EqualTo(expectedLaunch), level + ": G");
                bool stillPrepared = prepared && !crafted;
                var state = world.Equipment.Snapshot;
                Assert.That(state.Parts.Length, Is.EqualTo(9));
                Assert.That(state.Parts.Select(p => p.Id).Distinct().Count(), Is.EqualTo(9));
                Assert.That(state.Parts.Count(p => p.State == WeaponPartState.ReservedForGrenade), Is.EqualTo(stillPrepared ? 2 : 0));
                var expectedWeapon = stillPrepared ? InstalledWeapons.None : WeaponRecipeDefinition.Flag((WeaponKind)(int)level);
                Assert.That(state.Weapons, Is.EqualTo(expectedWeapon));
                Assert.That(WeaponInventoryValidation.IsValid(world.Catalog, state), Is.True);

                world.Runtime.Step(new SimulationStep(11, .02f, 2));
                world.Runtime.Step(new SimulationStep(12, .02f, 3));
                Assert.That(world.Physics.Explosions, Is.EqualTo(launched ? 1 : 0));
                state = world.Equipment.Snapshot;
                foreach (var part in state.Parts.Where(p => p.Id == first || p.Id == first + 1))
                {
                    Assert.That(part.Generation, Is.EqualTo(launched ? 2UL : 1UL));
                    if (launched) Assert.That(part.State, Is.EqualTo(WeaponPartState.Available));
                }
                Assert.That(state.Parts.Single(p => p.Id == first + 2).Generation, Is.EqualTo(1));
                Assert.That(world.Runtime.CapturePartRecoveries().Count(r => r.Cycle == 1), Is.EqualTo(launched ? 2 : 0));
                var replica = new WeaponInventoryReplica(world.Catalog, world.Scope.RunId);
                Assert.That(WeaponInventoryCodec.TryDecode(world.Catalog, WeaponInventoryCodec.Encode(world.Catalog, state), out var transported), Is.True);
                Assert.That(replica.TryApply(world.Scope.RunId, world.Scope.WorldEpoch, transported), Is.True);
                D058TransversalTestData.SameInventory(world.Catalog, replica.Snapshot, state);
            }
        }

        [TestCase(LevelId.N1)] [TestCase(LevelId.N2)] [TestCase(LevelId.N3)]
        public void RepeatedRestoresRetireQueuedPickupCraftAndThrowWhilePreservingBanksAndCycles(LevelId level)
        {
            using (var world = new D058TransversalTestData.GrenadeWorld(level))
            {
                Assert.That(world.Collect(world.FirstPart, 1), Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(world.Collect(world.FirstPart + 1, 2), Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(world.Collect(world.FirstPart + 2, 3), Is.EqualTo(WeaponPickupResult.Accepted)); // D-067: arma montada
                Assert.That(world.Act(world.Context(1, 1), world.Equipment.Snapshot.EquipmentRevision, true, false,
                    new SimulationStep(1, .02f, 0)), Is.True);
                Assert.That(world.Act(world.Context(1, 2), world.Equipment.Snapshot.EquipmentRevision, false, true,
                    new SimulationStep(2, .02f, 0)), Is.True);
                world.Runtime.Step(new SimulationStep(3, .02f, 1));
                var saved = world.Equipment.Snapshot; var cycles = world.Runtime.CapturePartRecoveries();
                var pending = new System.Collections.Generic.List<CampaignActionContext>();
                for (ulong epoch = 2; epoch <= 11; ++epoch)
                {
                    var oldAction = world.Context(1, 100);
                    var oldPickup = world.Context(2, 100, world.FirstPart, 2);
                    pending.Add(oldAction); pending.Add(oldPickup);
                    world.Scope.InvalidateWorld(epoch); world.Equipment.Restore(saved);
                    world.Runtime.RestorePartRecoveries(cycles);
                    world.Runtime.RestorePartRecoveries(cycles); // Repetir aplicación transitoria converge sin sortear bancos.
                    world.Scope.ResumeAfterRestore(); world.ObservePlayers();
                    var step = new SimulationStep(epoch * 10, .02f, epoch * 2);
                    foreach (var context in pending)
                    {
                        Assert.That(world.Act(context, saved.EquipmentRevision, true, false, step), Is.False);
                        Assert.That(world.Act(context, saved.EquipmentRevision, false, true, step), Is.False);
                        if (context.Target.IsValid)
                            Assert.That(world.Equipment.Collect(context), Is.EqualTo(WeaponPickupResult.Obsolete));
                    }
                    world.Runtime.Step(step);
                    D058TransversalTestData.SameInventory(world.Catalog, world.Equipment.Snapshot, saved);
                    Assert.That(world.Runtime.CapturePartRecoveries(), Is.EqualTo(cycles));
                    Assert.That(world.Runtime.GrenadeInFlight, Is.False);
                    Assert.That(world.Physics.Explosions, Is.EqualTo(1));
                }
                // Un rechazo antiguo no consume la secuencia nueva de ninguno de los dos canales.
                Assert.That(world.Collect(world.FirstPart, 1, generation: 2), Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(world.Collect(world.FirstPart + 1, 1, player: 2, generation: 2), Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(world.Act(world.Context(1, 1), world.Equipment.Snapshot.EquipmentRevision, true, false,
                    new SimulationStep(120, .02f, 30)), Is.True);
            }
        }

        [TestCase(LevelId.N1, false)] [TestCase(LevelId.N1, true)]
        [TestCase(LevelId.N2, false)] [TestCase(LevelId.N2, true)]
        [TestCase(LevelId.N3, false)] [TestCase(LevelId.N3, true)]
        public void OfflineAndMappedFusionGrenadeIntentsPreserveChargeAndPolarity(LevelId level, bool negative)
        {
            using (var offline = new D058TransversalTestData.GrenadeWorld(level))
            using (var host = new D058TransversalTestData.GrenadeWorld(level))
            {
                foreach (var world in new[] { offline, host })
                {
                    Assert.That(world.Collect(world.FirstPart, 1), Is.EqualTo(WeaponPickupResult.Accepted));
                    Assert.That(world.Collect(world.FirstPart + 1, 2), Is.EqualTo(WeaponPickupResult.Accepted));
                    Assert.That(world.Collect(world.FirstPart + 2, 3), Is.EqualTo(WeaponPickupResult.Accepted)); // D-067: arma montada
                }
                var mapper = D058TransversalTestData.Mapper();
                // N2/N3 pueden lanzar la carga propia aun con otra física seleccionada.
                var sign = negative ? MagneticPolarity.Negative : MagneticPolarity.Positive;
                for (ulong sequence = 1; sequence <= 2; ++sequence)
                {
                    var frame = new PlayerInputFrame(default, 0, 0, false, false, 0, selectedAbility: AbilityKind.Push,
                        magneticPolarity: sign, grenadePreparePressed: sequence == 1, grenadeThrowPressed: sequence == 2,
                        grenadeGravity: level == LevelId.N1);
                    object input = D058TransversalTestData.Map(mapper, frame);
                    var step = new SimulationStep(sequence, .02f, sequence * .02);
                    var charge = level == LevelId.N1 ? AbilityKind.Gravity : offline.Charge;
                    Assert.That(offline.Act(offline.Context(1, sequence), offline.Equipment.Snapshot.EquipmentRevision,
                        frame.GrenadePreparePressed, frame.GrenadeThrowPressed, step, charge, frame.MagneticPolarity), Is.True);
                    var mappedCharge = level == LevelId.N1
                        ? (D058TransversalTestData.Button(input, "ButtonGrenadeGravity") ? AbilityKind.Gravity : AbilityKind.Push) : host.Charge;
                    var mappedSign = D058TransversalTestData.Button(input, "ButtonGrenadeNegative")
                        ? MagneticPolarity.Negative : MagneticPolarity.Positive;
                    Assert.That(host.Act(host.Context(1, sequence), host.Equipment.Snapshot.EquipmentRevision,
                        D058TransversalTestData.Button(input, "ButtonGrenadePrepare"),
                        D058TransversalTestData.Button(input, "ButtonGrenadeThrow"), step, mappedCharge, mappedSign), Is.True);
                    D058TransversalTestData.SameInventory(host.Catalog, host.Equipment.Snapshot, offline.Equipment.Snapshot);
                }
                Assert.That(host.Runtime.Flight, Is.EqualTo(offline.Runtime.Flight));
                Assert.That(host.Runtime.Flight.Ability, Is.EqualTo(level == LevelId.N1 ? AbilityKind.Gravity : host.Charge));
                Assert.That(host.Runtime.Flight.Polarity, Is.EqualTo(sign));
            }
        }
    }
}
