using System.Linq;
using Fracture.AI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    // D-062/D-063: montaje guardado de la emboscada por nivel. No inicia Play, Runner ni navegación.
    [TestFixture, Category("Escena"), Category("D062Emboscada")]
    public sealed class D062EmboscadaSceneTests
    {
        private static readonly string[] Scenes =
        {
            null,
            "Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity",
            "Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity",
            "Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity",
        };

        // D-063: 3 microrrobots por emboscada (rayo, sin captura); el primero conserva el id y la base de D-062.
        [TestCase(1, 1003UL, 1003UL, 1004UL, 1005UL), TestCase(2, 1005UL, 2003UL, 1006UL, 1007UL), TestCase(3, 1004UL, 3003UL, 1005UL, 1006UL)]
        public void Emboscada_TresMicrorrobotsConRayo_SinCaptura_YCensosCompletos(int level, ulong sentinelId, ulong partId, ulong secondId, ulong thirdId)
        {
            var scene = EditorSceneManager.OpenPreviewScene(Scenes[level]);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m).ToArray();
                var configs = all.OfType<AmbushSceneConfig>().ToArray();
                Assert.That(configs.Length, Is.EqualTo(1), "Una sola configuración de emboscada por escena.");
                var slots = configs[0].CaptureSlots();
                Assert.That(slots.Length, Is.EqualTo(3), "D-063: tres microrrobots por emboscada.");
                Assert.That(slots.Select(x => x.Sentinel.Id.Value), Is.EqualTo(new[] { sentinelId, secondId, thirdId }));
                Assert.That(slots[0].Sentinel.name, Is.EqualTo("Centinela_Emboscada"));
                var a = slots[0].Sentinel.transform.position; var b = slots[0].Part.position;
                Assert.That(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)), Is.InRange(4f, 6f), "D-062: base visible a 4–6 m de la parte.");

                Object[] Refs(string type, string field)
                {
                    var owner = all.Single(m => m.GetType().Name == type);
                    var p = new SerializedObject(owner).FindProperty(field);
                    return Enumerable.Range(0, p.arraySize).Select(i => p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                }
                var save = all.Single(m => m.GetType().Name == "CampaignSaveSceneConfig");
                var ids = new SerializedObject(save).FindProperty("_enemyIds");
                var enemyIds = Enumerable.Range(0, ids.arraySize).Select(i => (ulong)ids.GetArrayElementAtIndex(i).longValue).ToArray();
                foreach (var slot in slots)
                {
                    Assert.That(slot.Part, Is.SameAs(slots[0].Part), "Las tres ranuras comparten la parte.");
                    Assert.That(slot.WakeOrigin, Is.SameAs(slots[0].WakeOrigin));
                    var pickup = slot.Part.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "WeaponPartPickup");
                    Assert.That(new SerializedObject(pickup).FindProperty("_partId").longValue, Is.EqualTo((long)partId));
                    SentinelController sentinel = slot.Sentinel;
                    Assert.That(sentinel.name, Does.StartWith("Centinela_Emboscada"));
                    Assert.That(sentinel.transform.localScale.x, Is.EqualTo(.55f).Within(1e-4f), "Escala micro.");
                    var data = sentinel.Data;
                    Assert.That(data.IsValid && data.Kind == SentinelKind.Sentinel, Is.True);
                    Assert.That(data.BeamSettings.Enabled, Is.True, "D-063: disparan el rayo.");
                    Assert.That(data.BeamSettings.WarningSeconds, Is.EqualTo(1.2f), "Aviso de 1,2 s (D-060) para el escudo Q.");
                    Assert.That(data.CanCatch, Is.False, "D-063: solo rayo, no capturan.");
                    Assert.That(data.BodyMassOverride, Is.EqualTo(35f));
                    var so = new SerializedObject(sentinel);
                    Assert.That(so.FindProperty("_watchedStabilizers").arraySize, Is.Zero, "La emboscada no vigila estabilizadores.");
                    Assert.That(so.FindProperty("_patrolPoints").arraySize, Is.EqualTo(3));
                    Assert.That(Refs("OfflineSimulationDriver", "_sentinels"), Does.Contain(sentinel));
                    Assert.That(Refs("NetWorldLayout", "_sentinelTemplates"), Does.Contain(sentinel));
                    var body = sentinel.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "ManipulableBody");
                    Assert.That(Refs("OfflineTargetComposition", "_initialBodies"), Does.Contain(body), "Empujable en 1P.");
                    Assert.That(enemyIds, Does.Contain(sentinel.Id.Value));
                    foreach (string station in new[] { "S0", "S1" })
                    {
                        var profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/_SO/D058/B4/SafeRestore_N{level}_{station}_D058.asset");
                        var pso = new SerializedObject(profile);
                        foreach (string field in new[] { "_enemies", "_rewards" })
                        {
                            var list = pso.FindProperty(field);
                            Assert.That(Enumerable.Range(0, list.arraySize).Select(i => (ulong)list.GetArrayElementAtIndex(i).longValue),
                                Does.Contain(sentinel.Id.Value), $"N{level} {station} {field} {sentinel.name}");
                        }
                    }
                }
                // D-063 (bug N1): los muros y repisas de los retos quedan fuera del NavMesh del Entorno; deben tallarlo.
                foreach (var root in scene.GetRootGameObjects().Where(r => r.name.StartsWith("Reto_")))
                    foreach (var box in root.GetComponentsInChildren<BoxCollider>(true).Where(x => !x.isTrigger && !x.attachedRigidbody && x.bounds.size.y >= .4f))
                    {
                        var obstacle = box.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                        Assert.That(obstacle && obstacle.carving, Is.True, root.name + "/" + box.name + " debe tallar el NavMesh.");
                    }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // Tripo v2: el microrrobot se ve igual en 1P y 2P (D-041). En Fusion, NetSentinel copia la ranura visual del
        // layout; sin ella mostraría el Visual_Centinela de Centinela_Red (Centinela v2 a escala 0,55).
        [TestCase(1), TestCase(2), TestCase(3)]
        public void Emboscada_RanuraVisualDeRed_EsSuMallaDeMicrorrobot(int level)
        {
            var micro = AssetDatabase.LoadAllAssetsAtPath("Assets/06_Models/Tripo/Enemigos_v2/Microrrobot_Tripo.fbx").OfType<Mesh>().Single();
            var scene = EditorSceneManager.OpenPreviewScene(Scenes[level]);
            try
            {
                var layout = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                    .Single(m => m && m.GetType().Name == "NetWorldLayout");
                var so = new SerializedObject(layout);
                var templates = so.FindProperty("_sentinelTemplates");
                var visuals = so.FindProperty("_sentinelVisualTemplates");
                Assert.That(visuals.arraySize, Is.EqualTo(templates.arraySize));
                var canCopy = layout.GetType().Assembly.GetType("Fracture.Networking.FusionAdapter.SentinelVisualPresentation", true).GetMethod("CanCopy");
                int count = 0;
                for (int i = 0; i < templates.arraySize; ++i)
                {
                    var sentinel = templates.GetArrayElementAtIndex(i).objectReferenceValue as SentinelController;
                    if (!sentinel || !sentinel.name.StartsWith("Centinela_Emboscada")) continue;
                    ++count;
                    var visual = visuals.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                    Assert.That(visual, Is.SameAs(sentinel.transform.Find("Visual_Centinela")), sentinel.name);
                    Assert.That(visual.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(micro), sentinel.name);
                    Assert.That((bool)canCopy.Invoke(null, new object[] { visual }), Is.True, sentinel.name);
                }
                Assert.That(count, Is.EqualTo(3));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
