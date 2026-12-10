using Fusion;
using Fracture.Contracts;
using Fracture.Gameplay;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Avatar de red de un jugador (F3-04, prueba de sincronización). Host Mode: el host aplica la entrada
    /// recibida de la autoridad de entrada y replica la pose a todos. Comparte el cálculo del MVP;
    /// NetworkCharacterController conserva pose, velocidad y apoyo durante la predicción/resimulación.
    /// </summary>
    // Ensamblado registrado en NetworkProjectConfig (AssembliesToWeave): requisito de Fusion.
    [RequireComponent(typeof(NetworkCharacterController))]
    public sealed class NetPlayer : NetworkBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;
        [SerializeField] private float _eyeHeight = 0.6f;

        private NetLife _life;
        private NetworkCharacterController _controller;
        private CharacterController _capsule;
        private Camera _camera;

        /// <summary>Avatares vivos en esta instancia (el host los usa como objetivos del Centinela).</summary>
        public static readonly System.Collections.Generic.List<NetPlayer> All = new System.Collections.Generic.List<NetPlayer>();

        public static readonly Color HostColor = new Color(0.2f, 0.55f, 1f);
        public static readonly Color ClientColor = new Color(1f, 0.55f, 0.15f);

        [Networked] public float Yaw { get; set; }
        [Networked] public float Pitch { get; set; }
        [Networked] public ulong CampaignEpoch { get; set; }
        [Networked] public NetworkBool CampaignReady { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }
        // D-064: resistencia de carrera; rebobinable como la pose (el cliente la predice para su avatar).
        [Networked] private float Stamina { get; set; }
        [Networked] private NetworkBool StaminaExhausted { get; set; }
        [Networked] private float StaminaRegenWait { get; set; }
        [Networked] private NetworkBool StaminaReady { get; set; }
        [Networked] private ulong StaminaEpoch { get; set; }

        /// <summary>D-064: fracción 0..1 para el HUD del avatar local.</summary>
        public float StaminaFraction => _movementData && StaminaReady
            ? PlayerStaminaRules.Fraction(_movementData, new PlayerStaminaState { Value = Stamina, Exhausted = StaminaExhausted }) : 1f;
        public bool IsStaminaExhausted => StaminaReady && StaminaExhausted;

        /// <summary>D-064: reaparecer devuelve la resistencia llena (lo llama NetLife al recolocar).</summary>
        public void RefillStamina()
        {
            if (!HasStateAuthority || !_movementData) return;
            Stamina = _movementData.StaminaMax; StaminaExhausted = false; StaminaRegenWait = 0f; StaminaReady = true;
        }

        public override void Spawned()
        {
            All.Add(this);
            _controller = GetComponent<NetworkCharacterController>();
            _capsule = GetComponent<CharacterController>();
            if (_movementData == null || !_movementData.IsValid)
            {
                Debug.LogError("[Red] NetPlayer requiere los mismos PlayerMovementData que el lector local.", this);
                enabled = false;
                return;
            }
            _capsule.slopeLimit = _movementData.SlopeLimit;
            _capsule.stepOffset = _movementData.StepOffset;
            Renderer body = GetComponentInChildren<Renderer>();
            if (body != null)
                body.material.color = Object.StateAuthority == Object.InputAuthority ? HostColor : ClientColor;
            // D-070: héroe C2 animado en lugar de la cápsula; en la vista propia solo proyecta sombra.
            if (TryGetComponent(out HeroAvatarVisual hero)) hero.Present(HasInputAuthority);
            if (HasInputAuthority)
            {
                _camera = Camera.main;
                Debug.Log("[Red] Avatar local creado (jugador " + Object.InputAuthority + ")");
            }
            else Debug.Log("[Red] Avatar remoto visible (jugador " + Object.InputAuthority + ")");
        }

        public override void FixedUpdateNetwork()
        {
            if (_movementData == null || !_movementData.IsValid || _controller == null) return;
            // El host sigue simulando siempre (gravedad incluida): entrada ausente o inválida = intención neutra.
            Vector2 move = Vector2.zero;
            bool sprint = false, jumpPressed = false;
            NetLife life = _life != null ? _life : (_life = GetComponent<NetLife>());
            bool downed = life != null && life.IsDowned;
            bool completed = NetMissionState.Current != null && NetMissionState.Current.Completed;
            if (GetInput(out NetPlayerInput input))
            {
                var campaign = FusionCampaignAdapter.ForRunner(Runner);
                if (HasStateAuthority && !CampaignReady && campaign != null && campaign.MatchesReady(this, input))
                    CampaignReady = true;
                // QA registra la entrada que recibió el host, antes del bloqueo de vida/victoria.
                if (HasStateAuthority && !Runner.IsResimulation && SimulationInstrumentation.Observer != null)
                    SimulationInstrumentation.Observer.InputConsumed(new PlayerInputFrame(input.Move, input.Yaw,
                        input.Pitch, input.Buttons.IsSet(NetPlayerInput.ButtonSprint),
                        input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonJump), 0,
                        input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonFire), 0,
                        input.Buttons.IsSet(NetPlayerInput.ButtonGravity) ? AbilityKind.Gravity : AbilityKind.Push,
                        input.Buttons.IsSet(NetPlayerInput.ButtonInteract), input.Buttons.IsSet(NetPlayerInput.ButtonRetry)),
                        new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime),
                        (ulong)Object.InputAuthority.PlayerId);
                bool valid = CampaignReady
                    && (NetMissionState.Current == null || NetMissionState.Current.Runner != Runner
                        || NetMissionState.Current.AcceptsFeatures(input))
                    && input.MatchesContext(life != null ? life.LifeGeneration : 0, CampaignEpoch)
                    && float.IsFinite(input.Move.x) && float.IsFinite(input.Move.y) && float.IsFinite(input.Yaw);
                if (valid && !downed && !completed)
                {
                    move = Vector2.ClampMagnitude(input.Move, 1f);
                    Yaw = Mathf.Repeat(input.Yaw, 360f); // rango acotado
                    Pitch = Mathf.Clamp(float.IsFinite(input.Pitch) ? input.Pitch : 0f, _movementData.MinPitch, _movementData.MaxPitch);
                    sprint = input.Buttons.IsSet(NetPlayerInput.ButtonSprint);
                    jumpPressed = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonJump);
                }
                if (valid) PreviousButtons = input.Buttons;
            }

            if (!CampaignReady) return;
            var saveMission = NetMissionState.Current;
            if (saveMission && saveMission.Runner == Runner && saveMission.Features != null
                && saveMission.Features.Profile.Uses(CampaignSystems.Health) && (!life || !life.HealthEnabled))
            { _controller.Velocity = Vector3.zero; return; }
            if (saveMission && saveMission.Runner == Runner && saveMission.Saves && saveMission.Saves.BlocksGameplay)
            { _controller.Velocity = Vector3.zero; return; }
            // F3-08c: no usar Move/Jump del ejemplo de Fusion (otra aceleración e integración).
            // El estado mutable sigue siendo el del NCC, que Fusion restaura antes de resimular.
            Vector3 velocity = _controller.Velocity;
            if (downed || completed) velocity.x = velocity.z = 0f;
            // D-064: misma regla que Offline (PlayerMovementModel.Simulate) antes de integrar.
            // Nivel o campaña nuevos (otra época) = resistencia llena, como Offline al recolocar.
            if (StaminaReady && StaminaEpoch != CampaignEpoch) StaminaReady = false;
            StaminaEpoch = CampaignEpoch;
            var stamina = StaminaReady ? new PlayerStaminaState { Value = Stamina, Exhausted = StaminaExhausted, RegenWait = StaminaRegenWait }
                : PlayerStaminaState.Full(_movementData);
            sprint = PlayerStaminaRules.Step(_movementData, ref stamina, sprint, move,
                _controller.Grounded && velocity.y <= 0f, Runner.DeltaTime);
            Stamina = stamina.Value; StaminaExhausted = stamina.Exhausted; StaminaRegenWait = stamina.RegenWait; StaminaReady = true;
            Vector3 displacement = PlayerMovementModel.Integrate(_movementData, move, Yaw, sprint,
                jumpPressed, Runner.DeltaTime, _controller.Grounded, ref velocity);
            CollisionFlags flags = _capsule.Move(displacement);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            bool grounded = (flags & CollisionFlags.Below) != 0 && velocity.y <= 0f;
            if (grounded) velocity.y = _movementData.GroundStickSpeed;
            _controller.Velocity = velocity;
            _controller.Grounded = grounded;
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
        }

        /// <summary>D-064: el avatar local pinta su resistencia (predicha en el cliente, autoritativa en el host).</summary>
        public override void Render()
        {
            if (HasInputAuthority && _movementData && _movementData.UsesStamina)
                Fracture.UI.StaminaHudView.Present(StaminaFraction, IsStaminaExhausted);
        }

        public override void Despawned(NetworkRunner runner, bool hasState) => All.Remove(this);

        internal void ResetOrientation(float yaw)
        {
            Yaw = yaw;
            Pitch = 0f;
            PreviousButtons = GetInput(out NetPlayerInput input) ? input.Buttons : default;
        }

        private void LateUpdate()
        {
            if (!HasInputAuthority || _camera == null) return;
            _camera.transform.SetPositionAndRotation(
                transform.position + Vector3.up * _eyeHeight, Quaternion.Euler(Pitch, Yaw, 0f));
        }
    }
}
