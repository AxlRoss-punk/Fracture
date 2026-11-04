using System;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelBrainTests
    {
        private SentinelData _data;
        private SentinelBrain _brain;
        private ulong _tick;
        private double _time;
        private static readonly Vector3 First = new Vector3(0f, 0f, 10f);
        private static readonly Vector3 Second = new Vector3(10f, 0f, 10f);
        private static readonly Vector3 LastSeen = new Vector3(9f, 0f, 8f);
        private static readonly SentinelPerception Hidden = new SentinelPerception(-1, default, false);
        private static SentinelPerception Seen(int target = 0, bool proximity = false)
            => new SentinelPerception(target, LastSeen, proximity);

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<SentinelData>();
            typeof(SentinelData).GetField("_occluderMask", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_data, (LayerMask)1);
            _brain = new SentinelBrain(_data, new[] { First, Second });
            _tick = 0;
            _time = 0d;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        private void Advance(SentinelPerception perception, Vector3 position = default, int count = 1,
            bool reachedNavigableEnd = false)
        {
            for (int i = 0; i < count; ++i)
            {
                _brain.Step(perception, position, new SimulationStep(_tick++, 0.02f, _time), reachedNavigableEnd);
                _time += 0.02d;
            }
        }

        private void EnterSearch()
        {
            Advance(Seen(proximity: true));
            Advance(Hidden, count: 125);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
        }

        [TestCase(false), TestCase(true)]
        public void ForgetOwnTargetFromChaseOrSearchReturnsToNearestPatrol(bool search)
        {
            if (search) EnterSearch();
            else Advance(Seen(proximity: true));
            Assert.That(_brain.TrackedTargetIndex, Is.Zero);
            Assert.That(_brain.ForgetTarget(0, Second), Is.True);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Assert.That(_brain.TrackedTargetIndex, Is.EqualTo(-1));
            Assert.That(_brain.ForgetTarget(0, First), Is.False);
        }

        [Test]
        public void ForgetDoesNotInterruptChaseOfAnotherPlayer()
        {
            Advance(Seen(proximity: true));
            Advance(Seen(1));
            Assert.That(_brain.ForgetTarget(0, First), Is.False);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(_brain.TargetIndex, Is.EqualTo(1));
        }

        [Test]
        public void PatrolStartsAtFirstAndCyclesAfterWaitingAtEachPoint()
        {
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Assert.That(_brain.HasDestination, Is.True);
            Assert.That(_brain.TargetIndex, Is.EqualTo(-1));
            Assert.That(_brain.DesiredSpeed, Is.EqualTo(_data.PatrolSpeed));
            Advance(Hidden, First, 49);
            Assert.That(_brain.HasDestination, Is.False);
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Advance(Hidden, First);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Assert.That(_brain.HasDestination, Is.True);
            Advance(Hidden, Second, 50);
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Assert.That(_brain.StateChanged, Is.False);
        }

        [Test]
        public void PatrolWaitsAtNavigableEndThenAdvancesAndClearsArrival()
        {
            Advance(Hidden, reachedNavigableEnd: true);
            Assert.That(_brain.HasDestination, Is.False);
            Advance(Hidden, count: 48);
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Advance(Hidden);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.True);
        }

        [Test]
        public void SearchWaitsAtNavigableEndThenReturnsToPatrolAndClearsArrival()
        {
            EnterSearch();
            Advance(Hidden, reachedNavigableEnd: true);
            Assert.That(_brain.HasDestination, Is.False);
            Advance(Hidden, count: 148);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Advance(Hidden);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.True);
        }

        [Test]
        public void ChaseIgnoresNavigableEndAndTravelTimeout()
        {
            Advance(Seen(proximity: true));
            Advance(Seen(), count: 800, reachedNavigableEnd: true);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(_brain.HasDestination, Is.True);
            Assert.That(_brain.Destination, Is.EqualTo(LastSeen));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TravelTimeoutStartsArrivalWaitInPatrolAndSearch(bool search)
        {
            if (search) EnterSearch();
            Advance(Hidden, count: 749);
            Assert.That(_brain.HasDestination, Is.True, "Antes de 15 s continúa viajando");
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.False, "A los 15 s empieza la espera");
            Advance(Hidden, count: search ? 148 : 48);
            Assert.That(_brain.State, Is.EqualTo(search ? SentinelState.Search : SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(search ? LastSeen : First));
            Advance(Hidden);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.HasDestination, Is.True);
        }

        [Test]
        public void TravelTimerRestartsWhenPatrolDestinationChanges()
        {
            Advance(Hidden, count: 700);
            Advance(Hidden, First, 50);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Advance(Hidden, count: 749);
            Assert.That(_brain.HasDestination, Is.True);
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.False);
        }

        [Test]
        public void TravelTimerRestartsOnStateChanges()
        {
            Advance(Hidden, count: 700);
            EnterSearch();
            Advance(Hidden, count: 749);
            Assert.That(_brain.HasDestination, Is.True, "Search recibe 15 s completos");
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.False);
            Advance(Hidden, count: 149);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Hidden, count: 749);
            Assert.That(_brain.HasDestination, Is.True, "Patrol recibe 15 s completos");
            Advance(Hidden);
            Assert.That(_brain.HasDestination, Is.False);
        }

        [Test]
        public void DetectionRequiresContinuousPointThreeSeconds()
        {
            Advance(Seen(), count: 14);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol), "0,28 s no bastan");
            Advance(Seen());
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase), "0,30 s detectan");
            Assert.That(_brain.TargetIndex, Is.Zero);
            Assert.That(_brain.DesiredSpeed, Is.EqualTo(_data.ChaseSpeed));
        }

        [Test]
        public void InterruptedDetectionStartsAgain()
        {
            Advance(Seen(), count: 14);
            Advance(Hidden);
            Advance(Seen(), count: 14);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Seen());
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
        }

        [Test]
        public void SwitchingVisibleTargetRestartsDetection()
        {
            Advance(Seen(), count: 14);
            Advance(Seen(1));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Seen(1), count: 14);
            Assert.That(_brain.TargetIndex, Is.EqualTo(1));
        }

        [Test]
        public void ProximityDetectsImmediatelyButRequiresVisibleTarget()
        {
            Advance(new SentinelPerception(-1, LastSeen, true));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Seen(1, true));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(_brain.TargetIndex, Is.EqualTo(1));
        }

        [Test]
        public void ChaseUpdatesVisiblePositionAndKeepsItWhenHidden()
        {
            Advance(Seen(proximity: true));
            Vector3 moved = LastSeen + Vector3.right * 2f;
            Advance(new SentinelPerception(1, moved, false));
            Assert.That(_brain.Destination, Is.EqualTo(moved));
            Assert.That(_brain.TargetIndex, Is.EqualTo(1));
            Advance(new SentinelPerception(-1, Vector3.one * 100f, false), count: 124);
            Assert.That(_brain.Destination, Is.EqualTo(moved));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.Destination, Is.EqualTo(moved));
            Assert.That(_brain.TargetIndex, Is.EqualTo(-1));
            Assert.That(_brain.DesiredSpeed, Is.EqualTo(_data.PatrolSpeed));
        }

        [Test]
        public void SeeingAgainResetsLossTimer()
        {
            Advance(Seen(proximity: true));
            Advance(Hidden, count: 124);
            Advance(Seen());
            Advance(Hidden, count: 124);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
        }

        [Test]
        public void SearchWaitStartsAtArrivalAndReturnsToNearestPatrolPoint()
        {
            EnterSearch();
            Advance(Hidden, count: 200);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search), "El viaje no consume la espera");
            Assert.That(_brain.HasDestination, Is.True);
            Advance(Hidden, LastSeen, 149);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.HasDestination, Is.False);
            Advance(Hidden, LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Assert.That(_brain.HasDestination, Is.True);
            Advance(Hidden, Second, 50);
            Assert.That(_brain.Destination, Is.EqualTo(First));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SearchAppliesDetectionDelayOrImmediateProximity(bool proximity)
        {
            EnterSearch();
            if (!proximity)
            {
                Advance(Seen(), count: 14);
                Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            }
            Advance(Seen(proximity: proximity));
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Assert.That(_brain.TargetIndex, Is.Zero);
        }

        [Test]
        public void NearestPatrolPointUsesPositionIncludingHeight()
        {
            _brain = new SentinelBrain(_data, new[] { LastSeen + Vector3.up * 10f, LastSeen + Vector3.right * 2f });
            EnterSearch();
            Advance(Hidden, LastSeen, 150);
            Assert.That(_brain.Destination, Is.EqualTo(LastSeen + Vector3.right * 2f));
        }

        [Test]
        public void DetectionContinuesWhenSearchEndsDuringVisibleObservation()
        {
            EnterSearch();
            Advance(Hidden, LastSeen, 136);
            Advance(Seen(), LastSeen, 14);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Advance(Seen(), LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
        }

        [Test]
        public void StateChangedAndPreviousStateDescribeOnlyLastStep()
        {
            Assert.That(_brain.StateChanged, Is.False);
            Advance(Seen(proximity: true));
            Assert.That(_brain.StateChanged, Is.True);
            Assert.That(_brain.PreviousState, Is.EqualTo(SentinelState.Patrol));
            Advance(Seen());
            Assert.That(_brain.StateChanged, Is.False);
            Assert.That(_brain.PreviousState, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden, count: 125);
            Assert.That(_brain.StateChanged, Is.True);
            Assert.That(_brain.PreviousState, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden, LastSeen);
            Assert.That(_brain.StateChanged, Is.False);
        }

        [Test]
        public void SinglePointPatrolRemainsValidAfterManyCycles()
        {
            _brain = new SentinelBrain(_data, new[] { First });
            Advance(Hidden, First, 500);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Assert.That(_brain.StateChanged, Is.False);
        }

        [Test]
        public void ArrivalUsesHorizontalToleranceAndResetsWaitWhenLeaving()
        {
            Advance(Hidden, First + Vector3.up * 5f + Vector3.right * 0.4f, 49);
            Assert.That(_brain.HasDestination, Is.False);
            Advance(Hidden, First + Vector3.right);
            Assert.That(_brain.HasDestination, Is.True);
            Advance(Hidden, First, 49);
            Assert.That(_brain.Destination, Is.EqualTo(First));
            Advance(Hidden, First);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
        }

        [Test]
        public void ZeroTimersTransitionOnFirstApplicableStep()
        {
            foreach (string field in new[] { "_detectionDelay", "_loseSightTime", "_searchDuration", "_patrolWaitTime" })
                typeof(SentinelData).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, 0f);
            _brain = new SentinelBrain(_data, new[] { First, Second });
            Advance(Hidden, First);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Advance(Seen());
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Advance(Hidden, LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
        }

        [Test]
        public void ResumeSearchesAtPositionForThreeSecondsThenSelectsNearestPatrolPoint()
        {
            Advance(Seen(proximity: true));
            _brain.ResumeAt(LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.Destination, Is.EqualTo(LastSeen));
            Assert.That(_brain.TargetIndex, Is.EqualTo(-1));
            Assert.That(_brain.HasDestination, Is.False);
            Assert.That(_brain.StateChanged, Is.True);
            Assert.That(_brain.PreviousState, Is.EqualTo(SentinelState.Chase));
            Advance(Hidden, LastSeen, 149);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.StateChanged, Is.False);
            Advance(Hidden, LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            Assert.That(_brain.Destination, Is.EqualTo(Second));
        }

        [Test]
        public void ResumeFromSearchRestartsWaitWithoutDuplicateBrainTransition()
        {
            EnterSearch();
            Advance(Hidden, LastSeen, 149);
            _brain.ResumeAt(LastSeen);
            Assert.That(_brain.StateChanged, Is.False);
            Advance(Hidden, LastSeen, 149);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Advance(Hidden, LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResumeResetsDetectionAndCanDetectDuringSearch(bool proximity)
        {
            Advance(Seen(), count: 14);
            _brain.ResumeAt(LastSeen);
            if (!proximity)
            {
                Advance(Seen(), LastSeen, 14);
                Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            }
            Advance(Seen(proximity: proximity), LastSeen);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Chase));
        }

        [Test]
        public void ConstructorCapturesPointsAndRejectsMissingConfiguration()
        {
            var points = new[] { First, Second };
            _brain = new SentinelBrain(_data, points);
            points[1] = Vector3.one * 100f;
            Advance(Hidden, First, 50);
            Assert.That(_brain.Destination, Is.EqualTo(Second));
            Assert.Throws<ArgumentException>(() => new SentinelBrain(_data, new Vector3[0]));
            Assert.Throws<ArgumentException>(() => new SentinelBrain(_data, null));
            Assert.Throws<ArgumentException>(() => new SentinelBrain(null, points));
        }
    }
}
