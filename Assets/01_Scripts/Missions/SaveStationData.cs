using System;
using UnityEngine;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Campaign/Save Station")]
    public sealed class SaveStationData : ScriptableObject
    {
        [SerializeField] private ulong _stationId;
        [SerializeField] private string _stationName;
        [SerializeField] private SafeRestoreProfileData _restoreProfile;
        [SerializeField] private float _holdSeconds = 1f, _range = 2.5f;
        public ulong StationId => _stationId;
        public string StationName => _stationName;
        public float HoldSeconds => _holdSeconds;
        public float Range => _range;
        public SafeRestoreProfileData RestoreProfile => _restoreProfile;
        public CampaignSafeRestoreProfile Capture()
        {
            if (!_restoreProfile || !float.IsFinite(_holdSeconds) || _holdSeconds <= 0
                || !float.IsFinite(_range) || _range <= 0) throw new ArgumentException("Estación sin datos válidos.");
            return _restoreProfile.Capture(_stationId, _stationName);
        }
    }
}
