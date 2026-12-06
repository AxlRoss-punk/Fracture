using System.Linq;
using Fracture.AI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    // D-062: montaje guardado de la emboscada por nivel. No inicia Play, Runner ni navegación.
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

        [TestCase(1, 1003UL, 1003UL), TestCase(2, 1005UL, 2003UL), TestCase(3, 1004UL, 3003UL)]
        public void Emboscada_RanuraValida_PerfilPropio_BaseA4a6m_YCensosCompletos(int level, ulong sentinelId, ulong partId)
        {
            var scene = EditorSceneManager.OpenPreviewScene(Scenes[level]);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m).ToArray();
                var configs = all.OfType<AmbushSceneConfig>().ToArray();
                Assert.That(configs.Length, Is.EqualTo(1), "Una sola configuración de emboscada por escena.");
                var slots = configs[0].CaptureSlots();
                Assert.That(slots.Length, Is.EqualTo(1));
                var slot = slots[0];
                Assert.That(slot.Part, Is.Not.Null, "La ranura debe apuntar a la parte (Transform).");
                var pickup = slot.Part.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "WeaponPartPickup");
                Assert.That(new SerializedObject(pickup).FindProperty("_partId").longValue, Is.EqualTo((long)partId));

                SentinelController sentinel = slot.Sentinel;
                Assert.That(sentinel.Id.Value, Is.EqualTo(sentinelId));
                Assert.That(sentinel.name, Is.EqualTo("Centinela_Emboscada"));
                Assert.That(sentinel.Data.DetectionRange, Is.EqualTo(8f), "Perfil propio de emboscada.");
                Assert.That(sentinel.Data.BeamSettings.Enabled, Is.False);
                var so = new SerializedObject(sentinel);
                Assert.That(so.FindProperty("_watchedStabilizers").arraySize, Is.Zero, "La emboscada no vigila estabilizadores.");
                Assert.That(so.FindProperty("_patrolPoints").arraySize, Is.EqualTo(3));

                var a = sentinel.transform.position; var b = slot.Part.position;
                float distance = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                Assert.That(distance, Is.InRange(4f, 6f), "D-062: base visible a 4–6 m de la parte.");

                Object[] Refs(string type, string field)
                {
                    var owner = all.Single(m => m.GetType().Name == type);
                    var p = new SerializedObject(owner).FindProperty(field);
                    return Enumerable.Range(0, p.arraySize).Select(i => p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                }
                Assert.That(Refs("OfflineSimulationDriver", "_sentinels"), Does.Contain(sentinel));
                Assert.That(Refs("NetWorldLayout", "_sentinelTemplates"), Does.Contain(sentinel));
                var body = sentinel.GetComponents<MonoBehaviour>().Single(m => m.GetType().Name == "ManipulableBody");
                Assert.That(Refs("OfflineTargetComposition", "_initialBodies"), Does.Contain(body), "Empujable en 1P.");

                var save = all.Single(m => m.GetType().Name == "CampaignSaveSceneConfig");
                var ids = new SerializedObject(save).FindProperty("_enemyIds");
                Assert.That(Enumerable.Range(0, ids.arraySize).Select(i => (ulong)ids.GetArrayElementAtIndex(i).longValue), Does.Contain(sentinelId));
                foreach (string station in new[] { "S0", "S1" })
                {
                    var profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/_SO/D058/B4/SafeRestore_N{level}_{station}_D058.asset");
                    var pso = new SerializedObject(profile);
                    foreach (string field in new[] { "_enemies", "_rewards" })
                    {
                        var list = pso.FindProperty(field);
                        Assert.That(Enumerable.Range(0, list.arraySize).Select(i => (ulong)list.GetArrayElementAtIndex(i).longValue),
                            Does.Contain(sentinelId), $"N{level} {station} {field}");
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
