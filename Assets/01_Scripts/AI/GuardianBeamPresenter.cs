using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.AI
{
    /// <summary>Solo presentación. Los proxies reciben la misma dirección fijada que la autoridad.</summary>
    [DisallowMultipleComponent]
    public sealed class GuardianBeamPresenter : MonoBehaviour
    {
        [SerializeField] private Material _material;
        private Material _ownedMaterial;
        private LineRenderer _line;
        /// <summary>D-069b: un pulso de rayo mostrado (una vez por pulso; proxies y autoridad igual). Solo presentación.</summary>
        public static event System.Action<Vector3> Pulsed;
        private ulong _shownPulse;
        private float _flashUntil;
        private GuardianBeamSnapshot _snapshot;
        private float _range;
        private LayerMask _mask;
        public void Present(GuardianBeamSnapshot snapshot, ulong tick, float delta, float range, LayerMask mask)
        {
            _snapshot = snapshot; _range = range; _mask = mask;
            if (snapshot.Direction.sqrMagnitude < .001f) _flashUntil = 0;
            if (snapshot.PulseId != _shownPulse)
            {
                _shownPulse = snapshot.PulseId;
                // La entrada tardía no reproduce pulsos antiguos.
                if (snapshot.PulseId != 0 && snapshot.Direction.sqrMagnitude > .001f && tick >= snapshot.PulseTick
                    && (tick - snapshot.PulseTick) * (double)delta <= .2)
                {
                    _flashUntil = Time.unscaledTime + .12f;
                    // D-069b: disparo del rayo en su origen; el sonido lo pone la composición (1P/2P) que escucha el evento.
                    Pulsed?.Invoke(snapshot.Origin);
                }
            }
            Refresh();
        }
        private void EnsureLine()
        {
            if (_line) return;
            var child = new GameObject("GuardianBeam"); child.transform.SetParent(transform, false);
            _line = child.AddComponent<LineRenderer>();
            _line.useWorldSpace = true; _line.positionCount = 2;
            _line.shadowCastingMode = ShadowCastingMode.Off; _line.receiveShadows = false;
            if (!_material)
            {
                // Sprites/Default siempre se incluye en la build (Always Included Shaders); URP/Unlit no lo usa
                // ningún material del proyecto y podría faltar en el Player. El color llega por vértice.
                var shader = Shader.Find("Sprites/Default");
                if (shader) _ownedMaterial = new Material(shader) { name = "D060 Beam (Sprites/Default)" };
            }
            _line.sharedMaterial = _material ? _material : _ownedMaterial;
        }
        private void Update() => Refresh();
        private void Refresh()
        {
            bool flash = Time.unscaledTime < _flashUntil;
            bool visible = _snapshot.Phase == GuardianBeamPhase.Warning || flash;
            if (!visible) { if (_line) _line.enabled = false; return; }
            EnsureLine(); _line.enabled = true;
            _line.startWidth = _line.endWidth = flash ? .085f : .012f;
            _line.startColor = _line.endColor = flash ? Color.white : new Color(1f, .25f, .08f);
            float distance = UnityEngine.Physics.Raycast(_snapshot.Origin, _snapshot.Direction, out var hit,
                _range, _mask, QueryTriggerInteraction.Ignore) ? hit.distance : _range;
            _line.SetPosition(0, _snapshot.Origin); _line.SetPosition(1, _snapshot.Origin + _snapshot.Direction * distance);
        }
        private void OnDisable() { _flashUntil = 0; if (_line) _line.enabled = false; }
        private static void Release(Object value)
        { if (value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); } }
        private void OnDestroy() { Release(_ownedMaterial); if (_line) Release(_line.gameObject); }
    }
}
