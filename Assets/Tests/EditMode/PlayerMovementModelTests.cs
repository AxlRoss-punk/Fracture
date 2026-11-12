using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerMovementModelTests
    {
        private PlayerMovementData _data;
        private PlayerMovementModel _model;
        private static SimulationStep Step => new SimulationStep(0, 0.02f, 0d);

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<PlayerMovementData>();
            _model = new PlayerMovementModel(_data);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        private static PlayerInputFrame Frame(Vector2 move = default, bool sprint = false,
            bool jump = false, ulong sequence = 0, float yaw = 0f)
            => new PlayerInputFrame(move, yaw, 0f, sprint, jump, sequence);

        [TestCase(false)]
        [TestCase(true)]
        public void AcceleratesToConfiguredSpeedWithoutDiagonalBoost(bool sprint)
        {
            var input = Frame(Vector2.one, sprint);
            _model.Simulate(input, Step, true);
            Assert.That(_model.HorizontalVelocity.magnitude,
                Is.EqualTo(_data.Acceleration * Step.DeltaTime).Within(0.0001f));
            for (int i = 0; i < 100; i++)
                _model.Simulate(input, Step, true);
            Assert.That(_model.HorizontalVelocity.magnitude,
                Is.EqualTo(sprint ? _data.SprintSpeed : _data.WalkSpeed).Within(0.0001f));
        }

        [Test]
        public void SprintReleaseReturnsToWalkAndNoInputStops()
        {
            for (int i = 0; i < 100; i++) _model.Simulate(Frame(Vector2.up, true), Step, true);
            for (int i = 0; i < 100; i++) _model.Simulate(Frame(Vector2.up), Step, true);
            Assert.That(_model.HorizontalVelocity.magnitude, Is.EqualTo(_data.WalkSpeed).Within(0.0001f));
            for (int i = 0; i < 100; i++) _model.Simulate(Frame(), Step, true);
            Assert.That(_model.HorizontalVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void MovementUsesFrameYaw()
        {
            for (int i = 0; i < 100; i++) _model.Simulate(Frame(Vector2.up, yaw: 90f), Step, true);
            Assert.That(_model.HorizontalVelocity.x, Is.EqualTo(_data.WalkSpeed).Within(0.0001f));
            Assert.That(_model.HorizontalVelocity.z, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void JumpLaunchesOnlyOncePerSequenceAndRejectsOlderEdges()
        {
            var jump = Frame(jump: true, sequence: 2);
            _model.Simulate(jump, Step, true);
            Assert.That(_model.VerticalVelocity,
                Is.EqualTo(Mathf.Sqrt(-2f * _data.Gravity * _data.JumpHeight)
                    + _data.Gravity * Step.DeltaTime).Within(0.0001f));
            Assert.That(_model.IsGrounded, Is.False);
            Land();
            _model.Simulate(jump, Step, true);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
            _model.Simulate(Frame(jump: true, sequence: 1), Step, true);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
            _model.Simulate(Frame(jump: true, sequence: 3), Step, true);
            Assert.That(_model.VerticalVelocity, Is.GreaterThan(0f));
        }

        [Test]
        public void AirborneEdgeIsConsumedAndHoldingDoesNotJumpOnLanding()
        {
            var jump = Frame(jump: true, sequence: 1);
            _model.Simulate(jump, Step, false);
            Assert.That(_model.VerticalVelocity, Is.EqualTo(_data.Gravity * Step.DeltaTime));
            _model.ResolveCollisions(true, false);
            _model.Simulate(jump, Step, true);
            Assert.That(_model.IsGrounded, Is.True);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
            _model.Simulate(Frame(), Step, true);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
        }

        [Test]
        public void NewEdgeDuringAscentCannotDoubleJumpOrWaitForLanding()
        {
            _model.Simulate(Frame(jump: true, sequence: 1), Step, true);
            float initialVelocity = _model.VerticalVelocity;
            // Incluso si el contacto del paso anterior aún indica suelo, no relanza.
            _model.Simulate(Frame(jump: true, sequence: 2), Step, true);
            Assert.That(_model.VerticalVelocity,
                Is.EqualTo(initialVelocity + _data.Gravity * Step.DeltaTime).Within(0.0001f));
            Land();
            _model.Simulate(Frame(jump: true, sequence: 2), Step, true);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
        }

        [TestCase(0.01f)]
        [TestCase(0.02f)]
        public void JumpReachesConfiguredHeight(float deltaTime)
        {
            var step = new SimulationStep(0, deltaTime, 0d);
            float height = _model.Simulate(Frame(jump: true, sequence: 1), step, true).y;
            float apex = height;
            for (int i = 0; i < 100; i++)
            {
                height += _model.Simulate(Frame(), step, false).y;
                apex = Mathf.Max(apex, height);
            }
            Assert.That(apex, Is.EqualTo(_data.JumpHeight).Within(0.002f));
        }

        [Test]
        public void GravityIntegratesDisplacementAndGroundStopsFall()
        {
            float height = 0f;
            for (int i = 0; i < 50; i++) height += _model.Simulate(Frame(), Step, false).y;
            Assert.That(_model.VerticalVelocity, Is.EqualTo(_data.Gravity).Within(0.0001f));
            Assert.That(height, Is.EqualTo(0.5f * _data.Gravity).Within(0.0001f));
            _model.ResolveCollisions(true, false);
            Assert.That(_model.IsGrounded, Is.True);
            Assert.That(_model.VerticalVelocity, Is.EqualTo(_data.GroundStickSpeed));
        }

        [Test]
        public void CeilingStopsAscentAndNextStepFalls()
        {
            _model.Simulate(Frame(jump: true, sequence: 1), Step, true);
            _model.ResolveCollisions(false, true);
            Assert.That(_model.VerticalVelocity, Is.Zero);
            _model.Simulate(Frame(), Step, false);
            Assert.That(_model.VerticalVelocity, Is.LessThan(0f));
        }

        [TestCase(100000f, -85f)]
        [TestCase(-100000f, 85f)]
        public void LookClampsPitchAndWrapsYaw(float deltaY, float expectedPitch)
        {
            Vector2 orientation = PlayerMovementModel.ApplyLook(new Vector2(359f, 0f),
                new Vector2(20f, deltaY), _data);
            Assert.That(orientation.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(orientation.y, Is.EqualTo(expectedPitch));
        }

        [Test]
        public void LookSensitivityDoesNotDependOnRenderFrameCount()
        {
            Vector2 split = Vector2.zero;
            for (int i = 0; i < 10; i++)
                split = PlayerMovementModel.ApplyLook(split, new Vector2(3f, -2f), _data);
            Vector2 once = PlayerMovementModel.ApplyLook(Vector2.zero, new Vector2(30f, -20f), _data);
            Assert.That(split.x, Is.EqualTo(once.x).Within(0.0001f));
            Assert.That(split.y, Is.EqualTo(once.y).Within(0.0001f));
        }

        private void Land()
        {
            for (int i = 0; i < 100; i++) _model.Simulate(Frame(), Step, false);
            _model.ResolveCollisions(true, false);
        }

        [TestCase(1f / 30f), TestCase(1f / 60f), TestCase(1f / 120f)]
        public void SharedNetworkIntegrationMatchesOfflineAndCanReplayFromSavedVelocity(float dt)
        {
            Vector3 velocity = Vector3.zero;
            var step = new SimulationStep(0, dt, 0d);
            for (int i = 0; i < 120; ++i)
            {
                bool grounded = i < 30;
                bool jump = i == 30;
                var frame = Frame(i < 80 ? Vector2.one : Vector2.zero, i < 60, jump, jump ? 1UL : 0UL, 70f);
                Vector3 saved = velocity;
                Vector3 delta = PlayerMovementModel.Integrate(_data, frame.Move, frame.Yaw, frame.SprintHeld,
                    jump, dt, grounded, ref velocity);
                Vector3 replayVelocity = saved;
                Vector3 replay = PlayerMovementModel.Integrate(_data, frame.Move, frame.Yaw, frame.SprintHeld,
                    jump, dt, grounded, ref replayVelocity);
                Assert.That(replay, Is.EqualTo(delta));
                Assert.That(replayVelocity, Is.EqualTo(velocity));
                Assert.That(_model.Simulate(frame, step, grounded), Is.EqualTo(delta));
                Assert.That(_model.VerticalVelocity, Is.EqualTo(velocity.y));
            }
        }
    }
}
