using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>La misma pieza de escena en Offline y Fusion. El cliente nunca ejecuta la aceptación.</summary>
    [DisallowMultipleComponent]
    public sealed class DevicePiecePickup : MonoBehaviour, IDevicePieceInteractable
    {
        [SerializeField] private DeviceAssemblySceneConfig _config;
        [SerializeField] private long _pieceId = 1001;
        [Tooltip("Hijo visual, nunca la raíz de este componente. Se oculta al recoger.")]
        [SerializeField] private GameObject _visual;
        private Collider[] _colliders;
        private bool[] _colliderEnabled;
        private Renderer[] _renderers;
        private bool[] _rendererEnabled;
        public ulong PieceId => _pieceId > 0 ? (ulong)_pieceId : 0;
        public ulong DeviceEpoch => _config ? _config.Snapshot.Epoch : 0;
        public ObjectiveId Id => PieceId != 0 ? DeviceAssemblySnapshot.InteractionId(PieceId) : default;
        public string DisplayName => _config ? _config.Catalog?.Find(PieceId)?.Name ?? "Pieza desconocida" : "Pieza";

        private void Awake() => Capture();
        private void Capture()
        {
            if (_colliders != null) return;
            _colliders = GetComponentsInChildren<Collider>(true); _colliderEnabled = new bool[_colliders.Length];
            for (int i = 0; i < _colliders.Length; ++i) _colliderEnabled[i] = _colliders[i].enabled;
            _renderers = GetComponentsInChildren<Renderer>(true); _rendererEnabled = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; ++i) _rendererEnabled[i] = _renderers[i].enabled;
        }
        private void OnEnable()
        {
            Capture();
            if (!_config) _config = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_config) { _config.SnapshotChanged += Present; Present(_config.Snapshot); }
            else Present(DeviceAssemblySnapshot.Unrestricted);
        }
        private void OnDisable() { if (_config) _config.SnapshotChanged -= Present; }
        public ObjectiveSnapshot GetState(PlayerId player)
        {
            bool accepted = !_config || _config.Snapshot.HasPiece(PieceId);
            return new ObjectiveSnapshot(Id, accepted, accepted ? 1f : 0f);
        }
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
        {
            if (!_config || !isActiveAndEnabled || !interaction.Held || PieceId == 0
                || interaction.DevicePickup.PieceId != PieceId)
                return new InteractionResult(Id, InteractionReason.Invalid);
            var result = _config.TryCollect(new DevicePickupRequest(interaction.Player, interaction.Generation, interaction.DevicePickup));
            var reason = result == DevicePickupReason.Accepted ? InteractionReason.Activated
                : result == DevicePickupReason.Duplicate ? InteractionReason.AlreadyCollected
                : result == DevicePickupReason.Obsolete ? InteractionReason.Obsolete
                : result == DevicePickupReason.Inactive ? InteractionReason.InactivePlayer : InteractionReason.Invalid;
            return new InteractionResult(Id, reason, result == DevicePickupReason.Accepted ? 1f : 0f);
        }
        public void CancelInteraction(PlayerId player, ulong generation) { }
        private void Present(DeviceAssemblySnapshot state)
        {
            Capture();
            var piece = state.Catalog?.Find(PieceId);
            bool visible = state.BlockingEnabled && piece != null && piece.Level == state.Level && !state.HasPiece(PieceId);
            if (_visual && _visual != gameObject) _visual.SetActive(visible);
            for (int i = 0; i < _colliders.Length; ++i) if (_colliders[i]) _colliders[i].enabled = visible && _colliderEnabled[i];
            for (int i = 0; i < _renderers.Length; ++i) if (_renderers[i]) _renderers[i].enabled = visible && _rendererEnabled[i];
        }
    }
}
