using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelNavigationSpawnTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Vector3 Origin = new Vector3(2000, 0, 2000);
        private GameObject _root;
        private SentinelData _data;
        private NavMeshData _mesh;
        private NavMeshDataInstance _meshInstance;
        private int _agentType;

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, PrivateInstance).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Aparición Centinela");
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Set(_data, "_occluderMask", (LayerMask)1);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            _agentType = settings.agentTypeID;
            var sources = new System.Collections.Generic.List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(Origin + new Vector3(0, -0.1f, 20), Quaternion.identity, Vector3.one),
                    size = new Vector3(80, 0.2f, 100), area = 0
                }
            };
            _mesh = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(Origin + new Vector3(0, 1, 20), new Vector3(90, 8, 110)), Vector3.zero, Quaternion.identity);
            Assert.That(_mesh, Is.Not.Null);
            _meshInstance = NavMesh.AddNavMeshData(_mesh);
            Assert.That(_meshInstance.valid, Is.True);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root) Object.DestroyImmediate(_root);
            if (_meshInstance.valid) _meshInstance.Remove();
            if (_mesh) Object.DestroyImmediate(_mesh);
            if (_data) Object.DestroyImmediate(_data);
        }

        private SentinelController CreateAtProviderOrigin()
        {
            var go = new GameObject("Instancia activa del proveedor");
            go.SetActive(false);
            go.transform.SetParent(_root.transform);
            go.transform.position = Origin;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = _agentType;
            var controller = go.AddComponent<SentinelController>();
            var point = new GameObject("Destino");
            point.transform.SetParent(_root.transform);
            point.transform.position = Origin + new Vector3(20, 0, 25);
            Set(controller, "_data", _data);
            Set(controller, "_entityId", 1000UL);
            Set(controller, "_patrolPoints", new[] { point.transform });
            // Awake solo crea el cerebro con objetivos válidos (igual que el prefab de red, que los recibe del host).
            var target = new GameObject("Objetivo lejano");
            target.transform.SetParent(_root.transform);
            target.transform.position = Origin + new Vector3(-35, 0, -25);
            Set(controller, "_targets", new[] { target.transform });
            go.SetActive(true);
            // En EditMode no se presupone la ejecución automática de Awake del MonoBehaviour.
            typeof(SentinelController).GetMethod("Awake", PrivateInstance).Invoke(controller, null);
            Assert.That(agent.Warp(Origin), Is.True);
            return controller;
        }

        [TestCase(-7.5f, -4.6f, false), TestCase(-7.5f, -4.6f, true)] // Laboratorio.
        [TestCase(0f, 28f, false), TestCase(0f, 28f, true)]           // N1, S1.
        [TestCase(-6f, 47f, false), TestCase(-6f, 47f, true)]         // N1, S2.
        public void SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(float x, float z, bool externalPresentation)
        {
            Pose spawn = new Pose(Origin + new Vector3(x, 0, z), Quaternion.Euler(0, 49, 0));
            for (int appearance = 0; appearance < 2; ++appearance)
            {
                SentinelController controller = CreateAtProviderOrigin();
                var agent = controller.GetComponent<NavMeshAgent>();
                var body = controller.GetComponent<Rigidbody>();
                // Como Runner.Spawn: se mueve el Transform después de activar el prefab.
                controller.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                Assert.That(Vector3.Distance(agent.nextPosition, spawn.position), Is.GreaterThan(1f),
                    "La prueba debe reproducir una posición interna distinta antes de corregirla.");
                Assert.That(controller.InitializeNavigation(spawn, externalPresentation), Is.True);
                Assert.That(agent.updatePosition, Is.EqualTo(!externalPresentation));
                Assert.That(agent.isOnNavMesh, Is.True);
                Assert.That(Vector3.Distance(agent.nextPosition, spawn.position), Is.LessThan(0.2f));
                Assert.That(Vector3.Distance(body.position, agent.nextPosition), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(controller.transform.position, agent.nextPosition), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(body.rotation, spawn.rotation), Is.LessThan(0.01f));
                Assert.That((Vector3)typeof(SentinelController).GetField("_initialPosition", PrivateInstance).GetValue(controller),
                    Is.EqualTo(spawn.position), "También corrige el respaldo sin NetWorldLayout.");
                controller.Simulate(new SimulationStep(1, 1f / 64, 1d / 64));
                Assert.That(Vector3.Distance(agent.nextPosition, spawn.position), Is.LessThan(0.2f),
                    "El primer paso no recupera el origen interno anterior.");
                Object.DestroyImmediate(controller.gameObject);
            }
        }

        [TestCase(1), TestCase(120)]
        public void InterpolatedFramesCannotRewindAgentAndNextTickUsesItsFullDisplacement(int renderCount)
        {
            SentinelController controller = CreateAtProviderOrigin();
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity), true), Is.True);
            NavMeshAgent agent = controller.GetComponent<NavMeshAgent>();
            Rigidbody body = controller.GetComponent<Rigidbody>();
            // Avance interno nativo, independiente del Transform que interpola NetworkTransform.
            agent.Move(Vector3.right);
            Vector3 simulated = agent.nextPosition;
            Assert.That(Vector3.Distance(simulated, Origin), Is.GreaterThan(0.5f));
            for (int i = 0; i < renderCount; ++i)
            {
                controller.transform.position = Origin;
                UnityEngine.Physics.SyncTransforms();
            }
            Assert.That(Vector3.Distance(agent.nextPosition, simulated), Is.LessThan(0.001f));
            controller.Simulate(new SimulationStep(1, 1f / 64, 1d / 64));
            Assert.That(Vector3.Distance(controller.transform.position, simulated), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(body.position, simulated), Is.LessThan(0.001f));
            Assert.That(agent.speed, Is.EqualTo(_data.PatrolSpeed), "No multiplicar la velocidad por delta ni por FPS.");
            Assert.That(agent.isStopped, Is.False);
        }

        [Test]
        public void ManipulationTakesCurrentAgentPoseAndRecoveryKeepsItIndependentOfPresentation()
        {
            SentinelController controller = CreateAtProviderOrigin();
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity), true), Is.True);
            NavMeshAgent agent = controller.GetComponent<NavMeshAgent>();
            Rigidbody body = controller.GetComponent<Rigidbody>();
            agent.Move(Vector3.right);
            Vector3 simulated = agent.nextPosition;
            controller.transform.position = Origin;
            Assert.That(controller.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            Assert.That(Vector3.Distance(body.position, simulated), Is.LessThan(0.001f));
            Assert.That(agent.enabled, Is.False);
            Assert.That(body.isKinematic, Is.False);
            Vector3 physical = Origin + new Vector3(4, 1, 3);
            body.position = physical;
            controller.transform.position = physical;
            controller.Simulate(new SimulationStep(1, 0.02f, 0.02));
            Assert.That(body.position, Is.EqualTo(physical), "Durante la manipulación manda PhysX.");
            Vector3 recovery = simulated + Vector3.forward * 3;
            Assert.That(NavMesh.SamplePosition(recovery, out NavMeshHit hit, 1f, NavMesh.AllAreas), Is.True);
            typeof(SentinelController).GetMethod("ResumeNavigation", PrivateInstance).Invoke(controller,
                new object[] { hit.position, Quaternion.identity, new SimulationStep(2, 0.02f, 0.04) });
            Assert.That(agent.enabled, Is.True);
            Assert.That(agent.updatePosition, Is.False);
            Assert.That(body.isKinematic, Is.True);
            simulated = agent.nextPosition;
            controller.transform.position = Origin;
            controller.Simulate(new SimulationStep(3, 0.02f, 0.06));
            Assert.That(Vector3.Distance(body.position, simulated), Is.LessThan(0.001f));
        }

        [Test]
        public void InitializationCannotTeleportARunningOrManipulatedSentinel()
        {
            SentinelController controller = CreateAtProviderOrigin();
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity)), Is.True);
            controller.Simulate(new SimulationStep(1, 0.02f, 0.02));
            Pose other = new Pose(Origin + Vector3.forward * 30, Quaternion.identity);
            Vector3 previous = controller.transform.position;
            Assert.That(controller.InitializeNavigation(other), Is.False);
            Assert.That(controller.transform.position, Is.EqualTo(previous));
            Assert.That(controller.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            Assert.That(controller.InitializeNavigation(other), Is.False);
            Assert.That(controller.GetComponent<Rigidbody>().isKinematic, Is.False);
            Assert.That(controller.GetComponent<NavMeshAgent>().enabled, Is.False);
        }

        [Test]
        public void DisabledProxyCannotBeWarpedToInitialPose()
        {
            SentinelController controller = CreateAtProviderOrigin();
            controller.enabled = false;
            controller.GetComponent<NavMeshAgent>().enabled = false;
            Vector3 replicated = Origin + Vector3.right * 10;
            controller.transform.position = replicated;
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity)), Is.False);
            Assert.That(controller.transform.position, Is.EqualTo(replicated));
            Assert.That(controller.GetComponent<NavMeshAgent>().enabled, Is.False);
        }

        [TestCase(false), TestCase(true)]
        public void InstalledFusionInterpolatesKinematicHostEvenWithSharedInterpolationFlag(bool disableSharedInterpolation)
        {
            // Verifica el contrato del SDK instalado, sin crear un runner ni simular una conexión.
            System.Type sdk = System.Type.GetType("Fusion.NetworkTransform, Fusion.Runtime", true);
            Assembly assembly = sdk.Assembly;
            object mode = System.Enum.Parse(assembly.GetType("Fusion.SimulationModes", true), "Host");
            object topology = System.Enum.Parse(assembly.GetType("Fusion.Topologies", true), "ClientServer");
            object gameMode = System.Enum.Parse(assembly.GetType("Fusion.GameMode", true), "Host");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assert.That(sdk.GetMethod("CanInterpolateCheckModeAndDisabled", flags).Invoke(null,
                new[] { mode, (object)disableSharedInterpolation, topology, true, gameMode }), Is.True);
            Assert.That(sdk.GetMethod("CanInterpolateCheckForecastAndBody", flags).Invoke(null,
                new object[] { true, true, true, true }), Is.True);
        }
    }
}
