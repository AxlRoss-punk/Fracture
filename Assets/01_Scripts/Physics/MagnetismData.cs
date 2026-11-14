using UnityEngine;

namespace Fracture.Physics
{
    [CreateAssetMenu(menuName = "Fracture/Magnetism Data")]
    public sealed class MagnetismData : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float _range = 10f;
        [SerializeField, Min(0.1f)] private float _radius = 8f;
        // Newtons: una caja de 25 kg acelera como máximo 12 m/s² antes del tope de velocidad.
        [SerializeField, Min(1f)] private float _pairForce = 300f;
        [SerializeField, Min(1f)] private float _maxForce = 450f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 6f;
        [SerializeField, Min(1)] private int _chargesPerSign = 2;
        // Punto de captura = centro de la caja; colocar el anclaje en un hueco libre de sólidos.
        [SerializeField, Min(0.01f)] private float _captureRadius = 0.65f;
        [SerializeField, Min(0.1f)] private float _captureSpeed = 6f;
        // Hipótesis de balance reservada, sin activar caducidad en F5-MAG.
        [SerializeField, Min(0f)] private float _alternativeDurationSeconds = 12f;
        public float AlternativeDurationSeconds => _alternativeDurationSeconds;
        public bool ExpirationEnabled => false;
        public MagnetismSettings Settings => new MagnetismSettings(_range, _radius, _pairForce,
            _maxForce, _maxSpeed, _chargesPerSign, _captureRadius, _captureSpeed);
        public bool IsValid
        {
            get
            {
                try { _ = Settings; return _alternativeDurationSeconds >= 0f
                    && !float.IsInfinity(_alternativeDurationSeconds); }
                catch (System.ArgumentException) { return false; }
            }
        }
    }
}
