using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    /// <summary>Configuración común, fuera de las composiciones. Solo el adaptador activo publica o recoge.</summary>
    [DisallowMultipleComponent]
    public sealed class DeviceAssemblySceneConfig : MonoBehaviour, IDeviceAssemblyStateSource
    {
        [SerializeField] private DeviceAssemblyData _data;
        [SerializeField] private LevelId _level = LevelId.N1;
        private DeviceAssemblyCatalog _catalog;
        private object _owner;
        private Func<DevicePickupRequest, DevicePickupReason> _collect;
        private DeviceAssemblySnapshot _snapshot;
        private static ulong _epoch;
        public DeviceAssemblyCatalog Catalog => _catalog ?? (_data ? _catalog = _data.CreateCatalog() : null);
        public LevelId Level => _level;
        public bool BlockingEnabled => _data && _data.BlockingEnabled;
        public AudioClip GetFeedbackClip(DeviceFeedbackKind kind) => _data ? _data.GetFeedbackClip(kind) : null;
        public DeviceAssemblySnapshot Snapshot => _owner != null ? _snapshot
            : new DeviceAssemblySnapshot(BlockingEnabled ? Catalog : null, _level, 0, BlockingEnabled,
                BlockingEnabled ? Catalog.InitialPieces(_level) : null);
        public event Action<DeviceAssemblySnapshot> SnapshotChanged;

        public static ulong NextEpoch(ulong after = 0) { _epoch = checked(Math.Max(_epoch, after) + 1); return _epoch; }
        public DeviceAssemblyRules CreateRules() => new DeviceAssemblyRules(BlockingEnabled ? Catalog : null,
            _level, NextEpoch(), BlockingEnabled);

        public void Bind(object owner, DeviceAssemblySnapshot initial, Func<DevicePickupRequest, DevicePickupReason> collect)
        {
            if (owner == null || (_owner != null && !ReferenceEquals(_owner, owner)))
                throw new InvalidOperationException("El dispositivo ya tiene otro escritor.");
            _owner = owner; _collect = collect; Publish(owner, initial);
        }
        public void Publish(object owner, DeviceAssemblySnapshot state)
        {
            if (!ReferenceEquals(_owner, owner)) return;
            _snapshot = state; SnapshotChanged?.Invoke(state);
        }
        public void Release(object owner)
        {
            if (!ReferenceEquals(_owner, owner)) return;
            _owner = null; _collect = null; SnapshotChanged?.Invoke(Snapshot);
        }
        public DevicePickupReason TryCollect(in DevicePickupRequest request)
            => _collect != null ? _collect(request) : DevicePickupReason.Unavailable;

        public static DeviceAssemblySceneConfig FindFor(Scene scene)
        {
            DeviceAssemblySceneConfig found = null;
            // Las composiciones están inactivas en la escena guardada. No depender de OnEnable.
            foreach (var config in FindObjectsByType<DeviceAssemblySceneConfig>(FindObjectsInactive.Include))
            {
                if (config.gameObject.scene != scene || !config.enabled) continue;
                if (found) throw new InvalidOperationException("Debe existir una sola DeviceAssemblySceneConfig por escena.");
                found = config;
            }
            return found;
        }
    }
}
