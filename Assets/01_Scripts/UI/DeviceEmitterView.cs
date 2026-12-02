using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Emisor local. Los materiales deben tener Emission habilitado; no crea instancias ni cambia assets.</summary>
    [DisallowMultipleComponent]
    public sealed class DeviceEmitterView : MonoBehaviour
    {
        [SerializeField] private Renderer[] _emitters = Array.Empty<Renderer>();
        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock[] _original;
        private int _baseColor, _legacyColor, _emission;
        private AbilityKind _selected;
        private bool _lit, _presented;
        private float _intensity;
        public static Color ColorFor(AbilityKind kind, DeviceAssemblySnapshot device)
            => kind >= AbilityKind.Push && kind <= AbilityKind.Wind && device.Allows(kind)
                ? new AbilityVfxCue(kind, Vector3.zero).Color : Color.black;

        private void OnEnable()
        {
            _baseColor = Shader.PropertyToID("_BaseColor"); _legacyColor = Shader.PropertyToID("_Color");
            _emission = Shader.PropertyToID("_EmissionColor");
            _block = new MaterialPropertyBlock();
            _original = new MaterialPropertyBlock[_emitters.Length];
            for (int i = 0; i < _emitters.Length; ++i)
                if (_emitters[i]) { _original[i] = new MaterialPropertyBlock(); _emitters[i].GetPropertyBlock(_original[i]); }
            _presented = false; Present(AbilityKind.None, default, 0f);
        }
        public void Present(AbilityKind selected, DeviceAssemblySnapshot device, float intensity)
        {
            if (!isActiveAndEnabled || _block == null) return;
            bool lit = selected >= AbilityKind.Push && selected <= AbilityKind.Wind && device.Allows(selected);
            intensity = float.IsNaN(intensity) || float.IsInfinity(intensity) ? 0f : Mathf.Max(0f, intensity);
            if (_presented && selected == _selected && lit == _lit && intensity == _intensity) return;
            _selected = selected; _lit = lit; _intensity = intensity; _presented = true;
            Color color = ColorFor(selected, device);
            foreach (var emitter in _emitters)
            {
                if (!emitter) continue;
                emitter.GetPropertyBlock(_block);
                _block.SetColor(_baseColor, color); _block.SetColor(_legacyColor, color);
                _block.SetColor(_emission, color * intensity);
                emitter.SetPropertyBlock(_block);
            }
        }
        private void OnDisable()
        {
            if (_original != null) for (int i = 0; i < _original.Length; ++i)
                if (_emitters[i] && _original[i] != null) _emitters[i].SetPropertyBlock(_original[i]);
            _original = null; _block = null; _presented = false;
        }
    }
}
