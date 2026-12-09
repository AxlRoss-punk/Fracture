using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class PlayerStatusView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        private PlayerLifeSnapshot _life;
        private MissionSnapshot _mission;
        private RetrySnapshot _retry;
        private CampaignSnapshot _campaign;
        private string _campaignMessage;
        private bool _bound;
        private bool _healthMode;
        private StoryBackdrop _backdrop;
        public void SetHealthMode(bool health) => _healthMode = health;
        public void SetLife(PlayerLifeSnapshot snapshot) { _life = snapshot; _bound = true; }
        public void SetMission(MissionSnapshot snapshot) => _mission = snapshot;
        public void SetRetry(RetrySnapshot snapshot) => _retry = snapshot;
        public void SetCampaign(CampaignSnapshot snapshot) => _campaign = snapshot;
        public void SetCampaignMessage(string message) => _campaignMessage = message;
        public void Render(double now)
        {
            string campaign = CampaignPresentation.Format(_campaign, now);
            string text = !string.IsNullOrEmpty(campaign) ? campaign
                : _bound ? PlayerStatusPresentation.Format(_life, _mission, _retry, now, _healthMode) : string.Empty;
            if (_healthMode && !string.IsNullOrEmpty(campaign) && _campaign.CanRestart)
                text += " — reiniciar consume una vida del equipo";
            if (!string.IsNullOrEmpty(_campaignMessage)) text += "\n" + _campaignMessage;
            if (_text) _text.text = text;
            // D-067 A8: fondo del final de campaña (imagen «final» por datos o fondo oscuro).
            bool final = _campaign.IsValid && _campaign.State == CampaignState.Final;
            if (final && !_backdrop) _backdrop = StoryBackdrop.Create(transform);
            if (_backdrop) { if (final) _backdrop.Show(StoryBackdropTable.Final); else _backdrop.Hide(); }
        }
        public void Clear()
        {
            _life = default; _mission = default; _retry = default; _bound = false;
            _campaign = default; _campaignMessage = null;
            if (_text) _text.text = string.Empty;
            if (_backdrop) _backdrop.Hide();
        }
    }
}
