using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.UI;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    public struct NetPartRecovery : INetworkStruct
    { public ulong Part, Cycle; public int Alternative; }

    /// <summary>Conducido por el lote B2 antes de Viento/Magnetismo. Solo el host crea el dominio.</summary>
    [DisallowMultipleComponent]
    public sealed class NetGrenadeWorld : NetworkBehaviour
    {
        [Networked] public ulong GrenadeRun { get; set; }
        [Networked] public ulong GrenadeEpoch { get; set; }
        [Networked] public ulong FlightGeneration { get; set; }
        [Networked] public int Launcher { get; set; }
        [Networked] public AbilityKind Charge { get; set; }
        [Networked] public MagneticPolarity Sign { get; set; }
        [Networked] public Vector3 Position { get; set; }
        [Networked] public Vector3 Velocity { get; set; }
        [Networked] public Vector3 Direction { get; set; }
        [Networked] public double ExpiresAt { get; set; }
        [Networked] public ushort AvailableParts { get; set; }
        [Networked] public ulong PartsRevision { get; set; }
        [Networked] public NetworkString<_256> Status { get; set; }
        [Networked, Capacity(9)] public NetworkArray<NetPartRecovery> Recoveries => default;
        [SerializeField] private GrenadeView _hud;
        private NetMissionState _owner;
        private GrenadeSceneConfig _config;
        private EquipmentCarry _carry;
        private WeaponPartPickup[] _parts;
        public GrenadeRuntime Runtime { get; private set; }
        internal void Initialize(NetMissionState owner, EquipmentCarry carry)
        {
            if (_owner) return;
            _owner = owner; _carry = carry;
            _config = GrenadeSceneConfig.FindFor(NetMissionWorld.Instance.gameObject.scene);
            // El prefab de red no puede referenciar la escena: se usa la única vista de granada del HUD compartido.
            if (!_hud && _config) foreach (var root in _config.gameObject.scene.GetRootGameObjects())
                foreach (var view in root.GetComponentsInChildren<GrenadeView>(true))
                    if (view.isActiveAndEnabled) { if (_hud) throw new ArgumentException("Dos vistas de granada en la escena."); _hud = view; }
            if (!_config || !_hud || !_hud.IsConfigured) throw new ArgumentException("B6 requiere GrenadeSceneConfig y HUD activo.");
            _config.Validate(owner.Features.Profile);
            var equipment = EquipmentSceneConfig.FindFor(_config.gameObject.scene);
            _parts = equipment.CaptureParts(owner.Features.Profile);
            if (_config.Level != equipment.Level) throw new ArgumentException("Nivel B6 distinto al inventario.");
            if (!HasStateAuthority) return;
            var physics = new GrenadeProjectile(_config.Settings, _config.CollisionLayers, _config.PlayableBounds,
                b => { var net = b.GetComponent<NetworkObject>(); return net && net.IsValid && net.Runner == Runner && net.HasStateAuthority; },
                (b,s) => NetMagnetismWorld.ForRunner(Runner)?.ApplyGrenade(b,s) ?? false,
                (b,p,d,t) => NetWindWorld.ForRunner(Runner)?.ApplyGrenade(b,p,d,t) ?? false,
                b => NetWindWorld.ForRunner(Runner)?.AcceptsGrenade(b) ?? false);
            Runtime = new GrenadeRuntime(owner.Features, owner.Equipment.Rules, equipment.Catalog, equipment.Level,
                _config.Settings, _config.Recovery.Capture(), physics, SegmentFor, _config.GateOpen, carry.Recoveries);
            _config.Bind(Runtime); Runtime.Changed += Publish; Publish();
        }
        private int SegmentFor(PlayerId id)
        {
            NetPlayer fallback = null;
            foreach (var p in NetPlayer.All)
            {
                if (!p || p.Runner != Runner || !p.Object || !p.Object.IsValid || !p.CampaignReady
                    || (p.GetComponent<NetLife>()?.IsDowned ?? false)) continue;
                if ((ulong)p.Object.InputAuthority.PlayerId == id.Value) return _config.SegmentAt(p.transform.position);
                if (!fallback || p.Object.InputAuthority.PlayerId < fallback.Object.InputAuthority.PlayerId) fallback = p;
            }
            return fallback ? _config.SegmentAt(fallback.transform.position) : 0;
        }
        internal void Submit(NetAbilities source, NetPlayerInput input, NetworkButtons previous)
        {
            if (Runtime == null || !source.ResourceActive || (source.GetComponent<NetLife>()?.ShieldActive ?? false)) return;
            var player = new PlayerId(checked((ulong)source.Object.InputAuthority.PlayerId));
            var context = new CampaignActionContext(input.RunId, input.WorldEpoch,
                new CommandId(player, checked((ulong)Runner.Tick.Raw + 1), source.ActionGeneration));
            var choice = _config.Level == LevelId.N1 ? input.Buttons.IsSet(NetPlayerInput.ButtonGrenadeGravity) ? AbilityKind.Gravity : AbilityKind.Push
                : _config.Level == LevelId.N2 ? AbilityKind.Magnetism : AbilityKind.Wind;
            source.GetWindAim(out var origin, out var forward);
            Runtime.Act(context, input.GrenadeInventoryRevision,
                input.Buttons.WasPressed(previous, NetPlayerInput.ButtonGrenadePrepare),
                input.Buttons.WasPressed(previous, NetPlayerInput.ButtonGrenadeThrow), choice,
                input.Buttons.IsSet(NetPlayerInput.ButtonGrenadeNegative) ? MagneticPolarity.Negative : MagneticPolarity.Positive,
                origin, forward, new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime));
        }
        internal void Step(SimulationStep step)
        {
            if (Runtime == null || !_owner.Features.AdmissionOpen) return;
            Runtime.Step(step); Publish();
        }
        private void Publish()
        {
            if (Runtime == null || !HasStateAuthority) return;
            var f = Runtime.Flight;
            GrenadeRun = _owner.Features.RunId; GrenadeEpoch = _owner.Features.WorldEpoch;
            FlightGeneration = f.Generation; Launcher = (int)f.Player.Value; Charge = f.Ability; Sign = f.Polarity;
            Position = f.Position; Velocity = f.Velocity; Direction = f.Direction; ExpiresAt = f.ExpiresAt;
            var rows = Runtime.CapturePartRecoveries(); _carry.ObserveRecoveries(rows);
            for (int i = 0; i < rows.Length; ++i) Recoveries.Set(i, new NetPartRecovery { Part = rows[i].PartId, Alternative = rows[i].AlternativeIndex, Cycle = rows[i].Cycle });
            AvailableParts = _config.PresentParts(_owner.Equipment.Rules.Snapshot, _parts, _owner.Features.AdmissionOpen);
            PartsRevision = _owner.Equipment.Rules.Snapshot.EquipmentRevision;
            Status = Runtime.Message + (_config.RecoveryWaiting ? " · Aparición esperando espacio libre" : "");
            _config.PresentFlight(f); _hud.Present(Status.ToString());
        }
        public override void Render()
        {
            if (!_owner || HasStateAuthority || !_owner.ProfileCompatible || !_owner.Features.AdmissionOpen
                || GrenadeRun != _owner.Features.RunId || GrenadeEpoch != _owner.Features.WorldEpoch) return;
            _config.PresentFlight(new GrenadeFlight(FlightGeneration, Launcher > 0 ? new PlayerId((ulong)Launcher) : default,
                Charge, Sign, Position, Velocity, Direction, ExpiresAt));
            if (_owner.Equipment.Snapshot != null)
                _config.PresentParts(_owner.Equipment.Snapshot, _parts, PartsRevision == _owner.Equipment.Snapshot.EquipmentRevision, AvailableParts);
            _hud.Present(Status.ToString());
        }
        internal void Shutdown()
        {
            if (Runtime != null) { Runtime.Changed -= Publish; _config.Bind(null); }
            if (_config) _config.PresentFlight(default); Runtime = null; _owner = null;
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => Shutdown();
    }
}
