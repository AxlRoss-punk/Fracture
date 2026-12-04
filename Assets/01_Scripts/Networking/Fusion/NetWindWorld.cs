using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Physics;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Un host, un lote tras todos los inputs. Fusion ordena también IAfterTick por este atributo.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-100)]
    public sealed class NetWindWorld : NetworkBehaviour, IAfterTick
    {
        // Límites del transporte, no balance. Datos mayores fallan cerrados, nunca se truncan.
        public const int MaxCurrents = 2, MaxPlayers = 2;
        private static readonly List<NetWindWorld> Worlds = new List<NetWindWorld>();
        private static ulong _nextEpoch;
        private readonly List<Pending> _pending = new List<Pending>();
        private readonly Dictionary<int, NetWindBody> _bodies = new Dictionary<int, NetWindBody>();
        private readonly Dictionary<NetworkId, int> _catalog = new Dictionary<NetworkId, int>();
        private readonly Dictionary<int, Actor> _actors = new Dictionary<int, Actor>();
        private readonly Dictionary<int, NetAbilities> _sources = new Dictionary<int, NetAbilities>();
        private WindSceneConfig _config;
        private WindSimulation _simulation;
        internal bool AcceptsGrenade(WindBody body) => HasStateAuthority && IsReady && _simulation.AcceptsGrenade(body);
        internal bool ApplyGrenade(WindBody body, PlayerId player, Vector3 direction, SimulationStep step)
            => HasStateAuthority && IsReady && _simulation.ApplyGrenade(body, player, direction, step);
        private bool _closed, _hasStepped, _hasShown;
        private ulong _lastStep, _shownEpoch, _shownTick, _generation, _sequence;
        [Networked] public ulong Epoch { get; set; }
        [Networked] public ulong SnapshotTick { get; set; }
        [Networked] public float StepSeconds { get; set; }
        [Networked] public NetworkBool Available { get; set; }
        [Networked] public NetWindConfiguration Configuration { get; set; }
        [Networked, Capacity(MaxCurrents)] public NetworkArray<NetWindCurrent> Currents => default;
        [Networked, Capacity(MaxPlayers)] public NetworkArray<NetWindCooldown> Cooldowns => default;
        public Scene ConfigScene => _config ? _config.gameObject.scene : default;
        public string SelectionBinding => _config ? _config.Data.Settings.SelectionBinding : string.Empty;
        public bool IsReady => isActiveAndEnabled && !_closed && _config && _config.IsConfigured && Available && Epoch != 0
            && StepSeconds == Runner.DeltaTime && Configuration.Matches(_config.Data.Settings)
            && (!HasStateAuthority || _simulation != null);
        public event Action StateChanged;

        private sealed class Actor
        {
            public NetworkId Avatar;
            public int Life;
            public ulong Generation;
        }
        private readonly struct Pending
        {
            public readonly NetAbilities Source;
            public readonly NetPlayerInput Input;
            public readonly ulong Epoch;
            public readonly int Tick;
            public readonly bool MagneticReset;
            public readonly CampaignActionContext Context;
            public Pending(NetAbilities source, NetPlayerInput input, ulong epoch, int tick, bool reset, CampaignActionContext context)
            { Source = source; Input = input; Epoch = epoch; Tick = tick; MagneticReset = reset; Context = context; }
        }
        private static ulong NewEpoch(ulong previous)
        { _nextEpoch = checked(Math.Max(_nextEpoch, previous) + 1); return _nextEpoch; }
        public static NetWindWorld ForRunner(NetworkRunner runner)
        { foreach (var world in Worlds) if (world && world.Runner == runner && world.IsReady) return world; return null; }
        internal static bool ExistsForRunner(NetworkRunner runner)
        { foreach (var world in Worlds) if (world && world.Runner == runner) return true; return false; }
        internal static void CloseForRunner(NetworkRunner runner)
        {
            foreach (var world in Worlds.ToArray()) if (world && world.Runner == runner) world.CloseWorld();
        }
        public override void Spawned()
        {
            foreach (var world in Worlds)
                if (world && world.Runner == Runner)
                { Debug.LogError("[Viento] Solo puede existir un mundo por runner.", this); _closed = true; return; }
            Worlds.Add(this);
            var physics = NetPhysicsWorld.Instance;
            _config = physics ? WindSceneConfig.FindFor(physics.gameObject.scene) : null;
            // El spawn remoto puede preceder a la composición local de la escena. Render reintenta el enlace.
            if (!HasStateAuthority) { _nextEpoch = Math.Max(_nextEpoch, Epoch); return; }
            if (!_config) { CloseWorld(); return; }
            var settings = _config.Data.Settings;
            if (settings.TeamCapacity > MaxCurrents || settings.CurrentsPerPlayer > MaxCurrents)
            { Debug.LogError("[Viento] Datos fuera de la capacidad del snapshot.", this); CloseWorld(); return; }
            Epoch = NewEpoch(0); Configuration = NetWindConfiguration.From(settings); StepSeconds = Runner.DeltaTime;
            CreateSimulation();
            NetMissionWorld.WorldRestartRequested += ResetForMission;
            Publish();
        }
        private void CreateSimulation()
        {
            _simulation = new WindSimulation(_config, Epoch);
            _simulation.Resolved += OnResolved;
            _simulation.StateChanged += Publish;
            Available = true;
        }
        internal bool Contains(NetWindBody body) => !_closed && body && body.Object && body.Object.IsValid
            && _catalog.TryGetValue(body.Object.Id, out int id) && id == body.CatalogId
            && _bodies.TryGetValue(id, out var found) && found == body;
        internal bool Register(NetWindBody body)
        {
            if (!HasStateAuthority || !IsReady || !body || body.Runner != Runner || !body.Object || !body.Object.IsValid
                || body.CatalogId <= 0 || !body.Body) return false;
            if (Contains(body)) return true;
            if (_bodies.ContainsKey(body.CatalogId) || _catalog.ContainsKey(body.Object.Id))
            { Debug.LogError("[Viento] Identidad NetworkId/CatalogId duplicada.", this); CloseWorld(); return false; }
            _simulation.Register(body.CatalogId, body.Body, runnerOwned: true);
            _bodies.Add(body.CatalogId, body); _catalog.Add(body.Object.Id, body.CatalogId);
            return true;
        }
        internal void Unregister(NetWindBody body)
        {
            int id = 0;
            foreach (var pair in _bodies) if (pair.Value == body) { id = pair.Key; break; }
            if (id == 0) return;
            _bodies.Remove(id);
            NetworkId key = default;
            foreach (var pair in _catalog) if (pair.Value == id) { key = pair.Key; break; }
            _catalog.Remove(key); _simulation?.Unregister(id);
        }
        public bool TryCatalogId(NetworkId networkId, out int catalogId)
        {
            if (_catalog.TryGetValue(networkId, out catalogId)) return true;
            // En proxies el catálogo procede del snapshot; no se registra ninguna simulación física.
            foreach (var current in Currents)
                if (current.IsCurrent(Epoch, SnapshotTick) && current.Body == networkId)
                { catalogId = current.CatalogId; return true; }
            return false;
        }
        public bool TryNetworkId(int catalogId, out NetworkId networkId)
        {
            networkId = default;
            if (_bodies.TryGetValue(catalogId, out var body) && body && body.Object && body.Object.IsValid)
            { networkId = body.Object.Id; return true; }
            if (!HasStateAuthority)
                foreach (var current in Currents)
                    if (current.IsCurrent(Epoch, SnapshotTick) && current.CatalogId == catalogId)
                    { networkId = current.Body; return true; }
            return false;
        }
        internal void Queue(NetAbilities source, in NetPlayerInput input, CampaignActionContext context = default) => AddPending(source, input, false, context);
        internal void PrepareMagneticReset(NetAbilities source, in NetPlayerInput input) => AddPending(source, input, true);
        private void AddPending(NetAbilities source, in NetPlayerInput input, bool reset, CampaignActionContext context = default)
        {
            if (!HasStateAuthority || !IsReady || !Runner.IsForward || !source || source.Runner != Runner) return;
            foreach (var item in _pending) if (item.Source == source && item.Tick == Runner.Tick.Raw) return;
            _pending.Add(new Pending(source, input, Epoch, Runner.Tick.Raw, reset, context));
        }
        private Actor Track(NetAbilities source)
        {
            int player = source.Object.InputAuthority.PlayerId;
            var life = source.GetComponent<NetLife>();
            int generation = life ? life.LifeGeneration : 0;
            if (!_actors.TryGetValue(player, out var actor) || actor.Avatar != source.Object.Id || actor.Life != generation)
            {
                actor = new Actor { Avatar = source.Object.Id, Life = generation, Generation = checked(++_generation) };
                _actors[player] = actor;
                _simulation.Rules.SetPlayerGeneration(player, actor.Generation);
            }
            return actor;
        }
        private bool Valid(Pending p)
        {
            var source = p.Source;
            if (!source || !source.Object || !source.Object.IsValid || source.Runner != Runner
                || p.Tick != Runner.Tick.Raw || p.Epoch != Epoch) return false;
            if (!p.MagneticReset) return source.CanResolveWind(p.Input);
            return source.CanUseMagnetism && source.CanResolveInput(p.Input)
                && p.Input.TrySelection(out var kind) && kind == AbilityKind.Magnetism
                && NetMagnetismWorld.ForRunner(Runner) != null;
        }
        public void AfterTick()
        {
            if (!HasStateAuthority || _closed || !Runner.IsForward) return;
            var saveMission = NetMissionState.Current;
            if (saveMission && saveMission.Runner == Runner && saveMission.Saves && saveMission.Saves.BlocksGameplay) return;
            // N3 cierra comandos antes de gravedad/recuperación y antes del viento (C1).
            if (NetNexusWorld.ForRunner(Runner))
                NetPhysicsWorld.Instance?.StepOnce((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            if (!IsReady || !_simulation.IsAvailable) { CloseWorld(); return; }
            ulong tick = checked((ulong)Runner.Tick.Raw);
            if (_hasStepped && tick <= _lastStep) { _pending.Clear(); return; }
            _sources.Clear();
            // El reset magnético gana antes de integrar viento, incluso con retorno ocupado.
            foreach (var pending in _pending)
                if (pending.MagneticReset && Valid(pending))
                    foreach (var body in NetMagnetismBody.All)
                        if (body && body.Runner == Runner) body.GetComponent<WindBody>()?.BeginReturn();
            foreach (var pending in _pending)
            {
                if (pending.MagneticReset || !Valid(pending)) continue;
                var source = pending.Source;
                int player = source.Object.InputAuthority.PlayerId;
                var actor = Track(source); _sources[player] = source;
                source.GetWindAim(out var origin, out var forward);
                _simulation.Rules.Budget = source.Features != null && source.Features.Profile.Uses(CampaignSystems.Energy) ? source.Features.Budget : null;
                _simulation.Enqueue(player, checked(++_sequence), Epoch, actor.Generation, origin, forward, pending.Context);
            }
            _pending.Clear();
            if (!_simulation.Step(tick, Runner.DeltaTime)) { CloseWorld(); return; }
            _hasStepped = true; _lastStep = tick;
            Publish();
        }
        private void OnResolved(WindResolution result)
        { if (_sources.TryGetValue(result.Command.Player, out var source) && source) source.CompleteWind(result.Reason, Epoch); }
        private void Publish()
        {
            if (!HasStateAuthority || _closed || _simulation == null) return;
            SnapshotTick = checked((ulong)Runner.Tick.Raw);
            var currents = _simulation.Rules.Currents;
            for (int i = 0; i < MaxCurrents; ++i)
                Currents.Set(i, i < currents.Length && TryNetworkId(currents[i].Target, out var id)
                    ? NetWindCurrent.From(currents[i], id) : default);
            int index = 0;
            foreach (var player in NetPlayer.All)
            {
                if (!player || player.Runner != Runner || !player.Object || !player.Object.IsValid) continue;
                var source = player.GetComponent<NetAbilities>();
                if (!source || index >= MaxPlayers) continue;
                var actor = Track(source);
                Cooldowns.Set(index++, new NetWindCooldown { Player = player.Object.InputAuthority.PlayerId,
                    Avatar = player.Object.Id, Generation = actor.Generation,
                    ReadyTick = _simulation.Rules.PlayerState(player.Object.InputAuthority.PlayerId).ReadyTick });
            }
            while (index < MaxPlayers) Cooldowns.Set(index++, default);
        }
        public WindPlayerSnapshot PlayerState(int player)
        {
            ulong ready = 0; int count = 0;
            foreach (var cooldown in Cooldowns) if (cooldown.Player == player) ready = cooldown.ReadyTick;
            foreach (var current in Currents) if (current.IsCurrent(Epoch, SnapshotTick)) ++count;
            return new WindPlayerSnapshot(player, Epoch, SnapshotTick, ready, StepSeconds,
                Configuration.Cooldown, count, Configuration.TeamCapacity);
        }
        public WindCaptureSample CaptureSample(WindBody body, ulong tick)
            => HasStateAuthority && IsReady ? _simulation.CaptureSample(body, tick) : default;
        public override void Render()
        {
            _nextEpoch = Math.Max(_nextEpoch, Epoch);
            if (!_closed && !HasStateAuthority)
            {
                var physics = NetPhysicsWorld.Instance;
                _config = physics ? WindSceneConfig.FindFor(physics.gameObject.scene) : null;
            }
            if (_hasShown && _shownEpoch == Epoch && _shownTick == SnapshotTick) return;
            _hasShown = true; _shownEpoch = Epoch; _shownTick = SnapshotTick;
            StateChanged?.Invoke();
        }
        private void ResetForMission()
        {
            if (_closed || !HasStateAuthority) return;
            if (!IsReady || !_simulation.IsAvailable) { CloseWorld(); return; }
            ReleaseSimulation(); Epoch = NewEpoch(Epoch);
            CreateSimulation(); Publish(); StateChanged?.Invoke();
        }
        private void ReleaseSimulation()
        {
            if (_simulation != null)
            {
                _simulation.Resolved -= OnResolved; _simulation.StateChanged -= Publish;
                _simulation.Dispose(); _simulation = null;
            }
            _pending.Clear(); _sources.Clear(); _actors.Clear(); _bodies.Clear(); _catalog.Clear();
            _hasStepped = false; _lastStep = 0; _generation = _sequence = 0;
        }
        private void CloseWorld()
        {
            if (_closed) return;
            _closed = true;
            NetMissionWorld.WorldRestartRequested -= ResetForMission;
            ReleaseSimulation(); Worlds.Remove(this);
            if (Object && Object.IsValid && HasStateAuthority)
            {
                Epoch = NewEpoch(Epoch); Available = false;
                for (int i = 0; i < MaxCurrents; ++i) Currents.Set(i, default);
                for (int i = 0; i < MaxPlayers; ++i) Cooldowns.Set(i, default);
            }
            StateChanged?.Invoke();
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => CloseWorld();
        private void OnDisable() { if (Object && Object.IsValid) CloseWorld(); }
        private void OnDestroy() => CloseWorld();
    }
}
