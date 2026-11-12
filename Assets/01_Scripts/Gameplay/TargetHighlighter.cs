using System.Collections.Generic;
using UnityEngine;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class TargetHighlighter : MonoBehaviour
    {
        [SerializeField] private LocalTargetSelector _selector;
        [SerializeField] private bool _externalPresentation;
        [SerializeField] private Color _highlightColor = Color.cyan;
        private readonly List<SavedSlot> _slots = new List<SavedSlot>();
        private Component _target;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private sealed class SavedSlot
        {
            public Renderer Renderer;
            public int Index;
            public MaterialPropertyBlock Properties;
        }

        private void OnEnable()
        {
            if (_externalPresentation) return;
            if (!_selector)
            {
                Debug.LogError("TargetHighlighter requiere LocalTargetSelector explícito.", this);
                enabled = false;
                return;
            }
            _selector.TargetSelectionChanged -= OnSelectionChanged;
            _selector.TargetSelectionChanged += OnSelectionChanged;
            Show(_selector.CurrentTarget as Component);
        }

        private void OnSelectionChanged(TargetSelectionChanged change)
            => Show(change.Current.Target as Component);

        private void Show(Component target)
        {
            // Solo un objetivo vivo repetido; Unity iguala a null un objetivo destruido y hay que restaurarlo.
            if (target && target == _target) return;
            Restore();
            if (!target)
                return;
            _target = target;
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; ++i)
                {
                    if (!materials[i] || !materials[i].HasProperty(BaseColor))
                        continue;
                    var saved = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(saved, i);
                    var highlighted = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(highlighted, i);
                    // Un bloque por material tiene prioridad sobre el bloque general del renderer.
                    if (highlighted.isEmpty)
                        renderer.GetPropertyBlock(highlighted);
                    highlighted.SetColor(BaseColor, _highlightColor);
                    _slots.Add(new SavedSlot { Renderer = renderer, Index = i, Properties = saved });
                    renderer.SetPropertyBlock(highlighted, i);
                }
            }
        }

        private void LateUpdate()
        {
            // La referencia Unity detecta destrucción aunque la interfaz del selector aún exista.
            if (!_target || (!_externalPresentation && (!_selector || !_selector.isActiveAndEnabled)))
                Restore();
        }

        /// <summary>La composición de red entrega exclusivamente el objetivo confirmado del jugador local.</summary>
        public void SetTarget(Component target) { if (_externalPresentation) Show(target); }

        private void Restore()
        {
            foreach (SavedSlot slot in _slots)
                if (slot.Renderer)
                {
                    // La emisión pertenece al presentador de gravedad; no rebobinar su estado.
                    var current = new MaterialPropertyBlock();
                    slot.Renderer.GetPropertyBlock(current, slot.Index);
                    if (current.HasColor(EmissionColor))
                    {
                        if (slot.Properties.isEmpty)
                            slot.Renderer.GetPropertyBlock(slot.Properties);
                        slot.Properties.SetColor(EmissionColor, current.GetColor(EmissionColor));
                    }
                    slot.Renderer.SetPropertyBlock(slot.Properties.isEmpty ? null : slot.Properties, slot.Index);
                }
            _slots.Clear();
            _target = null;
        }

        private void OnDisable()
        {
            if (_selector)
                _selector.TargetSelectionChanged -= OnSelectionChanged;
            Restore();
        }
    }
}
