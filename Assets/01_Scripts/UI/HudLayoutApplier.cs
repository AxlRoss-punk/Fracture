using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.UI
{
    /// <summary>
    /// D-065 (solo presentación): al arrancar recoloca y reviste por tipo las vistas existentes del Canvas
    /// del HUD. No edita escenas, no borra ni recrea componentes enlazados y no lee sistemas de juego.
    /// Con <see cref="HudTheme.Enabled"/> en falso no toca nada (salida segura).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudLayoutApplier : MonoBehaviour
    {
        public bool Applied { get; private set; }
        public HudVitalsView Vitals { get; private set; }

        public static void Attach(Component hud)
        {
            if (!hud || !HudTheme.Current.Enabled) return;
            if (!hud.GetComponent<HudLayoutApplier>()) hud.gameObject.AddComponent<HudLayoutApplier>();
        }

        // Start: después de todos los Awake (NetHud crea el panel del compañero en Awake).
        private void Start() => Apply(HudTheme.Current);

        public void Apply(HudTheme theme)
        {
            if (Applied || theme == null || !theme.Enabled) return;
            Applied = true;
            float m = theme.Margin;

            // Arriba izquierda: objetivo, guardado y estado de magnetismo (se quedan arriba).
            Place<CampaignSaveStatusView>(new Vector2(0f, 1f), new Vector2(m, -150f), null);
            // Bloque de estado: con NEXUS es la información del jefe (arriba al centro); si no, magnetismo arriba a la izquierda.
            var nexus = Find<NexusHudView>();
            var magnetism = Find<MagnetismHudView>();
            var state = (nexus ? nexus.transform.parent : magnetism ? magnetism.transform.parent : null) as RectTransform;
            bool boss = nexus && state && state != transform;
            if (boss)
            {
                Set(state, new Vector2(0.5f, 1f), new Vector2(0f, -m), null, new Vector2(0.5f, 1f));
                if (state.TryGetComponent(out VerticalLayoutGroup layout)) layout.childAlignment = TextAnchor.UpperCenter;
                Texts(state, 20f, TextAlignmentOptions.Top);
            }
            else if (state && state != transform)
                Set(state, new Vector2(0f, 1f), new Vector2(m, -236f), null, new Vector2(0f, 1f));

            // Abajo izquierda, de abajo arriba: energía, fila de poderes y salud.
            Place<EnergyHudView>(Vector2.zero, new Vector2(m, m), null);
            var slot = Find<AbilitySlotView>();
            var row = slot ? slot.transform.parent as RectTransform : null;
            if (row && row != transform)
            {
                Set(row, Vector2.zero, new Vector2(m, 96f), null);
                row.localScale = new Vector3(0.62f, 0.62f, 1f);
            }
            var health = Place<PlayerHealthView>(Vector2.zero, new Vector2(m, 236f), new Vector2(820f, 150f));
            if (health)
            {
                Texts(health.transform, 17f, TextAlignmentOptions.BottomLeft);
                Vitals = HudVitalsView.Create((RectTransform)transform, health, theme, new Vector2(m, 182f));
            }

            // Abajo derecha: inventario/arma (ya está) y granada encima.
            var grenade = Place<GrenadeView>(new Vector2(1f, 0f), new Vector2(-m, 300f), new Vector2(560f, 90f));
            if (grenade) Texts(grenade.transform, 18f, TextAlignmentOptions.BottomRight);
            var camouflage = Place<CamouflageView>(new Vector2(1f, 0f), new Vector2(-m, 400f), new Vector2(320f, 40f));
            if (camouflage) Texts(camouflage.transform, 20f, TextAlignmentOptions.BottomRight);

            // Avisos: acción junto a la mira; jefes arriba al centro; aturdido bajo la mira.
            foreach (var notice in GetComponentsInChildren<ActionMessageView>(true))
            {
                var rect = notice.transform as RectTransform;
                if (!rect || rect.parent != transform) continue;
                if (notice.name == "Aviso_Jefes")
                    Set(rect, new Vector2(0.5f, 1f), new Vector2(0f, boss ? -290f : -m), new Vector2(900f, 44f), new Vector2(0.5f, 1f));
                else if (notice.name == "Aviso_Aturdido")
                    Set(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(600f, 40f), new Vector2(0.5f, 0.5f));
                else
                {
                    var dock = notice.GetComponent<HudMessageDock>();
                    if (!dock) dock = notice.gameObject.AddComponent<HudMessageDock>();
                    dock.Configure(m);
                    dock.Dock(false);
                }
            }
            Texts(Find<PlayerStatusView>() ? Find<PlayerStatusView>().transform : null, 28f, null);

            Restyle(theme);
        }

        private void Restyle(HudTheme theme)
        {
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                if (text.color == Color.white) text.color = theme.Text;

            foreach (var slot in GetComponentsInChildren<AbilitySlotView>(true))
                foreach (var image in slot.GetComponentsInChildren<Image>(true))
                {
                    if (image.name == "Seleccion") image.color = theme.Alert;
                    else if (image.name == "Fondo") { image.color = theme.Panel; HudWidgets.Frame(image.rectTransform, theme); }
                    else if (image.name == "Recarga") image.color = new Color(0f, 0f, 0f, 0.55f);
                }

            var energy = Find<EnergyHudView>();
            if (energy)
                foreach (var image in energy.GetComponentsInChildren<Image>(true))
                {
                    if (image.name == "Barra") { image.color = theme.Line; HudWidgets.Segments(image.rectTransform, 10, theme); }
                    else if (image.name == "Fondo") { image.color = theme.Panel; HudWidgets.Frame(image.rectTransform, theme); }
                }

            var reticle = Find<ReticleView>();
            if (reticle)
                foreach (var image in reticle.GetComponentsInChildren<Image>(true))
                    if (image.color == Color.white) image.color = theme.Line;

            var mate = transform.Find("Companero");
            if (mate && mate.TryGetComponent(out Image panel)) { panel.color = theme.Panel; HudWidgets.Frame(panel.rectTransform, theme); }
        }

        private T Find<T>() where T : Component => GetComponentInChildren<T>(true);

        private T Place<T>(Vector2 corner, Vector2 position, Vector2? size) where T : Component
        {
            var view = Find<T>();
            if (view) Set(view.transform as RectTransform, corner, position, size);
            return view;
        }

        private static void Set(RectTransform rect, Vector2 anchor, Vector2 position, Vector2? size, Vector2? pivot = null)
        {
            if (!rect) return;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = position;
            if (size.HasValue) rect.sizeDelta = size.Value;
        }

        private static void Texts(Transform root, float size, TextAlignmentOptions? alignment)
        {
            if (!root) return;
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                text.fontSize = Mathf.Min(text.fontSize, size);
                if (alignment.HasValue) text.alignment = alignment.Value;
            }
        }

        private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
    }
}
