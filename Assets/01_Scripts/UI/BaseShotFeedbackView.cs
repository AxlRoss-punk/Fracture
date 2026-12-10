using Fracture.Contracts;
using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Presentación por aceptación, sin proyectil físico ni efectos de juego.</summary>
    public sealed class BaseShotFeedbackView : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _source;
        [SerializeField] private LineRenderer _tracer;
        [SerializeField] private TMP_Text _stun;
        private IBaseShotFeedbackSource _shots;
        private float _tracerUntil, _stunUntil;
        public void Bind(IBaseShotFeedbackSource source)
        {
            if (_shots != null) _shots.BaseShotResolved -= OnShot;
            _shots = source; if (_shots != null) _shots.BaseShotResolved += OnShot;
        }
        private void OnEnable() { Bind(_source as IBaseShotFeedbackSource); Clear(); }
        private void OnShot(BaseShotResult result, Vector3 origin)
        {
            if (!result.Accepted) return;
            ProvisionalSounds.Play(SoundCue.Shot); // D-069c: misma vista en 1P y 2P (solo el jugador local).
            if (_tracer)
            {
                _tracer.useWorldSpace = true; _tracer.positionCount = 2;
                _tracer.SetPosition(0, origin); _tracer.SetPosition(1, result.Point);
                _tracer.enabled = true; _tracerUntil = Time.unscaledTime + .08f;
            }
            if (_stun && result.Stunned) { _stun.text = "ATURDIDO"; _stunUntil = Time.unscaledTime + .6f; }
        }
        private void Update()
        {
            if (_tracer && Time.unscaledTime >= _tracerUntil) _tracer.enabled = false;
            if (_stun && Time.unscaledTime >= _stunUntil) _stun.text = "";
        }
        private void Clear() { if (_tracer) _tracer.enabled = false; if (_stun) _stun.text = ""; }
        private void OnDisable() { Bind(null); Clear(); }
    }
}
