using Fracture.Contracts;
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
        private int _player;
        private ulong _sequence;
        public bool IsReady => isActiveAndEnabled && _simulation != null;

        public void Initialize(PlayerInputReader input, int player)
        {
            if (_simulation != null) return;
            var config = MagnetismSceneConfig.FindFor(gameObject.scene);
            if (!isActiveAndEnabled || !config)
            {
                if (input) input.SetMagnetismAvailable(false);
                if (_hud) _hud.SetAvailable(false);
                return;
            }
            _input = input; _player = player;
            _simulation = new MagnetismSimulation(config);
            var bodies = config.OfflineBodies;
            for (int i = 0; i < bodies.Length; ++i)
                if (bodies[i] && bodies[i].isActiveAndEnabled) _simulation.Register(i + 1, bodies[i]);
            _simulation.Resolved += OnResult;
            _simulation.StateChanged += OnState;
            _input.SelectedAbilityChanged += OnSelection;
            _input.MagneticPolarityChanged += OnSign;
            _input.SetMagnetismAvailable(true);
            if (_hud) { _hud.SetAvailable(true); _hud.SetState(_simulation.Rules.State); }
            OnSelection(_input.SelectedAbility);
        }
        public void Submit(in PlayerInputFrame input, Vector3 origin, Vector3 forward)
        {
            if (!IsReady || input.SelectedAbility != AbilityKind.Magnetism) return;
            MagneticAction action = input.MagnetismResetPressed ? MagneticAction.Reset
                : input.MagnetismRemovePressed ? MagneticAction.Remove : MagneticAction.Charge;
            if (!input.AbilityPressed && !input.MagnetismRemovePressed && !input.MagnetismResetPressed) return;
            int target = 0;
            if (action != MagneticAction.Reset && !_simulation.TryQuery(origin, forward, out target, out var reason))
            { if (_hud) _hud.ShowResult(reason); return; }
            _simulation.Enqueue(new MagneticCommand(_player, ++_sequence, target, action, input.MagneticPolarity));
        }
        public void Step(ulong tick, float delta)
        {
            if (!IsReady) return;
            if (!_simulation.IsAvailable) { Shutdown(); return; }
            _simulation.Step(tick, delta);
        }
        private void OnResult(MagneticResolution result) { if (_hud) _hud.ShowResult(result.Reason); }
        private void OnState(MagnetismState state) { if (_hud) _hud.SetState(state); }
        private void OnSelection(AbilityKind kind) { if (_hud) _hud.SetSelection(kind, _input.SelectedPolarity); }
        private void OnSign(MagneticPolarity sign) => OnSelection(_input.SelectedAbility);
        public void Shutdown()
        {
            if (_input)
            {
                _input.SelectedAbilityChanged -= OnSelection;
                _input.MagneticPolarityChanged -= OnSign;
                _input.SetMagnetismAvailable(false);
            }
            _simulation?.Dispose(); _simulation = null;
            if (_hud) _hud.SetAvailable(false);
        }
        private void OnDisable() => Shutdown();
    }
}
