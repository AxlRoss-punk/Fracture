using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class AbilitySlotView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _selection;
        [SerializeField] private UnityEngine.UI.Image _cooldownFill;
        [SerializeField] private TMPro.TMP_Text _seconds;
        private AbilityState _state;
        private float _cooldown;

        public void Configure(float cooldown) => _cooldown = cooldown;
        public void SetState(AbilityState state) => _state = state;
        public void SetSelected(bool selected)
        {
            if (_selection) _selection.enabled = selected;
        }

        public void Render(double simulationTime)
        {
            if (_cooldownFill)
                _cooldownFill.fillAmount = HudPresentation.Fill(_state.ReadyAt, simulationTime, _cooldown);
            if (_seconds)
                _seconds.text = HudPresentation.Seconds(HudPresentation.Remaining(_state.ReadyAt, simulationTime));
        }
    }
}
