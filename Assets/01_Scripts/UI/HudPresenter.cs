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
        [SerializeField] private InteractionPromptView _interaction;
        private Func<double> _simulationTime;

        public void SetMission(MissionSnapshot snapshot) { if (_objective) _objective.Show(snapshot); }
        public void SetInteraction(string displayName, ObjectiveSnapshot state)
        {
            if (_interaction) _interaction.Show(displayName, state);
        }

        public void Bind(Func<double> simulationTime, float pushCooldown, float gravityCooldown)
        {
            _simulationTime = simulationTime ?? throw new ArgumentNullException(nameof(simulationTime));
            if (_push) _push.Configure(pushCooldown);
            if (_gravity) _gravity.Configure(gravityCooldown);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_interaction) _interaction.Clear();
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
            if (_message) _message.Render(Time.unscaledTimeAsDouble);
        }

        public void Unbind()
        {
            _simulationTime = null;
            if (_push) { _push.SetState(default); _push.SetSelected(false); _push.Render(0); }
            if (_gravity) { _gravity.SetState(default); _gravity.SetSelected(false); _gravity.Render(0); }
            SetTarget(default);
            if (_message) _message.Clear();
            if (_objective) _objective.Clear();
            if (_interaction) _interaction.Clear();
        }
    }
}
