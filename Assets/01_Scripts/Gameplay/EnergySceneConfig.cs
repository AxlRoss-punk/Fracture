using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnergySceneConfig : MonoBehaviour
    {
        [SerializeField] private EnergyData _data;
        [SerializeField] private EnergyWorldData _catalog;
        [SerializeField] private EnergyPickup[] _capsules = Array.Empty<EnergyPickup>();
        public EnergySettings Settings => _data ? _data.Capture() : throw new ArgumentException("Falta EnergyData.");
        public EnergyWorldData Catalog => _catalog;
        public EnergyPickup[] CapturePickups()
        {
            var settings = Settings; var rows = _catalog ? _catalog.Capture() : throw new ArgumentException("Falta EnergyWorldData.");
            var ids = new HashSet<EntityId>(); int count = 0;
            foreach (var row in rows) if (row.Kind == EnergyObjectKind.Capsule) ++count;
            if (_capsules == null || _capsules.Length != count) throw new ArgumentException("Censo de cápsulas incompleto.");
            foreach (var pickup in _capsules)
                if (!pickup || !pickup.enabled || !pickup.gameObject.activeInHierarchy || pickup.gameObject.scene != gameObject.scene
                    || !pickup.IsConfigured(_catalog) || !ids.Add(pickup.ActionTargetId)) throw new ArgumentException("Cápsula ausente, repetida o sin configurar.");
            return (EnergyPickup[])_capsules.Clone();
        }
        public static EnergySceneConfig FindFor(Scene scene)
        {
            EnergySceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<EnergySceneConfig>(true))
            { if (found || !config.isActiveAndEnabled) throw new ArgumentException("Se requiere una sola configuración energética activa."); found = config; }
            return found;
        }
    }
}
