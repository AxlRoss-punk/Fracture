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
            var box = new Vector3(-1, .5f, 24);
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

        [TestCase(.02f), TestCase(1f / 64)]
        public void NaturalLureWindowAllowsCrateToHitBeforeSentinelCanCatchOperator(float dt)
        {
            Vector3 feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
            Vector3 box = new Vector3(-1, .5f, 24);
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
