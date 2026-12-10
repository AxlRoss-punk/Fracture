using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>
    /// Sonidos provisionales de la misión individual (F4-03): empuje y gravedad aceptados, estabilizador activado,
    /// derribo, reaparición y victoria. Escucha los eventos del dominio del MVP; no decide nada ni toca la
    /// simulación. Se engancha cuando el conductor ya tiene sus servicios.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OfflineFeedbackAudio : MonoBehaviour
    {
        [SerializeField] private OfflineSimulationDriver _driver;
        [SerializeField] private PlayerInputReader _input;
        private AbilityService _abilities;
        private PlayerLife _life;
        private MissionDirector _mission;
        private OfflineSimulationDriver _deviceDriver;
        private DeviceAssemblySceneConfig _device;
        private readonly DeviceAudioCursor _deviceAudio = new DeviceAudioCursor();
        private OfflineMagnetismComposition _magnetism;
        private OfflineWindComposition _wind;

        private void Update()
        {
            if (_driver == null || _driver.Abilities == null) return;
            if (_deviceDriver == _driver && _abilities == _driver.Abilities && _life == _driver.Life && _mission == _driver.Mission) return;
            Unsubscribe();
            _deviceDriver = _driver;
            _device = DeviceAssemblySceneConfig.FindFor(_driver.gameObject.scene);
            _deviceAudio.Observe(_driver.DeviceSnapshot, OnDeviceCue);
            _deviceDriver.DeviceChanged += OnDevice;
            // D-069b: Magnetismo y Viento tienen su propia resolución (no pasan por AbilityResolved).
            _magnetism = _driver.GetComponent<OfflineMagnetismComposition>();
            _wind = _driver.GetComponent<OfflineWindComposition>();
            if (_magnetism) _magnetism.Resolved += OnMagnetism;
            if (_wind) _wind.Resolved += OnWind;
            _abilities = _driver.Abilities;
            _life = _driver.Life;
            _mission = _driver.Mission;
            _abilities.AbilityResolved += OnAbility;
            if (_life != null) { _life.PlayerDowned += OnDowned; _life.PlayerRespawned += OnRespawned; }
            if (_mission != null && _mission.IsInitialized)
            {
                _mission.ObjectiveStateChanged += OnObjective;
                _mission.MissionCompleted += OnCompleted;
            }
        }

        private void OnAbility(ActionResult result)
        {
            if (result.Reason != ActionReason.Accepted) return;
            // El tipo de habilidad no viaja en el resultado: el HUD ya conoce la elegida; aquí se distingue por la selección actual.
            ProvisionalSounds.Play(_input != null && _input.SelectedAbility == AbilityKind.Gravity ? SoundCue.Gravity : SoundCue.Push);
        }

        private void OnObjective(ObjectiveStateChanged change)
        {
            if (!change.Previous.IsActivated && change.Current.IsActivated) ProvisionalSounds.Play(SoundCue.Activate);
        }

        private void OnMagnetism(MagneticResolution result) { if (result.Reason == MagneticReason.Accepted) ProvisionalSounds.Play(SoundCue.Magnetism); }
        private void OnWind(WindResolution result) { if (result.Reason == WindReason.Accepted) ProvisionalSounds.Play(SoundCue.Wind); }
        private void OnDowned(PlayerDowned _) => ProvisionalSounds.Play(SoundCue.Down);
        private void OnRespawned(PlayerRespawned _) => ProvisionalSounds.Play(SoundCue.Respawn);
        private void OnCompleted(MissionCompleted _) => ProvisionalSounds.Play(SoundCue.Victory);
        private void OnDevice(DeviceAssemblySnapshot state) => _deviceAudio.Observe(state, OnDeviceCue);
        private void OnDeviceCue(DeviceFeedbackKind kind)
            => ProvisionalSounds.PlayDevice(kind, _device ? _device.GetFeedbackClip(kind) : null);

        private void Unsubscribe()
        {
            if (_deviceDriver != null) _deviceDriver.DeviceChanged -= OnDevice;
            if (_magnetism) _magnetism.Resolved -= OnMagnetism;
            if (_wind) _wind.Resolved -= OnWind;
            _magnetism = null; _wind = null;
            _deviceDriver = null; _device = null; _deviceAudio.Clear();
            if (_abilities != null) _abilities.AbilityResolved -= OnAbility;
            if (_life != null) { _life.PlayerDowned -= OnDowned; _life.PlayerRespawned -= OnRespawned; }
            if (_mission != null) { _mission.ObjectiveStateChanged -= OnObjective; _mission.MissionCompleted -= OnCompleted; }
            _abilities = null; _life = null; _mission = null;
        }

        // D-069b: rayo y granada son presentación del mundo (AI/Gameplay no pueden usar UI): el sonido se pone aquí.
        private void OnEnable() { GuardianBeamPresenter.Pulsed += OnBeam; GrenadeSceneConfig.FlightEnded += OnGrenade; }
        private static void OnBeam(Vector3 origin) => ProvisionalSounds.PlayAt(SoundCue.Beam, origin);
        private static void OnGrenade(Vector3 point) => ProvisionalSounds.PlayAt(SoundCue.Grenade, point);

        private void OnDisable()
        {
            GuardianBeamPresenter.Pulsed -= OnBeam; GrenadeSceneConfig.FlightEnded -= OnGrenade;
            Unsubscribe();
        }
    }
}
