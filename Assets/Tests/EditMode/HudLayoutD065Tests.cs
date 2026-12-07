using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using TMPro;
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
            "Assets/00_Scenes/Campana/N1_Experimento.unity",
            "Assets/00_Scenes/Campana/N2_CampoMagnetico.unity",
            "Assets/00_Scenes/Campana/N3_AccesoNucleo.unity",
            "Assets/00_Scenes/Mision_Laboratorio.unity",
            "Assets/00_Scenes/Pruebas/Sandbox_Magnetismo.unity",
            "Assets/00_Scenes/Pruebas/Sandbox_Viento.unity",
            "Assets/00_Scenes/Sala_Prueba_Red.unity",
            "Assets/00_Scenes/Sandbox_Laboratorio.unity",
        };

        // Lienzo lógico del CanvasScaler (1920×1080, match 0,5) para 16:9 y 16:10; 1280×720 equivale a 1920×1080.
        private static readonly Vector2[] Screens = { new Vector2(1920f, 1080f), new Vector2(1280f, 720f), new Vector2(1920f, 1200f) };

        [TestCaseSource(nameof(Scenes))]
        public void Aplicar_ConservaReferenciasDelCanvas_YNoSolapaBloques(string path)
        {
            string previous = SceneManager.GetActiveScene().path;
            HudTheme theme = null;
            try
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                theme = ScriptableObject.CreateInstance<HudTheme>(); // activo por defecto: la prueba no depende del interruptor
                var hud = FindInScene<HudPresenter>(scene);
                if (!hud) Assert.Ignore(path + " no tiene HudPresenter: el aplicador no actúa ahí.");
                var before = References(hud.transform.root);
                var applier = hud.gameObject.AddComponent<HudLayoutApplier>();
                applier.Apply(theme);

                Assert.IsTrue(applier.Applied, "El aplicador no actuó (tema activo explícito)");
                var after = References(hud.transform.root);
                foreach (var pair in before)
                    Assert.AreSame(pair.Value, after[pair.Key], "Referencia cambiada: " + pair.Key);

                foreach (var screen in Screens)
                {
                    Vector2 canvas = Logical(screen);
                    var corners = new List<(string, Rect)>();
                    Add(corners, "Energía", FindInScene<EnergyHudView>(scene), canvas);
                    var slot = FindInScene<AbilitySlotView>(scene);
                    if (slot && slot.transform.parent != hud.transform) Add(corners, "Poderes", slot.transform.parent, canvas);
                    if (applier.Vitals) Add(corners, "Vida", applier.Vitals, canvas);
                    Add(corners, "Salud (texto)", FindInScene<PlayerHealthView>(scene), canvas);
                    Add(corners, "Inventario", FindInScene<InventoryView>(scene), canvas);
                    Add(corners, "Granada", FindInScene<GrenadeView>(scene), canvas);
                    Add(corners, "Camuflaje", FindInScene<CamouflageView>(scene), canvas);
                    Add(corners, "Guardado", FindInScene<CampaignSaveStatusView>(scene), canvas);
                    var message = hud.transform.Find("Mensaje");
                    var dock = message ? message.GetComponent<HudMessageDock>() : null;
                    if (dock) { dock.Dock(true); Assert.IsTrue(dock.InEventZone, "Aviso no acoplado a eventos"); Add(corners, "Eventos", dock, canvas); }
                    var boss = hud.transform.Find("Aviso_Jefes");
                    if (boss) Add(corners, "Aviso de jefes", boss, canvas);
                    Check(corners, canvas, screen);

                    var center = new List<(string, Rect)>();
                    if (dock) { dock.Dock(false); Assert.IsFalse(dock.InEventZone, "Aviso no volvió a la mira"); Add(center, "Acción", dock, canvas); }
                    Add(center, "Interacción", FindInScene<InteractionPromptView>(scene), canvas);
                    var stun = hud.transform.Find("Aviso_Aturdido");
                    if (stun) Add(center, "Aturdido", stun, canvas);
                    Check(center, canvas, screen);
                }
            }
            finally
            {
                if (theme) Object.DestroyImmediate(theme);
                if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }

        [Test]
        public void TemaDesactivado_NoAnadeAplicadorNiTocaNada()
        {
            var theme = ScriptableObject.CreateInstance<HudTheme>();
            typeof(HudTheme).GetField("_enabled", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(theme, false);
            var root = new GameObject("HUD", typeof(RectTransform));
            try
            {
                HudLayoutApplier.Attach(root.transform, theme);
                Assert.IsNull(root.GetComponent<HudLayoutApplier>());
                var applier = root.AddComponent<HudLayoutApplier>();
                applier.Apply(theme);
                Assert.IsFalse(applier.Applied);
                Assert.AreEqual(0, root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(theme); }
        }

        [Test]
        public void TemaEnResources_Existe()
        {
            var theme = Resources.Load<HudTheme>(HudTheme.ResourceName);
            Assert.IsNotNull(theme, "El interruptor de salida segura debe ser un asset editable en Resources");
        }

        [Test]
        public void Vitales_VidaBajaEnRojo_YTextoCompactoSinDuplicar()
        {
            var theme = ScriptableObject.CreateInstance<HudTheme>();
            var canvas = new GameObject("HUD", typeof(RectTransform));
            var text = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            try
            {
                var source = canvas.AddComponent<PlayerHealthView>();
                typeof(PlayerHealthView).GetField("_text", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(source, text.GetComponent<TextMeshProUGUI>());
                var vitals = HudVitalsView.Create((RectTransform)canvas.transform, source, theme, Vector2.zero);
                source.Compact = true;
                source.PresentShield(new PlayerShieldSnapshot(true, false, 2, 3, 1));
                source.Present(Snapshot(31f));
                Assert.AreEqual("VIDA 31", vitals.Label);
                Assert.AreEqual(0.31f, vitals.Fill, 1e-4f);
                var fill = vitals.transform.Find("Fondo/Relleno").GetComponent<UnityEngine.UI.Image>();
                Assert.AreEqual(theme.Alert, fill.color);
                StringAssert.DoesNotContain("Salud 31", source.Text);
                StringAssert.DoesNotContain("Vidas del equipo", source.Text);
                Assert.AreEqual(3, vitals.transform.Find("Escudo").childCount);

                source.SetHintColor(theme.Dim);
                StringAssert.StartsWith("<color=#", source.Text, "Solo las ayudas van envueltas en gris");
                StringAssert.Contains("Mantén Q", source.Text);
                source.Present(Snapshot(82f));
                Assert.AreEqual(theme.Line, fill.color);
                source.Compact = false;
                StringAssert.Contains("Salud 82/100", source.Text);
            }
            finally { Object.DestroyImmediate(canvas); Object.DestroyImmediate(text); Object.DestroyImmediate(theme); }
        }

        [Test]
        public void Casilla_BloqueoCompacto_SoloBloqueado_YAmbarHeredadoDetectado()
        {
            var go = new GameObject("Casilla");
            try
            {
                var slot = go.AddComponent<AbilitySlotView>();
                slot.SetPermission(false, BossProgressionPresentation.Locked);
                Assert.AreEqual(BossProgressionPresentation.Locked, slot.LockLabel, "Sin tema, el texto completo no cambia");
                slot.CompactLock = true;
                Assert.AreEqual("BLOQUEADO", slot.LockLabel);
                slot.SetPermission(false, "BLOQUEADO");
                Assert.AreEqual("BLOQUEADO", slot.LockLabel);
                slot.SetPermission(true);
                Assert.IsFalse(slot.IsLocked);
            }
            finally { Object.DestroyImmediate(go); }
            Assert.IsTrue(HudLayoutApplier.IsLegacyAmber(new Color32(0xFF, 0xBF, 0x33, 0xFF)));
            Assert.IsFalse(HudLayoutApplier.IsLegacyAmber(Color.white));
            Assert.IsFalse(HudLayoutApplier.IsLegacyAmber(new Color32(0xE6, 0x39, 0x46, 0xFF)));
            Assert.IsFalse(HudLayoutApplier.IsLegacyAmber(new Color32(0x8C, 0xF2, 0xFF, 0xFF)));
        }

        private static PlayerHealthHudSnapshot Snapshot(float health) => new PlayerHealthHudSnapshot(
            new PlayerHealthSnapshot(new PlayerId(1), health, 100f, 1, PlayerDamageCause.None, 0), false,
            default, false, 3, CampaignRecoveryPhase.Playing, default, default, 0, false);

        private static Vector2 Logical(Vector2 screen)
        {
            float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(screen.x / 1920f, 2f), Mathf.Log(screen.y / 1080f, 2f), 0.5f));
            return screen / scale;
        }

        private static void Check(List<(string, Rect)> blocks, Vector2 canvas, Vector2 screen)
        {
            var bounds = new Rect(-0.5f, -0.5f, canvas.x + 1f, canvas.y + 1f);
            for (int i = 0; i < blocks.Count; i++)
            {
                Assert.IsTrue(bounds.Contains(blocks[i].Item2.min) && bounds.Contains(blocks[i].Item2.max),
                    blocks[i].Item1 + " fuera del lienzo a " + screen);
                for (int j = i + 1; j < blocks.Count; j++)
                    Assert.IsFalse(blocks[i].Item2.Overlaps(blocks[j].Item2),
                        blocks[i].Item1 + " solapa " + blocks[j].Item1 + " a " + screen);
            }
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

        /// <summary>Todos los campos [SerializeField] de tipo Object de cada MonoBehaviour bajo la raíz del HUD.</summary>
        private static Dictionary<string, Object> References(Transform root)
        {
            var map = new Dictionary<string, Object>();
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!behaviour) continue;
                string key = Path(behaviour.transform) + "#" + System.Array.IndexOf(behaviour.GetComponents<MonoBehaviour>(), behaviour);
                for (var type = behaviour.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                        if (typeof(Object).IsAssignableFrom(field.FieldType)
                            && (field.IsPublic || field.GetCustomAttribute<SerializeField>() != null))
                            map[key + "#" + type.Name + "." + field.Name] = field.GetValue(behaviour) as Object;
            }
            return map;
        }

        private static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;

        private static void Add(List<(string, Rect)> blocks, string name, Component view, Vector2 canvas)
        {
            var rect = view ? view.transform as RectTransform : null;
            if (!rect || !rect.gameObject.activeSelf) return;
            Vector2 size = Vector2.Scale(rect.sizeDelta, rect.localScale);
            if (size.x <= 0f || size.y <= 0f) return;
            Vector2 anchor = Vector2.Scale(rect.anchorMin, canvas);
            Vector2 min = anchor + rect.anchoredPosition - Vector2.Scale(rect.pivot, size);
            blocks.Add((name, new Rect(min, size)));
        }
    }
}
