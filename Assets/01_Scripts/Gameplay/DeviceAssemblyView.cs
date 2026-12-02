using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.Events;

namespace Fracture.Gameplay
{
    /// <summary>Solo en la cámara local compartida por ambos modos. Lista ID → visual, sin física ni autoridad.</summary>
    [DisallowMultipleComponent]
    public sealed class DeviceAssemblyView : MonoBehaviour
    {
        [Serializable] public sealed class PieceVisual
        {
            public long PieceId;
            public GameObject Visual;
            [NonSerialized] internal bool Captured, Snapping;
            [NonSerialized] internal Vector3 RestPosition, RestScale;
            [NonSerialized] internal float SnapAge;
        }
        [SerializeField] private DeviceAssemblySceneConfig _source;
        [SerializeField] private GameObject _frame;
        [SerializeField] private PieceVisual[] _pieces = Array.Empty<PieceVisual>();
        [SerializeField] private GameObject _assemblyFlash;
        [SerializeField] private DeviceViewData _viewData;
        [SerializeField, Min(0f)] private float _flashSeconds = .5f;
        [SerializeField] private UnityEvent _justAssembled = new UnityEvent();
        private readonly DeviceAssemblyViewCursor _cursor = new DeviceAssemblyViewCursor();
        private readonly DeviceViewSettings _defaults = new DeviceViewSettings();
        private DeviceViewSettings Settings => _viewData && _viewData.Settings != null && _viewData.Settings.IsValid
            ? _viewData.Settings : _defaults;
        private double _flashUntil;
        public bool JustAssembled { get; private set; }
        public event Action Assembled;
        private void OnEnable()
        {
            _cursor.Clear(); RestorePieces(); ClearFlash();
            if (!_source) _source = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_source) { _source.SnapshotChanged += Present; Present(_source.Snapshot); }
            else Present(DeviceAssemblySnapshot.Unrestricted);
        }
        public void Present(DeviceAssemblySnapshot state)
        {
            CapturePieces();
            bool assembled = _cursor.Observe(state, StartSnap);
            if (!_cursor.IsLive) { RestorePieces(); ClearFlash(); }
            if (_frame) _frame.SetActive(state.IsAssembled || state.Count > 0);
            if (_pieces != null) foreach (var slot in _pieces)
                if (slot != null && slot.Visual)
                {
                    bool visible = slot.PieceId > 0 && state.HasPiece((ulong)slot.PieceId);
                    if (!visible) RestorePiece(slot);
                    slot.Visual.SetActive(visible);
                }
            if (assembled)
            {
                JustAssembled = true; _flashUntil = Time.unscaledTimeAsDouble + _flashSeconds;
                if (_assemblyFlash) _assemblyFlash.SetActive(true);
                _justAssembled.Invoke(); Assembled?.Invoke();
            }
            else if (!state.IsAssembled) ClearFlash();
        }
        private void CapturePieces()
        {
            if (_pieces == null) return;
            foreach (var slot in _pieces)
                if (slot != null && slot.Visual && !slot.Captured)
                {
                    slot.RestPosition = slot.Visual.transform.localPosition;
                    slot.RestScale = slot.Visual.transform.localScale;
                    slot.Captured = true;
                }
        }
        private void StartSnap(ulong id)
        {
            if (_pieces == null) return;
            foreach (var slot in _pieces)
                if (slot != null && slot.Visual && slot.Captured && slot.PieceId > 0 && (ulong)slot.PieceId == id)
                { slot.Snapping = true; slot.SnapAge = 0f; ApplySnap(slot); }
        }
        private void ApplySnap(PieceVisual slot)
        {
            var data = Settings;
            float remaining = DeviceViewMotion.SnapRemaining(slot.SnapAge, data.SnapSeconds);
            slot.Visual.transform.localPosition = slot.RestPosition + data.SnapOffset * remaining;
            slot.Visual.transform.localScale = slot.RestScale * (1f - (1f - data.SnapStartScale) * remaining);
            if (remaining == 0f) RestorePiece(slot);
        }
        private static void RestorePiece(PieceVisual slot)
        {
            slot.Snapping = false;
            if (!slot.Captured || !slot.Visual) return;
            slot.Visual.transform.localPosition = slot.RestPosition;
            slot.Visual.transform.localScale = slot.RestScale;
        }
        private void RestorePieces()
        {
            if (_pieces != null) foreach (var slot in _pieces) if (slot != null) RestorePiece(slot);
        }
        private void Update()
        {
            if (JustAssembled && Time.unscaledTimeAsDouble >= _flashUntil) ClearFlash();
            if (_pieces != null) foreach (var slot in _pieces)
                if (slot != null && slot.Visual && slot.Snapping) { slot.SnapAge += Time.deltaTime; ApplySnap(slot); }
        }
        private void ClearFlash() { JustAssembled = false; if (_assemblyFlash) _assemblyFlash.SetActive(false); }
        private void OnDisable() { if (_source) _source.SnapshotChanged -= Present; _cursor.Clear(); RestorePieces(); ClearFlash(); }
    }
}
