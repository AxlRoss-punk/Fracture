using System;
using System.Collections.Generic;
using System.Linq;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class WindRulesTests
    {
        private WindRules _rules;
        private readonly List<WindResolution> _results = new List<WindResolution>();
        private readonly List<WindMotion> _motions = new List<WindMotion>();
        private static WindSettings Settings(float duration = 3, float cooldown = 4, float maxAcceleration = 16,
            float maxSpeed = 100) => new WindSettings(10, 80, 8, duration, cooldown, maxAcceleration, maxSpeed, 1, 2, "<Keyboard>/5");
        private static WindCommand Command(int player = 1, ulong sequence = 1, int target = 1,
            Vector3? direction = null, ulong epoch = 1, ulong generation = 1, ulong targetEpoch = 1)
            => new WindCommand(player, sequence, epoch, generation, target, targetEpoch, direction ?? Vector3.right);
        private static WindBodySample Body(int id = 1, float mass = 25, Vector3? velocity = null,
            ulong epoch = 1, bool captured = false) => new WindBodySample(id, epoch, velocity ?? Vector3.zero, mass, captured);
        private bool Step(ulong tick, WindCommand[] commands = null, WindBodySample[] bodies = null,
            float delta = .02f, bool resetting = false)
            => _rules.Step(tick, delta, commands ?? Array.Empty<WindCommand>(), bodies ?? new[] { Body() }, _results, _motions, resetting);
        [SetUp]
        public void SetUp()
        {
            _rules = new WindRules(Settings());
            foreach (int player in new[] { 1, 2, 3 }) _rules.SetPlayerGeneration(player, 1);
        }

        [TestCase(0f)] [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void SettingsRejectEveryInvalidScalar(float value)
        {
            for (int index = 0; index < 7; ++index)
            {
                float[] fields = { 10, 80, 8, 3, 4, 16, 6 }; fields[index] = value;
                Assert.Throws<ArgumentException>(() => new WindSettings(fields[0], fields[1], fields[2], fields[3],
                    fields[4], fields[5], fields[6], 1, 2, "<Keyboard>/5"));
            }
        }
        [Test]
        public void DefaultSettingsInvalidLimitsAndMissingBindingFailClosed()
        {
            Assert.Throws<ArgumentException>(() => new WindRules(default));
            Assert.Throws<ArgumentException>(() => new WindSettings(10, 80, 8, 3, 4, 16, 6, 0, 2, "key"));
            Assert.Throws<ArgumentException>(() => new WindSettings(10, 80, 8, 3, 4, 16, 6, 2, 1, "key"));
            Assert.Throws<ArgumentException>(() => new WindSettings(10, 80, 8, 3, 4, 16, 6, 1, 2, " "));
        }
        [TestCase(10f)] [TestCase(25f)] [TestCase(60f)] [TestCase(80f)]
        public void IntegratesAccelerationTimesDeltaOnceForEveryAllowedMass(float mass)
        {
            Assert.That(Step(0, new[] { Command() }, new[] { Body(mass: mass) }), Is.True);
            Assert.That(_results[0].Reason, Is.EqualTo(WindReason.Accepted));
            Assert.That(_motions.Single().Acceleration.x, Is.EqualTo(8));
            Assert.That(_motions.Single().Velocity.x, Is.EqualTo(.16f).Within(.00001));
            Assert.That(Step(0, new[] { Command() }), Is.False);
            Assert.That(_motions, Is.Empty);
            Step(1, new[] { Command() });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Duplicate));
            Assert.That(_rules.Currents.Length, Is.EqualTo(1));
        }
        [TestCase(3f, .02f, 150UL)] [TestCase(3f, 1f / 64, 192UL)]
        [TestCase(.101f, .02f, 6UL)] [TestCase(.001f, .02f, 1UL)]
        public void DurationUsesTheSharedCeilingConversion(float seconds, float delta, ulong ticks)
        { Assert.That(WindSettings.SecondsToTicks(seconds, delta), Is.EqualTo(ticks)); }
        [TestCase(0f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)] [TestCase(-.02f)]
        public void InvalidDeltaDoesNotConsumeTickOrCommand(float delta)
        {
            Assert.That(Step(4, new[] { Command() }, delta: delta), Is.False);
            Assert.That(_rules.Currents, Is.Empty);
            Assert.That(Step(4, new[] { Command() }), Is.True);
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Accepted));
        }
        [Test]
        public void InvalidOrDuplicateSamplesDoNotConsumeTheStep()
        {
            Assert.That(Step(2, new[] { Command() }, new[] { default(WindBodySample) }), Is.False);
            Assert.That(Step(2, new[] { Command() }, new[] { Body(), Body() }), Is.False);
            Assert.That(Step(2, new[] { Command() }), Is.True);
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Accepted));
        }
        [Test]
        public void ChangedDeltaAndTickOverflowAreRejectedWithoutAdvancing()
        {
            Step(0, new[] { Command() });
            Assert.That(Step(1, delta: .01f), Is.False);
            Assert.That(Step(ulong.MaxValue), Is.False);
            Assert.That(Step(1), Is.True);
        }
        [Test]
        public void StartIsInclusiveAndExpiryExclusiveWithoutAStoppingMotion()
        {
            Step(10, new[] { Command() });
            Assert.That(_rules.Currents.Single().StartTick, Is.EqualTo(10));
            Assert.That(_rules.Currents.Single().EndTick, Is.EqualTo(160));
            Assert.That(_motions, Has.Count.EqualTo(1));
            Step(159); Assert.That(_motions, Has.Count.EqualTo(1));
            Step(160); Assert.That(_motions, Is.Empty); Assert.That(_rules.Currents, Is.Empty);
        }
        [Test]
        public void DifferentFixedStepSizesIntegrateEquivalentTotalTime()
        {
            float[] velocities = new float[2];
            int index = 0;
            foreach (float delta in new[] { .02f, .01f })
            {
                var rules = new WindRules(Settings()); rules.SetPlayerGeneration(1, 1);
                Vector3 velocity = Vector3.zero;
                for (ulong tick = 0; tick < WindSettings.SecondsToTicks(.5f, delta); ++tick)
                {
                    rules.Step(tick, delta, tick == 0 ? new[] { Command() } : Array.Empty<WindCommand>(),
                        new[] { Body(velocity: velocity) }, _results, _motions);
                    velocity = _motions.Single().Velocity;
                }
                velocities[index++] = velocity.x;
            }
            Assert.That(velocities[0], Is.EqualTo(4f).Within(.0001));
            Assert.That(velocities[1], Is.EqualTo(velocities[0]).Within(.0001));
        }
        [Test]
        public void TwoPlayersSumAndOppositeCurrentsCancelIndependentOfInputOrder()
        {
            Step(0, new[] { Command(2), Command() });
            Assert.That(_motions.Single().Acceleration, Is.EqualTo(Vector3.right * 16));
            Assert.That(_motions.Single().Velocity.x, Is.EqualTo(.32f).Within(.00001));
            Assert.That(_rules.Currents.Select(c => c.Player), Is.EqualTo(new[] { 1, 2 }));
            SetUp();
            Step(0, new[] { Command(2, direction: Vector3.left), Command() });
            Assert.That(_motions.Single().Acceleration, Is.EqualTo(Vector3.zero));
            Assert.That(_motions.Single().Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(_rules.Currents.Length, Is.EqualTo(2));
        }
        [Test]
        public void CapsVectorSumAndHorizontalSpeedWhilePreservingVerticalVelocity()
        {
            _rules = new WindRules(Settings(maxAcceleration: 10, maxSpeed: 6));
            _rules.SetPlayerGeneration(1, 1); _rules.SetPlayerGeneration(2, 1);
            Step(0, new[] { Command(), Command(2, direction: Vector3.forward) },
                new[] { Body(velocity: new Vector3(6, -9, 6)) });
            Assert.That(_motions.Single().Acceleration.magnitude, Is.EqualTo(10).Within(.0001));
            var v = _motions.Single().Velocity;
            Assert.That(new Vector3(v.x, 0, v.z).magnitude, Is.EqualTo(6).Within(.0001));
            Assert.That(v.y, Is.EqualTo(-9));
        }
        [Test]
        public void SmallMassAndLargeFiniteAccelerationStillProduceFiniteCappedMotion()
        {
            _rules = new WindRules(new WindSettings(10, 80, float.MaxValue, 3, 4, float.MaxValue, 6, 1, 2, "key"));
            _rules.SetPlayerGeneration(1, 1); _rules.SetPlayerGeneration(2, 1);
            Step(0, new[] { Command(), Command(2) }, new[] { Body(mass: float.Epsilon) });
            Assert.That(WindSettings.Finite(_motions.Single().Velocity), Is.True);
            Assert.That(_motions.Single().Velocity.x, Is.EqualTo(6));
        }
        [Test]
        public void DirectionIsFixedHorizontalAndAnotherPlayersAimDoesNotRotateIt()
        {
            Step(0, new[] { Command(direction: new Vector3(1, 5, 0)) });
            Assert.That(_rules.Currents.Single().Direction, Is.EqualTo(Vector3.right));
            Step(1, new[] { Command(2, direction: Vector3.forward) });
            Assert.That(_rules.Currents[0].Direction, Is.EqualTo(Vector3.right));
        }
        [TestCase(0f, 1f, 0f)] [TestCase(float.NaN, 0f, 1f)] [TestCase(float.PositiveInfinity, 0f, 1f)]
        public void InvalidAimDoesNotSpendCooldown(float x, float y, float z)
        {
            Step(0, new[] { Command(direction: new Vector3(x, y, z)) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.InvalidDirection));
            Assert.That(_rules.PlayerState(1).ReadyTick, Is.Zero);
        }
        [TestCase(0f)] [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void SampleRejectsInvalidMass(float mass)
        { Assert.Throws<ArgumentException>(() => Body(mass: mass)); }
        [Test]
        public void ExcessiveMassAndCapturedPieceRejectWithoutCooldown()
        {
            Step(0, new[] { Command() }, new[] { Body(mass: 81) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.ExcessiveMass));
            Step(1, new[] { Command(sequence: 2) }, new[] { Body(captured: true) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Captured));
            Assert.That(_rules.PlayerState(1).ReadyTick, Is.Zero);
        }
        [Test]
        public void CooldownStartsAtAcceptanceIsIndependentAndRejectionDoesNotSpendIt()
        {
            Step(0, new[] { Command() });
            Step(1, new[] { Command(sequence: 2), Command(2) });
            Assert.That(_results.Select(r => r.Reason), Is.EqualTo(new[] { WindReason.Cooldown, WindReason.Accepted }));
            Assert.That(_rules.PlayerState(1).ReadyTick, Is.EqualTo(200));
            Assert.That(_rules.PlayerState(2).ReadyTick, Is.EqualTo(201));
            Step(200, new[] { Command(sequence: 3) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Accepted));
        }
        [Test]
        public void PlayerSlotRemainsEnforcedIfDataMakesDurationLongerThanCooldown()
        {
            _rules = new WindRules(Settings(duration: 5, cooldown: 1)); _rules.SetPlayerGeneration(1, 1);
            Step(0, new[] { Command() }); Step(50, new[] { Command(sequence: 2) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.PlayerLimit));
            Assert.That(_rules.PlayerState(1).ReadyTick, Is.EqualTo(50));
        }
        [Test]
        public void StablePlayerOrderWinsTwoTeamSlotsAndReentryCannotCreateAThird()
        {
            Step(0, new[] { Command(3), Command(2), Command() });
            Assert.That(_results.Select(r => r.Reason), Is.EqualTo(new[] { WindReason.Accepted, WindReason.Accepted, WindReason.TeamLimit }));
            _rules.SetPlayerGeneration(1, 2);
            Step(1, new[] { Command(3, sequence: 2) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.TeamLimit));
            Assert.That(_rules.PlayerState(3).ReadyTick, Is.Zero);
            Assert.That(_rules.Currents.Length, Is.EqualTo(2));
        }
        [Test]
        public void CancelBodyPreservesSpentCooldownAndReusedIdentityRejectsOldRequest()
        {
            Step(0, new[] { Command() }); _rules.CancelBody(1);
            Assert.That(_rules.Currents, Is.Empty); Assert.That(_rules.PlayerState(1).ReadyTick, Is.EqualTo(200));
            Step(1, new[] { Command(2) }, new[] { Body(epoch: 2) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Obsolete));
            Assert.That(_rules.PlayerState(2).ReadyTick, Is.Zero);
        }
        [Test]
        public void CaptureOrDisappearanceCancelsAndReleaseDoesNotReviveCurrent()
        {
            Step(0, new[] { Command() }); Step(1, bodies: new[] { Body(captured: true) });
            Step(2); Assert.That(_motions, Is.Empty); Assert.That(_rules.Currents, Is.Empty);
            Step(200, new[] { Command(sequence: 2) }); Step(201, bodies: Array.Empty<WindBodySample>());
            Assert.That(_rules.Currents, Is.Empty);
        }
        [Test]
        public void LifeChangeRejectsQueuedCommandsButAcceptedWorldEffectContinues()
        {
            Step(0, new[] { Command() }); _rules.SetPlayerGeneration(1, 2);
            Step(1, new[] { Command(sequence: 2) });
            Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Obsolete));
            Assert.That(_motions, Has.Count.EqualTo(1));
            Assert.Throws<ArgumentException>(() => _rules.SetPlayerGeneration(1, 1));
        }
        [Test]
        public void FullResetClearsEffectsCooldownAndClockAndRequiresNewEpoch()
        {
            Step(100, new[] { Command() }); _rules.Reset(2); _rules.SetPlayerGeneration(1, 1);
            Assert.That(_rules.Currents, Is.Empty); Assert.That(_rules.PlayerState(1).ReadyTick, Is.Zero);
            Step(0, new[] { Command() }); Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Obsolete));
            Step(1, new[] { Command(epoch: 2) }); Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Accepted));
            Assert.Throws<ArgumentException>(() => _rules.Reset(2));
        }
        [Test]
        public void ResetWinsTheWholeBatchAndRejectedQueryIsConsumedWithoutSpending()
        {
            Step(0, new[] { Command(), Command(2) }, resetting: true);
            Assert.That(_results.All(r => r.Reason == WindReason.ResetInProgress), Is.True);
            Assert.That(_motions, Is.Empty); Assert.That(_rules.PlayerState(1).ReadyTick, Is.Zero);
            var blocked = new WindCommand(1, 2, 1, 1, 0, 0, Vector3.right, WindReason.Blocked);
            Step(1, new[] { blocked }); Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Blocked));
            Step(2, new[] { Command(sequence: 2) }); Assert.That(_results.Single().Reason, Is.EqualTo(WindReason.Duplicate));
            Assert.That(_rules.PlayerState(1).ReadyTick, Is.Zero);
        }
        [Test]
        public void BodySampleOrderDoesNotChangeMotionsAndRepeatedCommandsNeverRefreshExpiry()
        {
            Step(0, new[] { Command(2, target: 2), Command() }, new[] { Body(2), Body() });
            Assert.That(_motions.Select(m => m.Id), Is.EqualTo(new[] { 1, 2 }));
            var end = _rules.Currents[0].EndTick;
            Step(1, new[] { Command() }, new[] { Body(), Body(2) });
            Assert.That(_rules.Currents[0].EndTick, Is.EqualTo(end));
        }
    }
}
