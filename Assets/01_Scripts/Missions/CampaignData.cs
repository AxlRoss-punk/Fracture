using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Campaign Data")]
    public sealed class CampaignData : ScriptableObject, ICampaignCatalog
    {
        [SerializeField] private string _campaignId = "fracture";
        [Tooltip("Valor provisional de P-023; no representa aprobación de A1.")]
        [SerializeField, Min(0f)] private float _victoryCountdownSeconds = 5f;
        [Tooltip("Postura configurable de P-023/A2, pendiente de aprobación.")]
        [SerializeField] private RestartDuringCountdown _restartDuringCountdown = RestartDuringCountdown.RestartsLevel;
        [Tooltip("Plazo local de preparación P-023/A6, provisional y pendiente de aprobación.")]
        [SerializeField, Min(1f)] private float _networkPreparationSeconds = 30f;
        [Tooltip("Incrementar si cambia contenido de red compatible (prefabs, layout o protocolo de juego).")]
        [SerializeField] private string _networkContentVersion = "F5-08a.2";
        [SerializeField] private List<CampaignLevelConfig> _levels = new List<CampaignLevelConfig>();

        public string CampaignId => _campaignId;
        public int Count => _levels?.Count ?? 0;
        public float VictoryCountdownSeconds => _victoryCountdownSeconds;
        public RestartDuringCountdown RestartDuringCountdown => _restartDuringCountdown;
        public float NetworkPreparationSeconds => _networkPreparationSeconds;
        public string NetworkContentVersion => _networkContentVersion;
        public CampaignLevel GetLevel(int index) => _levels[index].Value;
        public int IndexOf(LevelId level)
        {
            for (int i = 0; i < Count; ++i) if (_levels[i] != null && GetLevel(i).Id == level) return i;
            return -1;
        }

        public bool IsValid
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_campaignId) || _campaignId.IndexOf('|') >= 0 || Count == 0
                    || float.IsNaN(_victoryCountdownSeconds) || float.IsInfinity(_victoryCountdownSeconds)
                    || _victoryCountdownSeconds < 0f || !Enum.IsDefined(typeof(RestartDuringCountdown), _restartDuringCountdown)) return false;
                var ids = new HashSet<LevelId>();
                var paths = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < Count; ++i)
                {
                    if (_levels[i] == null) return false;
                    CampaignLevel level = GetLevel(i);
                    if (level.Id == LevelId.None || !Enum.IsDefined(typeof(LevelId), level.Id)
                        || !ids.Add(level.Id) || string.IsNullOrWhiteSpace(level.Name)) return false;
                    if (!string.IsNullOrEmpty(level.ScenePath) && !paths.Add(level.ScenePath)) return false;
                    if (level.Enabled && (string.IsNullOrEmpty(level.ScenePath)
                        || !level.ScenePath.StartsWith("Assets/", StringComparison.Ordinal)
                        || !level.ScenePath.EndsWith(".unity", StringComparison.Ordinal))) return false;
                }
                return GetLevel(0).Id == LevelId.N1 && GetLevel(0).Enabled;
            }
        }
    }
}
