using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>En la cámara de Composicion_Red, nunca en Avatar_Red. Lee fotos después de Render, sin RPC ni predicción.</summary>
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class NetDeviceView : MonoBehaviour
    {
        [SerializeField] private DeviceMotionView _view;
        [SerializeField] private DeviceEmitterView _emitter;
        private NetPlayer _local;
        private NetAbilities _abilities;
        private NetLife _life;
        private CharacterController _controller;
        private NetworkRunner _runner;
        private NetworkId _id;
        private NetMissionState _mission;
        private ulong _deviceEpoch;
        private int _generation;
        private readonly NetPushVfxCursor _push = new NetPushVfxCursor();
        private readonly NetPushVfxCursor _gravity = new NetPushVfxCursor();
        private readonly DeviceConfirmationCursor _magnetic = new DeviceConfirmationCursor();
        private readonly DeviceConfirmationCursor _wind = new DeviceConfirmationCursor();

        private void LateUpdate()
        {
            var gateway = FusionSessionGateway.Active;
            var local = gateway ? gateway.LocalAvatar : null;
            if (!local || !local.Object || !local.Object.IsValid || !local.HasInputAuthority || !local.Runner
                || (gateway.Campaign && gateway.Campaign.IsActive && local.CampaignEpoch != gateway.Campaign.Snapshot.Epoch))
            { Clear(); return; }
            var abilities = local.GetComponent<NetAbilities>();
            var life = local.GetComponent<NetLife>();
            var mission = NetMissionState.Current;
            // Esperar una base coherente antes de observar cualquier propiedad replicada.
            if (!abilities || !abilities.Object || !abilities.Object.IsValid
                || (life && (!life.Object || !life.Object.IsValid))
                || (mission && (!mission.Object || !mission.Object.IsValid || mission.Runner != local.Runner)))
            { Clear(); return; }
            ulong deviceEpoch = abilities.DeviceSnapshot.Epoch;
            int generation = life ? life.LifeGeneration : 0;
            if (_local != local || _runner != local.Runner || _id != local.Object.Id || _mission != mission
                || _deviceEpoch != deviceEpoch || _generation != generation)
            {
                Clear();
                _local = local; _runner = local.Runner; _id = local.Object.Id; _abilities = abilities;
                _life = life; _controller = local.GetComponent<CharacterController>();
                _mission = mission; _deviceEpoch = deviceEpoch; _generation = generation;
            }
            bool downed = _life && _life.IsDowned;
            bool active = !downed && _local.CampaignReady && (!_mission || !_mission.Completed);
            if (_view)
            {
                // Igual que Offline: velocidad realmente aplicada por Move, también contra una pared.
                Vector3 velocity = active && _controller && _controller.enabled ? _controller.velocity : Vector3.zero;
                _view.SetMotion(_local.transform.InverseTransformDirection(velocity), downed);
            }
            if (_emitter) _emitter.Present(PlayerSyncCallbacks.LocalSelectedAbility, _abilities.DeviceSnapshot,
                _view ? _view.Settings.EmissionIntensity : 0f);

            // Los ticks de recarga avanzan SOLO al aceptar. LastResultReason también cambia por rechazos,
            // y la selección puede haber cambiado antes de recibir la confirmación: ninguno identifica un uso.
            ulong restart = _mission ? _mission.RestartCount : 0;
            bool push = _push.Observe(restart, _abilities.PushReadyTick, _runner.Tick.Raw,
                _runner.DeltaTime, _abilities.PushCooldown, active);
            bool gravity = _gravity.Observe(restart, _abilities.GravityReadyTick, _runner.Tick.Raw,
                _runner.DeltaTime, _abilities.GravityCooldown, active);
            bool magnetic = _magnetic.Observe(restart, _abilities.MagneticResultVersion,
                (MagneticReason)_abilities.MagneticResultReason == MagneticReason.Accepted, active);
            var windWorld = NetWindWorld.ForRunner(_runner);
            ulong windEpoch = windWorld && windWorld.Object && windWorld.Object.IsValid ? windWorld.Epoch : _abilities.WindResultEpoch;
            bool wind = _wind.Observe(windEpoch, _abilities.WindResultVersion,
                _abilities.WindResultEpoch == windEpoch && (WindReason)_abilities.WindResultReason == WindReason.Accepted, active);
            if ((push || gravity || magnetic || wind) && _view) _view.Confirm();
        }
        private void Clear()
        {
            _push.Reset(); _gravity.Reset(); _magnetic.Reset(); _wind.Reset();
            _local = null; _abilities = null; _life = null; _controller = null; _runner = null; _mission = null;
            _id = default; _deviceEpoch = 0; _generation = 0;
            if (_view) _view.ResetPresentation();
            if (_emitter) _emitter.Present(AbilityKind.None, default, 0f);
        }
        private void OnEnable() => Clear();
        private void OnDisable() => Clear();
    }
}
