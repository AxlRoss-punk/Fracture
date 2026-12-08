using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Tests.EditMode
{
    /// <summary>
    /// D-066: la decoración Tripo es solo presentación. Una prefab por nivel en las escenas D058, sin física,
    /// scripts ni red; nombres únicos con prefijo D066_; presupuesto de triángulos; materiales oscuros sin
    /// emisión; y a 1,5 m como mínimo de los objetos de juego.
    /// </summary>
    [TestFixture, Category("Escena"), Category("D066Decor")]
    public sealed class DecorD066Tests
    {
        private const string Folder = "Assets/00_Scenes/Campana/D058/";
        private const int MaxTrianglesPerLevel = 120000, MaxTrianglesPerModel = 8000, MinPieces = 6, MaxPieces = 15;
        private const float Clearance = 1.5f, MaxSaturation = 0.35f;
        private static readonly string[] GameplayRoots =
        {
            "Reto_", "Partes_", "Estaciones_", "Emboscada_", "Recargas_", "Poses_Guardado_", "Marcadores", "ZonaSegura_",
            "Subida_", "Composicion_", "Mision", "Granada_", "Camuflaje_", "Dispositivo", "Compuerta_", "Magnetismo_", "Escudo_",
        };

        [TestCase("N1_Experimento_D058", "N1"), TestCase("N2_CampoMagnetico_D058", "N2"), TestCase("N3_AccesoNucleo_D058", "N3")]
        public void Decoracion_SoloPresentacion_YDentroDeLimites(string scene, string level)
        {
            WithScene(scene, s =>
            {
                var roots = s.GetRootGameObjects().Where(r => r.name.StartsWith("D066_")).ToArray();
                Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { "D066_Decor_" + level }), "Una sola raíz de decoración");
                var root = roots[0];
                Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(root)),
                    Is.EqualTo("Assets/02_Prefabs/Decor/D066_Decor_" + level + ".prefab"), "Instancia de la prefab del nivel");

                var allowed = new HashSet<System.Type> { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer) };
                var extra = root.GetComponentsInChildren<Component>(true).Where(c => c == null || !allowed.Contains(c.GetType()))
                    .Select(c => c == null ? "(script perdido)" : c.name + ":" + c.GetType().Name).ToArray();
                Assert.That(extra, Is.Empty, "Sin Collider, Rigidbody, scripts ni NetworkObject");

                int pieces = root.transform.childCount;
                Assert.That(pieces, Is.InRange(MinPieces, MaxPieces), "Piezas por nivel");
                var filters = root.GetComponentsInChildren<MeshFilter>(true);
                int total = 0;
                foreach (var f in filters)
                {
                    Assert.That(f.sharedMesh, Is.Not.Null, f.name);
                    int tris = f.sharedMesh.triangles.Length / 3;
                    Assert.That(tris, Is.LessThanOrEqualTo(MaxTrianglesPerModel), f.name);
                    total += tris;
                }
                Assert.That(total, Is.LessThanOrEqualTo(MaxTrianglesPerLevel), "Triángulos del nivel");

                var sceneNames = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.Count());
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(t.name, Does.StartWith("D066_"), "Prefijo");
                    Assert.That(sceneNames[t.name], Is.EqualTo(1), "Nombre único en la escena: " + t.name);
                    var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    Assert.That(flags & StaticEditorFlags.BatchingStatic, Is.EqualTo(StaticEditorFlags.BatchingStatic), t.name);
                    Assert.That(flags & StaticEditorFlags.ContributeGI, Is.EqualTo((StaticEditorFlags)0), "Sin GI: " + t.name);
                }

                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        Assert.That(m, Is.Not.Null, r.name);
                        Assert.That(m.IsKeywordEnabled("_EMISSION"), Is.False, "Sin emisión: " + m.name);
                        Color.RGBToHSV(m.GetColor("_BaseColor"), out _, out float sat, out _);
                        Assert.That(sat, Is.LessThanOrEqualTo(MaxSaturation), "Color desaturado: " + m.name);
                        var tex = m.GetTexture("_BaseMap");
                        Assert.That(AssetDatabase.GetAssetPath(tex), Does.StartWith("Assets/06_Models/Tripo/Decor_D066/"), m.name);
                        Assert.That(((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex))).maxTextureSize,
                            Is.LessThanOrEqualTo(1024), "Textura ≤ 1024: " + tex.name);
                        Assert.That(MaxSaturationOf(AssetDatabase.GetAssetPath(tex)), Is.LessThanOrEqualTo(MaxSaturation),
                            "Textura desaturada (sin rojo, naranja, violeta ni azul reservados): " + tex.name);
                    }

                // Holgura con los objetos de juego: puntos de sus transforms y límites de sus colliders.
                var keep = new List<Bounds>();
                foreach (var g in s.GetRootGameObjects().Where(r => GameplayRoots.Any(p => r.name.StartsWith(p))))
                {
                    foreach (var t in g.GetComponentsInChildren<Transform>(true))
                        if (t.name != "VolumenJugable") keep.Add(new Bounds(t.position, Vector3.zero));
                    foreach (var c in g.GetComponentsInChildren<Collider>(true))
                        if (c.bounds.size != Vector3.zero && c.name != "VolumenJugable" && !(c.bounds.size.x > 15f && c.bounds.size.z > 15f))
                            keep.Add(c.bounds);
                }
                // Geometría de juego de Entorno (repisas Reto_D053, plataformas, fosos, NoNav…): todo salvo suelo y paredes.
                var entorno = s.GetRootGameObjects().Single(r => r.name == "Entorno");
                foreach (Transform group in entorno.transform)
                    if (group.name != "Suelo" && group.name != "Paredes")
                        foreach (var c in group.GetComponentsInChildren<Collider>(true))
                            if (c.bounds.size != Vector3.zero) keep.Add(c.bounds);
                Assert.That(keep, Is.Not.Empty, "Objetos de juego encontrados");
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var b = r.bounds; b.Expand(2f * Clearance);
                    var hit = keep.FirstOrDefault(k => k.Intersects(b));
                    Assert.That(keep.Any(k => k.Intersects(b)), Is.False, r.name + " a menos de 1,5 m de " + hit.center);
                }
            });
        }

        // Lee el archivo fuente (la textura importada no es legible) y muestrea uno de cada 37 píxeles.
        private static float MaxSaturationOf(string path)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Assert.That(image.LoadImage(System.IO.File.ReadAllBytes(path)), Is.True, path);
                var pixels = image.GetPixels32();
                float max = 0f;
                for (int i = 0; i < pixels.Length; i += 37)
                {
                    Color.RGBToHSV(pixels[i], out _, out float sat, out float val);
                    if (val > 0.08f) max = Mathf.Max(max, sat);
                }
                return max;
            }
            finally { Object.DestroyImmediate(image); }
        }

        private static void WithScene(string name, System.Action<Scene> test)
        {
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                Scene existing = SceneManager.GetSceneAt(i);
                if (existing.isDirty && !string.IsNullOrEmpty(existing.path))
                    Assert.Inconclusive("Ejecutar con escenas guardadas sin cambios, o con la escena sin título del Test Runner.");
            }
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            try { test(EditorSceneManager.OpenScene(Folder + name + ".unity", OpenSceneMode.Single)); }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
