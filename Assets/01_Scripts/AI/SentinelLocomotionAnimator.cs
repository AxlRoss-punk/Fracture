using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    /// <summary>
    /// F5-10.c: animación de locomoción solo visual. Lee el desplazamiento horizontal del transform, que es igual
    /// en Offline (NavMesh) y en los proxies de Fusion (NetworkTransform), y no toca física, IA ni red.
    /// Neutralizado o manipulado no anda (la pose se congela); un salto de posición se trata como reposicionamiento.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SentinelLocomotionAnimator : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        [SerializeField] private Animator _animator;
        [SerializeField] private SentinelStatePresenter _presenter;
        [SerializeField, Tooltip("Velocidad (m/s) a la que el ciclo de andar se reproduce a ritmo 1.")]
        private float _walkReferenceSpeed = 1.25f;
        [SerializeField, Range(0f, 1f)] private float _smoothing = 0.2f;
        [SerializeField, Tooltip("Por encima de esta velocidad (m/s) el desplazamiento es un reposicionamiento, no un paso.")]
        private float _maxLocomotionSpeed = 6f;

        private Vector3 _lastPosition;
        private float _speed;

        /// <summary>Velocidad horizontal suavizada; pura para pruebas.</summary>
        public static float Smooth(float current, Vector3 from, Vector3 to, float deltaTime, float smoothing)
        {
            if (deltaTime <= 0f) return current;
            return Mathf.Lerp(current, HorizontalSpeed(from, to, deltaTime), 1f - Mathf.Pow(Mathf.Clamp01(smoothing), deltaTime * 60f));
        }

        public static float HorizontalSpeed(Vector3 from, Vector3 to, float deltaTime)
        {
            Vector3 delta = to - from; delta.y = 0f;
            return deltaTime > 0f ? delta.magnitude / deltaTime : 0f;
        }

        /// <summary>Un paso de locomoción: 0 si no puede andar o si el salto es un reposicionamiento.</summary>
        public static float Step(float current, Vector3 from, Vector3 to, float deltaTime, float smoothing,
            bool canWalk, float maxSpeed)
        {
            if (!canWalk || HorizontalSpeed(from, to, deltaTime) > maxSpeed) return 0f;
            return Smooth(current, from, to, deltaTime, smoothing);
        }

        public static bool CanWalk(SentinelState state)
            => state != SentinelState.Neutralized && state != SentinelState.Manipulated;

        /// <summary>Ritmo del clip: 1 en reposo y proporcional a la velocidad al andar, acotado.</summary>
        public static float PlaybackRate(float speed, float reference)
            => speed < 0.2f || reference <= 0f ? 1f : Mathf.Clamp(speed / reference, 0.6f, 1.8f);

        private void OnEnable()
        {
            if (!_animator) _animator = GetComponentInChildren<Animator>(true);
            if (!_presenter) _presenter = GetComponent<SentinelStatePresenter>();
            _lastPosition = transform.position;
            _speed = 0f;
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            if (!_animator || !_animator.isActiveAndEnabled) { _lastPosition = position; _speed = 0f; return; }
            bool canWalk = !_presenter || CanWalk(_presenter.State);
            _speed = Step(_speed, _lastPosition, position, Time.deltaTime, _smoothing, canWalk, _maxLocomotionSpeed);
            _lastPosition = position;
            _animator.SetFloat(SpeedId, _speed);
            _animator.speed = canWalk ? PlaybackRate(_speed, _walkReferenceSpeed) : 0f;
        }
    }
}
