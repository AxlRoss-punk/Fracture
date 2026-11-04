using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class Stabilizer : MonoBehaviour, IInteractable
    {
        [SerializeField] private ObjectiveId _objectiveId;
        [SerializeField] private string _displayName = "Estabilizador";
        [SerializeField] private Renderer _renderer;
        [SerializeField] private Color _inactiveColor = Color.red;
        [SerializeField] private Color _progressColor = Color.yellow;
        [SerializeField] private Color _activeColor = Color.green;
        private MissionObjectives _mission;
        private MaterialPropertyBlock _properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        public ObjectiveId Id => _objectiveId;
        public string DisplayName => _displayName;
        public bool IsConfigured => Id.IsValid && _renderer && !string.IsNullOrWhiteSpace(_displayName);
        public bool IsBound => _mission != null;

        public void Bind(MissionObjectives mission) => _mission = mission;
        public ObjectiveSnapshot GetState(PlayerId player) => _mission?.GetState(Id, player) ?? default;
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
            => isActiveAndEnabled && _mission != null ? _mission.TryInteract(Id, interaction)
                : new InteractionResult(Id, InteractionReason.Invalid);
        public void CancelInteraction(PlayerId player, ulong generation)
            => _mission?.CancelInteraction(Id, player, generation);

        public void Present(ObjectiveSnapshot state)
        {
            if (!_renderer) return;
            if (_properties == null) _properties = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_properties);
            Color color = state.IsActivated ? _activeColor
                : state.Progress > 0f ? Color.Lerp(_inactiveColor, _progressColor, state.Progress) : _inactiveColor;
            _properties.SetColor(BaseColor, color);
            _properties.SetColor(ColorProperty, color);
            _renderer.SetPropertyBlock(_properties);
        }
    }
}
