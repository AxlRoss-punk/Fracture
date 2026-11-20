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
        // No se reinicia con AbilityService: las identidades magnéticas sobreviven al reinicio común.
        private ulong _magneticSequence;
        private static bool _reportChecked, _report;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        /// <summary>Tick en que vuelve a estar lista cada habilidad (el HUD del jugador local calcula la recarga).</summary>
        [Networked] public int PushReadyTick { get; set; }
        /// <summary>R-04: validez del objetivo apuntado con la habilidad elegida (TargetQueryReason).</summary>
        [Networked] public byte TargetReason { get; set; }
        [Networked] public NetworkObject TargetObject { get; set; }
        /// <summary>R-04: último resultado de habilidad (ActionReason) y su tick, para el mensaje del HUD.</summary>
        [Networked] public byte LastResultReason { get; set; }
        [Networked] public int LastResultTick { get; set; }
        /// <summary>R-04: estabilizador enfocado y progreso individual de E (D-024); 0 = sin foco.</summary>
        [Networked] public int FocusObjective { get; set; }
        [Networked] public float FocusProgress { get; set; }
        [Networked] public NetworkBool FocusActivated { get; set; }
        public float PushCooldown => _push != null ? _push.Cooldown : 0.6f;
        public float GravityCooldown => _gravity != null ? _gravity.Cooldown : 1.5f;
        [Networked] public int GravityReadyTick { get; set; }
        [Networked] public byte MagneticResultReason { get; set; }
        [Networked] public uint MagneticResultVersion { get; set; }
        private uint _shownMagneticResult;
        internal bool IsHostInitialized => _service != null && _interaction != null;
        public event System.Action<MagneticReason> MagnetismResolved;
        internal bool CanUseMagnetism => _service != null && _service.IsActive
            && (NetMissionState.Current == null || !NetMissionState.Current.Completed);
        internal void GetMagnetismAim(out Vector3 origin, out Vector3 forward)
        {
            origin = transform.position + Vector3.up * _eyeHeight;
            forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
        }
        internal void CompleteMagnetism(MagneticReason reason)
        {
            MagneticResultReason = (byte)reason; ++MagneticResultVersion;
            if (_report) Debug.Log("[Magnetismo] host resultado jugador=" + Object.InputAuthority
                + " version=" + MagneticResultVersion + " motivo=" + reason);
        }
        public override void Render()
        {
            if ((!HasInputAuthority && !_report) || _shownMagneticResult == MagneticResultVersion) return;
            _shownMagneticResult = MagneticResultVersion;
            if (_report && !HasStateAuthority) Debug.Log("[Magnetismo] cliente resultado jugador=" + Object.InputAuthority
                + " version=" + MagneticResultVersion + " motivo=" + (MagneticReason)MagneticResultReason);
            if (HasInputAuthority) MagnetismResolved?.Invoke((MagneticReason)MagneticResultReason);
        }

        /// <summary>Derribado: invalida solicitudes pendientes y bloquea habilidades e interacción (generación nueva).</summary>
        public void SetLifeActive(bool active)
        {
            _service?.SetActive(active);
            _interaction?.SetActive(active);
            // Relevo 2 R2-04: el dominio ya borró el foco; publicar el bloqueo incluso sin otro input.
            if (!active) ClearPresentation();
        }

        private void ClearPresentation()
        {
            TargetReason = (byte)TargetQueryReason.NoTarget;
            TargetObject = null;
            FocusObjective = 0;
            FocusProgress = 0f;
            FocusActivated = false;
        }

        public override void Spawned()
        {
            _player = GetComponent<NetPlayer>();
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
            CreateServices(player, world);
        }

        private void CreateServices(PlayerId player, NetPhysicsWorld world)
        {
            _service = new AbilityService(player, world.World, _push, _gravity);
            _interaction = NetMissionWorld.Instance != null ? NetMissionWorld.Instance.CreateService(player) : null;
            _service.AbilityResolved += result =>
            {
                if (_report) Debug.Log("[Habilidad] jugador " + Object.InputAuthority + " → " + result.Reason + " objetivo " + result.Target);
            };
        }

        internal void ResetForRestart()
        {
            if (!HasStateAuthority || _service == null) return;
            SetLifeActive(false);
            CreateServices(_service.State.Player, NetPhysicsWorld.Instance);
            SetLifeActive(false); // una pose inicial ocupada mantiene bloqueada también la generación nueva
            _sequence = 0;
            PreviousButtons = GetInput(out NetPlayerInput input) ? input.Buttons : default;
            PushReadyTick = GravityReadyTick = LastResultTick = 0;
            LastResultReason = 0;
            ClearPresentation();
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
            IInteractable focus = _interaction.CurrentFocus;
            if (focus == null) { FocusObjective = 0; FocusProgress = 0f; FocusActivated = false; }
            else
            {
                ObjectiveSnapshot state = focus.GetState(_interaction.Player);
                FocusObjective = (int)focus.Id.Value;
                FocusProgress = state.Progress;
                FocusActivated = state.IsActivated;
            }
            // Relevo A1 (D-017): NetMissionState evalúa la salida tras resolver todas las vidas en AfterTick.
        }

        // R-04: el host consulta lo mismo que validaría un disparo (habilidad elegida, alcance y capacidad).
        private void UpdateTarget(in NetPlayerInput input)
        {
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            // Relevo 2 R2-04: un jugador inactivo no puede volver a publicar una retícula válida.
            if (!_service.IsActive || world == null || !world.IsReady)
            { TargetReason = (byte)TargetQueryReason.NoTarget; TargetObject = null; return; }
            if (input.Buttons.IsSet(NetPlayerInput.ButtonMagnetism))
            { TargetReason = (byte)TargetQueryReason.NoTarget; TargetObject = null; return; }
            AbilityData data = input.Buttons.IsSet(NetPlayerInput.ButtonGravity) ? _gravity : _push;
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            TargetQueryResult target = world.World.Query(new TargetQuery(origin, forward, data.Range, data.Capability));
            TargetReason = (byte)target.Reason;
            TargetObject = target.Reason == TargetQueryReason.Valid && target.Target is Component component
                ? component.GetComponent<NetworkObject>() : null;
        }

        // Tiempo en doble precisión a partir del tick (el float de SimulationTime pierde precisión). El tick
        // de Fusion (int) no se desborda en una partida de MVP; F3-02 pide un tick extendido por época.
        private double SimulationSeconds() => (double)Runner.Tick.Raw * Runner.DeltaTime;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _service == null) return;
            NetPhysicsWorld.Instance.StepOnce((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            // Tras la victoria se bloquean habilidades e interacción; el mundo sigue simulándose (F3-02).
            if (NetMissionWorld.Instance != null && NetMissionWorld.Instance.IsHostReady
                && NetMissionWorld.Instance.Director.Snapshot.IsCompleted)
            {
                // Relevo 2 R2-04: no conservar la invitación de E ni el objetivo de la misión terminada.
                ClearPresentation();
                return;
            }
            if (!GetInput(out NetPlayerInput input)) return;
            NetLife life = GetComponent<NetLife>();
            if (!_player.CampaignReady || !input.MatchesContext(life != null ? life.LifeGeneration : 0, _player.CampaignEpoch))
            { ClearPresentation(); return; }
            SimulateMission(input);
            UpdateTarget(input);
            bool fire = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonFire);
            bool remove = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonMagneticRemove);
            bool reset = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonMagneticReset);
            PreviousButtons = input.Buttons;
            if (input.Buttons.IsSet(NetPlayerInput.ButtonMagnetism))
            {
                if (!(fire || remove || reset)) return;
                var magnetism = NetMagnetismWorld.ForRunner(Runner);
                if (!CanUseMagnetism || magnetism == null) { CompleteMagnetism(MagneticReason.Unavailable); return; }
                magnetism.Queue(this, ++_magneticSequence, reset ? MagneticAction.Reset : remove ? MagneticAction.Remove : MagneticAction.Charge,
                    input.Buttons.IsSet(NetPlayerInput.ButtonMagneticNegative) ? MagneticPolarity.Negative : MagneticPolarity.Positive);
                return;
            }
            if (!fire) return;

            AbilityKind kind = input.Buttons.IsSet(NetPlayerInput.ButtonGravity) ? AbilityKind.Gravity : AbilityKind.Push;
            // El host fija origen y dirección con su pose replicada; el cliente no aporta posición.
            Vector3 origin = transform.position + Vector3.up * _eyeHeight;
            Vector3 forward = Quaternion.Euler(_player.Pitch, _player.Yaw, 0f) * Vector3.forward;
            var command = new CommandId(new PlayerId(checked((ulong)Object.InputAuthority.PlayerId)), ++_sequence, _service.Generation);
            var request = new AbilityRequest(command, kind, forward);
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, SimulationSeconds());
            ActionResult result = _service.Simulate(request, origin, forward, step);
            LastResultReason = (byte)result.Reason;
            LastResultTick = Runner.Tick.Raw;
            PushReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Push).ReadyAt / Runner.DeltaTime));
            GravityReadyTick = Mathf.RoundToInt((float)(_service.GetState(AbilityKind.Gravity).ReadyAt / Runner.DeltaTime));
        }
    }
}
