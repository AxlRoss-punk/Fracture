using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Puente de snapshots de red a eventos del HUD local. Solo en Composicion_Red de Sandbox.</summary>
    public sealed class NetMagnetismPresentation : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private MagnetismHudView _hud;
        private NetMagnetismWorld _world;
        private NetAbilities _abilities;
        private DeviceAssemblySceneConfig _device;
        private void OnEnable()
        {
            _device = DeviceAssemblySceneConfig.FindFor(gameObject.scene);
            if (_device) _device.SnapshotChanged += OnDevice;
            OnDevice(_device ? _device.Snapshot : DeviceAssemblySnapshot.Unrestricted);
            if (_hud) _hud.SetAvailable(false);
            if (!_input) return;
            _input.SelectedAbilityChanged += OnSelection;
            _input.MagneticPolarityChanged += OnSign;
        }
        private void Update()
        {
            if (_world && _world.IsReady && _abilities && _abilities.Object && _abilities.Object.IsValid) return;
            if (_world || _abilities) Unbind();
            foreach (var player in NetPlayer.All)
            {
                if (!player || !player.Object || !player.Object.IsValid || !player.HasInputAuthority) continue;
                var world = NetMagnetismWorld.ForRunner(player.Runner);
                if (!world || world.ConfigScene != gameObject.scene) continue;
                Unbind();
                _world = world; _abilities = player.GetComponent<NetAbilities>();
                if (_input) _input.SetMagnetismAvailable(true);
                _world.StateChanged += OnState;
                if (_abilities) _abilities.MagnetismResolved += OnResult;
                if (_hud) { _hud.SetAvailable(true); _hud.SetState(_world.State); }
                OnSelection(_input ? _input.SelectedAbility : AbilityKind.Push);
                break;
            }
        }
        private void OnState(MagnetismState state) { if (_hud) _hud.SetState(state); }
        private void OnDevice(DeviceAssemblySnapshot state) { if (_hud) _hud.SetDevice(state); }
        private void OnResult(MagneticReason reason) { if (_hud) _hud.ShowResult(reason); }
        private void OnSelection(AbilityKind kind) { if (_hud) _hud.SetSelection(kind, _input ? _input.SelectedPolarity : MagneticPolarity.Positive); }
        private void OnSign(MagneticPolarity sign) => OnSelection(_input.SelectedAbility);
        private void Unbind()
        {
            if (_world) _world.StateChanged -= OnState;
            if (_abilities) _abilities.MagnetismResolved -= OnResult;
            _world = null; _abilities = null;
            if (_hud) _hud.SetAvailable(false);
        }
        private void OnDisable()
        {
            if (_device) _device.SnapshotChanged -= OnDevice;
            _device = null;
            if (_input) { _input.SelectedAbilityChanged -= OnSelection; _input.MagneticPolarityChanged -= OnSign; }
            Unbind();
        }
    }
}
