using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.Gameplay
{
    /// <summary>D-067 A7: malla de primera persona (brazos). Solo se dibuja si su cámara padre está activa,
    /// es decir, en la vista local; nunca proyecta sombras ni tiene colisión. Solo presentación.</summary>
    [DisallowMultipleComponent]
    public sealed class LocalViewOnlyVisual : MonoBehaviour
    {
        private Renderer[] _renderers;
        private Camera _camera;
        private bool _shown = true;
        public bool Shown => _shown;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _renderers) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (var c in GetComponentsInChildren<Collider>(true)) Destroy(c);
            _camera = GetComponentInParent<Camera>(true);
            Apply();
        }
        private void LateUpdate() => Apply();
        public static bool IsLocalView(Camera camera) => camera && camera.isActiveAndEnabled;
        private void Apply()
        {
            bool show = IsLocalView(_camera);
            if (show == _shown) return;
            _shown = show;
            foreach (var r in _renderers) if (r) r.enabled = show;
        }
    }
}
