using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Campaign/Safe Restore Profile")]
    public sealed class SafeRestoreProfileData : ScriptableObject
    {
        [Serializable] public sealed class Mechanism
        {
            public ulong Id, State = 1, Item, Pose;
            public ulong[] AlternativeItems = Array.Empty<ulong>();
            public int Polarity;
            public Vector3 Position, Euler;
            public CampaignMechanismState Capture() => new CampaignMechanismState(Id, State, Item, Polarity, Pose);
        }
        [Serializable] public sealed class Objective
        {
            public ulong Id;
            public ulong[] Requires = Array.Empty<ulong>(), Excludes = Array.Empty<ulong>();
            public Mechanism[] Mechanisms = Array.Empty<Mechanism>();
            public CampaignSavedObjectiveRule Capture()
            {
                var alternatives = new System.Collections.Generic.List<CampaignMechanismState>();
                foreach (var m in Mechanisms) foreach (ulong item in m.AlternativeItems)
                    alternatives.Add(new CampaignMechanismState(m.Id, m.State, item, m.Polarity, m.Pose));
                return new CampaignSavedObjectiveRule(Id, Requires, Excludes, Array.ConvertAll(Mechanisms, m => m.Capture()), alternatives.ToArray());
            }
        }
        [SerializeField] private string _id;
        [SerializeField] private LevelId _level;
        [SerializeField] private bool _isLevelStart;
        [SerializeField] private bool _allowsCompletion = true;
        [SerializeField] private ulong[] _playerPoseIds = new ulong[3];
        [SerializeField] private Vector3[] _playerPositions = new Vector3[3];
        [SerializeField] private float[] _playerYaw = new float[3];
        [SerializeField] private Objective[] _objectives = Array.Empty<Objective>();
        [SerializeField, Tooltip("Mecanismos independientes de objetivos; se admite tanto capturado como sin capturar.")]
        private Mechanism[] _mechanisms = Array.Empty<Mechanism>();
        [SerializeField] private ulong[] _enemies = Array.Empty<ulong>(), _breakables = Array.Empty<ulong>(),
            _capsules = Array.Empty<ulong>(), _rewards = Array.Empty<ulong>();
        public CampaignSafeRestoreProfile Capture(ulong station, string stationName)
            => new CampaignSafeRestoreProfile(_id, stationName, station, _level, _playerPoseIds,
                Array.ConvertAll(_objectives, o => o.Capture()), _enemies, _breakables, _capsules, _rewards,
                _isLevelStart, _allowsCompletion, Array.ConvertAll(_mechanisms, m => m.Capture()), CaptureAlternatives());
        private CampaignMechanismState[] CaptureAlternatives()
        {
            var result = new System.Collections.Generic.List<CampaignMechanismState>();
            foreach (var m in _mechanisms) foreach (ulong item in m.AlternativeItems)
                result.Add(new CampaignMechanismState(m.Id, m.State, item, m.Polarity, m.Pose));
            return result.ToArray();
        }
        public Vector3[] PlayerPositions
        {
            get
            {
                if (_playerPositions == null || _playerPositions.Length != 3 || _playerYaw == null || _playerYaw.Length != 3)
                    throw new ArgumentException("Falta geometría canónica de jugadores.");
                for (int i = 0; i < 3; ++i)
                {
                    if (!Finite(_playerPositions[i]) || !float.IsFinite(_playerYaw[i])) throw new ArgumentException("Pose no finita.");
                    for (int j = i + 1; j < 3; ++j)
                        if (CampaignPoseRules.Overlap(_playerPositions[i], _playerPositions[j])) throw new ArgumentException("Poses de jugadores solapadas.");
                }
                return (Vector3[])_playerPositions.Clone();
            }
        }
        public float[] PlayerYaw => (float[])_playerYaw.Clone();
        public Mechanism[] MechanismPoses
        {
            get
            {
                var result = new System.Collections.Generic.List<Mechanism>();
                foreach (var objective in _objectives) foreach (var mechanism in objective.Mechanisms)
                    result.Add(mechanism);
                result.AddRange(_mechanisms);
                foreach (var mechanism in result)
                {
                    if (!Finite(mechanism.Position) || !Finite(mechanism.Euler)) throw new ArgumentException("Pose de mecanismo no finita.");
                }
                return result.ToArray();
            }
        }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
    }
}
