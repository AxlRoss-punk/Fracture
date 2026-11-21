using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class WindQaSequenceTests
    {
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02);
        [Test]
        public void ExactTickAndRepeatedPollProduceOneStableShotWithAbsoluteAim()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 23, 7);
            Assert.That(s.Sample(Step(99)).AbilityPressed, Is.False);
            var first = s.Sample(Step(100));
            Assert.That(first.AbilityPressed, Is.True); Assert.That(first.Yaw, Is.EqualTo(23)); Assert.That(first.Pitch, Is.EqualTo(7));
            Assert.That(s.Sample(Step(100)), Is.EqualTo(first));
            Assert.That(s.Sample(Step(101)).AbilityPressed, Is.False);
            Assert.That(s.Fired, Is.True); Assert.That(s.Missed, Is.False);
        }
        [Test]
        public void LateFirstSampleDoesNotInventTheScheduledEdge()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 0, 0);
            Assert.That(s.Sample(Step(101)).AbilityPressed, Is.False);
            Assert.That(s.Missed, Is.True); Assert.That(s.Fired, Is.False);
        }
        [TestCase("retry")][TestCase("reset")][TestCase("capture")][TestCase("move")]
        public void SecondaryActionNeverFiresWind(string action)
        {
            var s = new WindQaSequence(); s.Arm(action, AbilityKind.Magnetism, 100, 10, 0, 0);
            var f = s.Sample(Step(100));
            Assert.That(f.AbilityPressed, Is.False);
            Assert.That(f.RetryHeld, Is.EqualTo(action == "retry"));
            Assert.That(f.MagnetismResetPressed, Is.EqualTo(action == "reset"));
            Assert.That(s.Sample(Step(101)).MagnetismResetPressed, Is.False);
        }
        [Test]
        public void RearmingCreatesFreshIdentityAndHeldButtonEndsWithWindow()
        {
            var s = new WindQaSequence(); s.Arm("shot", AbilityKind.Wind, 100, 10, 0, 0, true);
            var a = s.Sample(Step(100)); Assert.That(s.AbilityHeld, Is.True);
            s.Sample(Step(110)); Assert.That(s.AbilityHeld, Is.False);
            s.Arm("shot", AbilityKind.Wind, 120, 10, 0, 0);
            Assert.That(s.Sample(Step(120)).AbilitySequence, Is.GreaterThan(a.AbilitySequence));
        }
        [TestCase(0, 940, true, 948)]
        [TestCase(1000, 940, true, 1000)]
        [TestCase(942, 940, false, 942)]
        [TestCase(900, 940, false, 900)]
        [TestCase(0, int.MaxValue, false, 0)]
        public void LocalCommandSchedulesFromInputClockAndExplicitAppointmentNeverSlides(int requested, int input, bool ok, int expected)
        {
            Assert.That(WindQaSequence.TrySchedule(requested, input, out int start), Is.EqualTo(ok));
            Assert.That(start, Is.EqualTo(expected));
        }
        [Test]
        public void RouteVisitsIntermediateCornerBeforeDestinationAndStops()
        {
            var points = new[] { new Vector2(5.25f, -14), new Vector2(5.25f, -10), new Vector2(3, -8) };
            var route = new WindQaRoute(points);
            points[0] = new Vector2(99, 99); // El llamador no puede cambiar un trayecto armado.
            Assert.That(route.Advance(new Vector2(7, -14)).y, Is.Zero);
            Assert.That(route.Index, Is.Zero);
            route.Advance(new Vector2(3, -8));
            Assert.That(route.Complete, Is.False); // Estar junto al final no salta los puntos intermedios.
            Assert.That(route.Advance(new Vector2(5.25f, -14)).y, Is.GreaterThan(0));
            Assert.That(route.Index, Is.EqualTo(1));
            route.Advance(new Vector2(5.25f, -10));
            Assert.That(route.Index, Is.EqualTo(2));
            Assert.That(route.Advance(new Vector2(3.1f, -8)), Is.EqualTo(Vector2.zero));
            Assert.That(route.Complete, Is.True);
        }
        [Test]
        public void RouteRejectsEmptyAndNonFinitePointsAndDoesNotPassUnreachedCorner()
        {
            Assert.Throws<System.ArgumentException>(() => new WindQaRoute(null));
            Assert.Throws<System.ArgumentException>(() => new WindQaRoute(System.Array.Empty<Vector2>()));
            Assert.Throws<System.ArgumentException>(() => new WindQaRoute(new[] { new Vector2(float.NaN, 0) }));
            var route = new WindQaRoute(new[] { new Vector2(1, 0), new Vector2(2, 0) });
            route.Advance(new Vector2(.79f, 0)); Assert.That(route.Index, Is.Zero);
            Assert.Throws<System.ArgumentException>(() => route.Advance(new Vector2(0, float.PositiveInfinity)));
        }
        [TestCase(true, true, true, true, false, true)]
        [TestCase(true, true, false, true, true, false)]
        [TestCase(true, true, true, false, true, false)]
        [TestCase(true, false, true, true, true, false)]
        [TestCase(false, true, false, false, true, true)]
        [TestCase(false, true, true, true, false, false)]
        public void RetirementNeverFallsBackFromNetworkToOffline(bool network, bool scene, bool avatar, bool mission, bool offline, bool expected)
            => Assert.That(EquivalenceCaptureGuard.CanCapture(network, scene, avatar, mission, offline), Is.EqualTo(expected));
    }
}
