using System;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Solo replica el intervalo visual. ManipulableBody y el host conservan toda la física.</summary>
    [RequireComponent(typeof(ManipulableBody)), DisallowMultipleComponent]
    public sealed class NetGravityState : NetworkBehaviour, IGravityStateSource
    {
        [Networked] public double GravityExpiresAt { get; set; }
        [Networked] public float GravityDuration { get; set; }
        private ManipulableBody _body;
        private bool _spawned;
        private GravityEffectState _shown;
        public double SimulationTime => _spawned ? (double)Runner.Tick.Raw * Runner.DeltaTime : 0d;
        public GravityEffectState GravityState => _spawned
            ? new GravityEffectState(GravityDuration > 0f && GravityExpiresAt > SimulationTime, GravityExpiresAt, GravityDuration)
            : default;
        public event Action<GravityEffectState> GravityStateChanged;

        public override void Spawned()
        {
            _spawned = true;
            _body = GetComponent<ManipulableBody>();
            if (HasStateAuthority)
            {
                _body.GravityStateChanged += Publish;
                Publish(_body.GravityState);
            }
            Present(); // incluye gravedad ya activa al entrar tarde
        }

        private void Publish(GravityEffectState state)
        {
            if (!_spawned || Object == null || !Object.IsValid) return;
            GravityExpiresAt = state.IsActive ? state.ExpiresAt : 0d;
            GravityDuration = state.IsActive ? state.Duration : 0f;
        }

        public override void Render() => Present();

        private void Present()
        {
            GravityEffectState state = GravityState;
            if (state.IsActive == _shown.IsActive && state.ExpiresAt == _shown.ExpiresAt && state.Duration == _shown.Duration) return;
            _shown = state;
            GravityStateChanged?.Invoke(state);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_body != null) _body.GravityStateChanged -= Publish;
            _spawned = false;
            if (_body != null) _body.RestoreGravity(); // sin publicar sobre un NetworkObject ya retirado
            Present();
        }
    }
}
