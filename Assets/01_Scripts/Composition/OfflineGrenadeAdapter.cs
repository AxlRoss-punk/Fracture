using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineGrenadeAdapter : MonoBehaviour
    {
        [SerializeField] private GrenadeView _hud;
        private GrenadeSceneConfig _config;
        private OfflineSimulationDriver _driver;
        private PlayerInputReader _input;
        private EquipmentCarry _carry;
        public GrenadeRuntime Runtime { get; private set; }
        public void Initialize(OfflineSimulationDriver driver, PlayerInputReader input, EquipmentCarry carry)
        {
            _driver = driver; _input = input; _carry = carry;
            _config = GrenadeSceneConfig.FindFor(gameObject.scene);
            if (!_config || !_hud || !_hud.IsConfigured) throw new ArgumentException("B6 requiere configuración y HUD de granada.");
            _config.Validate(driver.Features.Profile);
            var equipment = EquipmentSceneConfig.FindFor(gameObject.scene);
            if (_config.Level != equipment.Level) throw new ArgumentException("Nivel B6 distinto al inventario.");
            var magnetic = GetComponent<OfflineMagnetismComposition>(); var wind = GetComponent<OfflineWindComposition>();
            var physics = new GrenadeProjectile(_config.Settings, _config.CollisionLayers, _config.PlayableBounds,
                b => b.gameObject.scene == gameObject.scene,
                (b,s) => magnetic && magnetic.ApplyGrenade(b,s), (b,p,d,t) => wind && wind.ApplyGrenade(b,p,d,t), b => wind && wind.AcceptsGrenade(b));
            Runtime = new GrenadeRuntime(driver.Features, driver.Equipment, equipment.Catalog, equipment.Level, _config.Settings,
                _config.Recovery.Capture(), physics, p => _config.SegmentAt(driver.transform.position), _config.GateOpen, carry.Recoveries);
            _config.Bind(Runtime); Runtime.Changed += Present; input.ConfigureGrenades(true); Present();
        }
        public void Submit(PlayerInputFrame input, SimulationStep step, Vector3 origin, Vector3 forward)
        {
            if (Runtime == null || (_driver.Shield?.BlocksActions ?? false)) return;
            var choice = _config.Level == LevelId.N1 ? input.GrenadeGravity ? AbilityKind.Gravity : AbilityKind.Push
                : _config.Level == LevelId.N2 ? AbilityKind.Magnetism : AbilityKind.Wind;
            Runtime.Act(_driver.Features.Context(new CommandId(_driver.Abilities.State.Player, step.Tick + 1, _driver.Abilities.Generation)),
                _driver.Equipment.Snapshot.EquipmentRevision, input.GrenadePreparePressed, input.GrenadeThrowPressed,
                choice, input.MagneticPolarity, origin, forward, step);
        }
        public void Step(SimulationStep step) { Runtime?.Step(step); Present(); }
        private void Present()
        {
            if (Runtime == null) return;
            _carry.ObserveRecoveries(Runtime.CapturePartRecoveries()); _config.PresentFlight(Runtime.Flight);
            _hud.Present(Runtime.Message + (_config.RecoveryWaiting ? " · Aparición esperando espacio libre" : ""));
        }
        public void Shutdown()
        { if (_input) _input.ConfigureGrenades(false); if (Runtime != null) Runtime.Changed -= Present; if (_config) { _config.Bind(null); _config.PresentFlight(default); } Runtime = null; }
        private void OnDestroy() => Shutdown();
    }
}
