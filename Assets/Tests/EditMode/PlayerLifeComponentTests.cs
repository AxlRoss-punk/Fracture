using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerLifeComponentTests
    {
        private static readonly Vector3 Origin = new Vector3(2345, 4567, 7890);
        private GameObject _root;
        private PlayerMovementData _movement;
        private PlayerLifeData _life;

        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Prueba de cápsula y reaparición");
            _root.transform.position = Origin;
            _movement = ScriptableObject.CreateInstance<PlayerMovementData>();
            _life = ScriptableObject.CreateInstance<PlayerLifeData>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_movement);
            Object.DestroyImmediate(_life);
            UnityEngine.Physics.SyncTransforms();
        }

        private GameObject Child(string name, Vector3 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            go.transform.position = Origin + offset;
            return go;
        }

        [Test]
        public void DefaultsMatchApprovedBalanceWithoutChangingAsset()
        {
            Assert.That(_life.IsValid, Is.True);
            Assert.That(_life.DownedDuration, Is.EqualTo(1.5f));
            Assert.That(_life.GraceDuration, Is.EqualTo(3f));
            Assert.That(_life.MinimumHeight, Is.EqualTo(-1));
            Assert.That(_life.CheckpointHold, Is.EqualTo(1.5f));
            Assert.That(_life.RestartHold, Is.EqualTo(4));
        }

        [TestCase("_downedDuration", -1f), TestCase("_graceDuration", float.NaN)]
        [TestCase("_minimumHeight", float.NegativeInfinity), TestCase("_checkpointHold", 0f)]
        [TestCase("_restartHold", 1.5f), TestCase("_restartHold", float.PositiveInfinity)]
        public void SerializedInvalidDataIsRejected(string field, float value)
        { MissionTestObjects.Set(_life, field, value); Assert.That(_life.IsValid, Is.False); }

        [Test]
        public void SafeRelocationClearsMotionPendingInputAndBothOrientations()
        {
            GameObject player = Child("Jugador", Vector3.zero);
            var motor = player.AddComponent<FpsMotor>();
            MissionTestObjects.Set(motor, "_movementData", _movement);
            Call(motor, "Awake");
            var input = player.AddComponent<PlayerInputReader>();
            MissionTestObjects.Set(input, "_producedJumps", 3UL);
            MissionTestObjects.Set(input, "_producedAbilities", 4UL);
            PlayerMovementModel model = (PlayerMovementModel)typeof(FpsMotor)
                .GetField("_model", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(motor);
            model.Simulate(new PlayerInputFrame(Vector2.up, 0, 0, false, true, 1), new SimulationStep(0, 0.02f, 0), true);
            Transform pivot = Child("Cámara", Vector3.up).transform;
            pivot.SetParent(player.transform);
            motor.Relocate(new Pose(Origin + Vector3.right * 5, Quaternion.Euler(0, 90, 0)), input, pivot);
            Assert.That(player.GetComponent<CharacterController>().enabled, Is.True);
            Assert.That(player.transform.position, Is.EqualTo(Origin + Vector3.right * 5));
            Assert.That(player.transform.eulerAngles.y, Is.EqualTo(90).Within(0.001));
            Assert.That(input.Orientation.x, Is.EqualTo(90).Within(0.001));
            Assert.That(input.Orientation.y, Is.Zero);
            Assert.That(pivot.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(model.HorizontalVelocity, Is.EqualTo(Vector3.zero));
            Assert.That(model.VerticalVelocity, Is.Zero);
            Assert.That(typeof(PlayerInputReader).GetField("_consumedJumps", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(input), Is.EqualTo(3UL));
            Assert.That(typeof(PlayerInputReader).GetField("_consumedAbilities", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(input), Is.EqualTo(4UL));
        }

        [Test]
        public void RelocationReacquiresSupportFromTheDestinationAndCanJumpAfterLanding()
        {
            FpsMotor motor = GroundedMotor(out CharacterController capsule, out PlayerMovementModel model);
            var input = motor.gameObject.AddComponent<PlayerInputReader>();
            Transform pivot = Child("Cámara", Vector3.zero).transform;
            motor.Relocate(new Pose(Origin + Vector3.up * 0.2f, Quaternion.identity), input, pivot);
            for (int i = 0; i < 50; ++i)
                motor.Simulate(default, new SimulationStep((ulong)i, 0.02f, i * 0.02d));
            Assert.That(capsule.isGrounded, Is.True);
            Assert.That(model.IsGrounded, Is.True);
            Assert.That(model.VerticalVelocity, Is.EqualTo(_movement.GroundStickSpeed));
            motor.Simulate(new PlayerInputFrame(Vector2.zero, 0, 0, false, true, 1),
                new SimulationStep(50, 0.02f, 1d));
            Assert.That(model.VerticalVelocity, Is.GreaterThan(0f));
        }

        [TestCase(false), TestCase(true)]
        public void RelocationIntoAirCannotReuseOldSupportOrJumpFromIt(bool jump)
        {
            FpsMotor motor = GroundedMotor(out CharacterController capsule, out PlayerMovementModel model);
            var input = motor.gameObject.AddComponent<PlayerInputReader>();
            Transform pivot = Child("Cámara", Vector3.zero).transform;
            Vector3 destination = Origin + new Vector3(20, 5, 0);
            motor.Relocate(new Pose(destination, Quaternion.identity), input, pivot);
            motor.Simulate(new PlayerInputFrame(Vector2.zero, 0, 0, false, jump, 1),
                new SimulationStep(0, 0.02f, 0d));
            Assert.That(model.VerticalVelocity, Is.EqualTo(_movement.Gravity * 0.02f).Within(0.00001f));
            Assert.That(capsule.isGrounded, Is.False);
            Assert.That(motor.transform.position.y - destination.y,
                Is.EqualTo(0.5f * _movement.Gravity * 0.02f * 0.02f).Within(0.001f));
            motor.Simulate(default, new SimulationStep(1, 0.02f, 0.02d));
            Assert.That(model.VerticalVelocity, Is.EqualTo(_movement.Gravity * 0.04f).Within(0.00001f));
        }

        private FpsMotor GroundedMotor(out CharacterController capsule, out PlayerMovementModel model)
        {
            var floor = Child("Suelo de origen", new Vector3(0, -0.5f, 0)).AddComponent<BoxCollider>();
            floor.size = new Vector3(10, 1, 10);
            GameObject player = Child("Jugador", Vector3.up * 0.1f);
            capsule = player.AddComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.center = Vector3.up * 0.9f;
            capsule.radius = 0.35f;
            var motor = player.AddComponent<FpsMotor>();
            MissionTestObjects.Set(motor, "_movementData", _movement);
            Call(motor, "Awake");
            UnityEngine.Physics.SyncTransforms();
            capsule.Move(Vector3.down);
            Assert.That(capsule.isGrounded, Is.True, "Preparación: contacto real antes de recolocar.");
            model = (PlayerMovementModel)typeof(FpsMotor)
                .GetField("_model", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(motor);
            return motor;
        }

        [Test]
        public void CapsulePoseIgnoresSelfAndTriggersButBlocksOtherSolidBodyAndAllowsFloorContact()
        {
            GameObject player = Child("Jugador", Vector3.zero);
            var capsule = player.AddComponent<CharacterController>();
            capsule.center = Vector3.up;
            capsule.height = 2;
            capsule.radius = 0.4f;
            var world = _root.AddComponent<CapsulePoseWorld>();
            MissionTestObjects.Set(world, "_player", capsule);
            var pose = new Pose(Origin, Quaternion.identity);
            var floor = Child("Suelo", new Vector3(0, -0.5f, 0)).AddComponent<BoxCollider>();
            floor.size = new Vector3(10, 1, 10);
            var blocker = Child("Ocupante", Vector3.up).AddComponent<BoxCollider>();
            blocker.isTrigger = true;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(world.IsPoseFree(new PlayerId(1), pose), Is.True);
            blocker.isTrigger = false;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(world.IsPoseFree(new PlayerId(1), pose), Is.False);
            blocker.transform.position = Origin + new Vector3(0.87f, 1, 0);
            UnityEngine.Physics.SyncTransforms();
            Assert.That(world.IsPoseFree(new PlayerId(1), pose), Is.False, "Una penetración menor que skinWidth también bloquea.");
            blocker.transform.position += Vector3.right * 5;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(world.IsPoseFree(new PlayerId(1), pose), Is.True);
            Assert.That(world.IsPoseFree(new PlayerId(2), pose), Is.False);
        }

        [Test]
        public void NeutralizationMovesRootAndInactiveChildCollidersToConfiguredLayer()
        {
            var data = ScriptableObject.CreateInstance<SentinelData>();
            try
            {
                MissionTestObjects.Set(data, "_occluderMask", (LayerMask)1);
                GameObject sentinel = Child("Centinela", Vector3.zero);
                var rootCollider = sentinel.AddComponent<CapsuleCollider>();
                GameObject child = Child("Collider hijo", Vector3.zero);
                child.transform.SetParent(sentinel.transform);
                var childCollider = child.AddComponent<BoxCollider>();
                child.SetActive(false);
                var controller = sentinel.AddComponent<SentinelController>();
                MissionTestObjects.Set(controller, "_data", data);
                MissionTestObjects.Set(controller, "_entityId", 1UL);
                MissionTestObjects.Set(controller, "_patrolPoints", new[] { _root.transform });
                Call(controller, "Awake");
                typeof(SentinelController).GetMethod("Neutralize", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(controller, new object[] { NeutralizationCause.Fall, default(EntityId), 1UL });
                Assert.That(controller.State, Is.EqualTo(SentinelState.Neutralized));
                Assert.That(rootCollider.gameObject.layer, Is.EqualTo(11));
                Assert.That(childCollider.gameObject.layer, Is.EqualTo(11));
                controller.ForgetTarget(_root.transform, new SimulationStep(2, 0.02f, 1));
                Assert.That(controller.State, Is.EqualTo(SentinelState.Neutralized));
            }
            finally { Object.DestroyImmediate(data); }
        }
    }
}
