using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    // Después de FpsCameraPresentation.LateUpdate: consulta la orientación visible del frame.
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class LocalTargetSelector : MonoBehaviour
    {
        private IManipulationWorld _world;
        private Transform _cameraPivot;
        private AbilityData _ability;
        private Func<Vector3, Vector3, Component> _highlightQuery;
        private bool _suppressed;
        public void SetSuppressed(bool suppressed) { _suppressed = suppressed; if (suppressed) SetCurrent(default); }
        public TargetQueryResult Current { get; private set; }
        public IManipulable CurrentTarget => Current.Target;
        public event Action<TargetSelectionChanged> TargetSelectionChanged;
        public Component CurrentHighlightTarget { get; private set; }
        public event Action<Component> HighlightTargetChanged;

        /// <summary>Consulta visual opcional (magnetismo). Conserva NoTarget para la retícula/HUD.</summary>
        public void SetHighlightQuery(Func<Vector3, Vector3, Component> query)
        {
            _highlightQuery = query;
            SetCurrent(default);
        }

        public void Initialize(IManipulationWorld world, Transform cameraPivot, AbilityData ability)
        {
            if (world == null || !cameraPivot || !ability || !ability.IsValid)
                throw new ArgumentException("La selección requiere mundo, pivote y habilidad válidos.");
            ClearWorld();
            _world = world;
            _cameraPivot = cameraPivot;
            _ability = ability;
        }

        public void SetAbility(AbilityData ability)
        {
            if (!ability || !ability.IsValid)
                throw new ArgumentException("Habilidad inválida.", nameof(ability));
            _ability = ability;
            SetCurrent(default);
        }

        private void LateUpdate() => RefreshSelection();

        /// <summary>Actualiza presentación; también permite verificar transiciones sin simular frames.</summary>
        public void RefreshSelection()
        {
            if (_suppressed || !isActiveAndEnabled || _world == null || !_cameraPivot || !_ability || !_ability.IsValid
                || (_world is UnityEngine.Object unityWorld && !unityWorld))
            {
                SetCurrent(default);
                return;
            }
            if (_highlightQuery != null)
            {
                SetCurrent(default, _highlightQuery(_cameraPivot.position, _cameraPivot.forward));
                return;
            }
            var query = new TargetQuery(_cameraPivot.position, _cameraPivot.forward,
                _ability.Range, _ability.Capability);
            SetCurrent(_world.Query(query));
        }

        private void SetCurrent(TargetQueryResult result)
            => SetCurrent(result, result.Target as Component);

        private void SetCurrent(TargetQueryResult result, Component highlightTarget)
        {
            TargetQueryResult previous = Current;
            Current = result;
            // Mover el punto de impacto sobre el mismo cuerpo no genera eventos por frame.
            if (previous.TargetId != result.TargetId || previous.Reason != result.Reason)
                TargetSelectionChanged?.Invoke(new TargetSelectionChanged(previous, result));
            if (!ReferenceEquals(CurrentHighlightTarget, highlightTarget))
            {
                CurrentHighlightTarget = highlightTarget;
                HighlightTargetChanged?.Invoke(highlightTarget);
            }
        }

        public void ClearWorld()
        {
            _world = null;
            _highlightQuery = null;
            SetCurrent(default);
        }

        private void OnDisable() => SetCurrent(default);
    }
}
