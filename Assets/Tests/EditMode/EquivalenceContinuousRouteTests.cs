using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceContinuousRouteTests
    {
        private static SimulationStep Step(double time) => new SimulationStep((ulong)Math.Round(time * 64), 1f / 64, time);

        [Test]
        public void DepartureWaitsInCoverThenArrivalAndShotWaitHaveIndependentClocks()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            source.ResumeAt(12);
            Assert.That(source.ObserveDeparture(Step(0), false), Is.EqualTo("waiting"));
            Assert.That(source.Sample(Step(2)).Move, Is.EqualTo(Vector2.zero));
            Assert.That(source.Departed, Is.False);
            Assert.That(source.ObserveDeparture(Step(3), true), Is.EqualTo("ready"));
            Assert.That(source.Departed, Is.True);
            Assert.That(source.ObserveArrival(Step(3), false), Is.EqualTo("waiting"));
            Assert.That(source.Sample(Step(4)).Move, Is.EqualTo(Vector2.up));
            source.ObserveArrival(Step(6), true);
            source.ObserveSentinelWindow(Step(6), false);
            Assert.That(source.ObserveDeparture(Step(7), false), Is.Null);
            Assert.That(source.ObserveArrival(Step(7), false), Is.Null);
            source.ObserveSentinelWindow(Step(8), true);
            Assert.That(source.ElapsedTime, Is.EqualTo(20));
            Assert.That(source.Sample(Step(8.3)).AbilityPressed, Is.True);
            Assert.That(source.Sample(Step(8.32)).AbilityPressed, Is.False);
        }

        [Test]
        public void DepartureRequiresS1MovingAwayOnEastSideAndFailsClosedAtDeadline()
        {
            Assert.That(EquivalenceContinuousRoute.DepartureWindow(new Vector3(4, 0, 28.5f), Vector3.forward, SentinelState.Patrol), Is.True);
            Assert.That(EquivalenceContinuousRoute.DepartureWindow(new Vector3(0, 0, 28.5f), Vector3.back, SentinelState.Patrol), Is.False);
            Assert.That(EquivalenceContinuousRoute.DepartureWindow(new Vector3(4, 0, 28.5f), Vector3.forward, SentinelState.Chase), Is.False);
            Assert.That(EquivalenceContinuousRoute.DepartureWindow(new Vector3(4, 0, 28.5f), Vector3.back, SentinelState.Patrol), Is.False);
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(12); source.ObserveDeparture(Step(0), false);
            Assert.That(source.ObserveDeparture(Step(16), true), Is.EqualTo("timeout"));
            Assert.That(source.Failure, Is.EqualTo("timeout_aproximacion:C2_impacto"));
        }

        [Test]
        public void ArrivalKeepsWalkingAndFreezesActionClockThenFiresExactlyOnce()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            Assert.That(source.ObserveArrival(Step(0), false), Is.EqualTo("waiting"));
            var walking = source.Sample(Step(5));
            Assert.That(walking.Move, Is.EqualTo(Vector2.up));
            Assert.That(walking.AbilityPressed || walking.InteractHeld || walking.JumpPressed, Is.False);
            Assert.That(source.Time, Is.Zero);
            Assert.That(source.ElapsedTime, Is.EqualTo(5));
            Assert.That(source.ObserveArrival(Step(6), true), Is.EqualTo("ready"));
            Assert.That(source.ObserveArrival(Step(6.02), false), Is.Null);
            Assert.That(source.Sample(Step(8.19)).AbilityPressed, Is.False);
            var shot = source.Sample(Step(8.2));
            Assert.That(shot.AbilityPressed, Is.True);
            Assert.That(source.Sample(Step(8.2)), Is.EqualTo(shot));
            Assert.That(source.Sample(Step(8.22)).AbilityPressed, Is.False);
        }

        [Test]
        public void ArrivalThenPatrolWaitAccumulateWithoutReopeningArrivalOrLosingShot()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(12); source.ObserveArrival(Step(0), false);
            source.ObserveArrival(Step(2), true);
            Assert.That(source.ObserveSentinelWindow(Step(2), false), Is.EqualTo("waiting"));
            Assert.That(source.ObserveArrival(Step(4), false), Is.Null);
            Assert.That(source.Sample(Step(4)).Move, Is.EqualTo(Vector2.zero));
            Assert.That(source.ObserveSentinelWindow(Step(5), true), Is.EqualTo("ready"));
            Assert.That(source.Time, Is.EqualTo(12));
            Assert.That(source.ElapsedTime, Is.EqualTo(17));
            Assert.That(source.Sample(Step(5.3)).AbilityPressed, Is.True);
            Assert.That(source.Sample(Step(5.32)).AbilityPressed, Is.False);
        }

        [Test]
        public void ArrivalDeadlineAbortsEvenWhenPositionBecomesReadyAndCannotResumeActions()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            source.ObserveArrival(Step(0), false);
            Assert.That(source.ObserveArrival(Step(EquivalenceContinuousRoute.TravelLimit), true), Is.EqualTo("timeout"));
            Assert.That(source.Failure, Is.EqualTo("timeout_recorrido:C1"));
            var frame = source.Sample(Step(EquivalenceContinuousRoute.TravelLimit + 3));
            Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
            Assert.That(frame.AbilityPressed || frame.InteractHeld || frame.RetryHeld || frame.JumpPressed, Is.False);
        }

        [Test]
        public void ArrivalRequiresFeetHeightAndContinuousSettlingAndDoesNotSkipWaypoints()
        {
            var route = new EquivalenceContinuousRoute();
            Assert.That(route.Observe(0, "C1", new Vector3(0, 1, 9), Step(0)), Is.False);
            Assert.That(route.Observe(0, "C1", new Vector3(0, .08f, 9), Step(1)), Is.False);
            Assert.That(route.Observe(0, "C1", new Vector3(0, .08f, 9), Step(1)), Is.False);
            Assert.That(route.Observe(0, "C1", new Vector3(0, .08f, 9), Step(1.25)), Is.True);
            Assert.That(route.Observe(0, "C1", new Vector3(0, .08f, 9.2f), Step(1.26)), Is.False);
            Assert.That(route.Observe(0, "C1", new Vector3(0, .08f, 9), Step(1.27)), Is.False);
            var end = EquivalenceContinuousRoute.Waypoints("CP1").Last();
            Assert.That(route.Observe(1, "CP1", end, Step(2)), Is.False);
            Assert.That(route.Waypoint, Is.Zero, "No aceptar el destino saltándose la ruta intermedia.");
        }

        [Test]
        public void SteeringSlowsNearDestinationAndTeleportCatalogRemainsUnchanged()
        {
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * 3), Is.EqualTo(Vector2.up));
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * .2f).y, Is.InRange(.1f, .4f));
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * .03f), Is.EqualTo(Vector2.zero));
            Assert.That(new EquivalenceInputSequence("T1").Continuous, Is.False);
            Assert.That(new EquivalenceInputSequence("T3", continuous: true).Continuous, Is.False);
            Assert.That(EquivalenceSequence.Duration("T1"), Is.EqualTo(51));
            Assert.That(EquivalenceSequence.Plan("T1").Single(l => l.Name == "C2_impacto").Feet,
                Is.EqualTo(EquivalenceSequence.ImpactFiringFeet));
            Assert.That(EquivalenceSequence.Plan("T1").Single(l => l.Name == "C3").Feet, Is.EqualTo(new Vector3(-8.5f, 1, 40.5f)));
        }

        [Test]
        public void NaturalCrateInterceptAcceptsChaseButRejectsMissWrongDirectionAndInvalidData()
        {
            var box = new Vector3(-.25f, .5f, 24);
            var feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            var sentinel = new Vector3(0, .08f, 27.5f);
            var velocity = new Vector3(-.5f, 0, -3.75f);
            Assert.That(EquivalenceContinuousRoute.Intercepts(sentinel, velocity, SentinelState.Chase,
                box, feet, 8, .9f, .3f), Is.True);
            Assert.That(EquivalenceContinuousRoute.Intercepts(sentinel + Vector3.right * 4, velocity, SentinelState.Chase,
                box, feet, 8, .9f, .3f), Is.False);
            Assert.That(EquivalenceContinuousRoute.Intercepts(sentinel, Vector3.forward * 12, SentinelState.Patrol,
                box, feet, 8, .9f, .3f), Is.False);
            Assert.That(EquivalenceContinuousRoute.Intercepts(sentinel, velocity, SentinelState.Neutralized,
                box, feet, 8, .9f, .3f), Is.False);
            Assert.That(EquivalenceContinuousRoute.Intercepts(sentinel, velocity, SentinelState.Chase,
                box, feet, float.NaN, .9f, .3f), Is.False);
        }

        [Test]
        public void S1RejectsEarlyFix9ShotAndWaitsForShortFlightBeforeCrateLosesMomentum()
        {
            var box = new Vector3(-.25f, .5f, 24);
            var feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            var velocity = new Vector3(-.5f, 0, -3.75f);
            var early = new Vector3(0, .083f, 31.06f);
            Assert.That(EquivalenceContinuousRoute.Intercepts(early, velocity, SentinelState.Chase,
                box, feet, 8, .95f, .3f), Is.True,
                "Sin límite de vuelo aún se aceptaría un tiro demasiado largo.");
            Assert.That(EquivalenceContinuousRoute.Intercepts(early, velocity, SentinelState.Chase,
                box, feet, 8, .95f, .3f, EquivalenceContinuousRoute.ImpactFlightLimit), Is.False);
            Assert.That(EquivalenceContinuousRoute.Intercepts(new Vector3(0, .083f, 26.7f), velocity,
                SentinelState.Chase, box, feet, 8, .95f, .3f, EquivalenceContinuousRoute.ImpactFlightLimit), Is.True);
        }

        [TestCase(.02f, false), TestCase(1f / 64, false)]
        [TestCase(.02f, true), TestCase(1f / 64, true)]
        public void ShortFlightWindowUsesObservedLaneOrChaseTowardOperatorAndFiresBeforeCapture(float dt, bool diagonal)
        {
            Vector3 feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 box = new Vector3(-.25f, .5f, 24);
            Vector3 position = new Vector3(0, 0, 31.01f);
            Vector3 velocity = diagonal ? (feet - position).normalized * 3.8f : Vector3.back * 3.8f;
            double waited = 0;
            while (!EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                box, feet, 8, .95f, .3f, EquivalenceContinuousRoute.ImpactFlightLimit, out _,
                contactMargin: EquivalenceContinuousRoute.ImpactContactMargin))
            {
                position += velocity * dt; waited += dt;
                Assert.That(waited, Is.LessThan(2));
                Assert.That(EquivalenceContinuousRoute.ImpactUnavailable(position, velocity, SentinelState.Chase,
                    feet, 1.2f, .3f, dt), Is.False, "Debe existir ventana antes del aborto preventivo.");
            }
            Assert.That(waited, Is.GreaterThan(1), "Esperar a S1, sin adelantar ni trasladar la caja.");
            Assert.That(EquivalenceContinuousRoute.Horizontal(position + velocity * (.3f + EquivalenceContinuousRoute.ImpactFlightLimit)
                - feet), Is.GreaterThan(1.2f));
            // Reloj real: waiting→ready y luego el flanco único, con cuantización 50/64 Hz.
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(12);
            source.ObserveArrival(new SimulationStep(0, dt, 0), true);
            source.ObserveArrival(new SimulationStep(1, dt, dt), true);
            source.ObserveSentinelWindow(new SimulationStep(1, dt, dt), false);
            source.ObserveSentinelWindow(new SimulationStep(2, dt, 2 * dt), true);
            source.Sample(new SimulationStep(2, dt, 2 * dt));
            int shots = 0;
            for (int tick = 3; tick < 40; ++tick)
            {
                var frame = source.Sample(new SimulationStep((ulong)tick, dt, tick * (double)dt));
                if (!frame.AbilityPressed) continue;
                ++shots;
                float delay = (tick - 2) * dt;
                Assert.That(EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                    box, feet, 8, .95f, delay, EquivalenceContinuousRoute.ImpactFlightLimit, out _,
                    contactMargin: EquivalenceContinuousRoute.ImpactContactMargin), Is.True);
            }
            Assert.That(shots, Is.EqualTo(1));
        }

        [Test]
        public void MovedCrateStraightLaunchOverlapsObservedLaneAndOldSouthwestPoseIsOblique()
        {
            Vector3 box = new Vector3(-.25f, .5f, 24);
            var feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 position = new Vector3(0, .083f, 26.7f), velocity = Vector3.back * 3.8f;
            Vector3 oldDirection = box - new Vector3(-1.7f, 0, 22.7f); oldDirection.y = 0;
            Assert.That(oldDirection.normalized.x, Is.GreaterThan(.7f),
                "La pose de fix9c produce un empuje muy oblicuo; intercepción ideal no prueba momento en PhysX.");
            Assert.That(EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                box, feet, 8, .95f, .3f, .25f, out _, contactMargin: .3f), Is.True);
            Vector3 direction = box - feet; direction.y = 0;
            Assert.That(direction.normalized, Is.EqualTo(Vector3.forward));
            Assert.That(.95f - Mathf.Abs(box.x - position.x), Is.EqualTo(.70f).Within(.001f));
            Assert.That(EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                box, feet, 8, .95f, .3f, EquivalenceContinuousRoute.ImpactFlightLimit, out _,
                Vector3.one * float.NaN), Is.False);
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void ObservedLaneStillHasWindowAcrossExistingArrivalError(float dt)
        {
            Vector3 target = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 box = new Vector3(-.25f, .5f, 24), velocity = Vector3.back * 3.8f;
            foreach (float x in new[] { -.079f, 0, .079f })
            foreach (float z in new[] { -.079f, 0, .079f })
            {
                // El disco de llegada sigue siendo el original de 8 cm.
                if (x * x + z * z > .08f * .08f) continue;
                Vector3 feet = target + new Vector3(x, 0, z);
                int readyTicks = 0;
                for (float time = 0; time < 2; time += dt)
                {
                    var sentinel = new Vector3(0, 0, 31.01f) + velocity * time;
                    if (!EquivalenceContinuousRoute.TryIntercept(sentinel, velocity, SentinelState.Chase,
                        box, feet, 8, .95f, .3f, .25f, out _, contactMargin: .3f)) continue;
                    ++readyTicks;
                    Assert.That(EquivalenceContinuousRoute.ImpactUnavailable(sentinel, velocity, SentinelState.Chase,
                        feet, 1.2f, .3f, dt), Is.False);
                }
                // Nominal: z=27,09..25,890 a 3,8 m/s => 0,316 s (16/20 ticks).
                // Con el disco de llegada original aún deben quedar al menos 0,26 s.
                Assert.That(readyTicks * dt, Is.InRange(.26f, .36f), "Pose alcanzada: " + feet.x + ";" + feet.z);
            }
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void UnavailableShotAbortsBeforeCatchAndSuppressesCachedInput(float dt)
        {
            var feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 velocity = Vector3.back * 3.8f;
            Vector3 position = feet + Vector3.forward * 3;
            while (!EquivalenceContinuousRoute.ImpactUnavailable(position, velocity, SentinelState.Chase,
                feet, 1.2f, .3f, dt)) position += velocity * dt;
            Assert.That(EquivalenceContinuousRoute.Horizontal(position - feet), Is.GreaterThan(1.2f));
            Assert.That(EquivalenceContinuousRoute.ImpactUnavailable(position, -velocity, SentinelState.Chase,
                feet, 1.2f, .3f, dt), Is.False);
            Assert.That(EquivalenceContinuousRoute.ImpactUnavailable(position, velocity, SentinelState.Patrol,
                feet, 1.2f, .3f, dt), Is.False);
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            source.Sample(Step(0));
            source.Fail("impacto_no_disponible:C2_impacto");
            var frame = source.Sample(Step(0));
            Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
            Assert.That(frame.AbilityPressed, Is.False);
            Assert.That(source.Failure, Is.EqualTo("impacto_no_disponible:C2_impacto"));
        }

        [Test]
        public void OutcomeRejectsDowningStoppedShotReboundAndUnconfirmedHitWithoutTravelTimeout()
        {
            Vector3 box = new Vector3(-.25f, .5f, 24), feet = new Vector3(-1, 0, 20);
            var outcome = new EquivalenceContinuousOutcome();
            Assert.That(outcome.Observe(0, true, false, box), Is.EqualTo("derribado_en_ruta"));
            outcome.Begin("C2_impacto", 0, box, feet);
            Assert.That(outcome.Observe(.49, false, false, box), Is.Null);
            Assert.That(outcome.Observe(.5, false, false, box), Is.EqualTo("impacto_fallido:C2_impacto"));
            outcome.Begin("C2_impacto", 0, box, feet);
            outcome.Observe(.2, false, false, box + Vector3.forward);
            Assert.That(outcome.Observe(.22, false, false, box + Vector3.forward * .8f), Is.Null);
            Assert.That(outcome.Observe(.32, false, false, box + Vector3.forward * .7f), Is.EqualTo("impacto_fallido:C2_impacto"));
            outcome.Begin("C3", 0, box, feet);
            Assert.That(outcome.Observe(1.5, false, false, box + Vector3.forward), Is.EqualTo("impacto_fallido:C3"));
        }

        [Test]
        public void OutcomeAcceptsNeutralizationPublishedAfterContactAndSourceSuppressesFailedInputs()
        {
            Vector3 box = Vector3.forward * 24;
            var outcome = new EquivalenceContinuousOutcome();
            outcome.Begin("C2_impacto", 0, box, Vector3.forward * 20);
            outcome.Observe(.1, false, false, box + Vector3.forward);
            outcome.Observe(.2, false, false, box + Vector3.forward * .8f);
            Assert.That(outcome.Observe(.25, false, true, box + Vector3.forward * .7f), Is.Null);
            Assert.That(outcome.Active, Is.False);
            Assert.That(outcome.Observe(20, false, false, box), Is.Null);
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            Assert.That(source.Sample(Step(0)).Move, Is.EqualTo(Vector2.up));
            source.Fail("derribado_en_ruta:C2_impacto"); source.Fail("timeout_recorrido:rodeo_Z2");
            var input = source.Sample(Step(0));
            Assert.That(source.Failure, Is.EqualTo("derribado_en_ruta:C2_impacto"));
            Assert.That(input.Move, Is.EqualTo(Vector2.zero));
            Assert.That(input.AbilityPressed || input.InteractHeld || input.RetryHeld, Is.False);
        }

        [TestCase(true), TestCase(false)]
        public void ClientOutcomeSurvivesFrozen4597AbortButRequiresRelayedImpact(bool relay)
        {
            // fix9g-T1-cont-cli-r2/equiv_n1_Cliente.csv, SHA-256
            // 5CD23910379FA7BE2EDC3F7A77900CD43F90885607346B249B5210084E114538.
            // Poses reales 4587..4596; aceptación/causa en el host: 4588/4593.
            const double dt = 1d / 64;
            var poses = new[] {
                new Vector3(.23825575f, .78731573f, 45.89406967f),
                new Vector3(.25440025f, .79028261f, 45.88280487f),
                new Vector3(.27151209f, .79262733f, 45.86756134f),
                new Vector3(.28980920f, .79473591f, 45.84976196f),
                new Vector3(.30898988f, .79491448f, 45.82906342f),
                new Vector3(.32268620f, .79481387f, 45.81406021f),
                new Vector3(.33870459f, .79406977f, 45.79588318f),
                new Vector3(.33870459f, .79406977f, 45.79588318f),
                new Vector3(.33870459f, .79406977f, 45.79588318f),
                new Vector3(.38641480f, .78900445f, 45.74058151f) };
            var old = new EquivalenceContinuousOutcome();
            var current = new EquivalenceContinuousOutcome();
            var feet = new Vector3(0, .08f, 40.963867f);
            old.Begin("C3", 4587 * dt, poses[0], feet);
            current.Begin("C3", 4587 * dt, poses[0], feet, transportGrace: .25, submittedTick: 4587);
            int oldAbort = -1;
            for (int tick = 4587; tick <= 4600; ++tick)
            {
                // Tras 4596 solo se mantiene la última observación; no inventar física.
                Vector3 box = poses[Math.Min(tick - 4587, poses.Length - 1)];
                if (oldAbort < 0 && old.Observe(tick * dt, false, false, box) != null) oldAbort = tick;
                if (tick == 4595) current.AcceptPush(4588, tick * dt, box); // Transporte observado: 7 ticks.
                if (relay && tick == 4600) current.ConfirmImpact("S2", "Impact", "C3", 4593);
                Assert.That(current.Observe(tick * dt, false, false, box), Is.Null);
            }
            Assert.That(oldAbort, Is.EqualTo(4597));
            Assert.That(current.Active, Is.EqualTo(!relay));
            if (!relay)
                Assert.That(current.Observe(4600 * dt + 1.76, false, true, poses.Last()),
                    Is.EqualTo("impacto_fallido:C3"), "Un snapshot sin causa relayada no acredita el impacto.");
        }

        [Test]
        public void ClientOutcomeIgnoresPreparationAndUnrelatedNeutralizations()
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 46);
            outcome.Begin("C3", 10, box, Vector3.forward * 41, transportGrace: .25, submittedTick: 100);
            outcome.AcceptPush(99, 10.1, box); // Preparación retrasada.
            outcome.ConfirmImpact("S2", "Impact", "C3", 105);
            Assert.That(outcome.Observe(10.2, false, true, box), Is.Null);
            Assert.That(outcome.Active, Is.True);
            outcome.AcceptPush(101, 10.2, box);
            outcome.ConfirmImpact("S1", "Impact", "C3", 105);
            outcome.ConfirmImpact("S2", "Fall", "C3", 105);
            outcome.ConfirmImpact("S2", "Impact", "C2", 105);
            outcome.ConfirmImpact("S2", "Impact", "C3", 100);
            Assert.That(outcome.Observe(10.3, false, true, box), Is.Null);
            Assert.That(outcome.Active, Is.True);
            // La aceptación duplicada tampoco puede extender indefinidamente la espera.
            outcome.AcceptPush(101, 10.7, box);
            Assert.That(outcome.Observe(10.951, false, true, box), Is.EqualTo("impacto_fallido:C3"));
            Assert.That(outcome.Observe(10.4, true, false, box), Is.EqualTo("derribado_en_ruta"));
        }

        [TestCase(0d), TestCase(.25d)]
        public void PreparationObservesOnlyItsAcceptedImpactAndAllowsRollingBeforeFinalPush(double transportGrace)
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 44.5f), feet = Vector3.forward * 41;
            outcome.Begin("C3", 0, box, feet, transportGrace: transportGrace, submittedTick: 100, preparation: true);
            outcome.ConfirmImpact("S2", "Impact", "C3", 101); // Sin aceptación no acredita nada.
            Assert.That(outcome.ImpactConfirmed, Is.False);
            outcome.AcceptPush(100, 0, box);
            outcome.ConfirmImpact("S2", "Fall", "C3", 101);
            outcome.ConfirmImpact("S1", "Impact", "C3", 101);
            outcome.ConfirmImpact("S2", "Impact", "C2", 101);
            outcome.ConfirmImpact("S2", "Impact", "C3", 99);
            Assert.That(outcome.Observe(.2, false, true, box + Vector3.forward), Is.Null);
            Assert.That(outcome.Active, Is.True, "Neutralized sin causa correcta no resuelve la preparación.");
            Assert.That(outcome.ImpactConfirmed, Is.False);
            // El replay rueda/rebota y pierde avance antes de recargar; no es aún el vuelo final.
            Assert.That(outcome.Observe(.6, false, false, box), Is.Null);
            Assert.That(outcome.Observe(.7, false, false, box), Is.Null);
            outcome.Begin("C3", .8, box, feet, transportGrace: transportGrace, submittedTick: 140);
            outcome.ConfirmImpact("S2", "Impact", "C3", 139); // Causa anterior al tiro final.
            Assert.That(outcome.ImpactConfirmed, Is.False);
            outcome.AcceptPush(140, .8, box);
            Assert.That(outcome.Observe(.9, false, true, box), Is.Null);
            Assert.That(outcome.Active, Is.True, "También el tiro final de C3 exige causa Impact, en Offline y cliente.");
            Assert.That(outcome.Observe(1.31 + transportGrace, false, false, box), Is.EqualTo("impacto_fallido:C3"),
                "El tiro final conserva los guards de parada, rebote y plazo originales.");
            Assert.That(outcome.Observe(1.32 + transportGrace, true, false, box), Is.EqualTo("derribado_en_ruta"));
        }

        [Test]
        public void SweepIncludesCrateVolumeAndRejectsStepAheadWhileAllowingQuantizedFloorSupport()
        {
            var box = new Bounds(new Vector3(0, .5f, 0), new Vector3(1.01f, 1.01f, 1.01f));
            var floor = new Bounds(new Vector3(0, -.5f, 2), new Vector3(10, 1, 10));
            var thinWallAtSide = new Bounds(new Vector3(.6f, 1, 1), new Vector3(.3f, 2, .2f));
            var stepAhead = new Bounds(new Vector3(0, .1f, 1), new Vector3(2, .2f, .2f));
            Vector3 end = box.center + Vector3.forward * 2;
            Assert.That(EquivalenceShotGeometry.ClearSweep(box, end, new[] { floor }), Is.True);
            Assert.That(EquivalenceShotGeometry.ClearSweep(box, end, new[] { floor, thinWallAtSide }), Is.False);
            Assert.That(EquivalenceShotGeometry.ClearSweep(box, end, new[] { floor, stepAhead }), Is.False);
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void NaturalLureWindowAllowsCrateToHitBeforeSentinelCanCatchOperator(float dt)
        {
            Vector3 feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 box = new Vector3(-.25f, .5f, 24);
            Vector3 sentinel = new Vector3(0, 0, 31.5f);
            Vector3 velocity = (feet - sentinel).normalized * 3.8f;
            double waited = 0;
            while (!EquivalenceContinuousRoute.Intercepts(sentinel, velocity, SentinelState.Chase, box, feet, 8, .9f, .3f))
            {
                sentinel += velocity * dt; waited += dt;
                Assert.That(waited, Is.LessThan(EquivalenceSequence.SentinelWaitLimit));
                Assert.That(EquivalenceContinuousRoute.Horizontal(sentinel - feet), Is.GreaterThan(1.2f));
            }
            sentinel += velocity * .3f;
            Vector3 ray = box - feet; ray.y = 0; ray.Normalize();
            foreach (float speed in new[] { 4f, 6f, 8f })
            {
                bool hit = false;
                for (float time = 0; time <= 1.25f; time += dt)
                {
                    Vector3 crate = box + ray * (speed * time);
                    Vector3 target = sentinel + velocity * time;
                    float dx = Math.Max(0, Math.Abs(crate.x - target.x) - .5f);
                    float dz = Math.Max(0, Math.Abs(crate.z - target.z) - .5f);
                    if (dx * dx + dz * dz <= .4f * .4f)
                    {
                        Assert.That(EquivalenceContinuousRoute.Horizontal(target - feet), Is.GreaterThan(1.2f));
                        hit = true; break;
                    }
                }
                Assert.That(hit, Is.True, "Barrido natural: " + speed + " m/s, paso " + dt);
            }
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void EveryWaypointCanBeReachedWithNormalInputInsideItsTravelBudget(float dt)
        {
            var route = new EquivalenceContinuousRoute();
            Vector3 feet = new Vector3(-2, .08f, 3);
            double time = 0;
            var plan = EquivalenceSequence.Plan("T1");
            for (int stage = 0; stage < plan.Length; ++stage)
            {
                double start = time;
                while (!route.Observe(stage, plan[stage].Name, feet, new SimulationStep((ulong)Math.Round(time / dt), dt, time)))
                {
                    Vector3 delta = route.Destination - feet; delta.y = 0;
                    feet += delta.normalized * (4.5f * EquivalenceContinuousRoute.Steering(feet, route.Destination).y * dt);
                    time += dt;
                    Assert.That(time - start, Is.LessThan(EquivalenceContinuousRoute.TravelLimit), plan[stage].Name);
                }
            }
            // Prueba de intención y límites temporales; no simula colisiones ni certifica la build.
        }
    }
}
