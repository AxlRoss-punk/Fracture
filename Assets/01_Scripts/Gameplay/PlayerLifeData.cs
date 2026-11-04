using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Player Life Data")]
    public sealed class PlayerLifeData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _downedDuration = 1.5f;
        [SerializeField, Min(0f)] private float _graceDuration = 1.5f;
        [SerializeField] private float _minimumHeight = -1f;
        [SerializeField, Min(0.01f)] private float _checkpointHold = 1.5f;
        [SerializeField, Min(0.01f)] private float _restartHold = 4f;
        public float DownedDuration => _downedDuration;
        public float GraceDuration => _graceDuration;
        public float MinimumHeight => _minimumHeight;
        public float CheckpointHold => _checkpointHold;
        public float RestartHold => _restartHold;
        public bool IsValid => ValidValues(_downedDuration, _graceDuration, _minimumHeight, _checkpointHold, _restartHold);

        public static bool ValidValues(float downed, float grace, float minimumHeight, float checkpoint, float restart)
            => ValidDuration(downed) && ValidDuration(grace) && Finite(minimumHeight) && ValidRetryThresholds(checkpoint, restart);
        internal static bool ValidDuration(float value) => Finite(value) && value >= 0f;
        internal static bool ValidRetryThresholds(float checkpoint, float restart)
            => Finite(checkpoint) && checkpoint > 0f && Finite(restart) && restart > checkpoint;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
