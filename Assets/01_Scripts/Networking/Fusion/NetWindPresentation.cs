using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Convierte snapshots vigentes en eventos del HUD. Nunca simula ni reproduce inicios al enlazar.</summary>
    [DisallowMultipleComponent]
    public sealed class NetWindPresentation : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private WindHudView _hud;
        private NetWindWorld _world;
        private NetAbilities _abilities;
        private ulong _epoch;
        private DeviceAssemblySceneConfig _device;
        private void OnEnable()
        {
            _device = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_device) _device.SnapshotChanged += OnDevice;
            OnDevice(_device ? _device.Snapshot : DeviceAssemblySnapshot.Unrestricted);
            if (_hud) _hud.SetAvailable(false);
            if (_input) _input.SelectedAbilityChanged += OnSelection;
        }
        private void Update()
        {
            if (_world && _world.IsReady && _abilities && _abilities.Object && _abilities.Object.IsValid) return;
            if (_world || _abilities) Unbind();
            if (!_input) return;
            foreach (var player in NetPlayer.All)
            {
                if (!player || !player.Object || !player.Object.IsValid || !player.HasInputAuthority) continue;
                var world = NetWindWorld.ForRunner(player.Runner);
                if (!world || world.ConfigScene != gameObject.scene) continue;
                var abilities = player.GetComponent<NetAbilities>();
                if (!abilities || !_input.SetWindAvailable(true, world.SelectionBinding)) continue;
                _world = world; _abilities = abilities; _epoch = world.Epoch;
                _world.StateChanged += OnState; _abilities.WindResolved += OnResult;
                if (_hud) _hud.SetAvailable(true, _input.WindSelectionLabel);
                OnState(); OnSelection(_input.SelectedAbility);
                break;
            }
        }
        private void OnState()
        {
            if (!_world || !_world.IsReady) { Unbind(); return; }
            if (!_hud || !_abilities || !_abilities.Object || !_abilities.Object.IsValid) return;
            if (_epoch != _world.Epoch)
            { _epoch = _world.Epoch; _hud.SetAvailable(true, _input ? _input.WindSelectionLabel : string.Empty); }
            _hud.SetState(_world.PlayerState(_abilities.Object.InputAuthority.PlayerId));
        }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_hud) _hud.SetDevice(state); }
        private void OnResult(WindReason reason)
        {
            if (_hud && _world && _abilities && _abilities.WindResultEpoch == _world.Epoch) _hud.ShowResult(reason);
        }
        private void OnSelection(AbilityKind kind) { if (_hud) _hud.SetSelection(kind); }
        private void Unbind()
        {
            if (_world) _world.StateChanged -= OnState;
            if (_abilities) _abilities.WindResolved -= OnResult;
            _world = null; _abilities = null; _epoch = 0;
            if (_input) _input.SetWindAvailable(false);
            if (_hud) _hud.SetAvailable(false);
        }
        private void OnDisable()
        {
            if (_device) _device.SnapshotChanged -= OnDevice;
            _device = null;
            if (_input) _input.SelectedAbilityChanged -= OnSelection;
            Unbind();
        }
    }
}
