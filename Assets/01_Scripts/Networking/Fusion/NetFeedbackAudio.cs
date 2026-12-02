using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Sonidos provisionales en la sala cooperativa (F4-03). Observa solo el estado replicado y confirmado:
    /// estabilizador activado, victoria, derribo y reaparición del jugador local y sus propias habilidades
    /// (cuando cambia el tick de recarga confirmado por el host). El estado inicial al entrar no suena
    /// (sin sonidos históricos) y un reinicio de misión reajusta las referencias.
    /// </summary>
    public sealed class NetFeedbackAudio : MonoBehaviour
    {
        private NetPlayer _local;
        private NetMissionState _mission;
        private readonly FeedbackAudioHistory _history = new FeedbackAudioHistory();
        private readonly DeviceAudioCursor _deviceAudio = new DeviceAudioCursor();
        private DeviceAssemblySceneConfig _device;
        private bool _report;

        private void Awake()
        {
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
        }

        private void Update()
        {
            // El dispositivo es del equipo: su audio no depende del avatar ni de la vida local.
            if (_mission != NetMissionState.Current)
            {
                UnbindDevice();
                _mission = NetMissionState.Current;
                _history.Reset();
                if (_mission != null)
                {
                    _device = DeviceAssemblySceneConfig.FindFor(_mission.gameObject.scene);
                    if (_device)
                    {
                        _deviceAudio.Observe(_device.Snapshot, DeviceCue);
                        _device.SnapshotChanged += OnDevice;
                    }
                }
            }
            if (_local == null || _local.Object == null || !_local.Object.IsValid)
            {
                _local = null;
                _history.Reset();
                foreach (NetPlayer player in NetPlayer.All)
                    if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority) { _local = player; break; }
                if (_local == null) return;
            }
            NetLife life = _local.GetComponent<NetLife>();
            NetAbilities abilities = _local.GetComponent<NetAbilities>();
            if (_mission == null || life == null || abilities == null
                || life.Object == null || !life.Object.IsValid || abilities.Object == null || !abilities.Object.IsValid) return;
            _history.Observe(_mission.RestartCount, _mission.FirstActivated, _mission.SecondActivated,
                _mission.Completed, life.IsDowned, life.LifeGeneration, abilities.PushReadyTick, abilities.GravityReadyTick, Cue);
        }

        private void OnDevice(DeviceAssemblySnapshot state) => _deviceAudio.Observe(state, DeviceCue);
        private void DeviceCue(DeviceFeedbackKind kind)
        {
            ProvisionalSounds.PlayDevice(kind, _device ? _device.GetFeedbackClip(kind) : null);
            if (_report) Debug.Log("[Sonido] Dispositivo " + kind);
        }
        private void UnbindDevice()
        {
            if (_device) _device.SnapshotChanged -= OnDevice;
            _device = null; _deviceAudio.Clear();
        }
        private void OnDisable() { UnbindDevice(); _mission = null; _local = null; _history.Reset(); }

        private void Cue(SoundCue cue)
        {
            ProvisionalSounds.Play(cue);
            if (_report) Debug.Log("[Sonido] " + cue + " (jugador local " + _local.Object.InputAuthority.PlayerId + ")");
        }
    }
}
