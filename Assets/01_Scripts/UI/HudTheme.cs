using UnityEngine;

namespace Fracture.UI
{
    /// <summary>
    /// D-065: estilo del HUD de líneas finas (solo presentación). Si no hay asset en Resources se usan
    /// estos valores por defecto. <see cref="Enabled"/> es el interruptor de salida segura: en falso,
    /// el HUD se queda exactamente como está en la escena.
    /// </summary>
    [CreateAssetMenu(menuName = "Fracture/HUD/Tema D-065", fileName = ResourceName)]
    public sealed class HudTheme : ScriptableObject
    {
        public const string ResourceName = "HudTheme_D065";
        [SerializeField] private bool _enabled = true;
        [SerializeField] private Color _line = new Color32(0x2E, 0xC4, 0xB6, 0xFF);
        [SerializeField] private Color _alert = new Color32(0xE6, 0x39, 0x46, 0xFF);
        [SerializeField] private Color _text = new Color32(0xE6, 0xE4, 0xDE, 0xFF);
        [SerializeField] private Color _panel = new Color32(0x1A, 0x1D, 0x22, 0x9E);
        [SerializeField] private Color _dim = new Color32(0x8A, 0x90, 0x96, 0xFF);
        [SerializeField, Min(0f)] private float _lineWidth = 1.5f;
        [SerializeField, Min(0f)] private float _margin = 24f;

        public bool Enabled => _enabled;
        public Color Line => _line;
        /// <summary>Alerta, daño y poder activo (el usuario eligió rojo para el activo).</summary>
        public Color Alert => _alert;
        public Color Text => _text;
        public Color Panel => _panel;
        public Color Dim => _dim;
        public float LineWidth => _lineWidth;
        public float Margin => _margin;

        private static HudTheme _cached;
        public static HudTheme Current
        {
            get
            {
                if (_cached) return _cached;
                _cached = Resources.Load<HudTheme>(ResourceName);
                if (!_cached) { _cached = CreateInstance<HudTheme>(); _cached.hideFlags = HideFlags.DontSave; }
                return _cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _cached = null;
    }
}
