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
        private string _lockedText = string.Empty;
        private bool _selected;
        private bool _insufficientEnergy;
        public void SetEnergy(float energy, float cost) => _insufficientEnergy = energy + 1e-6f < cost;
        public void ClearEnergy() => _insufficientEnergy = false;
        public bool IsLocked => _lockedText.Length != 0;
        public void SetPermission(bool granted, string lockedText = "BLOQUEADO")
        {
            _lockedText = granted ? string.Empty : lockedText;
            if (_selection) _selection.enabled = _selected && !IsLocked;
        }

        public void Configure(float cooldown) => _cooldown = cooldown;
        public void SetState(AbilityState state) => _state = state;
        public void SetSelected(bool selected)
        {
            _selected = selected;
            if (_selection) _selection.enabled = selected && !IsLocked;
        }

        public void Render(double simulationTime)
        {
            if (_cooldownFill)
                _cooldownFill.fillAmount = IsLocked ? 1f : HudPresentation.Fill(_state.ReadyAt, simulationTime, _cooldown);
            if (_seconds)
                _seconds.text = IsLocked ? _lockedText : _state.ReadyAt > simulationTime
                    ? HudPresentation.Seconds(HudPresentation.Remaining(_state.ReadyAt, simulationTime))
                    : _insufficientEnergy ? "Energía insuficiente" : string.Empty;
        }
    }
}
