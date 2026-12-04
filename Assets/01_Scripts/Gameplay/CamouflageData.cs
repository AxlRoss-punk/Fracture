using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Balance B7 inicial (ESPECIFICACION §10): 1 s, 2 m/s, alcance ×0,5, detección ×2, bloqueo 1 s.</summary>
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Camouflage Data")]
    public sealed class CamouflageData : ScriptableObject
    {
        [SerializeField] private float _enterSeconds = 1f, _maxSpeed = 2f, _rangeMultiplier = .5f;
        [SerializeField] private float _detectionMultiplier = 2f, _fireLockSeconds = 1f;
        public CamouflageSettings Capture()
            => new CamouflageSettings(_enterSeconds, _maxSpeed, _rangeMultiplier, _detectionMultiplier, _fireLockSeconds);
        public ulong Signature => Capture().CombineSignature(14695981039346656037UL);
    }
}
