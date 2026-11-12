using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Habilidades de un jugador en el host (F3-05). El cliente solo envía "usar" y cuál está seleccionada;
    /// el host fija origen y dirección desde la pose replicada y valida con AbilityService (recarga,
    /// secuencia, alcance) del MVP antes de que NetPhysicsWorld aplique empuje o gravedad una sola vez.
    /// </summary>
    [RequireComponent(typeof(NetPlayer))]
    public sealed class NetAbilities : NetworkBehaviour
    {
        [SerializeField] private AbilityData _push;
        [SerializeField] private AbilityData _gravity;
        [SerializeField] private float _eyeHeight = 0.6f;

        private NetPlayer _player;
        private AbilityService _service;
        private InteractionService _interaction;
        private ulong _sequence;
        private static bool _reportChecked, _report;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        /// <summary>Tick en que vuelve a estar lista cada habilidad (el HUD del jugador local calcula la recarga).</summary>
        [Networked] public int PushReadyTick { get; set; }
        [Networked] public int GravityReadyTick { get; set; }

        private NetLife _life;

        /// <summary>Derribado: invalida solicitudes pendientes y bloquea habilidades e interacción (generación nueva).</summary>
        public void SetLifeActive(bool active)
        {
            _service?.SetActive(active);
            _interaction?.SetActive(active);
        }

        public override void Spawned()
        {
            _player = GetComponent<NetPlayer>();
            _life = GetComponent<NetLife>();
            if (!_reportChecked)
            {
                _reportChecked = true;
                foreach (string argument in System.Environment.GetCommandLineArgs())
                    if (argument == "-fracture-report") _report = true;
            }
            if (!HasStateAuthority) return;
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            if (world == null || _push == null || _gravity == null)
            {
                Debug.LogError("[Red] NetAbilities requiere NetPhysicsWorld y los datos de empuje y gravedad.", this);
                return;
            }
            var player = new PlayerId(checked((ulong)Object.InputAuthority.PlayerId));
            _service = new AbilityService(player, world.World, _push, _gravity);
            _interaction = NetMissionWorld.Instance != null ? NetMissionWorld.Instance.CreateService(player) : null;
            _service.AbilityResolved += result =>
            {
                if (_report) Debug.Log("[Habilidad] jugador " + Object.InputAuthority + " → " + result.Reason + " objetivo " + result.Target);
            };
        }

        private void SimulateMission(in NetPlayerInput input)
        {
            if (_interaction == null) return;
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            // E mantenida; el host mide el tiempo y el progreso (D-024). Sin E se cancela el progreso.
            var frame = new PlayerInputFrame(Vector2.zero, _player.Yaw, _player.Pitch, false, false, 0,
                interactHeld: input.Buttons.IsSet(NetPlayerInput.ButtonInteract));
            _interaction.Simulate(frame, _interaction.Generation, origin, forward, step);
            NetMissionWorld.Instance.EvaluatePlayer(_interaction.Player, _life != null ? _life.State : PlayerLifeState.Active, transform.position + Vector3.up, step);
        }

        // Tiempo en doble precisión a partir del tick (el float de SimulationTime pierde precisión). El tick
        // de Fusion (int) no se desborda en una partida de MVP; F3-02 pide un tick extendido por época.
        private double SimulationSeconds() => (double)Runner.Tick.Raw * Runner.DeltaTime;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _service == null) return;
            NetPhysicsWorld.Instance.StepOnce((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            if (!GetInput(out NetPlayerInput input)) return;
            // Tras la victoria se bloquean habilidades e interacción; el mundo sigue simulándose (F3-02).
            if (NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady
                && NetMissionWorld.Instance.Director.Snapshot.IsCompleted) return;
            SimulateMission(input);
            bool fire = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonFire);
            PreviousButtons = input.Buttons;
            if (!fire) return;

            AbilityKind kind = input.Buttons.IsSet(NetPlayerInput.ButtonGravity) ? AbilityKind.Gravity : AbilityKind.Push;
            // El host fija origen y dirección con su pose replicada; el cliente no aporta posición.
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            var command = new CommandId(new PlayerId(checked((ulong)Object.InputAuthority.PlayerId)), ++_sequence, _service.Generation);
            var request = new AbilityRequest(command, kind, forward);
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            _service.Simulate(request, origin, forward, step);
            PushReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Push).ReadyAt / Runner.DeltaTime));
            GravityReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Gravity).ReadyAt / Runner.DeltaTime));
        }
    }
}
