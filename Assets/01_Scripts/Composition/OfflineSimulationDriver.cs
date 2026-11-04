using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineSimulationDriver : MonoBehaviour, ISimulationClock
    {
        [SerializeField] private MonoBehaviour _motorComponent;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private OfflineTargetComposition _targets;
        [SerializeField] private ulong _playerId = 1;
        [SerializeField] private SentinelController[] _sentinels = new SentinelController[0];
        [SerializeField] private InteractionData _interactionData;
        [SerializeField] private RaycastInteractionWorld _interactionWorld;
        [SerializeField] private MissionDirector _mission;
        public AbilityService Abilities { get; private set; }
        public InteractionService Interactions { get; private set; }
        public MissionDirector Mission => _mission;
        private IPlayerMotor _motor;
        private ulong _tick;
        private double _simulationTime;
        public double SimulationTime => _simulationTime;

        private void Awake()
        {
            _motor = _motorComponent as IPlayerMotor;
            if (_motor == null || _input == null || !_targets || _playerId == 0 || _targets.Input != _input
                || !_targets.World || !_targets.CameraPivot || !_targets.Ability || !_targets.Ability.IsValid
                || _targets.Ability.Kind != AbilityKind.Push
                || !_targets.GravityAbility || !_targets.GravityAbility.IsValid
                || _targets.GravityAbility.Kind != AbilityKind.Gravity || _input.transform != _motorComponent.transform
                || _targets.CameraPivot.parent != _motorComponent.transform
                || !_interactionData || !_interactionData.IsValid || !_interactionWorld
                || !_interactionWorld.IsConfigured || !_interactionWorld.isActiveAndEnabled
                || !_mission || !_mission.IsConfigured || !_mission.isActiveAndEnabled)
            {
                Debug.LogError("OfflineSimulationDriver requiere motor, entrada, habilidades, interacción, misión y PlayerId válidos.", this);
                enabled = false;
                return;
            }
            Abilities = new AbilityService(new PlayerId(_playerId), _targets.World,
                _targets.Ability, _targets.GravityAbility);
            try { _mission.Initialize(); }
            catch (System.InvalidOperationException error)
            {
                Debug.LogError(error.Message, this);
                enabled = false;
                return;
            }
            Interactions = new InteractionService(new PlayerId(_playerId), _interactionWorld, _interactionData);
        }

        private void FixedUpdate()
        {
            if (Abilities == null || Interactions == null || !_targets)
                return;
            var step = new SimulationStep(_tick, Time.fixedDeltaTime, _simulationTime);
            bool canInteract = _targets.IsReady && _motorComponent && _motorComponent.isActiveAndEnabled
                && _input && _input.isActiveAndEnabled && Abilities.IsActive
                && _mission && _mission.isActiveAndEnabled;
            Interactions.SetActive(canInteract);
            // El mundo sigue avanzando aunque el jugador esté derribado o su entrada desactivada.
            if (!canInteract)
            {
                if (_input) _input.DiscardPendingActions();
                if (_mission) _mission.EndStep(step);
                AdvanceWorld(step);
                ++_tick;
                _simulationTime += step.DeltaTime;
                return;
            }
            PlayerInputFrame input = _input.ConsumeFrame();
            // La pose del paso se establece aquí; la cámara visual no concede el origen del comando.
            _motorComponent.transform.rotation = Quaternion.Euler(0f, input.Yaw, 0f);
            _motor.Simulate(input, step);
            _targets.CameraPivot.localRotation = Quaternion.Euler(input.Pitch, 0f, 0f);
            if (input.AbilityPressed)
            {
                var id = new CommandId(new PlayerId(_playerId), input.AbilitySequence, Abilities.Generation);
                var request = new AbilityRequest(id, input.SelectedAbility, _targets.CameraPivot.forward);
                Abilities.Simulate(request, _targets.CameraPivot.position, _targets.CameraPivot.forward, step);
            }
            Interactions.Simulate(input, Interactions.Generation, _targets.CameraPivot.position,
                _targets.CameraPivot.forward, step);
            // F3 cerrará la misión después de procesar los servicios de TODOS los jugadores.
            _mission.EndStep(step);
            AdvanceWorld(step);
            ++_tick;
            _simulationTime += step.DeltaTime;
        }

        private void AdvanceWorld(SimulationStep step)
        {
            if (_targets.World) _targets.World.Simulate(step);
            if (_sentinels == null) return;
            foreach (SentinelController sentinel in _sentinels)
                if (sentinel && sentinel.isActiveAndEnabled) sentinel.Simulate(step);
        }

        /// <summary>Punto de conexión para derribo/reaparición en F2; no reinicia el reloj ni la recarga.</summary>
        public void SetPlayerActive(bool active)
        {
            if (_input) _input.DiscardPendingActions();
            Abilities?.SetActive(active);
            Interactions?.SetActive(active);
        }

        private void OnDisable()
        {
            if (_targets && _targets.World)
                _targets.World.RestoreEffects();
            if (_input)
                _input.DiscardPendingActions();
            Abilities?.SetActive(false);
            Interactions?.SetActive(false);
        }

        private void OnEnable()
        {
            if (_input)
                _input.DiscardPendingActions();
            Abilities?.SetActive(true);
            Interactions?.SetActive(true);
        }
    }
}
