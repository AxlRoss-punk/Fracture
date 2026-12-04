using Fracture.Contracts;
using Fracture.AI;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Opcional, junto al driver. El driver es el único que avanza este mundo.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineMagnetismComposition : MonoBehaviour
    {
        [SerializeField] private MagnetismHudView _hud;
        private PlayerInputReader _input;
        private MagnetismSimulation _simulation;
        public bool ApplyGrenade(MagnetismBody body, MagneticPolarity sign)
            => _simulation != null && _simulation.ApplyGrenade(body, sign);
        private ISimulationClock _clock;
        private OfflineSimulationDriver _driver;
        private int _player;
        private ulong _sequence;
        public bool IsReady => isActiveAndEnabled && _simulation != null;
        /// <summary>Resultado autoritativo vivo; enlazar una vista no reproduce historia.</summary>
        public event System.Action<MagneticResolution> Resolved;
        public MagnetismState State => _simulation != null ? _simulation.Rules.State : default;
        private bool CanUseDevice
        {
            get
            {
                if (_driver) return _driver.CanUseAbility(AbilityKind.Magnetism);
                var device = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
                return !device || device.Snapshot.Allows(AbilityKind.Magnetism);
            }
        }

        public Component QueryHighlightTarget(Vector3 origin, Vector3 forward)
            => IsReady && CanUseDevice
                && _simulation.TryQuery(origin, forward, out _, out _, out var target) ? target : null;

        public void Initialize(PlayerInputReader input, int player)
        {
            if (_simulation != null) return;
            // El driver llama desde su Awake/OnEnable, que pueden ejecutarse antes de que este componente
            // o la configuración de escena estén habilitados: se guardan los datos y Start reintenta.
            if (input) { _input = input; _player = player; }
            var config = MagnetismSceneConfig.FindFor(gameObject.scene);
            if (!isActiveAndEnabled || !config)
            {
                if (input) input.SetMagnetismAvailable(false);
                if (_hud) _hud.SetAvailable(false);
                return;
            }
            _input = input; _player = player;
            _clock = GetComponent<OfflineSimulationDriver>();
            _driver = GetComponent<OfflineSimulationDriver>();
            _simulation = new MagnetismSimulation(config, ReadCaptureWind);
            var bodies = config.OfflineBodies;
            // isActiveAndEnabled sigue en falso hasta el OnEnable de cada caja; desde el Awake/OnEnable del driver
            // dejaba fuera cajas según el orden de inicialización (F5-2.e: 3 de 5 en N2). Estado serializado (Claude).
            for (int i = 0; i < bodies.Length; ++i)
                if (bodies[i] && bodies[i].enabled && bodies[i].gameObject.activeInHierarchy) _simulation.Register(i + 1, bodies[i]);
            if (config.SentinelAdhesionEnabled)
            {
                var driver = GetComponent<OfflineSimulationDriver>();
                var sentinels = driver ? driver.CaptureSentinels() : System.Array.Empty<SentinelController>();
                for (int i = 0; i < sentinels.Length; ++i)
                    if (sentinels[i] && sentinels[i].enabled && sentinels[i].gameObject.activeInHierarchy
                        && sentinels[i].gameObject.scene == gameObject.scene)
                        _simulation.RegisterSentinel(bodies.Length + i + 1, sentinels[i]);
            }
            _simulation.Resolved += OnResult;
            if (_driver && _driver.Features != null && _driver.Features.Profile.Uses(CampaignSystems.ManualSaves))
                foreach (var binding in FindObjectsByType<MagnetismSaveBinding>())
                    if (binding.gameObject.scene == gameObject.scene) binding.Bind(_simulation, template => template);
            _simulation.StateChanged += OnState;
            _input.SelectedAbilityChanged += OnSelection;
            _input.MagneticPolarityChanged += OnSign;
            _input.SetMagnetismAvailable(true);
            if (_driver) { _driver.DeviceChanged += OnDevice; OnDevice(_driver.DeviceSnapshot); }
            if (_hud) { _hud.SetAvailable(true); _hud.SetState(_simulation.Rules.State); }
            OnSelection(_input.SelectedAbility);
        }
        public void Submit(in PlayerInputFrame input, Vector3 origin, Vector3 forward)
        {
            if (!IsReady || input.SelectedAbility != AbilityKind.Magnetism) return;
            if (!CanUseDevice) return;
            MagneticAction action = input.MagnetismResetPressed ? MagneticAction.Reset
                : input.MagnetismRemovePressed ? MagneticAction.Remove : MagneticAction.Charge;
            if (!input.AbilityPressed && !input.MagnetismRemovePressed && !input.MagnetismResetPressed) return;
            int target = 0;
            if (action != MagneticAction.Reset && !_simulation.TryQuery(origin, forward, out target, out var reason))
            { if (_hud) _hud.ShowResult(reason); return; }
            var command = new CommandId(new PlayerId((ulong)_player), input.AbilitySequence, _driver ? _driver.Abilities.Generation : 1);
            var context = _driver && _driver.Features != null ? _driver.Features.Context(command) : default;
            _simulation.Rules.Budget = _driver && _driver.Features != null && _driver.Features.Profile.Uses(CampaignSystems.Energy) ? _driver.Features.Budget : null;
            _simulation.Enqueue(new MagneticCommand(_player, ++_sequence, target, action, input.MagneticPolarity, context));
        }
        public void Step(ulong tick, float delta)
        {
            if (!IsReady || _clock == null) return;
            if (!_simulation.IsAvailable) { Shutdown(); return; }
            // El driver ya llamó World.Simulate y aún no incrementó SimulationTime.
            // No reconstruir el tiempo con tick * delta: Offline acumula sus deltas.
            _simulation.Step(new SimulationStep(tick, delta, _clock.SimulationTime));
        }
        private void OnResult(MagneticResolution result)
        { if (_hud) _hud.ShowResult(result.Reason); Resolved?.Invoke(result); }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_hud) _hud.SetDevice(state); }
        private WindCaptureSample ReadCaptureWind(WindBody body, ulong tick)
        {
            var wind = GetComponent<OfflineWindComposition>();
            return wind && wind.IsReady ? wind.CaptureSample(body, tick) : default;
        }
        private void OnState(MagnetismState state) { if (_hud) _hud.SetState(state); }
        private void OnSelection(AbilityKind kind) { if (_hud) _hud.SetSelection(kind, _input.SelectedPolarity); }
        private void OnSign(MagneticPolarity sign) => OnSelection(_input.SelectedAbility);
        public void Shutdown()
        {
            if (_driver) _driver.DeviceChanged -= OnDevice;
            _driver = null;
            if (_input)
            {
                _input.SelectedAbilityChanged -= OnSelection;
                _input.MagneticPolarityChanged -= OnSign;
                _input.SetMagnetismAvailable(false);
            }
            _simulation?.Dispose(); _simulation = null;
            _clock = null;
            if (_hud) _hud.SetAvailable(false);
        }
        private bool _started;
        private void Start() { _started = true; if (_simulation == null && _input) Initialize(_input, _player); }
        // Reactivación (p. ej. tras SetPlayerActive o desactivar la raíz): el driver puede llamar antes.
        private void OnEnable() { if (_started && _simulation == null && _input) Initialize(_input, _player); }
        private void OnDisable() => Shutdown();
    }
}
