using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058SaveRestoreTests
    {
        [TestCase(1)] [TestCase(2)]
        public void TenRestoresConvergeOnTheStationWithoutRefundingLivesOrApplyingOldOrders(int players)
        {
            var scope = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var content = CampaignSaveTestData.Content();
            var saves = new CampaignSaveRules(new CampaignSaveContent(content.CampaignId, content.ContentVersion,
                scope.Profile.Signature, content.MaxLives, content.MaxEnergy, content.InitialEnergy,
                content.Profiles, content.Parts, content.Bosses));
            // El RunId del documento debe ser el mismo que el del puerto B0, también fuera de escenas.
            scope.Close();
            scope = new CampaignRuntimePorts(scope.Profile, CampaignSaveTestData.RunId);
            var document = CampaignSaveTestData.Document(rich: true, lives: 2, signature: scope.Profile.Signature);
            byte[] original = CampaignSaveCodec.Encode(document);
            Assert.That(CampaignSaveCodec.Decode(original, out var decoded), Is.EqualTo(CampaignSaveReadStatus.Valid));
            var session = new CampaignSaveSession(saves, CampaignSaveTestData.RunGuid, 1, decoded.Revision, decoded);
            var planner = new CampaignRestoreRules(saves, scope.RunId);
            var bosses = new BossUnlockRules(BossUnlockRulesTests.Catalog(), scope.RunId, 1, 1);
            scope.BindPermissions(bosses);
            var catalog = D058EquipmentTestData.Catalog();
            using (var equipment = new EquipmentRules(scope, catalog, new WeaponProfile(.8f), LevelId.N2, decoded.Station.Inventory))
            {
                var budget = new AbilityEconomyRules(scope, D058EnergyTestData.Settings) { CostResolver = equipment };
                scope.BindBudget(budget);
                var energies = new List<EnergyRules>(); var health = new List<PlayerHealthRules>();
                var pending = new List<ActionBudgetReservation>(); var oldPickups = new List<CampaignActionContext>();
                var settings = new PlayerHealthSettings(100, 25, 1.25f, 1, 50, 1.5f, 3, 5);
                for (ulong id = 1; id <= (ulong)players; ++id)
                {
                    var player = new PlayerId(id); equipment.ObservePlayer(player, 1, 1, true);
                    var energy = new EnergyRules(player, 1, D058EnergyTestData.Settings); energy.Observe(1, true);
                    energies.Add(energy); budget.Register(energy);
                    health.Add(new PlayerHealthRules(player, settings));
                }
                for (int cycle = 0; cycle < 10; ++cycle)
                {
                    var player = new PlayerId(1);
                    var action = scope.Context(new CommandId(player, 1, 1));
                    Assert.That(equipment.TrySelect(action, AbilityKind.Push, MagneticPolarity.None), Is.True);
                    Assert.That(budget.TryReserve(action, AbilityKind.Push, out var reservation), Is.True);
                    pending.Add(reservation);
                    Assert.That(equipment.Collect(scope.Context(new CommandId(player, 1, 1), new EntityId(2001), 1)),
                        Is.EqualTo(WeaponPickupResult.Accepted));
                    oldPickups.Add(scope.Context(new CommandId(player, 100, 1), new EntityId(2002), 1));
                    for (int i = 0; i < players; ++i)
                        Assert.That(health[i].Damage(1, PlayerDamageCause.Void, 100, 1, cycle * 10, false), Is.True);
                    var current = session.Run;
                    var intent = scope.Context(new CommandId(player, 1, 1));
                    Assert.That(planner.TryPlan(intent, current, session.RestoreDocument, player, 1, player, 1, 100,
                        out var plan, out var why, players == 2 ? new PlayerId(2) : default, players == 2 ? 1UL : 0), Is.True, why);
                    Assert.That(scope.PrepareRestore(plan.Request, out why), Is.True, why);
                    // Ejercita las APIs puras de aplicación de B1/B2/B3/B5; el montaje de participantes es QA de Editor.
                    equipment.Restore(plan.Request.Save.Inventory);
                    bosses.Restore(scope.WorldEpoch, 1);
                    for (int i = 0; i < players; ++i)
                    {
                        var restored = plan.Request.Save.Players.Single(p => p.Player == energies[i].Player);
                        energies[i].Restore(restored.Energy, 3, (cycle + 1) * 10);
                        health[i].Restore(false, (cycle + 1) * 10);
                        equipment.RestorePlayer(restored.Player, restored.Generation, restored.Generation);
                    }
                    scope.ApplyPreparedRestore();
                    session.Restored(plan.Request.Run); scope.ResumeAfterRestore();
                    for (int i = 0; i < players; ++i) equipment.ObservePlayer(energies[i].Player, 1, 1, true);
                    foreach (var old in pending) { budget.Commit(old); budget.Cancel(old); }
                    foreach (var old in oldPickups)
                        Assert.That(equipment.Collect(old), Is.EqualTo(WeaponPickupResult.Obsolete));
                    Assert.That(equipment.TrySelect(action, AbilityKind.Gravity, MagneticPolarity.None), Is.False);
                    Assert.That(budget.TryReserve(action, AbilityKind.Push, out _), Is.False);
                    Assert.That(planner.TryPlan(intent, session.Run, session.RestoreDocument, player, 1, player, 1, 100,
                        out _, out _), Is.False);
                    D058TransversalTestData.SameInventory(catalog, equipment.Snapshot, decoded.Station.Inventory);
                    for (int i = 0; i < players; ++i)
                    {
                        Assert.That(energies[i].Resources.Energy, Is.EqualTo(i == 0 ? 65 : 42));
                        Assert.That(energies[i].Available, Is.EqualTo(energies[i].Resources.Energy));
                        Assert.That(health[i].Snapshot.Health, Is.EqualTo(100));
                        Assert.That(health[i].Snapshot.Cause, Is.EqualTo(PlayerDamageCause.None));
                        Assert.That(health[i].Snapshot.InvulnerableUntil, Is.EqualTo((cycle + 1) * 10 + 3));
                        Assert.That(equipment.SelectionFor(energies[i].Player).Selection.Ability, Is.EqualTo(AbilityKind.None));
                    }
                    Assert.That(session.Run.Lives, Is.EqualTo(2)); Assert.That(session.Run.WorldEpoch, Is.EqualTo(scope.WorldEpoch));
                    Assert.That(session.RestoreDocument.Station, Is.SameAs(decoded.Station));
                    Assert.That(plan.Request.Save.Players.Length, Is.EqualTo(players));
                    if (cycle < 9) session.RequestRestore();
                }
                Assert.That(decoded.Station.EnergyFor(CampaignPlayerRole.Companion), Is.EqualTo(42), "Offline conserva la plaza ausente.");
                Assert.That(CampaignSaveCodec.Encode(decoded), Is.EqualTo(original), "Aplicar no muta la foto durable.");
            }
            scope.Close();
        }
    }
}
