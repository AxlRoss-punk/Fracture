using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Player Health Data")]
    public sealed class PlayerHealthData : ScriptableObject
    {
        [SerializeField] private float _maximum = 100;
        [SerializeField] private float _captureDamage = 25;
        [SerializeField] private float _captureInterval = 1.25f;
        [SerializeField] private float _invulnerability = 1;
        [SerializeField] private float _individualHealth = 50;
        [SerializeField] private float _downedSeconds = 1.5f;
        [SerializeField] private float _graceSeconds = 3;
        [SerializeField] private float _gameOverSeconds = 5;
        public PlayerHealthSettings Capture() => new PlayerHealthSettings(_maximum, _captureDamage, _captureInterval,
            _invulnerability, _individualHealth, _downedSeconds, _graceSeconds, _gameOverSeconds);
        public void ValidateLife(PlayerLifeData life)
        {
            var s = Capture();
            if (!life || !life.IsValid || life.DownedDuration != s.DownedSeconds || life.GraceDuration != s.GraceSeconds
                || life.CheckpointHold != 1.5f || life.RestartHold != 4)
                throw new ArgumentException("Health requiere PlayerLifeData coherente (derribo, gracia y R 1,5/4 s).");
        }
        public ulong CombineSignature(ulong previous)
            => Capture().CombineSignature(previous);
    }
}
