using System.Collections.Generic;
using System.Reflection;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>D-065: el aplicador de líneas finas solo recoloca y reviste; no rompe enlaces ni solapa bloques.</summary>
    public sealed class HudLayoutD065Tests
    {
        private static readonly string[] Scenes =
        {
            "Assets/00_Scenes/Campana/D058/N1_Experimento_D058.unity",
            "Assets/00_Scenes/Campana/D058/N2_CampoMagnetico_D058.unity",
            "Assets/00_Scenes/Campana/D058/N3_AccesoNucleo_D058.unity",
        };

        [TestCaseSource(nameof(Scenes))]
        public void Aplicar_ConservaReferencias_YNoSolapaLosBloquesInferiores(string path)
        {
            string previous = SceneManager.GetActiveScene().path;
            try
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var hud = FindInScene<HudPresenter>(scene);
                Assert.IsNotNull(hud, "La escena debe tener HudPresenter");
                var before = References(hud);
                var applier = hud.gameObject.AddComponent<HudLayoutApplier>();
                applier.Apply(HudTheme.Current);

                Assert.IsTrue(applier.Applied);
                CollectionAssert.AreEqual(before, References(hud), "Las referencias serializadas no cambian");
                foreach (var reference in References(hud)) Assert.IsTrue(reference, "Referencia nula tras aplicar");

                var blocks = new List<(string, Rect)>();
                Add(blocks, "Energía", FindInScene<EnergyHudView>(scene));
                var slot = FindInScene<AbilitySlotView>(scene);
                if (slot) Add(blocks, "Poderes", slot.transform.parent);
                if (applier.Vitals) Add(blocks, "Vida", applier.Vitals);
                Add(blocks, "Inventario", FindInScene<InventoryView>(scene));
                Add(blocks, "Granada", FindInScene<GrenadeView>(scene));
                Add(blocks, "Camuflaje", FindInScene<CamouflageView>(scene));
                Assert.GreaterOrEqual(blocks.Count, 3);
                for (int i = 0; i < blocks.Count; i++)
                {
                    Assert.IsTrue(new Rect(0, 0, 1920, 1080).Contains(blocks[i].Item2.min)
                        && new Rect(0, 0, 1920.5f, 1080.5f).Contains(blocks[i].Item2.max), blocks[i].Item1 + " fuera de 1920×1080");
                    for (int j = i + 1; j < blocks.Count; j++)
                        Assert.IsFalse(blocks[i].Item2.Overlaps(blocks[j].Item2), blocks[i].Item1 + " solapa " + blocks[j].Item1);
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }

        [Test]
        public void TemaDesactivado_NoTocaNada()
        {
            var theme = ScriptableObject.CreateInstance<HudTheme>();
            typeof(HudTheme).GetField("_enabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(theme, false);
            var root = new GameObject("HUD", typeof(RectTransform));
            try
            {
                var applier = root.AddComponent<HudLayoutApplier>();
                applier.Apply(theme);
                Assert.IsFalse(applier.Applied);
                Assert.AreEqual(0, root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(theme); }
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                var found = go.GetComponentInChildren<T>(true);
                if (found) return found;
            }
            return null;
        }

        private static List<Object> References(HudPresenter hud)
        {
            var list = new List<Object>();
            foreach (var field in typeof(HudPresenter).GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
                if (typeof(Object).IsAssignableFrom(field.FieldType) && field.GetCustomAttribute<SerializeField>() != null)
                {
                    var value = field.GetValue(hud) as Object;
                    if (value) list.Add(value);
                }
            return list;
        }

        private static void Add(List<(string, Rect)> blocks, string name, Component view)
        {
            var rect = view ? view.transform as RectTransform : null;
            if (!rect) return;
            Vector2 size = Vector2.Scale(rect.sizeDelta, rect.localScale);
            Vector2 anchor = Vector2.Scale(rect.anchorMin, new Vector2(1920f, 1080f));
            Vector2 min = anchor + rect.anchoredPosition - Vector2.Scale(rect.pivot, size);
            blocks.Add((name, new Rect(min, size)));
        }
    }
}
