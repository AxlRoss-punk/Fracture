using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceContinuousRouteTests
    {
        private static SimulationStep Step(double time) => new SimulationStep((ulong)Math.Round(time * 64), 1f / 64, time);

        [Test]
        public void C1DepartureMatchesC9AfterTheDeviceAndRejectsC10BeforeAndAfterTheBypass()
        {
            Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(new Vector3(5, .083334f, 14.680402f),
                Vector3.forward, Vector3.forward * 1.48f, SentinelState.Patrol), Is.True);
            foreach (float x in new[] { 4.862859f, 4.536106f })
                Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(new Vector3(x, .083334f, 15),
                    Vector3.left, Vector3.left * 2.5f, SentinelState.Patrol), Is.False);
        }

        [TestCase(SentinelState.Chase), TestCase(SentinelState.Search)]
        [TestCase(SentinelState.Manipulated), TestCase(SentinelState.Neutralized)]
        public void C1DepartureCannotCreditAnotherSentinelState(SentinelState state)
            => Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(new Vector3(5, .083334f, 14.68f),
                Vector3.forward, Vector3.forward, state), Is.False);

        [Test]
        public void C1DepartureRejectsTheOppositeDirectionStoppedCornersHeightAndNonFiniteObservations()
        {
            var position = new Vector3(5, .083334f, 14.68f);
            Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(position, Vector3.back,
                Vector3.back, SentinelState.Patrol), Is.False);
            Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(position, Vector3.forward,
                Vector3.zero, SentinelState.Patrol), Is.False);
            Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(position, Vector3.left,
                Vector3.forward, SentinelState.Patrol), Is.False);
            foreach (var invalid in new[] { new Vector3(4.8f, .08f, 14.68f), new Vector3(5, 1, 14.68f),
                new Vector3(5, .08f, 14.54f), new Vector3(5, .08f, 14.76f), new Vector3(5, .08f, 15),
                new Vector3(float.NaN, .08f, 14.68f), new Vector3(5, float.PositiveInfinity, 14.68f) })
                Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(invalid, Vector3.forward,
                    Vector3.forward, SentinelState.Patrol), Is.False);
            foreach (var invalid in new[] { new Vector3(0, float.NaN, 1), new Vector3(float.PositiveInfinity, 0, 1),
                new Vector3(0, 0, float.NegativeInfinity) })
            {
                Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(position, invalid,
                    Vector3.forward, SentinelState.Patrol), Is.False);
                Assert.That(EquivalenceContinuousRoute.C1DepartureWindow(position, Vector3.forward,
                    invalid, SentinelState.Patrol), Is.False);
            }
        }

        [Test]
        public void C1DepartureFreezesTheScriptThenPreservesArrivalAndTheSingleOriginalPush()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            Assert.That(source.ObserveDeparture(Step(0), false, EquivalenceContinuousRoute.C1DepartureLimit), Is.EqualTo("waiting"));
            var waiting = source.Sample(Step(10));
            Assert.That(source.Time, Is.Zero);
            Assert.That(waiting.Move, Is.EqualTo(Vector2.zero));
            Assert.That(waiting.AbilityPressed || waiting.InteractHeld || waiting.JumpPressed, Is.False);
            Assert.That(source.ObserveDeparture(Step(11), true, EquivalenceContinuousRoute.C1DepartureLimit), Is.EqualTo("ready"));
            Assert.That(source.ObserveDeparture(Step(11), false), Is.Null, "No reabrir la fase al alejarse S3.");
            source.Move = Vector2.up;
            Assert.That(source.ObserveArrival(Step(11), false), Is.EqualTo("waiting"));
            Assert.That(source.Sample(Step(12)).Move, Is.EqualTo(Vector2.up));
            Assert.That(source.ObserveArrival(Step(14), true), Is.EqualTo("ready"));
            Assert.That(source.Sample(Step(16.19)).AbilityPressed, Is.False);
            var shot = source.Sample(Step(16.2));
            Assert.That(shot.AbilityPressed, Is.True);
            Assert.That(source.Sample(Step(16.2)), Is.EqualTo(shot));
            Assert.That(source.Sample(Step(16.22)).AbilityPressed, Is.False);
            Assert.That(source.Failure, Is.Null);
        }

        [Test]
        public void C1DepartureDeadlineFailsEvenIfS3ArrivesOnTheDeadline()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ObserveDeparture(Step(0), false, EquivalenceContinuousRoute.C1DepartureLimit);
            Assert.That(source.ObserveDeparture(Step(EquivalenceContinuousRoute.C1DepartureLimit), true,
                EquivalenceContinuousRoute.C1DepartureLimit), Is.EqualTo("timeout"));
            Assert.That(source.Failure, Is.EqualTo("timeout_aproximacion:C1"));
            var frame = source.Sample(Step(EquivalenceContinuousRoute.C1DepartureLimit + 3));
            Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
            Assert.That(frame.AbilityPressed || frame.JumpPressed || frame.InteractHeld, Is.False);
        }

        [TestCase(1f / 64), TestCase(.02f)]
        public void EveryNominalS3PatrolPhaseFindsTheSameC1DepartureBeforeTheDeadline(float dt)
        {
            var points = new[] { new Vector3(-5, .083334f, 13.6f), new Vector3(5, .083334f, 13.6f),
                new Vector3(5, .083334f, 15), new Vector3(-5, .083334f, 15) };
            const float speed = 2.5f, wait = 1;
            double cycle = 4 * wait;
            for (int edge = 0; edge < points.Length; ++edge)
                cycle += Vector3.Distance(points[edge], points[(edge + 1) % points.Length]) / speed;
            // Barrido del desfase de arranque, independiente del reloj lógico de T1.
            for (double initialPhase = 0; initialPhase < cycle; initialPhase += .1)
            {
                var source = new EquivalenceInputSequence("T1", continuous: true);
                for (int tick = 0; tick * dt <= EquivalenceContinuousRoute.C1DepartureLimit; ++tick)
                {
                    double phase = (initialPhase + tick * (double)dt) % cycle;
                    bool ready = false;
                    for (int edge = 0; edge < points.Length; ++edge)
                    {
                        Vector3 delta = points[(edge + 1) % points.Length] - points[edge];
                        double travel = delta.magnitude / speed;
                        if (phase < travel + wait)
                        {
                            Vector3 velocity = phase < travel ? delta.normalized * speed : Vector3.zero;
                            Vector3 position = points[edge] + delta.normalized * (float)(Math.Min(phase, travel) * speed);
                            ready = EquivalenceContinuousRoute.C1DepartureWindow(position, delta.normalized, velocity, SentinelState.Patrol);
                            break;
                        }
                        phase -= travel + wait;
                    }
                    source.ObserveDeparture(new SimulationStep((ulong)tick, dt, tick * (double)dt), ready,
                        EquivalenceContinuousRoute.C1DepartureLimit);
                    if (source.Departed || source.Failure != null) break;
                }
                Assert.That(source.Departed, Is.True, "Fase inicial=" + initialPhase);
                Assert.That(source.Time, Is.EqualTo(0).Within(1e-6));
                Assert.That(source.Failure, Is.Null);
                source.ResumeAt(0);
                source.ObserveDeparture(Step(50), false, EquivalenceContinuousRoute.C1DepartureLimit);
                Assert.That(source.Departed, Is.False, "La sincronización no sobrevive a una restauración del plan.");
            }
        }

        [TestCase(6f, 50.450466f, true)] // t1fix_h1: despeje observado.
        [TestCase(-1.222063f, 47f, false)] // t1fix_h2: colisión de C3 con S2.
        [TestCase(-1.338530f, 47f, false)] // t1fix_h3.
        [TestCase(0f, 47f, false)]
        [TestCase(2f, 47f, false), TestCase(-2f, 47f, false)]
        [TestCase(2.001f, 47f, true), TestCase(-2.001f, 47f, true)]
        [TestCase(0f, 44f, false), TestCase(0f, 49f, false)]
        [TestCase(0f, 43.999f, true), TestCase(0f, 49.001f, true)]
        [TestCase(float.NaN, 47f, false), TestCase(6f, float.NaN, false)]
        [TestCase(float.PositiveInfinity, 47f, false), TestCase(6f, float.NegativeInfinity, false)]
        public void C3WaitsForS2OutsideObservedCorridorIncludingItsBoundaries(float x, float z, bool ready)
            => Assert.That(EquivalenceContinuousRoute.S2OutsideC3Corridor(new Vector3(x, .083334f, z)), Is.EqualTo(ready));

        [Test]
        public void C3RejectsInvalidObservedHeightEvenOutsideCorridor()
            => Assert.That(EquivalenceContinuousRoute.S2OutsideC3Corridor(new Vector3(6, float.NaN, 51)), Is.False);

        [TestCase(.02f), TestCase(1f / 64)]
        public void C3OccupiedCorridorHoldsOnlyScriptClockThenSubmitsOnePushWhenS2Leaves(float dt)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(source.Legs.TakeWhile(l => l.Name != "C3").Sum(l => l.Seconds));
            double logicalStart = source.Clock(Step(0));
            source.ObserveArrival(Step(0), true); source.ObserveArrival(Step(.02), true);
            source.ObserveC3Aim(Step(.02), false);
            int shots = 0;
            for (int tick = 2; tick * dt < 4; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                Vector3 s2 = step.Time < 2 ? new Vector3(-1.222063f, .083334f, 47) : new Vector3(6, .083334f, 50.45f);
                source.ObserveC3Aim(step, EquivalenceContinuousRoute.S2OutsideC3Corridor(s2));
                var input = source.Sample(step);
                if (step.Time < 2)
                {
                    Assert.That(source.Time, Is.EqualTo(logicalStart).Within(1e-6));
                    Assert.That(input.AbilityPressed, Is.False);
                    Assert.That(input.Move, Is.EqualTo(Vector2.zero));
                }
                if (input.AbilityPressed) ++shots;
            }
            Assert.That(shots, Is.EqualTo(1));
            Assert.That(source.Failure, Is.Null);
        }

        [TestCase(1ul, 1ul, true, true, true)]
        [TestCase(1ul, 3ul, true, true, false)]
        [TestCase(1ul, 0ul, true, true, false)]
        [TestCase(0ul, 0ul, true, true, false)]
        [TestCase(1ul, 1ul, false, true, false)]
        [TestCase(1ul, 1ul, true, false, false)]
        public void C3RequiresActualSessionIdentityVisibilityAndRest(ulong expected, ulong hit,
            bool visible, bool settled, bool ready)
            => Assert.That(EquivalenceContinuousRoute.C3AimReady(new EntityId(expected), new EntityId(hit), visible, settled),
                Is.EqualTo(ready), "C1 del catálogo puede ser C3 lógica; comparar identidades, no sus etiquetas.");

        [TestCase(1ul, 1ul, true, false)]
        [TestCase(1ul, 3ul, true, true)]
        [TestCase(1ul, 0ul, false, true)]
        [TestCase(1ul, 1ul, false, true)]
        [TestCase(0ul, 0ul, false, false)]
        public void C3OnlyRepositionsForBlockedRayNotForRestOrMissingConfiguration(ulong expected,
            ulong hit, bool visible, bool approach)
            => Assert.That(EquivalenceContinuousRoute.C3NeedsApproach(new EntityId(expected), new EntityId(hit), visible),
                Is.EqualTo(approach));

        [TestCase(0ul, 0ul, true, true)] // Reproduce ClientExit con identidad proxy inválida y visible=1/settled=1.
        [TestCase(1ul, 5ul, true, true)] // Una etiqueta proxy distinta tampoco decide la identidad autoritativa.
        [TestCase(1ul, 0ul, false, false)]
        public void C3ClientProxyCannotBlockOrStartApproachByIdentityVisibilityOrRest(ulong expected, ulong hit,
            bool visible, bool settled)
        {
            Assert.That(EquivalenceContinuousRoute.C3AimReady(new EntityId(expected), new EntityId(hit),
                visible, settled, authority: false), Is.True);
            Assert.That(EquivalenceContinuousRoute.C3NeedsApproach(new EntityId(expected), new EntityId(hit),
                visible, authority: false), Is.False);
            Assert.That(EquivalenceContinuousRoute.C3AimReady(new EntityId(expected), new EntityId(hit),
                visible, settled, authority: true), Is.False, "Host/Offline conservan la revalidación.");
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void C3ClientWithInvalidProxyIdentityWaitsForS2ThenSubmitsOnePush(float dt)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(source.Legs.TakeWhile(l => l.Name != "C3").Sum(l => l.Seconds));
            double logicalStart = source.Clock(Step(0));
            source.ObserveArrival(Step(0), true); source.ObserveArrival(Step(.02), true);
            // El CSV tiene visible=1/settled=1 y el mismo ojo/rayo que el host. El cliente
            // asignaba hit=expected; reproducir un expected inválido que cerraba la ventana 21 s.
            bool aimReady = EquivalenceContinuousRoute.C3AimReady(default, default, true, true, authority: false);
            source.ObserveC3Aim(Step(.02), false);
            int shots = 0;
            for (int tick = 2; tick * dt < 4; ++tick)
            {
                var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                // Pose ocupada de h2; después la pose libre inicial de ClientExit.
                Vector3 s2 = step.Time < 2 ? new Vector3(-1.222063f, .083334f, 47)
                    : new Vector3(-2.0783653f, .083334f, 47);
                source.ObserveC3Aim(step, aimReady && EquivalenceContinuousRoute.S2OutsideC3Corridor(s2));
                var input = source.Sample(step);
                if (step.Time < 2)
                {
                    Assert.That(source.Time, Is.EqualTo(logicalStart).Within(1e-6));
                    Assert.That(input.AbilityPressed, Is.False);
                }
                Assert.That(input.Move, Is.EqualTo(Vector2.zero), "El proxy no activa aproximación.");
                if (input.AbilityPressed) ++shots;
            }
            Assert.That(shots, Is.EqualTo(1));
            Assert.That(source.Failure, Is.Null);
        }

        [Test]
        public void C3ClientStillTimesOutAfter21SecondsIfS2NeverLeavesCorridor()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(source.Legs.TakeWhile(l => l.Name != "C3").Sum(l => l.Seconds));
            source.ObserveArrival(Step(0), true); source.ObserveArrival(Step(.02), true);
            bool ready = EquivalenceContinuousRoute.C3AimReady(default, default, true, true, authority: false)
                && EquivalenceContinuousRoute.S2OutsideC3Corridor(new Vector3(0, .083334f, 47));
            Assert.That(source.ObserveC3Aim(Step(.02), ready), Is.EqualTo("waiting"));
            Assert.That(source.ObserveC3Aim(Step(21.02), ready), Is.EqualTo("timeout"));
            Assert.That(source.Failure, Is.EqualTo("timeout_tiro_continuo:C3"));
            Assert.That(source.Sample(Step(21.02)).AbilityPressed, Is.False);
        }

        private static EquivalenceInputSequence C3AtOpenWindow()
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(source.Legs.TakeWhile(l => l.Name != "C3").Sum(l => l.Seconds));
            source.ObserveArrival(Step(0), true);
            source.ObserveArrival(Step(.02), true);
            source.ObserveC3Aim(Step(.02), true);
            source.ObserveC3Aim(Step(.04), true);
            source.Sample(Step(.04));
            return source;
        }

        [Test]
        public void C3NewBlockerAtShotThresholdClosesWindowWithoutLosingSinglePendingFlank()
        {
            var source = C3AtOpenWindow();
            Assert.That(source.Sample(Step(.33)).AbilityPressed, Is.False);
            Assert.That(source.ObserveC3Aim(Step(.35), false), Is.EqualTo("waiting"));
            Assert.That(source.Sample(Step(.35)).AbilityPressed, Is.False);
            Assert.That(source.Sample(Step(.7)).AbilityPressed, Is.False);
            Assert.That(source.ObserveC3Aim(Step(1), true), Is.EqualTo("ready"));
            Assert.That(source.Sample(Step(1)).AbilityPressed, Is.True);
            Assert.That(source.Sample(Step(1.02)).AbilityPressed, Is.False);
        }

        [Test]
        public void C3ApproachUsesMovementWhileBlockedAndNeverGrantsPermissionToShoot()
        {
            var source = C3AtOpenWindow();
            source.ObserveC3Aim(Step(.35), false);
            source.AllowC3Approach(true); source.Move = Vector2.up;
            var input = source.Sample(Step(.4));
            Assert.That(input.Move, Is.EqualTo(Vector2.up));
            Assert.That(input.AbilityPressed || input.InteractHeld || input.JumpPressed, Is.False);
            Assert.That(EquivalenceContinuousRoute.C3Approach.z, Is.LessThan(44 - .5f));
        }

        [Test]
        public void C3ReopenedWindowKeepsOriginalDeadlineAndAbortsMovementAndCachedInput()
        {
            var source = C3AtOpenWindow();
            source.ObserveC3Aim(Step(.1), false);
            source.ObserveC3Aim(Step(20), true);
            source.ObserveC3Aim(Step(20.01), false);
            source.AllowC3Approach(true); source.Move = Vector2.up;
            source.Sample(Step(21.02));
            Assert.That(source.ObserveC3Aim(Step(21.02), true), Is.EqualTo("timeout"));
            Assert.That(source.Failure, Is.EqualTo("timeout_tiro_continuo:C3"));
            var input = source.Sample(Step(21.02));
            Assert.That(input.Move, Is.EqualTo(Vector2.zero));
            Assert.That(input.AbilityPressed, Is.False);
        }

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
            var points = EquivalenceContinuousRoute.Waypoints("C1");
            Assert.That(route.Observe(0, "C1", points.Last(), Step(0)), Is.False, "No saltar la pantalla en diagonal.");
            route.Observe(0, "C1", points.First(), Step(.5));
            route.Observe(0, "C1", points[1], Step(.6));
            var arrival = points.Last() + Vector3.up * .08f;
            Assert.That(route.Observe(0, "C1", arrival + Vector3.up, Step(.75)), Is.False);
            Assert.That(route.Observe(0, "C1", arrival, Step(1)), Is.False);
            Assert.That(route.Observe(0, "C1", arrival, Step(1)), Is.False);
            Assert.That(route.Observe(0, "C1", arrival, Step(1.25)), Is.True);
            Assert.That(route.Observe(0, "C1", arrival + Vector3.forward * .2f, Step(1.26)), Is.False);
            Assert.That(route.Observe(0, "C1", arrival, Step(1.27)), Is.False);
            var end = EquivalenceContinuousRoute.Waypoints("CP1").Last();
            Assert.That(route.Observe(1, "CP1", end, Step(2)), Is.False);
            Assert.That(route.Waypoint, Is.Zero, "No aceptar el destino saltándose la ruta intermedia.");
        }

        [Test]
        public void ThresholdJumpUsesOneNormalInputEdgeAndCannotFireDuringTravel()
        {
            var route = new EquivalenceContinuousRoute();
            var points = EquivalenceContinuousRoute.Waypoints("rodeo_Z1");
            route.Observe(1, "rodeo_Z1", points[0], Step(0));
            Assert.That(route.Jump, Is.True);
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(3); source.ObserveArrival(Step(0), false);
            source.RouteJump = route.Jump;
            var first = source.Sample(Step(0));
            Assert.That(first.JumpPressed, Is.True);
            Assert.That(first.JumpSequence, Is.EqualTo(1));
            Assert.That(source.Sample(Step(0)), Is.EqualTo(first), "Mismo tick, mismo flanco.");
            var held = source.Sample(Step(.02));
            Assert.That(held.JumpPressed || held.AbilityPressed || held.InteractHeld, Is.False);
            Assert.That(held.JumpSequence, Is.EqualTo(1));
            route.Observe(1, "rodeo_Z1", points[0] + Vector3.up * .5f, Step(.04));
            Assert.That(route.Jump, Is.False);
            route.Observe(1, "rodeo_Z1", points[1], Step(.5));
            Assert.That(route.Waypoint, Is.EqualTo(2), "El apoyo elevado se alcanza antes de bajar.");
            Assert.That(route.Jump, Is.False);
            source.Fail("prueba"); source.RouteJump = true;
            Assert.That(source.Sample(Step(.52)).JumpPressed, Is.False);
        }

        [TestCase(.87f), TestCase(1f), TestCase(1.4f), TestCase(1.75f), TestCase(1.8f)]
        public void Z1LeavesThePushedCrateWestWithoutWaitingForGroundAtTransitPoint(float height)
        {
            var route = new EquivalenceContinuousRoute();
            var points = EquivalenceContinuousRoute.Waypoints("rodeo_Z1");
            route.Observe(1, "rodeo_Z1", points[0], Step(0));
            route.Observe(1, "rodeo_Z1", points[1], Step(.5));
            // Q456 c9: pies (0;0,87;13,36), sobre Caja_02 después de C1.
            var feet = new Vector3(0, height, 13.36f);
            Assert.That(route.Observe(1, "rodeo_Z1", feet, Step(1)), Is.False);
            Assert.That(route.Waypoint, Is.EqualTo(3));
            Assert.That(route.Destination.x, Is.LessThan(feet.x));
            Assert.That(route.Jump, Is.False);
            Assert.That(EquivalenceContinuousRoute.Steering(feet, route.Destination).y, Is.GreaterThan(0));
            route.Observe(1, "rodeo_Z1", points[3], Step(4));
            Assert.That(route.Observe(1, "rodeo_Z1", points[4] + Vector3.up * height, Step(5)), Is.False,
                "El tránsito elevado no confirma la llegada final sobre una caja.");
            Assert.That(route.Observe(1, "rodeo_Z1", points[4], Step(6)), Is.False);
            Assert.That(route.Observe(1, "rodeo_Z1", points[4], Step(6.25)), Is.True);
        }

        [TestCase(1.81f, 13.36f), TestCase(-.19f, 13.36f), TestCase(.87f, 13.27f)]
        public void Z1TransitStillRequiresItsHorizontalPositionAndBoundedHeight(float height, float z)
        {
            var route = new EquivalenceContinuousRoute();
            var points = EquivalenceContinuousRoute.Waypoints("rodeo_Z1");
            route.Observe(1, "rodeo_Z1", points[0], Step(0));
            route.Observe(1, "rodeo_Z1", points[1], Step(.5));
            Assert.That(route.Observe(1, "rodeo_Z1", new Vector3(0, height, z), Step(1)), Is.False);
            Assert.That(route.Waypoint, Is.EqualTo(2));
        }

        [Test]
        public void Z1StillRequiresThresholdSupportAndDescentAtTheWestPortal()
        {
            var route = new EquivalenceContinuousRoute();
            var points = EquivalenceContinuousRoute.Waypoints("rodeo_Z1");
            route.Observe(1, "rodeo_Z1", points[0], Step(0));
            route.Observe(1, "rodeo_Z1", new Vector3(0, 0, points[1].z), Step(.5));
            Assert.That(route.Waypoint, Is.EqualTo(1), "El umbral conserva el apoyo elevado.");
            route.Observe(1, "rodeo_Z1", points[1], Step(1));
            route.Observe(1, "rodeo_Z1", points[2] + Vector3.up * .87f, Step(2));
            route.Observe(1, "rodeo_Z1", points[3] + Vector3.up * .87f, Step(4));
            Assert.That(route.Waypoint, Is.EqualTo(3), "Antes del portal oeste hay que bajar al suelo.");
            route.Observe(1, "rodeo_Z1", points[3], Step(5));
            Assert.That(route.Waypoint, Is.EqualTo(4));
        }

        [Test]
        public void SteeringSlowsNearDestinationAndKeepsOtherPreparedShotFixtures()
        {
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * 3), Is.EqualTo(Vector2.up));
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * .2f).y, Is.InRange(.1f, .4f));
            Assert.That(EquivalenceContinuousRoute.Steering(Vector3.zero, Vector3.forward * .03f), Is.EqualTo(Vector2.zero));
            Assert.That(new EquivalenceInputSequence("T1").Continuous, Is.False);
            Assert.That(new EquivalenceInputSequence("T3", continuous: true).Continuous, Is.False);
            Assert.That(EquivalenceSequence.Duration("T1"), Is.EqualTo(51));
            Assert.That(EquivalenceSequence.Plan("T1").Single(l => l.Name == "C1").Feet,
                Is.EqualTo(EquivalenceContinuousRoute.Waypoints("C1").Last()));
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
            outcome.Begin("C2_impacto", 0, box, feet);
            Assert.That(outcome.Observe(1.5, false, false, box + Vector3.forward), Is.EqualTo("impacto_fallido:C2_impacto"));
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
        public void ClientImpactMonitorRetainsFix9iGraceForS1UsingFrozenRebound(bool relay)
        {
            // fix9g-T1-cont-cli-r2/equiv_n1_Cliente.csv, SHA-256
            // 5CD23910379FA7BE2EDC3F7A77900CD43F90885607346B249B5210084E114538.
            // Poses reales 4587..4596 de C3; reutilizadas SOLO como estímulo de rebote
            // del monitor genérico de Impact, ahora aplicado a C2/S1. No es un replay de S1.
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
            old.Begin("C2_impacto", 4587 * dt, poses[0], feet);
            current.Begin("C2_impacto", 4587 * dt, poses[0], feet, transportGrace: .25, submittedTick: 4587);
            int oldAbort = -1;
            for (int tick = 4587; tick <= 4600; ++tick)
            {
                // Tras 4596 solo se mantiene la última observación; no inventar física.
                Vector3 box = poses[Math.Min(tick - 4587, poses.Length - 1)];
                if (oldAbort < 0 && old.Observe(tick * dt, false, false, box) != null) oldAbort = tick;
                if (tick == 4595) current.AcceptPush(4588, tick * dt, box); // Transporte observado: 7 ticks.
                if (relay && tick == 4600) current.ConfirmImpact("S1", "Impact", "C2", 4593);
                Assert.That(current.Observe(tick * dt, false, false, box), Is.Null);
            }
            Assert.That(oldAbort, Is.EqualTo(4597));
            Assert.That(current.Active, Is.EqualTo(!relay));
            if (!relay)
                Assert.That(current.Observe(4600 * dt + 1.76, false, true, poses.Last()),
                    Is.EqualTo("impacto_fallido:C2_impacto"), "Un snapshot sin causa relayada no acredita el impacto.");
        }

        [Test]
        public void ClientOutcomeIgnoresOldAcceptanceAndUnrelatedNeutralizations()
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 46);
            outcome.Begin("C2_impacto", 10, box, Vector3.forward * 41, transportGrace: .25, submittedTick: 100);
            outcome.AcceptPush(99, 10.1, box); // Resultado anterior al tiro actual.
            outcome.ConfirmImpact("S1", "Impact", "C2", 105);
            Assert.That(outcome.Observe(10.2, false, true, box), Is.Null);
            Assert.That(outcome.Active, Is.True);
            outcome.AcceptPush(101, 10.2, box);
            outcome.ConfirmImpact("S2", "Impact", "C2", 105);
            outcome.ConfirmImpact("S1", "Fall", "C2", 105);
            outcome.ConfirmImpact("S1", "Impact", "C3", 105);
            outcome.ConfirmImpact("S1", "Impact", "C2", 100);
            Assert.That(outcome.Observe(10.3, false, true, box), Is.Null);
            Assert.That(outcome.Active, Is.True);
            // La aceptación duplicada tampoco puede extender indefinidamente la espera.
            outcome.AcceptPush(101, 10.7, box);
            Assert.That(outcome.Observe(10.951, false, true, box), Is.EqualTo("impacto_fallido:C2_impacto"));
            Assert.That(outcome.Observe(10.4, true, false, box), Is.EqualTo("derribado_en_ruta"));
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void C3SubmitsOnePushAndBHasTimeToHoldEWithoutWaitingTwentyOneSeconds(float dt)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true);
            source.ResumeAt(22);
            int shots = 0;
            for (int tick = 0; tick * dt < 2; ++tick)
                if (source.Sample(new SimulationStep((ulong)tick, dt, tick * (double)dt)).AbilityPressed) ++shots;
            Assert.That(shots, Is.EqualTo(1));
            Assert.That(source.Failure, Is.Null);
            Assert.That(source.Legs.Single(l => l.Name == "C3").Pulses, Is.EqualTo(1));
            Assert.That(source.Legs.Single(l => l.Name == "B").Seconds, Is.EqualTo(2));
            Assert.That(EquivalenceSequence.Plan("T1").Single(l => l.Name == "B").Seconds, Is.EqualTo(21));
            source.ResumeAt(25);
            for (int tick = 0; tick * dt < 1.5; ++tick)
                Assert.That(source.Sample(new SimulationStep((ulong)tick, dt, tick * (double)dt)).InteractHeld, Is.True);
            Assert.That(source.Legs.All(l => l.Ability == AbilityKind.Push), Is.True);
        }

        [TestCase(0d), TestCase(.25d)]
        public void C3RequiresAcceptedPushAndObservedClearanceButNeverS2Impact(double grace)
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 44.5f);
            outcome.Begin("C3", 0, box, Vector3.forward * 41, transportGrace: grace, submittedTick: 100);
            outcome.ConfirmImpact("S2", "Impact", "C3", 101);
            outcome.Observe(.2, false, true, box, cleared: true);
            Assert.That(outcome.Active, Is.True, "Ni Impact ni despeje sin aceptación acreditan el empuje.");
            outcome.AcceptPush(99, .2, box);
            outcome.Observe(.3, false, false, box, cleared: true);
            Assert.That(outcome.Active, Is.True);
            outcome.AcceptPush(101, .4, box);
            outcome.Observe(.5, false, false, box + Vector3.forward, cleared: true, settled: true);
            Assert.That(outcome.ClearanceConfirmed, Is.False, "Exigir 250 ms despejada y asentada.");
            outcome.Observe(.75, false, false, box + Vector3.forward, cleared: true, settled: true);
            Assert.That(outcome.Active, Is.False);
            Assert.That(outcome.ClearanceConfirmed, Is.True);
            Assert.That(outcome.ImpactConfirmed, Is.False);
            Assert.That(outcome.Observe(1, true, false, box), Is.EqualTo("derribado_en_ruta"));
            outcome.Begin("C3", 2, box, Vector3.forward * 41, transportGrace: grace, submittedTick: 200);
            outcome.AcceptPush(201, 2.2, box);
            outcome.AcceptPush(201, 3, box); // Duplicado no extiende el plazo.
            Assert.That(outcome.Observe(5.19 + grace, false, true, box), Is.Null);
            Assert.That(outcome.Observe(5.21 + grace, false, true, box), Is.EqualTo("despeje_fallido:C3"));
        }

        [Test]
        public void C3TransientClearanceCannotAuthorizeRodeoAfterRotatedBoxReturnsToDoorway()
        {
            var outcome = new EquivalenceContinuousOutcome();
            outcome.Begin("C3", 0, new Vector3(0, .5f, 44.5f), Vector3.forward * 41);
            outcome.AcceptPush(1, 0, new Vector3(0, .5f, 44.5f));
            // fix9l-T1-cont-r1: despeje transitorio en 4544; pose asentada en 4650.
            outcome.Observe(.140625, false, false, new Vector3(-.00703639f, .5388785f, 45.349655f), cleared: true);
            Assert.That(outcome.ClearanceConfirmed, Is.False);
            var rotation = new Quaternion(-4.4770064e-7f, .24433009f, 2.9642606e-6f, .9696921f);
            Vector3 half = Vector3.one * .5f;
            Vector3 x = rotation * Vector3.right * half.x;
            Vector3 y = rotation * Vector3.up * half.y;
            Vector3 z = rotation * Vector3.forward * half.z;
            var bounds = new Bounds(new Vector3(-.31007287f, .49999991f, 45.4392967f),
                new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                    Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                    Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)) * 2);
            Assert.That(bounds.min.z, Is.LessThan(44.8f));
            Assert.That(EquivalenceContinuousRoute.C3Cleared(bounds), Is.False);
            outcome.Observe(2, false, false, bounds.center, cleared: false, settled: true);
            Assert.That(outcome.Observe(3.01, false, false, bounds.center, settled: true), Is.EqualTo("despeje_fallido:C3"));
            Assert.That(outcome.ClearanceConfirmed, Is.False);
        }

        [TestCase(-.0004513205f), TestCase(.04f), TestCase(-.04f), TestCase(.079f), TestCase(-.079f)]
        public void C3AimKeepsNorthwardPushDespiteArrivalDrift(float x)
        {
            var eye = new Vector3(x, 1.68f, 40.9637146f);
            var box = new Bounds(new Vector3(0, .5f, 44.5f), Vector3.one);
            Vector3 aim = EquivalenceContinuousRoute.AimPoint("C3", box, eye);
            Vector3 ray = aim - eye; ray.y = 0;
            Assert.That(ray.normalized, Is.EqualTo(Vector3.forward));
            Assert.That(aim.x, Is.GreaterThan(box.min.x).And.LessThan(box.max.x));
        }

        [TestCase(true, false), TestCase(false, true)]
        public void C3ClearanceDwellRestartsIfBoxMovesOrReturnsToDoorway(bool cleared, bool settled)
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 46);
            outcome.Begin("C3", 0, box, Vector3.forward * 41);
            outcome.AcceptPush(1, 0, box);
            outcome.Observe(.1, false, false, box, cleared: true, settled: true);
            outcome.Observe(.3, false, false, box, cleared, settled);
            outcome.Observe(.4, false, false, box, cleared: true, settled: true);
            outcome.Observe(.64, false, false, box, cleared: true, settled: true);
            Assert.That(outcome.ClearanceConfirmed, Is.False);
            outcome.Observe(.65, false, false, box, cleared: true, settled: true);
            Assert.That(outcome.ClearanceConfirmed, Is.True);
        }

        [Test]
        public void C3ProxySettlingUsesObservedTranslationAndRotationRatherThanKinematicVelocity()
        {
            var outcome = new EquivalenceContinuousOutcome();
            Vector3 box = new Vector3(0, .5f, 46);
            var rotation = Quaternion.identity;
            outcome.Begin("C3", 0, box, Vector3.forward * 41);
            Assert.That(outcome.ObserveClearancePose(0, box, rotation), Is.False);
            Assert.That(outcome.ObserveClearancePose(.1, box, rotation), Is.True);
            Assert.That(outcome.ObserveClearancePose(.1, box, rotation), Is.True, "Tick repetido.");
            Assert.That(outcome.ObserveClearancePose(.2, box + Vector3.forward * .02f, rotation), Is.False);
            rotation = new Quaternion(0, .01f, 0, Mathf.Sqrt(1 - .0001f));
            Assert.That(outcome.ObserveClearancePose(.3, box + Vector3.forward * .02f, rotation), Is.False);
            Assert.That(outcome.ObserveClearancePose(.4, box + Vector3.forward * .02f, rotation), Is.True);
            outcome.Begin("C3", 1, box, Vector3.forward * 41);
            Assert.That(outcome.ObserveClearancePose(1, box, rotation), Is.False, "Otro tiro reinicia la observación.");
        }

        [TestCase(44.5f, false), TestCase(45.29f, false), TestCase(45.31f, true), TestCase(45.5f, true)]
        public void C3ClearanceUsesWholeBoxOutsideDoorway(float z, bool cleared)
            => Assert.That(EquivalenceContinuousRoute.C3Cleared(new Bounds(new Vector3(0, .5f, z), Vector3.one)), Is.EqualTo(cleared));

        [TestCase(0f), TestCase(.103f)]
        public void S2CrossingUsesObservedPoseAndMovingAwayRatherThanAbsolutePatrolTime(float age)
        {
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(5.4f, .08f, 51.5f), Vector3.left * 2.5f,
                SentinelState.Patrol, age), Is.True);
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(6, .08f, 47), Vector3.left * 2.5f,
                SentinelState.Patrol, age), Is.False, "S2 cerca del carril: seguir esperando.");
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(-2, .08f, 47), Vector3.right * 2.5f,
                SentinelState.Patrol, age), Is.False, "No cruzar delante de su regreso.");
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(-2, .08f, 47), Vector3.left * 2.5f,
                SentinelState.Patrol, age), Is.False, "La distancia sola abre demasiado pronto en la fila sur.");
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(4, .08f, 51.5f), Vector3.left * 2.5f,
                SentinelState.Patrol, age), Is.False, "Llegada tardía: esperar la vuelta siguiente.");
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(-2, .08f, 47), Vector3.zero,
                SentinelState.Patrol, age), Is.False);
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(Vector3.zero, Vector3.zero,
                SentinelState.Neutralized, age), Is.True, "Neutralizar es opcional, nunca requisito.");
            Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(float.NaN, 0, 47), Vector3.left,
                SentinelState.Patrol, age), Is.False);
        }

        [TestCase(.02f, 0f), TestCase(1f / 64, 0f), TestCase(1f / 64, .103f)]
        public void S2ObservedNorthDepartureTraversesPatrolLineHoldsBAndLeavesBeforeDetection(float dt, float age)
        {
            // Oráculo cinemático independiente: patrulla serializada (-6,47)..(6,51.5),
            // datos actuales 2,5 m/s + 1 s por esquina; operador 4,5 m/s y aceleración 30.
            // No representa NavMesh ni visión ocluida. Solo comprueba el recorrido expuesto.
            for (float releaseX = 5f; releaseX <= 5.5f; releaseX += .1f)
            {
                Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(releaseX, 0, 51.5f),
                    Vector3.left * 2.5f, SentinelState.Patrol), Is.True);
                double phase = 8.6 + (6 - releaseX) / 2.5 + age;
                Vector3 feet = new Vector3(8.25f, 0, 43), velocity = Vector3.zero;
                double time = age; // El host puede consumir la salida después de la muestra.
                float exposure = 0;
                void Observe()
                {
                    ObserveReferenceS2Patrol(phase + time, out var position, out var forward);
                    Assert.That(EquivalenceContinuousRoute.Horizontal(position - feet), Is.GreaterThan(2.5f),
                        "Proximidad: x=" + releaseX + ";t=" + time + ";feet=" + feet + ";S2=" + position);
                    bool visible = feet.z >= 45.4f && !EquivalenceSequence.OutsideDetection(position, forward, feet, 12, 110, 2.5f);
                    exposure = visible ? exposure + dt : 0;
                    Assert.That(exposure, Is.LessThan(.3f),
                        "Detección: x=" + releaseX + ";t=" + time + ";feet=" + feet + ";S2=" + position);
                }
                foreach (string stage in new[] { "B", "salida" })
                {
                    double started = time;
                    var points = EquivalenceContinuousRoute.Waypoints(stage);
                    for (int waypoint = 0; waypoint < points.Length; ++waypoint)
                    {
                        Vector3 end = points[waypoint];
                        float tolerance = waypoint == points.Length - 1 ? .08f : .12f;
                        while ((end - feet).magnitude > tolerance)
                        {
                            Vector3 target = (end - feet).normalized * (4.5f * EquivalenceContinuousRoute.Steering(feet, end).y);
                            velocity = Vector3.MoveTowards(velocity, target, 30 * dt);
                            feet += velocity * dt; time += dt; Observe();
                            Assert.That(time - started, Is.LessThan(EquivalenceContinuousRoute.TravelLimit));
                        }
                    }
                    // Asentamiento y E de B: no adelantar salida al cumplir solo 1 s de interacción.
                    if (stage == "B")
                        for (float held = 0; held < 2.25f; held += dt) { time += dt; Observe(); }
                }
            }
        }

        private static void ObserveReferenceS2Patrol(double time, out Vector3 position, out Vector3 forward)
        {
            var points = new[] { new Vector3(-6, 0, 47), new Vector3(6, 0, 47),
                new Vector3(6, 0, 51.5f), new Vector3(-6, 0, 51.5f) };
            time %= 17.2; // 33 m / 2,5 m/s + cuatro esperas de 1 s.
            for (int i = 0; i < points.Length; ++i)
            {
                Vector3 delta = points[(i + 1) % points.Length] - points[i];
                double travel = delta.magnitude / 2.5;
                forward = delta.normalized;
                if (time < travel) { position = points[i] + forward * (float)(time * 2.5); return; }
                time -= travel;
                if (time < 1) { position = points[(i + 1) % points.Length]; return; }
                time -= 1;
            }
            throw new InvalidOperationException("Fase fuera de la patrulla de referencia");
        }

        [TestCase(.02f), TestCase(1f / 64)]
        public void S2CrossingWaitFreezesTravelClockAndDetectionOrDowningSuppressesCachedInput(float dt)
        {
            var source = new EquivalenceInputSequence("T1", continuous: true) { Move = Vector2.up };
            source.ResumeAt(25);
            Assert.That(source.ObserveDeparture(Step(0), false, 21), Is.EqualTo("waiting"));
            Assert.That(source.Sample(Step(10)).Move, Is.EqualTo(Vector2.zero));
            Assert.That(source.Time, Is.EqualTo(25));
            Assert.That(source.ObserveDeparture(Step(10 + dt), true, 21), Is.EqualTo("ready"));
            source.ObserveArrival(Step(10 + dt), false);
            var step = Step(11);
            Assert.That(source.Sample(step).Move, Is.EqualTo(Vector2.up));
            foreach (var state in new[] { SentinelState.Chase, SentinelState.Search })
            {
                Assert.That(EquivalenceContinuousRoute.S2Detected(state), Is.True);
                Assert.That(EquivalenceContinuousRoute.S2CrossingWindow(new Vector3(-6, 0, 47), Vector3.left, state, 0), Is.False);
            }
            source.Fail("detectado_en_ruta:S2:B");
            var stopped = source.Sample(step);
            Assert.That(stopped.Move, Is.EqualTo(Vector2.zero));
            Assert.That(stopped.InteractHeld || stopped.AbilityPressed || stopped.RetryHeld, Is.False);
            source.Fail("derribado_en_ruta:B");
            Assert.That(source.Failure, Is.EqualTo("detectado_en_ruta:S2:B"));
            var timeout = new EquivalenceInputSequence("T1", continuous: true);
            timeout.ResumeAt(25); timeout.ObserveDeparture(Step(0), false, 21);
            Assert.That(timeout.ObserveDeparture(Step(21), true, 21), Is.EqualTo("timeout"));
            Assert.That(timeout.Failure, Is.EqualTo("timeout_aproximacion:B"));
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
                    // Modelo plano: la altura (salto o apoyo sobre el umbral de D-053) sigue al punto de paso.
                    feet.y = Mathf.MoveTowards(feet.y, route.Destination.y, 4.5f * dt);
                    time += dt;
                    Assert.That(time - start, Is.LessThan(EquivalenceContinuousRoute.TravelLimit), plan[stage].Name);
                }
            }
            // Prueba de intención y límites temporales; no simula colisiones ni certifica la build.
        }
    }
}
