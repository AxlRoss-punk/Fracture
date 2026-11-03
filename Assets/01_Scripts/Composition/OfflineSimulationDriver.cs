using Fracture.Contracts;
using Fracture.Gameplay;
using UnityEngine;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineSimulationDriver : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _motorComponent;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private OfflineTargetComposition _targets;
        [SerializeField] private ulong _playerId = 1;
        public AbilityService Abilities { get; private set; }
        private IPlayerMotor _motor;
        private ulong _tick;
        private double _simulationTime;

        private void Awake()
        {
            _motor = _motorComponent as IPlayerMotor;
            if (_motor == null || _input == null || !_targets || _playerId == 0
                || !_targets.World || !_targets.CameraPivot || !_targets.Ability || !_targets.Ability.IsValid
                || _targets.Ability.Kind != AbilityKind.Push || _input.transform != _motorComponent.transform
                || _targets.CameraPivot.parent != _motorComponent.transform)
            {
                Debug.LogError("OfflineSimulationDriver requiere motor, entrada, composición de empuje y PlayerId válidos.", this);
                enabled = false;
                return;
            }
            Abilities = new AbilityService(new PlayerId(_playerId), _targets.World, _targets.Ability);
        }

        private void FixedUpdate()
        {
            if (!_motorComponent || !_motorComponent.isActiveAndEnabled || !_targets.IsReady
                || !_input.isActiveAndEnabled)
                return;
            var step = new SimulationStep(_tick, Time.fixedDeltaTime, _simulationTime);
            PlayerInputFrame input = _input.ConsumeFrame();
            if (!Abilities.IsActive)
            {
                _input.DiscardPendingActions();
                ++_tick;
                _simulationTime += step.DeltaTime;
                return;
            }
            // La pose del paso se establece aquí; la cámara visual no concede el origen del comando.
            _motorComponent.transform.rotation = Quaternion.Euler(0f, input.Yaw, 0f);
            _motor.Simulate(input, step);
            _targets.CameraPivot.localRotation = Quaternion.Euler(input.Pitch, 0f, 0f);
            if (input.AbilityPressed)
            {
                var id = new CommandId(new PlayerId(_playerId), input.AbilitySequence, Abilities.Generation);
                var request = new AbilityRequest(id, AbilityKind.Push, _targets.CameraPivot.forward);
                Abilities.Simulate(request, _targets.CameraPivot.position, _targets.CameraPivot.forward, step);
            }
            ++_tick;
            _simulationTime += step.DeltaTime;
        }

        /// <summary>Punto de conexión para derribo/reaparición en F2; no reinicia el reloj ni la recarga.</summary>
        public void SetPlayerActive(bool active)
        {
            _input.DiscardPendingActions();
            Abilities?.SetActive(active);
        }

        private void OnDisable()
        {
            if (_input)
                _input.DiscardPendingActions();
            Abilities?.SetActive(false);
        }

        private void OnEnable()
        {
            if (_input)
                _input.DiscardPendingActions();
            Abilities?.SetActive(true);
        }
    }
}
