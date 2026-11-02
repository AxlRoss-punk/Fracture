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
        [SerializeField] private ManipulableBody[] _initialBodies;
        private ManipulationRegistry _registry;
        public RaycastManipulationWorld World => _world;
        public Transform CameraPivot => _cameraPivot;
        public AbilityData Ability => _ability;
        public bool IsReady => isActiveAndEnabled && _registry != null;

        private void OnEnable()
        {
            if (!_world || !_selector || !_cameraPivot || !_ability || !_ability.IsValid)
            {
                Debug.LogError("OfflineTargetComposition requiere mundo, selector, pivote y AbilityData válidos.", this);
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
        }

        private void OnDisable()
        {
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
