using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [Serializable]
    public sealed class CampaignLevelConfig
    {
        [SerializeField] private LevelId _levelId;
        [SerializeField] private string _name;
        [SerializeField] private string _scenePath;
        [SerializeField] private bool _final;
        [SerializeField] private bool _enabled;

        public CampaignLevel Value => new CampaignLevel(_levelId, _name, _scenePath, _final, _enabled);
        public CampaignLevelConfig(LevelId levelId, string name, string scenePath, bool final = false, bool enabled = true)
        { _levelId = levelId; _name = name; _scenePath = scenePath; _final = final; _enabled = enabled; }
    }
}
