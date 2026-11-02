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
        private IPlayerMotor _motor;
        private ulong _tick;
        private double _simulationTime;

        private void Awake()
        {
            _motor = _motorComponent as IPlayerMotor;
            if (_motor == null || _input == null)
            {
                Debug.LogError("OfflineSimulationDriver requiere IPlayerMotor y PlayerInputReader explícitos.", this);
                enabled = false;
            }
        }

        private void FixedUpdate()
        {
            if (!_motorComponent || !_motorComponent.isActiveAndEnabled)
                return;
            var step = new SimulationStep(_tick, Time.fixedDeltaTime, _simulationTime);
            PlayerInputFrame input = _input.ConsumeFrame();
            _motor.Simulate(input, step);
            ++_tick;
            _simulationTime += step.DeltaTime;
        }
    }
}
