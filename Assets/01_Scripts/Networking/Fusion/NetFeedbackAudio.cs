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

        // D-069b: rayo y granada son presentación del mundo (AI/Gameplay no pueden usar UI): el sonido se pone aquí,
        // igual que en OfflineFeedbackAudio. Cada máquina oye lo que muestra.
        private void OnEnable()
        {
            Fracture.AI.GuardianBeamPresenter.Pulsed += OnBeam;
            GrenadeSceneConfig.FlightEnded += OnGrenade;
        }
        private static void OnBeam(Vector3 origin) => ProvisionalSounds.PlayAt(SoundCue.Beam, origin);
        private static void OnGrenade(Vector3 point) => ProvisionalSounds.PlayAt(SoundCue.Grenade, point);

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
            BindAbilities(abilities);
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
        private void OnDisable()
        {
            Fracture.AI.GuardianBeamPresenter.Pulsed -= OnBeam;
            GrenadeSceneConfig.FlightEnded -= OnGrenade;
            UnbindDevice(); BindAbilities(null); _mission = null; _local = null; _history.Reset();
        }

        // D-069b: Magnetismo y Viento llegan por sus resultados replicados del jugador local (NetAbilities solo los
        // emite con autoridad de entrada y nunca reproduce resultados antiguos al entrar).
        private NetAbilities _boundAbilities;
        private void BindAbilities(NetAbilities abilities)
        {
            if (_boundAbilities == abilities) return;
            if (_boundAbilities) { _boundAbilities.MagnetismResolved -= OnMagnetism; _boundAbilities.WindResolved -= OnWind; }
            _boundAbilities = abilities;
            if (_boundAbilities) { _boundAbilities.MagnetismResolved += OnMagnetism; _boundAbilities.WindResolved += OnWind; }
        }
        private void OnMagnetism(MagneticReason reason) { if (reason == MagneticReason.Accepted) Cue(SoundCue.Magnetism); }
        private void OnWind(WindReason reason) { if (reason == WindReason.Accepted) Cue(SoundCue.Wind); }

        private void Cue(SoundCue cue)
        {
            ProvisionalSounds.Play(cue);
            if (_report && _local != null && _local.Object != null) Debug.Log("[Sonido] " + cue + " (jugador local " + _local.Object.InputAuthority.PlayerId + ")");
        }
    }
}
