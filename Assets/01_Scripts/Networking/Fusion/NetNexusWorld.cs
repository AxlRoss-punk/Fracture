using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>En el mismo NetworkObject que NetMissionState; ese conductor ordena N3 y su integración.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(NetMissionState))]
    public sealed class NetNexusWorld : NetworkBehaviour
    {
        private static readonly List<NetNexusWorld> Worlds = new List<NetNexusWorld>();
        [Networked] public NetNexusSnapshot State { get; set; }
        private NexusEncounter _encounter;
        private NexusPhysicsBridge _bridge;
        private NexusActuator _actuator;
        private NexusPhysicsClock _clock;
        private bool _bound, _failed, _suspended;
        private readonly List<NexusGrateSample> _grates = new List<NexusGrateSample>();
        private readonly List<NexusImpactSample> _impacts = new List<NexusImpactSample>();
        public bool IsReady => isActiveAndEnabled && _bound && _encounter && _encounter.IsConfigured && (!HasStateAuthority || _clock != null);
        public static NetNexusWorld ForRunner(NetworkRunner runner)
        {
            foreach (var world in Worlds) if (world && world.Runner == runner && world.IsReady) return world;
            return null;
        }
        internal static NetNexusWorld EnsureForRunner(NetworkRunner runner)
        {
            foreach (var world in Worlds)
                if (world && world.Runner == runner) { world.TryBind(); return world.IsReady ? world : null; }
            return null;
        }
        public override void Spawned()
        { Worlds.Add(this); TryBind(); }
        private void TryBind()
        {
            if (_bound || _failed) return;
            var physics = NetPhysicsWorld.Instance;
            if (!physics) return;
            foreach (var candidate in FindObjectsByType<NexusEncounter>())
            {
                if (candidate.gameObject.scene != physics.gameObject.scene) continue;
                if (_encounter) { Fail("Más de un NEXUS en N3."); return; }
                _encounter = candidate;
            }
            if (!_encounter) return; // Ausente en N1/N2: ninguna alteración física o de reglas.
            _bridge = _encounter.GetComponent<NexusPhysicsBridge>(); _actuator = _encounter.GetComponent<NexusActuator>();
            if (!_encounter.IsConfigured || !_bridge || !_bridge.IsConfigured || !_actuator || !_actuator.IsConfigured)
            { Fail("Configuración NEXUS incompleta."); return; }
            _actuator.Initialize(_encounter.Data.Settings);
            if (HasStateAuthority)
            {
                foreach (var world in Worlds)
                    if (world && world != this && world.Runner == Runner && world.IsReady) { Fail("Dos escritores NEXUS."); return; }
                if (!_encounter.Acquire(this, Runner.DeltaTime)) { Fail("NEXUS ya tiene escritor."); return; }
                try { _clock = new NexusPhysicsClock(_encounter.gameObject.scene); }
                catch (InvalidOperationException error) { _encounter.Release(this); Fail(error.Message); return; }
                _bridge.Clear(); _actuator.Restore();
                NetMissionWorld.WorldRestartRequested += RestoreForRestart;
                State = NetNexusSnapshot.From(_encounter.Snapshot);
            }
            else _encounter.ClearPresentation();
            _bound = true;
        }
        private void Fail(string reason) { _failed = true; Debug.LogError("[NEXUS] " + reason, this); }
        internal void PrepareTick(in SimulationStep step, bool restarting)
        {
            if (!IsReady || !HasStateAuthority || !Runner.IsForward) return;
            if (restarting)
            {
                var campaign = FusionCampaignAdapter.ForRunner(Runner);
                _suspended |= campaign != null && campaign.RestartPending(step.Tick);
                RestoreForRestart(); return;
            }
            if (_suspended) return;
            var mission = NetMissionWorld.Instance;
            var snapshot = _encounter.Snapshot;
            UnityEngine.Physics.SyncTransforms();
            bool crossed = false;
            foreach (var player in NetPlayer.All)
            {
                if (!player || player.Runner != Runner || !player.CampaignReady) continue;
                var life = player.GetComponent<NetLife>();
                if (life && life.State == PlayerLifeState.Active && _bridge.CrossedGate(player.transform.position)) { crossed = true; break; }
            }
            SentinelController s2 = FindS2();
            _bridge.Drain(snapshot.Epoch, step.Tick, _grates, _impacts);
            var safety = _bridge.SampleSafety(_encounter.Data.Settings, snapshot, _encounter.AccessEnabled(mission.Director.Snapshot),
                crossed, s2 && s2.State == SentinelState.Neutralized);
            _encounter.Step(this, step.Tick, safety, _grates, _impacts, _bridge.Counterweight.position);
            _actuator.Apply(_encounter.Snapshot, step.DeltaTime, true);
            if (s2) s2.SetEncounterActive(_encounter.Snapshot.DefenceActivated);
        }
        private SentinelController FindS2()
        {
            foreach (var sentinel in NetSentinel.All)
            {
                if (!sentinel) continue;
                var net = sentinel.GetComponent<NetSentinel>();
                if (net && net.Runner == Runner && net.CatalogId == _encounter.Data.Settings.S2CatalogId) return sentinel;
            }
            return null;
        }
        internal void PublishAndIntegrate(in SimulationStep step, bool restarting)
        {
            if (!IsReady || !HasStateAuthority || !Runner.IsForward) return;
            State = NetNexusSnapshot.From(_encounter.Snapshot);
            if (!restarting && !_suspended) _bridge.Arm(_encounter.Snapshot);
            _clock.Integrate(step.DeltaTime);
        }
        private void RestoreForRestart()
        {
            if (!_bound && _clock == null) return;
            _bridge.Clear(); _actuator.Restore();
            var s2 = FindS2(); if (s2) s2.SetEncounterActive(false);
        }
        public override void Render()
        {
            if (HasStateAuthority) return;
            TryBind();
            if (!IsReady || State.Epoch == 0) return;
            var snapshot = State.ToSnapshot();
            if (_encounter.Present(snapshot)) _actuator.Apply(snapshot, Runner.DeltaTime, false);
        }
        private void Shutdown()
        {
            NetMissionWorld.WorldRestartRequested -= RestoreForRestart;
            bool owned = _clock != null;
            if (_clock != null)
            {
                try { if (_bridge) _bridge.Clear(); if (_actuator) _actuator.Restore(); }
                finally { _clock.Dispose(); _clock = null; }
            }
            if (_encounter && owned) _encounter.Release(this);
            Worlds.Remove(this); _bound = false;
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => Shutdown();
        private void OnDisable() => Shutdown();
        private void OnDestroy() => Shutdown();
    }
}
