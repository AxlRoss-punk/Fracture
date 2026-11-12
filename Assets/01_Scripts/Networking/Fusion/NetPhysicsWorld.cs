using System;
using Fracture.Contracts;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Mundo físico del host (F3-05): reutiliza ManipulationRegistry y RaycastManipulationWorld del MVP.
    /// Solo el host lo usa; los clientes reciben la pose de las cajas por NetworkTransform.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetPhysicsWorld : MonoBehaviour
    {
        [SerializeField] private RaycastManipulationWorld _world;
        private ManipulationRegistry _registry;
        private ulong _lastTick;
        private bool _hasTick;

        public static NetPhysicsWorld Instance { get; private set; }
        public IManipulationWorld World => _world;
        public bool IsReady => _registry != null;
        /// <summary>Volumen jugable (hijo BoxCollider); fuera de él, el jugador cae (F3-06c).</summary>
        public Bounds PlayableBounds { get { var volume = GetComponentInChildren<BoxCollider>(); return volume != null ? volume.bounds : new Bounds(Vector3.zero, Vector3.one * 1000f); } }

        private void OnEnable()
        {
            if (_world == null) { Debug.LogError("NetPhysicsWorld requiere un RaycastManipulationWorld.", this); enabled = false; return; }
            Instance = this;
            _registry = new ManipulationRegistry();
            _world.Initialize(_registry);
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (_world != null) _world.Release();
            _registry?.Dispose();
            _registry = null;
            _hasTick = false;
        }

        /// <summary>
        /// Empieza una sesión nueva: recrea el registro y sus relojes. Los ticks de un runner nuevo
        /// empiezan por debajo de los del anterior y, sin esto, se omitirían pasos hasta alcanzarlos.
        /// </summary>
        public void RestartForNewSession()
        {
            if (!isActiveAndEnabled) return;
            _world.Release();
            _registry?.Dispose();
            _registry = new ManipulationRegistry();
            _world.Initialize(_registry);
            _hasTick = false;
            _lastTick = 0;
        }

        public void Register(ManipulableBody body)
        {
            if (_registry != null && body != null) _registry.Register(body);
        }

        public void Unregister(ManipulableBody body)
        {
            if (_registry != null && body != null) _registry.Unregister(body);
        }

        /// <summary>Avanza efectos (duración de la gravedad, recuperación) una sola vez por tick.</summary>
        public void StepOnce(ulong tick, float deltaTime, double time)
        {
            if (_registry == null || deltaTime <= 0f || time < 0d || (_hasTick && tick <= _lastTick)) return;
            _hasTick = true;
            _lastTick = tick;
            _world.Simulate(new SimulationStep(tick, deltaTime, time));
        }
    }
}
