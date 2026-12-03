using System.Collections.Generic;
using System.Linq;
using Fracture.AI;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Tests.EditMode
{
    public sealed class NetWorldLayoutSceneTests
    {
        private static List<MonoBehaviour> Components(Scene scene)
        {
            var result = new List<MonoBehaviour>();
            foreach (GameObject root in scene.GetRootGameObjects()) result.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true));
            return result;
        }

        private static MonoBehaviour Single(List<MonoBehaviour> components, string type)
        {
            var found = components.Where(c => c && c.GetType().FullName == type).ToArray();
            Assert.That(found.Length, Is.EqualTo(1), "Debe existir uno: " + type);
            return found[0];
        }

        private static Object Reference(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            return serialized.FindProperty(field).objectReferenceValue;
        }

        private static Object[] References(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            var array = serialized.FindProperty(field);
            var result = new Object[array.arraySize];
            for (int i = 0; i < result.Length; ++i) result[i] = array.GetArrayElementAtIndex(i).objectReferenceValue;
            return result;
        }

        [Test, Category("Escena")]
        public void N1AppendsD053BodiesAndSentinelsAndRegistersAllOfThemOffline()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Campana/N1_Experimento.unity");
            try
            {
                var components = Components(scene);
                var layout = Single(components, "Fracture.Networking.FusionAdapter.NetWorldLayout");
                var bodies = References(layout, "_bodyTemplates").Cast<ManipulableBody>().ToArray();
                Assert.That(bodies.Select(b => b.name), Is.EqualTo(new[]
                    { "Caja_01", "Caja_02", "Caja_03", "Caja_04", "Caja_Grande", "Caja_05" }));
                Assert.That(bodies[5].GetComponent<Rigidbody>().mass, Is.EqualTo(12));
                Assert.That(bodies[5].transform.lossyScale, Is.EqualTo(Vector3.one * 1.2f));
                var driver = Single(components, "Fracture.Offline.OfflineSimulationDriver");
                var sentinels = References(driver, "_sentinels").Cast<SentinelController>().ToArray();
                Assert.That(sentinels.Select(s => s.Id.Value), Is.EqualTo(new ulong[] { 1000, 1001, 1002 }));
                Assert.That(References(layout, "_sentinelTemplates"), Is.EqualTo(sentinels));
                var targets = Single(components, "Fracture.Offline.OfflineTargetComposition");
                var expectedRegistry = bodies.Concat(sentinels.Select(s => s.GetComponent<ManipulableBody>())).ToArray();
                Assert.That(References(targets, "_initialBodies"), Is.EqualTo(expectedRegistry),
                    "Caja_05 y el cuerpo de Centinela_Z1 deben registrarse para habilidades y recuperación offline.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase("N2_CampoMagnetico", 7, 4, "Caja_07", 25f, 1.5f)]
        [TestCase("N3_AccesoNucleo", 11, 3, "Caja_Bloque_60", 60f, 2f)]
        public void D053CampaignCatalogsAppendNewActorsAndShareTheFullOfflineRegistry(
            string level, int bodyCount, int sentinelCount, string addedBody, float mass, float scale)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Campana/" + level + ".unity");
            try
            {
                var components = Components(scene);
                var layout = Single(components, "Fracture.Networking.FusionAdapter.NetWorldLayout");
                Assert.That((bool)layout.GetType().GetProperty("IsComplete").GetValue(layout), Is.True);
                var bodies = References(layout, "_bodyTemplates").Cast<ManipulableBody>().ToArray();
                var driver = Single(components, "Fracture.Offline.OfflineSimulationDriver");
                var sentinels = References(driver, "_sentinels").Cast<SentinelController>().ToArray();
                Assert.That(bodies.Length, Is.EqualTo(bodyCount));
                Assert.That(bodies.Last().name, Is.EqualTo(addedBody));
                Assert.That(bodies.Last().GetComponent<Rigidbody>().mass, Is.EqualTo(mass));
                Assert.That(bodies.Last().transform.lossyScale, Is.EqualTo(Vector3.one * scale));
                Assert.That(bodies.Last().GetComponent<Rigidbody>().constraints, Is.EqualTo(RigidbodyConstraints.None),
                    "Las restricciones no se copian al prefab de red; no usarlas para evitar acuñamientos.");
                Assert.That(sentinels.Length, Is.EqualTo(sentinelCount));
                Assert.That(sentinels.Select(s => s.Id.Value),
                    Is.EqualTo(Enumerable.Range(1000, sentinelCount).Select(id => (ulong)id)));
                Assert.That(sentinels.Last().name, Is.EqualTo("Centinela_Z1"));
                Assert.That(References(layout, "_sentinelTemplates"), Is.EqualTo(sentinels));
                var targets = Single(components, "Fracture.Offline.OfflineTargetComposition");
                Assert.That(References(targets, "_initialBodies"),
                    Is.EqualTo(bodies.Concat(sentinels.Select(s => s.GetComponent<ManipulableBody>())).ToArray()),
                    "Todas las cajas preceden a los Centinelas en el registro Offline.");
                var magnetism = Single(components, "Fracture.Physics.MagnetismSceneConfig");
                Assert.That(References(magnetism, "_offlineBodies"),
                    Is.EqualTo(bodies.Select(b => b.GetComponent<MagnetismBody>()).ToArray()));
                if (level == "N3_AccesoNucleo")
                {
                    var wind = Single(components, "Fracture.Physics.WindSceneConfig");
                    Assert.That(References(wind, "_offlineBodies"),
                        Is.EqualTo(bodies.Select(b => b.GetComponent<WindBody>()).ToArray()));
                }
                // Misma captura que consume el prefab de red al aparecer, también en entrada tardía.
                for (int i = 0; i < bodies.Length; ++i)
                {
                    object[] args = { i, null };
                    Assert.That((bool)layout.GetType().GetMethod("TryGetBody").Invoke(layout, args), Is.True);
                    object entry = args[1];
                    Assert.That(entry.GetType().GetField("Mass").GetValue(entry), Is.EqualTo(bodies[i].GetComponent<Rigidbody>().mass));
                    Assert.That(entry.GetType().GetField("Scale").GetValue(entry), Is.EqualTo(bodies[i].transform.lossyScale));
                    Assert.That(entry.GetType().GetField("Data").GetValue(entry), Is.EqualTo(bodies[i].Data));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test, Category("Escena")]
        public void LaboratoryLayoutIsCompleteAndUsesTheSameOfflineBodiesPatrolZonesAndSpawns()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Mision_Laboratorio.unity");
            try
            {
                var components = Components(scene);
                var selector = Single(components, "Fracture.Offline.ModeCompositionSelector");
                var offline = (GameObject)Reference(selector, "_offlineRoot");
                var network = (GameObject)Reference(selector, "_networkRoot");
                Assert.That(offline && network, Is.True);
                var layout = Single(components, "Fracture.Networking.FusionAdapter.NetWorldLayout");
                Assert.That(layout.transform.IsChildOf(network.transform) || !layout.transform.IsChildOf(offline.transform), Is.True,
                    "La disposición debe estar en red o en un objeto común.");
                Assert.That((bool)layout.GetType().GetProperty("IsComplete").GetValue(layout), Is.True);
                var gateway = Single(components, "Fracture.Networking.FusionAdapter.FusionSessionGateway");
                var physics = Single(components, "Fracture.Networking.FusionAdapter.NetPhysicsWorld");
                Assert.That(Reference(gateway, "_layout"), Is.EqualTo(layout));
                Assert.That(Reference(physics, "_layout"), Is.EqualTo(layout));

                string[] names = { "Caja_01", "Caja_02", "Caja_03", "Caja_04", "Caja_Grande" };
                float[] masses = { 10, 10, 10, 25, 60 }, scales = { 1, 1, 1, 1.5f, 2 };
                var templates = References(layout, "_bodyTemplates");
                var offlineBodies = offline.GetComponentsInChildren<ManipulableBody>(true)
                    .Where(b => b.transform.parent && b.transform.parent.name == "Manipulables").ToArray();
                Assert.That(templates, Is.EquivalentTo(offlineBodies));
                Assert.That(templates.Length, Is.EqualTo(5));
                for (int i = 0; i < templates.Length; ++i)
                {
                    var body = (ManipulableBody)templates[i];
                    Assert.That(body.name, Is.EqualTo(names[i]), "El orden debe ser estable entre host y cliente.");
                    Assert.That(body.GetComponent<Rigidbody>().mass, Is.EqualTo(masses[i]));
                    Assert.That(body.transform.lossyScale, Is.EqualTo(Vector3.one * scales[i]));
                    Assert.That(body.Data, Is.Not.Null);
                    object[] args = { i, null };
                    Assert.That((bool)layout.GetType().GetMethod("TryGetBody").Invoke(layout, args), Is.True);
                    object entry = args[1];
                    var pose = (Pose)entry.GetType().GetField("Pose").GetValue(entry);
                    Assert.That(pose.position, Is.EqualTo(body.transform.position));
                    Assert.That(pose.rotation, Is.EqualTo(body.transform.rotation));
                    Assert.That(entry.GetType().GetField("Scale").GetValue(entry), Is.EqualTo(body.transform.lossyScale));
                    Assert.That(entry.GetType().GetField("Mass").GetValue(entry), Is.EqualTo(body.GetComponent<Rigidbody>().mass));
                    Assert.That(entry.GetType().GetField("Data").GetValue(entry), Is.EqualTo(body.Data));
                }

                var sentinel = offline.GetComponentsInChildren<SentinelController>(true).Single();
                Assert.That(Reference(layout, "_sentinelTemplate"), Is.EqualTo(sentinel.transform));
                Assert.That(References(layout, "_patrolPoints"), Is.EqualTo(References(sentinel, "_patrolPoints")));
                Assert.That(References(layout, "_neutralizationZones"), Is.EqualTo(References(sentinel, "_neutralizationZones")));
                var driver = Single(components, "Fracture.Offline.OfflineSimulationDriver");
                Assert.That(Reference(layout, "_playableVolume"), Is.EqualTo(Reference(driver, "_playableVolume")));
                Assert.That(References(layout, "_fallZones"), Is.EqualTo(References(driver, "_fallZones")));

                // Bounds no puede leerse de un collider apagado: los volúmenes compartidos quedan activos.
                var volumes = References(layout, "_fallZones").Cast<BoxCollider>()
                    .Concat(References(layout, "_neutralizationZones").Cast<BoxCollider>())
                    .Append((BoxCollider)Reference(layout, "_playableVolume"));
                foreach (BoxCollider volume in volumes)
                {
                    Assert.That(volume.enabled && volume.gameObject.activeInHierarchy && volume.isTrigger, Is.True, volume.name);
                    Assert.That(volume.transform.IsChildOf(offline.transform) || volume.transform.IsChildOf(network.transform), Is.False,
                        volume.name + " debe ser común a ambos modos.");
                }
                var spawns = References(layout, "_spawnPoints").Cast<Transform>().ToArray();
                Assert.That(spawns.Length, Is.EqualTo(3));
                Vector3[] expected = { new Vector3(3, 0, -14), new Vector3(5, 0, -14), new Vector3(1, 0, -14) };
                for (int i = 0; i < 3; ++i) Assert.That(spawns[i].position, Is.EqualTo(expected[i]));
                Assert.That(spawns[0].name, Is.EqualTo("PuntoAparicion_Jugador_A"));
                Assert.That(spawns[1].name, Is.EqualTo("PuntoAparicion_Jugador_B"));
                Assert.That(spawns[2].name, Is.EqualTo("Pose_C"));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
