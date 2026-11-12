using Fracture.Contracts;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Estado de la misión replicado (F3-06b). El host copia el MissionSnapshot del MVP a propiedades de red;
    /// los clientes lo proyectan sobre los estabilizadores y la salida. -fracture-report registra los cambios.
    /// </summary>
    public sealed class NetMissionState : NetworkBehaviour
    {
        [Networked] public uint Revision { get; set; }
        [Networked] public NetworkBool FirstActivated { get; set; }
        [Networked] public NetworkBool SecondActivated { get; set; }
        [Networked] public float FirstProgress { get; set; }
        [Networked] public float SecondProgress { get; set; }
        [Networked] public NetworkBool Completed { get; set; }

        private bool _report;
        private bool _shown;
        private uint _shownRevision;
        private string _last = string.Empty;

        public override void Spawned()
        {
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            NetMissionWorld world = NetMissionWorld.Instance;
            if (HasStateAuthority && world != null) { world.ResetClock(); world.EnsureHostInitialized(); }
        }

        public override void FixedUpdateNetwork()
        {
            NetMissionWorld world = NetMissionWorld.Instance;
            if (!HasStateAuthority || world == null || !world.IsHostReady) return;
            world.EndStepOnce(new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime));
            MissionSnapshot snapshot = world.Director.Snapshot;
            bool changed = FirstActivated != snapshot.First.IsActivated || SecondActivated != snapshot.Second.IsActivated
                || Completed != snapshot.IsCompleted || !Mathf.Approximately(FirstProgress, snapshot.First.Progress)
                || !Mathf.Approximately(SecondProgress, snapshot.Second.Progress);
            if (!changed) return;
            FirstActivated = snapshot.First.IsActivated;
            SecondActivated = snapshot.Second.IsActivated;
            FirstProgress = snapshot.First.Progress;
            SecondProgress = snapshot.Second.Progress;
            Completed = snapshot.IsCompleted;
            Revision++;
        }

        public override void Render()
        {
            NetMissionWorld world = NetMissionWorld.Instance;
            if (world == null) return;
            if (_report) Report();
            if (HasStateAuthority) return; // el host ya presenta su propia misión
            if (_shown && _shownRevision == Revision) return;
            if (!world.TryGetObjectiveIds(out ObjectiveId idFirst, out ObjectiveId idSecond)) return;
            var first = new ObjectiveSnapshot(idFirst, FirstActivated, FirstProgress);
            var second = new ObjectiveSnapshot(idSecond, SecondActivated, SecondProgress);
            world.Present(first, second, FirstActivated && SecondActivated);
            _shown = true;
            _shownRevision = Revision;
        }

        private void Report()
        {
            string now = "rev " + Revision + " | A " + (FirstActivated ? "activado" : FirstProgress.ToString("F1"))
                + " | B " + (SecondActivated ? "activado" : SecondProgress.ToString("F1"))
                + " | salida " + (FirstActivated && SecondActivated ? "abierta" : "cerrada") + " | victoria " + Completed;
            if (now == _last) return;
            _last = now;
            Debug.Log("[Mision] " + (HasStateAuthority ? "host" : "cliente") + " " + now);
        }
    }
}
