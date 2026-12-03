using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineTargetComposition : MonoBehaviour
    {
        [SerializeField] private RaycastManipulationWorld _world;
        [SerializeField] private LocalTargetSelector _selector;
        [SerializeField] private Transform _cameraPivot;
        [SerializeField] private AbilityData _ability;
        [SerializeField] private AbilityData _gravityAbility;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private ManipulableBody[] _initialBodies;
        private ManipulationRegistry _registry;
        public RaycastManipulationWorld World => _world;
        public ManipulableBody[] CaptureInitialBodies() => _initialBodies == null
            ? System.Array.Empty<ManipulableBody>() : (ManipulableBody[])_initialBodies.Clone();
        public Transform CameraPivot => _cameraPivot;
        public AbilityData Ability => _ability;
        public AbilityData GravityAbility => _gravityAbility;
        public PlayerInputReader Input => _input;
        public bool IsReady => isActiveAndEnabled && _registry != null;

        private void OnEnable()
        {
            if (!_world || !_selector || !_cameraPivot || !_input
                || !_ability || !_ability.IsValid || _ability.Kind != AbilityKind.Push
                || !_gravityAbility || !_gravityAbility.IsValid || _gravityAbility.Kind != AbilityKind.Gravity)
            {
                Debug.LogError("OfflineTargetComposition requiere mundo, selector, pivote, entrada y datos de empuje/gravedad válidos.", this);
                enabled = false;
                return;
            }
            _registry = new ManipulationRegistry();
            if (_initialBodies != null)
                foreach (ManipulableBody body in _initialBodies)
                    if (body)
                        _registry.Register(body);
            _world.Initialize(_registry);
            _selector.Initialize(_world, _cameraPivot, _ability);
            _input.SelectedAbilityChanged += OnSelectedAbilityChanged;
            OnSelectedAbilityChanged(_input.SelectedAbility);
        }

        private void OnSelectedAbilityChanged(AbilityKind kind)
        {
            _selector.SetSuppressed(kind == AbilityKind.Wind || kind == AbilityKind.None || !_input.IsAbilityAvailable(kind));
            _selector.SetAbility(kind == AbilityKind.Gravity ? _gravityAbility : _ability);
            _selector.SetHighlightQuery(kind == AbilityKind.Magnetism
                ? (System.Func<Vector3, Vector3, Component>)QueryMagneticHighlight : null);
        }

        private OfflineMagnetismComposition _magnetism;

        /// <summary>En las escenas el magnetismo vive junto al driver, no junto al selector: el driver lo enlaza.</summary>
        public void BindMagnetism(OfflineMagnetismComposition magnetism) => _magnetism = magnetism;

        private Component QueryMagneticHighlight(Vector3 origin, Vector3 forward)
        {
            var magnetism = _magnetism ? _magnetism : GetComponent<OfflineMagnetismComposition>();
            return magnetism ? magnetism.QueryHighlightTarget(origin, forward) : null;
        }

        private void OnDisable()
        {
            if (_input)
                _input.SelectedAbilityChanged -= OnSelectedAbilityChanged;
            if (_registry == null)
                return;
            if (_selector)
                _selector.ClearWorld();
            if (_world)
                _world.Release();
            _registry.Dispose();
            _registry = null;
        }
    }
}
