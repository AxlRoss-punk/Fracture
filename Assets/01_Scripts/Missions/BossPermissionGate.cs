using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>Compuerta D-058; el collider estático y su visual se montan en escena.</summary>
    [DisallowMultipleComponent]
    public sealed class BossPermissionGate : MonoBehaviour
    {
        [SerializeField] private BossUnlockSceneConfig _source;
        [SerializeField] private AbilityKind _permission;
        [SerializeField] private GameObject _barrier;
        private void OnEnable()
        { if (_source) { _source.PermissionsChanged += OnPermissions; OnPermissions(_source.Permissions); } }
        private void OnPermissions(AbilityPermissionSnapshot permissions)
        { if (_source && _source.Progression.RunId != 0 && _barrier && _barrier != gameObject) _barrier.SetActive(!permissions.Allows(_permission)); }
        private void OnDisable() { if (_source) _source.PermissionsChanged -= OnPermissions; }
    }
}
