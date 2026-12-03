using System.Linq;
using Fracture.AI;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class GuardianSceneTests
    {
        private static T[] Components<T>(Scene scene) where T : Component
            => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        private static Object[] References(Object owner, string field)
        {
            using var serialized = new SerializedObject(owner);
            var array = serialized.FindProperty(field);
            return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        private static int Mask(Object owner, string field)
        { using var serialized = new SerializedObject(owner); return serialized.FindProperty(field).intValue; }
        private static void TypeMarker(GameObject actor)
        {
            var presenter = actor.GetComponent<SentinelStatePresenter>(); Assert.That(presenter, Is.Not.Null);
            using var serialized = new SerializedObject(presenter);
            var marker = serialized.FindProperty("_guardianMarker").objectReferenceValue as GameObject;
            Assert.That(marker, Is.Not.Null, "Armadura/marcador de tipo conectado en el prefab.");
            Assert.That(marker.transform.IsChildOf(actor.transform), Is.True);
            Assert.That(marker.GetComponentsInChildren<Collider>(true), Is.Empty, "El marcador es solo presentación.");
        }

        // F5-10.c: AbilityVfx y el resaltado toman el primer Renderer activo; debe ser el cuerpo visible de cada tipo.
        [TestCase("Assets/02_Prefabs/Enemigos/Centinela.prefab"), TestCase("Assets/02_Prefabs/Enemigos/Centinela_Red.prefab")]
        public void FirstActiveRendererIsTheVisibleBodyOfEachKind(string path)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var presenter = instance.GetComponent<SentinelStatePresenter>();
                using (var serialized = new SerializedObject(presenter))
                {
                    var visual = serialized.FindProperty("_sentinelVisual").objectReferenceValue as GameObject;
                    Assert.That(visual, Is.Not.Null, "Malla del Centinela común conectada.");
                    Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty, "La malla es solo presentación.");
                    var marker = serialized.FindProperty("_guardianMarker").objectReferenceValue as GameObject;
                    presenter.SetKind(SentinelKind.Guardian);
                    var guardianBody = instance.GetComponentInChildren<Renderer>();
                    Assert.That(guardianBody, Is.InstanceOf<SkinnedMeshRenderer>(), "Malla Tripo del Guardián primero.");
                    Assert.That(guardianBody.transform.IsChildOf(marker.transform), Is.True);
                    Assert.That(marker.GetComponentsInChildren<Collider>(true), Is.Empty);
                    presenter.SetKind(SentinelKind.Sentinel);
                    Assert.That(instance.GetComponentInChildren<Renderer>().gameObject, Is.EqualTo(visual));
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase("N1_Experimento", 3), TestCase("N3_AccesoNucleo", 2), Category("Escena")]
        public void OtherCampaignLevelsKeepTheirSentinelCatalogsAndNoGuardian(string level, int count)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Campana/" + level + ".unity");
            try
            {
                var actors = Components<SentinelController>(scene).OrderBy(actor => actor.Id.Value).ToArray();
                Assert.That(actors.Length, Is.EqualTo(count));
                Assert.That(actors.Select(actor => actor.Id.Value),
                    Is.EqualTo(Enumerable.Range(1000, count).Select(id => (ulong)id)));
                Assert.That(actors.All(actor => actor.Data && actor.Data.Kind == SentinelKind.Sentinel), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test, Category("Escena")]
        public void N2KeepsS1S2AndConfiguredAbilityAndInteractionRaysExcludeNeutralizedLayer()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Campana/N2_CampoMagnetico.unity");
            try
            {
                var original = Components<SentinelController>(scene).Where(actor => actor.Id.Value == 1000 || actor.Id.Value == 1001)
                    .OrderBy(actor => actor.Id.Value).ToArray();
                Assert.That(original.Length, Is.EqualTo(2));
                Assert.That(original[0].transform.position, Is.EqualTo(new Vector3(2, 0, 25)));
                Assert.That(original[1].transform.position, Is.EqualTo(new Vector3(3, 0, 47)));
                foreach (var actor in original)
                {
                    Assert.That(actor.Data.Kind, Is.EqualTo(SentinelKind.Sentinel));
                    Assert.That(actor.GetComponent<Rigidbody>().mass, Is.EqualTo(60));
                }
                var data = AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Guardian.asset");
                int corpseBit = 1 << data.NeutralizedBodyLayer;
                var abilities = Components<RaycastManipulationWorld>(scene);
                var interactions = Components<RaycastInteractionWorld>(scene);
                Assert.That(abilities.Length, Is.GreaterThanOrEqualTo(2));
                Assert.That(interactions.Length, Is.GreaterThanOrEqualTo(2));
                foreach (var world in abilities)
                    Assert.That((Mask(world, "_solidLayers") | Mask(world, "_targetLayers")) & corpseBit, Is.Zero);
                foreach (var world in interactions) Assert.That(Mask(world, "_occlusionMask") & corpseBit, Is.Zero);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // Montaje de Claude en Unity (F5-08.b): ya no es explícita.
        [Test, Category("Escena")]
        public void MountedN2HasExactlyOneGuardianInBothRostersAndInTheOfflineManipulationRegistry()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/00_Scenes/Campana/N2_CampoMagnetico.unity");
            try
            {
                var components = Components<MonoBehaviour>(scene);
                var layout = components.Single(c => c && c.GetType().FullName == "Fracture.Networking.FusionAdapter.NetWorldLayout");
                var driver = components.Single(c => c && c.GetType().FullName == "Fracture.Offline.OfflineSimulationDriver");
                var targets = components.Single(c => c && c.GetType().FullName == "Fracture.Offline.OfflineTargetComposition");
                var actors = References(driver, "_sentinels").Cast<SentinelController>().ToArray();
                Assert.That(actors.Length, Is.EqualTo(3));
                Assert.That(References(layout, "_sentinelTemplates"), Is.EqualTo(actors));
                Assert.That(actors.Select(actor => actor.Id.Value), Is.EqualTo(new ulong[] { 1000, 1001, 1002 }));
                var guardian = actors.Single(actor => actor.Data.Kind == SentinelKind.Guardian);
                Assert.That(References(targets, "_initialBodies"), Does.Contain(guardian.GetComponent<ManipulableBody>()));
                Assert.That(guardian.transform.position.z, Is.GreaterThan(38).And.LessThan(53));
                Assert.That(guardian.GetComponent<MagnetismBody>(), Is.Null);
                Assert.That(guardian.GetComponent<WindBody>(), Is.Null);
                Assert.That(guardian.GetComponent<Rigidbody>().mass, Is.EqualTo(guardian.Data.BodyMassOverride));
                // Solución ambiental en Z3: Caja_06, copia de Caja_03, al final de los catálogos; Caja_03 sigue en Z2.
                var bodies = References(layout, "_bodyTemplates").Cast<ManipulableBody>().ToArray();
                Assert.That(bodies.Select(b => b.name), Is.EqualTo(new[] { "Caja_01", "Caja_02", "Caja_03", "Caja_04", "Caja_Grande", "Caja_06" }));
                Assert.That(bodies[2].transform.position, Is.EqualTo(new Vector3(-1, .5f, 25)));
                Assert.That(bodies[5].transform.position, Is.EqualTo(new Vector3(9, .5f, 42)));
                Assert.That(bodies[5].GetComponent<Rigidbody>().mass, Is.EqualTo(10));
                var config = components.Single(c => c && c.GetType() == typeof(MagnetismSceneConfig));
                Assert.That(References(config, "_offlineBodies").Last(), Is.EqualTo(bodies[5].GetComponent<MagnetismBody>()));
                TypeMarker(guardian.gameObject);
                TypeMarker(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02_Prefabs/Enemigos/Centinela_Red.prefab"));
                Assert.That((bool)layout.GetType().GetProperty("IsComplete").GetValue(layout), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
