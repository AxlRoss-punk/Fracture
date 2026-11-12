using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Avatar de red de un jugador (F3-04, prueba de sincronización). Host Mode: el host aplica la entrada
    /// recibida de la autoridad de entrada y replica la pose a todos. Usa NetworkCharacterController de Fusion;
    /// la integración con FpsMotor/PlayerMovementModel del MVP llega con F3-05/F3-06.
    /// </summary>
    // Ensamblado registrado en NetworkProjectConfig (AssembliesToWeave): requisito de Fusion.
    [RequireComponent(typeof(NetworkCharacterController))]
    public sealed class NetPlayer : NetworkBehaviour
    {
        [SerializeField] private float _walkSpeed = 4.2f;
        [SerializeField] private float _runSpeed = 7f;
        [SerializeField] private float _eyeHeight = 0.6f;

        private NetLife _life;
        private NetworkCharacterController _controller;
        private Camera _camera;

        /// <summary>Avatares vivos en esta instancia (el host los usa como objetivos del Centinela).</summary>
        public static readonly System.Collections.Generic.List<NetPlayer> All = new System.Collections.Generic.List<NetPlayer>();

        public static readonly Color HostColor = new Color(0.2f, 0.55f, 1f);
        public static readonly Color ClientColor = new Color(1f, 0.55f, 0.15f);

        [Networked] public float Yaw { get; set; }
        [Networked] public float Pitch { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        public override void Spawned()
        {
            All.Add(this);
            _controller = GetComponent<NetworkCharacterController>();
            Renderer body = GetComponentInChildren<Renderer>();
            if (body != null)
                body.material.color = Object.StateAuthority == Object.InputAuthority ? HostColor : ClientColor;
            if (HasInputAuthority)
            {
                _camera = Camera.main;
                Debug.Log("[Red] Avatar local creado (jugador " + Object.InputAuthority + ")");
            }
            else Debug.Log("[Red] Avatar remoto visible (jugador " + Object.InputAuthority + ")");
        }

        public override void FixedUpdateNetwork()
        {
            // El host sigue simulando siempre (gravedad incluida): entrada ausente o inválida = intención neutra.
            Vector2 move = Vector2.zero;
            bool sprint = false, jumpPressed = false;
            NetLife life = _life != null ? _life : (_life = GetComponent<NetLife>());
            bool downed = life != null && life.IsDowned;
            if (GetInput(out NetPlayerInput input))
            {
                bool valid = float.IsFinite(input.Move.x) && float.IsFinite(input.Move.y) && float.IsFinite(input.Yaw);
                if (valid && !downed)
                {
                    move = Vector2.ClampMagnitude(input.Move, 1f);
                    Yaw = Mathf.Repeat(input.Yaw, 360f); // rango acotado
                    Pitch = Mathf.Clamp(float.IsFinite(input.Pitch) ? input.Pitch : 0f, -85f, 85f);
                    sprint = input.Buttons.IsSet(NetPlayerInput.ButtonSprint);
                    jumpPressed = input.Buttons.WasPressed(PreviousButtons, NetPlayerInput.ButtonJump);
                }
                PreviousButtons = input.Buttons;
            }

            _controller.maxSpeed = sprint ? _runSpeed : _walkSpeed;
            _controller.Move(Quaternion.Euler(0f, Yaw, 0f) * new Vector3(move.x, 0f, move.y));
            if (jumpPressed) _controller.Jump();
            // Después de Move: el controlador gira hacia el desplazamiento; la pose replicada debe seguir al yaw.
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
        }

        public override void Despawned(NetworkRunner runner, bool hasState) => All.Remove(this);

        private void LateUpdate()
        {
            if (!HasInputAuthority || _camera == null) return;
            _camera.transform.SetPositionAndRotation(
                transform.position + Vector3.up * _eyeHeight, Quaternion.Euler(Pitch, Yaw, 0f));
        }
    }
}
