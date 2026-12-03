using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.QA;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelGateSceneTests
    {
        private static MonoBehaviour Gate()
        {
            var gates = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(b => b && b.GetType().FullName == "Fracture.Networking.FusionAdapter.SentinelGate").ToArray();
            Assert.That(gates.Length, Is.EqualTo(1), "Claude debe montar la barrera común de SalaB.");
            return gates[0];
        }

        private static T Reference<T>(Object component, string field) where T : Object
        {
            using var serialized = new SerializedObject(component);
            return (T)serialized.FindProperty(field).objectReferenceValue;
        }

        [Test, Category("Escena")]
        public void N1HasTheClosedCommonBarrierForSentinel1002AcrossTheWholeDoorway()
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var gate = Gate();
                using var serialized = new SerializedObject(gate);
                Assert.That(serialized.FindProperty("_sentinelEntityId").ulongValue, Is.EqualTo(1002UL));
                var sentinel = Reference<SentinelController>(gate, "_offlineSentinel");
                Assert.That(sentinel && sentinel.name == "Centinela_Z1" && sentinel.Id.Value == 1002, Is.True);
                Assert.That(gate.isActiveAndEnabled, Is.True, "La barrera vive en Entorno común, activo en ambos modos.");
                Assert.That((bool)gate.GetType().GetProperty("IsConfigured").GetValue(gate), Is.True);
                var exit = Reference<ExitGate>(gate, "_gate");
                Assert.That(exit.IsOpen, Is.False);
                var barrier = Reference<Collider>(exit, "_barrier");
                var nav = Reference<Behaviour>(exit, "_navigationBlocker") as NavMeshObstacle;
                Assert.That(barrier && barrier.enabled && barrier.gameObject.activeInHierarchy && !barrier.isTrigger, Is.True);
                Assert.That(barrier.attachedRigidbody, Is.Null, "Barrera estática, nunca un cuerpo replicado.");
                Assert.That(nav && nav.isActiveAndEnabled && nav.carving, Is.True, "El Centinela no atraviesa la puerta cerrada.");
                UnityEngine.Physics.SyncTransforms();
                Assert.That(barrier.bounds.min.x, Is.EqualTo(-6.8f).Within(.01f));
                Assert.That(barrier.bounds.max.x, Is.EqualTo(-6.6f).Within(.01f));
                Assert.That(barrier.bounds.min.z, Is.EqualTo(8).Within(.01f));
                Assert.That(barrier.bounds.max.z, Is.EqualTo(9.6f).Within(.01f));
                Assert.That(barrier.bounds.min.y, Is.EqualTo(0).Within(.01f));
                Assert.That(barrier.bounds.max.y, Is.EqualTo(4).Within(.01f));
                foreach (var query in Object.FindObjectsByType<RaycastInteractionWorld>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    using var port = new SerializedObject(query);
                    Assert.That(port.FindProperty("_occlusionMask").intValue & (1 << barrier.gameObject.layer), Is.Not.Zero,
                        "La barrera debe ocluir también E en ambas composiciones.");
                }
                int playerLayer = LayerMask.NameToLayer("Jugador");
                Assert.That(playerLayer, Is.GreaterThanOrEqualTo(0));
                Assert.That(UnityEngine.Physics.GetIgnoreLayerCollision(barrier.gameObject.layer, playerLayer), Is.False,
                    "No ignorar al jugador.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [Test, Category("Escena")]
        public void OfflineProjectionOpensOnlyWhileTheLocalSentinelIsNeutralizedAndAvailable()
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var gate = Gate();
                var sentinel = Reference<SentinelController>(gate, "_offlineSentinel");
                var exit = Reference<ExitGate>(gate, "_gate");
                for (Transform parent = sentinel.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                sentinel.enabled = true;
                var refresh = gate.GetType().GetMethod("Refresh");
                var neutralized = typeof(SentinelController).GetField("_neutralized", BindingFlags.Instance | BindingFlags.NonPublic);
                // Solo prueba la proyección local: esta escritura de test no valida impacto ni IA.
                neutralized.SetValue(sentinel, false); refresh.Invoke(gate, null);
                Assert.That(exit.IsOpen, Is.False);
                neutralized.SetValue(sentinel, true); refresh.Invoke(gate, null);
                Assert.That(exit.IsOpen, Is.True);
                Assert.That(Reference<Collider>(exit, "_barrier").enabled, Is.False);
                Assert.That(Reference<Behaviour>(exit, "_navigationBlocker").enabled, Is.False);
                sentinel.gameObject.SetActive(false); refresh.Invoke(gate, null);
                Assert.That(exit.IsOpen, Is.False, "No conservar la apertura durante la retirada.");
                sentinel.gameObject.SetActive(true);
                neutralized.SetValue(sentinel, false); refresh.Invoke(gate, null);
                Assert.That(exit.IsOpen, Is.False, "Un checkpoint/R restaurado vuelve a bloquear.");
                neutralized.SetValue(sentinel, true); refresh.Invoke(gate, null);
                Assert.That(exit.IsOpen, Is.True);
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(false, false), TestCase(true, false), TestCase(false, true), TestCase(true, true), Category("Escena")]
        public void DeclaredQaBypassRestoresOnDisposeOrRetirementWithoutNeutralizingTheSentinel(bool retire, bool continuous)
        {
            var scene = EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            IDisposable world = null;
            try
            {
                var gate = Gate();
                var sentinel = Reference<SentinelController>(gate, "_offlineSentinel");
                var exit = Reference<ExitGate>(gate, "_gate");
                for (Transform parent = sentinel.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                sentinel.enabled = true;
                var before = sentinel.State;
                Vector3 position = sentinel.transform.position;
                Quaternion rotation = sentinel.transform.rotation;
                var patrol = sentinel.CapturePatrolPoints();
                var brain = typeof(SentinelController).GetField("_brain", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(sentinel);
                var rows = new List<string>();
                Action<string, string, string, string, Vector3, string> emit = (kind, actor, target, state, position, detail)
                    => rows.Add(kind + ":" + state + ";" + detail);
                var type = Type.GetType("Fracture.QA.EquivalenceWorld, Assembly-CSharp", true);
                world = (IDisposable)Activator.CreateInstance(type, new object[] { emit });
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                type.GetField("_boundScene", fields).SetValue(world, scene);
                var source = new EquivalenceInputSequence("T1", continuous: continuous);
                source.RequireDevicePrologue();
                var bypass = type.GetMethod("BypassDeviceGate", fields);
                Assert.That((bool)bypass.Invoke(world, new object[] { source }), Is.True);
                Assert.That((bool)bypass.Invoke(world, new object[] { source }), Is.True);
                Assert.That(gate.enabled, Is.False);
                Assert.That(exit.IsOpen, Is.True);
                Assert.That(sentinel.State, Is.EqualTo(before), "Preparar no simula una neutralización.");
                Assert.That(sentinel.transform.position, Is.EqualTo(position));
                Assert.That(sentinel.transform.rotation, Is.EqualTo(rotation));
                Assert.That(rows.Count, Is.EqualTo(1), "El bypass se declara una vez por preparación/par.");
                StringAssert.Contains("device_gate_bypass:begin", rows[0]);
                StringAssert.Contains("validates_route=0;validates_neutralization=0", rows[0]);
                if (retire) type.GetMethod("Retire").Invoke(world, null);
                else world.Dispose();
                Assert.That(gate.enabled, Is.True);
                Assert.That(exit.IsOpen, Is.False);
                Assert.That(sentinel.State, Is.EqualTo(before));
                Assert.That(sentinel.transform.position, Is.EqualTo(position));
                Assert.That(sentinel.transform.rotation, Is.EqualTo(rotation));
                CollectionAssert.AreEqual(patrol, sentinel.CapturePatrolPoints());
                Assert.That(typeof(SentinelController).GetField("_brain", fields).GetValue(sentinel), Is.SameAs(brain),
                    "El bypass restaura la barrera, no sustituye la fase ni los temporizadores de la IA.");
                Assert.That(rows.Count, Is.EqualTo(2));
                StringAssert.Contains("device_gate_bypass:end", rows[1]);
                world.Dispose();
                Assert.That(rows.Count, Is.EqualTo(2), "Cerrar de nuevo no repite ni deja el bypass activo.");
            }
            finally
            {
                world?.Dispose();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [TestCase(false), TestCase(true), Category("Escena")]
        public void N1SynchronizationWindowIsOnTheNaturalS3PatrolAndBothWaitingPlayersAreHidden(bool continuous)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var gate = Gate();
                var sentinel = Reference<SentinelController>(gate, "_offlineSentinel");
                var patrol = sentinel.CapturePatrolPoints();
                var data = sentinel.Data;
                Assert.That(patrol.Length, Is.EqualTo(4));
                Assert.That(Reference<ExitGate>(gate, "_gate").IsOpen, Is.False);
                var targets = new[] { new GameObject("QA_espera_local").transform, new GameObject("QA_espera_peer").transform };
                UnityEngine.Physics.SyncTransforms();
                bool reachable = false, firstBoxReachable = false;
                for (int edge = 0; edge < patrol.Length; ++edge)
                {
                    Vector3 start = patrol[edge].position, end = patrol[(edge + 1) % patrol.Length].position;
                    Vector3 forward = (end - start).normalized;
                    for (int sample = 0; sample <= 100; ++sample)
                    {
                        Vector3 position = Vector3.Lerp(start, end, sample / 100f) + Vector3.up * .083334f;
                        reachable |= continuous ? EquivalenceContinuousRoute.C1DepartureWindow(position, forward,
                            forward * data.PatrolSpeed, SentinelState.Patrol)
                            : EquivalenceSequence.Z1Window(position, forward, forward * data.PatrolSpeed, SentinelState.Patrol);
                        firstBoxReachable |= EquivalenceSequence.FirstBoxWindow(position, forward,
                            forward * data.PatrolSpeed, SentinelState.Patrol);
                        // Raíces Offline a nivel de pies; los avatares Fusion tienen centro a 1 m.
                        foreach (float rootHeight in new[] { 0f, 1f })
                        {
                            targets[0].position = EquivalenceDevicePrologue.PreparationExit(false) + Vector3.up * rootHeight;
                            targets[1].position = EquivalenceDevicePrologue.PreparationExit(true) + Vector3.up * rootHeight;
                            foreach (Vector3 facing in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                                Assert.That(SentinelSensor.Sense(position, facing, targets, data).VisibleTarget, Is.EqualTo(-1),
                                    "La espera antes de C1 debe ser segura con la barrera cerrada; S3=" + position);
                        }
                    }
                }
                Assert.That(reachable, Is.True, "La ventana no debe exigir una pose ajena a la patrulla montada.");
                Assert.That(firstBoxReachable, Is.True, "C1 también debe sincronizar con la patrulla natural.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }
    }
}
