using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Opcional junto al driver. Este es el único que entrega entrada y avanza el viento.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineWindComposition : MonoBehaviour
    {
        [SerializeField] private WindHudView _hud;
        private PlayerInputReader _input;
        private OfflineSimulationDriver _driver;
        private WindSimulation _simulation;
        private int _player;
        private bool _started;
        private ulong _epoch;
        public bool IsReady => isActiveAndEnabled && _simulation != null;
        public bool AcceptsGrenade(WindBody body) => IsReady && _simulation.AcceptsGrenade(body);
        public bool ApplyGrenade(WindBody body, PlayerId player, Vector3 direction, SimulationStep step)
            => IsReady && _simulation.ApplyGrenade(body, player, direction, step);
        /// <summary>Resultado autoritativo vivo; suscribirse no reproduce corrientes ya existentes.</summary>
        public event System.Action<WindResolution> Resolved;

        public void Initialize(PlayerInputReader input, int player)
        {
            if (_simulation != null) return;
            if (input) { _input = input; _player = player; }
            _driver = GetComponent<OfflineSimulationDriver>();
            var config = WindSceneConfig.FindFor(gameObject.scene);
            if (!isActiveAndEnabled || !_input || !_driver || !_driver.isActiveAndEnabled || !config)
            {
                if (_input) _input.SetWindAvailable(false);
                if (_hud) _hud.SetAvailable(false);
                return;
            }
            _simulation = new WindSimulation(config, checked(++_epoch));
            var bodies = config.OfflineBodies;
            for (int i = 0; i < bodies.Length; ++i) _simulation.Register(i + 1, bodies[i]);
            _simulation.Rules.SetPlayerGeneration(_player, _driver.Abilities.Generation);
            _simulation.Resolved += OnResult;
            _simulation.StateChanged += OnState;
            _input.SelectedAbilityChanged += OnSelection;
            if (!_input.SetWindAvailable(true, config.Data.Settings.SelectionBinding)) { Shutdown(); return; }
            _driver.DeviceChanged += OnDevice; OnDevice(_driver.DeviceSnapshot);
            if (_hud) _hud.SetAvailable(true, _input.WindSelectionLabel);
            OnState(); OnSelection(_input.SelectedAbility);
        }
        public void Submit(in PlayerInputFrame input, Vector3 origin, Vector3 forward)
        {
            if (!IsReady) return;
            // Prioridad del reset del banco: sus piezas no reciben viento en este paso, aun con retorno bloqueado.
            if (_driver.CanUseAbility(AbilityKind.Magnetism)
                && input.SelectedAbility == AbilityKind.Magnetism && input.MagnetismResetPressed)
            {
                var magnetic = GetComponent<OfflineMagnetismComposition>();
                var config = MagnetismSceneConfig.FindFor(gameObject.scene);
                if (magnetic && magnetic.IsReady && config)
                    foreach (var body in config.OfflineBodies)
                        if (body) body.GetComponent<WindBody>()?.BeginReturn();
            }
            if (input.SelectedAbility != AbilityKind.Wind || !input.AbilityPressed) return;
            if (!_driver.CanUseAbility(AbilityKind.Wind)) return;
            _simulation.Rules.SetPlayerGeneration(_player, _driver.Abilities.Generation);
            _simulation.Rules.Budget = _driver.Features != null && _driver.Features.Profile.Uses(CampaignSystems.Energy) ? _driver.Features.Budget : null;
            _simulation.Enqueue(_player, input.AbilitySequence, _simulation.Rules.Epoch,
                _driver.Abilities.Generation, origin, forward, _driver.Features?.Context(new CommandId(new PlayerId((ulong)_player),
                    input.AbilitySequence, _driver.Abilities.Generation)) ?? default);
        }
        public void Step(ulong tick, float delta)
        {
            if (!IsReady) return;
            if (!_simulation.IsAvailable) { Shutdown(); return; }
            _simulation.Rules.SetPlayerGeneration(_player, _driver.Abilities.Generation);
            _simulation.Step(tick, delta);
        }
        private void OnResult(WindResolution result)
        {
            if (_hud) _hud.ShowResult(result.Reason);
            Resolved?.Invoke(result);
        }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_hud) _hud.SetDevice(state); }
        public WindCaptureSample CaptureSample(WindBody body, ulong tick)
            => IsReady ? _simulation.CaptureSample(body, tick) : default;
        private void OnState() { if (_hud && _simulation != null) _hud.SetState(_simulation.Rules.PlayerState(_player)); }
        private void OnSelection(AbilityKind kind) { if (_hud) _hud.SetSelection(kind); }
        public void Shutdown()
        {
            if (_driver) _driver.DeviceChanged -= OnDevice;
            if (_input)
            {
                _input.SelectedAbilityChanged -= OnSelection;
                _input.SetWindAvailable(false);
            }
            if (_simulation != null)
            {
                _simulation.Resolved -= OnResult; _simulation.StateChanged -= OnState;
                _simulation.Dispose(); _simulation = null;
            }
            if (_hud) _hud.SetAvailable(false);
        }
        private void Start() { _started = true; if (_simulation == null && _input) Initialize(_input, _player); }
        private void OnEnable() { if (_started && _simulation == null && _input) Initialize(_input, _player); }
        private void OnDisable() => Shutdown();
    }
}
