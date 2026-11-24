using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Optativo en N3, junto al conductor existente. No tiene FixedUpdate.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineNexusComposition : MonoBehaviour
    {
        [SerializeField] private NexusEncounter _encounter;
        [SerializeField] private NexusPhysicsBridge _bridge;
        [SerializeField] private NexusActuator _actuator;
        [SerializeField] private SentinelController _s2;
        private MissionDirector _mission;
        private NexusPhysicsClock _clock;
        private bool _suspended;
        private readonly List<NexusGrateSample> _grates = new List<NexusGrateSample>();
        private readonly List<NexusImpactSample> _impacts = new List<NexusImpactSample>();
        public bool IsReady => _clock != null && _encounter && _encounter.IsConfigured;
        public bool Initialize(MissionDirector mission)
        {
            if (IsReady) return true;
            if (!isActiveAndEnabled || !mission || !mission.UsesCollection || !_encounter || !_encounter.IsConfigured
                || !_bridge || !_bridge.IsConfigured || !_actuator || !_actuator.IsConfigured || !_s2
                || _encounter.gameObject.scene != gameObject.scene || _bridge.gameObject != _encounter.gameObject
                || _actuator.gameObject != _encounter.gameObject) return false;
            _mission = mission;
            if (!_encounter.Acquire(this, Time.fixedDeltaTime)) return false;
            try { _clock = new NexusPhysicsClock(gameObject.scene); }
            catch (InvalidOperationException) { _encounter.Release(this); return false; }
            _bridge.Clear(); _actuator.Initialize(_encounter.Data.Settings); _actuator.Restore();
            _suspended = false;
            _s2.SetEncounterActive(false); return true;
        }
        public void Step(in SimulationStep step, bool active, Vector3 playerCenter, bool restarting)
        {
            if (!IsReady) return;
            if (restarting)
            { _suspended = true; _bridge.Clear(); _actuator.Restore(); _s2.SetEncounterActive(false); return; }
            if (_suspended) return; // La carga de campaña puede tardar varios ticks.
            var snapshot = _encounter.Snapshot;
            _bridge.Drain(snapshot.Epoch, step.Tick, _grates, _impacts);
            UnityEngine.Physics.SyncTransforms();
            var safety = _bridge.SampleSafety(_encounter.Data.Settings, snapshot, _encounter.AccessEnabled(_mission.Snapshot),
                active && _bridge.CrossedGate(playerCenter), _s2.State == SentinelState.Neutralized);
            _encounter.Step(this, step.Tick, safety, _grates, _impacts, _bridge.Counterweight.position);
            _actuator.Apply(_encounter.Snapshot, step.DeltaTime, true);
            _s2.SetEncounterActive(_encounter.Snapshot.DefenceActivated);
        }
        public void Integrate(in SimulationStep step, bool restarting)
        {
            if (!IsReady) return;
            if (!restarting && !_suspended) _bridge.Arm(_encounter.Snapshot);
            _clock.Integrate(step.DeltaTime);
        }
        public void Shutdown()
        {
            try { if (_bridge) _bridge.Clear(); if (_actuator) _actuator.Restore(); }
            finally { _clock?.Dispose(); _clock = null; }
            if (_encounter) _encounter.Release(this);
        }
        private void OnDisable() => Shutdown();
        private void OnDestroy() => Shutdown();
    }
}
