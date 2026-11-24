using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    /// <summary>N3-R1/R2: reglas y orden del mismo paso, sin PhysX, escena ni runner.</summary>
    public sealed class MagnetismWindCaptureTests
    {
        private WindRules _wind;
        private MagnetismRules _magnetism;
        private readonly List<WindResolution> _windResults = new List<WindResolution>();
        private readonly List<WindMotion> _windMotions = new List<WindMotion>();
        private readonly List<MagneticResolution> _results = new List<MagneticResolution>();
        private readonly List<MagneticMotion> _motions = new List<MagneticMotion>();
        private readonly HashSet<int> _available = new HashSet<int> { 1, 2 };
        private ulong _sequence;
        private int _accessEvents;
        private static MagnetismSettings MagneticSettings => new MagnetismSettings(10, 8, 300, 450, 6, 2, .65f, 6);
        private static WindSettings WindSettingsFor(float acceleration = 8)
            => new WindSettings(10, 80, acceleration, 3, 4, 16, 6, 1, 2, "<Keyboard>/5");
        [SetUp]
        public void SetUp()
        {
            _sequence = 0; _accessEvents = 0;
            _wind = new WindRules(WindSettingsFor());
            _wind.SetPlayerGeneration(1, 1); _wind.SetPlayerGeneration(2, 1);
            _magnetism = new MagnetismRules(MagneticSettings, windCapture: new WindCaptureSettings(4, 1), latchAccess: true);
            _magnetism.AccessValidated += _ => ++_accessEvents;
        }
        private static WindCommand Current(int player = 1, int target = 1, Vector3? direction = null)
            => new WindCommand(player, 1, 1, 1, target, 1, direction ?? Vector3.right);
        private void WindStep(ulong tick, params WindCommand[] commands)
            => Assert.That(_wind.Step(tick, .02f, commands, new[] {
                new WindBodySample(1, 1, Vector3.zero, 25), new WindBodySample(2, 1, Vector3.zero, 25) },
                _windResults, _windMotions), Is.True);
        private WindCaptureSample Witness(ulong tick, int target = 1, ulong generation = 1)
            => _wind.TryGetAcceleration(target, generation, tick, out var acceleration)
                ? new WindCaptureSample(new EntityId((ulong)target), generation, tick, acceleration) : default;
        private MagneticBodySample Piece(WindCaptureSample wind, float speed = 1, Vector3? position = null,
            int id = 1, ulong generation = 1)
            => new MagneticBodySample(id, position ?? Vector3.left * .1f, Vector3.right * speed, 25,
                entity: new EntityId((ulong)id), generation: generation, wind: wind);
        private void Command(ulong tick, MagneticAction action = MagneticAction.Charge, MagneticPolarity sign = MagneticPolarity.Negative)
            => _magnetism.ResolveBatch(tick, new[] { new MagneticCommand(1, ++_sequence, 1, action, sign) }, _available, _results);
        private void Step(ulong tick, MagneticBodySample piece, ISet<int> candidates = null)
            => Assert.That(_magnetism.Step(tick, .02f, new[] { piece }, Vector3.zero, MagneticPolarity.Positive, _motions, candidates), Is.True);

        [TestCase(4f, 1f, true)] [TestCase(3.999f, 1f, false)] [TestCase(4f, .999f, false)]
        [TestCase(8f, -1f, false)] [TestCase(8f, 0f, false)]
        public void CaptureUsesInclusiveAccelerationAndApproachThresholdsBeforeMagneticIntegration(float acceleration, float speed, bool captures)
        {
            _wind = new WindRules(WindSettingsFor(acceleration)); _wind.SetPlayerGeneration(1, 1);
            WindStep(1, Current()); Command(1);
            Step(1, Piece(Witness(1), speed));
            Assert.That(_magnetism.State.LatchedBody != 0, Is.EqualTo(captures));
            Assert.That(_magnetism.CaptureRejectedForWind, Is.EqualTo(!captures));
        }

        [TestCase(150ul, true)] [TestCase(151ul, false)] [TestCase(152ul, false)]
        public void LastActiveStepQualifiesButExclusiveEndTickDoesNot(ulong tick, bool captures)
        {
            WindStep(1, Current()); WindStep(tick); Command(tick);
            Step(tick, Piece(Witness(tick)));
            Assert.That(_magnetism.State.AccessEnabled, Is.EqualTo(captures));
        }

        [Test]
        public void CaptureConsultsWindBeforeCancellationAndThenRetainsItsMilestone()
        {
            WindStep(1, Current()); Command(1);
            bool sawCurrentAtValidation = false;
            _magnetism.AccessValidated += tick => sawCurrentAtValidation = _wind.TryGetAcceleration(1, 1, tick, out _);
            Step(1, Piece(Witness(1)));
            _wind.CancelBody(1); // ApplyMotion invalida la corriente después de la regla de captura.
            Assert.That(sawCurrentAtValidation, Is.True);
            Assert.That(_wind.TryGetAcceleration(1, 1, 1, out _), Is.False);
            Step(2, Piece(default, speed: 0));
            Assert.That(_magnetism.State.LatchedBody, Is.EqualTo(1));
            Assert.That(_magnetism.State.AccessEnabled, Is.True);
            Assert.That(_accessEvents, Is.EqualTo(1));
        }

        [TestCase(false)] [TestCase(true)]
        public void OppositeCurrentOrCancelledResultantDoesNotQualify(bool opposingPair)
        {
            if (opposingPair) WindStep(1, Current(), Current(2, direction: Vector3.left));
            else WindStep(1, Current(direction: Vector3.left));
            Command(1); Step(1, Piece(Witness(1)));
            Assert.That(_magnetism.State.MechanismActive, Is.False);
        }

        [Test]
        public void SumAndClampMatchWindIntegrationAndUseFullPieceToReceiverProjection()
        {
            WindStep(1, Current(), Current(2, direction: Vector3.forward));
            Assert.That(_wind.TryGetAcceleration(1, 1, 1, out var acceleration), Is.True);
            Assert.That(acceleration, Is.EqualTo(_windMotions[0].Acceleration));
            Command(1);
            Step(1, Piece(Witness(1), position: new Vector3(-.1f, -.6f, 0)));
            Assert.That(_magnetism.State.LatchedBody, Is.Zero); // La proyección horizontal sola no es suficiente.
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void CancelledCurrentWrongPieceWrongGenerationOrPreviousStepCannotQualify(int mismatch)
        {
            WindStep(1, Current(target: mismatch == 1 ? 2 : 1));
            var witness = Witness(1, mismatch == 1 ? 2 : 1);
            if (mismatch == 0) { _wind.CancelBody(1); witness = Witness(1); }
            ulong tick = mismatch == 3 ? 2ul : 1ul;
            Command(tick);
            Step(tick, Piece(witness, generation: mismatch == 2 ? 2ul : 1ul));
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
        }

        [Test]
        public void WindGenerationAndStepQueryAreStrictEvenBeforeCleanup()
        {
            WindStep(1, Current());
            Assert.That(_wind.TryGetAcceleration(1, 2, 1, out _), Is.False);
            Assert.That(_wind.TryGetAcceleration(1, 1, 2, out _), Is.False);
            Assert.That(_wind.TryGetAcceleration(2, 1, 1, out _), Is.False);
        }

        [Test]
        public void CaptureQueryUsesTheSameClampedResultantAsVelocityIntegration()
        {
            _wind = new WindRules(WindSettingsFor(12));
            _wind.SetPlayerGeneration(1, 1); _wind.SetPlayerGeneration(2, 1);
            WindStep(1, Current(), Current(2));
            Assert.That(_wind.TryGetAcceleration(1, 1, 1, out var acceleration), Is.True);
            Assert.That(acceleration, Is.EqualTo(Vector3.right * 16));
            Assert.That(_windMotions[0].Acceleration, Is.EqualTo(acceleration));
        }

        [TestCase(MagneticPolarity.Positive)] [TestCase(MagneticPolarity.None)]
        public void WindCannotReplaceOppositeCharge(MagneticPolarity sign)
        {
            WindStep(1, Current());
            if (sign != MagneticPolarity.None) Command(1, sign: sign);
            Step(1, Piece(Witness(1)));
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
        }

        [TestCase(.651f, 1f)] [TestCase(.1f, 6.001f)]
        public void WindDoesNotBypassCaptureRadiusOrSpeed(float distance, float speed)
        {
            WindStep(1, Current()); Command(1);
            Step(1, Piece(Witness(1), speed, Vector3.left * distance));
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
        }

        [Test]
        public void SafetyOpenOrOccupiedDockDoesNotEmitAccess()
        {
            WindStep(1, Current()); Command(1);
            Step(1, Piece(Witness(1)), new HashSet<int>());
            Assert.That(_accessEvents, Is.Zero);
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
        }

        [Test]
        public void BackspaceWinsOverChargeAndCurrentOnTheSameStep()
        {
            WindStep(1, Current());
            _wind.CancelBody(1); // Retorno/cancelación antes de viento y magnetismo.
            _magnetism.ResolveBatch(1, new[] {
                new MagneticCommand(1, 1, 1, MagneticAction.Charge, MagneticPolarity.Negative),
                new MagneticCommand(2, 1, 0, MagneticAction.Reset) }, _available, _results);
            Step(1, Piece(Witness(1)));
            Assert.That(_results[0].Reason, Is.EqualTo(MagneticReason.ResetInProgress));
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
            Assert.That(_accessEvents, Is.Zero);
        }

        [TestCase(MagneticAction.Remove)] [TestCase(MagneticAction.Charge)] [TestCase(MagneticAction.Reset)]
        public void ValidAccessSurvivesRemovalSignChangeBackspaceAndLossOfPiece(MagneticAction action)
        {
            WindStep(1, Current()); Command(1); Step(1, Piece(Witness(1)));
            Command(2, action, MagneticPolarity.Positive);
            Assert.That(_magnetism.State.LatchedBody, Is.Zero);
            Assert.That(_magnetism.State.AccessEnabled, Is.True);
            Assert.That(_magnetism.State.MechanismActive, Is.True);
            _magnetism.Forget(1);
            Step(2, Piece(default));
            Assert.That(_magnetism.State.MechanismActive, Is.True);
            Assert.That(_accessEvents, Is.EqualTo(1));
            _magnetism.ResetMission();
            Assert.That(_magnetism.State.MechanismActive, Is.False);
        }

        [Test]
        public void AccessHasOneWriterPerEpochAndFullRestartAllowsOneNewValidation()
        {
            var id = new ObjectiveId(1); var source = new ObjectiveSourceId(1);
            var mission = new MissionObjectives(new[] { new MissionMilestone(id, "Acceso habilitado", source) });
            ulong epoch = 1;
            _magnetism.AccessValidated += tick => mission.TryValidate(new ValidatedMilestone(id, source, epoch, tick));
            WindStep(1, Current()); Command(1); Step(1, Piece(Witness(1)));
            Assert.That(mission.Snapshot.First.IsActivated, Is.True);
            Command(2, MagneticAction.Reset);
            Command(3); WindStep(3); Step(3, Piece(Witness(3)));
            Assert.That(_accessEvents, Is.EqualTo(1));
            _magnetism.ResetMission(); mission.ResetCollection(++epoch);
            Command(4); WindStep(4); Step(4, Piece(Witness(4)));
            Assert.That(mission.Snapshot.First.IsActivated, Is.True);
            Assert.That(_accessEvents, Is.EqualTo(2));
        }

        [Test]
        public void WindFlagOffPreservesOriginalCaptureAndNonLatchingGate()
        {
            _magnetism = new MagnetismRules(MagneticSettings);
            Command(1); Step(1, Piece(default, speed: 0));
            Assert.That(_magnetism.State.LatchedBody, Is.EqualTo(1));
            Command(2, MagneticAction.Remove);
            Assert.That(_magnetism.State.MechanismActive, Is.False);
            Assert.That(_magnetism.State.AccessEnabled, Is.False);
        }

        [TestCase(0f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void WindCaptureThresholdsRejectInvalidData(float value)
        {
            Assert.Throws<ArgumentException>(() => new WindCaptureSettings(value, 1));
            Assert.Throws<ArgumentException>(() => new WindCaptureSettings(4, value));
        }

        [Test]
        public void IncompatibleCaptureOptionsFailBeforeSimulation()
        {
            Assert.Throws<ArgumentException>(() => new MagnetismRules(MagneticSettings, true, new WindCaptureSettings(4, 1)));
            Assert.Throws<ArgumentException>(() => new MagnetismRules(MagneticSettings, latchAccess: true));
            Assert.Throws<ArgumentException>(() => new MagnetismRules(MagneticSettings, windCapture: default(WindCaptureSettings)));
        }

        [Test]
        public void WindRejectionHasApprovedHudMessage()
            => Assert.That(MagnetismHudView.Message(MagneticReason.CaptureRequiresWind), Is.EqualTo("Impulsa la pieza con Viento"));
    }
}
