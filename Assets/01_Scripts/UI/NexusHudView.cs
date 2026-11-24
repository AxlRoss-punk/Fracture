using System;
using Fracture.Contracts;
using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Solo eventos de estado vigente; enlazar un proxy no reproduce sonidos ni ataques.</summary>
    [DisallowMultipleComponent]
    public sealed class NexusHudView : MonoBehaviour
    {
        [Serializable]
        private sealed class WarningMarker
        {
            public GameObject Icon, MarkedStripe;
            public TMP_Text Label;
            public void Show(bool warning, bool executing, string text)
            {
                if (Icon) Icon.SetActive(warning || executing);
                if (MarkedStripe) MarkedStripe.SetActive(warning || executing);
                if (Label) Label.text = warning || executing ? text : string.Empty;
            }
        }
        [SerializeField] private MonoBehaviour _source;
        [SerializeField] private TMP_Text _phase, _progress, _rejection, _screen, _stun;
        [SerializeField] private WarningMarker _west = new WarningMarker(), _east = new WarningMarker();
        [SerializeField] private WarningMarker _counterweight = new WarningMarker(), _barrier = new WarningMarker(), _defence = new WarningMarker();
        private INexusStateSource _bound;
        private void OnEnable()
        {
            _bound = _source as INexusStateSource;
            if (_bound == null) return;
            _bound.SnapshotChanged += Present;
            if (_bound.HasSnapshot) Present(_bound.Snapshot);
        }
        private void OnDisable()
        { if (_bound != null) _bound.SnapshotChanged -= Present; _bound = null; }
        private void Present(NexusSnapshot state)
        {
            if (_phase) _phase.text = NexusPresentation.Phase(state);
            if (_progress) _progress.text = state.Phase == NexusPhase.F1 ? $"Rejillas: {state.SealedCount}/2" : $"Impactos: {state.Impacts}/2";
            if (_rejection) _rejection.text = NexusPresentation.Rejection(state.Rejection);
            if (_screen) _screen.text = state.Screen == NexusScreen.Cancelled ? "Pantalla: cancelada" : string.Empty;
            if (_stun) _stun.text = state.Stunned ? "NEXUS aturdido" : string.Empty;
            _west.Show(state.WestShutter == NexusShutter.Warning || state.WestShutter == NexusShutter.ClosePending,
                state.WestShutter == NexusShutter.Closed, "Cierre de persiana oeste");
            _east.Show(state.EastShutter == NexusShutter.Warning || state.EastShutter == NexusShutter.ClosePending,
                state.EastShutter == NexusShutter.Closed, "Cierre de persiana este");
            _counterweight.Show(state.CounterweightAction == NexusAction.Warning, state.CounterweightAction == NexusAction.Executing,
                state.Phase == NexusPhase.F1 ? "Elevación del contrapeso K" : "Desplazamiento del contrapeso K");
            _barrier.Show(state.Screen == NexusScreen.Warning, state.Screen == NexusScreen.Rising, "Subida de pantalla");
            _defence.Show(state.DefenceAction == NexusAction.Warning, state.DefenceAction == NexusAction.Executing, "Activación de S2");
        }
    }
}
