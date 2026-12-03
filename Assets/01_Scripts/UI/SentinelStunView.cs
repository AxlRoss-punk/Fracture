using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Rótulo o icono del actor. El productor emite también el vencimiento, sin consultar la IA.</summary>
    public sealed class SentinelStunView : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _source;
        [SerializeField] private GameObject _indicator;
        private IStunStateSource _stun;
        private void OnEnable()
        {
            _stun = _source as IStunStateSource;
            if (_stun != null) { _stun.StunStateChanged += Show; Show(_stun.IsStunned); }
            else Show(false);
        }
        private void Show(bool active) { if (_indicator && _indicator != gameObject) _indicator.SetActive(active); }
        private void OnDisable() { if (_stun != null) _stun.StunStateChanged -= Show; _stun = null; Show(false); }
    }
}
