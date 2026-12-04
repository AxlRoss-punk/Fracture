using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Mundo de equipo optativo. Cierra la cola tras todos los inputs, antes de IA y capturas.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-50)]
    public sealed class NetMagnetismWorld : NetworkBehaviour, IAfterTick
    {
        private static readonly List<NetMagnetismWorld> Worlds = new List<NetMagnetismWorld>();
        private readonly List<Pending> _pending = new List<Pending>();
        private readonly Dictionary<int, NetAbilities> _sources = new Dictionary<int, NetAbilities>();
        private MagnetismSceneConfig _config;
        private MagnetismSimulation _simulation;
        internal bool ApplyGrenade(MagnetismBody body, MagneticPolarity sign)
            => HasStateAuthority && IsReady && _simulation.ApplyGrenade(body, sign);
        private MagnetismState _shown;
        private bool _hasShown;
        private bool _report, _shownOpen;
        [Networked] public int PositiveCount { get; set; }
        [Networked] public int NegativeCount { get; set; }
        [Networked] public int Capacity { get; set; }
        [Networked] public int LatchedBody { get; set; }
        [Networked] public NetworkBool MechanismActive { get; set; }
        [Networked] public NetworkBool GateOpen { get; set; }
        [Networked] public NetworkBool GateClosePending { get; set; }
        [Networked] public NetworkBool RecoveryPending { get; set; }
        [Networked] public NetworkBool AccessEnabled { get; set; }
        [Networked] public NetworkBool CaptureNeedsWind { get; set; }
        public MagnetismState State => new MagnetismState(PositiveCount, NegativeCount, Capacity, LatchedBody,
            RecoveryPending, GateClosePending, AccessEnabled, CaptureNeedsWind);
        public UnityEngine.SceneManagement.Scene ConfigScene => _config ? _config.gameObject.scene : default;
        public bool IsReady => _config && _config.IsConfigured && (!HasStateAuthority || _simulation != null);
        public event Action<MagnetismState> StateChanged;
        private readonly struct Pending
        {
            public readonly NetAbilities Source;
            public readonly ulong Sequence;
            public readonly MagneticAction Action;
            public readonly MagneticPolarity Sign;
            public readonly int LifeGeneration;
            public readonly ulong DeviceEpoch;
            public readonly ulong RunId, WorldEpoch;
            public readonly CampaignActionContext Context;
            public Pending(NetAbilities source, ulong sequence, MagneticAction action, MagneticPolarity sign, CampaignActionContext context)
            {
                Source = source; Sequence = sequence; Action = action; Sign = sign;
                var life = source.GetComponent<NetLife>(); LifeGeneration = life ? life.LifeGeneration : 0;
                DeviceEpoch = source.DeviceSnapshot.Epoch;
                RunId = source.Features?.RunId ?? 0; WorldEpoch = source.Features?.WorldEpoch ?? 0;
                Context = context;
            }
        }
        public static NetMagnetismWorld ForRunner(NetworkRunner runner)
        { foreach (var world in Worlds) if (world && world.Runner == runner && world.IsReady) return world; return null; }
        internal static int CountForRunner(NetworkRunner runner)
        { int count = 0; foreach (var world in Worlds) if (world && world.Runner == runner) ++count; return count; }

        /// <summary>Foto QA al cambiar participantes, incluso si el estado magnético permanece idéntico.</summary>
        internal void ReportQaSnapshot(string phase)
        {
            if (!_report || !IsReady) return;
            string role = HasStateAuthority ? "host" : "cliente";
            Debug.Log("[Magnetismo] " + role + " QA_SNAPSHOT " + phase + " tick=" + Runner.Tick.Raw
                + " mundo +=" + PositiveCount + " -=" + NegativeCount + " cupo=" + Capacity
                + " unido=" + LatchedBody + " mecanismo=" + (bool)MechanismActive + " abierta=" + (bool)GateOpen
                + " cierre_pendiente=" + (bool)GateClosePending + " recuperacion_pendiente=" + (bool)RecoveryPending);
            foreach (var body in NetMagnetismBody.All)
                if (body && body.Runner == Runner && body.Object && body.Object.IsValid)
                    Debug.Log("[Magnetismo] " + role + " QA_CUERPO " + phase + " tick=" + Runner.Tick.Raw
                        + " cuerpo=" + body.MagneticId + " catalogo=" + body.GetComponent<NetManipulableBody>().CatalogId
                        + " polaridad=" + body.Polarity + " unido=" + (bool)body.Attached + " vence=" + body.ExpiresTick
                        + " posicion=" + body.transform.position);
        }

        public override void Spawned()
        {
            _report = Array.IndexOf(Environment.GetCommandLineArgs(), "-fracture-report") >= 0;
            // Los prefabs Fusion pueden vivir en la escena del runner, distinta de la escena de juego.
            var physics = NetPhysicsWorld.Instance;
            _config = physics ? MagnetismSceneConfig.FindFor(physics.gameObject.scene) : null;
            if (!_config) return;
            foreach (var world in Worlds)
                if (world && world.Runner == Runner)
                { Debug.LogError("[Magnetismo] Solo puede existir un mundo por runner.", this); _config = null; return; }
            Worlds.Add(this);
            if (!HasStateAuthority) return;
            _simulation = new MagnetismSimulation(_config, (body, tick) =>
                NetWindWorld.ForRunner(Runner)?.CaptureSample(body, tick) ?? default);
            _simulation.Resolved += OnResolved;
            _simulation.StateChanged += Publish;
            Fracture.Gameplay.CampaignFeatureSceneConfig.TryResolve(_config.gameObject.scene, out _, out var featureProfile, out _);
            if (featureProfile.Uses(CampaignSystems.ManualSaves))
                foreach (var binding in FindObjectsByType<MagnetismSaveBinding>())
                    if (binding.gameObject.scene == _config.gameObject.scene) binding.Bind(_simulation, template =>
                    {
                        var layout = NetPhysicsWorld.Instance ? NetPhysicsWorld.Instance.Layout : null;
                        int id = layout ? layout.BodyCatalogId(template.GetComponent<ManipulableBody>()) : 0;
                        foreach (var body in NetMagnetismBody.All)
                            if (body && body.Runner == Runner && body.GetComponent<NetManipulableBody>().CatalogId == id) return body.Body;
                        return null;
                    });
            NetMissionWorld.WorldRestartRequested += ResetForMission;
            Publish(_simulation.Rules.State);
        }
        public void Register(NetMagnetismBody body)
        { if (HasStateAuthority && IsReady && body.Runner == Runner) _simulation.Register(body.MagneticId, body.Body, runnerOwned: true); }
        public bool RegisterSentinel(NetSentinel sentinel)
        {
            if (!HasStateAuthority || !IsReady || !_config.SentinelAdhesionEnabled || !sentinel || sentinel.Runner != Runner) return false;
            _simulation.RegisterSentinel(checked((int)sentinel.Object.Id.Raw), sentinel.GetComponent<Fracture.AI.SentinelController>(), runnerOwned: true);
            return true;
        }
        public void UnregisterSentinel(int id) => _simulation?.UnregisterSentinel(id);
        public void Unregister(int id) { if (_simulation != null) _simulation.Unregister(id); }
        internal Component QueryHighlightTarget(Vector3 origin, Vector3 forward)
            => HasStateAuthority && IsReady && _simulation.TryQuery(origin, forward, out _, out _, out var target) ? target : null;
        public void Queue(NetAbilities source, ulong sequence, MagneticAction action, MagneticPolarity sign, CampaignActionContext context = default)
        {
            if (HasStateAuthority && IsReady && source && source.Runner == Runner)
                _pending.Add(new Pending(source, sequence, action, sign, context));
        }
        public void AfterTick()
        {
            if (HasStateAuthority && _simulation != null && !IsReady)
            { _simulation.Dispose(); _simulation = null; _pending.Clear(); }
            if (!HasStateAuthority || !IsReady || !Runner.IsForward) return;
            var saveMission = NetMissionState.Current;
            if (saveMission && saveMission.Runner == Runner && saveMission.Saves && saveMission.Saves.BlocksGameplay) return;
            _sources.Clear();
            foreach (var request in _pending)
            {
                var source = request.Source;
                if (!source || source.Object == null || !source.Object.IsValid) continue;
                var life = source.GetComponent<NetLife>();
                if (!source.CanUseMagnetism || source.DeviceSnapshot.Epoch != request.DeviceEpoch
                    || (source.Features?.RunId ?? 0) != request.RunId
                    || (source.Features?.WorldEpoch ?? 0) != request.WorldEpoch
                    || (life ? life.LifeGeneration : 0) != request.LifeGeneration)
                { source.CompleteMagnetism(MagneticReason.Unavailable); continue; }
                int target = 0;
                source.GetMagnetismAim(out var origin, out var forward);
                if (request.Action != MagneticAction.Reset
                    && !_simulation.TryQuery(origin, forward, out target, out var reason))
                { source.CompleteMagnetism(reason); continue; }
                int player = source.Object.InputAuthority.PlayerId;
                _sources[player] = source;
                _simulation.Rules.Budget = source.Features != null && source.Features.Profile.Uses(CampaignSystems.Energy) ? source.Features.Budget : null;
                _simulation.Enqueue(new MagneticCommand(player, request.Sequence, target, request.Action, request.Sign, request.Context));
            }
            _pending.Clear();
            AdvanceSimulation(new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime,
                (double)Runner.Tick.Raw * Runner.DeltaTime));
            foreach (var body in NetMagnetismBody.All)
                if (body && body.Runner == Runner && body.HasStateAuthority)
                    body.Publish(_simulation.Rules.Polarity(body.MagneticId), LatchedBody == body.MagneticId);
        }
        private void AdvanceSimulation(in SimulationStep step)
        {
            // Equivale a AdvanceWorld de Offline: efectos/velocidad antes de la captura.
            // Si otro sistema ya avanzó este tick, StepOnce no vuelve a integrar la gravedad.
            var physics = NetPhysicsWorld.Instance;
            if (physics) physics.StepOnce(step.Tick, step.DeltaTime, step.Time);
            _simulation.Step(step);
        }
        private void Publish(MagnetismState state)
        {
            PositiveCount = state.Positive; NegativeCount = state.Negative; Capacity = state.Capacity;
            LatchedBody = state.LatchedBody; MechanismActive = state.MechanismActive;
            GateOpen = _config && _config.Mechanism && _config.Mechanism.IsOpen; GateClosePending = state.GateClosePending;
            RecoveryPending = state.RecoveryPending;
            AccessEnabled = state.AccessEnabled; CaptureNeedsWind = state.CaptureNeedsWind;
        }
        private void OnResolved(MagneticResolution result)
        { if (_sources.TryGetValue(result.Command.Player, out var source) && source) source.CompleteMagnetism(result.Reason); }
        private void ResetForMission()
        { _pending.Clear(); _sources.Clear(); _simulation?.Reset(); }
        public override void Render()
        {
            if (!IsReady) return;
            if (!HasStateAuthority) _config.Mechanism.PresentReplicated(MechanismActive, GateOpen, GateClosePending);
            var state = State;
            if (_hasShown && state.Positive == _shown.Positive && state.Negative == _shown.Negative
                && state.Capacity == _shown.Capacity && state.LatchedBody == _shown.LatchedBody
                && state.RecoveryPending == _shown.RecoveryPending && state.GateClosePending == _shown.GateClosePending
                && state.AccessEnabled == _shown.AccessEnabled && state.CaptureNeedsWind == _shown.CaptureNeedsWind
                && _shownOpen == (bool)GateOpen) return;
            _hasShown = true; _shown = state; StateChanged?.Invoke(state);
            _shownOpen = GateOpen;
            if (_report) Debug.Log("[Magnetismo] " + (HasStateAuthority ? "host" : "cliente")
                + " mundo +=" + PositiveCount + " -=" + NegativeCount + " cupo=" + Capacity
                + " unido=" + LatchedBody + " mecanismo=" + (bool)MechanismActive + " abierta=" + (bool)GateOpen
                + " cierre_pendiente=" + state.GateClosePending + " recuperacion_pendiente=" + state.RecoveryPending);
        }
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Worlds.Remove(this);
            NetMissionWorld.WorldRestartRequested -= ResetForMission;
            _simulation?.Dispose(); _simulation = null;
            _pending.Clear(); _sources.Clear();
            if (_config && _config.Mechanism) _config.Mechanism.Present(false);
        }
    }
}
