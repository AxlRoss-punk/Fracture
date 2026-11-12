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
        [SerializeField] private float _eyeHeight = 1.6f;

        private NetworkCharacterController _controller;
        private Camera _camera;

        public static readonly Color HostColor = new Color(0.2f, 0.55f, 1f);
        public static readonly Color ClientColor = new Color(1f, 0.55f, 0.15f);

        [Networked] public float Yaw { get; set; }

        public override void Spawned()
        {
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
            if (!GetInput(out NetPlayerInput input)) return;
            Vector2 move = Vector2.ClampMagnitude(input.Move, 1f);
            if (!float.IsFinite(move.x) || !float.IsFinite(move.y) || !float.IsFinite(input.Yaw)) return; // el host no confía en el cliente
            Yaw = input.Yaw;
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
            _controller.maxSpeed = input.Buttons.IsSet(NetPlayerInput.ButtonSprint) ? _runSpeed : _walkSpeed;
            Vector3 direction = transform.rotation * new Vector3(move.x, 0f, move.y);
            _controller.Move(direction);
            if (input.Buttons.IsSet(NetPlayerInput.ButtonJump)) _controller.Jump();
        }

        private void LateUpdate()
        {
            if (!HasInputAuthority || _camera == null) return;
            _camera.transform.SetPositionAndRotation(
                transform.position + Vector3.up * _eyeHeight, Quaternion.Euler(0f, Yaw, 0f));
        }
    }
}
