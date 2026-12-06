using Fracture.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.UI
{
    /// <summary>Un pool local por composición visible: 12 trazos, un material, sin colliders ni física.</summary>
    [DisallowMultipleComponent]
    public sealed class AbilityVfx : MonoBehaviour
    {
        [SerializeField, Tooltip("Asignar Sprites/Default para conservar el shader en la build.")]
        private Shader _lineShader;
        private static AbilityVfx _current;
        private readonly AbilityVfxQueue _queue = new AbilityVfxQueue();
        private readonly LineRenderer[] _lines = new LineRenderer[AbilityVfxQueue.Capacity];
        private readonly float[] _started = new float[AbilityVfxQueue.Capacity];
        private readonly AbilityVfxCue[] _cues = new AbilityVfxCue[AbilityVfxQueue.Capacity];
        private Material _material;
        private int _next;
        public int PendingCount => _queue.Count;

        private void OnEnable()
        {
            if (_current && _current != this)
            { Debug.LogError("Solo puede haber una presentación AbilityVfx activa.", this); enabled = false; return; }
            _current = this;
        }

        /// <summary>Los adaptadores llaman solo después de confirmar. Una vista ausente descarta, no acumula.</summary>
        public static void Emit(AbilityKind kind, Component target)
        {
            if (!_current || !_current.isActiveAndEnabled || !target || !target.gameObject.activeInHierarchy) return;
            // El primer renderer que se pinta: un rival con malla propia oculta la esfera base (renderer apagado).
            Renderer mesh = null;
            foreach (var candidate in target.GetComponentsInChildren<Renderer>())
                if (candidate.enabled && !(candidate is LineRenderer)) { mesh = candidate; break; }
            Vector3 point = mesh ? mesh.bounds.center + Vector3.up * (mesh.bounds.extents.y + .12f)
                : target.transform.position + Vector3.up * .65f;
            _current.Enqueue(new AbilityVfxCue(kind, point));
        }

        public bool Enqueue(AbilityVfxCue cue) => isActiveAndEnabled && cue.IsValid
            && _queue.Enqueue(new AbilityVfxCue(cue.Kind, cue.Position, Time.unscaledTime));

        private bool EnsurePool()
        {
            if (_material) return true;
            Shader shader = _lineShader ? _lineShader : Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported)
            { Debug.LogError("AbilityVfx necesita el shader Sprites/Default incluido en la build.", this); enabled = false; return false; }
            _material = new Material(shader) { name = "AbilityVfx_Local" };
            for (int i = 0; i < _lines.Length; ++i)
            {
                var go = new GameObject("AbilityVfx_" + i);
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = _material; line.useWorldSpace = false;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                line.numCornerVertices = 2; line.numCapVertices = 2; line.enabled = false;
                _lines[i] = line;
            }
            return true;
        }

        private void LateUpdate()
        {
            if (_queue.Count > 0 && !EnsurePool()) return;
            float now = Time.unscaledTime;
            while (_queue.TryDequeue(out var cue))
            {
                if (!AbilityVfxCue.IsFresh(now - cue.CreatedAt)) continue;
                int slot = _next; _next = (_next + 1) % _lines.Length;
                _cues[slot] = cue; _started[slot] = cue.CreatedAt;
                LineRenderer line = _lines[slot];
                line.transform.position = cue.Position;
                BuildShape(line, cue.Shape); line.enabled = true;
            }
            Camera camera = Camera.main;
            for (int i = 0; i < _lines.Length; ++i)
            {
                LineRenderer line = _lines[i];
                if (!line || !line.enabled) continue;
                float t = (now - _started[i]) / AbilityVfxCue.Duration;
                if (t >= 1f) { line.enabled = false; continue; }
                if (camera) line.transform.rotation = camera.transform.rotation;
                float size = (.30f + .18f * Mathf.Sin(t * Mathf.PI)) * (1f - t * t * t);
                line.transform.localScale = Vector3.one * size;
                line.startWidth = line.endWidth = .045f * (1f - t);
                Color color = _cues[i].Color; color.a = 1f - t;
                line.startColor = line.endColor = color;
            }
        }

        private static void BuildShape(LineRenderer line, AbilityVfxShape shape)
        {
            int count = shape == AbilityVfxShape.Ring ? 20 : shape == AbilityVfxShape.Diamond ? 4
                : shape == AbilityVfxShape.Hexagon ? 6 : 20;
            line.loop = shape != AbilityVfxShape.Wave; line.positionCount = count;
            for (int i = 0; i < count; ++i)
            {
                float phase = i / (float)(shape == AbilityVfxShape.Wave ? count - 1 : count);
                Vector3 point = shape == AbilityVfxShape.Wave
                    ? new Vector3(phase * 2f - 1f, .3f * Mathf.Sin(phase * 4f * Mathf.PI), 0f)
                    : new Vector3(Mathf.Sin(phase * 2f * Mathf.PI), Mathf.Cos(phase * 2f * Mathf.PI), 0f);
                line.SetPosition(i, point);
            }
        }

        private void OnDisable()
        {
            if (_current == this) _current = null;
            _queue.Clear();
            foreach (var line in _lines) if (line) line.enabled = false;
        }
        private void OnDestroy()
        {
            if (!_material) return;
            if (Application.isPlaying) Destroy(_material); else DestroyImmediate(_material);
        }
    }
}
