using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private AbilitySlotView _push;
        [SerializeField] private AbilitySlotView _gravity;
        [SerializeField] private ReticleView _reticle;
        [SerializeField] private ActionMessageView _message;
        [SerializeField] private ObjectiveView _objective;
        [SerializeField] private NextStepView _nextStep;
        [SerializeField] private InteractionPromptView _interaction;
        [SerializeField] private PlayerStatusView _status;
        [Serializable] public sealed class DeviceAbilitySlot { public AbilityKind Ability; public AbilitySlotView View; }
        [SerializeField] private DeviceAbilitySlot[] _additionalAbilities = Array.Empty<DeviceAbilitySlot>();
        private readonly DeviceMessageCursor _deviceMessages = new DeviceMessageCursor();
        private ulong _deviceEpoch;
        private Func<double> _simulationTime;
        public void SetDevice(DeviceAssemblySnapshot state)
        {
            if (_deviceEpoch != state.Epoch && _message) _message.Clear();
            _deviceEpoch = state.Epoch;
            if (_push) _push.SetPermission(state.Allows(AbilityKind.Push), DevicePresentation.LockedText(state, AbilityKind.Push));
            if (_gravity) _gravity.SetPermission(state.Allows(AbilityKind.Gravity), DevicePresentation.LockedText(state, AbilityKind.Gravity));
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.SetPermission(state.Allows(slot.Ability), DevicePresentation.LockedText(state, slot.Ability));
            if (_nextStep) _nextStep.SetDevice(state);
            string message = _deviceMessages.Observe(state);
            if (_message && message.Length > 0) _message.ShowText(message, Time.unscaledTimeAsDouble);
            Render();
        }

        public void SetMission(MissionSnapshot snapshot)
        {
            if (_objective) _objective.Show(snapshot);
            if (_nextStep) _nextStep.Show(snapshot);
            if (_status) _status.SetMission(snapshot);
        }
        public void SetLife(PlayerLifeSnapshot snapshot) { if (_status) _status.SetLife(snapshot); }
        public void SetRetry(RetrySnapshot snapshot) { if (_status) _status.SetRetry(snapshot); }
        public void SetCampaign(CampaignSnapshot snapshot) { if (_status) _status.SetCampaign(snapshot); }
        public void SetCampaignMessage(string message) { if (_status) _status.SetCampaignMessage(message); }
        public void SetInteraction(string displayName, ObjectiveSnapshot state)
        {
            if (_interaction) _interaction.Show(displayName, state);
        }

        public void Bind(Func<double> simulationTime, float pushCooldown, float gravityCooldown)
        {
            _simulationTime = simulationTime ?? throw new ArgumentNullException(nameof(simulationTime));
            _deviceMessages.Clear();
            SetDevice(DeviceAssemblySnapshot.Unrestricted);
            if (_push) _push.Configure(pushCooldown);
            if (_gravity) _gravity.Configure(gravityCooldown);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_nextStep) _nextStep.ClearMission();
            if (_interaction) _interaction.Clear();
            if (_status) _status.Clear();
        }

        public void SetState(AbilityState state)
        {
            if (state.Kind == AbilityKind.Push && _push) _push.SetState(state);
            if (state.Kind == AbilityKind.Gravity && _gravity) _gravity.SetState(state);
            Render();
        }

        public void SetSelected(AbilityKind kind)
        {
            if (_push) _push.SetSelected(kind == AbilityKind.Push);
            if (_gravity) _gravity.SetSelected(kind == AbilityKind.Gravity);
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.SetSelected(slot.Ability == kind);
            // Evita mostrar la validez de la habilidad anterior hasta la siguiente consulta.
            SetTarget(default);
        }

        public void SetTarget(TargetQueryResult target)
        {
            if (_reticle) _reticle.Show(target);
        }

        public void ShowResult(ActionResult result)
        {
            if (_simulationTime != null && _message)
                _message.Show(result, Time.unscaledTimeAsDouble);
        }

        private void Update() => Render();
        private void Render()
        {
            if (_simulationTime == null) return;
            double now = _simulationTime();
            if (_push) _push.Render(now);
            if (_gravity) _gravity.Render(now);
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) slot.View.Render(now);
            if (_message) _message.Render(Time.unscaledTimeAsDouble);
            if (_status) _status.Render(now);
        }

        public void Unbind()
        {
            _deviceMessages.Clear();
            SetDevice(DeviceAssemblySnapshot.Unrestricted);
            if (_nextStep) _nextStep.ClearDevice();
            _simulationTime = null;
            if (_push) { _push.SetState(default); _push.SetSelected(false); _push.Render(0); }
            if (_gravity) { _gravity.SetState(default); _gravity.SetSelected(false); _gravity.Render(0); }
            if (_additionalAbilities != null) foreach (var slot in _additionalAbilities)
                if (slot != null && slot.View) { slot.View.SetState(default); slot.View.SetSelected(false); slot.View.Render(0); }
            SetTarget(default);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_nextStep) _nextStep.ClearMission();
            if (_interaction) _interaction.Clear();
            if (_status) _status.Clear();
        }
    }
}
