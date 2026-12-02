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
        [Serializable] public sealed class PieceVisual { public long PieceId; public GameObject Visual; }
        [SerializeField] private DeviceAssemblySceneConfig _source;
        [SerializeField] private GameObject _frame;
        [SerializeField] private PieceVisual[] _pieces = Array.Empty<PieceVisual>();
        [SerializeField] private GameObject _assemblyFlash;
        [SerializeField, Min(0f)] private float _flashSeconds = .5f;
        [SerializeField] private UnityEvent _justAssembled = new UnityEvent();
        private bool _observed;
        private DeviceAssemblySnapshot _previous;
        private double _flashUntil;
        public bool JustAssembled { get; private set; }
        public event Action Assembled;
        private void OnEnable()
        {
            _observed = false; ClearFlash();
            if (!_source) _source = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_source) { _source.SnapshotChanged += Present; Present(_source.Snapshot); }
            else Present(DeviceAssemblySnapshot.Unrestricted);
        }
        public void Present(DeviceAssemblySnapshot state)
        {
            // Entrada tardía/reinicio/enlace: aplicar la foto sin reproducir un ensamblaje histórico.
            bool assembled = _observed && _previous.Epoch != 0 && state.Epoch == _previous.Epoch
                && !_previous.IsAssembled && state.IsAssembled;
            _previous = state; _observed = true;
            if (_frame) _frame.SetActive(state.IsAssembled || state.Count > 0);
            if (_pieces != null) foreach (var slot in _pieces)
                if (slot != null && slot.Visual) slot.Visual.SetActive(slot.PieceId > 0 && state.HasPiece((ulong)slot.PieceId));
            if (assembled)
            {
                JustAssembled = true; _flashUntil = Time.unscaledTimeAsDouble + _flashSeconds;
                if (_assemblyFlash) _assemblyFlash.SetActive(true);
                _justAssembled.Invoke(); Assembled?.Invoke();
            }
            else if (!state.IsAssembled) ClearFlash();
        }
        private void Update() { if (JustAssembled && Time.unscaledTimeAsDouble >= _flashUntil) ClearFlash(); }
        private void ClearFlash() { JustAssembled = false; if (_assemblyFlash) _assemblyFlash.SetActive(false); }
        private void OnDisable() { if (_source) _source.SnapshotChanged -= Present; _observed = false; ClearFlash(); }
    }
}
