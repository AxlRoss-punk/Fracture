using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Missions
{
    [DisallowMultipleComponent]
    public sealed class BossUnlockSceneConfig : MonoBehaviour, IBossProgressionSource
    {
        [SerializeField] private BossUnlockData _data;
        [SerializeField] private LevelId _level;
        private IBossProgressionSource _source;
        public LevelId Level => _level;
        public BossProgressionSnapshot Progression => _source?.Progression ?? default;
        public AbilityPermissionSnapshot Permissions => _source?.Permissions ?? default;
        public event Action<AbilityPermissionSnapshot> PermissionsChanged;
        public event Action<BossProgressionSnapshot> ProgressionChanged;
        public BossUnlockEntry[] Capture()
        {
            if (!isActiveAndEnabled || !_data || (_level != LevelId.N1 && _level != LevelId.N2 && _level != LevelId.N3))
                throw new ArgumentException("Falta BossUnlockData o nivel D-058.");
            return _data.Capture();
        }
        public void Bind(IBossProgressionSource source)
        {
            if (_source != null) { _source.PermissionsChanged -= OnPermissions; _source.ProgressionChanged -= OnProgression; }
            _source = source;
            if (_source != null) { _source.PermissionsChanged += OnPermissions; _source.ProgressionChanged += OnProgression; }
            OnPermissions(Permissions); OnProgression(Progression);
        }
        private void OnPermissions(AbilityPermissionSnapshot snapshot) => PermissionsChanged?.Invoke(snapshot);
        private void OnProgression(BossProgressionSnapshot snapshot) => ProgressionChanged?.Invoke(snapshot);
        public static BossUnlockSceneConfig FindFor(Scene scene)
        {
            BossUnlockSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<BossUnlockSceneConfig>(true))
            { if (found) throw new ArgumentException("Más de una configuración de jefes."); found = config; }
            return found;
        }
        private void OnDestroy() => Bind(null);
    }
}
