using Fracture.Contracts;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Estado de la misión replicado (F3-06b). El host copia el MissionSnapshot del MVP a propiedades de red;
    /// los clientes lo proyectan sobre los estabilizadores y la salida. -fracture-report registra los cambios.
    /// </summary>
    public sealed class NetMissionState : NetworkBehaviour, IAfterTick
    {
        /// <summary>Estado listo para consumidores locales; nunca leer propiedades antes de Spawned.</summary>
        public static NetMissionState Current { get; private set; }
        [Networked] public uint Revision { get; set; }
        [Networked] public NetworkBool FirstActivated { get; set; }
        [Networked] public NetworkBool SecondActivated { get; set; }
        [Networked] public float FirstProgress { get; set; }
        [Networked] public float SecondProgress { get; set; }
        [Networked] public NetworkBool Completed { get; set; }
        [Networked] public uint RestartCount { get; set; }
        /// <summary>R-02: tiempo de misión del director (época propia, se congela al ganar y vuelve a 0 al reiniciar).</summary>
        [Networked] public float MissionTime { get; set; }

        private bool _report;
        private bool _shown;
        private uint _shownRevision;
        private string _last = string.Empty;
        private NetMissionWorld _hostWorld;

        public override void Spawned()
        {
            Current = this;
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            NetMissionWorld world = NetMissionWorld.Instance;
            if (HasStateAuthority && world != null)
            {
                _hostWorld = world;
                _hostWorld.RestartStarted += CloseAdmission;
                // Relevo A5: MissionSession usa una época propia, incluso en la primera carga.
                world.PrepareNewSession((double)Runner.Tick.Raw * Runner.DeltaTime);
            }
        }

        private void Publish(NetMissionWorld world)
        {
            // Relevo A1: publicar el resultado final del tick, incluido un derribo, una victoria o un reinicio.
            MissionSnapshot snapshot = world.Director.Snapshot;
            MissionTime = (float)snapshot.MissionTime;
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

        /// <summary>Después de todos los FixedUpdateNetwork del tick: cierra el paso de la misión (revisión de Codex).</summary>
        public void AfterTick()
        {
            NetMissionWorld world = NetMissionWorld.Instance;
            if (!HasStateAuthority || world == null || !world.IsHostReady) return;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            // Relevo A1 (D-017): ordenar Centinela, TODAS las vidas y victoria tras habilidades/movimiento.
            foreach (var sentinel in NetSentinel.All)
                if (sentinel != null) sentinel.GetComponent<NetSentinel>()?.ResolveAfterTick(step);
            foreach (NetLife life in NetLife.All)
                if (life != null) life.ResolveAfterTick(step);
            world.EndStepOnce(step);
            foreach (NetPlayer player in NetPlayer.All)
            {
                if (player == null) continue;
                NetLife life = player.GetComponent<NetLife>();
                if (life == null) continue;
                world.EvaluatePlayer(new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId)),
                    life.State, player.transform.position, step);
            }
            Publish(world);
            RestartCount = world.RestartCount;
            // Relevo A4 (D-029): incluye el tick completo del reinicio y el resultado definitivo de victoria.
            if (Runner.SessionInfo.IsValid && Runner.SessionInfo.IsOpen != world.CanAcceptPlayers)
                Runner.SessionInfo.IsOpen = world.CanAcceptPlayers;
            if (world.IsRestarting) Runner.GetComponent<NetWorldReport>()?.Capture("reinicio");
            if (!Runner.IsResimulation) SimulationInstrumentation.Observer?.AfterStep(step);
        }

        private void CloseAdmission()
        {
            if (Runner.SessionInfo.IsValid) Runner.SessionInfo.IsOpen = false;
        }

        /// <summary>Relé causal exclusivo de QA. El arnés es el único emisor; no hay tráfico en juego normal.</summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, InvokeLocal = false)]
        public void RPC_QaObservation(string name, string actor, string target, string value,
            Vector3 position, string detail, int sourceTick, int sequence)
        {
            SimulationInstrumentation.Observer?.AuthorityEvent(name, actor, target, value, position, detail, sourceTick, sequence);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Current == this) Current = null;
            if (_hostWorld != null) _hostWorld.RestartStarted -= CloseAdmission;
            _hostWorld = null;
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
                + " | salida " + (FirstActivated && SecondActivated ? "abierta" : "cerrada") + " | victoria " + Completed + " | reinicios " + RestartCount;
            if (now == _last) return;
            _last = now;
            Debug.Log("[Mision] " + (HasStateAuthority ? "host" : "cliente") + " " + now);
        }
    }
}
