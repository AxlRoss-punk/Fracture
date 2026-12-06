using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    [Category("D060Pure")]
    public sealed class D060BeamShieldTests
    {
        private static GuardianBeamSettings Settings(bool enabled = true) => new GuardianBeamSettings(enabled, 1.2f, 1, 3.5f, 10, 15);
        private static PlayerShieldRules Shield(bool available = true) => new PlayerShieldRules(new PlayerShieldSettings(3, 100), available);
        private static PlayerHealthRules Health() => new PlayerHealthRules(new PlayerId(1), PlayerHealthRulesTests.Settings);
        private static SimulationStep Step(ulong tick, float delta = .02f) => new SimulationStep(tick, delta, tick * (double)delta);
        private static void Advance(GuardianBeamRules beam, ulong tick, int target = 0, bool interrupted = false,
            SentinelState state = SentinelState.Chase, Vector3? aim = null, float delta = .02f)
            => beam.Step(Step(tick, delta), state, target, Vector3.zero, aim ?? Vector3.forward * 5, interrupted);
        private static GuardianBeamRules Warning()
        { var beam = new GuardianBeamRules(Settings()); Advance(beam, 0); Advance(beam, 175); return beam; }
        private static bool Hit(PlayerHealthRules h, PlayerShieldRules shield, double time, bool grace = false,
            Vector3? toward = null, float interval = 1)
            => h.Beam(10, 15, interval, time, grace, shield, Vector3.forward, toward ?? Vector3.forward);

        [Test]
        public void CycleUsesInitialRechargeWarningTwoPulsesAndRechargeFromSecondPulse()
        {
            var beam = new GuardianBeamRules(Settings()); Advance(beam, 0);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Advance(beam, 174); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Advance(beam, 175); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
            Assert.That(beam.Snapshot.EndTick, Is.EqualTo(235));
            Advance(beam, 234); Assert.That(beam.TakePulse(234, out _), Is.False);
            Advance(beam, 235); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Firing));
            Assert.That(beam.TakePulse(235, out var first), Is.True);
            Advance(beam, 284); Assert.That(beam.TakePulse(284, out _), Is.False);
            Advance(beam, 285); Assert.That(beam.TakePulse(285, out var second), Is.True);
            Assert.That(second.PulseId, Is.EqualTo(first.PulseId + 1));
            Assert.That(second.DischargeId, Is.EqualTo(first.DischargeId));
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Assert.That(beam.Snapshot.EndTick, Is.EqualTo(460));
            Assert.That(beam.BlocksCapture, Is.True, "El tick del segundo pulso todavía es descarga.");
            Advance(beam, 286); Assert.That(beam.BlocksCapture, Is.False);
            Advance(beam, 459); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Advance(beam, 460); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
            Assert.That(beam.Snapshot.DischargeId, Is.EqualTo(first.DischargeId + 1));
        }
        [TestCase(10f, true), TestCase(10.001f, false)]
        public void BeamRangeIsIndependentOfDetectionAndInclusive(float range, bool expected)
        {
            var beam = new GuardianBeamRules(Settings()); Advance(beam, 0);
            Advance(beam, 175, aim: Vector3.forward * range);
            Assert.That(beam.Snapshot.Phase == GuardianBeamPhase.Warning, Is.EqualTo(expected));
        }
        [Test]
        public void WarningStartsOnlyWithTargetInFrontCone()
        {
            // Prueba manual 9ca0386: de espaldas (detectado por proximidad) el jefe no empieza a apuntar.
            Assert.That(GuardianBeamRules.Faces(Vector3.zero, Vector3.forward, Vector3.forward * 5, 130f), Is.True);
            Assert.That(GuardianBeamRules.Faces(Vector3.zero, Vector3.forward, Quaternion.Euler(0, 64f, 0) * Vector3.forward * 5, 130f), Is.True);
            Assert.That(GuardianBeamRules.Faces(Vector3.zero, Vector3.forward, Quaternion.Euler(0, 66f, 0) * Vector3.forward * 5, 130f), Is.False);
            Assert.That(GuardianBeamRules.Faces(Vector3.zero, Vector3.forward, Vector3.back * 2, 130f), Is.False);
            Assert.That(GuardianBeamRules.Faces(Vector3.zero, Vector3.forward, Vector3.up * 2, 130f), Is.False, "Sin dirección horizontal no hay frente.");
            var beam = new GuardianBeamRules(Settings()); Advance(beam, 0);
            beam.Step(Step(175), SentinelState.Chase, 0, Vector3.up, Vector3.back * 3, false, false, facing: false);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Idle));
            beam.Step(Step(176), SentinelState.Chase, 0, Vector3.up, Vector3.forward * 3, false, false, facing: true);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
        }
        [Test]
        public void IdleRequiresVisibleChaseAndLocksOriginAndDirectionForBothPulses()
        {
            var beam = new GuardianBeamRules(Settings()); Advance(beam, 0); Advance(beam, 175, target: -1);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Idle));
            Advance(beam, 176, state: SentinelState.Search);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Idle));
            Advance(beam, 177); var locked = beam.Snapshot;
            beam.Step(Step(237), SentinelState.Chase, 0, Vector3.right, Vector3.left * 5, false);
            Assert.That(beam.TakePulse(237, out var first), Is.True);
            Advance(beam, 287, aim: Vector3.back * 5);
            Assert.That(beam.TakePulse(287, out var second), Is.True);
            Assert.That(first.Origin, Is.EqualTo(locked.Origin)); Assert.That(second.Origin, Is.EqualTo(locked.Origin));
            Assert.That(first.Direction, Is.EqualTo(Vector3.forward)); Assert.That(second.Direction, Is.EqualTo(first.Direction));
        }
        [TestCase(false), TestCase(true)]
        public void CancellationInWarningOrFiringRequiresWholeRechargeAndNewWarning(bool firing)
        {
            var beam = Warning(); if (firing) Advance(beam, 235);
            ulong cancel = firing ? 236UL : 176UL;
            Advance(beam, cancel, interrupted: true);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Assert.That(beam.TakePulse(cancel, out _), Is.False);
            Advance(beam, cancel + 174); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Advance(beam, cancel + 175); Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
            Assert.That(beam.TakePulse(cancel + 175, out _), Is.False);
            Assert.That(beam.Snapshot.EndTick, Is.EqualTo(cancel + 235));
        }
        [TestCase(-1, SentinelState.Chase), TestCase(1, SentinelState.Chase)]
        [TestCase(0, SentinelState.Manipulated), TestCase(0, SentinelState.Neutralized), TestCase(0, SentinelState.Search)]
        public void LosingOrReplacingTheTargetAndLeavingChaseCancel(int target, SentinelState state)
        {
            var beam = Warning(); Advance(beam, 176, target: target, state: state);
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
        }
        [Test]
        public void EveryPulseIsConsumedOnceEvenOnMissAndDuplicateOrOldStepsDoNothing()
        {
            var beam = Warning(); Assert.That(beam.BlocksNavigation, Is.True); Assert.That(beam.BlocksCapture, Is.True);
            Advance(beam, 235); Assert.That(beam.BlocksCapture, Is.True);
            Assert.That(beam.TakePulse(235, out var pulse), Is.True);
            Advance(beam, 235); Advance(beam, 234);
            Assert.That(beam.TakePulse(235, out _), Is.False);
            Assert.That(beam.Snapshot.PulseId, Is.EqualTo(pulse.PulseId));
            Advance(beam, 285); Assert.That(beam.TakePulse(285, out _), Is.True);
            Assert.That(beam.TakePulse(285, out _), Is.False);
        }
        [Test]
        public void BeamDamageIsFifteenAndGraceImmunityAndCadencePrecedeShieldConsumption()
        {
            var h = Health(); var shield = Shield(); shield.ObserveInput(true, true, 1);
            Assert.That(Hit(h, shield, 0, true), Is.False); Assert.That(shield.Snapshot.Charges, Is.EqualTo(3));
            Assert.That(Hit(h, shield, 1, toward: Vector3.back), Is.True);
            Assert.That(h.Snapshot.Health, Is.EqualTo(85)); Assert.That(shield.Snapshot.Charges, Is.EqualTo(3));
            Assert.That(Hit(h, shield, 1.99), Is.False); Assert.That(shield.Snapshot.Charges, Is.EqualTo(3));
            Assert.That(Hit(h, shield, 2, interval: 2), Is.True);
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(2)); Assert.That(h.Snapshot.Health, Is.EqualTo(85));
            Assert.That(h.Snapshot.InvulnerableUntil, Is.EqualTo(3));
            Assert.That(Hit(h, shield, 3), Is.False, "La invulnerabilidad venció; la cadencia todavía no.");
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(2));
            Assert.That(h.Capture(20, 3, false), Is.True); Assert.That(h.Snapshot.Health, Is.EqualTo(60));
        }
        [Test]
        public void BlockAndUnblockedHitGrantSameImmunityAndNeverLeakDamage()
        {
            var h = Health(); var shield = Shield(); shield.ObserveInput(true, true, 1);
            Assert.That(Hit(h, shield, 0), Is.True); Assert.That(h.Snapshot.Health, Is.EqualTo(100));
            Assert.That(h.Capture(20, .5, false), Is.False);
            Assert.That(h.Damage(30, PlayerDamageCause.Contact, 10, 1, .99, false), Is.False);
            Assert.That(Hit(h, shield, .02f * 50d), Is.True, "Segundo pulso al segundo de simulación float.");
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(1));
        }
        [Test]
        public void ShieldEventCannotReenterTheImpactChannelBeforeImmunityIsPublished()
        {
            var h = Health(); var shield = Shield(); shield.ObserveInput(true, true, 1);
            bool capture = true;
            shield.Changed += _ => capture = h.Capture(20, 0, false);
            Assert.That(Hit(h, shield, 0), Is.True);
            Assert.That(capture, Is.False); Assert.That(h.Snapshot.Health, Is.EqualTo(100));
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(2));
        }
        [TestCase(0f, true), TestCase(50f, true), TestCase(50.01f, false), TestCase(180f, false)]
        public void FrontalArcIsOneHundredDegrees(float angle, bool expected)
        {
            var shield = Shield(); shield.ObserveInput(true, true, 1);
            double radians = angle * Math.PI / 180;
            var toward = new Vector3((float)Math.Sin(radians), 0, (float)Math.Cos(radians));
            Assert.That(shield.TryBlock(PlayerDamageCause.Beam, Vector3.forward, toward), Is.EqualTo(expected));
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(expected ? 2 : 3));
        }
        [TestCase(PlayerDamageCause.Sentinel), TestCase(PlayerDamageCause.Contact), TestCase(PlayerDamageCause.Void)]
        public void ShieldOnlyBlocksBeam(PlayerDamageCause cause)
        {
            var shield = Shield(); shield.ObserveInput(true, true, 1);
            Assert.That(shield.TryBlock(cause, Vector3.forward, Vector3.forward), Is.False);
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(3));
        }
        [Test]
        public void ThirdBlockBreaksAndRepairDoesNotRaiseItAndNextHitDamagesHealth()
        {
            var h = Health(); var shield = Shield(); shield.ObserveInput(true, true, 1);
            for (int i = 0; i < 3; ++i) Assert.That(Hit(h, shield, i), Is.True);
            Assert.That(shield.Snapshot.Charges, Is.Zero); Assert.That(shield.BlocksActions, Is.False);
            Assert.That(Hit(h, shield, 3), Is.True); Assert.That(h.Snapshot.Health, Is.EqualTo(85));
            Assert.That(shield.RepairCapsule(), Is.True); Assert.That(shield.Snapshot.Charges, Is.EqualTo(1));
            Assert.That(shield.Snapshot.Active, Is.False);
        }
        [Test]
        public void RestoreFillsLowersAndRejectsAnOldHeldSample()
        {
            var shield = Shield(); shield.ObserveInput(true, true, 10);
            shield.TryBlock(PlayerDamageCause.Beam, Vector3.forward, Vector3.forward); shield.Restore();
            Assert.That(shield.Snapshot.Charges, Is.EqualTo(3)); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, true, 10); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, true, 11); Assert.That(shield.Snapshot.Active, Is.True);
            shield.ObserveInput(false, false, 0); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, true, 11); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, false, 12); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, true, 13); Assert.That(shield.Snapshot.Active, Is.True);
            shield.ObserveInput(false, true, 14); Assert.That(shield.Snapshot.Active, Is.False);
            shield.ObserveInput(true, false, ulong.MaxValue);
            shield.ObserveInput(true, true, 15); Assert.That(shield.Snapshot.Active, Is.True, "El contexto rechazado no envenena la secuencia válida.");
        }
        [Test]
        public void InputGapKeepsARaisedShieldButNeverRaisesIt()
        {
            // QBeam-06 (2P cliente): ticks sin entrada nueva repetían ShieldSample y bajaban el escudo mantenido.
            var shield = Shield(); shield.ObserveInput(true, true, 5); Assert.That(shield.Snapshot.Active, Is.True);
            ulong revision = shield.Snapshot.Revision;
            for (int i = 0; i < 40; ++i) shield.ObserveInput(true, true, 5);
            Assert.That(shield.Snapshot.Active, Is.True, "Un hueco de entrada no baja el escudo mantenido.");
            Assert.That(shield.Snapshot.Revision, Is.EqualTo(revision), "Sin parpadeo ni publicaciones espurias.");
            Assert.That(shield.TryBlock(PlayerDamageCause.Beam, Vector3.forward, Vector3.forward), Is.True);
            shield.ObserveInput(false, true, 5); Assert.That(shield.Snapshot.Active, Is.False, "La última entrada conocida sin Q baja.");
            shield.ObserveInput(true, true, 5); Assert.That(shield.Snapshot.Active, Is.False, "Una muestra obsoleta jamás alza.");
            shield.ObserveInput(true, true, 6); Assert.That(shield.Snapshot.Active, Is.True);
            shield.ObserveInput(true, false, 6); Assert.That(shield.Snapshot.Active, Is.False, "Contexto inválido baja aunque se repita.");
        }
        [TestCase(100f, true, InteractionReason.Activated, 100f, 3)]
        [TestCase(50f, false, InteractionReason.Activated, 75f, 3)]
        [TestCase(50f, true, InteractionReason.Activated, 75f, 3)]
        [TestCase(100f, false, InteractionReason.ResourceFull, 100f, 3)]
        public void CapsuleRepairsOneBesidesEnergyAndLeavesBothFull(float energyValue, bool damaged,
            InteractionReason expected, float finalEnergy, int finalCharges)
        {
            var scope = D058EnergyTestData.Scope(); var energy = D058EnergyTestData.Player(initial: energyValue);
            var shield = Shield(); if (damaged) { shield.ObserveInput(true, true, 1); shield.TryBlock(PlayerDamageCause.Beam, Vector3.forward, Vector3.forward); }
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(energy, shield);
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 1, target: 1)), Is.EqualTo(expected));
            Assert.That(energy.Resources.Energy, Is.EqualTo(finalEnergy)); Assert.That(shield.Snapshot.Charges, Is.EqualTo(finalCharges));
            Assert.That(EnergyPickupRules.IsAvailable(D058EnergyTestData.Catalog, world.Snapshot, new EntityId(1)),
                Is.EqualTo(expected == InteractionReason.ResourceFull));
            if (expected == InteractionReason.Activated)
                Assert.That(world.Collect(D058EnergyTestData.Context(scope, 2, target: 1)), Is.EqualTo(InteractionReason.AlreadyCollected));
        }
        [Test]
        public void CapsuleHasOneWinnerEvenWhenAnEnergyEventTriesToCollectAgain()
        {
            var scope = D058EnergyTestData.Scope(); var a = D058EnergyTestData.Player(initial: 50); var b = D058EnergyTestData.Player(2, 50);
            var world = new EnergyPickupRules(scope, D058EnergyTestData.Settings, D058EnergyTestData.Catalog); world.Register(a); world.Register(b);
            InteractionReason repeated = InteractionReason.Activated;
            a.ResourcesChanged += _ => repeated = world.Collect(D058EnergyTestData.Context(scope, 1, 2, target: 1));
            Assert.That(world.Collect(D058EnergyTestData.Context(scope, 1, target: 1)), Is.EqualTo(InteractionReason.Activated));
            Assert.That(repeated, Is.EqualTo(InteractionReason.AlreadyCollected)); Assert.That(b.Resources.Energy, Is.EqualTo(50));
        }
        [Test]
        public void UnavailableRulesHaveNoEffectAndRestoreBeamStartsInRechargeWithoutOldPulse()
        {
            var shield = Shield(false); shield.ObserveInput(true, true, 1);
            Assert.That(shield.BlocksActions, Is.False); Assert.That(shield.RepairCapsule(), Is.False);
            var disabled = new GuardianBeamRules(Settings(false));
            foreach (ulong tick in new ulong[] { 0, 175, 235, 285, 1000 }) Advance(disabled, tick);
            Assert.That(disabled.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Idle));
            Assert.That(disabled.TakePulse(1000, out _), Is.False); Assert.That(disabled.BlocksCapture, Is.False);
            var beam = Warning(); Advance(beam, 235); beam.Reset(Step(235));
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
            Assert.That(beam.TakePulse(235, out _), Is.False); Assert.That(beam.BlocksCapture, Is.False);
            Assert.That(beam.Snapshot.EndTick, Is.EqualTo(410));
        }
        [Test]
        public void RaisedShieldDropsAllOffenseWhileMovementJumpInteractionAndRetrySurvive()
        {
            var frame = new PlayerInputFrame(Vector2.right, 20, 5, true, true, 3, true, 7, AbilityKind.Gravity,
                true, true, MagneticPolarity.Negative, true, true, 8, true, true, true, true, true);
            var blocked = frame.WithoutOffense();
            Assert.That(blocked.AbilityPressed || blocked.GrenadePreparePressed || blocked.GrenadeThrowPressed
                || blocked.MagnetismRemovePressed || blocked.MagnetismResetPressed, Is.False);
            Assert.That(blocked.Move, Is.EqualTo(frame.Move)); Assert.That(blocked.JumpPressed, Is.True);
            Assert.That(blocked.InteractHeld && blocked.RetryHeld && blocked.SprintHeld && blocked.ShieldHeld, Is.True);
        }
        [Test]
        public void OfflineAndFusionTickRatesProduceSamePulseTimesAndShieldHealthOutcome()
        {
            var offline = Trace(.02f); var fusion = Trace(1f / 60f);
            Assert.That(offline.Count, Is.EqualTo(2)); Assert.That(fusion.Count, Is.EqualTo(2));
            for (int i = 0; i < offline.Count; ++i) Assert.That(fusion[i], Is.EqualTo(offline[i]).Within(.00001));
        }
        private static List<double> Trace(float delta)
        {
            var beam = new GuardianBeamRules(Settings()); var shield = Shield(); var h = Health(); var times = new List<double>();
            for (ulong tick = 0; tick * (double)delta < 7; ++tick)
            {
                shield.ObserveInput(true, true, tick + 1); Advance(beam, tick, delta: delta);
                if (!beam.TakePulse(tick, out _)) continue;
                times.Add(tick * (double)delta); Assert.That(Hit(h, shield, tick * (double)delta), Is.True);
            }
            Assert.That(h.Snapshot.Health, Is.EqualTo(100)); Assert.That(shield.Snapshot.Charges, Is.EqualTo(1)); return times;
        }
        [TestCase(false), TestCase(true)]
        public void SafeTargetCannotStartWarningAndLeavingZoneAllowsIt(bool protectedTarget)
        {
            var zones = protectedTarget ? new BeamSafeZoneRules(new[] { new Bounds(Vector3.forward * 5, Vector3.one) })
                : BeamSafeZoneRules.Empty;
            var beam = new GuardianBeamRules(Settings());
            foreach (ulong tick in new ulong[] { 0, 175, 235, 285 })
                beam.Step(Step(tick), SentinelState.Chase, 0, Vector3.zero, Vector3.forward * 5, false,
                    zones.Contains(Vector3.forward * 5));
            Assert.That(beam.Snapshot.DischargeId, Is.EqualTo(protectedTarget ? 0UL : 1UL));
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(protectedTarget ? GuardianBeamPhase.Idle : GuardianBeamPhase.Cooldown));
            if (!protectedTarget) return;
            Assert.That(beam.TakePulse(285, out _), Is.False);
            beam.Step(Step(286), SentinelState.Chase, 0, Vector3.zero, Vector3.forward * 6, false,
                zones.Contains(Vector3.forward * 6));
            Assert.That(beam.Snapshot.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
            Assert.That(beam.Snapshot.EndTick, Is.EqualTo(346UL));
        }
        [Test]
        public void EnteringSafeZoneDuringWarningStillProducesConsumablePulsesWithLockedDirection()
        {
            var beam = Warning(); var locked = beam.Snapshot;
            foreach (ulong tick in new ulong[] { 235, 285 })
            {
                beam.Step(Step(tick), SentinelState.Chase, 0, Vector3.zero, Vector3.forward * 4, false, true);
                Assert.That(beam.TakePulse(tick, out var pulse), Is.True);
                Assert.That(pulse.Direction, Is.EqualTo(locked.Direction));
                Assert.That(beam.TakePulse(tick, out _), Is.False);
            }
        }
        [Test]
        public void SafeZonesAreAnImmutableUnionWithInclusiveFacesAndRejectNonFiniteCenters()
        {
            var bounds = new[] { new Bounds(new Vector3(0, 3, 2.8f), new Vector3(24, 6, 5.6f)),
                new Bounds(Vector3.right * 30, Vector3.one * 2) };
            var zones = new BeamSafeZoneRules(bounds);
            bounds[0] = new Bounds(Vector3.one * 1000, Vector3.one);
            Assert.That(zones.Contains(new Vector3(2, 1, 3)), Is.True, "Aparición B de N3.");
            foreach (float x in new[] { -12f, 12f }) foreach (float y in new[] { 0f, 6f })
                foreach (float z in new[] { 0f, 5.6f }) Assert.That(zones.Contains(new Vector3(x, y, z)), Is.True);
            Assert.That(zones.Contains(new Vector3(0, 3, 5.601f)), Is.False);
            Assert.That(zones.Contains(new Vector3(12.001f, 3, 3)), Is.False);
            Assert.That(zones.Contains(new Vector3(0, 6.001f, 3)), Is.False);
            Assert.That(zones.Contains(Vector3.right * 30), Is.True);
            Assert.That(zones.Contains(Vector3.right * 20), Is.False);
            Assert.That(zones.Contains(new Vector3(float.NaN, 1, 3)), Is.False);
            Assert.That(zones.Contains(new Vector3(0, float.PositiveInfinity, 3)), Is.False);
            Assert.That(BeamSafeZoneRules.Empty.Contains(Vector3.zero), Is.False);
        }
        [Test]
        public void SafeZonesRejectInvalidBounds()
        {
            Assert.Throws<ArgumentNullException>(() => new BeamSafeZoneRules(null));
            Assert.Throws<ArgumentException>(() => new BeamSafeZoneRules(new[] { new Bounds(Vector3.zero, Vector3.zero) }));
            Assert.Throws<ArgumentException>(() => new BeamSafeZoneRules(new[] { new Bounds(Vector3.zero, -Vector3.one) }));
            Assert.Throws<ArgumentException>(() => new BeamSafeZoneRules(new[] { new Bounds(Vector3.one * float.NaN, Vector3.one) }));
        }
        [Test]
        public void ExistingHealthSignatureAndCaptureBalanceRemainCompatible()
        {
            // Firma B5 del balance solo; el sello health de escena compone además el catálogo de peligros.
            Assert.That(PlayerHealthRulesTests.Settings.CombineSignature(14695981039346656037UL), Is.EqualTo(7909087815706631861UL));
            Assert.That(PlayerHealthRulesTests.Settings.CaptureDamage, Is.EqualTo(25));
            Assert.That(PlayerHealthRulesTests.Settings.CaptureInterval, Is.EqualTo(1.25f));
        }
    }

    public sealed class D060BeamShieldAdapterTests
    {
        private static void Field(object o, string name, object value)
            => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value);
        [Test]
        public void DefaultsDisableBeamAndShieldAndHealthSignatureStaysB5()
        {
            var data = ScriptableObject.CreateInstance<SentinelData>(); var shield = ScriptableObject.CreateInstance<PlayerShieldData>();
            var go = new GameObject("D060 defaults");
            try
            {
                Assert.That(data.BeamSettings.Enabled, Is.False); Assert.That(data.BeamSettings.WarningSeconds, Is.EqualTo(1.2f));
                Assert.That(data.BeamSettings.Damage, Is.EqualTo(15)); Assert.That(shield.Capture().Charges, Is.EqualTo(3));
                var config = go.AddComponent<PlayerShieldSceneConfig>();
                Assert.That(config.CreateRules(), Is.Null);
                Field(config, "_available", true); Field(config, "_data", shield);
                Assert.That(config.Available, Is.True, "El escudo está disponible desde N1.");
                Assert.That(config.CreateRules().Snapshot.Charges, Is.EqualTo(3));
                Field(config, "_level", LevelId.N2); Assert.That(config.CreateRules().Snapshot.Charges, Is.EqualTo(3));
                Field(config, "_level", LevelId.N3); Assert.That(config.CreateRules().Snapshot.Charges, Is.EqualTo(3));
                Field(config, "_level", (LevelId)0); Assert.That(config.CreateRules(), Is.Null);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(data); Object.DestroyImmediate(shield); }
        }
        [Test]
        public void PhysicalPieceBlocksAndOnlyTheNearestPlayerReceivesPulse()
        {
            var root = new GameObject("D060 raycast"); root.transform.position = Vector3.one * 10000;
            try
            {
                var front = new GameObject("front"); front.transform.SetParent(root.transform, false); front.transform.localPosition = Vector3.forward * 4;
                var a = front.AddComponent<BoxCollider>();
                var back = new GameObject("back"); back.transform.SetParent(root.transform, false); back.transform.localPosition = Vector3.forward * 7;
                var b = back.AddComponent<BoxCollider>();
                var piece = new GameObject("physical cover"); piece.transform.SetParent(root.transform, false); piece.transform.localPosition = Vector3.forward * 2;
                var cover = piece.AddComponent<BoxCollider>(); piece.AddComponent<Rigidbody>().isKinematic = true;
                UnityEngine.Physics.SyncTransforms();
                var pulse = new GuardianBeamSnapshot(GuardianBeamPhase.Firing, 0, 1, 1, 1, 1, root.transform.position, Vector3.forward);
                Assert.That(GuardianBeamPhysics.FirstPlayer(pulse, 10, 1, new Collider[] { b, a }), Is.EqualTo(-1));
                cover.enabled = false; UnityEngine.Physics.SyncTransforms();
                Assert.That(GuardianBeamPhysics.FirstPlayer(pulse, 10, 1, new Collider[] { b, a }), Is.EqualTo(1));
                front.transform.localPosition = Vector3.right * 4; UnityEngine.Physics.SyncTransforms();
                Assert.That(GuardianBeamPhysics.FirstPlayer(pulse, 10, 1, new Collider[] { b, a }), Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }
        [Test]
        public void FusionMapperCarriesHeldShieldAsButtonFifteenAndMonotonicSamples()
        {
            var type = Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
            var mapper = Activator.CreateInstance(type);
            var map = type.GetMethod("Map", new[] { typeof(PlayerInputFrame), typeof(bool) });
            var frame = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, shieldHeld: true);
            object a = map.Invoke(mapper, new object[] { frame, true }); var input = a.GetType();
            Assert.That(input.GetField("ButtonShield").GetRawConstantValue(), Is.EqualTo(15));
            object buttons = input.GetField("Buttons").GetValue(a);
            var isSet = buttons.GetType().GetMethod("IsSet", new[] { typeof(int) });
            Assert.That(isSet.Invoke(buttons, new object[] { 15 }), Is.EqualTo(true));
            object b = map.Invoke(mapper, new object[] { frame, false });
            buttons = input.GetField("Buttons").GetValue(b);
            Assert.That(isSet.Invoke(buttons, new object[] { 15 }), Is.EqualTo(false));
            Assert.That((ulong)input.GetField("ShieldSample").GetValue(b), Is.GreaterThan((ulong)input.GetField("ShieldSample").GetValue(a)));
        }
        [Test]
        public void HealthHudShowsThreeShieldSegmentsAndHidesTheWholeHintWhenUnavailable()
        {
            var go = new GameObject("D060 HUD", typeof(RectTransform));
            try
            {
                var text = go.AddComponent<TMPro.TextMeshProUGUI>();
                var view = go.AddComponent<Fracture.UI.PlayerHealthView>(); Field(view, "_text", text);
                view.Present(new PlayerHealthHudSnapshot(new PlayerHealthSnapshot(new PlayerId(1), 100, 100, 1,
                    PlayerDamageCause.None, 0), false, default, false, 3, CampaignRecoveryPhase.Playing,
                    CampaignRecoveryCause.None, LevelId.N2, 0, false));
                Assert.That(view.Text, Does.Not.Contain("escudo contra el rayo"));
                view.PresentShield(new PlayerShieldSnapshot(true, true, 2, 3, 1));
                Assert.That(view.Text, Does.Contain("[|][|][ ]"));
                Assert.That(view.Text, Does.Contain("Mantén Q: escudo contra el rayo"));
                view.PresentShield(new PlayerShieldSnapshot(true, false, 0, 3, 2)); Assert.That(view.Text, Does.Contain("ROTO"));
                view.PresentShield(default); Assert.That(view.Text, Does.Not.Contain("Escudo").And.Not.Contain("Mantén Q"));
            }
            finally { Object.DestroyImmediate(go); }
        }
        [TestCase("loss", SentinelKind.Guardian), TestCase("stunned", SentinelKind.Guardian)]
        [TestCase("adhered", SentinelKind.Guardian), TestCase("manipulated", SentinelKind.Guardian)]
        [TestCase("neutralized", SentinelKind.Guardian), TestCase("inactive", SentinelKind.Guardian)]
        [TestCase("completed", SentinelKind.Guardian)]
        [TestCase("loss", SentinelKind.Sentinel), TestCase("stunned", SentinelKind.Sentinel)]
        [TestCase("adhered", SentinelKind.Sentinel), TestCase("manipulated", SentinelKind.Sentinel)]
        [TestCase("neutralized", SentinelKind.Sentinel), TestCase("inactive", SentinelKind.Sentinel)]
        [TestCase("completed", SentinelKind.Sentinel)]
        public void ControllerCancelsWarningForEveryAuthoritativeInterruption(string reason, SentinelKind kind)
        {
            WithController((controller, target) =>
            {
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
                var step = new SimulationStep(176, .02f, 3.52);
                if (reason == "loss") controller.SetTargetAvailable(target, false);
                else if (reason == "stunned")
                {
                    var stun = new SentinelStunRules(1, 1); stun.TryStun(step, false); Field(controller, "_stun", stun);
                }
                else if (reason == "adhered") controller.ApplyAdhesion(MagneticPolarity.Positive, 500, step);
                else if (reason == "manipulated") Assert.That(controller.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
                else if (reason == "neutralized") controller.RestoreNeutralizedSilently();
                else if (reason == "inactive") controller.SetEncounterActive(false);
                else controller.SetBeamMissionActive(false);
                controller.Simulate(step);
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
                Assert.That(controller.TakeBeamPulse(176, out _), Is.False);
            }, kind: kind);
        }
        [TestCase(175UL, SentinelKind.Guardian), TestCase(235UL, SentinelKind.Guardian), TestCase(285UL, SentinelKind.Guardian)]
        [TestCase(175UL, SentinelKind.Sentinel), TestCase(235UL, SentinelKind.Sentinel), TestCase(285UL, SentinelKind.Sentinel)]
        public void ControllerCannotCaptureDuringWarningOrEitherPulse(ulong tick, SentinelKind kind)
        {
            WithController((controller, target) =>
            {
                if (tick >= 235) controller.Simulate(new SimulationStep(235, .02f, 4.7));
                if (tick >= 285) controller.Simulate(new SimulationStep(285, .02f, 5.7));
                Assert.That(controller.Beam.Phase, Is.EqualTo(tick == 175 ? GuardianBeamPhase.Warning
                    : tick == 235 ? GuardianBeamPhase.Firing : GuardianBeamPhase.Cooldown));
                if (tick >= 235)
                {
                    Assert.That(controller.TakeBeamPulse(tick, out var pulse), Is.True);
                    Assert.That(pulse.PulseId, Is.EqualTo(tick == 235 ? 1UL : 2UL));
                }
                var center = target.GetComponent<Collider>().bounds.center;
                Assert.That(controller.CanCatchTarget(target, center), Is.False);
                Field(controller, "_beam", null);
                Assert.That(controller.CanCatchTarget(target, center), Is.True, "Misma pose y objetivo: solo el rayo suspende la captura.");
            }, kind: kind);
        }
        [TestCase(.8f, SentinelKind.Guardian), TestCase(9.98f, SentinelKind.Guardian)]
        [TestCase(.8f, SentinelKind.Sentinel), TestCase(9.98f, SentinelKind.Sentinel)]
        public void InitializedBossEntersWarningForVisiblePlayerWithinBeamRange(float distance, SentinelKind kind)
        {
            WithController((controller, target) =>
            {
                Assert.That(controller.Beam.Origin.y - controller.transform.position.y, Is.EqualTo(1.5f));
                Assert.That(Vector3.Distance(controller.Beam.Origin, target.GetComponent<Collider>().bounds.center),
                    Is.LessThanOrEqualTo(10f));
                Assert.That(controller.Beam.DischargeId, Is.EqualTo(1UL));
                Assert.That(controller.Beam.StartTick, Is.EqualTo(175UL));
            }, distance, kind);
        }
        [Test]
        public void SentinelWithoutBeamNeverWarnsOrPulsesAndStillCaptures()
        {
            WithController((controller, target) =>
            {
                for (ulong tick = 176; tick <= 1000; ++tick)
                {
                    controller.Simulate(new SimulationStep(tick, .02f, tick * (double).02f));
                    Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Idle));
                    Assert.That(controller.TakeBeamPulse(tick, out _), Is.False);
                }
                Assert.That(controller.CanCatchTarget(target, target.GetComponent<Collider>().bounds.center), Is.True);
            }, kind: SentinelKind.Sentinel, beamEnabled: false);
        }
        [Test]
        public void D063Microrrobot_DisparaElRayoConAvisoPeroNuncaCaptura()
        {
            WithController((controller, target) =>
            {
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Warning), "Aviso de 1,2 s antes del primer pulso.");
                int pulses = 0;
                for (ulong tick = 176; tick <= 1000; ++tick)
                {
                    controller.Simulate(new SimulationStep(tick, .02f, tick * (double).02f));
                    if (controller.TakeBeamPulse(tick, out _)) ++pulses;
                    Assert.That(controller.CanCatchTarget(target, target.GetComponent<Collider>().bounds.center), Is.False,
                        "D-063: solo rayo, nunca captura (tick " + tick + ").");
                }
                Assert.That(pulses, Is.GreaterThan(0));
            }, kind: SentinelKind.Sentinel, beforeSimulation: (c, _) => Field(c.Data, "_canCatch", false));
        }
        [Test]
        public void SentinelBossResumesBeamAfterItsOwnEncounterIsReactivated()
        {
            WithController((controller, target) =>
            {
                controller.SetEncounterActive(false);
                controller.Simulate(new SimulationStep(176, .02f, 3.52));
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
                Assert.That(controller.TakeBeamPulse(176, out _), Is.False);
                controller.AdvanceGuardianEncounter(false);
                Assert.That(controller.EncounterActive, Is.False, "El receptor del Guardián no modifica este encuentro.");
                controller.SetEncounterActive(true);
                controller.Simulate(new SimulationStep(350, .02f, 7));
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Cooldown));
                controller.Simulate(new SimulationStep(351, .02f, 7.02));
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
                Assert.That(controller.Beam.DischargeId, Is.EqualTo(2UL));
            }, kind: SentinelKind.Sentinel);
        }
        [TestCase(SentinelKind.Guardian), TestCase(SentinelKind.Sentinel)]
        public void ControllerUsesTargetCenterAndDoesNotWarnInsideSceneSafeZone(SentinelKind kind)
        {
            WithController((controller, target) =>
            {
                Assert.That(controller.BeamSafeZones.Contains(target.position), Is.False, "Los pies están fuera; cuenta el centro.");
                target.position += Vector3.forward;
                UnityEngine.Physics.SyncTransforms();
                controller.Simulate(new SimulationStep(176, .02f, 3.52));
                Assert.That(controller.Beam.Phase, Is.EqualTo(GuardianBeamPhase.Warning));
            }, kind: kind, beforeSimulation: (controller, target) =>
            {
                CreateSafeZone(target.parent, new Bounds(target.GetComponent<Collider>().bounds.center, Vector3.one * .5f));
            }, expectedPhase: GuardianBeamPhase.Idle);
        }
        [TestCase("none", false, 85f, 3), TestCase("none", true, 100f, 2)]
        [TestCase("outside", false, 85f, 3), TestCase("outside", true, 100f, 2)]
        [TestCase("inside", false, 100f, 3), TestCase("inside", true, 100f, 3)]
        public void OfflinePulseInsideZoneConsumesPulseWithoutHealthOrShieldChanges(string location, bool raised,
            float expectedHealth, int expectedCharges)
        {
            WithController((controller, target) =>
            {
                // Aviso iniciado fuera; el jugador entra en la zona estática antes del impacto.
                var capsule = target.GetComponent<CharacterController>();
                if (location == "inside") target.position += Vector3.forward * .4f;
                UnityEngine.Physics.SyncTransforms();
                var host = new GameObject("D060 pulse adapter"); host.transform.SetParent(target.parent, false); host.SetActive(false);
                var driverType = Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true);
                var targetsType = Type.GetType("Fracture.Offline.OfflineTargetComposition, Fracture.Offline", true);
                var driver = host.AddComponent(driverType); var targets = host.AddComponent(targetsType);
                Field(targets, "_cameraPivot", target);
                Field(driver, "_targets", targets); Field(driver, "_capsule", capsule);
                Field(driver, "_sentinels", new[] { controller });
                var health = new PlayerHealthRules(new PlayerId(1), PlayerHealthRulesTests.Settings);
                var shield = new PlayerShieldRules(new PlayerShieldSettings(3, 100), true);
                shield.ObserveInput(raised, true, 1);
                Field(driver, "<Health>k__BackingField", health); Field(driver, "<Shield>k__BackingField", shield);
                var resolve = driverType.GetMethod("ResolveBeamDamage", BindingFlags.NonPublic | BindingFlags.Instance);
                var before = health.Snapshot; var beforeShield = shield.Snapshot;
                var step = new SimulationStep(235, .02f, 4.7);
                controller.Simulate(step);
                Assert.That(controller.Beam.PulseId, Is.EqualTo(1UL));
                Assert.That(GuardianBeamPhysics.FirstPlayer(controller.Beam, 10, controller.Data.OccluderMask,
                    new Collider[] { capsule }), Is.Zero, "El pulso alcanza la cápsula antes del filtro de zona.");
                resolve.Invoke(driver, new object[] { step, false });
                Assert.That(health.Snapshot.Health, Is.EqualTo(expectedHealth));
                Assert.That(shield.Snapshot.Charges, Is.EqualTo(expectedCharges));
                if (location == "inside")
                {
                    Assert.That(health.Snapshot.Revision, Is.EqualTo(before.Revision));
                    Assert.That(health.Snapshot.InvulnerableUntil, Is.EqualTo(before.InvulnerableUntil));
                    Assert.That(shield.Snapshot.Revision, Is.EqualTo(beforeShield.Revision));
                }
                Assert.That(controller.TakeBeamPulse(235, out _), Is.False);
                resolve.Invoke(driver, new object[] { step, false });
                Assert.That(health.Snapshot.Health, Is.EqualTo(expectedHealth));
                Assert.That(shield.Snapshot.Charges, Is.EqualTo(expectedCharges));
            }, beforeSimulation: (controller, target) =>
            {
                // Una sola geometría desde el aviso hasta el impacto. Configurar la cápsula
                // inactiva y activarla al terminar evita consultar una forma nativa anterior.
                target.gameObject.SetActive(false);
                Object.DestroyImmediate(target.GetComponent<BoxCollider>());
                var capsule = target.gameObject.AddComponent<CharacterController>();
                capsule.center = Vector3.up; capsule.height = 2; capsule.radius = .25f;
                target.rotation = Quaternion.Euler(0, 180, 0);
                target.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                if (location != "none") CreateSafeZone(target.parent, new Bounds(target.GetComponent<Collider>().bounds.center
                    + Vector3.forward * (location == "inside" ? .4f : 4), Vector3.one * .2f));
            });
        }
        [Test]
        public void SceneResolutionMatchesOfflineAndFusionBindingAndExcludesOtherScenes()
        {
            // Como las demás pruebas de composición: escena de contenido = escena vacía nueva (Single).
            // La escena del Runner es una escena de vista previa: EditMode no permite escenas aditivas
            // nuevas mientras haya una escena sin título y sin guardar.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), runnerScene = default;
            GameObject content = null, actor = null;
            try
            {
                content = new GameObject("content");
                runnerScene = EditorSceneManager.NewPreviewScene();
                actor = new GameObject("fusion actor"); actor.SetActive(false);
                SceneManager.MoveGameObjectToScene(actor, runnerScene);
                Assert.That(actor.scene, Is.EqualTo(runnerScene));
                Assert.That(content.scene, Is.EqualTo(scene));
                Assert.That(BeamSafeZone.Resolve(scene).Contains(Vector3.zero), Is.False);
                var a = CreateSafeZone(content.transform, new Bounds(Vector3.zero, Vector3.one * 2));
                CreateSafeZone(content.transform, new Bounds(Vector3.right * 10, Vector3.one * 2));
                var inactive = CreateSafeZone(content.transform, new Bounds(Vector3.right * 20, Vector3.one * 2));
                inactive.gameObject.SetActive(false);
                var disabled = CreateSafeZone(content.transform, new Bounds(Vector3.right * 30, Vector3.one * 2));
                disabled.enabled = false;
                // Los límites mundiales no dependen del Transform de organización.
                content.transform.SetPositionAndRotation(Vector3.one * 100, Quaternion.Euler(0, 45, 0));
                content.transform.localScale = Vector3.one * 3;
                var offline = BeamSafeZone.Resolve(scene);
                actor.AddComponent<NavMeshAgent>().enabled = false;
                var fusion = actor.AddComponent<SentinelController>();
                Assert.That(fusion.BeamSafeZones.Contains(Vector3.zero), Is.False, "La escena del Runner no tiene zonas.");
                fusion.ConfigureBeamSafeZones(scene); // mismo enlace usado por NetSentinel.Spawned
                foreach (var point in new[] { Vector3.zero, Vector3.one, Vector3.right * 10, Vector3.right * 5,
                    Vector3.right * 20, Vector3.right * 30 })
                    Assert.That(fusion.BeamSafeZones.Contains(point), Is.EqualTo(offline.Contains(point)));
                Assert.That(offline.Contains(Vector3.zero) && offline.Contains(Vector3.right * 10), Is.True);
                Assert.That(offline.Contains(Vector3.right * 20) || offline.Contains(Vector3.right * 30), Is.False);
                a.gameObject.SetActive(false);
                Assert.That(offline.Contains(Vector3.zero), Is.True, "Foto estática hasta reconstruir la misión.");
                Assert.That(BeamSafeZone.Resolve(scene).Contains(Vector3.zero), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(content); Object.DestroyImmediate(actor);
                if (runnerScene.IsValid()) EditorSceneManager.ClosePreviewScene(runnerScene);
            }
        }
        private static BeamSafeZone CreateSafeZone(Transform parent, Bounds bounds)
        {
            var go = new GameObject("D060 safe zone"); go.transform.SetParent(parent, false);
            var zone = go.AddComponent<BeamSafeZone>(); Field(zone, "_worldBounds", bounds); return zone;
        }
        private static void WithController(Action<SentinelController, Transform> test, float distance = .8f,
            SentinelKind kind = SentinelKind.Guardian, bool beamEnabled = true,
            Action<SentinelController, Transform> beforeSimulation = null, GuardianBeamPhase? expectedPhase = null)
        {
            var root = new GameObject("D060 controller"); root.transform.position = Vector3.one * 10000;
            var data = ScriptableObject.CreateInstance<SentinelData>();
            try
            {
                Field(data, "_kind", kind);
                if (kind == SentinelKind.Guardian) Field(data, "_bodyMassOverride", 50f);
                Field(data, "_occluderMask", (LayerMask)~((1 << 8) | (1 << 10))); Field(data, "_beamEnabled", beamEnabled);
                var player = new GameObject("player"); player.transform.SetParent(root.transform, false);
                player.layer = 8; player.transform.localPosition = Vector3.forward * distance;
                var capsule = player.AddComponent<BoxCollider>(); capsule.center = Vector3.up; capsule.size = new Vector3(.5f, 2, .5f);
                var actor = new GameObject("boss"); actor.transform.SetParent(root.transform, false); actor.SetActive(false);
                actor.layer = 10;
                var agent = actor.AddComponent<NavMeshAgent>(); agent.enabled = false;
                var body = actor.AddComponent<Rigidbody>(); body.isKinematic = true;
                var controller = actor.AddComponent<SentinelController>();
                Field(controller, "_data", data); Field(controller, "_entityId", 10UL);
                Field(controller, "_patrolPoints", new[] { root.transform }); Field(controller, "_targets", new[] { player.transform });
                actor.SetActive(true);
                // EditMode no ejecuta Awake al activar este MonoBehaviour. Usar la inicialización
                // real de Play, que crea tanto SentinelBrain como GuardianBeamRules.
                typeof(SentinelController).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, null);
                Assert.That(controller.enabled && data.IsValid, Is.True);
                Assert.That(data.BeamSettings.Enabled, Is.EqualTo(beamEnabled));
                if (kind == SentinelKind.Guardian) controller.AdvanceGuardianEncounter(true);
                else
                {
                    controller.AdvanceGuardianEncounter(false);
                    Assert.That(controller.EncounterActive, Is.True, "El jefe Centinela no depende del receptor del Guardián.");
                }
                UnityEngine.Physics.SyncTransforms();
                beforeSimulation?.Invoke(controller, player.transform);
                for (ulong tick = 0; tick <= 175; ++tick)
                    controller.Simulate(new SimulationStep(tick, .02f, tick * (double).02f));
                Assert.That(controller.State, Is.EqualTo(SentinelState.Chase));
                Assert.That(controller.TargetIndex, Is.Zero);
                Assert.That(controller.Beam.Phase, Is.EqualTo(expectedPhase ?? (beamEnabled ? GuardianBeamPhase.Warning : GuardianBeamPhase.Idle)));
                test(controller, player.transform);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(data); }
        }
    }
}
