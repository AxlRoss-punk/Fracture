using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BaseShotSceneConfig : MonoBehaviour
    {
        [SerializeField] private BaseShotData _data;
        [SerializeField] private MonoBehaviour _world;
        private BaseShotSettings? _settings;
        public BaseShotSettings Settings => _settings ?? (_settings = _data ? _data.Capture() : throw new ArgumentException("Falta BaseShotData.")).Value;
        public IBaseShotWorld World => isActiveAndEnabled && _world && _world.isActiveAndEnabled && _world is IBaseShotWorld world && world.IsConfigured
            ? world : throw new ArgumentException("Falta el mundo autoritativo del disparo inicial.");
        public static BaseShotSceneConfig FindFor(Scene scene)
        {
            BaseShotSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<BaseShotSceneConfig>(true))
            { if (found) throw new ArgumentException("Más de una configuración de disparo inicial."); found = config; }
            return found;
        }
    }
}
