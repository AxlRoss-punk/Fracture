using Fracture.Contracts;
using Fracture.UI;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Opt-in en cada jugador de red. Un solo camino local para empujes propios y del compañero.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(NetAbilities))]
    public sealed class NetPushAbilityVfx : MonoBehaviour
    {
        private NetAbilities _abilities;
        private NetMissionState _mission;
        private NetworkRunner _runner;
        private NetworkId _sourceId;
        private readonly NetPushVfxCursor _cursor = new NetPushVfxCursor();
        private void Awake() => _abilities = GetComponent<NetAbilities>();

        // Igual que Gravedad, leer después de Render y nunca desde FixedUpdateNetwork ni eventos del host.
        private void LateUpdate()
        {
            if (!_abilities || !_abilities.Object || !_abilities.Object.IsValid || !_abilities.Runner)
            { Clear(); return; }
            var mission = NetMissionState.Current;
            if (_runner != _abilities.Runner || _sourceId != _abilities.Object.Id || _mission != mission)
            {
                _cursor.Reset();
                _runner = _abilities.Runner; _sourceId = _abilities.Object.Id; _mission = mission;
            }
            // Un estado de misión aún sin enlazar no aporta una base de reinicio fiable.
            if (_mission && (!_mission.Object || !_mission.Object.IsValid || _mission.Runner != _runner))
            { _cursor.Reset(); return; }
            ulong restartCount = _mission ? _mission.RestartCount : 0;
            NetworkObject target = _abilities.LastPushTarget;
            bool targetValid = target && target.IsValid && target.Runner == _runner;
            if (_cursor.Observe(restartCount, _abilities.PushReadyTick, _runner.Tick.Raw,
                _runner.DeltaTime, _abilities.PushCooldown, targetValid))
                AbilityVfx.Emit(AbilityKind.Push, target);
        }

        private void Clear()
        { _cursor.Reset(); _mission = null; _runner = null; _sourceId = default; }
        private void OnDisable() => Clear();
    }
}
