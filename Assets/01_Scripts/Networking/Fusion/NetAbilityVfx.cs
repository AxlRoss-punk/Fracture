using Fracture.Contracts;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Opt-in en cajas/Centinelas de red. Lee solo estado replicado tras Render, sin predicción.</summary>
    [DisallowMultipleComponent]
    public sealed class NetAbilityVfx : MonoBehaviour
    {
        private NetGravityState _gravity;
        private NetMagnetismBody _magnetic;
        private NetSentinel _sentinel;
        private NetMissionState _mission;
        private readonly AbilityVfxHistory _history = new AbilityVfxHistory();
        private void Awake()
        {
            _gravity = GetComponent<NetGravityState>();
            _magnetic = GetComponent<NetMagnetismBody>();
            _sentinel = GetComponent<NetSentinel>();
        }
        private void LateUpdate()
        {
            bool gravityReady = _gravity && _gravity.Object && _gravity.Object.IsValid;
            bool magneticReady = _magnetic && _magnetic.Object && _magnetic.Object.IsValid;
            bool sentinelReady = _sentinel && _sentinel.Object && _sentinel.Object.IsValid;
            if (!gravityReady && !magneticReady && !sentinelReady)
            { _history.Reset(); _mission = null; return; }
            if (_mission != NetMissionState.Current)
            { _mission = NetMissionState.Current; _history.Reset(); }
            ulong epoch = _mission && _mission.Object && _mission.Object.IsValid ? _mission.RestartCount : 0;
            if (gravityReady)
            {
                if (_history.ObserveGravity(epoch, _gravity.GravityExpiresAt, _gravity.SimulationTime))
                {
                    double age = _gravity.SimulationTime - (_gravity.GravityExpiresAt - _gravity.GravityDuration);
                    if (AbilityVfxCue.IsFresh(age)) AbilityVfx.Emit(AbilityKind.Gravity, this);
                }
            }
            if (magneticReady)
            {
                if (_history.ObserveMagnetism(epoch, _magnetic.Polarity)) AbilityVfx.Emit(AbilityKind.Magnetism, this);
            }
            else if (sentinelReady)
            {
                if (_history.ObserveMagnetism(epoch, _sentinel.AdhesionSign)) AbilityVfx.Emit(AbilityKind.Magnetism, this);
            }
            // Empuje se presenta desde NetPushAbilityVfx en el jugador, con LastPushTarget confirmado.
        }
        private void OnDisable() { _history.Reset(); _mission = null; }
    }
}
