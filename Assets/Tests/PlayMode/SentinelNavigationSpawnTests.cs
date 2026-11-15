using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Fracture.Tests.PlayMode
{
    public sealed class SentinelNavigationSpawnTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const int RegistrationFrames = 10;
        private static readonly Vector3 Origin = new Vector3(2000, 0, 2000);
        private GameObject _root;
        private SentinelData _data;
        private NavMeshData _mesh;
        private NavMeshDataInstance _meshInstance;
        private int _agentType;

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, PrivateInstance).SetValue(target, value);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _root = new GameObject("Aparición Centinela");
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Set(_data, "_occluderMask", (LayerMask)1);
            Assert.That(NavMesh.GetSettingsCount(), Is.GreaterThan(0));
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            _agentType = settings.agentTypeID;
            var sources = new List<NavMeshBuildSource>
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
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Retirar primero los agentes; solo se elimina la malla de esta prueba, nunca las de otras escenas.
            if (_root)
            {
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            yield return null;
            if (_meshInstance.valid) _meshInstance.Remove();
            if (_mesh) Object.Destroy(_mesh);
            if (_data) Object.Destroy(_data);
            yield return null;
        }

        private SentinelController CreateAtProviderOrigin(bool proxy = false)
        {
            var go = new GameObject("Instancia activa del proveedor");
            go.SetActive(false);
            go.transform.SetParent(_root.transform);
            go.transform.position = Origin;
            go.AddComponent<Rigidbody>().isKinematic = true;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = _agentType;
            agent.enabled = !proxy;
            var controller = go.AddComponent<SentinelController>();
            controller.enabled = !proxy;
            var point = new GameObject("Destino");
            point.transform.SetParent(_root.transform);
            point.transform.position = Origin + new Vector3(20, 0, 25);
            Set(controller, "_data", _data);
            Set(controller, "_entityId", 1000UL);
            Set(controller, "_patrolPoints", new[] { point.transform });
            // Awake crea el cerebro con objetivos válidos, igual que el prefab de red.
            var target = new GameObject("Objetivo lejano");
            target.transform.SetParent(_root.transform);
            target.transform.position = Origin + new Vector3(-35, 0, -25);
            Set(controller, "_targets", new[] { target.transform });
            // PlayMode ejecuta Awake automáticamente, una sola vez y con la configuración preparada.
            go.SetActive(true);
            return controller;
        }

        private static IEnumerator WaitForAgentAtProviderOrigin(SentinelController controller)
        {
            var agent = controller.GetComponent<NavMeshAgent>();
            // Un frame como mínimo para el registro nativo, con límite para no bloquear la suite si falla.
            for (int frame = 0; frame < RegistrationFrames; ++frame)
            {
                yield return null;
                if (agent.isOnNavMesh) break;
            }
            Assert.That(controller.isActiveAndEnabled, Is.True, "Awake debe aceptar la configuración.");
            Assert.That(agent.isOnNavMesh, Is.True, "El agente debe registrarse en el NavMesh de la prueba.");
            Assert.That(agent.Warp(Origin), Is.True);
        }

        // Casos separados: UnityTest no admite TestCase con argumentos escalares.
        [UnityTest]
        public IEnumerator LaboratorySpawnAndRecreationWithAgentPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(-7.5f, -4.6f, false);

        [UnityTest]
        public IEnumerator LaboratorySpawnAndRecreationWithExternalPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(-7.5f, -4.6f, true);

        [UnityTest]
        public IEnumerator N1FirstSpawnAndRecreationWithAgentPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(0f, 28f, false);

        [UnityTest]
        public IEnumerator N1FirstSpawnAndRecreationWithExternalPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(0f, 28f, true);

        [UnityTest]
        public IEnumerator N1SecondSpawnAndRecreationWithAgentPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(-6f, 47f, false);

        [UnityTest]
        public IEnumerator N1SecondSpawnAndRecreationWithExternalPresentation()
            => SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(-6f, 47f, true);

        private IEnumerator SpawnAndRecreationSynchronizeAgentBodyAndRecoveryPose(float x, float z, bool externalPresentation)
        {
            Pose spawn = new Pose(Origin + new Vector3(x, 0, z), Quaternion.Euler(0, 49, 0));
            for (int appearance = 0; appearance < 2; ++appearance)
            {
                SentinelController controller = CreateAtProviderOrigin();
                yield return WaitForAgentAtProviderOrigin(controller);
                var agent = controller.GetComponent<NavMeshAgent>();
                var body = controller.GetComponent<Rigidbody>();
                // En PlayMode updatePosition=true sigue al Transform y no reproduce el desfase de Fusion.
                // Desacoplar como en el host fuerza el estado previo; InitializeNavigation debe corregirlo
                // y establecer después la modalidad de presentación solicitada en ambos casos.
                agent.updatePosition = false;
                Vector3 providerPosition = agent.nextPosition;
                body.position = spawn.position;
                body.rotation = spawn.rotation;
                controller.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                Assert.That(Vector3.Distance(agent.nextPosition, providerPosition), Is.LessThan(0.001f),
                    "Recolocar el cuerpo y el Transform debe conservar la posición interna del proveedor.");
                Assert.That(Vector3.Distance(agent.nextPosition, spawn.position), Is.GreaterThan(1f),
                    "La prueba debe reproducir una posición interna distinta antes de corregirla.");
                Assert.That(controller.InitializeNavigation(spawn, externalPresentation), Is.True);
                Assert.That(agent.updatePosition, Is.EqualTo(!externalPresentation));
                Assert.That(agent.updateRotation, Is.EqualTo(!externalPresentation));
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
                Object.Destroy(controller.gameObject);
                yield return null; // La recreación ocurre después de destruir realmente la instancia anterior.
                Assert.That(controller == null, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator OneInterpolatedFrameCannotRewindAgent()
            => InterpolatedFramesCannotRewindAgentAndNextTickUsesItsFullDisplacement(1);

        [UnityTest]
        public IEnumerator ManyInterpolatedFramesCannotRewindAgent()
            => InterpolatedFramesCannotRewindAgentAndNextTickUsesItsFullDisplacement(120);

        private IEnumerator InterpolatedFramesCannotRewindAgentAndNextTickUsesItsFullDisplacement(int renderCount)
        {
            SentinelController controller = CreateAtProviderOrigin();
            yield return WaitForAgentAtProviderOrigin(controller);
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity), true), Is.True);
            NavMeshAgent agent = controller.GetComponent<NavMeshAgent>();
            Rigidbody body = controller.GetComponent<Rigidbody>();
            // Aísla el desplazamiento manual de la navegación automática entre frames; Simulate reanuda la patrulla.
            agent.isStopped = true;
            agent.Move(Vector3.right);
            Vector3 simulated = agent.nextPosition;
            Assert.That(Vector3.Distance(simulated, Origin), Is.GreaterThan(0.5f));
            for (int i = 0; i < renderCount; ++i)
            {
                controller.transform.position = Origin;
                UnityEngine.Physics.SyncTransforms();
                yield return null;
                Assert.That(Vector3.Distance(agent.nextPosition, simulated), Is.LessThan(0.001f),
                    "La presentación no debe rebobinar la posición interna en ningún frame.");
            }
            controller.Simulate(new SimulationStep(1, 1f / 64, 1d / 64));
            Assert.That(Vector3.Distance(controller.transform.position, simulated), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(body.position, simulated), Is.LessThan(0.001f));
            Assert.That(agent.speed, Is.EqualTo(_data.PatrolSpeed), "No multiplicar la velocidad por delta ni por FPS.");
            Assert.That(agent.isStopped, Is.False);
        }

        [UnityTest]
        public IEnumerator ManipulationTakesCurrentAgentPoseAndRecoveryKeepsItIndependentOfPresentation()
        {
            SentinelController controller = CreateAtProviderOrigin();
            yield return WaitForAgentAtProviderOrigin(controller);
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
            Assert.That(agent.isOnNavMesh, Is.True);
            Assert.That(agent.updatePosition, Is.False);
            Assert.That(body.isKinematic, Is.True);
            simulated = agent.nextPosition;
            controller.transform.position = Origin;
            controller.Simulate(new SimulationStep(3, 0.02f, 0.06));
            Assert.That(Vector3.Distance(body.position, simulated), Is.LessThan(0.001f));
        }

        [UnityTest]
        public IEnumerator ExternalPresentationCannotSteerNavigationOrItsManipulationHandoff()
        {
            SentinelController controller = CreateAtProviderOrigin();
            yield return WaitForAgentAtProviderOrigin(controller);
            Quaternion south = Quaternion.Euler(0, 180, 0);
            Assert.That(controller.InitializeNavigation(new Pose(Origin, south), true), Is.True);
            var agent = controller.GetComponent<NavMeshAgent>();
            var body = controller.GetComponent<Rigidbody>();
            agent.isStopped = true;
            // Reproduce el giro observado en Host, con un escritor de presentación entre pasos.
            controller.transform.rotation = Quaternion.Euler(0, 124, 0);
            controller.Simulate(new SimulationStep(1, 1f / 64, 1d / 64));
            Assert.That(Quaternion.Angle(body.rotation, south), Is.LessThanOrEqualTo(agent.angularSpeed / 64 + 0.01f));
            Quaternion simulated = body.rotation;
            for (int i = 0; i < 10; ++i)
            {
                controller.transform.rotation = Quaternion.Euler(0, 124, 0);
                yield return null;
            }
            Vector3 navigable = agent.nextPosition;
            Assert.That(controller.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            Assert.That(Quaternion.Angle(body.rotation, simulated), Is.LessThan(0.01f),
                "Ceder a PhysX restaura el giro simulado sin avanzar otro tick ni leer presentación.");
            Quaternion recovered = Quaternion.Euler(0, 90, 0);
            typeof(SentinelController).GetMethod("ResumeNavigation", PrivateInstance).Invoke(controller,
                new object[] { navigable, recovered, new SimulationStep(2, 1f / 64, 2d / 64) });
            Assert.That(agent.enabled, Is.True);
            controller.transform.rotation = Quaternion.Euler(0, 124, 0);
            Assert.That(controller.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            Assert.That(Quaternion.Angle(body.rotation, recovered), Is.LessThan(0.01f),
                "Recuperar navegación debe empezar desde el giro físico recuperado.");
        }

        [UnityTest]
        public IEnumerator InitializationCannotTeleportARunningOrManipulatedSentinel()
        {
            SentinelController controller = CreateAtProviderOrigin();
            yield return WaitForAgentAtProviderOrigin(controller);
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

        [UnityTest]
        public IEnumerator DisabledProxyCannotBeWarpedToInitialPose()
        {
            SentinelController controller = CreateAtProviderOrigin(proxy: true);
            Vector3 replicated = Origin + Vector3.right * 10;
            controller.transform.position = replicated;
            yield return null; // El proxy nunca se registra ni llama al ayudante que hace Warp.
            Assert.That(controller.InitializeNavigation(new Pose(Origin, Quaternion.identity)), Is.False);
            Assert.That(controller.transform.position, Is.EqualTo(replicated));
            Assert.That(controller.GetComponent<NavMeshAgent>().enabled, Is.False);
        }
    }
}
