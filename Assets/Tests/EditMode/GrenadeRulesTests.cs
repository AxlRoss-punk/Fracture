using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>B6 §9: receta F/G, vuelo, recuperación de partes y restauración, sin escena.</summary>
    public sealed class GrenadeRulesTests
    {
        private sealed class PermissionSource : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions { get; private set; }
            public event Action<AbilityPermissionSnapshot> PermissionsChanged;
            public void Set(AbilityPermissionMask mask, ulong revision)
            { Permissions = new AbilityPermissionSnapshot(mask, revision); PermissionsChanged?.Invoke(Permissions); }
        }
        private sealed class FakePhysics : IGrenadePhysics
        {
            public bool ExitFree = true, Lose;
            public int Explosions;
            public bool TryExit(Vector3 origin, Vector3 forward, out Vector3 position)
            { position = origin + forward; return ExitFree; }
            public GrenadeFlight Advance(GrenadeFlight flight, in SimulationStep step, out bool lost)
            { lost = Lose; return GrenadeRules.Advance(flight, Vector3.zero, step.DeltaTime); }
            public string Explode(GrenadeFlight flight, in SimulationStep step) { ++Explosions; return "Granada: 0 cuerpos afectados"; }
        }
        private static readonly GrenadeSettings Settings = new GrenadeSettings(8, 2, 1, 4, .12f, .6f, 60, 6, 80, 100, 2.5f, 4,
            -1, 3, 1, 25, .25f);
        private readonly PlayerId _player = new PlayerId(1);
        private CampaignRuntimePorts _scope;
        private EquipmentRules _equipment;
        private FakePhysics _physics;
        private GrenadeRuntime _runtime;
        private ulong _sequence, _tick;
        private bool _gateOpen;

        private static PartRecoveryBank[] Banks()
        {
            var banks = new System.Collections.Generic.List<PartRecoveryBank>();
            foreach (ulong part in new ulong[] { 1001, 1002, 1003, 2001, 2002, 2003, 3001, 3002, 3003 })
            {
                for (ulong location = 0; location < 3; ++location) banks.Add(new PartRecoveryBank(part, location, 1));
                banks.Add(new PartRecoveryBank(part, 3, 1, 77)); // detrás de una compuerta
            }
            return banks.ToArray();
        }
        [SetUp] public void SetUp()
        {
            _scope = D058EnergyTestData.Scope(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            var permissions = new PermissionSource(); permissions.Set((AbilityPermissionMask)15, 1); _scope.BindPermissions(permissions);
            _equipment = new EquipmentRules(_scope, D058EquipmentTestData.Catalog(), new WeaponProfile(.8f), LevelId.N1);
            _equipment.ObservePlayer(_player, 2, 7, true);
            _physics = new FakePhysics(); _sequence = 0; _tick = 0; _gateOpen = false;
            _runtime = new GrenadeRuntime(_scope, _equipment, D058EquipmentTestData.Catalog(), LevelId.N1, Settings, Banks(),
                _physics, p => 1, gate => _gateOpen);
        }
        [TearDown] public void TearDown() { _equipment.Dispose(); _scope.Close(); }

        private WeaponPickupResult Collect(ulong part)
            => _equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(part), 1));
        private SimulationStep Step(double? time = null) { ++_tick; return new SimulationStep(_tick, .02f, time ?? _tick * .02); }
        private bool Prepare(AbilityKind charge = AbilityKind.Push)
            => _runtime.Act(_scope.Context(new CommandId(_player, ++_sequence, 2)), _equipment.Snapshot.EquipmentRevision,
                true, false, charge, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, Step());
        private bool Launch()
            => _runtime.Act(_scope.Context(new CommandId(_player, ++_sequence, 2)), _equipment.Snapshot.EquipmentRevision,
                false, true, AbilityKind.Push, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, Step());
        private WeaponPartSnapshot Part(ulong id) => _equipment.Snapshot.Parts.Single(p => p.Id == id);

        private void CollectAll() { Collect(1001); Collect(1002); Collect(1003); }

        [Test] public void D067GrenadeLockedUntilAllThreePartsMountTheWeapon()
        {
            StringAssert.StartsWith("Granada: faltan 3 piezas", _runtime.Message);
            Assert.That(Prepare(), Is.False, "sin partes no hay receta");
            Collect(1001);
            Assert.That(Prepare(), Is.False, "una parte no basta");
            StringAssert.StartsWith("Granada: faltan 2 piezas", _runtime.Message);
            Collect(1002);
            Assert.That(Prepare(), Is.False, "D-067: dos partes ya no bastan");
            StringAssert.StartsWith("Granada: faltan 1 pieza", _runtime.Message);
            Assert.That(_equipment.Snapshot.GrenadePrepared, Is.False);
            Collect(1003);
            _runtime.Step(Step());
            StringAssert.StartsWith("Arma montada → F preparar", _runtime.Message);
            Assert.That(Prepare(AbilityKind.Gravity), Is.True);
            Assert.That(_equipment.Snapshot.GrenadePrepared, Is.True);
            Assert.That(_equipment.Snapshot.GrenadeAbility, Is.EqualTo(AbilityKind.Gravity));
            Assert.That(Part(1001).State, Is.EqualTo(WeaponPartState.ReservedForGrenade));
            Assert.That(Part(1002).State, Is.EqualTo(WeaponPartState.ReservedForGrenade));
            Assert.That(Part(1003).State, Is.EqualTo(WeaponPartState.Collected));
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None), "preparar desmonta el arma");
        }
        [Test] public void D067MissingPartsCountsObtainedPartsOfTheLevelRecipe()
        {
            var catalog = D058EquipmentTestData.Catalog();
            Assert.That(GrenadeRecipeRules.MissingParts(catalog, LevelId.N1, _equipment.Snapshot), Is.EqualTo(3));
            Collect(1001); Collect(1002);
            Assert.That(GrenadeRecipeRules.MissingParts(catalog, LevelId.N1, _equipment.Snapshot), Is.EqualTo(1));
            Collect(1003);
            Assert.That(GrenadeRecipeRules.MissingParts(catalog, LevelId.N1, _equipment.Snapshot), Is.Zero);
            Assert.That(GrenadeRuntime.LockedText(1), Is.EqualTo("Granada: faltan 1 pieza"));
            Assert.That(GrenadeRuntime.LockedText(2), Is.EqualTo("Granada: faltan 2 piezas"));
        }
        [Test] public void D067ReplicaAcceptsUninstallOnlyWithNewGrenadeGeneration()
        {
            var catalog = D058EquipmentTestData.Catalog();
            var replica = new WeaponInventoryReplica(catalog, 1);
            CollectAll();
            var mounted = _equipment.Snapshot;
            Assert.That(replica.TryApply(1, 1, mounted), Is.True);
            Prepare();
            Assert.That(replica.TryApply(1, 1, _equipment.Snapshot), Is.True, "desmontar para granada es legítimo");
            var other = new WeaponInventoryReplica(catalog, 1);
            Assert.That(other.TryApply(1, 1, mounted), Is.True);
            var forged = new WeaponInventorySnapshot(mounted.EquipmentRevision + 1, InstalledWeapons.None,
                WeaponInventoryRules.CreateInitial(catalog).Parts, grenadeGeneration: mounted.GrenadeGeneration);
            Assert.That(other.TryApply(1, 1, forged), Is.False, "perder un arma sin granada nueva se rechaza");
        }
        [Test] public void DoubleCraftingIsImpossibleSecondFDismantlesInstead()
        {
            CollectAll();
            Assert.That(Prepare(), Is.True); ulong generation = _equipment.Snapshot.GrenadeGeneration;
            Assert.That(Prepare(), Is.True, "F de nuevo desmonta");
            Assert.That(_equipment.Snapshot.GrenadePrepared, Is.False);
            Assert.That(_equipment.Snapshot.GrenadeGeneration, Is.EqualTo(generation), "no se fabrica otra unidad");
            Assert.That(Part(1001).State, Is.EqualTo(WeaponPartState.Installed), "desmontar la granada remonta el arma");
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
            Assert.That(Part(1001).LocationId, Is.Zero, "desmontar no recoloca");
        }
        [Test] public void StaleRevisionOrRepeatedSequenceIsRejected()
        {
            CollectAll();
            ulong stale = _equipment.Snapshot.EquipmentRevision;
            Assert.That(Prepare(), Is.True);
            Assert.That(_runtime.Act(_scope.Context(new CommandId(_player, ++_sequence, 2)), stale, true, false, AbilityKind.Push,
                MagneticPolarity.Positive, Vector3.zero, Vector3.forward, Step()), Is.False);
            Assert.That(_runtime.Act(_scope.Context(new CommandId(_player, _sequence, 2)), _equipment.Snapshot.EquipmentRevision,
                false, true, AbilityKind.Push, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, Step()), Is.False,
                "secuencia repetida");
            Assert.That(_equipment.Snapshot.GrenadePrepared, Is.True);
        }
        [Test] public void WeaponStaysUnmountedWhileTwoAreReserved()
        {
            CollectAll(); Assert.That(Prepare(), Is.True);
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.None));
            Assert.That(Prepare(), Is.True, "desmontar");
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity), "con las tres libres se ensambla");
        }
        [Test] public void DoubleLaunchProducesOneFlight()
        {
            CollectAll(); Prepare();
            Assert.That(Launch(), Is.True);
            Assert.That(_runtime.GrenadeInFlight, Is.True);
            Assert.That(Launch(), Is.False);
            Assert.That(_runtime.Flight.Velocity, Is.EqualTo(Vector3.forward * 8 + Vector3.up * 2));
        }
        [Test] public void BlockedExitDoesNotConsumeTheGrenade()
        {
            CollectAll(); Prepare(); _physics.ExitFree = false;
            Assert.That(Launch(), Is.False);
            Assert.That(_runtime.GrenadeInFlight, Is.False); Assert.That(_equipment.Snapshot.GrenadePrepared, Is.True);
        }
        [Test] public void ExplosionWithoutTargetsStillConsumesAndRecoversBothPartsElsewhere()
        {
            CollectAll(); Prepare(); Launch();
            double expires = _runtime.Flight.ExpiresAt;
            _runtime.Step(Step(expires - .5)); Assert.That(_runtime.GrenadeInFlight, Is.True);
            _runtime.Step(Step(expires));
            Assert.That(_physics.Explosions, Is.EqualTo(1));
            Assert.That(_runtime.GrenadeInFlight, Is.False); Assert.That(_equipment.Snapshot.GrenadePrepared, Is.False);
            foreach (ulong id in new ulong[] { 1001, 1002 })
            {
                Assert.That(Part(id).State, Is.EqualTo(WeaponPartState.Available));
                Assert.That(Part(id).Generation, Is.EqualTo(2));
                Assert.That(Part(id).LocationId, Is.Not.Zero, "reaparece en otro banco");
                Assert.That(_runtime.CapturePartRecoveries().Single(r => r.PartId == id).Cycle, Is.EqualTo(1));
            }
        }
        [Test] public void LostProjectileRecoversPartsWithoutExploding()
        {
            CollectAll(); Prepare(); Launch(); _physics.Lose = true;
            _runtime.Step(Step());
            Assert.That(_physics.Explosions, Is.Zero);
            Assert.That(Part(1001).State, Is.EqualTo(WeaponPartState.Available));
            Assert.That(Part(1002).State, Is.EqualTo(WeaponPartState.Available));
        }
        [Test] public void DuplicateOrOldGenerationRecoveryIsIgnored()
        {
            CollectAll(); Prepare(); Launch();
            ulong generation = _runtime.Flight.Generation; _physics.Lose = true; _runtime.Step(Step());
            ulong revision = _equipment.Snapshot.EquipmentRevision;
            Assert.That(_runtime.Recover(generation), Is.False);
            Assert.That(_runtime.Recover(generation - 1), Is.False);
            Assert.That(_equipment.Snapshot.EquipmentRevision, Is.EqualTo(revision));
        }
        [Test] public void RecoveredPartsCanBeCollectedAgainAndAssemble()
        {
            CollectAll(); Prepare(); Launch(); _physics.Lose = true; _runtime.Step(Step());

            Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1001), 2)),
                Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1002), 2)),
                Is.EqualTo(WeaponPickupResult.Accepted));
            Assert.That(_equipment.Snapshot.Weapons, Is.EqualTo(InstalledWeapons.KineticGravity));
        }
        [Test] public void HudHintReturnsOnlyAfterBothRecoveredPartsAreCollectedAgain()
        {
            CollectAll(); Prepare(); Launch(); _physics.Lose = true; _runtime.Step(Step());
            StringAssert.Contains("Recupera las dos partes", _runtime.Message);
            Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1001), 2)),
                Is.EqualTo(WeaponPickupResult.Accepted));
            _runtime.Step(Step());
            StringAssert.Contains("Recupera las dos partes", _runtime.Message);
            Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1002), 2)),
                Is.EqualTo(WeaponPickupResult.Accepted));
            _runtime.Step(Step());
            StringAssert.StartsWith("Arma montada → F preparar", _runtime.Message);
        }
        [Test] public void BankSelectionSkipsClosedGatesOtherSegmentsAndPreviousLocation()
        {
            var banks = new[]
            {
                new PartRecoveryBank(1001, 0, 1), new PartRecoveryBank(1001, 1, 2),
                new PartRecoveryBank(1001, 2, 1, 77), new PartRecoveryBank(1001, 3, 1)
            };
            Assert.That(PartRecoveryRules.Select(banks, 1001, 0, 1, 1, g => false), Is.EqualTo(3));
            Assert.That(PartRecoveryRules.Select(banks, 1001, 0, 3, 1, g => true), Is.EqualTo(2));
            var onlyBehindGate = new[] { new PartRecoveryBank(1001, 0, 1), new PartRecoveryBank(1001, 2, 1, 77) };
            Assert.That(PartRecoveryRules.Select(onlyBehindGate, 1001, 0, 1, 1, g => false), Is.EqualTo(-1), "banco inaccesible");
            Assert.That(PartRecoveryRules.Select(banks, 1001, 0, 1, 0, g => true), Is.EqualTo(-1), "sin segmento");
        }
        [Test] public void ConsecutiveRecoveriesRotateAndNeverRepeatThePreviousBank()
        {
            CollectAll();
            ulong previous = Part(1001).LocationId;
            for (int i = 0; i < 4; ++i)
            {
                Assert.That(Prepare(), Is.True); Assert.That(Launch(), Is.True);
                _physics.Lose = true; _runtime.Step(Step()); _physics.Lose = false;
                Assert.That(Part(1001).LocationId, Is.Not.EqualTo(previous));
                Assert.That(Part(1001).LocationId, Is.Not.EqualTo(3UL), "nunca detrás de la compuerta cerrada");
                previous = Part(1001).LocationId;
                ulong g1 = Part(1001).Generation, g2 = Part(1002).Generation;
                Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1001), g1)),
                    Is.EqualTo(WeaponPickupResult.Accepted));
                Assert.That(_equipment.Collect(_scope.Context(new CommandId(_player, ++_sequence, 7), new Fracture.Contracts.EntityId(1002), g2)),
                    Is.EqualTo(WeaponPickupResult.Accepted));
            }
        }
        [Test] public void RestoreKeepsCyclesAndCancelsFlightWithoutRedrawing()
        {
            CollectAll(); Prepare(); Launch(); _physics.Lose = true; _runtime.Step(Step());
            var saved = _runtime.CapturePartRecoveries();
            _physics.Lose = false;
            _runtime.RestorePartRecoveries(saved);
            Assert.That(_runtime.CapturePartRecoveries(), Is.EqualTo(saved));
            Assert.That(_runtime.GrenadeInFlight, Is.False);
            Assert.Throws<ArgumentException>(() => _runtime.RestorePartRecoveries(saved.Take(8).ToArray()));
            var unknownBank = saved.Select(r => r.PartId == 1001 ? new CampaignPartRecovery(1001, 9, r.Cycle) : r).ToArray();
            Assert.Throws<ArgumentException>(() => _runtime.RestorePartRecoveries(unknownBank));
        }
        [Test] public void RestoreDuringLiveFlightKeepsInventoryAndNeverExplodesLater()
        {
            CollectAll(); Assert.That(Prepare(), Is.True);
            var saved = _runtime.CapturePartRecoveries(); var before = _equipment.Snapshot;
            Assert.That(Launch(), Is.True); Assert.That(_runtime.GrenadeInFlight, Is.True);
            _runtime.RestorePartRecoveries(saved);
            Assert.That(_runtime.GrenadeInFlight, Is.False);
            Assert.That(_runtime.CapturePartRecoveries(), Is.EqualTo(saved), "bancos y ciclos intactos");
            for (int i = 0; i < 120; ++i) _runtime.Step(Step());
            Assert.That(_physics.Explosions, Is.Zero, "el vuelo cancelado no explota después");
            var after = _equipment.Snapshot;
            Assert.That(after.GrenadePrepared, Is.True); Assert.That(after.GrenadeGeneration, Is.EqualTo(before.GrenadeGeneration));
            foreach (ulong id in new ulong[] { 1001, 1002 })
            {
                Assert.That(Part(id).State, Is.EqualTo(WeaponPartState.ReservedForGrenade));
                Assert.That(Part(id).Generation, Is.EqualTo(before.Parts.Single(x => x.Id == id).Generation));
            }
            Assert.That(_runtime.CapturePartRecoveries(), Is.EqualTo(saved), "sin recuperación fantasma");
        }
        [Test] public void TwoPlayersContendingForFAndGResolveOnce()
        {
            var other = new PlayerId(2); _equipment.ObservePlayer(other, 2, 7, true);
            CollectAll();
            ulong revision = _equipment.Snapshot.EquipmentRevision; var step = Step();
            bool first = _runtime.Act(_scope.Context(new CommandId(_player, ++_sequence, 2)), revision, true, false,
                AbilityKind.Push, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, step);
            bool second = _runtime.Act(_scope.Context(new CommandId(other, ++_sequence, 2)), revision, true, false,
                AbilityKind.Gravity, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, step);
            Assert.That(first, Is.True); Assert.That(second, Is.False, "la revisión ya cambió: F del otro no desmonta ni repite");
            Assert.That(_equipment.Snapshot.GrenadePrepared, Is.True);
            Assert.That(_equipment.Snapshot.GrenadeAbility, Is.EqualTo(AbilityKind.Push));
            revision = _equipment.Snapshot.EquipmentRevision; step = Step();
            first = _runtime.Act(_scope.Context(new CommandId(other, ++_sequence, 2)), revision, false, true,
                AbilityKind.Push, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, step);
            second = _runtime.Act(_scope.Context(new CommandId(_player, ++_sequence, 2)), revision, false, true,
                AbilityKind.Push, MagneticPolarity.Positive, Vector3.zero, Vector3.forward, step);
            Assert.That(first, Is.True); Assert.That(second, Is.False, "una sola granada en vuelo");
            Assert.That(_runtime.Flight.Player, Is.EqualTo(other));
            for (int i = 0; i < 60; ++i) _runtime.Step(Step());
            Assert.That(_physics.Explosions, Is.EqualTo(1));
        }
        [Test] public void GrenadeRechargesMagneticSignWithinQuotaAndReleasesCapture()
        {
            var rules = new MagnetismRules(new MagnetismSettings(10, 10, 10, 10, 10, 1, 1, 1));
            Assert.That(rules.TryGrenadeCharge(5, MagneticPolarity.Positive), Is.True);
            Assert.That(rules.TryGrenadeCharge(5, MagneticPolarity.Positive), Is.False, "mismo signo no consume");
            Assert.That(rules.TryGrenadeCharge(6, MagneticPolarity.Positive), Is.False, "cupo positivo lleno");
            Assert.That(rules.TryGrenadeCharge(5, MagneticPolarity.Negative), Is.True, "cambiar signo dentro del cupo");
            Assert.That(rules.Polarity(5), Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(rules.TryGrenadeCharge(6, MagneticPolarity.Positive), Is.True, "el positivo quedó libre");
            Assert.That(rules.TryGrenadeCharge(6, MagneticPolarity.Negative), Is.False, "cupo negativo lleno");
            rules.RestoreCapture(7, MagneticPolarity.Positive);
            Assert.That(rules.State.LatchedBody, Is.EqualTo(7));
            Assert.That(rules.TryGrenadeCharge(7, MagneticPolarity.Negative), Is.True);
            Assert.That(rules.State.LatchedBody, Is.Zero, "cambiar signo suelta la pieza capturada");
        }
        [Test] public void PreparedGrenadeFromAnotherLevelIsDismantledOnEntry()
        {
            var photo = D058EquipmentTestData.Photo(WeaponPartState.Collected, grenade: true);
            var rules = new WeaponInventoryRules(D058EquipmentTestData.Catalog(), LevelId.N2, 10, 20, photo);
            Assert.That(rules.Snapshot.GrenadePrepared, Is.False);
            Assert.That(rules.Snapshot.Parts.Count(p => p.State == WeaponPartState.ReservedForGrenade), Is.Zero);
            var same = new WeaponInventoryRules(D058EquipmentTestData.Catalog(), LevelId.N1, 10, 20,
                D058EquipmentTestData.Photo(WeaponPartState.Available, grenade: true));
            Assert.That(same.Snapshot.GrenadePrepared, Is.True, "restaurar en el mismo nivel conserva la granada preparada");
        }
        [Test] public void AreaSelectionExcludesActorsAndRespectsLimitsAndMasses()
        {
            var candidates = new[]
            {
                new GrenadeCandidate(1, 1, 10), new GrenadeCandidate(2, 2, 10, actor: true),
                new GrenadeCandidate(3, 3, 90), new GrenadeCandidate(4, 4, 10), new GrenadeCandidate(5, 5, 10),
                new GrenadeCandidate(6, 6, 10), new GrenadeCandidate(7, 20, 10), new GrenadeCandidate(1, 1, 10)
            };
            Assert.That(GrenadeAreaRules.Select(candidates, AbilityKind.Push, Settings), Is.EqualTo(new ulong[] { 1, 4, 5, 6 }));
            Assert.That(GrenadeAreaRules.Select(candidates, AbilityKind.Gravity, Settings), Is.EqualTo(new ulong[] { 1, 3, 4, 5 }));
            var wind = new[] { new GrenadeCandidate(8, 2, 10, wind: true), new GrenadeCandidate(9, 1, 10, wind: true) };
            Assert.That(GrenadeAreaRules.Select(wind, AbilityKind.Wind, Settings), Is.EqualTo(new ulong[] { 9 }));
            var heavyNearest = new[] { new GrenadeCandidate(11, 1, 100, wind: true, eligible: false), new GrenadeCandidate(12, 2, 40, wind: true) };
            Assert.That(GrenadeAreaRules.Select(heavyNearest, AbilityKind.Wind, Settings), Is.EqualTo(new ulong[] { 12 }),
                "el viento descarta el cuerpo no admisible antes de limitar a uno");
            Assert.That(GrenadeAreaRules.Select(new[] { new GrenadeCandidate(10, 1, 10) }, AbilityKind.Magnetism, Settings), Is.Empty);
        }
        [Test] public void FlightIntegratesBallisticallyAndFuseIsOneSecond()
        {
            CollectAll(); Prepare(); Launch();
            var flight = _runtime.Flight;
            Assert.That(flight.ExpiresAt - _tick * .02, Is.EqualTo(1).Within(1e-6));
            var next = GrenadeRules.Advance(flight, new Vector3(0, -10, 0), .1f);
            Assert.That(next.Velocity.y, Is.EqualTo(2 - 1).Within(1e-5));
            Assert.That(next.Position.y - flight.Position.y, Is.EqualTo(.2f - .05f).Within(1e-5));
        }
    }
}
