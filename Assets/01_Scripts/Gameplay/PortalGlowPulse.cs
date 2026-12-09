using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>D-067 A5: brillo animado discreto del plano del portal (solo presentación, sin física ni red).</summary>
    [DisallowMultipleComponent]
    public sealed class PortalGlowPulse : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _color = new Color(0.18f, 0.77f, 0.71f, 1f);
        [SerializeField, Range(0f, 1f)] private float _minAlpha = .18f, _maxAlpha = .42f;
        [SerializeField, Min(0.05f)] private float _period = 2.4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;
        public void Configure(Renderer renderer, Color color) { _renderer = renderer; _color = color; }
        public static float Alpha(float time, float period, float min, float max)
            => Mathf.Lerp(min, max, .5f + .5f * Mathf.Sin(time * Mathf.PI * 2f / period));
        private void LateUpdate()
        {
            if (!_renderer) return;
            _block ??= new MaterialPropertyBlock();
            float a = Alpha(Time.time, _period, _minAlpha, _maxAlpha);
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, new Color(_color.r, _color.g, _color.b, a));
            _block.SetColor(EmissionColor, _color * (a * 2.2f));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
